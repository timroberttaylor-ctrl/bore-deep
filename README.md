# Bore Deep - Prototype (Unity, iOS)

Placeholder art is generated in code. No external assets are required, so nothing here is copied from the original game.

## Setup (on your Mac/PC)

1. Unity Hub -> New project -> **2D (URP or Built-in)**, Unity 6.x.
2. Copy the `Assets/Scripts` folder into your project's `Assets` folder.
3. **Edit -> Project Settings -> Player -> Other Settings -> Active Input Handling**: set to **Both** (or **Input Manager (Old)**). The scripts use the legacy `Input` class.
4. In a new empty scene, create an empty GameObject named `Game` and add the **GameBootstrap** component.
5. Press Play. Use arrow keys or WASD. Mouse clicks also drive the on-screen buttons in the Editor.

## Controls

- Move: arrow keys/WASD, or the on-screen d-pad (bottom left).
- Dig: push into rock. Digging is automatic while you keep pushing.
- Sell, refuel, repair and upgrade: drive into the grey station box above ground, then use the buttons top right.
- Out of fuel or hull damage: you're towed to the surface, lose cargo, and pay a fee.
- Lava (orange tiles) damages the hull. Stay out of it.
- Zones: the mine has four zones (Topsoil, Stone Caves, Gold Veins, Crystal Depths). A grey granite barrier row separates them. Earn lifetime sales to open the next barrier: $300, $1,500, then $4,000. The HUD shows depth, zone and the next goal.

## iOS build

1. File -> Build Profiles (or Build Settings) -> iOS -> Switch Platform.
2. Player Settings: set a unique **Bundle Identifier** (for example `com.yourname.boredeep`), Default Orientation: **Landscape Left**.
3. Build, open the generated Xcode project on a Mac, set your Team under Signing, then Run on a device.
4. Test touch on a real iPhone. The d-pad and station buttons may need `UiScale` adjusted in `GameHUD` (for example 1.5 or 2).

## Tuning knobs (all in code)

- `PlayerVehicle`: `MoveSpeed`, `MoveFuelPerSec`, `DigFuelPerSec`, `TowFee`, `FuelPrice`, `RepairPrice`, upgrade costs.
- `TileData`: `Hardness`, `Value`, `BaseColor`.
- `Zones.cs`: zone row ranges, unlock goals, stone and lava chances, and ore tables per zone.
- `WorldGrid`: `Width`, `Depth`, and `RollTile` (reads its rules from `Zones`).
- `GameBootstrap.Seed`: change it for a different world layout.

## Not in this prototype yet

- Gas pockets, cave-ins, and water hazards.
- Ads and in-app purchases (the Unity LevelPlay or AdMob and Unity IAP SDKs go in after the core loop feels right).
- Saving progress between sessions.
- Full zone balance. Goals and ore rates are first guesses and need playtesting.

## Notes

- The tilemap uses `UnityEngine.Tilemaps`. If the compiler can't find it, install the **2D Tilemap Editor** package via Package Manager.
- Touch coordinates are matched to GUI coordinates in `GameHUD.CollectPointers`. If a d-pad button responds in the wrong place on device, check that `Screen.height` and touch coordinates are in the same units on your device.
