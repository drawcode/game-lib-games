<img src="images/area-vehicles.svg" alt="Vehicles" width="100%">

# Vehicles

Two vehicle stacks: a fixed-step arcade host for bikes and other arcade rides, and a wheel-collider car kit with
waypoint AI.

Folder: `Game/Vehicle`, plus `Game/Objects` for mounts.

## Arcade vehicles

`Game/Vehicle/Arcade` needs `USE_AGNOSTIC_VEHICLE` and the engine-agnostic core. The vehicle model is
engine-free. These classes feed it input and pose the Unity objects from its state.

| Type | What it does |
|---|---|
| `GameVehicleArcade` | One vehicle. Steps the model at a fixed 60 Hz from an accumulator, maps dual sticks through the camera yaw, poses the body, rig and rider, and interpolates between steps |
| `GameVehicleArcadeStepper` | One clock for every arcade vehicle, so all of them step and bump in phase |
| `GameVehicleArcadeData` | Reads a vehicle's tuning from its data row. A row without tuning is not an arcade vehicle |
| `GameVehicleStunt` | Jumps, tricks, landings, boosts and bails, using a landing forecast |
| `IGameVehicleMountDriver` | How a mounted rider forwards sticks to a vehicle model and reads back its speed |

```csharp
GameVehicleArcadeStepper.enabled = true;
GameVehicleArcadeStepper.onFixedStep += step => { /* after every step and bump */ };
```

- The vehicle's `Rigidbody` is kinematic, so triggers and pickups still see it while the model owns
  the motion.
- Nothing steps while the round is not running.

## Mounts

`GameObjectMount` and `GameObjectMountVehicle` (in `Game/Objects`) let a player enter and leave a
vehicle. The rider and the vehicle can be separate objects, and an arcade host attaches on mount. A
vehicle without those settings behaves as a plain mount.

## Waypoint AI cars

`Game/Vehicle/AI` is a wheel-collider driving kit: `GameVehicleDrive` for the car,
`GameVehicleAIDriver` and `GameVehicleAIDriverController` to follow `GameVehicleAIWaypoint` paths
(with `SplinePath`), and `GameVehicleRespawn`. It is adapted from a third-party toolkit and keeps its
original comments.

## Tests

`GameVehicleArcadeStepperTests`, `GameVehicleStuntTests`, `GameVehicleArcadeSlotTests`,
`GameVehicleUpgradeTests` and `GameDriveAssistTests`, all with `USE_AGNOSTIC_VEHICLE`.
