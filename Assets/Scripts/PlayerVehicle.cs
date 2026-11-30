using System.Collections.Generic;
using UnityEngine;

// Drill vehicle: movement, digging, fuel, hull, cargo, surface economy and zone progression.
public class PlayerVehicle : MonoBehaviour
{
    public const float HalfSize = 0.4f;

    const float MoveFuelPerSec = 1.5f;
    const float DigFuelPerSec = 1.0f;
    const float LavaDamagePerSec = 25f;
    const float MaxY = 10f;
    const int TowFee = 50;
    const int FuelPrice = 2;
    const int RepairPrice = 5;

    public WorldGrid World;
    public System.Action<string> Notify;

    // Set each frame by GameBootstrap (keyboard plus touch buttons). Range -1..1.
    public Vector2 MoveInput;

    public float Fuel = 100f, MaxFuel = 100f;
    public float Hull = 100f, MaxHull = 100f;
    public int CargoMax = 10;
    public int Cash = 0;
    public int DrillLevel = 2;   // starts able to dig stone so the first zone is always passable
    public float MoveSpeed = 3f;

    // Progression: highest zone index the player may enter, and lifetime sales total.
    public int Unlocked = 0;
    public int TotalEarned = 0;

    public readonly Dictionary<TileType, int> Cargo = new Dictionary<TileType, int>();

    Vector2Int digCell = new Vector2Int(-999, -999);
    float digProgress;

    public int CargoCount
    {
        get
        {
            int n = 0;
            foreach (var kv in Cargo) n += kv.Value;
            return n;
        }
    }

    public bool AtStation => SurfaceStation.Contains(transform.position);

    void Update()
    {
        float dt = Time.deltaTime;

        if (Hull <= 0f) { Tow("Hull destroyed"); return; }
        if (Fuel <= 0f && !AtStation) { Tow("Out of fuel"); return; }

        // Single-axis movement only (no diagonals), dominant axis wins.
        Vector2 m = MoveInput;
        Vector2 dir = Vector2.zero;
        if (Mathf.Abs(m.x) > 0.2f || Mathf.Abs(m.y) > 0.2f)
            dir = Mathf.Abs(m.x) >= Mathf.Abs(m.y)
                ? new Vector2(Mathf.Sign(m.x), 0f)
                : new Vector2(0f, Mathf.Sign(m.y));

        if (dir == Vector2.zero)
        {
            digProgress = 0f;
            digCell = new Vector2Int(-999, -999);
        }
        else
        {
            Vector2 pos = transform.position;
            Vector2 next = pos + dir * MoveSpeed * dt;
            next.y = Mathf.Min(next.y, MaxY);

            if (Fuel > 0f && !World.IsBlocking(next))
            {
                transform.position = next;
                Fuel -= MoveFuelPerSec * dt;
                digProgress = 0f;
            }
            else
            {
                TryDig(pos + dir * (HalfSize + 0.1f), dt);
            }
        }

        // Lava damage at the vehicle centre.
        Vector2Int here = WorldGrid.WorldToCell(transform.position);
        if (World.GetTile(here.x, here.y) == TileType.Lava)
        {
            Hull -= LavaDamagePerSec * dt;
            Notify?.Invoke("Lava! Get out!");
        }

        Fuel = Mathf.Max(0f, Fuel);
        Hull = Mathf.Max(0f, Hull);
    }

    void TryDig(Vector2 probe, float dt)
    {
        if (Fuel <= 0f) return;

        Vector2Int cell = WorldGrid.WorldToCell(probe);
        TileType t = World.GetTile(cell.x, cell.y);

        if (!TileData.IsSolid(t)) { digProgress = 0f; return; }

        // Zone barriers open once the player has earned enough to unlock their zone.
        int barrierZone = Zones.BarrierZoneForRow(cell.y);
        if (t == TileType.Barrier && barrierZone > Unlocked)
        {
            int goal = Zones.All[barrierZone - 1].Goal;
            Notify?.Invoke($"Sealed! Earn ${goal} total to open {Zones.All[barrierZone].Name}");
            digProgress = 0f;
            return;
        }

        int hard = t == TileType.Barrier ? 1 : TileData.Hardness(t);

        if (hard > DrillLevel)
        {
            Notify?.Invoke("Drill too weak for this rock");
            digProgress = 0f;
            return;
        }

        if (TileData.IsOre(t) && CargoCount >= CargoMax)
        {
            Notify?.Invoke("Cargo full - sell at the surface");
            digProgress = 0f;
            return;
        }

        if (cell != digCell)
        {
            digCell = cell;
            digProgress = 0f;
        }

        // Harder rock takes longer; higher drill level cuts the time.
        float digTime = 0.35f * hard / DrillLevel;
        digProgress += dt / digTime;
        Fuel -= DigFuelPerSec * dt;

        if (digProgress >= 1f)
        {
            if (TileData.IsOre(t))
            {
                Cargo.TryGetValue(t, out int n);
                Cargo[t] = n + 1;
            }
            World.RemoveTile(cell.x, cell.y);
            digProgress = 0f;
            digCell = new Vector2Int(-999, -999);
        }
    }

    void Tow(string reason)
    {
        int lost = CargoCount;
        Cargo.Clear();
        Cash = Mathf.Max(0, Cash - TowFee);
        Fuel = MaxFuel * 0.5f;
        Hull = MaxHull;
        digProgress = 0f;
        transform.position = new Vector3(0f, 0.9f, 0f);
        Notify?.Invoke($"{reason}: towed to surface, lost {lost} items, -${TowFee}");
    }

    // ---- Surface station actions ----

    // Sells all cargo, updates lifetime earnings and opens zones when their goal is met.
    // Returns a message for the HUD.
    public string Sell()
    {
        int total = 0;
        foreach (var kv in Cargo) total += TileData.Value(kv.Key) * kv.Value;
        Cargo.Clear();
        Cash += total;
        TotalEarned += total;

        string msg = $"Sold for ${total}";
        while (Unlocked < Zones.All.Length - 1 && TotalEarned >= Zones.All[Unlocked].Goal)
        {
            Unlocked++;
            msg += $"  Zone open: {Zones.All[Unlocked].Name}!";
        }
        return msg;
    }

    public string Refuel()
    {
        if (Fuel >= MaxFuel) return "Tank is already full";

        int needed = Mathf.CeilToInt(MaxFuel - Fuel);
        int canBuy = Mathf.Min(needed, Cash / FuelPrice);

        if (canBuy <= 0 && Fuel <= 0f)
        {
            Fuel = 10f;   // emergency fuel so a broke player is never stuck
            return "Emergency fuel: 10 units";
        }
        if (canBuy <= 0) return "Not enough cash for fuel";

        Fuel = Mathf.Min(MaxFuel, Fuel + canBuy);
        Cash -= canBuy * FuelPrice;
        return $"Refuelled {canBuy} units";
    }

    public string Repair()
    {
        int needed = Mathf.CeilToInt(MaxHull - Hull);
        if (needed <= 0) return "Hull is already intact";

        int canBuy = Mathf.Min(needed, Cash / RepairPrice);
        if (canBuy <= 0) return "Not enough cash for repairs";

        Hull = Mathf.Min(MaxHull, Hull + canBuy);
        Cash -= canBuy * RepairPrice;
        return $"Repaired {canBuy} HP";
    }

    public string BuyDrill()
    {
        int cost = 150 * DrillLevel;
        if (Cash < cost) return $"Drill upgrade costs ${cost}";
        Cash -= cost;
        DrillLevel++;
        return $"Drill upgraded to level {DrillLevel}";
    }

    public string BuyCargo()
    {
        int cost = 100 * (CargoMax / 5);
        if (Cash < cost) return $"Cargo upgrade costs ${cost}";
        Cash -= cost;
        CargoMax += 5;
        return $"Cargo bay expanded to {CargoMax} slots";
    }
}
