#if USE_AGNOSTIC_VEHICLE
using Agnostic.Core;
using Agnostic.Framing;
using Agnostic.Vehicle;

using Engine.Data.Json;

using NUnit.Framework;
using UnityEngine;

namespace Game.Race.Tests {

    // The iso camera host (D21): the mode choice, the data.camera parse, and the rig's Apply and snap behaviour. No
    // running race is needed: the rig is driven with Tick.
    public class GameCameraIsoRigTests {

        GameObject camGo;
        GameObject bikeGo;
        Camera cam;
        GameIsoCameraSmoothFollow follower;
        GameVehicleArcade arcade;
        GameCameraIsoRig rig;
        FrameTuning on;

        [SetUp]
        public void SetUp() {
            camGo = new GameObject("iso-rig-test-camera");
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 14f;
            cam.nearClipPlane = -300f;
            cam.farClipPlane = 100f;
            camGo.transform.SetPositionAndRotation(new Vector3(1f, 20f, -30f), Quaternion.Euler(30f, 0f, 0f));
            follower = camGo.AddComponent<GameIsoCameraSmoothFollow>();
            bikeGo = new GameObject("iso-rig-test-bike");
            arcade = bikeGo.AddComponent<GameVehicleArcade>();
            rig = GameCameraIsoRig.Ensure(cam);
            on = FrameTuning.Defaults();
            on.enabled = 1;
        }

        [TearDown]
        public void TearDown() {
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(bikeGo);
        }

        [Test]
        public void ResolvePicksAndFallsBack() {
            Assert.AreEqual(GameCameraModes.iso, GameCameraModes.Resolve("", GameCameraModes.iso));
            Assert.AreEqual(GameCameraModes.follow, GameCameraModes.Resolve("", GameCameraModes.follow));
            Assert.AreEqual(GameCameraModes.follow, GameCameraModes.Resolve(GameCameraModes.follow, GameCameraModes.iso));
            Assert.AreEqual(GameCameraModes.iso, GameCameraModes.Resolve(GameCameraModes.iso, GameCameraModes.follow));
            Assert.AreEqual(GameCameraModes.iso, GameCameraModes.Resolve("junk", GameCameraModes.iso));
            Assert.AreEqual(GameCameraModes.follow, GameCameraModes.Resolve("junk", "junk"));
        }

        [Test]
        public void MissingBlockParsesToDefaultsOff() {
            JsonData row = JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{}}}");
            GameVehicleArcadeConfig c = GameVehicleArcadeData.Parse(row);
            Assert.IsNotNull(c);
            Assert.AreEqual(0, c.camera.enabled);
            Assert.AreEqual(GameCameraModes.follow, c.cameraMode);
        }

        [Test]
        public void FollowSizeParsesAndSizesTheFollowCamera() {
            JsonData row = JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"follow\",\"followSize\":11}}}");
            GameVehicleArcadeConfig c = GameVehicleArcadeData.Parse(row);
            Assert.AreEqual(11f, c.cameraFollowSize, 1e-5f);
            arcade.Init(c);
            rig.Apply(GameCameraModes.follow, arcade);
            Assert.AreEqual(11f, cam.orthographicSize, 1e-5f);
            Assert.IsFalse(rig.isIso);
        }

        // Follow density zoom (owner, build 7: closer when fewer riders are around).
        [Test]
        public void FollowZoomWeightIsSmoothBetweenTheRadii() {
            Assert.AreEqual(1f, GameFollowZoom.Weight(0f, 8f, 20f), 1e-6f);
            Assert.AreEqual(1f, GameFollowZoom.Weight(8f, 8f, 20f), 1e-6f);
            Assert.AreEqual(0f, GameFollowZoom.Weight(20f, 8f, 20f), 1e-6f);
            Assert.AreEqual(0f, GameFollowZoom.Weight(50f, 8f, 20f), 1e-6f);
            Assert.AreEqual(0.5f, GameFollowZoom.Weight(14f, 8f, 20f), 1e-5f);
            float last = 1f;
            for (float d = 8f; d <= 20f; d += 0.25f) {
                float w = GameFollowZoom.Weight(d, 8f, 20f);
                Assert.LessOrEqual(w, last + 1e-6f);
                Assert.Less(last - w, 0.05f, "no step at " + d);
                last = w;
            }
        }

        [Test]
        public void FollowZoomTargetAndFrameRateIndependentStep() {
            GameFollowZoomTuning off = GameFollowZoomTuning.Defaults();
            Assert.AreEqual(1f, GameFollowZoom.Target(0f, in off), 1e-6f);
            GameFollowZoomTuning t = GameFollowZoomTuning.Defaults();
            t.enabled = 1;
            Assert.AreEqual(t.closeMul, GameFollowZoom.Target(0f, in t), 1e-6f);
            Assert.AreEqual(1f, GameFollowZoom.Target(t.full, in t), 1e-6f);
            Assert.AreEqual(1f, GameFollowZoom.Target(t.full * 3f, in t), 1e-6f);
            float a = 1f;
            for (int i = 0; i < 60; i++) {
                a = GameFollowZoom.Step(a, t.closeMul, in t, 1f / 60f);
            }
            float b = GameFollowZoom.Step(1f, t.closeMul, in t, 1f);
            Assert.AreEqual(b, a, 1e-4f);
        }

        [Test]
        public void FollowZoomPullsInAloneAndOutInThePack() {
            arcade.Init(GameVehicleArcadeData.Parse(JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"follow\",\"followSize\":11," +
                "\"followZoom\":{\"closeMul\":0.9,\"inTau\":1.5,\"outTau\":0.5}}}}")));
            Assert.AreEqual(1, arcade.config.cameraFollowZoom.enabled);
            rig.Apply(GameCameraModes.follow, arcade);
            Assert.AreEqual(11f, cam.orthographicSize, 1e-5f);
            rig.TickFollow(1f / 60f, 0f);
            Assert.AreEqual(9.9f, cam.orthographicSize, 1e-4f, "alone: first frame starts at the target");
            for (int i = 0; i < 180; i++) {
                rig.TickFollow(1f / 60f, 2f);
            }
            Assert.Greater(cam.orthographicSize, 10.95f, "pack: back out toward followSize in 3 s");
            Assert.LessOrEqual(cam.orthographicSize, 11f + 1e-4f);
            rig.TickFollow(1f / 60f, 0f);
            Assert.Greater(cam.orthographicSize, 10.9f, "one frame alone does not pump");
        }

        [Test]
        public void FollowActionSpeedAndAir() {
            GameFollowZoomTuning t = GameFollowZoomTuning.Defaults();
            t.enabled = 1;
            Assert.AreEqual(1f, GameFollowZoom.Action(1.2f, 5f, in t), 1e-6f, "speedMul / airMul 1 are off");
            t.speedFrom = 0.5f;
            t.speedTo = 1.1f;
            t.speedMul = 1.1f;
            t.airDelay = 0.2f;
            t.airMul = 1.12f;
            Assert.AreEqual(1f, GameFollowZoom.Action(0.5f, 0f, in t), 1e-6f, "slow: no pull-back");
            Assert.AreEqual(1.05f, GameFollowZoom.Action(0.8f, 0f, in t), 1e-5f, "half way: smoothstep 0.5");
            Assert.AreEqual(1.1f, GameFollowZoom.Action(1.3f, 0f, in t), 1e-6f, "boost past speedTo holds speedMul");
            Assert.AreEqual(1.1f, GameFollowZoom.Action(-1.3f, 0f, in t), 1e-6f, "either sign");
            Assert.AreEqual(1f, GameFollowZoom.Action(0f, 0.15f, in t), 1e-6f, "a bump under airDelay");
            Assert.AreEqual(1.12f, GameFollowZoom.Action(0f, 0.3f, in t), 1e-6f, "in the air");
            Assert.AreEqual(1.1f * 1.12f, GameFollowZoom.Action(1.2f, 0.3f, in t), 1e-5f, "they multiply");
            GameFollowZoomTuning off = t;
            off.enabled = 0;
            Assert.AreEqual(1f, GameFollowZoom.Action(1.2f, 0.3f, in off), 1e-6f);
        }

        [Test]
        public void FollowActionPullsBackOnAJumpAndEasesInAfter() {
            arcade.Init(GameVehicleArcadeData.Parse(JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"follow\",\"followSize\":11," +
                "\"followZoom\":{\"closeMul\":1,\"inTau\":1.5,\"outTau\":0.5,\"speedFrom\":0.5,\"speedTo\":1.1,\"speedMul\":1.1,\"airDelay\":0.2,\"airMul\":1.12}}}}")));
            Assert.AreEqual(1.12f, arcade.config.cameraFollowZoom.airMul, 1e-6f);
            rig.Apply(GameCameraModes.follow, arcade);
            rig.TickFollow(1f / 60f, 0f, 0f, 0f);
            Assert.AreEqual(11f, cam.orthographicSize, 1e-4f, "grounded and slow: followSize");
            for (int i = 0; i < 60; i++) {
                rig.TickFollow(1f / 60f, 0f, 0f, 0.25f + i / 60f);
            }
            Assert.AreEqual(1.12f, rig.followAction, 1e-6f);
            float air = cam.orthographicSize;
            Assert.Greater(air, 11f * (1f + 0.12f * 0.8f), "1 s airborne, outTau 0.5: past 86% of the pull-back");
            rig.TickFollow(1f / 60f, 0f, 0f, 0f);
            Assert.Greater(cam.orthographicSize, air - 0.05f, "landing eases in, no step");
            for (int i = 0; i < 600; i++) {
                rig.TickFollow(1f / 60f, 0f, 1.2f, 0f);
            }
            Assert.AreEqual(12.1f, cam.orthographicSize, 1e-3f, "at speed: followSize x speedMul");
        }

        [Test]
        public void NoFollowZoomBlockKeepsFollowSize() {
            arcade.Init(GameVehicleArcadeData.Parse(JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"follow\",\"followSize\":11}}}")));
            Assert.AreEqual(0, arcade.config.cameraFollowZoom.enabled);
            rig.Apply(GameCameraModes.follow, arcade);
            rig.TickFollow(1f / 60f, 0f);
            Assert.AreEqual(11f, cam.orthographicSize, 1e-5f);
        }

        [Test]
        public void NoFollowSizeKeepsTheSceneSize() {
            arcade.Init(GameVehicleArcadeData.Parse(JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"follow\"}}}")));
            Assert.AreEqual(0f, arcade.config.cameraFollowSize);
            rig.Apply(GameCameraModes.follow, arcade);
            Assert.AreEqual(14f, cam.orthographicSize, 1e-5f);
        }

        [Test]
        public void BlockParsesDegreesToRadiansWithCoreYaw() {
            JsonData row = JsonMapper.ToObject("{\"code\":\"t\",\"data\":{\"tuning\":{},\"camera\":{\"mode\":\"iso\"," +
                "\"yawDeg\":45,\"pitchDeg\":40,\"sizeMax\":28,\"inset\":{\"b\":0.25}}}}");
            GameVehicleArcadeConfig c = GameVehicleArcadeData.Parse(row);
            Assert.AreEqual(1, c.camera.enabled);
            Assert.AreEqual(GameCameraModes.iso, c.cameraMode);
            Assert.AreEqual(-Mathf.PI * 0.25f, c.camera.yaw, 1e-5f);
            Assert.AreEqual(40f * Mathf.Deg2Rad, c.camera.pitch, 1e-5f);
            Assert.AreEqual(28f, c.camera.sizeMax, 1e-5f);
            Assert.AreEqual(0.25f, c.camera.insetBottom, 1e-5f);
            Assert.AreEqual(0.06f, c.camera.insetLeft, 1e-5f);
        }

        [Test]
        public void ApplyIsoWithoutABlockIsANoOp() {
            Vector3 position = camGo.transform.position;
            rig.Apply(GameCameraModes.iso, FrameTuning.Defaults(), arcade);
            Assert.IsFalse(rig.isIso);
            Assert.IsTrue(follower.enabled);
            Assert.IsNull(arcade.cameraTransform);
            Assert.AreEqual(position, camGo.transform.position);
        }

        [Test]
        public void ApplyIsoThenFollowRestoresTheCamera() {
            Vector3 position = camGo.transform.position;
            Quaternion rotation = camGo.transform.rotation;
            rig.Apply(GameCameraModes.iso, on, arcade);
            Assert.IsTrue(rig.isIso);
            Assert.IsFalse(follower.enabled);

            for (int i = 0; i < 40; i++) {
                rig.Tick(1f / 60f, 0);
            }

            Assert.AreNotEqual(position, camGo.transform.position);
            rig.Apply(GameCameraModes.follow, on, arcade);
            Assert.IsFalse(rig.isIso);
            Assert.IsTrue(follower.enabled);
            Assert.AreEqual(position, camGo.transform.position);
            Assert.AreEqual(0f, Quaternion.Angle(rotation, camGo.transform.rotation), 1e-3f);
            Assert.IsTrue(cam.orthographic);
            Assert.AreEqual(14f, cam.orthographicSize, 1e-5f);
            Assert.AreEqual(-300f, cam.nearClipPlane, 1e-5f);
            Assert.AreEqual(100f, cam.farClipPlane, 1e-5f);
        }

        [Test]
        public void SteerFrameIsSetInIsoAndClearedInFollow() {
            rig.Apply(GameCameraModes.iso, on, arcade);
            Assert.IsNotNull(rig.steerFrame);
            Assert.AreSame(rig.steerFrame, arcade.cameraTransform);
            Assert.AreEqual(-Mathf.PI * 0.25f, arcade.CameraYaw(), 1e-4f);
            rig.Apply(GameCameraModes.follow, on, arcade);
            Assert.IsNull(arcade.cameraTransform);
        }

        [Test]
        public void SteerFrameKeepsTheIsoYawThroughTheBlend() {
            rig.Apply(GameCameraModes.iso, on, arcade);
            Assert.AreEqual(45f, SteerYaw(), 0.01f);

            for (int i = 0; i < 6; i++) {
                rig.Tick(0.05f, 0);
                Assert.AreEqual(45f, SteerYaw(), 0.01f, "tick " + i);
            }

            Assert.IsFalse(rig.steerFrame.IsChildOf(camGo.transform));
        }

        float SteerYaw() {
            Vector3 f = rig.steerFrame.forward;
            f.y = 0f;
            return Vector3.SignedAngle(Vector3.forward, f, Vector3.up);
        }

        [Test]
        public void RespawnCountChangeSnaps() {
            arcade.state.position = new Vec3(0f, 0f, 0f);
            rig.Apply(GameCameraModes.iso, on, arcade);
            rig.Tick(1f / 60f, 0);
            int before = rig.snaps;
            arcade.state.position = new Vec3(3f, 0f, 0f);   // under snapDistance, so only the respawn can snap
            rig.Tick(1f / 60f, 0);
            Assert.AreEqual(before, rig.snaps);
            arcade.state.position = new Vec3(3f, 0f, 1f);
            rig.Tick(1f / 60f, 1);
            Assert.AreEqual(before + 1, rig.snaps);
        }

        [Test]
        public void FocusJumpCountsASnap() {
            arcade.state.position = new Vec3(0f, 0f, 0f);
            rig.Apply(GameCameraModes.iso, on, arcade);
            rig.Tick(1f / 60f, 0);
            int before = rig.snaps;
            arcade.state.position = new Vec3(40f, 0f, 0f);  // past snapDistance with the same respawn count
            rig.Tick(1f / 60f, 0);
            Assert.AreEqual(before + 1, rig.snaps);
        }
    }
}
#endif
