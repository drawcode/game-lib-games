<img src="images/area-progression.svg" alt="Progression" width="100%">

# Progression

What a player earns and unlocks.

Folders: `Game/Progression`, `Game/Controller/GameContentGate.cs`, `Game/Data`.

## Key types

| Type | What it does |
|---|---|
| `BaseGamePlayerProgress` | Records round results into the profile: statistics, achievements, XP |
| `BaseGameStatisticCodes`, `BaseGameAchievementCodes` | The code names stats and achievements are stored under |
| `GameContentLevels`, `GameContentLevel` | XP-to-level rows |
| `GameContentGate` | Hides or teases content (roster items, levels, worlds) until the player reaches its level |

## Example

```csharp
GameContentGate.BeginRound();                        // snapshot the level for this round's spawns
int level  = GameContentGate.LevelForXP(1250.0);
bool open  = GameContentGate.IsUnlocked(3, level);   // minLevel, level
bool item  = GameContentGate.IsUnlocked(dataObject); // the row's min_level against the live level
```

## Notes

- Items, levels and worlds carry an optional `min_level` (absent means always open). The level comes
  from XP through the level rows.
- Locked content is hidden, except the next few locked items, which screens can show greyed as a
  teaser.
- Spawns read the level taken at `BeginRound`, so XP picked up mid-round never adds enemies mid-round.
  Screens read the live level.
- Two feature gates (see game-lib-engine's `FeatureGates`) make the policy a data edit:
  `content-lock` turns gating off, and `content-lock-teasers` hides locked content without teasers.
- Rows tagged `test` show only in the Editor and development builds (the `dev-test-content` gate).
- Store, currency and purchases sit in `BaseStoreController` and `Networks/ProductNetworks`.
