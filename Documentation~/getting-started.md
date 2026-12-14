# Getting started

## Requirements

- **Unity 6** (built and tested on 6000.x).
- **[game-lib-engine](https://github.com/drawcode/game-lib-engine)**, next to this lib under `Assets/`.
- **For racing, arcade vehicles and the isometric camera only:** the engine-agnostic core (the
  `Agnostic.*` assemblies) and `USE_AGNOSTIC_VEHICLE`. The core is not published yet.

## What a project provides

This lib is the shared layer under several games, and it expects the game to provide a few things:

| Expected | Where it comes from |
|---|---|
| App classes such as `GameProfiles` and `AppConfigs` | Your game's own code. They hold the game's profile and its config values |
| `AdNetworks`, `ProductNetworkType` | A separate ads and purchases lib that is not published. Without it, stub these two types in your game |
| Optional UI layer (`USE_GAME_LIB_GAMES_UI`) | [game-lib-games-ui](https://github.com/drawcode/game-lib-games-ui) |
| Optional multiplayer (`USE_GAME_LIB_GAMEVERSES`) | [game-lib-gameverses](https://github.com/drawcode/game-lib-gameverses) |

The libs do not yet build in an empty project on their own. The parts that need nothing beyond the
engine (level codes, content gates, follow zoom, zones, weapons, the level editor) are the easiest to
lift into your own code.

## Install

```
git submodule add https://github.com/drawcode/game-lib-engine.git Assets/Code/Libs/game-lib-engine
git submodule add https://github.com/drawcode/game-lib-games.git  Assets/Code/Libs/game-lib-games
```

Then set `USE_GAME_LIB_GAMES` in **Project Settings > Player > Scripting Define Symbols**. The root
`game-lib-games.1asmdef` is disabled on purpose, so the code compiles into your project's own assembly
alongside game-lib-engine.

## Scripting defines

None are needed for the core systems. Each define turns on a system or an integration.

| Define | Turns on |
|---|---|
| `USE_GAME_LIB_GAMES` | Set in your project so game-lib-engine calls into this lib |
| `USE_AGNOSTIC_VEHICLE` | `Game/Race`, `Game/Vehicle/Arcade`, the isometric camera rig and their tests |
| `USE_GAME_LIB_GAMES_UI` | Hooks into the games UI lib |
| `USE_GAME_LIB_GAMEVERSES` | Hooks into the multiplayer lib |
| `ENABLE_FEATURE_GAME_MODE_*`, `ENABLE_FEATURE_*` | Which mode screens and settings panels `BaseUIController` offers (arcade, challenge, coop, missions, training, worlds, levels, settings, products, character customize, networking, AR, VR) |
| `NETWORK_USE_UNITY`, `NETWORK_PHOTON` | Networked play paths |
| `GAMENETWORK_*` | Leaderboards and achievements (Game Center, Google Play) |
| `PURCHASE_USE_UNITY` | Unity IAP in `ProductNetworkUnity` |
| `ANALYTICS_UNITY`, `ANALYTICS_GAMEANALYTICS` | Analytics wrappers |
| `GAME_NO_MICROPHONE` | Strips microphone recording, so no microphone permission is requested |
| `USE_UI_NGUI_2_7`, `USE_UI_NGUI_3` | Legacy NGUI paths (NGUI not included) |

[`DEFINES.md`](../DEFINES.md) is the older, longer list shared across the sibling libs. Where its
names differ from this table, this table matches the code.

## Tests

NUnit EditMode tests in `Tests/Editor`. Run them in **Window > General > Test Runner > EditMode**, or:

```
Unity -batchmode -projectPath <your project> -runTests -testPlatform EditMode -testResults results.xml
```

The race, vehicle and camera tests run only with `USE_AGNOSTIC_VEHICLE`. Two arcade-level tests read
a game's shipped level data from `Resources` and are skipped when it is not there.

## Namespaces

Most types are in the global namespace (`GameRace`, `GameLevelCodes`, `BaseGameController`) and use
game-lib-engine's `Engine.*` namespaces. Tests use `Game.*.Tests`.
