using System.Collections.Generic;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace GKEnergyPotion
{
    /// <summary>
    /// Two potion slots left of the hotbar (left of the bone steed's slot when that mod is installed):
    /// the blue energy tonic, and the red health tonic to its left. Click one and that bar is full.
    /// </summary>
    [BepInPlugin("gkenergypotion.tonic", "GK Potions", "0.2.0")]
    public class Plugin : BaseUnityPlugin
    {
        public static ManualLogSource Log;
        public static bool BlockGameInput;

        /// <summary>One clickable tonic: what it shows, what it reads and what it fills.</summary>
        class Tonic
        {
            public string Title, What;
            public PotionArt.Brew Brew;
            public Color Flash;
            public System.Func<float> Current, Max;
            public System.Action<float> SetTo;
            public System.Action<WorldGameObject, float> Bubble;
            public Rect Slot;
            public float FlashUntil;
        }

        readonly List<Tonic> _tonics = new List<Tonic>();
        Rect _toolbar;
        float _nextMeasure, _toastUntil;
        string _toast;
        float _toastY;
        bool _steedInstalled;

        // colours of the game's dark hotbar slots and parchment
        static readonly Color SlotEdge = Hex("17120D"), SlotFill = Hex("2E2924"), SlotRim = Hex("6C6253");
        static readonly Color Parch2 = Hex("F4EBD6"), Dark = Hex("3A2E22");

        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        void Awake()
        {
            Log = Logger;
            // nearest the hotbar first
            _tonics.Add(new Tonic
            {
                Title = "Energy tonic", What = "energy", Brew = PotionArt.Energy, Flash = Hex("3E7FD6"),
                Current = () => MainGame.me.player.energy, Max = () => MainGame.me.save.max_energy,
                SetTo = v => MainGame.me.player.energy = v,
                Bubble = (p, n) => EffectBubblesManager.ShowStackedEnergy(p, n),
            });
            _tonics.Add(new Tonic
            {
                Title = "Health tonic", What = "health", Brew = PotionArt.Health, Flash = Hex("C8322B"),
                Current = () => MainGame.me.player.hp, Max = () => MainGame.me.save.max_hp,
                SetTo = v => MainGame.me.player.hp = v,
                Bubble = (p, n) => EffectBubblesManager.ShowStackedHP(p, n),
            });
            new Harmony("gkenergypotion.tonic").PatchAll();
            Log.LogInfo("GK Potions 0.2.0 loaded (energy and health tonics).");
        }

        void Start() => _steedInstalled = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("gkbonesteed.mount");

        static bool InGame => MainGame.game_started && MainGame.me != null && MainGame.me.player != null && MainGame.me.save != null;

        void Update()
        {
            if (!InGame || !BaseGUI.all_guis_closed) { BlockGameInput = false; return; }
            var m = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            BlockGameInput = _tonics.Exists(t => t.Slot.Contains(m));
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
            if (_toolbar.width < 10) { foreach (var t in _tonics) t.Slot = Rect.zero; return; }

            float k = Mathf.Max(1, Mathf.Min(Screen.height / 1080, Screen.width / 1280)); // like the game's HUD: same pixel size up to 1440p
            Hud.Slots(_toolbar, k, out float size, out float gap);
            int skip = _steedInstalled ? 1 : 0; // the bone steed's slot sits right next to the hotbar
            for (int i = 0; i < _tonics.Count; i++)
            {
                var t = _tonics[i];
                t.Slot = new Rect(_toolbar.x - (skip + i + 1) * (gap + size), _toolbar.y + (_toolbar.height - size) / 2f, size, size);
                DrawSlot(t, k);
            }
            _toastY = _toolbar.y - 150 * k;
            DrawToast(k);
        }

        void DrawSlot(Tonic t, float k)
        {
            var r = t.Slot;
            float cur = t.Current(), max = t.Max();
            bool full = cur >= max - 0.5f;
            bool hover = r.Contains(Event.current.mousePosition);
            bool flash = Time.unscaledTime < t.FlashUntil;

            Fill(r, flash ? t.Flash : SlotEdge);
            Fill(Inset(r, 3 * k), hover && !full ? Color.Lerp(SlotFill, SlotRim, 0.35f) : SlotFill);
            Fill(new Rect(r.x + 3 * k, r.y + 3 * k, r.width - 6 * k, 2 * k), SlotRim);

            // the flask, whole-pixel scaled so it stays crisp; bubbles rise slowly
            var tex = PotionArt.Get(t.Brew, (int)(Time.unscaledTime * 4f));
            var area = Inset(r, 6 * k);
            float scale = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / PotionArt.W, area.height / PotionArt.H)));
            var pr = new Rect(Mathf.Round(area.center.x - PotionArt.W * scale / 2f), Mathf.Round(area.center.y - PotionArt.H * scale / 2f), PotionArt.W * scale, PotionArt.H * scale);
            var old = GUI.color;
            GUI.color = full && !flash ? new Color(0.6f, 0.6f, 0.6f, 0.6f) : Color.white;
            GUI.DrawTexture(pr, tex);
            GUI.color = old;

            if (hover)
            {
                string tip = full ? t.Title + " · your " + t.What + " is already full"
                                  : t.Title + " · click to restore " + t.What + " (" + Mathf.FloorToInt(cur) + "/" + Mathf.RoundToInt(max) + ")";
                Tooltip(new Vector2(r.x, r.y - 30 * k), tip, k);
            }

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && r.Contains(e.mousePosition))
            {
                e.Use();
                Drink(t, full);
            }
        }

        void Drink(Tonic t, bool full)
        {
            if (full) { Toast("Your " + t.What + " is already full."); return; }
            var player = MainGame.me.player;
            float gained = t.Max() - t.Current();
            t.SetTo(t.Max());
            t.FlashUntil = Time.unscaledTime + 0.35f;
            try { t.Bubble(player, Mathf.Round(gained)); } catch { }
            try { Sounds.PlaySound("gui_item_pickup"); } catch { }
        }

        void Toast(string t) { _toast = t; _toastUntil = Time.unscaledTime + 2f; }

        void DrawToast(float k)
        {
            if (_toast == null || Time.unscaledTime >= _toastUntil) return;
            var st = S(Mathf.RoundToInt(14 * k), Parch2, FontStyle.Bold, TextAnchor.MiddleCenter);
            var size = st.CalcSize(new GUIContent(_toast));
            var r = new Rect(Screen.width / 2f - size.x / 2f - 14 * k, _toastY, size.x + 28 * k, 32 * k);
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
            r.x = Mathf.Max(4, Mathf.Min(r.x, Screen.width - r.width - 4));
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
