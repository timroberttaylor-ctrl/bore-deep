using System.Collections.Generic;
using UnityEngine;

// On-screen UI: status bar, touch d-pad, and station action buttons.
// Touch input is read directly so holding a d-pad button keeps the vehicle moving.
public class GameHUD : MonoBehaviour
{
    public PlayerVehicle Player;

    // Scale all UI. Raise this if buttons look too small on your iPhone.
    public float UiScale = 1f;

    public Vector2 TouchMove { get; private set; }

    string message = "";
    float messageUntil;
    readonly List<Vector2> pointers = new List<Vector2>();
    GUIStyle labelStyle, buttonStyle;

    public void Notify(string msg)
    {
        message = msg;
        // Short messages stay 2.5 s; longer radio transmissions stay up long enough to read (max 8 s).
        float seconds = Mathf.Clamp(2.5f + msg.Length * 0.05f, 2.5f, 8f);
        messageUntil = Time.realtimeSinceStartup + seconds;
    }

    void OnGUI()
    {
        if (Player == null) return;

        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(16 * UiScale),
                fontStyle = FontStyle.Bold
            };
            labelStyle.normal.textColor = new Color(0.1f, 0.1f, 0.1f);
            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(18 * UiScale)
            };
        }

        float s = UiScale;
        float W = Screen.width;
        float H = Screen.height;

        // Status bar
        GUI.Label(new Rect(10 * s, 8 * s, W, 30 * s),
            $"Fuel {Mathf.CeilToInt(Player.Fuel)}/{Mathf.RoundToInt(Player.MaxFuel)}   " +
            $"Hull {Mathf.CeilToInt(Player.Hull)}/{Mathf.RoundToInt(Player.MaxHull)}   " +
            $"Cargo {Player.CargoCount}/{Player.CargoMax}   " +
            $"Cash ${Player.Cash}   Drill L{Player.DrillLevel}",
            labelStyle);

        // Cargo icons with counts, one row under the status bar
        float ix = 10 * s, iy = 40 * s, icon = 28 * s;
        foreach (var kv in Player.Cargo)
        {
            if (kv.Value <= 0) continue;
            Texture2D tex = TileArt.IconTexture(kv.Key);
            if (tex != null) GUI.DrawTexture(new Rect(ix, iy, icon, icon), tex);
            GUI.Label(new Rect(ix + icon + 2 * s, iy, 60 * s, icon), "x" + kv.Value, labelStyle);
            ix += icon + 60 * s;
        }

        // Depth, current zone and the goal to open the next one
        Vector2Int cellNow = WorldGrid.WorldToCell(Player.transform.position);
        int depth = Mathf.Max(0, cellNow.y);
        ZoneDef zone = Zones.ForRow(depth);
        string goal = Player.Unlocked < Zones.All.Length - 1
            ? $"Goal ${Zones.All[Player.Unlocked].Goal} (have ${Player.TotalEarned})"
            : "Final zone";
        GUI.Label(new Rect(10 * s, 72 * s, W - 180 * s, 30 * s),
            $"Depth {depth}m  {zone.Name}  {goal}", labelStyle);

        // D-pad (bottom left)
        float bs = 90 * s, gap = 10 * s;
        float leftX = 20 * s, midX = leftX + bs + gap, rightX = midX + bs + gap;
        float rowTop = H - 3 * bs - 2 * gap - 15 * s;
        float rowMid = rowTop + bs + gap, rowBot = rowMid + bs + gap;

        Rect up = new Rect(midX, rowTop, bs, bs);
        Rect left = new Rect(leftX, rowMid, bs, bs);
        Rect right = new Rect(rightX, rowMid, bs, bs);
        Rect down = new Rect(midX, rowBot, bs, bs);

        CollectPointers();
        TouchMove = ReadMove(up, down, left, right);

        GUI.Button(up, "^", buttonStyle);
        GUI.Button(left, "<", buttonStyle);
        GUI.Button(right, ">", buttonStyle);
        GUI.Button(down, "v", buttonStyle);

        // Station actions (top right, only inside the station)
        if (SurfaceStation.Contains(Player.transform.position))
        {
            float bw = 160 * s, bh = 40 * s;
            float bx = W - bw - 12 * s;
            float by = 45 * s;
            float step = bh + 6 * s;

            if (GUI.Button(new Rect(bx, by, bw, bh), "Sell cargo", buttonStyle))
                Notify(Player.Sell());
            by += step;
            if (GUI.Button(new Rect(bx, by, bw, bh), "Refuel", buttonStyle))
                Notify(Player.Refuel());
            by += step;
            if (GUI.Button(new Rect(bx, by, bw, bh), "Repair", buttonStyle))
                Notify(Player.Repair());
            by += step;
            if (GUI.Button(new Rect(bx, by, bw, bh), "Upgrade drill", buttonStyle))
                Notify(Player.BuyDrill());
            by += step;
            if (GUI.Button(new Rect(bx, by, bw, bh), "Upgrade cargo", buttonStyle))
                Notify(Player.BuyCargo());
        }

        // Event message
        if (Time.realtimeSinceStartup < messageUntil)
            GUI.Label(new Rect(W * 0.5f - 250 * s, H * 0.3f, 500 * s, 40 * s), message, labelStyle);
    }

    // Collects active touches (or the mouse in the Editor) in GUI coordinates (origin top-left).
    void CollectPointers()
    {
        pointers.Clear();
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                pointers.Add(new Vector2(t.position.x, Screen.height - t.position.y));
            }
        }
        else if (Input.GetMouseButton(0))
        {
            pointers.Add(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y));
        }
    }

    Vector2 ReadMove(Rect up, Rect down, Rect left, Rect right)
    {
        Vector2 v = Vector2.zero;
        foreach (var p in pointers)
        {
            if (left.Contains(p)) v.x -= 1f;
            if (right.Contains(p)) v.x += 1f;
            if (up.Contains(p)) v.y += 1f;
            if (down.Contains(p)) v.y -= 1f;
        }
        return v;
    }
}
