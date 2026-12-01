using System.Collections.Generic;
using UnityEngine;

// Drill vehicle: movement, digging, fuel, hull, cargo, surface economy and zone progression.
public class PlayerVehicle : MonoBehaviour
{
    public const float HalfSize = 0.4f;

    // Tuned for feel. Starting cash matches the original game; other values are our own.
    const float MoveFuelPerSec = 1.2f;
    const float DigFuelPerSec = 0.8f;

    // Gravity and landing (tuned values; falls faster than SafeLandSpeed cost hull)
    const float Gravity = 14f;          // world units per second squared
    const float MaxFallSpeed = 12f;
    const float SafeLandSpeed = 8f;
    const float LandDamagePerSpeed = 4f;
    float fallSpeed;                    // positive while falling
    const float IdleFuelPerSec = 0.15f;   // the original burns fuel while sitting still
    const float LowFuel = 10f;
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
    public int Cash = 20;   // starting cash matches the original game
    public int DrillLevel = 2;   // starts able to dig stone so the first zone is always passable
    public float MoveSpeed = 3.5f;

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

#if UNITY_EDITOR
        DebugTestKeys();
#endif

        if (Hull <= 0f) { Tow("Hull destroyed"); return; }
        if (Fuel <= 0f && !AtStation) { Tow("Out of fuel"); return; }

        // Single-axis movement only (no diagonals), dominant axis wins.
        Vector2 m = MoveInput;
        Vector2 dir = Vector2.zero;
        if (Mathf.Abs(m.x) > 0.2f || Mathf.Abs(m.y) > 0.2f)
            dir = Mathf.Abs(m.x) >= Mathf.Abs(m.y)
                ? new Vector2(Mathf.Sign(m.x), 0f)
                : new Vector2(0f, Mathf.Sign(m.y));

        // Gravity: the pod falls unless it is climbing or moving down itself. The station is a trading zone, not a floor.
        bool climbing = dir.y > 0f && Fuel > 0f;
        if (!climbing && dir.y >= 0f) ApplyGravity(dt);
        else fallSpeed = 0f;

        if (dir == Vector2.zero)
        {
            digProgress = 0f;
            digCell = new Vector2Int(-999, -999);
            if (!AtStation) Fuel -= IdleFuelPerSec * dt;
        }
        else
        {
            Vector2 pos = transform.position;

            // Vertical moves slide the pod toward the centre of its column, so it can
            // fit through a one-tile shaft instead of catching on the rock on either side.
            if (dir.y != 0f && Mathf.Abs(pos.x - Mathf.Round(pos.x)) > 0.001f)
            {
                pos.x = Mathf.MoveTowards(pos.x, Mathf.Round(pos.x), MoveSpeed * dt);
                transform.position = new Vector3(pos.x, pos.y, transform.position.z);
            }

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
            Transmissions.Once("lava", Notify);
        }

        Fuel = Mathf.Max(0f, Fuel);
        Hull = Mathf.Max(0f, Hull);
        if (Fuel > 0f && Fuel < LowFuel && !AtStation) Transmissions.Once("low_fuel", Notify);
    }

    // Editor-only test keys. Stripped from builds.
    //   F1: add 5 copper ore to cargo (up to the cargo limit)
    //   F2: add $200 cash and $200 lifetime earnings (opens zones)
    //   F3: empty the fuel tank (tests the tow)
    //   F4: add 1 gold and 1 gem to cargo
    //   F5: take 60 off the hull (tests repair)
    void DebugTestKeys()
    {
        if (Input.GetKeyDown(KeyCode.F1))
        {
            Cargo.TryGetValue(TileType.Copper, out int n);
            int room = CargoMax - CargoCount;
            Cargo[TileType.Copper] = n + Mathf.Min(5, room);
            Notify?.Invoke("DEBUG: +5 copper");
        }
        if (Input.GetKeyDown(KeyCode.F2))
        {
            Cash += 200;
            TotalEarned += 200;
            Notify?.Invoke("DEBUG: +$200 cash and earnings");
        }
        if (Input.GetKeyDown(KeyCode.F3))
        {
            Fuel = 0f;
            Notify?.Invoke("DEBUG: fuel emptied");
        }
        if (Input.GetKeyDown(KeyCode.F4))
        {
            // One gold and one gem, for testing sale values and the gem transmission.
            Cargo.TryGetValue(TileType.Gold, out int g);
            Cargo.TryGetValue(TileType.Gem, out int m);
            if (CargoCount < CargoMax) Cargo[TileType.Gold] = g + 1;
            if (CargoCount < CargoMax) Cargo[TileType.Gem] = m + 1;
            Notify?.Invoke("DEBUG: +1 gold, +1 gem");
        }
        if (Input.GetKeyDown(KeyCode.F5))
        {
            Hull = Mathf.Max(0f, Hull - 60f);
            Notify?.Invoke("DEBUG: hull -60");
        }
    }

    void ApplyGravity(float dt)
    {
        fallSpeed = Mathf.Min(fallSpeed + Gravity * dt, MaxFallSpeed);
        float remaining = fallSpeed * dt;

        // Move in small steps so the pod can't skip through a thin floor.
        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, 0.15f);
            remaining -= step;

            Vector2 pos = transform.position;
            Vector2 below = new Vector2(pos.x, pos.y - step);
            if (!World.IsBlocking(below))
            {
                transform.position = new Vector3(below.x, below.y, transform.position.z);
                continue;
            }

            // Blocked. Only slide to the column centre when that column is open below, i.e. the pod
            // is wedged in a shaft. Resting on solid rock must not pull it sideways, or sideways digging stalls.
            float cx = Mathf.Round(pos.x);
            if (Mathf.Abs(pos.x - cx) > 0.001f && !World.IsBlocking(new Vector2(cx, pos.y - step)))
            {
                float nx = Mathf.MoveTowards(pos.x, cx, MoveSpeed * dt);
                if (!World.IsBlocking(new Vector2(nx, pos.y)))
                    transform.position = new Vector3(nx, pos.y, transform.position.z);
                return;
            }

            Landed(fallSpeed);
            fallSpeed = 0f;
            return;
        }
    }

    void Landed(float speed)
    {
        if (speed <= SafeLandSpeed) return;
        float dmg = (speed - SafeLandSpeed) * LandDamagePerSpeed;
        Hull -= dmg;
        Notify?.Invoke("Hard landing! Hull -" + Mathf.RoundToInt(dmg));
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
                if (t == TileType.Gem) Transmissions.Once("first_gem", Notify);
            }
            Color puff = TileData.IsOre(t) ? TileData.OreSpeck(t) : TileData.BaseColor(t);
            Juice.Burst(new Vector3(cell.x, cell.y, 0f), puff, TileData.IsOre(t) ? 14 : 8);
            World.RemoveTile(cell.x, cell.y);
            digProgress = 0f;
            digCell = new Vector2Int(-999, -999);
        }
    }

    // ---- Saved progress (PlayerPrefs). Position is not saved: the pod always starts at the surface. ----

    public void SaveProgress()
    {
        PlayerPrefs.SetInt("bd_cash", Cash);
        PlayerPrefs.SetInt("bd_total", TotalEarned);
        PlayerPrefs.SetInt("bd_unlocked", Unlocked);
        PlayerPrefs.SetInt("bd_drill", DrillLevel);
        PlayerPrefs.SetInt("bd_cargomax", CargoMax);
        PlayerPrefs.SetFloat("bd_fuel", Fuel);
        PlayerPrefs.SetFloat("bd_hull", Hull);
        PlayerPrefs.Save();
    }

    public void LoadProgress()
    {
        if (!PlayerPrefs.HasKey("bd_cash")) return;   // first run keeps the defaults
        Cash = PlayerPrefs.GetInt("bd_cash", Cash);
        TotalEarned = PlayerPrefs.GetInt("bd_total", TotalEarned);
        Unlocked = PlayerPrefs.GetInt("bd_unlocked", Unlocked);
        DrillLevel = PlayerPrefs.GetInt("bd_drill", DrillLevel);
        CargoMax = PlayerPrefs.GetInt("bd_cargomax", CargoMax);
        Fuel = PlayerPrefs.GetFloat("bd_fuel", Fuel);
        Hull = PlayerPrefs.GetFloat("bd_hull", Hull);
    }

    void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
    void OnApplicationQuit() { SaveProgress(); }

    void Tow(string reason)
    {
        int lost = CargoCount;
        Cargo.Clear();
        Cash = Mathf.Max(0, Cash - TowFee);
        Fuel = MaxFuel * 0.5f;
        Hull = MaxHull;
        digProgress = 0f;
        transform.position = new Vector3(0f, SurfaceStation.SpawnY, 0f);
        string towLine = Transmissions.Take("first_tow");
        string towMsg = $"{reason}: towed to surface, lost {lost} items, -${TowFee}";
        Notify?.Invoke(towLine == null ? towMsg : towMsg + "\n" + towLine);
        SaveProgress();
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
        string saleLine = total > 0 ? Transmissions.Take("first_sale") : null;

        string msg = $"Sold for ${total}";
        while (Unlocked < Zones.All.Length - 1 && TotalEarned >= Zones.All[Unlocked].Goal)
        {
            Unlocked++;
            msg += $"  Zone open: {Zones.All[Unlocked].Name}!";
            string zoneLine = Transmissions.Take("zone_" + Unlocked);
            if (zoneLine != null) msg += "\n" + zoneLine;
        }
        if (saleLine != null) msg += "\n" + saleLine;
        SaveProgress();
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
        SaveProgress();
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
        SaveProgress();
        return $"Repaired {canBuy} HP";
    }

    public string BuyDrill()
    {
        int cost = 150 * DrillLevel;
        if (Cash < cost) return $"Drill upgrade costs ${cost}";
        Cash -= cost;
        DrillLevel++;
        SaveProgress();
        return $"Drill upgraded to level {DrillLevel}";
    }

    public string BuyCargo()
    {
        int cost = 100 * (CargoMax / 5);
        if (Cash < cost) return $"Cargo upgrade costs ${cost}";
        Cash -= cost;
        CargoMax += 5;
        SaveProgress();
        return $"Cargo bay expanded to {CargoMax} slots";
    }
}
