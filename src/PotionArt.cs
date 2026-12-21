using System.Collections.Generic;
using UnityEngine;

namespace GKEnergyPotion
{
    /// <summary>A round-bellied tonic flask (blue energy or red health), drawn in code as pixel art (no image files to ship).</summary>
    public static class PotionArt
    {
        public const int W = 18, H = 22, Frames = 4;

        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Line = C("1B1410"), Cork = C("8A5A33"), CorkHi = C("B07A4A"), CorkSh = C("5E3B20");
        static readonly Color32 Glass = C("9FB4B8"), GlassSh = C("6E8487"), Shine = C("F2FAFF");
        /// <summary>Liquid colours: main, surface highlight, deep shade, bubbles.</summary>
        public struct Brew { public Color32 Liquid, Hi, Dk, Bubble; public string Name;
            public Brew(string name, string liquid, string hi, string dk, string bubble) { Name = name; Liquid = C(liquid); Hi = C(hi); Dk = C(dk); Bubble = C(bubble); } }

        // the same blue as the game's energy bar, and the red of its health bar
        public static readonly Brew Energy = new Brew("energy", "3E7FD6", "7EC0FF", "23508F", "CFE9FF");
        public static readonly Brew Health = new Brew("health", "C8322B", "F0766B", "7E1A16", "FFD0C8");
        static readonly Color32 Label = C("E9DCBF"), LabelSh = C("CDBB94"), Rune = C("8A3B12");

        static Color32 C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        /// <param name="frame">0..Frames-1: bubbles rise and the surface sloshes.</param>
        public static Texture2D Get(Brew brew, int frame)
        {
            frame = ((frame % Frames) + Frames) % Frames;
            string key = brew.Name + frame;
            if (Cache.TryGetValue(key, out var t) && t != null) return t;
            var px = new Color32[W * H];
            void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[(H - 1 - y) * W + x] = c; }
            Color32 Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? px[(H - 1 - y) * W + x] : Clear;

            // body: a circle, centre (9,14), radius 7.5; neck above it
            float cx = 8.5f, cy = 13.5f, r = 7.4f;
            int surface = 9 + (frame == 1 ? 1 : frame == 3 ? -0 : 0); // liquid line (y grows downwards)
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy > r * r) continue;
                    int wave = (frame % 2 == 0) ? ((x / 3) % 2) : (((x + 2) / 3) % 2);
                    if (y > surface + wave) Set(x, y, dx > 3.5f || dy > 5.5f ? brew.Dk : brew.Liquid);
                    else if (y == surface + wave) Set(x, y, brew.Hi);
                    else Set(x, y, Glass);
                }
            // neck and lip
            for (int y = 3; y < 7; y++) for (int x = 7; x <= 10; x++) Set(x, y, x == 10 ? GlassSh : Glass);
            for (int x = 6; x <= 11; x++) Set(x, 3, GlassSh);
            // cork
            for (int y = 0; y < 3; y++) for (int x = 7; x <= 10; x++) Set(x, y, y == 0 ? CorkHi : x == 10 ? CorkSh : Cork);
            // parchment label with a little rune
            for (int y = 13; y <= 16; y++) for (int x = 5; x <= 12; x++) Set(x, y, y == 16 ? LabelSh : Label);
            Set(8, 14, Rune); Set(9, 14, Rune); Set(8, 15, Rune); Set(7, 14, Rune); Set(10, 15, Rune);
            // glass shine on the upper left of the belly
            Set(4, 10, Shine); Set(4, 11, Shine); Set(5, 9, Shine); Set(3, 13, Shine);
            Set(8, 4, Shine);
            // bubbles rising, one step per frame
            int[] bx = { 11, 6, 13 };
            for (int i = 0; i < bx.Length; i++)
            {
                int by = 19 - ((frame + i * 2) % Frames) * 2 - i;
                if (by > surface + 1 && Get(bx[i], by).a > 0 && (by < 13 || by > 16 || bx[i] > 12 || bx[i] < 5)) Set(bx[i], by, brew.Bubble);
            }
            // outline round everything
            var shape = (Color32[])px.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (shape[(H - 1 - y) * W + x].a > 0) continue;
                    bool edge = false;
                    for (int oy = -1; oy <= 1 && !edge; oy++)
                        for (int ox = -1; ox <= 1 && !edge; ox++)
                        {
                            if (ox != 0 && oy != 0) continue;
                            int nx = x + ox, ny = y + oy;
                            if (nx >= 0 && ny >= 0 && nx < W && ny < H && shape[(H - 1 - ny) * W + nx].a > 0) edge = true;
                        }
                    if (edge) px[(H - 1 - y) * W + x] = Line;
                }

            t = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            t.SetPixels32(px);
            t.Apply();
            Cache[key] = t;
            return t;
        }
    }
}
