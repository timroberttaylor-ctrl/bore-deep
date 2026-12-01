using System.Collections.Generic;
using UnityEngine;

// Radio messages from Control, shown the first time a moment happens and never again.
// "Seen" flags are stored in PlayerPrefs, so they persist between sessions.
public static class Transmissions
{
    static readonly Dictionary<string, string> Lines = new Dictionary<string, string>
    {
        { "intro",      "Control to pod. Welcome to Bore Deep. Fuel is your lifeline. Sell ore at the station, refuel, and repair before you go back down." },
        { "first_sale", "Sale confirmed. The buyers up top are happy with that load. Keep it coming." },
        { "first_gem",  "Gem signature on the scanner. Those are worth a fortune. Get it home in one piece." },
        { "lava",       "Lava detected in your sector. Hull integrity is falling. Get clear of the orange." },
        { "low_fuel",   "Fuel is running low. Start climbing now, or the tow crew will be coming for you." },
        { "first_tow",  "Pod recovered by the tow crew. Fee deducted. Next time, watch the fuel gauge." },
        { "zone_1",     "Stone Caves unlocked. The rock is harder down here. Your drill may need an upgrade." },
        { "zone_2",     "Gold Veins unlocked. Good work, pilot. The deeper you go, the richer the seams." },
        { "zone_3",     "Crystal Depths unlocked. This is the end of the survey map. Everything below is yours to find." },
    };

    // Returns the line the first time it is asked for, then null. Used when a line must be
    // appended to another message (so it is not overwritten).
    public static string Take(string key)
    {
        if (!Lines.TryGetValue(key, out string text)) return null;
        string flag = "tx_" + key;
        if (PlayerPrefs.GetInt(flag, 0) == 1) return null;
        PlayerPrefs.SetInt(flag, 1);
        PlayerPrefs.Save();
        return text;
    }

    public static void Once(string key, System.Action<string> notify)
    {
        if (notify == null) return;
        string text = Take(key);
        if (text != null) notify(text);
    }
}
