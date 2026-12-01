using UnityEngine;

// Generates all in-game pixel art at runtime, so nothing depends on third-party licences.
// Tiles, the drill pod and the surface station are drawn at 32px with 32 pixels per world unit,
// so one tile is still exactly one world unit.
public static class TileArt
{
    public const int Size = 32;      // tile and pod size in pixels
    public const int StationW = 160; // station size in pixels (5 x 5.5 world units)
    public const int StationH = 176;

    // HUD icon path for each ore (63-64px icons, used at UI size only).
    static readonly System.Collections.Generic.Dictionary<TileType, string> IconPaths =
        new System.Collections.Generic.Dictionary<TileType, string>
    {
        { TileType.Copper, "Icons/copper" },
        { TileType.Silver, "Icons/silver" },
        { TileType.Gold,   "Icons/gold" },
        { TileType.Gem,    "Icons/diamond" },
    };

    public static System.Collections.Generic.Dictionary<TileType, Sprite> BuildSprites()
    {
        var dict = new System.Collections.Generic.Dictionary<TileType, Sprite>();
        foreach (TileType t in System.Enum.GetValues(typeof(TileType)))
        {
            if (t == TileType.Air) continue;
            dict[t] = MakeTile(t, 1000 + (int)t * 37);
        }
        return dict;
    }

    // Colour multiplied onto a tile's sprite. White means no tint.
    public static Color Tint(TileType t) => Color.white;

    public static Texture2D IconTexture(TileType t)
    {
        if (!IconPaths.TryGetValue(t, out string path)) return null;
        return Resources.Load<Texture2D>(path);
    }

    // ---------- Tiles ----------

    static Sprite MakeTile(TileType t, int seed)
    {
        var c = new Canvas(Size, Size);
        Color baseC = TileData.BaseColor(t);
        Color dark = Shade(baseC, 0.72f);
        Color light = Shade(baseC, 1.18f);

        // Rock grain: 2x2 blocks mixed with single-pixel noise.
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float n = 0.6f * Hash(x / 2, y / 2, seed) + 0.4f * Hash(x, y, seed + 7);
                c.Set(x, y, Color.Lerp(dark, light, n));
            }

        switch (t)
        {
            case TileType.Lava: PaintLava(c, seed); break;
            case TileType.Barrier: PaintBarrier(c); break;
            case TileType.Bedrock: PaintBedrock(c, baseC); break;
            case TileType.Gem: PaintGems(c, seed); break;
            case TileType.Silver: PaintNuggets(c, seed, Color.white, new Color(0.78f, 0.82f, 0.88f), 6, true); break;
            case TileType.Copper: PaintNuggets(c, seed, new Color(0.95f, 0.55f, 0.25f), new Color(0.62f, 0.30f, 0.12f), 5, false); break;
            case TileType.Gold: PaintNuggets(c, seed, new Color(1f, 0.86f, 0.28f), new Color(0.75f, 0.52f, 0.12f), 5, false); break;
            default: PaintCracks(c, seed, dark); break;
        }

        if (t != TileType.Lava && t != TileType.Barrier)
            Bevel(c, light, dark);

        // Thin dark edge so neighbouring tiles read as separate blocks.
        c.Outline(0, 0, Size, Size, Shade(baseC, 0.42f));

        return c.ToSprite(Size);
    }

    static void PaintCracks(Canvas c, int seed, Color dark)
    {
        var rng = new System.Random(seed);
        for (int k = 0; k < 2; k++)
        {
            int x = rng.Next(4, Size - 4), y = rng.Next(4, Size - 4);
            for (int s = 0; s < 9; s++)
            {
                c.Set(x, y, Shade(dark, 0.7f));
                x = Mathf.Clamp(x + rng.Next(-1, 2), 2, Size - 3);
                y = Mathf.Clamp(y + rng.Next(-1, 2), 2, Size - 3);
            }
        }
    }

    static void PaintBedrock(Canvas c, Color baseC)
    {
        Color line = Shade(baseC, 1.6f);
        for (int i = 0; i < Size; i += 6)
            for (int j = 0; j < Size; j++)
            {
                c.Set(i, j, line);
                c.Set(j, i, line);
            }
    }

    static void PaintLava(Canvas c, int seed)
    {
        // Molten base with bright veins and a dark crust along the top.
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float n = Hash(x / 3, y / 3, seed);
                c.Set(x, y, Color.Lerp(new Color(0.78f, 0.22f, 0.05f), new Color(1f, 0.5f, 0.12f), n));
            }
        var rng = new System.Random(seed);
        for (int k = 0; k < 3; k++)
        {
            int x = rng.Next(0, Size), y = rng.Next(4, Size - 4);
            for (int s = 0; s < 14; s++)
            {
                c.Set(x, y, new Color(1f, 0.9f, 0.4f));
                c.Set(x, y + 1, new Color(1f, 0.7f, 0.2f));
                x = Mathf.Clamp(x + rng.Next(0, 2), 0, Size - 1);
                y = Mathf.Clamp(y + rng.Next(-1, 2), 2, Size - 3);
            }
        }
        for (int x = 0; x < Size; x++)
        {
            int depth = 2 + (int)(Hash(x, 0, seed) * 3f);
            for (int y = Size - depth; y < Size; y++) c.Set(x, y, new Color(0.22f, 0.07f, 0.03f));
        }
    }

    static void PaintBarrier(Canvas c)
    {
        // Steel plate with a hazard band and rivets.
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                c.Set(x, y, Color.Lerp(new Color(0.40f, 0.42f, 0.46f), new Color(0.56f, 0.58f, 0.62f), (float)y / Size));
        for (int y = 12; y < 20; y++)
            for (int x = 0; x < Size; x++)
            {
                bool stripe = ((x + y) / 3) % 2 == 0;
                c.Set(x, y, stripe ? new Color(0.98f, 0.78f, 0.12f) : new Color(0.12f, 0.12f, 0.12f));
            }
        Color rivet = new Color(0.22f, 0.23f, 0.26f), glint = new Color(0.85f, 0.86f, 0.9f);
        foreach (var p in new[] { new Vector2Int(3, 3), new Vector2Int(28, 3), new Vector2Int(3, 28), new Vector2Int(28, 28) })
        {
            c.Rect(p.x - 1, p.y - 1, 3, 3, rivet);
            c.Set(p.x - 1, p.y, glint);
        }
        c.Outline(0, 0, Size, Size, new Color(0.15f, 0.15f, 0.17f));
    }

    static void PaintGems(Canvas c, int seed)
    {
        var rng = new System.Random(seed);
        for (int k = 0; k < 3; k++)
        {
            int cx = rng.Next(6, Size - 6), cy = rng.Next(6, Size - 6);
            // Diamond-shaped crystal: wide in the middle, narrowing to points.
            for (int dy = -4; dy <= 4; dy++)
            {
                int half = 3 - Mathf.Abs(dy) / 2;
                for (int dx = -half; dx <= half; dx++)
                {
                    float shade = dx < 0 ? 1.1f : 0.85f;
                    c.Set(cx + dx, cy + dy, Shade(new Color(0.35f, 0.9f, 0.95f), shade));
                }
            }
            c.Set(cx - 1, cy + 2, Color.white);
            c.Set(cx - 2, cy + 1, new Color(0.8f, 1f, 1f));
        }
    }

    static void PaintNuggets(Canvas c, int seed, Color ore, Color oreShadow, int count, bool crystalline)
    {
        var rng = new System.Random(seed + 3);
        for (int k = 0; k < count; k++)
        {
            int cx = rng.Next(4, Size - 4), cy = rng.Next(4, Size - 4);
            if (crystalline)
            {
                // Silver: small bright flakes with a sparkle.
                c.Set(cx, cy, ore); c.Set(cx + 1, cy, ore); c.Set(cx, cy + 1, ore);
                c.Set(cx + 1, cy + 1, Color.white);
                c.Set(cx - 1, cy + 1, oreShadow);
                continue;
            }
            // Nugget: a rounded 4x3 blob with a highlight top-left and shadow bottom-right.
            c.Rect(cx - 1, cy - 1, 4, 3, oreShadow);
            c.Rect(cx - 1, cy, 4, 2, ore);
            c.Set(cx - 1, cy + 1, ore);
            c.Set(cx + 2, cy, oreShadow);
            c.Set(cx, cy + 1, Shade(ore, 1.25f));
            c.Set(cx + 1, cy + 1, Shade(ore, 1.35f));
        }
    }

    static void Bevel(Canvas c, Color light, Color dark)
    {
        for (int x = 1; x < Size - 1; x++)
        {
            c.Set(x, Size - 2, Color.Lerp(c.Get(x, Size - 2), light, 0.45f));
            c.Set(x, 1, Color.Lerp(c.Get(x, 1), dark, 0.45f));
        }
        for (int y = 1; y < Size - 1; y++)
        {
            c.Set(1, y, Color.Lerp(c.Get(1, y), light, 0.35f));
            c.Set(Size - 2, y, Color.Lerp(c.Get(Size - 2, y), dark, 0.35f));
        }
    }

    // ---------- Drill pod ----------

    // Side-on drill pod, facing down into the rock. Clan stripe, glass cab with a bearded
    // miner, hard hat, drill bit, treads and a warning beacon.
    public static Sprite Vehicle()
    {
        var c = new Canvas(Size, Size);
        Color outline = new Color(0.22f, 0.10f, 0.03f);
        Color orange = new Color(0.95f, 0.55f, 0.12f);
        Color treadDark = new Color(0.16f, 0.16f, 0.18f);

        // Treads
        c.Rect(2, 5, 6, 7, treadDark);
        c.Rect(24, 5, 6, 7, treadDark);
        c.Outline(2, 5, 6, 7, outline);
        c.Outline(24, 5, 6, 7, outline);
        for (int y = 6; y < 12; y += 2) { c.Set(3, y, new Color(0.45f, 0.45f, 0.5f)); c.Set(28, y, new Color(0.45f, 0.45f, 0.5f)); }

        // Body with top highlight and bottom shadow
        c.Rect(6, 9, 20, 15, orange);
        c.Rect(6, 22, 20, 2, Color.Lerp(orange, Color.white, 0.25f));
        c.Rect(6, 9, 20, 2, Color.Lerp(orange, Color.black, 0.3f));
        c.Outline(6, 9, 20, 15, outline);

        // Clan stripe and stencilled mark
        c.Rect(6, 15, 10, 2, new Color(0.10f, 0.35f, 0.38f));
        c.Rect(9, 18, 5, 4, new Color(0.95f, 0.92f, 0.80f));
        c.Set(11, 19, outline); c.Set(11, 20, outline); c.Set(10, 20, outline); c.Set(12, 20, outline);

        // Rivets
        foreach (var p in new[] { new Vector2Int(8, 11), new Vector2Int(23, 11), new Vector2Int(8, 21), new Vector2Int(23, 21) })
            c.Set(p.x, p.y, new Color(0.78f, 0.78f, 0.82f));

        // Glass cab with a bearded miner inside
        c.Rect(16, 14, 9, 8, new Color(0.55f, 0.82f, 0.95f));
        c.Rect(16, 14, 9, 2, new Color(0.35f, 0.62f, 0.78f));
        c.Rect(19, 15, 4, 3, new Color(0.88f, 0.88f, 0.92f));  // beard
        c.Rect(19, 17, 4, 2, new Color(0.92f, 0.72f, 0.55f));  // face
        c.Set(21, 18, outline);                                 // eye
        c.Rect(18, 19, 6, 2, new Color(1f, 0.85f, 0.12f));      // hard hat
        c.Rect(17, 19, 8, 1, new Color(0.85f, 0.65f, 0.08f));   // hat brim
        c.Set(17, 20, Color.white); c.Set(18, 20, new Color(0.9f, 0.98f, 1f)); // glint
        c.Outline(16, 14, 9, 8, outline);

        // Drill bit: tapers downward from the collar
        for (int y = 2; y <= 7; y++)
        {
            int inset = (7 - y) / 2;
            int x0 = 10 + inset, x1 = 19 - inset;
            for (int x = x0; x <= x1; x++)
                c.Set(x, y, Color.Lerp(new Color(0.45f, 0.47f, 0.52f), new Color(0.78f, 0.80f, 0.85f), (float)(x - x0) / Mathf.Max(1, x1 - x0)));
            c.Set(x0, y, outline); c.Set(x1, y, outline);
        }
        c.Rect(13, 2, 4, 1, outline);
        c.Rect(9, 8, 12, 1, new Color(0.30f, 0.31f, 0.34f));   // collar

        // Warning beacon on top
        c.Rect(8, 24, 4, 2, new Color(1f, 0.6f, 0.1f));
        c.Set(9, 25, new Color(1f, 0.95f, 0.7f));
        c.Outline(8, 24, 4, 2, outline);

        // Tow hook at the back
        c.Rect(4, 16, 2, 1, new Color(0.6f, 0.6f, 0.65f));
        c.Set(4, 17, new Color(0.6f, 0.6f, 0.65f));

        return c.ToSprite(Size);
    }

    // ---------- Surface station ----------

    // Company-town station: a shed with lit windows, a sign band with LED dots, a door and a fuel pump.
    public static Sprite Station()
    {
        var c = new Canvas(StationW, StationH);
        Color wall = new Color(0.38f, 0.46f, 0.56f);
        Color outline = new Color(0.12f, 0.14f, 0.18f);

        // Concrete apron with hazard stripes along the front
        c.Rect(0, 0, StationW, 14, new Color(0.34f, 0.35f, 0.38f));
        c.Rect(0, 0, StationW, 5, new Color(0.9f, 0.72f, 0.12f));
        for (int x = 0; x < StationW; x += 10)
            c.Rect(x, 0, 5, 5, new Color(0.12f, 0.12f, 0.12f));
        c.Rect(0, 12, StationW, 2, new Color(0.45f, 0.46f, 0.5f));

        // Walls with siding lines
        c.Rect(12, 14, 136, 110, wall);
        for (int y = 16; y < 120; y += 12) c.Rect(12, y, 136, 1, Shade(wall, 0.8f));
        c.Outline(12, 14, 136, 110, outline);

        // Roof with overhang and highlight
        c.Rect(4, 124, 152, 12, new Color(0.22f, 0.26f, 0.33f));
        c.Rect(4, 134, 152, 2, new Color(0.40f, 0.46f, 0.55f));
        c.Outline(4, 124, 152, 12, outline);

        // LED sign band
        c.Rect(30, 140, 100, 20, new Color(0.12f, 0.14f, 0.18f));
        c.Rect(34, 144, 92, 12, new Color(0.10f, 0.25f, 0.18f));
        for (int x = 36; x < 124; x += 4)
            for (int y = 146; y < 154; y += 3)
                c.Set(x, y, new Color(0.35f, 1f, 0.65f));
        c.Outline(30, 140, 100, 20, outline);

        // Lit windows with frames and mullions
        foreach (int wx in new[] { 24, 100 })
        {
            c.Rect(wx, 60, 36, 30, new Color(1f, 0.82f, 0.45f));
            c.Rect(wx + 17, 60, 2, 30, outline);
            c.Rect(wx, 74, 36, 2, outline);
            c.Outline(wx, 60, 36, 30, outline);
            c.Rect(wx + 2, 84, 32, 3, new Color(1f, 0.92f, 0.7f));
        }

        // Door
        c.Rect(68, 14, 24, 34, new Color(0.18f, 0.20f, 0.24f));
        c.Rect(74, 30, 12, 12, new Color(0.55f, 0.75f, 0.85f));
        c.Outline(68, 14, 24, 34, outline);

        // Fuel pump on the side
        c.Rect(140, 14, 14, 34, new Color(0.80f, 0.25f, 0.20f));
        c.Rect(142, 36, 10, 7, new Color(0.15f, 0.15f, 0.18f));
        c.Rect(143, 37, 8, 5, new Color(0.45f, 0.85f, 0.55f));
        c.Outline(140, 14, 14, 34, outline);

        return c.ToSprite(StationW, StationH, Size);
    }

    // ---------- Helpers ----------

    public static Sprite Pixel(Color c)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    static Color Shade(Color c, float k) => new Color(
        Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);

    // Deterministic 0..1 noise from integer coordinates, so tiles look the same on every run.
    static float Hash(int x, int y, int seed)
    {
        uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
        h ^= h >> 13;
        h *= 1274126177u;
        h ^= h >> 16;
        return (h & 0xFFFF) / 65535f;
    }

    // Small helper that writes into a pixel buffer. Row 0 is the bottom of the image.
    sealed class Canvas
    {
        readonly int w, h;
        readonly Color[] px;

        public Canvas(int w, int h)
        {
            this.w = w;
            this.h = h;
            px = new Color[w * h];
        }

        public void Set(int x, int y, Color c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c;
        }

        public Color Get(int x, int y) => px[y * w + x];

        public void Rect(int x0, int y0, int rw, int rh, Color c)
        {
            for (int y = y0; y < y0 + rh; y++)
                for (int x = x0; x < x0 + rw; x++)
                    Set(x, y, c);
        }

        public void Outline(int x0, int y0, int rw, int rh, Color c)
        {
            for (int x = x0; x < x0 + rw; x++) { Set(x, y0, c); Set(x, y0 + rh - 1, c); }
            for (int y = y0; y < y0 + rh; y++) { Set(x0, y, c); Set(x0 + rw - 1, y, c); }
        }

        public Sprite ToSprite(int ppu) => ToSprite(w, h, ppu);

        public Sprite ToSprite(int pixelsW, int pixelsH, int ppu)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
