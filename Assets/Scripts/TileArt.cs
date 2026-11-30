using System.Collections.Generic;
using UnityEngine;

// Builds one sprite per tile type and supplies vehicle and HUD art.
// Uses imported art from Assets/Resources when available, and falls back to
// generated placeholder pixels for anything missing.
public static class TileArt
{
    const int Size = 16;

    // Resources path (without extension) for each tile type that has real art.
    static readonly Dictionary<TileType, string> ArtPaths = new Dictionary<TileType, string>
    {
        { TileType.Dirt,    "Tiles/dirt" },
        { TileType.Stone,   "Tiles/stone_generic" },
        { TileType.Copper,  "Tiles/stone_generic_ore_nuggets" },
        { TileType.Silver,  "Tiles/stone_generic_ore_crystalline" },
        { TileType.Gold,    "Tiles/stone_generic_ore_nuggets" }, // same rock, tinted gold
        { TileType.Gem,     "Tiles/amethyst" },
        { TileType.Lava,    "Tiles/basalt_flow" },
        { TileType.Bedrock, "Tiles/basalt" },
        { TileType.Barrier, "Tiles/granite" },
    };

    // HUD icon path for each ore (63-64px icons, used at UI size only).
    static readonly Dictionary<TileType, string> IconPaths = new Dictionary<TileType, string>
    {
        { TileType.Copper, "Icons/copper" },
        { TileType.Silver, "Icons/silver" },
        { TileType.Gold,   "Icons/gold" },
        { TileType.Gem,    "Icons/diamond" },
    };

    public static Dictionary<TileType, Sprite> BuildSprites()
    {
        var dict = new Dictionary<TileType, Sprite>();
        foreach (TileType t in System.Enum.GetValues(typeof(TileType)))
        {
            if (t == TileType.Air) continue;
            dict[t] = LoadArt(t) ?? MakeTile(t, 1000 + (int)t * 37);
        }
        return dict;
    }

    // Colour multiplied onto a tile's sprite. White means no tint.
    public static Color Tint(TileType t) => t == TileType.Gold
        ? new Color(1f, 0.85f, 0.35f)
        : Color.white;

    public static Texture2D IconTexture(TileType t)
    {
        if (!IconPaths.TryGetValue(t, out string path)) return null;
        return Resources.Load<Texture2D>(path);
    }

    static Sprite LoadArt(TileType t)
    {
        if (!ArtPaths.TryGetValue(t, out string path)) return null;

        Texture2D tex = Resources.Load<Texture2D>(path);
        if (tex == null || tex.width != Size || tex.height != Size)
        {
            Debug.LogWarning($"Tile art missing or not {Size}px for {t}: {path}");
            return null;
        }

        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    static Sprite MakeTile(TileType t, int seed)
    {
        var rng = new System.Random(seed);
        var tex = NewTexture(Size, Size);
        Color baseC = TileData.BaseColor(t);
        var px = new Color[Size * Size];

        for (int i = 0; i < px.Length; i++)
        {
            float n = ((float)rng.NextDouble() - 0.5f) * 0.14f;
            px[i] = new Color(
                Mathf.Clamp01(baseC.r + n),
                Mathf.Clamp01(baseC.g + n),
                Mathf.Clamp01(baseC.b + n), 1f);
        }

        if (TileData.IsOre(t))
        {
            Color speck = TileData.OreSpeck(t);
            for (int k = 0; k < 6; k++)
            {
                int x = rng.Next(2, Size - 3);
                int y = rng.Next(2, Size - 3);
                px[y * Size + x] = speck;
                px[y * Size + x + 1] = speck;
                px[(y + 1) * Size + x] = speck;
            }
        }

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    // Drill vehicle: imported side-view truck art if present, otherwise a generated silhouette.
    public static Sprite Vehicle()
    {
        Texture2D art = Resources.Load<Texture2D>("Vehicle/vehicle");
        if (art != null && art.width == Size && art.height == Size)
        {
            art.filterMode = FilterMode.Point;
            art.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(art, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }

        var tex = NewTexture(Size, Size);
        var px = new Color[Size * Size]; // transparent by default

        Fill(px, 2, 5, 12, 6, new Color(0.95f, 0.55f, 0.10f));  // body
        Fill(px, 3, 8, 4, 3, new Color(0.70f, 0.85f, 0.95f));   // cab window
        Fill(px, 6, 1, 4, 4, new Color(0.45f, 0.45f, 0.50f));   // drill
        Fill(px, 2, 2, 3, 3, new Color(0.10f, 0.10f, 0.10f));   // left wheel
        Fill(px, 11, 2, 3, 3, new Color(0.10f, 0.10f, 0.10f));  // right wheel

        tex.SetPixels(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
    }

    public static Sprite Pixel(Color c)
    {
        var tex = NewTexture(1, 1);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
    }

    static Texture2D NewTexture(int w, int h) => new Texture2D(w, h, TextureFormat.RGBA32, false)
    {
        filterMode = FilterMode.Point,
        wrapMode = TextureWrapMode.Clamp
    };

    static void Fill(Color[] px, int x0, int y0, int w, int h, Color c)
    {
        for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                if (x >= 0 && x < Size && y >= 0 && y < Size)
                    px[y * Size + x] = c;
    }
}
