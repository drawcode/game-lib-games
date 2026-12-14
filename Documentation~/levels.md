<img src="images/area-levels.svg" alt="Levels and editor" width="100%">

# Levels and editor

Level data, the codes that name levels, levels generated for arcade play, and an editor players use in
the game.

Folders: `Game/Level`, `Game/Level/LevelEditor`.

## Key types

| Type | What it does |
|---|---|
| `GameLevelCodes` | Level codes of the form `<kind>-<world>-<n>` (`mission`, `tutorial`, `test`, `arcade`, `create`), plus `IsTaken` and `NextFreeCreated` |
| `GameLevelCodeMigration` | Moves older numeric codes to typed ones |
| `GameArcadeLevels` | Builds an arcade level row from a play type's missions in a world: it starts from the easiest one and scales towards the hardest, with the same result every time |
| `GameArcadeWaves` | Enemy waves for the waves play type: wave size, alive cap, breaks, stage goals |
| `GameTutorials` | Sends a first-time player through a tutorial before a mission |
| `GameWorldsList` | What the worlds panel shows |
| `GameLevelObjects`, `GameLevelItemObject`, `GameLevelItemSources` | Level item and template data |
| `GameDraggableEditor`, `GameDraggableLevelItem` | The in-game level editor: drag items onto a grid, save, and play the level |

## Example

```csharp
string code = GameLevelCodes.Format("mission", 1, 4);   // "mission-1-4"
string kind = GameLevelCodes.Kind(code);                // "mission"
bool taken  = GameLevelCodes.IsTaken("create-1-1");
string next = GameLevelCodes.NextFreeCreated(1);        // the next free "create-1-n"
```

## Notes

- A game with no tutorial rows never gates on tutorials, and a game that doesn't configure the editor
  gets the original editor behaviour.
- `GameArcadeLevelsTests`, `GameArcadeStageTrackingTests`, `GameLevelCodeMigrationTests` and
  `GameTutorialsTests` cover this area.
