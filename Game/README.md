# Game

The game systems of game-lib-games. The guides in [`Documentation~/`](../Documentation~/README.md) go
deeper.

| Folder | What it holds | Guide |
|---|---|---|
| `Actor/` | Player and enemy controllers, inventory, indicators; `Weapon/` holds weapons, projectiles and damage | [actors](../Documentation~/actors.md) |
| `Audio/` | Game audio data and effects, microphone recording (`GAME_NO_MICROPHONE` strips it) | |
| `Camera/` | Smooth follow, follow zoom, isometric rig and camera modes | [world](../Documentation~/world.md) |
| `Controller/` | Game, UI, AI, item, store, audio and custom controllers, content gates, perf tiers | [progression](../Documentation~/progression.md) |
| `Data/` | Runtime data for rounds, players and actors, and XP level rows | [progression](../Documentation~/progression.md) |
| `Effects/` | Mirror reflection | |
| `Enums/` | Shared game enums (state, running state, camera view, controller state) | |
| `Events/` | Game event names, input actions, touch sticks, key codes, UI event relays | [actors](../Documentation~/actors.md) |
| `Gameplay/` | Card game models (blackjack, poker), grappling hook | |
| `Item/` | The player item interface and types | |
| `Level/` | Level codes, arcade levels, waves, tutorials, worlds list, level items; `LevelEditor/` is the in-game editor | [levels](../Documentation~/levels.md) |
| `Minigame/` | A placeholder controller | |
| `Objects/` | Interactive objects: mounts, boosts, attractors, bouncy objects, endless track pieces, custom characters | [vehicles](../Documentation~/vehicles.md) |
| `Progression/` | Statistics, achievements, XP | [progression](../Documentation~/progression.md) |
| `Race/` | Race sessions, AI riders, ghosts, qualifying, cups and career, goals (`USE_AGNOSTIC_VEHICLE`) | [racing](../Documentation~/racing.md) |
| `Vehicle/` | `Arcade/` fixed-step vehicles (`USE_AGNOSTIC_VEHICLE`), `AI/` waypoint cars | [vehicles](../Documentation~/vehicles.md) |
| `World/` | Zones, goals, spawns, boundaries, edge display | [world](../Documentation~/world.md) |
