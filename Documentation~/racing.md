<img src="images/area-racing.svg" alt="Racing" width="100%">

# Racing

A racing layer on the arcade vehicles: a session with a grid, a countdown, laps and places, AI riders,
ghosts, qualifying, cups and a career. Everything is in `Game/Race` and needs `USE_AGNOSTIC_VEHICLE`.

## Key types

| Type | What it does |
|---|---|
| `GameRace` | The race session (static): `Begin`, `StartCountdown`, `End`, laps, places, respawns, HUD state |
| `GameRaceRules` | One race's rules from the level row's `race` block. Every key is optional |
| `GameRaceTrackBuilder`, `GameRaceNodes` | The track from level items: AI nodes, checkpoints, the line |
| `GameRaceGrid` | Grid slots from a start-positions level item |
| `GameRaceAiDriver`, `GameRaceAiProfiles` | AI riders and their profiles (speed, cornering, handling) from data rows |
| `GameRaceGhostRecorder`, `GameRaceGhostPlayer`, `GameRaceGhostStore` | Record the player's laps and replay the best one as a ghost. One JSON file per track under `persistentDataPath/ghosts` |
| `GameRaceQualifying` | Sets the grid from one solo lap. AI times come from their best laps or an estimate, plus seeded noise, so a seed always gives the same grid |
| `GameRaceCups`, `GameRaceCareer` | Cups from data rows, and the career state (standings, payouts) |
| `GameRaceGoals` | Mission goals counted over a race: place, win, clean laps, air time, tricks, stunts, lap time |
| `GameDriveAssist` | Optional steering and air levelling help for the player |
| `GameRacerLook` | Rider colours and skins from palette data |

## Example

```csharp
GameRace.enabled = true;                  // the game turns racing on
if (GameRace.Begin(levelContainer)) {     // build the track and grid from the level's items
    GameRace.StartCountdown();
}
// ...when the round ends
GameRace.End();
```

## Notes

- Qualifying noise comes from an integer hash of the seed, never `System.Random`, so the same seed
  gives the same grid.
- `GameRaceGhostStore.Load(levelCode)` and `Save(levelCode, file)` read and write ghost files.
- The `GameRace*Tests` files cover the session, AI steps, career, ghosts, goals, grace, nodes,
  qualifying and looks.
