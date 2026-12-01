using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

// Underground grid stored as an array and drawn with a Tilemap (batched, mobile friendly).
// Cell (col, row): col 0..Width-1 left to right, row 0 is the top ground layer, rows go down.
// World position of a cell centre: x = col - Width/2, y = -row.
public class WorldGrid : MonoBehaviour
{
    public const int Width = 40;
    public const int Depth = 80;
    const int LavaStartRow = 30;

    readonly TileType[,] tiles = new TileType[Width, Depth];
    Tilemap tilemap;
    Dictionary<TileType, Tile> tileAssets;

    public void Generate(int seed)
    {
        // Grid + Tilemap setup. Offset by -0.5 so tile centres line up with world coordinates.
        var gridGo = new GameObject("Grid");
        gridGo.transform.SetParent(transform, false);
        gridGo.transform.localPosition = new Vector3(-0.5f, -0.5f, 0f);
        gridGo.AddComponent<Grid>();

        var tmGo = new GameObject("Tilemap");
        tmGo.transform.SetParent(gridGo.transform, false);
        tilemap = tmGo.AddComponent<Tilemap>();
        var tr = tmGo.AddComponent<TilemapRenderer>();
        tr.sortingOrder = 0;

        // Build a Tile asset per tile type from the placeholder sprites.
        tileAssets = new Dictionary<TileType, Tile>();
        foreach (var kv in TileArt.BuildSprites())
        {
            var tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = kv.Value;
            tile.color = TileArt.Tint(kv.Key);
            tileAssets[kv.Key] = tile;
        }

        var rng = new System.Random(seed);
        for (int c = 0; c < Width; c++)
            for (int r = 0; r < Depth; r++)
            {
                tiles[c, r] = RollTile(rng, r);
                tilemap.SetTile(CellPos(c, r), tileAssets[tiles[c, r]]);
            }
    }

    // Rock for one tile, driven by the zone the row belongs to (see Zones.cs).
    static TileType RollTile(System.Random rng, int row)
    {
        if (row >= Depth - 1) return TileType.Bedrock;
        if (Zones.BarrierZoneForRow(row) >= 0) return TileType.Barrier;
        if (row < 3) return TileType.Dirt;               // clear starting area

        ZoneDef zone = Zones.ForRow(row);
        if (zone.LavaChance > 0 && rng.NextDouble() < zone.LavaChance) return TileType.Lava;

        double r = rng.NextDouble();
        double acc = 0;
        foreach (var o in zone.Ores)
        {
            acc += o.Chance;
            if (r < acc) return o.Tile;
        }
        acc += zone.StoneChance;
        return r < acc ? TileType.Stone : TileType.Dirt;
    }

    // ---- Coordinate helpers ----

    public static Vector2Int WorldToCell(Vector2 p) =>
        new Vector2Int(Mathf.FloorToInt(p.x + 0.5f) + Width / 2, Mathf.FloorToInt(-p.y + 0.5f));

    static Vector3Int CellPos(int c, int r) => new Vector3Int(c - Width / 2, -r, 0);

    // Out-of-bounds: sides and bottom are bedrock walls, above ground is open sky.
    public TileType GetTile(int c, int r)
    {
        if (c < 0 || c >= Width) return TileType.Bedrock;
        if (r < 0) return TileType.Air;
        if (r >= Depth) return TileType.Bedrock;
        return tiles[c, r];
    }

    public void RemoveTile(int c, int r)
    {
        if (c < 0 || c >= Width || r < 0 || r >= Depth) return;
        if (tiles[c, r] == TileType.Air) return;
        tiles[c, r] = TileType.Air;
        tilemap.SetTile(CellPos(c, r), null);
    }

    // Checks the four corners of the vehicle's box against solid tiles.
    public bool IsBlocking(Vector2 centre)
    {
        float h = PlayerVehicle.HalfSize - 0.02f;
        return IsSolidAt(centre.x - h, centre.y - h)
            || IsSolidAt(centre.x + h, centre.y - h)
            || IsSolidAt(centre.x - h, centre.y + h)
            || IsSolidAt(centre.x + h, centre.y + h);
    }

    bool IsSolidAt(float x, float y)
    {
        if (SurfaceStation.InApron(x, y)) return true;
        Vector2Int cell = WorldToCell(new Vector2(x, y));
        return TileData.IsSolid(GetTile(cell.x, cell.y));
    }
}
