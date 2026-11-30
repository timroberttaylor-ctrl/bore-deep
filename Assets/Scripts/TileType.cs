using UnityEngine;

public enum TileType { Air, Dirt, Stone, Copper, Silver, Gold, Gem, Lava, Bedrock, Barrier }

// Gameplay data for each tile. All values are placeholders to tune in playtesting.
public static class TileData
{
    public static int Hardness(TileType t) => t switch
    {
        TileType.Dirt => 1,
        TileType.Stone => 2,
        TileType.Copper => 1,   // reachable with the starting drill
        TileType.Silver => 3,
        TileType.Gold => 4,
        TileType.Gem => 5,
        TileType.Bedrock => 99,
        TileType.Barrier => 99,   // only breakable once its zone is open (see PlayerVehicle)
        _ => 0
    };

    public static int Value(TileType t) => t switch
    {
        TileType.Copper => 10,
        TileType.Silver => 30,
        TileType.Gold => 80,
        TileType.Gem => 250,
        _ => 0
    };

    public static bool IsOre(TileType t) => Value(t) > 0;

    // Lava is passable but hurts. Everything except air and lava blocks movement.
    public static bool IsSolid(TileType t) => t != TileType.Air && t != TileType.Lava;

    public static Color BaseColor(TileType t) => t switch
    {
        TileType.Dirt => new Color(0.48f, 0.32f, 0.20f),
        TileType.Stone => new Color(0.42f, 0.42f, 0.45f),
        TileType.Copper => new Color(0.45f, 0.36f, 0.30f),
        TileType.Silver => new Color(0.45f, 0.45f, 0.48f),
        TileType.Gold => new Color(0.48f, 0.42f, 0.30f),
        TileType.Gem => new Color(0.30f, 0.20f, 0.42f),
        TileType.Lava => new Color(0.85f, 0.30f, 0.08f),
        TileType.Bedrock => new Color(0.18f, 0.18f, 0.20f),
        TileType.Barrier => new Color(0.45f, 0.42f, 0.30f),
        _ => Color.magenta
    };

    public static Color OreSpeck(TileType t) => t switch
    {
        TileType.Copper => new Color(0.95f, 0.60f, 0.30f),
        TileType.Silver => new Color(0.90f, 0.93f, 0.97f),
        TileType.Gold => new Color(1.00f, 0.85f, 0.25f),
        TileType.Gem => new Color(0.40f, 1.00f, 1.00f),
        _ => Color.white
    };
}
