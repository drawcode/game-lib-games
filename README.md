<p align="center"><img src="Documentation~/images/hero.svg" alt="game-lib-games: game systems on top of game-lib-engine" width="100%"></p>

<p align="center">
  <a href="LICENSE.md"><img src="https://img.shields.io/badge/license-MIT-fbc743?style=flat-square" alt="MIT license"></a>
  <img src="https://img.shields.io/badge/Unity-6-43e5fb?style=flat-square" alt="Unity 6">
  <img src="https://img.shields.io/badge/C%23-source-b18cff?style=flat-square" alt="C# source">
  <a href="https://github.com/drawcode/game-lib-engine"><img src="https://img.shields.io/badge/needs-game--lib--engine-62fb43?style=flat-square" alt="needs game-lib-engine"></a>
</p>

**The game systems a Unity game is built from.** Game and UI controllers, players and enemies,
weapons, vehicles, racing, levels and a level editor, world zones, cameras and progression, as plain
C# source on top of [game-lib-engine](https://github.com/drawcode/game-lib-engine).

- **Data-driven.** Levels, vehicles, AI riders, cups and goals are JSON rows, so new content is mostly
  a data edit.
- **Opt-in.** Newer systems switch on from their data or a define. A game that doesn't use them runs the
  older path unchanged.
- **Testable cores.** Fixed-step vehicles, seeded qualifying and pure helpers such as follow zoom are
  covered by EditMode tests.

Read the guides: **[Documentation~/](Documentation~/README.md)**

## What's inside

<a href="Documentation~/vehicles.md"><img src="Documentation~/images/area-vehicles.svg" alt="Vehicles" width="100%"></a>
Fixed-step (60 Hz) arcade vehicles with stunts, boosts and rider mounts, plus a wheel-collider car kit
with waypoint AI.

<a href="Documentation~/racing.md"><img src="Documentation~/images/area-racing.svg" alt="Racing" width="100%"></a>
Race sessions on a grid with laps and places, AI riders with profiles, ghost laps, seeded qualifying, and cups
with a career.

<a href="Documentation~/actors.md"><img src="Documentation~/images/area-actors.svg" alt="Actors and weapons" width="100%"></a>
Player and enemy controllers (third person and NavMesh), inventory, on-screen indicators, weapons,
projectiles and damage.

<a href="Documentation~/levels.md"><img src="Documentation~/images/area-levels.svg" alt="Levels and editor" width="100%"></a>
Typed level codes, arcade levels generated from missions, enemy waves, tutorials, and a drag-and-drop
level editor in the game.

<a href="Documentation~/world.md"><img src="Documentation~/images/area-world.svg" alt="World and cameras" width="100%"></a>
Action zones (attack, build, defend, repair, collect, save), goals, spawns, boundaries with an edge
display, and follow and isometric cameras.

<a href="Documentation~/progression.md"><img src="Documentation~/images/area-progression.svg" alt="Progression" width="100%"></a>
XP and levels, statistics, achievements, and content gated by player level.

<details>
<summary><b>Also in the box</b></summary>

| Folder | What it gives you |
|---|---|
| `Game/Controller` | `BaseGameController` (rounds, pause, players), `BaseUIController`, AI, item, store and audio controllers |
| `Game/Objects` | Interactive level objects: mounts, boosts, attractors, bouncy objects, endless track pieces |
| `Game/Events` | Game event names, input actions, touch sticks, UI event relays |
| `Game/Gameplay` | Card game models (blackjack, poker) and a grappling hook |
| `Networks` | Wrappers for leaderboards, achievements, social, analytics, cloud and purchases, each behind a define |
| `Tools` | Drag helpers, FPS display |
| `Assets/Shaders` | Curved-world shaders |

The full folder map is in [Game/README.md](Game/README.md).

</details>

## Quick look

```csharp
// Level codes: "<kind>-<world>-<n>"
string code = GameLevelCodes.Format("mission", 1, 4);   // "mission-1-4"
string kind = GameLevelCodes.Kind(code);                // "mission"
string mine = GameLevelCodes.NextFreeCreated(1);        // the next free "create-1-n"

// Content gated by player level
GameContentGate.BeginRound();
int level = GameContentGate.LevelForXP(1250.0);
bool open = GameContentGate.IsUnlocked(minLevel: 3, level: level);

// Camera zoom from how crowded the screen is (a pure function, no scene needed)
GameFollowZoomTuning tuning = GameFollowZoomTuning.Defaults();
float target = GameFollowZoom.Target(1.5f, in tuning);
```

## Install

Add [game-lib-engine](https://github.com/drawcode/game-lib-engine) first, then this lib next to it as a
git submodule (or a copy) under `Assets/`:

```
git submodule add https://github.com/drawcode/game-lib-engine.git Assets/Code/Libs/game-lib-engine
git submodule add https://github.com/drawcode/game-lib-games.git  Assets/Code/Libs/game-lib-games
```

- **Unity 6** (built and tested on 6000.x). Set `USE_GAME_LIB_GAMES` so the engine turns on its hooks
  into this lib.
- The root assembly definition ships disabled (`game-lib-games.1asmdef`), so the code compiles into
  your project's own assembly.
- **Racing, arcade vehicles and the isometric camera** need `USE_AGNOSTIC_VEHICLE` and the
  engine-agnostic core (the `Agnostic.*` assemblies), which is not published yet. Without that define
  they compile to nothing.
- Some controller code expects types from sibling libs (UI, multiplayer, ads and purchases). Those
  parts are listed in [Getting started](Documentation~/getting-started.md).

## Tests

`Tests/Editor` holds NUnit EditMode tests for racing, vehicles, cameras, level codes, arcade levels,
tutorials and player controllers. Run them in **Window > General > Test Runner > EditMode**. See
[Tests/README.md](Tests/README.md).

<details>
<summary><b>Older code you will meet</b></summary>

This lib has been in use since 2014, and not every part is current.

- NGUI code paths (`USE_UI_NGUI_2_7`, `USE_UI_NGUI_3`) stay for older projects. NGUI is not included.
- Several `Networks` wrappers target services that have since closed or changed (Everyplay, older
  plugin-based store and social SDKs). They only compile with their define.
- `DEFINES.md` predates the current code, so some of its names differ from what the code reads.
  [Getting started](Documentation~/getting-started.md#scripting-defines) lists the defines the code
  uses.
- `package.json` predates the current code, and its Unity field is not the real minimum.

</details>

## Third-party code

These parts were written by others and keep their own headers and licenses: the waypoint AI driver
kit in `Game/Vehicle/AI`, `MirrorReflection` (Unity Standard Assets), the `UITweener` port in
`Tools`, and the curved-world shaders in `Assets/Shaders`.

## Made by

This lib and [game-lib-engine](https://github.com/drawcode/game-lib-engine) run in our studios' games.

<p>
  <a href="https://drawcode.com"><img src="Documentation~/images/brand/drawcode.svg" alt="drawcode: design and develop" height="64"></a>&nbsp;
  <a href="https://drawk.com"><img src="Documentation~/images/brand/drawk.svg" alt="drawk: product research and develop" height="64"></a>&nbsp;
  <a href="https://drawlabs.com"><img src="Documentation~/images/brand/drawlabs.svg" alt="drawlabs: game studio" height="64"></a>
</p>

[drawcode.com](https://drawcode.com) · [drawk.com](https://drawk.com) · [drawlabs.com](https://drawlabs.com)

## License

[MIT](LICENSE.md)
