<img src="images/area-world.svg" alt="World and cameras" width="100%">

# World and cameras

The spaces a round plays in, and the cameras that frame it.

Folders: `Game/World`, `Game/Camera`.

## Zones and boundaries

| Type | What it does |
|---|---|
| `GameZone` | The base trigger zone |
| `GameZoneActionAttack`, `...Build`, `...Defend`, `...Repair`, `...Collect`, `...Save` | Zones where the player does an action to make progress |
| `GameZoneGoal`, `GameZoneGoalMarker` | Goals and their markers |
| `GameZoneBad` | Hazard zones |
| `GamePlayerSpawn` | Spawn points |
| `GameZoneBoundary`, `GamePlayerBoundary`, `GameBounds`, `GamePlayerObstacle` | Keep players inside the playable area |
| `BoundaryEdgeDisplay` | A generated mesh that shows the edge of the world (shader in `Game/World/Resources`) |

## Cameras

| Type | What it does |
|---|---|
| `BaseGameCameraSmoothFollow` | The default follow camera |
| `GameFollowZoom` | Zooms in when fewer things are around the player. A pure function, so it is easy to test and tune |
| `GameCameraIsoRig`, `GameCameraModes` | An isometric camera with occlusion and a blend between modes (needs `USE_AGNOSTIC_VEHICLE`) |

```csharp
GameFollowZoomTuning tuning = GameFollowZoomTuning.Defaults();
float target = GameFollowZoom.Target(density, in tuning);
zoom = GameFollowZoom.Step(zoom, target, in tuning, Time.deltaTime);
```

A level row with no camera block keeps the follow camera, so the isometric rig is opt-in per level.
