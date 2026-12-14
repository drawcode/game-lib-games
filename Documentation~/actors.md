<img src="images/area-actors.svg" alt="Actors and weapons" width="100%">

# Actors and weapons

Players, enemies and what they carry and shoot.

Folders: `Game/Actor`, `Game/Actor/Weapon`, `Game/Item`.

## Key types

| Type | What it does |
|---|---|
| `BaseGamePlayerController` | The core character controller: movement, health, attacks, mounts, animation |
| `BaseGamePlayerThirdPersonController` | Third-person movement |
| `BaseGamePlayerNavMeshAgentController`, `...FollowController` | NavMesh-driven characters and followers |
| `BaseGameActor`, `BaseGameEnemy` | Actor and enemy bases |
| `BaseGamePlayerInventory` | Items a player carries (`IGamePlayerItem`) |
| `BaseGamePlayerIndicator` | On-screen and off-screen markers for targets |
| `GameWeaponController`, `GameWeaponLauncher`, `GameWeaponBase` | Weapons and what they fire |
| `GameMoverBullet`, `GameMoverMissile`, `GameRayShoot` | Projectiles and hitscan |
| `GameDamage`, `GameDamageManager`, `GameChainDamage`, `GameExplosion` | Damage, chained damage and explosions |

## Notes

- Controllers read their tuning from data rows (game-lib-engine's data objects), so a new character is
  mostly data.
- Input comes through `GameInputActions` in `Game/Events`, which reads an action map (move, run,
  fire, skill), with the older fire buttons as a fallback.
- The player tests (`GamePlayer*Tests`) cover capsule size, hit areas, identity, impact moves and
  indicator pulses.
