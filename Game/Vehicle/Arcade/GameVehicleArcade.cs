#if USE_AGNOSTIC_VEHICLE
using Agnostic.Control;
using Agnostic.Core;
using Agnostic.Vehicle;

using Engine.AgnosticHost;
using Engine.Events;
using Engine.Game.App.BaseApp;

using UnityEngine;

// The arcade vehicle host (P2.3, arcade design section 4). Owns one vehicle's VehicleState, steps
// Agnostic.Vehicle.VehicleModel at a fixed 60 Hz (D10), maps the rider's dual sticks through StickMapper with the
// camera yaw, poses the vehicle and its rig, and plays the seat rider's riding clips (GameVehicleArcadeRide).
//
// - Rate: Unity physics runs at 50 Hz in these titles, so the 60 Hz steps come from a GameClock accumulator in
//   Update rather than from FixedUpdate. The root is posed at the state interpolated between the last two steps;
//   its Rigidbody is kinematic, so triggers and pickups still see it. No steps while the round is not running.
// - Rig: lean and pitch rotate the data's visual child; wheel bones spin only when data.host.wheels names them
//   (the chibi riding clips already animate their wheels).
// - Attach: GameObjectMountVehicle attaches one on mount when the vehicle's game-vehicle-data row has a tuning
//   (Attach, registered as GameObjectMountVehicle.attachArcade). A vehicle with a GameVehicleDrive never gets one.
// - Control mode (D8): the player's profile attribute (GameVehicleControlModes: "" = the class default, heading,
//   direct) over data.control.mode, resolved on every mount so a Settings change applies to the next ride.
// - Events: each frame's steps merge into frameEvents, and Messenger<GameVehicleArcade> broadcasts messageEvents
//   when any flag is set.
// - Stepper: with GameVehicleArcadeStepper.enabled, one central clock steps every arcade (StepOnce, EndFrame) so
//   vehicle-vs-vehicle contact runs in phase; off by default, and then Update steps this vehicle alone as before.
// - Control slot (FT16): each bike owns one Agnostic.Control.ControlSlot (AttachSlot). A ridden or AI-driven step reads
//   slot.Tick(step).input: the rider path hands its mapped input to slot.local, the AI path samples the slot's ai source
//   (the driverOverride + StickMapper, one call), and a net source (later) replaces either. No slot = the old direct path.
// - Statics: Bikes enters Play without a domain reload; the registration below runs again on every Play.
// The race's AI rider (or a test autopilot) on GameVehicleArcade.driverOverride: called once per fixed step before
// the input is mapped. Sticks are in the frame of the yaw it leaves in cameraYaw (the camera's yaw on entry).
public interface IGameVehicleArcadeDriver {
    void Drive(GameVehicleArcade arcade, int step, ref Sticks sticks, ref float cameraYaw);
}

[DefaultExecutionOrder(-50)]   // before the mount and the player controller, so the rider tracks this frame's pose
public class GameVehicleArcade : MonoBehaviour, IGameVehicleMountDriver {

    public const float fixedDt = 1f / 60f;
    public const string messageEvents = "game-vehicle-arcade-events";

    public string vehicleCode;
    public VehicleState state;
    public VehicleInput input;          // the last step's mapped input
    public VehicleEvents frameEvents;   // this frame's steps, merged
    public GameObject rider;
    public Transform cameraTransform;   // unset = Camera.main
    public Transform visual;
    public int stepCount;

    // Drive assist (D20), null by default. Created lazily in the rider branch of StepOnce when ResolveControl wants
    // it, so an AI arcade or a ghost never has one. stepAssist is the last assisted step's trace.
    public IGameVehicleArcadeAssist assist;
    public DriveAssistTrace stepAssist;

    // The assist's forecast of the step it last ran (stamped with stepCount), so the stunt host does not forecast again.
    public LandingForecast assistForecast;
    public int assistForecastStep = -1;

    // Stunt (D24): null unless the data row has an enabled stunt block, and only the player's rider branch steps it
    // (never an AI, a ghost or a vehicle with no data). stepStunt is the last step's trace; riderStats is the mounted
    // rider's stunt stats (GameStuntStatKeys), read once in OnRiderMounted.
    public GameVehicleStunt stunt;
    public GameVehicleStuntTrace stepStunt;
    public StuntStats riderStats;

    // Where OnRiderMounted reads the stats from; null = the current profile (a test or a probe replaces it).
    public static System.Func<StuntStats> riderStatsSource;

    public const float defaultRiderStat = GameStuntStatKeys.defaultStat;

    // The Vehicle folder takes no dependency on Game/Race: GameDriveAssist registers its factory here.
    public static System.Func<GameVehicleArcade, IGameVehicleArcadeAssist> assistFactory;

    // Race seams (Action Bikes R2), all off by default:
    // - driverOverride fills the sticks and the camera yaw each fixed step, and input maps without a rider (an AI
    //   rider, or a test autopilot on the player's bike);
    // - controlModeOverride (ControlMode, -1 = off) replaces the profile's D8 choice, so an AI does not ride in the
    //   player's mode;
    // - hold zeroes the input (the grid before GO).
    public IGameVehicleArcadeDriver driverOverride;
    public int controlModeOverride = -1;
    public bool hold;

    // Stepper seams: the last fixed step's events (the stepper merges its Bump events in), and a countdown in
    // seconds, per fixed step, while above zero the stepper skips this vehicle's bumps.
    public VehicleEvents stepEvents;
    public float contactGrace;

    // The last fixed step's raw sticks and the camera yaw its mapping used (race ghosts record them).
    public Sticks stepSticks { get { return sticks; } }
    public float stepCameraYaw { get; private set; }

    public GameVehicleArcadeConfig config { get; private set; }

    // FT16: the slot that feeds this bike's input. Init attaches one with a serial-seeded id; a race re-attaches
    // with ids from its seed (GameRace.Begin), so a replay names the same slot the same way.
    public const int slotTimeoutTicks = 120;
    public const int slotNetCapacity = 16;
    public ControlSlot slot { get; private set; }
    private SlotAiSource slotAi;
    private static int slotSerial;     // numbers the default slot ids of bikes outside a race

    // This vehicle's tuning (D28): a copy of config.tuning with the upgrade levels applied. Every read in the host, the
    // stepper, the race and the assist uses this, never config.tuning, so the cached per-code config stays untouched.
    public VehicleTuning tuning;
    public UpgradeLevels upgradeLevels { get; private set; }
    public ControlTuning control { get { return controlTuning; } }
    public GameVehicleArcadeRide ride { get; private set; }

    public UnityVehicleWorld vehicleWorld { get { return world; } }

    public float speed {
        get {
            return state.speed;
        }
    }

    private readonly GameClock clock = new GameClock();
    private readonly UnityVehicleWorld world = new UnityVehicleWorld();
    private VehicleState previous;
    private Sticks sticks;
    private bool pedalsFromStick = true;
    private bool assistWanted;
    private ControlTuning controlTuning;
    private float rootScale = 1f;
    private Vector3 visualBasePosition;
    private Quaternion visualBaseRotation = Quaternion.identity;
    private Transform[] wheels = new Transform[0];
    private Quaternion[] wheelRest = new Quaternion[0];
    private Quaternion[] wheelWritten = new Quaternion[0];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Register() {
        GameObjectMountVehicle.attachArcade = Attach;
    }

    // The arcade already on the vehicle, else a new one when its data row has a tuning, else null.
    public static IGameVehicleMountDriver Attach(GameObject vehicle) {

        if (vehicle == null) {
            return null;
        }

        GameVehicleArcade arcade = vehicle.GetComponent<GameVehicleArcade>();

        if (arcade != null) {
            return arcade;
        }

        GameVehicleArcadeConfig c = GameVehicleArcadeData.Get(CodeOf(vehicle));

        if (c == null) {
            return null;
        }

        arcade = vehicle.AddComponent<GameVehicleArcade>();
        arcade.Init(c);
        return arcade;
    }

    // Layout vehicles are instances of prefab/vehicles/<code>.
    public static string CodeOf(GameObject go) {
        string name = go.name;
        int clone = name.IndexOf("(Clone)", System.StringComparison.Ordinal);
        return (clone >= 0 ? name.Substring(0, clone) : name).Trim();
    }

    public void AttachSlot(SlotId id) {
        slot = new ControlSlot(id, slotTimeoutTicks, slotNetCapacity);
        slotAi = new SlotAiSource(this);
        slot.SetAi(slotAi);
    }

    // The slot's ai source: the bike's own driverOverride (the race AI or a test autopilot) and the stick mapping, so an AI
    // slot yields exactly the input the direct path mapped. Neutral input while no driver is set.
    private sealed class SlotAiSource : IInputSource {

        private readonly GameVehicleArcade owner;
        public float yaw;

        public SlotAiSource(GameVehicleArcade owner) {
            this.owner = owner;
        }

        public void Sample(int tick, ref VehicleInput input) {

            if (owner.driverOverride == null) {
                input = default(VehicleInput);
                return;
            }

            float driverYaw = yaw;
            owner.driverOverride.Drive(owner, owner.stepCount, ref owner.sticks, ref driverYaw);
            yaw = driverYaw;
            input = StickMapper.Map(in owner.sticks, driverYaw, in owner.state, in owner.controlTuning);
        }
    }

    // One step's input through the slot. The rider's mapped sticks are the local source (the device); the race AI is the
    // ai source. A slot a peer holds (net) keeps its source: only the local/ai choice follows the bike's driver.
    private VehicleInput SlotInputFor(bool ai, float cameraYaw) {

        if (slot.current != SlotSource.net) {
            slot.Use(ai ? SlotSource.ai : SlotSource.local);
        }

        if (ai) {
            slotAi.yaw = cameraYaw;
        }
        else {
            VehicleInput mapped = StickMapper.Map(in sticks, cameraYaw, in state, in controlTuning);
            slot.local.Set(in mapped);
        }

        SlotInput got = slot.Tick(stepCount);

        if (ai) {
            stepCameraYaw = slotAi.yaw;
        }

        return got.input;
    }

    public void Init(GameVehicleArcadeConfig c) {

        config = c;
        vehicleCode = c.code;
        tuning = c.tuning;
        upgradeLevels = new UpgradeLevels();

        Rigidbody body = GetComponent<Rigidbody>();

        if (body != null) {
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;
        }

        world.mask = c.layerMask;
        world.ignore0 = transform;
        world.SetSurfaces(c.surfaces);
        clock.fixedDt = fixedDt;
        rootScale = Mathf.Max(1e-4f, transform.lossyScale.y);

        visual = FindDeep(transform, c.visual);

        if (visual != null) {
            visualBasePosition = visual.localPosition;
            visualBaseRotation = visual.localRotation;
        }

        wheels = new Transform[c.wheels.Length];
        wheelRest = new Quaternion[c.wheels.Length];
        wheelWritten = new Quaternion[c.wheels.Length];

        for (int i = 0; i < c.wheels.Length; i++) {
            wheels[i] = FindDeep(transform, c.wheels[i]);

            if (wheels[i] != null) {
                wheelRest[i] = wheels[i].localRotation;
                wheelWritten[i] = wheelRest[i];
            }
        }

        ride = new GameVehicleArcadeRide(GetComponentInChildren<Animation>(true), c.ridePresets);
        stunt = c.stunt.enabled != 0 ? new GameVehicleStunt() : null;
        ResolveControl();

        if (slot == null) {
            AttachSlot(SlotId.FromSeed(0x42494B45u, ++slotSerial));
        }

        ResetAt(transform.position, transform.rotation);
    }

    // Sets the upgrade levels (0 = stock) and rebuilds the instance tuning from the config. No levels leaves the copy
    // equal to the config's tuning, bit for bit. Call before the round steps; a change mid-ride takes effect next step.
    public void SetUpgrades(UpgradeLevels levels) {

        upgradeLevels = levels;

        if (config == null) {
            return;
        }

        if (levels.speed == 0 && levels.accel == 0 && levels.handling == 0 && levels.boost == 0 && levels.air == 0 && levels.toughness == 0) {
            tuning = config.tuning;
            return;
        }

        VehicleTuning applied;
        Upgrade.Apply(in config.tuning, in levels, in config.upgrades, out applied);
        tuning = applied;
    }

    public void ResetAt(Vector3 position, Quaternion rotation) {
        VehicleModel.Reset(ref state, UnityFrame.ToCore(position), YawOf(rotation * Vector3.forward));
        previous = state;
        clock.Reset();
        stepStunt = default(GameVehicleStuntTrace);
        assistForecastStep = -1;

        if (stunt != null) {
            stunt.Reset();
        }

        if (assist != null) {
            assist.Reset();
        }
    }

    public void ResolveControl() {

        controlTuning = config.control;
        string mode = GameProfiles.Current != null ? GameProfiles.Current.GetAttributeStringValue(GameVehicleControlModes.profileKey) : "";
        controlTuning.mode = VehicleTuningJson.ResolveMode(mode, config.control.mode);

        if (controlModeOverride >= 0) {
            controlTuning.mode = controlModeOverride;
        }

        string assistMode = GameProfiles.Current != null ? GameProfiles.Current.GetAttributeStringValue(GameVehicleDriveAssistModes.profileKey) : "";
        assistWanted = AssistWanted(assistMode, in config.assist);

        if (!assistWanted) {
            assist = null;
        }

        // While the pedals come from the stick's y, the stick already pitches the bike in the air (damped by
        // airPitchScale): pedal pitch on top would add the same y back the other way. It applies once real pedals
        // arrive (SetPedals).
        if (pedalsFromStick) {
            controlTuning.airPedalPitch = 0f;
        }
    }

    // "off" turns it off; "on" and "" (never picked) follow the data.
    public static bool AssistWanted(string mode, in DriveAssistTuning tuning) {
        return mode != GameVehicleDriveAssistModes.off && tuning.enabled != 0;
    }

    // IGameVehicleMountDriver

    // Until a title feeds SetPedals (the throttle and brake actions, P2.4), direct mode takes them from the stick's
    // y, as GameVehicleDrive does: up throttles, down brakes and reverses.
    public void SetMoveStick(float x, float y) {
        sticks.move = new Vec2(x, y);

        if (pedalsFromStick) {
            sticks.throttle = Mathf.Max(0f, y);
            sticks.brake = Mathf.Max(0f, -y);
        }
    }

    public void SetAimStick(float x, float y) {
        sticks.aim = new Vec2(x, y);
    }

    public void SetButtons(int buttons) {
        sticks.buttons = stunt != null ? buttons : buttons & ~(int)VehicleButtons.stunt;
    }

    // The STUNT button (D24), the way SetPedals reaches the arcade: held = pressed. The other buttons stay as set.
    // Ignored (the bit stays clear) when the data row has no stunt block.
    public void SetStunt(bool held) {

        if (held && stunt != null) {
            sticks.buttons |= (int)VehicleButtons.stunt;
        }
        else {
            sticks.buttons &= ~(int)VehicleButtons.stunt;
        }
    }

    // The stunt bit of this step's sticks, 0 when the stunt is off.
    public int StuntButton() {
        return stunt != null ? sticks.buttons & (int)VehicleButtons.stunt : 0;
    }

    // Direct mode only: throttle and brake from their own actions. Once called, the stick no longer drives them.
    public void SetPedals(float throttle, float brake) {

        if (pedalsFromStick && config != null) {
            controlTuning.airPedalPitch = config.control.airPedalPitch;
        }

        pedalsFromStick = false;
        sticks.throttle = throttle;
        sticks.brake = brake;
    }

    // Undo SetPedals: the stick's y drives throttle and brake again and the pedal air pitch goes back off. For a
    // title that lets the player switch from a pedal layout back to the one-pad layout.
    public void UseStickPedals() {

        if (pedalsFromStick) {
            return;
        }

        pedalsFromStick = true;
        controlTuning.airPedalPitch = 0f;
        sticks.throttle = Mathf.Max(0f, sticks.move.y);
        sticks.brake = Mathf.Max(0f, -sticks.move.y);
    }

    public bool PedalsFromStick {
        get { return pedalsFromStick; }
    }

    public void OnRiderMounted(GameObject go) {
        rider = go;
        world.ignore1 = go != null ? go.transform : null;
        sticks = default(Sticks);
        ReadRiderStats();
        ResolveControl();
        LeaveLevelItem();
    }

    // The mounted rider's own stunt speed, power and health, 0..1, from the profile (GameStuntStatKeys; not the on-foot
    // RPG fields). Once per mount, never per step; 0.2 each when a key is missing or this vehicle has no stunt.
    private void ReadRiderStats() {

        riderStats = new StuntStats();
        riderStats.speed = defaultRiderStat;
        riderStats.power = defaultRiderStat;
        riderStats.health = defaultRiderStat;

        if (stunt == null) {
            return;
        }

        if (riderStatsSource != null) {
            riderStats = riderStatsSource();
            return;
        }

        riderStats = GameStuntStatKeys.Read(GameProfiles.Current);
    }

    // A layout vehicle sits under its GameDraggableLevelItem, which hides everything under it once the player is
    // out of render distance of the item's cell, and a ridden vehicle leaves its cell. Move it up to the item's own
    // parent: still inside the level (torn down with it), but no longer culled by where it was parked.
    private void LeaveLevelItem() {

        GameDraggableLevelItem item = GetComponentInParent<GameDraggableLevelItem>();

        if (item != null) {
            transform.SetParent(item.transform.parent, true);
        }
    }

    public void OnRiderUnmounted(GameObject go) {
        rider = null;
        world.ignore1 = null;
        sticks = default(Sticks);
    }

    // Loop

    private void Update() {

        if (config == null) {
            return;
        }

        // The stepper drove this frame (it runs first): nothing left to do here.
        if (GameVehicleArcadeStepper.Drives(this)) {
            return;
        }

        // Frozen outside a running round (menus, results, pause): nothing should coast behind a panel.
        clock.timeScale = Time.timeScale;
        clock.paused = !GameConfigs.isGameRunning || GameConfigs.isGamePaused;
        int steps = clock.Tick(Time.unscaledDeltaTime);
        frameEvents = default(VehicleEvents);
        float cameraYaw = CameraYaw();

        for (int i = 0; i < steps; i++) {
            StepOnce(cameraYaw);
        }

        EndFrame(clock.fixedAlpha);
    }

    private void OnEnable() {
        GameVehicleArcadeStepper.Add(this);
    }

    private void OnDisable() {
        GameVehicleArcadeStepper.Remove(this);
    }

    // One fixed step: input, VehicleModel.Step, this step's events into stepEvents and frameEvents.
    public void StepOnce(float cameraYaw) {

        previous = state;
        stepCameraYaw = cameraYaw;

        if (contactGrace > 0f) {
            contactGrace = Mathf.Max(0f, contactGrace - fixedDt);
        }

        if (hold) {
            input = default(VehicleInput);
        }
        else if (driverOverride != null) {

            if (slot != null) {
                input = SlotInputFor(true, cameraYaw);
            }
            else {
                float driverYaw = cameraYaw;
                driverOverride.Drive(this, stepCount, ref sticks, ref driverYaw);
                stepCameraYaw = driverYaw;
                input = StickMapper.Map(in sticks, driverYaw, in state, in controlTuning);
            }
        }
        else if (rider != null) {
            input = slot != null ? SlotInputFor(false, cameraYaw) : StickMapper.Map(in sticks, cameraYaw, in state, in controlTuning);

            if (assistWanted && assist == null && assistFactory != null) {
                assist = assistFactory(this);
            }

            // stepEvents still holds the previous step's events here; Apply reads its wallHit.
            if (assist != null) {
                input = assist.Apply(this, stepCount, in input);
            }

            if (stunt != null) {
                stunt.BeforeStep(this, ref input);
            }
        }
        else {
            input = default(VehicleInput);
        }

        VehicleEvents ev = default(VehicleEvents);
        VehicleModel.Step(ref state, in input, in tuning, world, fixedDt, ref ev);

        if (stunt != null && !hold && driverOverride == null && rider != null) {
            stunt.AfterStep(this, ref ev);
        }

        stepEvents = ev;
        Merge(ref frameEvents, in ev);
        stepCount++;
    }

    // After the frame's steps: pose at alpha between the last two, the ride clips, the event broadcast.
    public void EndFrame(float alpha) {

        Pose(alpha);

        if (ride != null) {
            ride.Update(this, Time.time);
        }

        if (frameEvents.flags != 0) {
            Messenger<GameVehicleArcade>.Broadcast(messageEvents, this);
        }
    }

    // After the Animation has sampled, so the spin sits on top of whatever the clip did to the wheel bones.
    private void LateUpdate() {

        for (int i = 0; i < wheels.Length; i++) {
            Transform w = wheels[i];

            if (w == null) {
                continue;
            }

            // A bone no clip touched still holds last frame's write: start again from the rest pose.
            Quaternion from = w.localRotation == wheelWritten[i] ? wheelRest[i] : w.localRotation;
            w.localRotation = from * Quaternion.AngleAxis(WheelSpin(i) * Mathf.Rad2Deg, config.wheelAxis);
            wheelWritten[i] = w.localRotation;
        }
    }

    // Poses a vehicle that is never stepped (a race ghost) between two states, exactly as the loop poses a ridden one.
    public void PoseFrom(in VehicleState from, in VehicleState to, float alpha) {
        previous = from;
        state = to;
        Pose(alpha);
    }

    private void Pose(float alpha) {

        Vector3 position = Vector3.Lerp(UnityFrame.ToUnity(previous.position), UnityFrame.ToUnity(state.position), alpha);
        Quaternion rotation = Quaternion.Slerp(BodyRotation(previous), BodyRotation(state), alpha);
        transform.SetPositionAndRotation(position, rotation);

        if (visual == null) {
            return;
        }

        // Roll outside pitch, as the core composes them; nose up and lean right are both negative in Unity.
        float pitch = Mathf.LerpAngle(previous.pitch * Mathf.Rad2Deg, state.pitch * Mathf.Rad2Deg, alpha);
        float roll = Mathf.LerpAngle(previous.roll * Mathf.Rad2Deg, state.roll * Mathf.Rad2Deg, alpha);
        Quaternion r = Quaternion.AngleAxis(-roll, Vector3.forward) * Quaternion.AngleAxis(-pitch, Vector3.right);
        Vector3 pivot = Pivot(pitch);
        visual.localRotation = r * visualBaseRotation;
        visual.localPosition = pivot + r * (visualBasePosition - pivot);
    }

    // Body yaw on the ground plane under the smoothed up.
    private static Quaternion BodyRotation(VehicleState s) {

        Vector3 up = UnityFrame.ToUnity(s.up);
        Vector3 forward = Vector3.ProjectOnPlane(UnityFrame.ToUnity(VehicleMath.Forward(s.yaw)), up);

        if (forward.sqrMagnitude < 1e-8f) {
            forward = UnityFrame.ToUnity(VehicleMath.Forward(s.yaw));
        }

        return Quaternion.LookRotation(forward, up);
    }

    // Where the visual leans and pitches about, in the root's local space. On the ground: the contact line, so a
    // lean keeps the wheels where they are, moved to the rear wheel for a wheelie and the front for a stoppie. In
    // the air: the hull's centre.
    private Vector3 Pivot(float pitchDeg) {

        VehicleTuning t = tuning;
        float k = 1f / rootScale;

        if ((state.flags & (int)VehicleFlags.grounded) == 0) {
            return new Vector3(0f, (t.restLength + t.hullRadius) * k, 0f);
        }

        if (t.probeCount == 0 || Mathf.Abs(pitchDeg) <= 0.01f) {
            return Vector3.zero;
        }

        float rear = float.MinValue;
        float front = float.MaxValue;

        for (int i = 0; i < t.probeCount; i++) {
            float px;
            float pz;
            t.GetProbe(i, out px, out pz);
            rear = Mathf.Max(rear, pz);
            front = Mathf.Min(front, pz);
        }

        // Core z is -forward; Unity local z is forward.
        return new Vector3(0f, 0f, -(pitchDeg > 0f ? rear : front) * k);
    }

    private float WheelSpin(int i) {
        switch (i) {
            case 0: return state.wheelSpin0;
            case 1: return state.wheelSpin1;
            case 2: return state.wheelSpin2;
            default: return state.wheelSpin3;
        }
    }

    // Camera yaw in the vehicle convention, so stick up is always away from the camera. A camera looking straight
    // down has no forward on the ground, so its up stands in.
    public float CameraYaw() {

        Transform cam = cameraTransform;

        if (cam == null) {
            Camera main = Camera.main;
            cam = main != null ? main.transform : null;
        }

        if (cam == null) {
            return 0f;
        }

        Vector3 f = cam.forward;
        return f.x * f.x + f.z * f.z > 1e-4f ? YawOf(f) : YawOf(cam.up);
    }

    // Unity direction -> core yaw: 0 = Unity +Z (core -Z), positive turns left.
    public static float YawOf(Vector3 f) {
        return f.x * f.x + f.z * f.z > 1e-8f ? Mathf.Atan2(-f.x, f.z) : 0f;
    }

    public static void Merge(ref VehicleEvents into, in VehicleEvents ev) {

        if (ev.flags == 0) {
            return;
        }

        into.flags |= ev.flags;

        if ((ev.flags & (int)VehicleEventFlags.landed) != 0) {
            into.landQuality = ev.landQuality;
        }

        if ((ev.flags & (int)VehicleEventFlags.trick) != 0) {
            into.trickKind = ev.trickKind;
            into.trickAmount = ev.trickAmount;
        }

        into.impactSpeed = Mathf.Max(into.impactSpeed, ev.impactSpeed);
        into.bumpDv = Mathf.Max(into.bumpDv, ev.bumpDv);
        into.bumpSideDv = Mathf.Max(into.bumpSideDv, ev.bumpSideDv);
    }

    private static Transform FindDeep(Transform root, string name) {

        if (string.IsNullOrEmpty(name)) {
            return null;
        }

        if (root.name == name) {
            return root;
        }

        for (int i = 0; i < root.childCount; i++) {
            Transform found = FindDeep(root.GetChild(i), name);

            if (found != null) {
                return found;
            }
        }

        return null;
    }
}
#endif
