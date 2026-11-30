#if USE_AGNOSTIC_VEHICLE
using Agnostic.Control;
using Agnostic.Core;
using Agnostic.Vehicle;

using Engine.AgnosticHost;

using NUnit.Framework;
using UnityEngine;

namespace Game.Race.Tests {

    // FT16 slot seam: every bike owns a ControlSlot and a ridden or AI step reads slot.Tick(step).input. The slot gives exactly
    // the input the direct path mapped (StickMapper.Map of the step's sticks), a rider is the local source, an AI driver the
    // ai source, and a slot a peer holds keeps its net source.
    public class GameVehicleArcadeSlotTests {

        class Driver : IGameVehicleArcadeDriver {

            public float x = 0.4f;
            public float y = 0.9f;

            public void Drive(GameVehicleArcade arcade, int step, ref Sticks sticks, ref float cameraYaw) {
                sticks = default(Sticks);
                sticks.move.x = x;
                sticks.move.y = y;
                cameraYaw = 0f;
            }
        }

        GameObject go;
        GameObject riderGo;
        GameVehicleArcade arcade;

        [SetUp]
        public void SetUp() {
            go = new GameObject("slot-test");
            riderGo = new GameObject("slot-test-rider");
            arcade = go.AddComponent<GameVehicleArcade>();
            GameVehicleArcadeConfig c = new GameVehicleArcadeConfig();
            c.code = "slot-test";
            c.tuning = VehicleTuning.Defaults();
            c.assist = DriveAssistTuning.Defaults();
            c.stunt = StuntTuning.Defaults();
            arcade.Init(c);
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(riderGo);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void InitAttachesASlotThatDefaultsToAi() {
            Assert.IsNotNull(arcade.slot);
            Assert.IsFalse(arcade.slot.id.isEmpty);
            Assert.AreEqual(SlotSource.ai, arcade.slot.current);
        }

        [Test]
        public void AttachSlotNamesTheSlotFromTheRaceSeed() {
            arcade.AttachSlot(SlotId.FromSeed(11u, 3));
            Assert.AreEqual(SlotId.FromSeed(11u, 3), arcade.slot.id);
            Assert.AreNotEqual(SlotId.FromSeed(11u, 4), arcade.slot.id);
        }

        [Test]
        public void AiStep_ReadsTheSlotsAiSourceAndMatchesTheDirectMapping() {
            Driver d = new Driver();
            arcade.driverOverride = d;
            VehicleState before = arcade.state;
            ControlTuning ct = arcade.control;
            Sticks sk = default(Sticks);
            sk.move.x = d.x;
            sk.move.y = d.y;
            VehicleInput expected = StickMapper.Map(in sk, 0f, in before, in ct);

            arcade.StepOnce(1.25f);

            Assert.AreEqual(SlotSource.ai, arcade.slot.current);
            Assert.AreEqual(expected.steer, arcade.input.steer);
            Assert.AreEqual(expected.throttle, arcade.input.throttle);
            Assert.AreEqual(expected.brake, arcade.input.brake);
            Assert.AreEqual(0f, arcade.stepCameraYaw, "the driver's yaw leaves in stepCameraYaw as before");
        }

        [Test]
        public void RiderStep_IsTheLocalSourceAndMatchesTheDirectMapping() {
            arcade.OnRiderMounted(riderGo);
            arcade.SetMoveStick(-0.6f, 0.7f);
            VehicleState before = arcade.state;
            ControlTuning ct = arcade.control;
            Sticks sk = arcade.stepSticks;
            VehicleInput expected = StickMapper.Map(in sk, 0.5f, in before, in ct);

            arcade.StepOnce(0.5f);

            Assert.AreEqual(SlotSource.local, arcade.slot.current);
            Assert.AreEqual(expected.steer, arcade.input.steer);
            Assert.AreEqual(expected.throttle, arcade.input.throttle);
        }

        [Test]
        public void AiWithoutADriverGivesNeutralInput() {
            arcade.OnRiderMounted(riderGo);
            arcade.SetMoveStick(0f, 1f);
            arcade.StepOnce(0f);
            Assert.AreEqual(SlotSource.local, arcade.slot.current);

            arcade.slot.Leave();
            arcade.slot.Use(SlotSource.ai);
            Assert.AreEqual(0f, arcade.slot.Tick(1).input.throttle, "no driver set = a neutral ai source");
        }

        [Test]
        public void ASlotAPeerHolds_KeepsItsNetSource() {
            arcade.OnRiderMounted(riderGo);
            arcade.slot.Rejoin(0);
            VehicleInput pushed = default(VehicleInput);
            pushed.steer = 0.25f;
            pushed.throttle = 1f;
            arcade.slot.net.Push(0, 1, in pushed, 0);

            arcade.StepOnce(0f);

            Assert.AreEqual(SlotSource.net, arcade.slot.current, "the host only chooses between local and ai");
            Assert.AreEqual(0.25f, arcade.input.steer);
            Assert.AreEqual(1f, arcade.input.throttle);
        }
    }
}
#endif
