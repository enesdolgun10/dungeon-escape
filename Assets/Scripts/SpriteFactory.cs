using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Oyundaki tüm 16x16 pixel-art görselleri kodla üretir (GDD 3.1 - 3.2).
/// Taş grisi zemin, koyu mavi/gri duvar, kırmızı tehlikeler, altın/mavi etkileşim nesneleri.
/// Üretilen sprite'lar önbelleğe alınır; böylece her obje aynı dokuyu paylaşır.
/// </summary>
public static class SpriteFactory
{
    public const int PPU = 16;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // ---------------- Renk paleti ----------------
    public static readonly Color32 Clear = new Color32(0, 0, 0, 0);
    public static readonly Color32 Outline = Hex("#14121c");
    public static readonly Color32 Gold = Hex("#f2c14e");
    public static readonly Color32 GoldDark = Hex("#b07d1e");
    public static readonly Color32 GoldLight = Hex("#ffe49a");
    public static readonly Color32 Blue = Hex("#4d8bf0");
    public static readonly Color32 BlueDark = Hex("#2a4fa0");
    public static readonly Color32 BlueLight = Hex("#a8c8ff");
    public static readonly Color32 Red = Hex("#d6404a");
    public static readonly Color32 RedDark = Hex("#8e2433");
    public static readonly Color32 RedLight = Hex("#ff8a8a");
    public static readonly Color32 Cyan = Hex("#6ee6ff");
    public static readonly Color32 CyanDark = Hex("#2fa8d0");
    public static readonly Color32 Wood = Hex("#9a6236");
    public static readonly Color32 WoodDark = Hex("#64391f");
    public static readonly Color32 WoodLight = Hex("#c0844e");
    public static readonly Color32 Iron = Hex("#8a8fa8");
    public static readonly Color32 IronDark = Hex("#50546a");
    public static readonly Color32 IronLight = Hex("#c8ccdc");
    public static readonly Color32 Skin = Hex("#f0c8a0");
    public static readonly Color32 Green = Hex("#5ccf6a");
    public static readonly Color32 GreenDark = Hex("#2e8a3e");
    public static readonly Color32 Orange = Hex("#f08a3a");
    public static readonly Color32 Purple = Hex("#a767e0");

    public static Color32 Hex(string hex)
    {
        Color c;
        ColorUtility.TryParseHtmlString(hex, out c);
        return c;
    }

    public static Color KeyColor(int color)
    {
        return color == 1 ? (Color)Blue : color == 2 ? (Color)Red : (Color)Gold;
    }

    static Color32 Mul(Color32 c, float f)
    {
        return new Color32((byte)Mathf.Clamp(c.r * f, 0, 255), (byte)Mathf.Clamp(c.g * f, 0, 255), (byte)Mathf.Clamp(c.b * f, 0, 255), c.a);
    }

    // ---------------- Basit piksel tuvali ----------------
    public class PixelCanvas
    {
        public readonly int W, H;
        public readonly Color32[] Px;

        public PixelCanvas(int w = 16, int h = 16)
        {
            W = w; H = h; Px = new Color32[w * h];
        }

        public bool In(int x, int y) { return x >= 0 && y >= 0 && x < W && y < H; }
        public void Set(int x, int y, Color32 c) { if (In(x, y)) Px[y * W + x] = c; }
        public Color32 Get(int x, int y) { return In(x, y) ? Px[y * W + x] : Clear; }
        public void Fill(Color32 c) { for (int i = 0; i < Px.Length; i++) Px[i] = c; }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = y; j < y + h; j++)
                for (int i = x; i < x + w; i++) Set(i, j, c);
        }

        public void Circle(float cx, float cy, float r, Color32 c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r * r) Set(x, y, c);
                }
        }

        public void Line(int x0, int y0, int x1, int y1, Color32 c, int thick = 1)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                Rect(x0, y0, thick, thick, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        /// Opak piksellerin çevresine 1 piksellik kontur çizer.
        public void OutlineAll(Color32 c)
        {
            var add = new List<int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (Get(x, y).a != 0) continue;
                    if (Get(x - 1, y).a > 0 || Get(x + 1, y).a > 0 || Get(x, y - 1).a > 0 || Get(x, y + 1).a > 0)
                        add.Add(y * W + x);
                }
            foreach (int i in add) Px[i] = c;
        }

        /// Satır dizisinden çizim (y=0 en üst satır).
        public void FromStrings(string[] rows, Dictionary<char, Color32> pal, int ox = 0, int oy = 0, bool flipX = false)
        {
            for (int y = 0; y < rows.Length; y++)
            {
                string r = rows[y];
                for (int x = 0; x < r.Length; x++)
                {
                    Color32 c;
                    if (!pal.TryGetValue(r[x], out c)) continue;
                    int px = flipX ? (W - 1 - (x + ox)) : x + ox;
                    Set(px, y + oy, c);
                }
            }
        }

        public Texture2D ToTexture()
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            var flipped = new Color32[Px.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    flipped[(H - 1 - y) * W + x] = Px[y * W + x];
            tex.SetPixels32(flipped);
            tex.Apply();
            return tex;
        }

        public Sprite ToSprite(float ppu = PPU, Vector4 border = default(Vector4))
        {
            var tex = ToTexture();
            return Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect, border);
        }
    }

    static Sprite Cached(string key, System.Func<Sprite> make)
    {
        Sprite s;
        if (!cache.TryGetValue(key, out s) || s == null)
        {
            s = make();
            s.name = key;
            cache[key] = s;
        }
        return s;
    }

    static uint Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = 2166136261;
            h = (h ^ (uint)a) * 16777619;
            h = (h ^ (uint)b) * 16777619;
            h = (h ^ (uint)c) * 16777619;
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return h;
        }
    }

    // =====================================================================
    // ZEMİN ve DUVAR
    // =====================================================================
    public static Sprite Floor(int variant, bool shadow)
    {
        return Cached("floor" + variant + (shadow ? "s" : ""), () =>
        {
            var c = new PixelCanvas();
            Color32 mortar = Hex("#25242f");
            Color32[] tones = { Hex("#3b3a4a"), Hex("#413f51"), Hex("#464558"), Hex("#3e3d4e") };
            for (int row = 0; row < 2; row++)
            {
                int off = row == 0 ? 0 : 4 + (variant % 2) * 4;
                for (int s = -1; s < 3; s++)
                {
                    int x0 = s * 8 + off;
                    Color32 tone = tones[Hash(variant, row, s) % 4];
                    c.Rect(x0, row * 8, 8, 8, tone);
                    // kenar/derz çizgileri
                    for (int i = 0; i < 8; i++) { c.Set(x0 + 7, row * 8 + i, mortar); c.Set(x0 + i, row * 8 + 7, mortar); }
                    c.Set(x0, row * 8, Mul(tone, 1.15f));
                }
            }
            // rastgele lekeler
            for (int i = 0; i < 10; i++)
            {
                uint h = Hash(variant, i, 77);
                int x = (int)(h % 16), y = (int)((h >> 8) % 16);
                Color32 p = c.Get(x, y);
                if (p.r == mortar.r && p.g == mortar.g) continue;
                c.Set(x, y, Mul(p, (h >> 20) % 2 == 0 ? 0.82f : 1.18f));
            }
            if (shadow)
            {
                for (int y = 0; y < 4; y++)
                {
                    float f = 0.55f + y * 0.11f;
                    for (int x = 0; x < 16; x++) c.Set(x, y, Mul(c.Get(x, y), f));
                }
            }
            return c.ToSprite();
        });
    }

    /// face = altında zemin olan duvar (ön yüzü görünür). torch = meşale yuvası.
    /// Duvar karosu. mask bitleri: 1 = yukarıda zemin, 4 = solda zemin, 8 = sağda zemin,
    /// 16 = çevresinde (çapraz dahil) zemin var. Zemine değen duvarlar açık renkli taş kapakla,
    /// zemine bakan kenarları koyu çizgi ve ışık kenarıyla çizilir; böylece oda bölen ince
    /// duvarlar zeminden net biçimde ayrılır.
    public static Sprite Wall(bool face, int variant, int mask = 16)
    {
        return Cached("wall" + (face ? "f" : "t") + variant + "_" + mask, () =>
        {
            var c = new PixelCanvas();
            bool near = face || (mask & 16) != 0;
            if (!near)
            {
                // zemine değmeyen iç dolgu: aynı taş dokusu, daha koyu tonda (çukur gibi görünmesin)
                Color32 fill = Hex("#3a3e56"), fillLo = Hex("#2e3145"), fillHi = Hex("#444963");
                c.Fill(fill);
                for (int r = 0; r < 2; r++)
                {
                    int y0 = r * 8;
                    for (int x = 0; x < 16; x++) { c.Set(x, y0 + 7, fillLo); c.Set(x, y0, fillHi); }
                    int j = (r == 0 ? 3 : 7) + (variant % 2) * 4;
                    for (int k = j; k < 16; k += 8)
                        for (int y = y0; y < y0 + 7; y++) c.Set(k % 16, y, fillLo);
                }
                return c.ToSprite();
            }
            // taş kapak (duvarın üst yüzü)
            Color32 cap = Hex("#5a5f80"), capHi = Hex("#7a80a8"), capLo = Hex("#41455f"), edge = Hex("#0e0f17");
            c.Fill(cap);
            for (int r = 0; r < 2; r++)
            {
                int y0 = r * 8;
                for (int x = 0; x < 16; x++) c.Set(x, y0 + 7, capLo);
                int j = (r == 0 ? 3 : 7) + (variant % 2) * 4;
                for (int k = j; k < 16; k += 8)
                    for (int y = y0; y < y0 + 7; y++) c.Set(k % 16, y, capLo);
                for (int x = 0; x < 16; x++) c.Set(x, y0, Mul(cap, 1.12f));
            }
            for (int i = 0; i < 5; i++)
            {
                uint h = Hash(variant, i, 9);
                int x = (int)(h % 16), y = (int)((h >> 8) % 16);
                c.Set(x, y, Mul(c.Get(x, y), (h >> 20) % 2 == 0 ? 0.85f : 1.12f));
            }
            // zemine bakan kenarlar: koyu dış çizgi + ışık kenarı (ışık sol üstten)
            if ((mask & 1) != 0) for (int x = 0; x < 16; x++) { c.Set(x, 0, edge); c.Set(x, 1, capHi); }
            if ((mask & 4) != 0) for (int y = 0; y < 16; y++) { c.Set(0, y, edge); c.Set(1, y, capHi); }
            if ((mask & 8) != 0) for (int y = 0; y < 16; y++) { c.Set(15, y, edge); c.Set(14, y, capLo); }
            if (!face) return c.ToSprite();
            // ön yüz: tuğlalar
            Color32 brick = Hex("#474d6b"), brick2 = Hex("#3f4560"), mortar = Hex("#262a3d"), hi = Hex("#5a6185");
            int faceTop = 5;
            c.Rect(0, faceTop, 16, 11, brick);
            for (int x = 0; x < 16; x++) c.Set(x, faceTop - 1, Hex("#1c1e2c"));
            int rowH = 4;
            for (int r = 0; r * rowH + faceTop < 16; r++)
            {
                int y0 = faceTop + r * rowH;
                int off = (r % 2 == 0) ? 0 : 4;
                for (int x = 0; x < 16; x++) c.Set(x, y0 + rowH - 1, mortar);
                for (int bx = -8 + off; bx < 16; bx += 8)
                {
                    Color32 tone = (Hash(variant, r, bx) % 3 == 0) ? brick2 : brick;
                    c.Rect(bx + 1, y0, 7, rowH - 1, tone);
                    for (int i = 0; i < 6; i++) c.Set(bx + 1 + i, y0, hi);
                    for (int j = 0; j < rowH; j++) c.Set(bx, y0 + j, mortar);
                }
            }
            for (int x = 0; x < 16; x++) c.Set(x, 15, Hex("#181a26"));
            return c.ToSprite();
        });
    }

    public static Sprite TorchFlame(int frame)
    {
        return Cached("torch" + frame, () =>
        {
            var c = new PixelCanvas();
            // tutamak
            c.Rect(7, 9, 2, 5, WoodDark);
            c.Rect(6, 13, 4, 1, IronDark);
            c.Rect(6, 8, 4, 2, IronDark);
            // alev
            if (frame == 0)
            {
                c.Circle(8, 6, 2.6f, Orange);
                c.Rect(7, 2, 2, 3, Orange);
                c.Circle(8, 6.5f, 1.5f, Gold);
                c.Set(8, 5, GoldLight);
            }
            else
            {
                c.Circle(8, 6.2f, 2.3f, Orange);
                c.Rect(8, 1, 1, 4, Orange);
                c.Rect(7, 3, 1, 2, Orange);
                c.Circle(8, 6.5f, 1.4f, Gold);
                c.Set(7, 6, GoldLight);
            }
            return c.ToSprite();
        });
    }

    /// Yumuşak ışık halkası (meşale ve çıkış parıltısı için).
    public static Sprite Glow()
    {
        return Cached("glow", () =>
        {
            int n = 64;
            var c = new PixelCanvas(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    c.Set(x, y, new Color32(255, 255, 255, (byte)(a * 255)));
                }
            var tex = c.ToTexture();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n / 4f);
        });
    }

    // =====================================================================
    // KARAKTERLER
    // =====================================================================
    static readonly string[] BodyDown =
    {
        "................",
        "....00000000....",
        "...0HHHHHHHH0...",
        "...0HhHHHHhH0...",
        "...0HSSSSSSH0...",
        "...0SS0SS0SS0...",
        "...0SSSSSSSS0...",
        "....0SSSSSS0....",
        "...00TTTTTT00...",
        "..0STTtTTtTTS0..",
        "..0S0TTBBTT0S0..",
        "...00TTTTTT00...",
    };
    static readonly string[] BodyUp =
    {
        "................",
        "....00000000....",
        "...0HHHHHHHH0...",
        "...0HhHHHHhH0...",
        "...0HHHHHHHH0...",
        "...0HHHHHHHH0...",
        "...0HHHHHHHH0...",
        "....0HHHHHH0....",
        "...00TTTTTT00...",
        "..0STTTTTTTTS0..",
        "..0S0TTTTTT0S0..",
        "...00TTTTTT00...",
    };
    static readonly string[] BodySide =
    {
        "................",
        "....0000000.....",
        "...0HHHHHHH0....",
        "...0HhHHHHHH0...",
        "...0HHHSSSSS0...",
        "...0HHSSS0SS0...",
        "...0HSSSSSSSS0..",
        "....0SSSSSS00...",
        "....00TTTTT0....",
        "....0TTTTTST0...",
        "....0TTBBTST0...",
        "....00TTTTT0....",
    };
    static readonly string[][] LegsFront =
    {
        new[] { "....0LL00LL0....", "....0LL00LL0....", "....000..000....", "................" },
        new[] { "....0LL00LL0....", "....0LL0.000....", "....000.........", "................" },
        new[] { "....0LL00LL0....", "....000.0LL0....", ".........000....", "................" },
    };
    static readonly string[][] LegsSide =
    {
        new[] { ".....0LLLL0.....", ".....0LLLL0.....", ".....000000.....", "................" },
        new[] { "....0LL0LL0.....", "...0LL0..0LL0...", "...000....000...", "................" },
        new[] { ".....0LLLL0.....", "......0LL0......", "......0000......", "................" },
    };

    /// dir: 0=aşağı 1=yukarı 2=sağ 3=sol ; frame 0..2 ; guard: muhafız görünümü
    public static Sprite Character(bool guard, int dir, int frame)
    {
        return Cached((guard ? "guard" : "player") + dir + "_" + frame, () =>
        {
            var pal = new Dictionary<char, Color32>();
            pal['0'] = Outline;
            pal['S'] = Skin;
            if (guard)
            {
                pal['H'] = Hex("#7d8299"); pal['h'] = Hex("#b5bad0");
                pal['T'] = Red; pal['t'] = RedDark; pal['B'] = Gold;
                pal['L'] = Hex("#2d2f3d");
            }
            else
            {
                pal['H'] = Hex("#6b3f22"); pal['h'] = Hex("#8a5a34");
                pal['T'] = Blue; pal['t'] = BlueDark; pal['B'] = GoldDark;
                pal['L'] = Hex("#3a2c24");
            }
            var c = new PixelCanvas();
            string[] body = dir == 0 ? BodyDown : dir == 1 ? BodyUp : BodySide;
            string[] legs = (dir >= 2 ? LegsSide : LegsFront)[frame];
            bool flip = dir == 3;
            c.FromStrings(body, pal, 0, 0, flip);
            c.FromStrings(legs, pal, 0, 12, flip);
            if (guard)
            {
                // mızrak
                int sx = flip ? 2 : 13;
                if (dir == 1) sx = 2;
                for (int y = 2; y < 14; y++) c.Set(sx, y, WoodDark);
                c.Set(sx, 1, IronLight); c.Set(sx, 0, IronLight);
            }
            return c.ToSprite();
        });
    }

    // =====================================================================
    // NESNELER
    // =====================================================================
    public static Sprite Key(int color)
    {
        return Cached("key" + color, () =>
        {
            Color32 m = color == 1 ? Blue : color == 2 ? Red : Gold;
            Color32 d = color == 1 ? BlueDark : color == 2 ? RedDark : GoldDark;
            Color32 l = color == 1 ? BlueLight : color == 2 ? RedLight : GoldLight;
            var c = new PixelCanvas();
            c.Circle(5, 8, 3.6f, m);
            c.Circle(5, 8, 1.5f, Clear);
            c.Rect(8, 7, 6, 2, m);
            c.Rect(11, 9, 1, 2, m);
            c.Rect(13, 9, 1, 3, m);
            c.Set(3, 6, l); c.Set(4, 5, l); c.Set(9, 7, l); c.Set(10, 7, l);
            c.Set(6, 11, d); c.Set(7, 10, d); c.Rect(8, 8, 6, 1, d);
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    public static Sprite Crystal(int frame)
    {
        return Cached("crystal" + frame, () =>
        {
            var c = new PixelCanvas();
            int cx = 8, top = 3, mid = 7, bot = 13;
            for (int y = top; y <= bot; y++)
            {
                int hw = y <= mid ? (y - top) + 1 : (bot - y) * 4 / 6 + 1;
                for (int x = cx - hw; x < cx + hw; x++)
                    c.Set(x, y, x < cx ? Cyan : CyanDark);
            }
            for (int x = cx - 4; x < cx + 4; x++) c.Set(x, mid, Hex("#b8f6ff"));
            c.Set(6, 5, Color.white); c.Set(7, 4, Color.white);
            c.OutlineAll(Hex("#0e3a4a"));
            if (frame == 1)
            {
                c.Set(12, 3, Color.white); c.Set(12, 2, Color.white); c.Set(11, 3, Color.white); c.Set(13, 3, Color.white); c.Set(12, 4, Color.white);
            }
            return c.ToSprite();
        });
    }

    public static Sprite Potion()
    {
        return Cached("potion", () =>
        {
            var c = new PixelCanvas();
            Color32 glass = Hex("#cfe3f0");
            c.Rect(7, 2, 2, 2, WoodLight);
            c.Rect(7, 4, 2, 2, glass);
            c.Circle(8, 10, 4.6f, glass);
            c.Circle(8, 10.4f, 3.7f, Red);
            c.Rect(5, 7, 6, 2, glass);
            c.Circle(8, 10.4f, 3.7f, Red);
            c.Rect(4, 8, 8, 1, RedLight);
            c.Set(6, 9, Color.white); c.Set(6, 10, RedLight);
            c.Set(10, 12, RedDark); c.Set(9, 13, RedDark);
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    public static Sprite Box()
    {
        return Cached("box", () =>
        {
            var c = new PixelCanvas();
            c.Rect(1, 1, 14, 14, Wood);
            c.Rect(1, 1, 14, 2, WoodLight);
            c.Rect(1, 13, 14, 2, WoodDark);
            c.Rect(1, 1, 2, 14, WoodDark);
            c.Rect(13, 1, 2, 14, WoodDark);
            c.Rect(1, 1, 14, 1, WoodLight);
            c.Line(3, 3, 12, 12, WoodDark, 1);
            c.Line(12, 3, 3, 12, WoodDark, 1);
            c.Line(4, 3, 12, 11, WoodLight, 1);
            c.Set(2, 2, IronLight); c.Set(13, 2, IronLight); c.Set(2, 13, IronLight); c.Set(13, 13, IronLight);
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    public static Sprite Plate(int group, bool pressed)
    {
        return Cached("plate" + group + pressed, () =>
        {
            Color32 col = group == 2 ? Orange : Green;
            var c = new PixelCanvas();
            Color32 slab = pressed ? Hex("#4d5066") : Hex("#6b6f86");
            c.Rect(2, 2, 12, 12, slab);
            if (!pressed)
            {
                c.Rect(2, 2, 12, 1, Hex("#8e92aa")); c.Rect(2, 2, 1, 12, Hex("#8e92aa"));
                c.Rect(2, 13, 12, 1, Hex("#3d4052")); c.Rect(13, 2, 1, 12, Hex("#3d4052"));
                c.Rect(5, 5, 6, 6, Mul(col, 0.55f));
            }
            else
            {
                c.Rect(2, 2, 12, 1, Hex("#2c2e3c")); c.Rect(2, 2, 1, 12, Hex("#2c2e3c"));
                c.Rect(5, 5, 6, 6, col);
                c.Rect(6, 6, 2, 1, Color.white);
            }
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    /// state: 0 = kapalı, 1 = uyarı, 2 = açık (hasar verir)
    public static Sprite Spikes(int state)
    {
        return Cached("spike" + state, () =>
        {
            var c = new PixelCanvas();
            c.Rect(1, 1, 14, 14, Hex("#2f2e3b"));
            c.Rect(1, 1, 14, 1, Hex("#3d3c4c"));
            int[] pos = { 3, 7, 11 };
            foreach (int py in pos)
                foreach (int px in pos)
                {
                    if (state == 0)
                    {
                        c.Rect(px, py + 1, 2, 2, Hex("#121118"));
                    }
                    else if (state == 1)
                    {
                        c.Rect(px, py + 1, 2, 2, RedDark);
                        c.Set(px, py + 1, Red);
                    }
                    else
                    {
                        // sivri diken
                        c.Rect(px - 1, py + 2, 4, 1, IronDark);
                        c.Rect(px, py, 2, 2, IronLight);
                        c.Rect(px, py + 2, 2, 1, Iron);
                        c.Set(px, py - 1, Color.white);
                        c.Set(px + 1, py, Iron);
                    }
                }
            if (state == 2)
            {
                // kırmızı tehlike çerçevesi
                for (int i = 1; i < 15; i++) { c.Set(i, 1, RedDark); c.Set(i, 14, RedDark); c.Set(1, i, RedDark); c.Set(14, i, RedDark); }
            }
            return c.ToSprite();
        });
    }

    /// Kilitli kapı. color: 0 altın 1 mavi 2 kırmızı
    public static Sprite Door(int color, bool open)
    {
        return Cached("door" + color + open, () =>
        {
            Color32 k = color == 1 ? Blue : color == 2 ? Red : Gold;
            Color32 kd = color == 1 ? BlueDark : color == 2 ? RedDark : GoldDark;
            var c = new PixelCanvas();
            c.Fill(Hex("#2a2b3a"));
            if (open)
            {
                c.Rect(2, 0, 12, 16, Hex("#1a1922"));
                c.Rect(2, 0, 2, 16, Wood);
                c.Rect(2, 0, 1, 16, WoodDark);
                c.Rect(0, 0, 2, 16, kd);
                c.Rect(14, 0, 2, 16, kd);
                return c.ToSprite();
            }
            c.Rect(0, 0, 16, 16, kd);
            c.Rect(1, 1, 14, 15, Wood);
            for (int x = 4; x < 15; x += 4) c.Rect(x, 1, 1, 15, WoodDark);
            c.Rect(1, 1, 14, 1, WoodLight);
            c.Rect(1, 3, 14, 2, IronDark);
            c.Rect(1, 11, 14, 2, IronDark);
            for (int x = 2; x < 15; x += 3) { c.Set(x, 3, IronLight); c.Set(x, 11, IronLight); }
            // kilit
            c.Rect(5, 6, 6, 5, k);
            c.Rect(5, 6, 6, 1, Mul(k, 1.25f));
            c.Rect(7, 7, 2, 2, Outline);
            c.Rect(7, 9, 2, 1, Outline);
            c.Rect(5, 10, 6, 1, kd);
            return c.ToSprite();
        });
    }

    /// Plaka veya kol ile açılan demir parmaklıklı geçit. kind: 1/2 plaka grubu, 3 kol
    public static Sprite Gate(int kind, bool open)
    {
        return Cached("gate" + kind + open, () =>
        {
            Color32 accent = kind == 3 ? Purple : kind == 2 ? Orange : Green;
            var c = new PixelCanvas();
            if (open)
            {
                c.Rect(0, 0, 16, 3, IronDark);
                c.Rect(0, 0, 16, 1, Iron);
                for (int x = 1; x < 16; x += 3) c.Rect(x, 3, 1, 2, Iron);
                c.Rect(6, 1, 4, 1, accent);
                c.Rect(0, 15, 16, 1, Hex("#22222c"));
                return c.ToSprite();
            }
            for (int x = 1; x < 16; x += 3)
            {
                c.Rect(x, 0, 2, 16, IronDark);
                c.Rect(x, 0, 1, 16, Iron);
                c.Set(x, 15, IronLight);
            }
            c.Rect(0, 1, 16, 2, IronDark); c.Rect(0, 1, 16, 1, IronLight);
            c.Rect(0, 12, 16, 2, IronDark); c.Rect(0, 12, 16, 1, Iron);
            c.Rect(6, 6, 4, 4, accent);
            c.Rect(6, 6, 4, 1, Mul(accent, 1.3f));
            return c.ToSprite();
        });
    }

    public static Sprite Lever(bool on)
    {
        return Cached("lever" + on, () =>
        {
            var c = new PixelCanvas();
            c.Rect(3, 11, 10, 4, Hex("#5b5f78"));
            c.Rect(3, 11, 10, 1, Hex("#8e92aa"));
            c.Rect(6, 10, 4, 2, IronDark);
            if (on) { c.Line(8, 10, 12, 4, WoodDark, 2); c.Circle(12.5f, 3.5f, 2.2f, Green); c.Set(12, 2, Color.white); }
            else { c.Line(7, 10, 3, 4, WoodDark, 2); c.Circle(3.5f, 3.5f, 2.2f, Purple); c.Set(3, 2, Color.white); }
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    public static Sprite Sign()
    {
        return Cached("sign", () =>
        {
            var c = new PixelCanvas();
            c.Rect(7, 9, 2, 6, WoodDark);
            c.Rect(2, 2, 12, 8, Wood);
            c.Rect(2, 2, 12, 1, WoodLight);
            c.Rect(2, 9, 12, 1, WoodDark);
            c.Rect(4, 4, 8, 1, WoodDark);
            c.Rect(4, 6, 6, 1, WoodDark);
            c.Rect(7, 3, 2, 1, GoldLight);
            c.OutlineAll(Outline);
            return c.ToSprite();
        });
    }

    public static Sprite Exit()
    {
        return Cached("exit", () =>
        {
            var c = new PixelCanvas();
            c.Rect(1, 1, 14, 14, Hex("#0d0c12"));
            Color32[] steps = { Hex("#6a6a80"), Hex("#56566a"), Hex("#444456"), Hex("#333342"), Hex("#25242f") };
            for (int i = 0; i < steps.Length; i++)
            {
                int y = 12 - i * 2;
                c.Rect(2 + i, y, 12 - i * 2, 2, steps[i]);
                c.Rect(2 + i, y, 12 - i * 2, 1, Mul(steps[i], 1.25f));
            }
            for (int i = 0; i < 16; i++) { c.Set(i, 0, Gold); c.Set(i, 15, GoldDark); c.Set(0, i, Gold); c.Set(15, i, GoldDark); }
            return c.ToSprite();
        });
    }

    // =====================================================================
    // ARAYÜZ (UI)
    // =====================================================================
    static readonly string[] HeartRows =
    {
        "................",
        "................",
        "..0000...0000...",
        ".0RRRR0.0RRRR0..",
        "0RWWRRR0RRRRRR0.",
        "0RWRRRRRRRRRRR0.",
        "0RRRRRRRRRRRRR0.",
        "0RRRRRRRRRRRRR0.",
        ".0RRRRRRRRRRR0..",
        "..0RRRRRRRRR0...",
        "...0RRRRRRR0....",
        "....0RRRRR0.....",
        ".....0RRR0......",
        "......0R0.......",
        ".......0........",
        "................",
    };

    public static Sprite Heart(bool full)
    {
        return Cached("heart" + full, () =>
        {
            var pal = new Dictionary<char, Color32>();
            pal['0'] = Outline;
            pal['R'] = full ? Red : Hex("#3a3a4a");
            pal['W'] = full ? RedLight : Hex("#55556a");
            var c = new PixelCanvas();
            c.FromStrings(HeartRows, pal, 1, 0);
            return c.ToSprite();
        });
    }

    /// 9-dilimli düğme / panel sprite'ı. style: 0 altın düğme, 1 koyu panel, 2 gri (kilitli) düğme, 3 slider arka plan
    public static Sprite UIBox(int style)
    {
        return Cached("ui" + style, () =>
        {
            Color32 fill, hi, lo, edge;
            switch (style)
            {
                case 0: fill = Hex("#d99a32"); hi = Hex("#f5c862"); lo = Hex("#9c6a1a"); edge = Hex("#2a1a0a"); break;
                case 2: fill = Hex("#5a5c6e"); hi = Hex("#74768a"); lo = Hex("#3e4050"); edge = Hex("#15161e"); break;
                case 3: fill = Hex("#15161f"); hi = Hex("#0d0e14"); lo = Hex("#2c2e40"); edge = Hex("#0a0a10"); break;
                default: fill = Hex("#1c1e2d"); hi = Hex("#3a3e58"); lo = Hex("#111220"); edge = Hex("#07070c"); break;
            }
            var c = new PixelCanvas();
            c.Fill(fill);
            c.Rect(1, 1, 14, 2, hi);
            c.Rect(1, 13, 14, 2, lo);
            for (int i = 0; i < 16; i++) { c.Set(i, 0, edge); c.Set(i, 15, edge); c.Set(0, i, edge); c.Set(15, i, edge); }
            c.Set(0, 0, Clear); c.Set(15, 0, Clear); c.Set(0, 15, Clear); c.Set(15, 15, Clear);
            return c.ToSprite(PPU, new Vector4(4, 4, 4, 4));
        });
    }

    public static Sprite Pixel()
    {
        return Cached("pixel", () =>
        {
            var c = new PixelCanvas(2, 2);
            c.Fill(new Color32(255, 255, 255, 255));
            return c.ToSprite(2);
        });
    }

    public static Sprite Vignette()
    {
        return Cached("vignette", () =>
        {
            int n = 128;
            var c = new PixelCanvas(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d)) * 0.85f;
                    c.Set(x, y, new Color32(0, 0, 0, (byte)(a * 255)));
                }
            var tex = c.ToTexture();
            tex.filterMode = FilterMode.Bilinear;
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        });
    }
}
