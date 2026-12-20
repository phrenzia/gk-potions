using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKEnergyPotion
{
    /// <summary>A potion slot left of the hotbar (left of the bone steed's slot when that mod is installed). Click it: energy is full.</summary>
    [BepInPlugin("gkenergypotion.tonic", "GK Energy Potion", "0.1.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static bool BlockGameInput;

        Rect _toolbar, _slot;
        float _nextMeasure, _flashUntil, _toastUntil;
        string _toast;
        bool _steedInstalled;

        // colours of the game's dark hotbar slots and parchment
        static readonly Color SlotEdge = Hex("17120D"), SlotFill = Hex("2E2924"), SlotRim = Hex("6C6253");
        static readonly Color Parch2 = Hex("F4EBD6"), Dark = Hex("3A2E22"), EnergyBlue = Hex("3E7FD6");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        void Awake()
        {
            Log = Logger;
            new Harmony("gkenergypotion.tonic").PatchAll();
            Log.LogInfo("GK Energy Potion 0.1.0 loaded.");
        }

        void Start() => _steedInstalled = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("gkbonesteed.mount");

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null && MainGame.me.save != null;

        void Update()
        {
            if (!InGame || !BaseGUI.all_guis_closed) { BlockGameInput = false; return; }
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            BlockGameInput = _slot.Contains(m);
        }

        void OnGUI()
        {
            if (!InGame || !BaseGUI.all_guis_closed) return;
            GUI.depth = -50;
            if (Time.unscaledTime >= _nextMeasure)
            {
                _nextMeasure = Time.unscaledTime + 1f;
                try { _toolbar = Hud.ScreenRectOf(GUIElements.me.hud.toolbar.keyboard.transform); } catch { _toolbar = Rect.zero; }
            }
            if (_toolbar.width < 10) { _slot = Rect.zero; return; }

            float k = Screen.height / 1080f;
            float size = Mathf.Round(_toolbar.height * 0.7f), gap = 14 * k;
            int slotsToLeft = _steedInstalled ? 2 : 1; // the bone steed's slot sits right next to the hotbar
            _slot = new Rect(_toolbar.x - slotsToLeft * (gap + size), _toolbar.y + (_toolbar.height - size) / 2f, size, size);
            DrawSlot(_slot, k);
            DrawToast(k);
        }

        void DrawSlot(Rect r, float k)
        {
            var player = MainGame.me.player;
            float energy = player.energy, max = MainGame.me.save.max_energy;
            bool full = energy >= max - 0.5f;
            bool hover = r.Contains(Event.current.mousePosition);
            bool flash = Time.unscaledTime < _flashUntil;

            Fill(r, flash ? EnergyBlue : SlotEdge);
            Fill(Inset(r, 3 * k), hover && !full ? Color.Lerp(SlotFill, SlotRim, 0.35f) : SlotFill);
            Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), SlotRim);

            // the flask, whole-pixel scaled so it stays crisp; bubbles rise slowly
            var tex = PotionArt.Get((int)(Time.unscaledTime * 4f));
            var area = Inset(r, 6 * k);
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / PotionArt.W, area.height / PotionArt.H)));
            var pr = new Rect(Mathf.Round(area.center.x - PotionArt.W * scale / 2f), Mathf.Round(area.center.y - PotionArt.H * scale / 2f), PotionArt.W * scale, PotionArt.H * scale);
            var old = GUI.color;
            GUI.color = full && !flash ? new Color(0.6f, 0.6f, 0.6f, 0.6f) : Color.white;
            GUI.DrawTexture(pr, tex);
            GUI.color = old;

            if (hover)
            {
                string tip = full ? "Energy tonic · you're already full of energy" : "Energy tonic · click to restore energy (" + Mathf.FloorToInt(energy) + "/" + Mathf.RoundToInt(max) + ")";
                Tooltip(new Vector2(r.x, r.y - 30 * k), tip, k);
            }

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                e.Use();
                Drink(full);
            }
        }

        void Drink(bool full)
        {
            var player = MainGame.me.player;
            if (full) { Toast("You're already full of energy."); return; }
            float gained = MainGame.me.save.max_energy - player.energy;
            player.energy = MainGame.me.save.max_energy;
            _flashUntil = Time.unscaledTime + 0.35f;
            try { EffectBubblesManager.ShowStackedEnergy(player, Mathf.Round(gained)); } catch { }
            try { Sounds.PlaySound("gui_item_pickup"); } catch { }
        }

        void Toast(string t) { _toast = t; _toastUntil = Time.unscaledTime + 2f; }

        void DrawToast(float k)
        {
            if (_toast == null || Time.unscaledTime >= _toastUntil) return;
            var st = S(Mathf.RoundToInt(14 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(_toast));
            var r = new Rect(Screen.width / 2f - size.x / 2f - 14 * k, _slot.y - 150 * k, size.x + 28 * k, 32 * k);
            Fill(r, new Color(0.1f, 0.08f, 0.06f, 0.85f));
            GUI.Label(r, _toast, st);
        }

        // ---------- small IMGUI helpers ----------
        static readonly Dictionary<Color, Texture2D> Tex = new Dictionary<Color, Texture2D>();
        static readonly Dictionary<string, GUIStyle> Styles = new Dictionary<string, GUIStyle>();

        static Rect Inset(Rect r, float d) => new Rect(r.x + d, r.y + d, r.width - 2 * d, r.height - 2 * d);

        static void Fill(Rect r, Color c)
        {
            if (!Tex.TryGetValue(c, out var t) || t == null)
            {
                t = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                t.SetPixel(0, 0, c); t.Apply(); Tex[c] = t;
            }
            GUI.DrawTexture(r, t);
        }

        static GUIStyle S(int size, Color c, FontStyle fs, TextAnchor a)
        {
            string key = size + "|" + c + "|" + fs + "|" + a;
            if (Styles.TryGetValue(key, out var st)) return st;
            st = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = fs, alignment = a, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            st.normal.textColor = c;
            Styles[key] = st;
            return st;
        }

        static void Tooltip(Vector2 at, string tip, float k)
        {
            var st = S(Mathf.RoundToInt(12 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(tip));
            var r = new Rect(at.x, at.y, size.x + 16 * k, 24 * k);
            if (r.x < 4) r.x = 4;
            Fill(r, SlotEdge);
            Fill(Inset(r, 1), Dark);
            GUI.Label(r, tip, st);
        }
    }

    /// <summary>Clicking the potion doesn't swing a tool or walk the Keeper.</summary>
    [HarmonyPatch]
    static class InputBlock
    {
        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKeyDown)), HarmonyPrefix]
        static bool KeyDown(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.GetKey)), HarmonyPrefix]
        static bool Key(GameKey key, ref bool __result)
        {
            if (!Plugin.BlockGameInput || (key != GameKey.LeftClick && key != GameKey.RightClick)) return true;
            __result = false; return false;
        }

        [HarmonyPatch(typeof(LazyInput), nameof(LazyInput.AnyClick)), HarmonyPrefix]
        static bool Click(ref bool __result) { if (!Plugin.BlockGameInput) return true; __result = false; return false; }
    }
}
