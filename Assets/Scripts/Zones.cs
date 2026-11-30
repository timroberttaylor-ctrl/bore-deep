using UnityEngine;

// One ore entry used when generating a zone. Chance is the probability per tile.
public struct OreChance
{
    public TileType Tile;
    public double Chance;

    public OreChance(TileType tile, double chance)
    {
        Tile = tile;
        Chance = chance;
    }
}

// A level of the mine. Each zone is a band of rows with its own rock mix and hazards.
// The first row of zones 1..n-1 is a sealed barrier that opens once the player has
// earned enough in total from selling (the previous zone's Goal).
public class ZoneDef
{
    public string Name;
    public int StartRow;
    public int EndRow;
    public int Goal;            // total earnings needed to open the next zone (0 = final zone)
    public double StoneChance;  // filler rock, rolled after ores
    public double LavaChance;   // lava pockets
    public OreChance[] Ores;
}

public static class Zones
{
    public static readonly ZoneDef[] All =
    {
        new ZoneDef
        {
            Name = "Topsoil", StartRow = 0, EndRow = 19, Goal = 300,
            StoneChance = 0.25, LavaChance = 0.0,
            Ores = new[] { new OreChance(TileType.Copper, 0.06) }
        },
        new ZoneDef
        {
            Name = "Stone Caves", StartRow = 20, EndRow = 44, Goal = 1500,
            StoneChance = 0.50, LavaChance = 0.01,
            Ores = new[] { new OreChance(TileType.Copper, 0.04), new OreChance(TileType.Silver, 0.05) }
        },
        new ZoneDef
        {
            Name = "Gold Veins", StartRow = 45, EndRow = 64, Goal = 4000,
            StoneChance = 0.50, LavaChance = 0.03,
            Ores = new[] { new OreChance(TileType.Silver, 0.03), new OreChance(TileType.Gold, 0.05) }
        },
        new ZoneDef
        {
            Name = "Crystal Depths", StartRow = 65, EndRow = 78, Goal = 0,
            StoneChance = 0.50, LavaChance = 0.05,
            Ores = new[] { new OreChance(TileType.Gold, 0.03), new OreChance(TileType.Gem, 0.02) }
        },
    };

    public static int IndexForRow(int row)
    {
        for (int i = 0; i < All.Length; i++)
            if (row <= All[i].EndRow) return i;
        return All.Length - 1;
    }

    public static ZoneDef ForRow(int row) => All[IndexForRow(row)];

    // Returns the zone index a barrier on this row guards, or -1 if the row is not a barrier.
    public static int BarrierZoneForRow(int row)
    {
        for (int i = 1; i < All.Length; i++)
            if (row == All[i].StartRow) return i;
        return -1;
    }
}
