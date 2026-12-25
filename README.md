# Nightfang NX-7

**A flyable twin-turbine combat helicopter for 7 Days to Die V3.5 (PC).**

In vanilla you have to choose: the gyrocopter flies but carries little, the 4x4 carries a lot but
stays on the ground. The **Nightfang NX-7** is a new, separate vehicle that does both - its own model
and its own rotor and turbine sound, the cargo space of a 4x4 and five mod slots. The vanilla
vehicles are not changed.

An independent development by **Eltern vs Zombies**, released under the **MIT License**.
Player download page: [Nexus Mods](https://www.nexusmods.com/games/7daystodie) (search for
*Nightfang NX-7*). Ready-made archives are attached to the
[Releases page](https://github.com/hewal-dev/NightfangHelicopter/releases).

---

## Features

- **Own helicopter:** new model with matte black combat stripes, spinning main rotor and tail fan,
  landing gear that retracts in flight
- **90 storage slots** like the 4x4, up to 110 with two Vehicle Storage Mods
- **4 seats**, 6 with the Vehicle Expanded Seating Mod
- **5 mod slots:** accepts all 4x4 vehicle mods plus Vehicle Armor
- **Visible mods:** installed vehicle mods show up on the helicopter (storage pods under the wings,
  wing-tip tanks, roof scoop and exhausts, filter boxes, light bar, armor plates, nose plow, extra
  seats), and you can see whether one or two storage mods are fitted
- **Level flight:** one key keeps your altitude, or lets you hover on the spot
- **Stronger searchlight:** with the Off Road Headlights Mod the light is much brighter and wider,
  and lights up the ground from 30 m and higher
- **Top speed:** about 99 km/h, about 115 km/h with turbo
- English and German texts

## Controls

Default keys. If you changed your vehicle controls in the game, your own keys apply, except for
**X**, which is fixed for level flight.

| Key | Action |
|-----|--------|
| W | more lift - nose level: climb, nose lowered: fly forward |
| C | lower the nose |
| Space | raise the nose, also used to slow down |
| S | less lift, you descend |
| A / D | turn left / right |
| Shift | turbo: faster, but twice the fuel per kilometre |
| X (in the air) | level flight on / off |
| X (on the ground, at trader gates) | horn |
| F | lights on / off |

---

## Installation

1. Download `Nightfang-NX-7-<version>.zip` from the
   [Releases page](https://github.com/hewal-dev/NightfangHelicopter/releases) (or build from source,
   below).
2. Extract the `NightfangHelicopter` folder into your mods directory:

   ```
   .../7 Days To Die/Mods/NightfangHelicopter/
   ```

   It should contain `NightfangHelicopter.dll`, `ModInfo.xml`, `Config/`, `Resources/` and
   `UIAtlases/`. **Do not add `0Harmony.dll` here:** the game ships Harmony itself in
   `<Mods>/0_TFP_Harmony/` (Harmony 2.13) and an extra copy inside a mod folder can produce errors
   at startup.
3. **Disable EAC** (Easy Anti-Cheat) - required for any Harmony mod.
4. Fully restart the game. `[NightfangHelicopter] Version <version> geladen.` appears in the client
   log.

**Multiplayer:** the mod adds a new vehicle with its own model, so it has to be installed on the
server or host **and** on every client. Dedicated servers have not been tested yet.

**Uninstalling:** empty the storage and pick up every Nightfang first, then close the game and
delete the `NightfangHelicopter` folder. Helicopters, their parts and anything still stored inside
are lost once the mod is gone. Continuing a world after removing the mod has not been tested, so back
up your save.

---

## Requirements

- 7 Days to Die **V3.5 (b16)** - other game versions have not been tested
- Easy Anti-Cheat disabled
- No additional download: Harmony is provided by the game itself in `Mods/0_TFP_Harmony`

---

## Building from Source

The mod is plain C# compiled against the game's own assemblies. Nothing is bundled from the game -
you compile against your own local installation.

### Requirements

- **7 Days to Die v3.x** installed locally (used only as a compile-time reference)
- **Mono** (`mcs`) on Linux, or the .NET Framework compiler (`csc`) on Windows
- `0Harmony.dll` from your own installation at `<Game>/Mods/0_TFP_Harmony/0Harmony.dll`
  (Harmony 2.13, MIT-licensed). The build script picks it up automatically - never copy a Harmony
  DLL into a mod folder.
- **The two compiled asset bundles** `Resources/nightfang.unity3d` (model) and
  `Resources/nightfangsounds.unity3d` (sounds). They are built outside this repository with Blender
  and Unity and are **not** committed (see *Asset pipeline* below). They ship inside the release
  archive; copy them into `Resources/` before building. The build script stops with a plain message
  if they are missing.

### Linux (Mono)

```bash
# auto-detect the game directory
bash build.sh

# or point it explicitly
bash build.sh "/path/to/7 Days To Die"
GAME_DIR="/path/to/7 Days To Die" bash build.sh
```

The script checks its prerequisites (compiler, game assemblies, Harmony, asset bundles) and fails
with a clear message if something is missing. It writes `bin/NightfangHelicopter.dll` and prepares
the ready-to-copy runtime tree in `dist/NightfangHelicopter/` (DLL, `ModInfo.xml`, `Config/`,
`Resources/`, `UIAtlases/`).

### Windows

No MSBuild project is shipped - the compile line from `build.sh` maps directly to the compiler:

```bat
csc -target:library -out:NightfangHelicopter.dll ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\mscorlib.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\System.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\System.Core.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\netstandard.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\Assembly-CSharp.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\Assembly-CSharp-firstpass.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\LogLibrary.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\UnityEngine.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\UnityEngine.CoreModule.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\UnityEngine.PhysicsModule.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\7DaysToDie_Data\Managed\UnityEngine.InputLegacyModule.dll" ^
    -r:"C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\Mods\0_TFP_Harmony\0Harmony.dll" ^
    _quellen\csharp\NightfangGear.cs _quellen\csharp\NightfangBeam.cs _quellen\csharp\NightfangStorage.cs
```

Then copy `NightfangHelicopter.dll`, `ModInfo.xml`, `Config/`, `Resources/` and `UIAtlases/` into
`.../7 Days To Die/Mods/NightfangHelicopter/`.

---

## How it works

- `Config/vehicles.xml` defines `vehicleNightfang` as a separate vehicle entity. The flight values
  start from the MD-500 helicopter settings (see Credits); the model, the sound and the mod parts
  are the mod's own. `Config/recipes.xml`, `items.xml`, `progression.xml` and `entityclasses.xml`
  hook the helicopter into vehicle crafting at skill 100 (workbench, own chassis and
  rotors & avionics parts). `Config/Localization.csv` carries the English and German texts,
  `Config/sounds.xml` and `Config/nav_objects.xml` the sound and map definitions.
- `NightfangGear.cs` is the Harmony entry point. It patches `EntityVehicle.PostInit` and adds three
  components to a `vehicleNightfang`: the retracting landing gear, the level-flight assist and the
  searchlight controller. Further postfixes cover the banking in turns, the nose hold, the
  `M/Storage2` node when a second Vehicle Storage Mod is installed, and the horn key, which is
  suppressed in the air only. The version is logged here via `ModEntry.Version`.
- `NightfangBeam.cs` holds the pure searchlight calculation (no game classes, so a Unity light test
  can use the same code): beam direction, angle, range and intensity as a function of the height
  above ground, with a separate ground spot that stays steady while pitching.
- `NightfangStorage.cs` fixes two interface behaviours found in 7 Days to Die V3.5 (b16):
  vehicle storage and maintenance windows close as soon as the player is more than 5 m from the
  vehicle centre, while the long nose can still be targeted from further away - so `vehicleNightfang`
  gets 7 m; and the bag container binding `hasslotlocks` no longer crashes when the bag was already
  emptied after a grid resize.

### Asset pipeline (not part of this repository)

The 3D model, the Unity bundles and the synthesized sounds are built on the author's machine with
Blender, Unity and a Python sound script. Those pipelines reference local tools and the game's
bundles and are therefore not portable source; they are left out of the repository. The finished
bundles ship inside the release archive and are copied into `Resources/` for a build.

---

## Compatibility and known limitations

- The Nightfang is added as a separate vehicle and should work alongside other vehicle mods.
  Conflicts are possible with mods that change the vehicle controls or the behaviour of vehicle
  lights in the game code, and with overhauls that replace the vehicle crafting skill.
- The gun under the nose is decoration, the helicopter has no weapons.
- The nose is longer than the collision area and can dip into walls when you fly right up to them.
- The searchlight casts no shadows, so its light can pass through walls and roofs.
- Lift fades out near the top of the world, there is a maximum altitude.
- If the terrain below you has not loaded yet, the game stops the helicopter in the air until it has.
- Continuing a world after removing the mod has not been tested.

---

## Project Layout

```
NightfangHelicopter/
├── _quellen/csharp/
│   ├── NightfangGear.cs         Harmony entry, gear, flight assist, visible mods
│   ├── NightfangBeam.cs         Searchlight calculation (pure math, shared with the light test)
│   └── NightfangStorage.cs      Storage/maintenance reach and bag container fix
├── Config/                      vehicles.xml, recipes, items, progression, localization, sounds
├── Resources/                   Unity bundles (from the release archive, not committed)
├── UIAtlases/                   Icons for the item, the chassis and the placeable
├── ModInfo.xml                  Mod metadata (version lives here)
├── build.sh                     Portable build script (Mono), creates bin/ and dist/
├── CHANGELOG.md                 Version history
├── NEXUS_DESCRIPTION_EN.md      Mod page text (BBCode)
├── NEXUS_DESCRIPTION_DE.md      German version of the page text
└── LICENSE                      MIT
```

---

## Credits and License

Developed by **Eltern vs Zombies** - [YouTube channel](https://www.youtube.com/@ElternVSZombies).

Some of the flight values go back to the MD-500 helicopter settings by **arramus** and **Bdubayah**
(Vehicles AIO). Thank you!

Uses [Harmony](https://github.com/pardeike/Harmony) (MIT), which 7 Days to Die ships with the game
itself; no Harmony binary is part of this repository or of the release package.

Licensed under the MIT License, see [LICENSE](LICENSE). The mod may be modified and included in other
projects, such as overhauls, as long as **Eltern vs Zombies** is credited as the original author.

This project is not affiliated with or endorsed by The Fun Pimps.
