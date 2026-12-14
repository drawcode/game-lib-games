# Tests

NUnit EditMode tests. There is no test assembly definition: the files sit in an `Editor` folder, so
they compile into your project's Editor assembly when the lib is under `Assets/`.

Run them in **Window > General > Test Runner > EditMode**, or in batch mode:

```
Unity -batchmode -projectPath <your project> -runTests -testPlatform EditMode -testResults results.xml
```

| Area | Files | Needs |
|---|---|---|
| Racing | `GameRaceTests`, `GameRaceAiDriverStepTests`, `GameRaceCareerTests`, `GameRaceGhostTests`, `GameRaceGoalsTests`, `GameRaceGraceTests`, `GameRaceNodesTests`, `GameRaceQualifyingTests`, `GameRacerLookTests` | `USE_AGNOSTIC_VEHICLE` |
| Vehicles | `GameVehicleArcadeSlotTests`, `GameVehicleArcadeStepperTests`, `GameVehicleStuntTests`, `GameVehicleUpgradeTests`, `GameDriveAssistTests` | `USE_AGNOSTIC_VEHICLE` |
| Camera | `GameCameraIsoRigTests` | `USE_AGNOSTIC_VEHICLE` |
| Levels | `GameArcadeLevelsTests`, `GameArcadeStageTrackingTests`, `GameLevelCodeMigrationTests`, `GameTutorialsTests` | |
| Players | `GamePlayerCapsuleSizeTests`, `GamePlayerHitAreaWiringTests`, `GamePlayerIdentityTests`, `GamePlayerImpactMoveTests`, `GamePlayerIndicatorClosePulseTests` | |

Two arcade-level tests read a game's shipped level data from `Resources` and are skipped when it is
not there. `TestsData.cs` holds older data-system checks.
