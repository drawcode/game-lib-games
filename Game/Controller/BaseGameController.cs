using Input = Engine.InputCompat;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;

using UnityEngine;

using Engine.Events;
using Engine.Utility;
using Engine.Game.App.BaseApp;
using Engine.Game.App;
using Engine.Content;
using Engine.Game.Data;

public class BaseGameController : GameObjectTimerBehavior {

    public GamePlayerController currentGamePlayerController;

    public string gameplayType = GameplayType.gameDasher;
    public string gameplayWorldType = GameplayWorldType.gameDefault;

    // internal Dictionary<string, GamePlayerController> gamePlayerControllers;
    //internal Dictionary<string, GamePlayerProjectile> gamePlayerProjectiles;
    internal List<string> gameCharacterTypes = new List<string>();
    int currentCharacterTypeIndex = 0;
    //int lastCharacterTypeIndex = 0;

    internal bool initialized = false;
    internal bool allowedEditing = true;
    internal bool isAdvancing = false;
    //
    public GameStateGlobal gameState = GameStateGlobal.GameNotStarted;
    public GameStateGlobal lastGameState = GameStateGlobal.GameNotStarted;
    //
    public UnityEngine.Object prefabDraggableContainer;
    //
    internal Dictionary<string, GameLevelItemAsset> levelGrid = null;
    internal List<GameLevelItemAsset> levelItems = null;
    //
    public GameObject levelBoundaryContainerObject;
    public GameObject levelContainerObject;
    public GameObject levelItemsContainerObject;
    public GameObject levelItemsTempContainerObject;
    public GameObject levelActorsContainerObject;
    public GameObject levelZonesContainerObject;
    public GameObject levelSpawnsContainerObject;
    public GameObject levelMarkersContainerObject;
    public GameObject itemContainerObject;
    public GameObject worldTerrainContainerObject;
    public GameObject gameContainerObject;
    public GameObject boundaryEdgeObjectTopRight;
    public GameObject boundaryEdgeObjectTopLeft;
    public GameObject boundaryEdgeObjectBottomRight;
    public GameObject boundaryEdgeObjectBottomLeft;
    public GameObject boundaryObjectTopRight;
    public GameObject boundaryObjectTopLeft;
    public GameObject boundaryObjectBottomRight;
    public GameObject boundaryObjectBottomLeft;
    public GameBounds gameBounds;
    public GameObject boundaryTopLeft;
    public GameObject boundaryTopRight;
    public GameObject boundaryBottomLeft;
    public GameObject boundaryBottomRight;
    public GameObject boundaryTopCeiling;
    public GameObject boundaryBottomAbyss;
    //
    public GameObject gameZoneEndLeft;
    public GameObject gameZoneEndRight;
    //
    public GameObjectInfiniteController controllerInfinity;
    public GameObjectInfiniteContainer containerInfinity;
    //
    public GameGameRuntimeData runtimeData;
    //
    public Camera cameraGame;
    public Camera cameraGameGround;
    //
    public GameCameraView cameraView = GameCameraView.ViewSide;
    public GameRunningState gameRunningState = GameRunningState.STOPPED;
    public GameControllerType gameControllerType = GameControllerType.Iso3D;
    //
    internal float currentTimeBlockBase = 0.0f;
    internal float actionIntervalBase = 1.3f;
    //
    public float defaultLevelTime = 90;
    public string contentDisplayCode = "default";
    public bool isGameOver = false;

    // Scaled-clock stamp of the last round-countdown tick. The countdown runs inside
    // checkForGameOver, which is behind the IsTimerPerf gate, so it needs the time since the
    // PREVIOUS tick and not the current frame's delta. Negative means "no tick yet".
    // Time.time is the SCALED clock, so a pause (Time.timeScale = 0) costs the player nothing.
    protected internal float lastGameTimeCountdown = -1f;
    // A gap longer than this means the countdown was not running at all (level load, results,
    // menus) rather than a slow tick, so it is not charged to the round.
    protected internal float gameTimeCountdownGapLimit = 1f;

    public bool updateFingerNavigate = false;

    internal bool levelInitializing = false;

    // True once the player has readied the current level (UIPanelOverviewMode.Ready). The READY
    // screen also comes back mid-round from the HUD's M.A.N. 9000 tap, and readying there must not
    // re-run the level-start player sequence over a live round. Cleared when a level starts loading.
    public bool levelPlayerReadied = false;

    // CUSTOM

    public string currentGameZone = GameZoneKeys.goal_right;

    // CAMERAS

    public List<Camera> camerasAlwaysOn;
    public GameObject cameraContainersAlwaysOn;
    //
    public List<Camera> camerasGame;
    public GameObject camerasContainerGame;
    //
    public List<Camera> camerasUI;
    public GameObject cameraContainersUI;
    //
    public List<Camera> camerasBackground;
    public GameObject cameraContainersBackground;
    //
#if ENABLE_FEATURE_AR
    public List<Camera> camerasAR;
    public GameObject cameraContainersAR;
#endif
    //
    public float runDirectorsDelay = 10f;

    // RENDERING

    public int renderingTargetFramerate = 60;
    public int renderingTargetFramerateLast = 60;

    public int renderingVSyncCount = 0;
    public int renderingVSyncCountLast = 2;

    public double renderingVisualDistance = 50;

    // QUEUES

    internal List<GameObjectQueueItem> queueGameObjectItems;

    // ----------------------------------------------------------------------

    public static bool isFingerNavigating {
        get {
            if (GameController.Instance != null) {
                return GameController.Instance.updateFingerNavigate;
            }
            return false;
        }
    }

    public virtual void Awake() {

    }

    public virtual void Start() {

    }

    public virtual void Init() {

        reset();

        initCameras();

#if USE_GAME_LIB_GAMEVERSES || ENABLE_FEATURE_NETWORKING

        foreach (GamePlayerController gamePlayerController in UnityObjectUtil.FindObjects<GamePlayerController>()) {
            if (gamePlayerController.uniqueId == UniqueUtil.Instance.currentUniqueId) {
                gamePlayerController.UpdateNetworkContainer(gamePlayerController.uniqueId);
                break;
            }
        }
#endif

        initGameWorldBounds();

        loadCharacterTypes();

        GameDraggableEditor.LoadDraggableContainerObject();

        initCustomProfileCharacters();
    }

    public virtual void initCustomProfileCharacters() {

        StartCoroutine(initCustomProfileCharactersCo());
    }

    IEnumerator initCustomProfileCharactersCo() {
        yield return new WaitForEndOfFrame();

        GameCustomController.BroadcastCustomCharacterProfileCodeSync();
        GameCustomController.BroadcastCustomSync();
    }

    public virtual void OnEnable() {

        Messenger<string>.AddListener(GameMessages.gameLevelStart, OnGameLevelStart);

        Messenger<string>.AddListener(GameMessages.gameInitLevelStart, OnGameInitLevelStart);

        Messenger.AddListener(GameMessages.gameLevelPlayerReady, OnGameLevelPlayerReady);

#if USE_GAME_LIB_GAMEVERSES
        Gameverses.GameMessenger<string>.AddListener(
            Gameverses.GameNetworkPlayerMessages.PlayerAdded,
            OnNetworkPlayerContainerAdded);
#endif

        Messenger<GameAIDirectorData>.AddListener(
            GameAIDirectorMessages.gameAIDirectorSpawnActor,
            OnGameAIDirectorData);

        Messenger<GameItemData>.AddListener(
            GameItemDirectorMessages.gameItemDirectorSpawnItem,
            OnGameItemDirectorData);

        Messenger.AddListener(
            BaseGameProfileMessages.ProfileShouldBeSaved,
            OnProfileShouldBeSavedEventHandler);

        Messenger.AddListener(
            GameDraggableEditorMessages.GameLevelItemsLoaded,
            OnGameLevelItemsLoaded);

        Messenger<InputSystemSwipeDirection, Vector3, float>.AddListener(
            InputSystemEvents.inputSwipe, OnInputSwipe);

    }

    public virtual void OnDisable() {

        Messenger<string>.RemoveListener(GameMessages.gameLevelStart, OnGameLevelStart);

        Messenger<string>.RemoveListener(GameMessages.gameInitLevelStart, OnGameInitLevelStart);

        Messenger.RemoveListener(GameMessages.gameLevelPlayerReady, OnGameLevelPlayerReady);

#if USE_GAME_LIB_GAMEVERSES
        Gameverses.GameMessenger<string>.RemoveListener(
            Gameverses.GameNetworkPlayerMessages.PlayerAdded,
            OnNetworkPlayerContainerAdded);
#endif

        Messenger<GameAIDirectorData>.RemoveListener(
            GameAIDirectorMessages.gameAIDirectorSpawnActor,
            OnGameAIDirectorData);

        Messenger<GameItemData>.RemoveListener(
            GameItemDirectorMessages.gameItemDirectorSpawnItem,
            OnGameItemDirectorData);

        Messenger.RemoveListener(
            BaseGameProfileMessages.ProfileShouldBeSaved,
            OnProfileShouldBeSavedEventHandler);

        Messenger.RemoveListener(
            GameDraggableEditorMessages.GameLevelItemsLoaded,
            OnGameLevelItemsLoaded);

        Messenger<InputSystemSwipeDirection, Vector3, float>.RemoveListener(
            InputSystemEvents.inputSwipe, OnInputSwipe);
    }

    //


    public virtual void OnGameLevelStart(string levelCode) {

    }

    public virtual void OnGameInitLevelStart(string levelCode) {

    }

    public virtual void OnGameLevelPlayerReady() {

    }

    // ---------------------------------------------------------------------
    // GAMEPLAY CONTROLLER TYPES

    public bool isGameplayType(string gameplayTypeTo) {
        return gameplayType == gameplayTypeTo;
    }

    public void gameplayTypeSet(string gameplayTypeTo) {
        gameplayType = gameplayTypeTo;
    }

    public string gameplayTypeGet() {
        return gameplayType;
    }

    public static bool IsGameplayType(string gameplayTypeTo) {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayType(gameplayTypeTo);
        }
        return false;
    }

    public static void GameplayTypeSet(string gameplayTypeTo) {
        if (GameController.isInst) {
            GameController.Instance.gameplayTypeSet(gameplayTypeTo);
        }
    }

    public static string GameplayTypeGet() {
        if (GameController.isInst) {
            return GameController.Instance.gameplayTypeGet();
        }
        return null;
    }

    // GAMEPLAY TYPE HELPERS
    // TODO leaf out types

    // RUNNER

    public static bool IsGameplayTypeRunner() {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayTypeRunner();
        }
        return false;
    }

    public bool isGameplayTypeRunner() {
        return gameplayType == GameplayType.gameRunner;
    }

    // DASHER

    public static bool IsGameplayTypeDasher() {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayTypeDasher();
        }
        return false;
    }

    public bool isGameplayTypeDasher() {
        return gameplayType == GameplayType.gameDasher;
    }


    // ---------------------------------------------------------------------
    // GAMEPLAY WORLD TYPES

    public bool isGameplayWorldType(string gameplayWorldTypeTo) {
        return gameplayWorldType == gameplayWorldTypeTo;
    }

    public void gameplayWorldTypeSet(string gameplayWorldTypeTo) {
        gameplayWorldType = gameplayWorldTypeTo;
    }

    public string gameplayWorldTypeGet() {
        return gameplayWorldType;
    }

    public static bool IsGameplayWorldType(string gameplayWorldTypeTo) {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayWorldType(gameplayWorldTypeTo);
        }
        return false;
    }

    public static void GameplayWorldTypeSet(string gameplayWorldTypeTo) {
        if (GameController.isInst) {
            GameController.Instance.gameplayWorldTypeSet(gameplayWorldTypeTo);
        }
    }

    public static string GameplayWorldTypeGet() {
        if (GameController.isInst) {
            return GameController.Instance.gameplayWorldTypeGet();
        }
        return null;
    }

    // GAMEPLAY TYPE HELPERS
    // TODO leaf out types
    // TODO enums possible instead of stringly but settings
    //  come from server as strings so conversion process needed

    // RUNNER

    public static bool IsGameplayWorldTypeDefault() {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayWorldTypeDefault();
        }
        return false;
    }

    public bool isGameplayWorldTypeDefault() {
        return gameplayWorldType == GameplayWorldType.gameDefault;
    }

    // DASHER

    public static bool IsGameplayWorldTypeStationary() {
        if (GameController.isInst) {
            return GameController.Instance.isGameplayWorldTypeStationary();
        }
        return false;
    }

    public bool isGameplayWorldTypeStationary() {
        return gameplayWorldType == GameplayWorldType.gameStationary;
    }

    // ---------------------------------------------------------------------

    // PROPERTIES

    // ALL THREE CHARACTER COUNTS COME OFF ONE SUBTREE WALK PER FRAME.
    //
    // BaseAIController.handleUpdate reads the enemy count and the sidekick count back to back,
    // and its Update has no timer gate, so the two getters ran a full
    // GetComponentsInChildren<GamePlayerController>() over every actor in the level -- two array
    // allocations and two native walks -- every single frame. Same idiom as
    // refreshLevelItemCounts below, one walk feeding all of them.
    //
    // characterActorsCount was childCount on the container, which is NOT a character count: the
    // actors container also holds the spawned ITEMS (loadItemCo parents them here) and keeps
    // pooled characters as deactivated children. Measured live it read 14 against 6 live
    // GamePlayerControllers. It now counts the same population its enemy/sidekick siblings do.

    private int characterActorsCountCached = 0;
    private int characterActorEnemyCountCached = 0;
    private int characterActorSidekickCountCached = 0;
    private int characterActorsCountFrame = -1;

    public virtual void refreshLevelCharacterCounts() {

        if (characterActorsCountFrame == Time.frameCount) {
            return;
        }

        characterActorsCountFrame = Time.frameCount;
        characterActorsCountCached = 0;
        characterActorEnemyCountCached = 0;
        characterActorSidekickCountCached = 0;

        if (levelActorsContainerObject == null) {
            return;
        }

        // No `true` argument on purpose, matching what the two getters did before and what
        // refreshLevelItemCounts does: a pooled character is returned by deactivating it, and an
        // inactive character is not in the level for a spawn budget's purposes.
        foreach (GamePlayerController gamePlayerController in
                levelActorsContainerObject.GetComponentsInChildren<GamePlayerController>()) {

            characterActorsCountCached += 1;

            // Two independent tests, not an else-if: the flags are read off controller state and
            // nothing here guarantees they are mutually exclusive.
            if (gamePlayerController.IsAgentControlled) {
                characterActorEnemyCountCached += 1;
            }

            if (gamePlayerController.IsSidekickControlled) {
                characterActorSidekickCountCached += 1;
            }
        }
    }

    public int characterActorsCount {
        get {
            refreshLevelCharacterCounts();

            return characterActorsCountCached;
        }
    }

    public int characterActorEnemyCount {
        get {
            refreshLevelCharacterCounts();

            return characterActorEnemyCountCached;
        }
    }

    public int characterActorSidekickCount {
        get {
            refreshLevelCharacterCounts();

            return characterActorSidekickCountCached;
        }
    }

    // THE ITEM DIRECTOR'S CAP DEPENDS ON THESE TWO.
    //
    // Both used to be stubs that returned a hard 0 with their bodies commented out. The item
    // director gates every spawn on `spawnCount < spawnLimit`, and it reads spawnCount from here
    // (BaseItemController.handleUpdate), so the gate was permanently open: it spawned an item AND
    // a weapon on every periodic tick, forever, and nothing ever removed them.
    //
    // Measured live 2026-09-09 in a running round: spawnItemCount=0 against limit=3 while 8 real
    // items were in the level; 10 director ticks took that to 28 and the counter never moved.
    // Everything downstream scales with it -- an indicator per item, a tween per item, and the
    // GC those produce.
    //
    // Level-authored items carry no type stamp and count toward the ITEM cap, not the weapon one.
    // That is deliberate: the cap is meant to bound the item population of the level as a whole,
    // so a level that already ships more items than its director's max simply spawns none until
    // some are collected. Re-tune with the director min/max in the level data, not here.

    private int itemsCountCached = 0;
    private int itemWeaponsCountCached = 0;
    private float itemsCountTime = -1f;

    // How stale these counts are allowed to get. The ONLY consumer is the item director's spawn
    // gate (BaseItemController.handleUpdate feeds handlePeriodic), which decides roughly every
    // 5-15 seconds, so a walk per frame was ~60x more often than anything could read a new
    // answer. A second is still an order of magnitude fresher than the director needs.
    internal float itemsCountInterval = 1f;

    // One subtree walk per refresh, shared by both getters -- handleUpdate reads them back to
    // back every frame, and this is a full GetComponentsInChildren over every actor in the level.
    public virtual void refreshLevelItemCounts() {

        // Chose a time throttle over keeping the count incrementally: spawn, collect, pool return
        // and DestroyChildren would each have to stay in step with a running total forever, and a
        // single missed decrement silently closes the spawn gate for the rest of the round.
        // Re-walking is self-correcting and the walk is now rare.
        if (itemsCountTime >= 0f
           && Time.time - itemsCountTime < itemsCountInterval) {
            return;
        }

        itemsCountTime = Time.time;
        itemsCountCached = 0;
        itemWeaponsCountCached = 0;

        if (levelActorsContainerObject == null) {
            return;
        }

        // No `true` argument on purpose: pooled items are returned by deactivating them, so an
        // inactive item is a collected one and must not hold a slot against the cap.
        foreach (BaseGamePlayerItem gamePlayerItem in
                levelActorsContainerObject.GetComponentsInChildren<BaseGamePlayerItem>()) {

            if (gamePlayerItem.itemType == GameItemType.weapon) {
                itemWeaponsCountCached += 1;
            }
            else {
                itemsCountCached += 1;
            }
        }
    }

    public int itemsCount {
        get {
            refreshLevelItemCounts();

            return itemsCountCached;
        }
    }

    public int itemWeaponsCount {
        get {
            refreshLevelItemCounts();

            return itemWeaponsCountCached;
        }
    }

    public static bool shouldRunGame {
        get {

            if (GameDraggableEditor.isEditing) {
                return false;
            }

            return true;
        }
    }

    // ---------------------------------------------------------------------

    // EVENTS

    internal virtual void OnProfileShouldBeSavedEventHandler() {
        if (!GameConfigs.isGameRunning) {
            GameState.SaveProfile();
        }
    }

    internal void OnGameLevelItemsLoaded() {

        loadLevelActions(1f);
    }

    internal virtual void OnEditStateHandler(GameDraggableEditEnum state) {

        if (state == GameDraggableEditEnum.StateEditing) {
            ////GameHUD.Instance.ShowCurrentCharacter();
        }
        else {

#if USE_GAME_LIB_GAMES_UI
            GameHUD.Instance.ShowGameState();

            GameUIController.ShowHUD();
            //ShowUIPanelEditButton();
#endif
        }
    }

    // Listen to object creation events and create them such as network players...

    internal virtual void OnNetworkPlayerContainerAdded(string uid) {

        // Look for object by that uuid, if not create it

        //LogUtil.Log("OnNetworkPlayerContainerAdded:uid:", uid);

        if (uid == UniqueUtil.Instance.currentUniqueId
           || string.IsNullOrEmpty(uid)) {
            return;
        }

        GamePlayerController[] playerControllers = UnityObjectUtil.FindObjects<GamePlayerController>();

        if (playerControllers.Length > 0) {

#if USE_GAME_LIB_GAMEVERSES || ENABLE_FEATURE_NETWORKING

            bool found = false;

            foreach (GamePlayerController gamePlayerController in playerControllers) {
                if (gamePlayerController.uniqueId == uid) {
                    // already added
                    gamePlayerController.uniqueId = uid;
                    gamePlayerController.UpdateNetworkContainer(uid);
                    //gamePlayerController.ChangePlayerState(GamePlayerControllerState.ControllerNetwork);
                    //LogUtil.Log("OnNetworkPlayerContainerAdded:Updating character:" + uid);
                    found = true;
                    break;
                }
            }

            if (!found) {
                // create
                // Prefabs/Characters/GamePlayerObject

                string pathPlayer = Path.Combine(
                                        ContentPaths.appCacheVersionSharedPrefabCharacters,
                                        "GamePlayerObject");

                UnityEngine.Object prefabGameplayer = Resources.Load(pathPlayer);
                if (prefabGameplayer != null) {
                    Vector3 placementPos = Vector3.zero;
                    placementPos.z = -3f;
                    GamePlayerController playerControllerOther =
                        (Instantiate(prefabGameplayer, placementPos, Quaternion.identity)
                         as GameObject).GetComponent<GamePlayerController>();
                    playerControllerOther.ChangePlayerState(GamePlayerControllerState.ControllerNetwork);
                    playerControllerOther.UpdateNetworkContainer(uid);
                    //LogUtil.Log("OnNetworkPlayerContainerAdded:Creating character:" + uid);
                    //LogUtil.Log("OnNetworkPlayerContainerAdded:playerControllerOther.uniqueId:" + playerControllerOther.uniqueId);
                }
            }

#endif
        }
    }

    internal virtual void OnGameAIDirectorData(GameAIDirectorData actor) {
        loadActor(actor.code, actor.type);
    }

    internal virtual void OnGameItemDirectorData(GameItemData item) {

        // Pass the DATA, not just the code. The director stamps the type it asked for (item /
        // weapon) onto the message, and rebuilding a bare GameItemData from the code alone threw
        // it away -- which left the spawned object with no way to say which cap it counts against.
        loadItem(item);
    }

    // ---------------------------------------------------------------------

    // GAMEPLAYER CONTROLLER

    public virtual GamePlayerController currentPlayerController {
        get {
            return getCurrentController();
        }
    }

    public virtual GamePlayerController getCurrentController() {
        //if (GameController.Instance.currentGamePlayerController != null) {
        //    return GameController.Instance.currentGamePlayerController;
        //}
        return currentGamePlayerController;
    }

    public virtual GamePlayerController getGamePlayerController(string uid) {
        foreach (GamePlayerController gamePlayerController
                in UnityObjectUtil.FindObjects<GamePlayerController>()) {
            if (gamePlayerController.uniqueId == uid) {
                return gamePlayerController;
            }
        }
        return null;
    }

    public virtual GamePlayerController getGamePlayerController(GameObject go) {
        if (go != null) {
            GamePlayerController gamePlayerController = go.GetComponentInChildren<GamePlayerController>();
            if (gamePlayerController != null) {
                return gamePlayerController;
            }
        }
        return null;
    }

    public virtual GamePlayerController getGamePlayerControllerParent(GameObject go) {
        if (go != null) {
            GamePlayerCollision gamePlayerCollision = go.Get<GamePlayerCollision>();

            if (gamePlayerCollision == null) {
                return null;
            }

            if (gamePlayerCollision.gamePlayerController == null) {
                return null;
            }

            GamePlayerController gamePlayerController = gamePlayerCollision.gamePlayerController;
            if (gamePlayerController != null) {
                return gamePlayerController;
            }
        }
        return null;
    }

    public virtual GamePlayerController getGamePlayerControllerObject(GameObject go, bool onlyPlayerControlled) {

        GamePlayerController gamePlayerController = null;

        if (go == null) {
            return gamePlayerController;
        }

        // GameObject.name marshals a NEW string out of native on every read, and this runs from
        // collision contacts and per-agent action ticks. Read it once.
        string goName = go.name;

        if (goName.Contains("GamePlayerObject")) {

            gamePlayerController = getGamePlayerController(go);

            if (gamePlayerController != null) {

                if (!onlyPlayerControlled || gamePlayerController.IsPlayerControlled) {
                    return gamePlayerController;
                }
            }
        }

        // RESOLVED BY COMPONENT, not by name (2026-09-20). The two name lists here and in
        // hasGamePlayerControllerObject did not agree and both were incomplete against the prefabs: the objects that carry
        // GamePlayerCollision are named GamePlayerCollider, Helmet, Facemask and Main. A hit on a
        // Helmet or Facemask passed hasGamePlayerControllerObject and then resolved to null in
        // getGamePlayerControllerObject, so BaseGamePlayerItem.OnCollisionEnter saw true followed
        // by null and the item silently failed to collect; a Main collider was missed by both.
        // getGamePlayerControllerParent already answers null for anything without the component,
        // so the name gate only ever excluded real player colliders.
        if (gamePlayerController == null) {

            gamePlayerController = getGamePlayerControllerParent(go);

            if (gamePlayerController != null) {

                //LogUtil.Log("GameObjectChoice:gamePlayerController:" + gamePlayerController.name);

                if (!onlyPlayerControlled || gamePlayerController.IsPlayerControlled) {
                    return gamePlayerController;
                }
            }
        }

        return gamePlayerController;
    }

    public virtual bool hasGamePlayerControllerObject(GameObject go, bool onlyPlayerControlled) {

        GamePlayerController gamePlayerController = null;

        if (go == null) {
            return false;
        }

        // One marshalled string per call, as in getGamePlayerControllerObject above.
        string goName = go.name;

        if (goName.Contains("GamePlayerObject")) {

            gamePlayerController = getGamePlayerController(go);

            if (gamePlayerController != null) {

                if (!onlyPlayerControlled || gamePlayerController.IsPlayerControlled) {
                    return true;
                }
            }
        }

        // RESOLVED BY COMPONENT, not by name (2026-09-20). The two name lists here and in
        // getGamePlayerControllerObject did not agree and both were incomplete against the prefabs: the objects that carry
        // GamePlayerCollision are named GamePlayerCollider, Helmet, Facemask and Main. A hit on a
        // Helmet or Facemask passed hasGamePlayerControllerObject and then resolved to null in
        // getGamePlayerControllerObject, so BaseGamePlayerItem.OnCollisionEnter saw true followed
        // by null and the item silently failed to collect; a Main collider was missed by both.
        // getGamePlayerControllerParent already answers null for anything without the component,
        // so the name gate only ever excluded real player colliders.
        if (gamePlayerController == null) {

            gamePlayerController = getGamePlayerControllerParent(go);

            if (gamePlayerController != null) {

                //LogUtil.Log("GameObjectChoice:gamePlayerController:" + gamePlayerController.name);

                if (!onlyPlayerControlled || gamePlayerController.IsPlayerControlled) {
                    return true;
                }
            }
        }

        return false;
    }

    public float getGamePlayerControllerDistanceToCurrent(GameObject go) {
        return currentPlayerController.gameObject.Distance(go);
    }

    public bool isGamePlayerControllerWithinRenderDistanceToCurrent(GameObject go) {
        return getGamePlayerControllerDistanceToCurrent(go) < renderingVisualDistance;
    }

    // ----------------------------------------------------------------------

    // SCORING

    public virtual void gamePlayerScores(double val) {
        if (currentPlayerController != null) {
            currentPlayerController.ProgressScores(val);
        }
    }

    // ----------------------------------------------------------------------

    // ATTACK

    public virtual void gamePlayerAttack() {
        if (currentPlayerController != null) {
            currentPlayerController.SendAttack();
        }
    }

    public virtual void gamePlayerAttackAlt() {
        if (currentPlayerController != null) {
            currentPlayerController.SendAttackAlt();
        }
    }

    public virtual void gamePlayerAttackRight() {
        if (currentPlayerController != null) {
            currentPlayerController.SendAttackRight();
        }
    }

    public virtual void gamePlayerAttackLeft() {
        if (currentPlayerController != null) {
            currentPlayerController.SendAttackLeft();
        }
    }

    // ----------------------------------------------------------------------

    // DEFEND

    public virtual void gamePlayerDefend() {
        if (currentPlayerController != null) {
            currentPlayerController.SendDefend();
        }
    }

    public virtual void gamePlayerDefendAlt() {
        if (currentPlayerController != null) {
            currentPlayerController.SendDefendAlt();
        }
    }

    public virtual void gamePlayerDefendRight() {
        if (currentPlayerController != null) {
            currentPlayerController.SendDefendRight();
        }
    }

    public virtual void gamePlayerDefendLeft() {
        if (currentPlayerController != null) {
            currentPlayerController.SendDefendLeft();
        }
    }

    // ----------------------------------------------------------------------

    // JUMP

    public virtual void gamePlayerJump() {
        if (currentPlayerController != null) {
            currentPlayerController.InputJump();
        }
    }

    // ----------------------------------------------------------------------

    // MOVE

    public virtual void gamePlayerMove(Vector3 amount) {
        if (currentPlayerController != null) {
            currentPlayerController.InputMove(amount);
        }
    }

    // ----------------------------------------------------------------------

    // STRAFE

    public virtual void gamePlayerStrafe(Vector3 amount) {
        if (currentPlayerController != null) {
            currentPlayerController.InputStrafe(amount);
        }
    }

    // ----------------------------------------------------------------------

    // STRAFE

    public virtual void gamePlayerMove(Vector3 amount, Vector3 rangeStart, Vector3 rangeEnd, bool append = true) {
        if (currentPlayerController != null) {
            currentPlayerController.InputMove(amount, rangeStart, rangeEnd, append);
        }
    }


    // ----------------------------------------------------------------------

    // STRAFE

    public virtual void gamePlayerSlide(Vector3 amount) {
        if (currentPlayerController != null) {
            currentPlayerController.InputSlide(amount);
        }
    }

    // ----------------------------------------------------------------------

    // SPEED

    public virtual void gamePlayerSetSpeed(float amount) {
        if (currentPlayerController != null) {
            currentPlayerController.GamePlayerMoveSpeedSet(amount);
        }
    }

    // ----------------------------------------------------------------------

    // USE

    public virtual void gamePlayerUse() {
        if (currentPlayerController != null) {
            currentPlayerController.InputUse();
        }
    }

    // ----------------------------------------------------------------------

    // MOUNT

    public virtual void gamePlayerMount() {
        if (currentPlayerController != null) {
            currentPlayerController.InputMount();
        }
    }

    // ----------------------------------------------------------------------

    // SKILL

    public virtual void gamePlayerSkill() {
        if (currentPlayerController != null) {
            currentPlayerController.InputSkill();
        }
    }

    // ----------------------------------------------------------------------

    // MAGIC

    public virtual void gamePlayerMagic() {
        if (currentPlayerController != null) {
            currentPlayerController.InputMagic();
        }
    }

    // ----------------------------------------------------------------------

    // ASSET CONTEXT LOADING

    public virtual string gameItemCodeContextGet(string codeItem) {

        return codeItem;
    }

    // ----------------------------------------------------------------------

    // ZONES

    public virtual GameZone getGameZone(GameObject go) {
        if (go != null) {
            return go.GetComponent<GameZone>();
        }
        return null;
    }

    public virtual GameZoneGoal getGoalZone(GameObject go) {
        if (go != null) {
            return go.GetComponent<GameZoneGoal>();
        }
        return null;
    }

    public virtual GameZoneBad getBadZone(GameObject go) {
        if (go != null) {
            return go.GetComponent<GameZoneBad>();
        }
        return null;
    }

    public virtual void changeGameZone(string zone) {

    }

    // ---------------------------------------------------------------------

    // BOUNDS

    public virtual void initGameWorldBounds() {
        if (gameBounds == null) {
            gameBounds = gameObject.AddComponent<GameBounds>();
            gameBounds.boundaryTopLeft = boundaryTopLeft;
            gameBounds.boundaryTopRight = boundaryTopRight;
            gameBounds.boundaryBottomLeft = boundaryBottomLeft;
            gameBounds.boundaryBottomRight = boundaryBottomRight;
            gameBounds.boundaryTopCeiling = boundaryTopCeiling;
            gameBounds.boundaryBottomAbyss = boundaryBottomAbyss;
        }
    }

    public virtual bool checkBounds(Vector3 point) {
        return gameBounds.CheckBounds(point);
    }

    public virtual Vector3 filterBounds(Vector3 point) {
        return gameBounds.FilterBounds(point);
    }

    public virtual bool shouldUpdateBounds() {
        return gameBounds.ShouldUpdateBounds();
    }

    // ---------------------------------------------------------------------

    // LEVELS

    public virtual void loadLevelActions(float delay) {
        StartCoroutine(loadLevelActionsCo(delay));
    }

    IEnumerator loadLevelActionsCo(float delay) {
        yield return new WaitForSeconds(delay);
        loadLevelActions();
    }

    public virtual void loadLevelActions() {
        foreach (GameZoneActionAsset gameZoneActionAsset in
                levelItemsContainerObject.GetList<GameZoneActionAsset>()) {

            if (gameZoneActionAsset.gameZoneType == GameZoneKeys.action_none) {
                // Make it a type of needed action or none. 
                // Update placeholder actions to actual actions of default

            }
        }
    }

    public virtual void loadLevelAssets() {
        loadLevelAssets(GameLevels.Current.code);
    }

    // LEVEL EDGE DISPLAY (additive, off by default): one generated mesh that shows where the
    // boundaryEdgeObject rectangle ends. A game turns it on by overriding useBoundaryEdgeDisplay.
    // Display only - the walls and clamps that stop the player are unchanged.

    public virtual bool useBoundaryEdgeDisplay {
        get { return false; }
    }

    public virtual Color boundaryEdgeDisplayColor {
        get { return Color.white; }
    }

    BoundaryEdgeDisplay boundaryEdgeDisplay;

    // Ground height for the edge: the corner objects' own y unless overridden.
    public virtual float getBoundaryEdgeDisplayGroundY() {
        return Mathf.Max(
            boundaryEdgeObjectBottomLeft.transform.position.y,
            boundaryEdgeObjectBottomRight.transform.position.y,
            boundaryEdgeObjectTopLeft.transform.position.y,
            boundaryEdgeObjectTopRight.transform.position.y);
    }

    public virtual void updateBoundaryEdgeDisplay() {

        if (!useBoundaryEdgeDisplay) {
            return;
        }

        if (boundaryEdgeObjectBottomLeft == null
            || boundaryEdgeObjectBottomRight == null
            || boundaryEdgeObjectTopLeft == null
            || boundaryEdgeObjectTopRight == null
            || levelContainerObject == null) {
            return;
        }

        if (boundaryEdgeDisplay == null) {
            boundaryEdgeDisplay = BoundaryEdgeDisplay.Ensure(levelContainerObject.transform);
        }

        // x = minX, y = minZ, width/height = extents on x/z
        Rect rect = getBoundaryEdgeDisplayRect();

        boundaryEdgeDisplay.Build(
            rect.xMin, rect.yMin, rect.xMax, rect.yMax,
            getBoundaryEdgeDisplayGroundY(),
            boundaryEdgeDisplayColor);
    }

    // The rectangle to draw, on x/z (Rect.y is world z). Default: the boundaryEdgeObject corners,
    // read the same way as getRandomSpawnLocation (x from the bottom pair, z from the left pair).
    // A game whose walls stand inside the corners overrides this to draw where the player stops.
    public virtual Rect getBoundaryEdgeDisplayRect() {
        float x0 = boundaryEdgeObjectBottomLeft.transform.position.x;
        float x1 = boundaryEdgeObjectBottomRight.transform.position.x;
        float z0 = boundaryEdgeObjectBottomLeft.transform.position.z;
        float z1 = boundaryEdgeObjectTopLeft.transform.position.z;
        return Rect.MinMaxRect(
            Mathf.Min(x0, x1), Mathf.Min(z0, z1),
            Mathf.Max(x0, x1), Mathf.Max(z0, z1));
    }

    public virtual void loadLevelAssets(string code) {

        // LogUtil.Log("GAME START FLOW: STEP #10: loadLevelAssets: code:" + code);

        GameDraggableEditor.levelItemsContainerObject = levelItemsContainerObject;

        //GameLevelItems.Current.code = code;

        // Clear items from LevelContainer
        reset();

        Debug.Log("loadLevelAssets:" + " code:" + code);

        // Change data codes
        GameLevels.Instance.ChangeCurrentAbsolute(code);
        GameLevelItems.Instance.ChangeCurrentAbsolute(code);

        // Prepare game level items for this mode
        loadLevelItems();

        // Load in the level assets
        GameDraggableEditor.LoadLevelItems();

        handlePostLoadLevelAssetsGameplayType();

        updateBoundaryEdgeDisplay();

        // Find actions and make them current actions or none

        //List<AppContentCollectItem> actionItemsAsset = new List<AppContentCollectItem>();

        //foreach(AppContentCollectItem collectItem in 
        //        AppContentCollects.Current.GetItemsData()) {
        //    if(collectItem.IsCodeActionAssetAttack()) {
        //        actionCodes.Add(collectItem);
        //    }
        //}

        /*
        foreach(GameZoneActionAsset gameZoneActionAsset in 
                levelItemsContainerObject.GetList<GameZoneActionAsset>()) {

            if(gameZoneActionAsset.gameZoneType == GameZoneKeys.action_none) {
                // Make it a type of needed action or none.

                gameZoneActionAsset.Load(
                    GameZoneKeys.action_attack, 
                    GameZoneActions.action_attack,
                    "level-building-" + UnityEngine.Random.Range(1,10),
                    "platform-large-1");
            }
        }
        */
    }

    public virtual void loadLevel(string code) {

        //LogUtil.Log("GAME START FLOW: STEP #6: loadLevel: code:" + code);

        // Load the game levelitems for the game level code

        ////GameController.StartGame(code);

        prepareGame(code);

        //GameController.LoadLevelAssets(code);
        //GameHUD.Instance.SetLevelInit(GameLevels.Current);
        //GameHUD.Instance.AnimateIn();
        //GameUI.Instance.ToggleGameUI();
    }

    public virtual void loadLevelItems() {

        // A saved or shipped level plays as authored; only a level without one is generated
        // (see GameLevelItemSources for the keys and order).
        if (GameLevelItemSources.ApplyCurrent(GameLevels.Current.code)) {
            return;
        }

        bool updated = false;

        // Load level items by game type....

        if (AppModes.Instance.isAppModeGameChallenge) {

            LogUtil.Log("loadLevelItems: AppModes.Instance.isAppModeGameChallenge:"
            + AppModes.Instance.isAppModeGameChallenge);

            if (AppModeTypes.Instance.isAppModeTypeGameDefault) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameDefault:"
                + AppModeTypes.Instance.isAppModeTypeGameDefault);

                if (AppContentStates.Instance.isAppContentStateGameChallenge) {

                    LogUtil.Log("loadLevelItems: AppModes.Instance.isAppContentStateGameChallenge:"
                    + AppContentStates.Instance.isAppContentStateGameChallenge);

                    GameLevelItems.Current.level_items
                        = getLevelRandomizedGrid();
                    updated = true;
                }
            }
        }
        else if (AppModes.Instance.isAppModeGameTraining) {
            LogUtil.Log("loadLevelItems: AppModes.Instance.isAppModeGameTraining:"
            + AppModes.Instance.isAppModeGameTraining);

            if (AppModeTypes.Instance.isAppModeTypeGameDefault) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameDefault:"
                + AppModeTypes.Instance.isAppModeTypeGameDefault);

            }
            else if (AppModeTypes.Instance.isAppModeTypeGameChoice) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameChoice:"
                + AppModeTypes.Instance.isAppModeTypeGameChoice);

                // LOAD CHOICE GAME LEVEL ITEMS

                if (AppContentStates.Instance.isAppContentStateGameTrainingChoiceQuiz) {

                    LogUtil.Log("loadLevelItems: AppModes.Instance.isAppContentStateGameTrainingChoiceQuiz:"
                    + AppContentStates.Instance.isAppContentStateGameTrainingChoiceQuiz);

                    GameLevelItems.Current.level_items
                        = getLevelRandomizedGrid(GameLevelGridData.GetModeTypeChoice(4));
                    updated = true;
                }

            }
            else if (AppModeTypes.Instance.isAppModeTypeGameCollection) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameCollection:"
                + AppModeTypes.Instance.isAppModeTypeGameCollection);

                // LOAD COLLECTION GAME LEVEL ITEMS
            }
            else if (AppModeTypes.Instance.isAppModeTypeGameContent) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameContent:"
                + AppModeTypes.Instance.isAppModeTypeGameContent);
            }
            else if (AppModeTypes.Instance.isAppModeTypeGameTips) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameTips:"
                + AppModeTypes.Instance.isAppModeTypeGameTips);
            }
        }
        else {
            // if(AppModes.Instance.isAppModeGameArcade) {
            LogUtil.Log("loadLevelItems: AppModes.Instance.isAppModeGameArcade:"
            + AppModes.Instance.isAppModeGameArcade);

            if (AppModeTypes.Instance.isAppModeTypeGameDefault) {

                LogUtil.Log("loadLevelItems: AppModeTypes.Instance.isAppModeTypeGameDefault:"
                + AppModeTypes.Instance.isAppModeTypeGameDefault);

                if (AppContentStates.Instance.isAppContentStateGameArcade) {

                    LogUtil.Log("loadLevelItems: AppModes.Instance.isAppContentStateGameArcade:"
                    + AppContentStates.Instance.isAppContentStateGameArcade);

                    GameLevelItems.Current.level_items
                        = getLevelRandomizedGrid();
                    updated = true;
                }
            }
            //}
        }

        if (!updated) {
            GameLevelItems.Current.level_items
                = getLevelRandomizedGrid();
        }
    }

    public virtual void saveCurrentLevel() {
        GameDraggableEditor.SaveCurrentLevel(
            levelItemsContainerObject);
    }

    public virtual void playGame() {

        if (!levelInitializing) {

            //AdNetworks.ShowFullscreenAd();

            //if(string.IsNullOrEmpty(GameLevels.Current.code)) {
            //    GameLevels.Instance.ChangeCurrentAbsolute("1-1");
            //}

            // A level must never start with no app content state. AppModes is driven ONLY from
            // AppContentStates.ChangeState (it reads the state's `key`), and everything the mode
            // dispatch guards -- the countdown in checkForGameOver, the health game-over, the
            // per-mode level items, the results scoring -- is silently skipped when no mode
            // matches. The mode-select buttons do set it, but any route that reaches PLAY without
            // passing one leaves it empty. Measured 2026-08-29: 90.000s still remaining after a
            // level had been running for minutes, and the level could never end.
            restoreAppContentStateIfUnset();

            loadPlayerCharacterIfUnset();

            loadStartLevel();
        }
    }

    // The player actor is SCENE-RESIDENT (`currentGamePlayerController`, wired in the scene) and
    // nothing on the level-start path ever initialises it. The only thing that does is tapping the
    // player object on the main menu -- BaseGameUIPanelMain -> GameController
    // .LoadCurrentProfileCharacter -> loadProfileCharacter -> changeCharacterModel ->
    // ChangeCharacter, which is what sets ControllerPlayer + ContextInput and loads the model.
    //
    // Any route into a level that does not pass that tap leaves the actor ControllerNotSet /
    // ContextNotSet with an empty model holder. `IsPlayerControlled` is then false, so
    // LoadWeapon(code) returns at its own `if (!IsPlayerControlled)` guard and NOBODY IN THE LEVEL
    // CARRIES A WEAPON -- measured 2026-08-29 in a live arcade level: zero GamePlayerWeapon
    // components, six actors, all of them agents or sidekicks.
    //
    // Only ever fills in an UNINITIALISED player. A character the player chose is already the
    // profile character this reloads, so a live actor is left alone.
    public virtual void loadPlayerCharacterIfUnset() {

        if (currentGamePlayerController == null) {
            return;
        }

        bool characterLoaded
            = currentGamePlayerController.gamePlayerModelHolderModel != null
                && currentGamePlayerController.gamePlayerModelHolderModel.transform.childCount > 0;

        if (currentGamePlayerController.IsPlayerControlled && characterLoaded) {
            return;
        }

        LogUtil.Log("playGame: player actor is not initialised, loading the profile character");

        loadCurrentProfileCharacter();
    }

    // The product's content state when nothing else has chosen one. Override per game.
    public virtual string defaultAppContentStateCode {
        get {
            return AppContentStateMeta.appContentStateGameArcade;
        }
    }

    // Only ever FILLS IN an empty content state -- it never overrides one the player's own
    // navigation set, so a mode button still wins. The profile has persisted the last state all
    // along (SetCurrentAppContentState, written from ChangeState) and nothing ever read it back;
    // this is that read, with defaultAppContentStateCode as the last resort.
    public virtual void restoreAppContentStateIfUnset() {

        if (!string.IsNullOrEmpty(AppContentStates.Current.code)) {
            return;
        }

        string code = GameProfiles.Current.GetCurrentAppContentState(defaultAppContentStateCode);

        if (AppContentStates.Instance.GetByCode(code) == null) {
            code = defaultAppContentStateCode;
        }

        LogUtil.Log("playGame: no app content state set, restoring:" + code);

        changeGameStates(code);
    }

    public virtual void initLevel(string levelCode) {
        StartCoroutine(initLevelCo(levelCode));
    }

    IEnumerator initLevelCo(string levelCode) {

        //LogUtil.Log("GAME START FLOW: STEP #5: startLevelCo: levelCode:" + levelCode);
        levelInitializing = true;
        levelPlayerReadied = false;

        //resetRuntimeData();

        if (currentGamePlayerController != null) {
            currentGamePlayerController.PlayerEffectWarpFadeIn();
        }

        //return;

#if USE_GAME_LIB_GAMES_UI

        // Put the toolkit menu chrome (header + previous menu screen) away NOW, before the loader
        // shows. Toolkit views composite above the whole NGUI camera stack, so the NGUI prepare/
        // loader overlay below would otherwise be covered by the header + menu until the late
        // onGameStarted -> HideUI (2026-07-20 user report). Must run BEFORE ShowDefault so it does
        // not hide the prepare overlay itself.
        GameUIController.HidePanelsForLevelLoad();

        UIPanelOverlayPrepare.ShowDefault();

        GameUIPanelOverlays.Instance.ShowOverlayWhite();
#endif

        yield return new WaitForSeconds(1.5f);

        // PRELOAD/CACHE/POOL CONTROLLERS

        //yield return StartCoroutine(GameAIController.Instance.preloadCo());

        //yield return StartCoroutine(GameItemController.Instance.preloadCo());

#if USE_GAME_LIB_GAMES_UI
        GameHUD.Instance.ResetIndicators();
#endif

        // TODO load customizations
        loadLevel(levelCode);

        // TODO load anim
    }

    public virtual void preloadLevelAssetPreset(GameDataAssetPreset assetDataItem) {
        if (Application.isEditor) {
            return;
        }

        StartCoroutine(preloadLevelAssetPresetCo(assetDataItem));
    }

    IEnumerator preloadLevelAssetPresetCo(GameDataAssetPreset assetDataItem) {

        //yield return new WaitForEndOfFrame();

        if (Application.isEditor) {
            yield break;
        }

        int minAssetLimit = (int)assetDataItem.min;
        int maxAssetLimit = (int)assetDataItem.max;

        GamePreset assetPreset = GamePresets.Instance.GetById(assetDataItem.code);

        if (assetPreset != null) {

            foreach (GamePresetItem presetItem in assetPreset.data.items) {

                //Debug.Log("preloadLevelAssetPreset: " + presetItem.code);

                for (int i = 0; i < 5; i++) {

                    //yield return new WaitForEndOfFrame();

                    GameObject go = AppContentAssets.LoadAssetLevelAssets(presetItem.code);

                    //yield return new WaitForEndOfFrame();

                    go.DestroyGameObject();
                }
            }
        }

        yield return new WaitForEndOfFrame();
    }

    internal virtual void initLevelFinish(string levelCode) {
        StartCoroutine(initLevelFinishCo(levelCode));
    }

    IEnumerator initLevelFinishCo(string levelCode) {

#if USE_GAME_LIB_GAMES_UI
        if (UIPanelOverlayPrepare.Instance != null) {
            UIPanelOverlayPrepare.Instance.ShowTipsObjectMode();
        }
#endif

        Messenger<string>.Broadcast(GameMessages.gameInitLevelStart, levelCode);

        // REAL time. A scaled wait never finishes while Time.timeScale is 0, and everything below
        // -- hiding the prepare overlay and releasing levelInitializing -- then never runs. A
        // latched levelInitializing makes playGame() a silent no-op, so no further round could be
        // started, Results' "continue" included (iter 25, items 21/22).
        yield return new WaitForSecondsRealtime(1f);

        // The flag is released however this ends. A listener throwing in one of the broadcasts
        // below would otherwise kill the coroutine with the flag still set. (A StopCoroutine skips
        // a finally, which is why releaseLevelInitializing() is also called when a round starts
        // and when it is quit.)
        try {

            // The round can already be running: a Ready that lands inside the wait above starts it.
            // Bringing the white flash and the READY screen back up over live gameplay is how the
            // prepare overlay stayed on screen for the whole round.
            bool roundStarted = GameConfigs.isGameRunning;

            if (currentGamePlayerController != null && !roundStarted) {
                currentGamePlayerController.PlayerEffectWarpFadeIn();
            }

#if USE_GAME_LIB_GAMES_UI

            // The level-load white flash goes whether or not the round has started: this only
            // HIDES it, and nothing else does, so skipping it for a started round left that round
            // playing under an opaque white sheet.
            GameUIPanelOverlays.Instance.HideOverlayWhiteFlashOut();

            // Ready() already dismissed the prepare overlay (releaseLevelInitializing). Doing it
            // again over a LIVE round is not harmless: its HideStates() closes the RPG health and
            // energy dialogs, and their AnimateOut -> HideContent -> ContentPause() puts the game
            // in GameContentDisplay. A READY tapped inside the wait above (a fast double tap on the
            // play arrow) started the round, this paused it, the READY screen was already gone and
            // the white flash was never hidden: a white screen with no way forward.
            if (!roundStarted) {
                UIPanelOverlayPrepare.HideAll();
            }
#endif

            //UIPanelOverlayPrepare.Instance.HideStates();
            //UIPanelOverlayPrepare.Instance.HideCamera();

            Messenger<string>.Broadcast(GameMessages.gameInitLevelEnd, levelCode);

            Messenger<string>.Broadcast(GameMessages.gameLevelStart, levelCode);

#if USE_GAME_LIB_GAMES_UI
            if (!roundStarted) {
                UIPanelOverviewMode.ShowDefault();
            }
#endif
        }
        finally {
            levelInitializing = false;
        }
    }

    // The level-load sequence is over, whether or not initLevelFinishCo got to the end. Called
    // when the player readies the round (UIPanelOverviewMode.Ready), when it reaches Results, and
    // when it is quit, so
    // neither a stopped coroutine nor an out-of-order InitFinish/Ready can leave the next
    // playGame() gated or the prepare overlay up. NOT from onGameStarted: that runs at level
    // prepare, while the loader is still legitimately up waiting for its tap.
    public virtual void releaseLevelInitializing() {

        levelInitializing = false;

#if USE_GAME_LIB_GAMES_UI
        UIPanelOverlayPrepare.HideAll();
#endif
    }

    public virtual void startLevel(string levelCode) {
        initLevel(levelCode);
    }

    /*
    public virtual IEnumerator startLevelCo(string levelCode) {

        yield return StartCoroutine(initLevelCo(levelCode));
        
        yield return StartCoroutine(initLevelFinishCo(levelCode));
    }
    */

    public virtual void changeLevelFlash() {
        startLevel(GameLevels.Current.code);
    }

    // ---------------------------------------------------------------------
    // PROFILE

    public virtual void saveGameStates() {
        GameProfiles.Current.SetCurrentAppMode(AppModes.Current.code);
        GameProfiles.Current.SetCurrentAppModeType(AppModeTypes.Current.code);
        GameProfiles.Current.SetCurrentAppState(AppStates.Current.code);
        GameProfiles.Current.SetCurrentAppContentState(AppContentStates.Current.code);

        LogUtil.Log("saveGameStates:AppModes.Current.code:" + AppModes.Current.code);
        LogUtil.Log("saveGameStates:AppModeTypes.Current.code:" + AppModeTypes.Current.code);
        LogUtil.Log("saveGameStates:AppStates.Current.code:" + AppStates.Current.code);
        LogUtil.Log("saveGameStates:AppContentStates.Current.code:" + AppContentStates.Current.code);

        GameState.SaveProfile();
    }

    public virtual void changeGameStates(string app_content_state) {

        LogUtil.Log("changeGameStates:app_content_state:" + app_content_state);

        //try {
        AppContentStates.Instance.ChangeState(app_content_state);
        //}
        //catch (Exception e) {
        //    LogUtil.Log("ERROR:changeGameState:e:" + e.Message + e.StackTrace);
        //}
        saveGameStates();

        LogUtil.Log("changeGameStates:app_content_state:AFTER:" + app_content_state);

    }
    //AppContentStates.Instance.ChangeState(AppContentStateMeta.appContentStateGameArcade);

    public virtual void changeCharacterModel(string characterCode) {
        currentPlayerController.ChangeCharacter(characterCode);
    }

    public virtual void loadCurrentProfileCharacter() {

        string characterProfileCode = GameProfileCharacters.Current.GetCurrentCharacterProfileCode();

        loadProfileCharacter(characterProfileCode);
    }

    public virtual void loadProfileCharacter(string characterProfileCode) {

        GameProfileCharacterItem profileCharacterItem =
            GameProfileCharacters.Current.GetCharacter(characterProfileCode);

        if (profileCharacterItem == null) {
            return;
        }

        GameProfileCharacters.Current.SetCurrentCharacterProfileCode(characterProfileCode);

        string characterCode = ProfileConfigs.defaultGameCharacterCode;

        if (!string.IsNullOrEmpty(profileCharacterItem.characterCode)) {
            characterCode = profileCharacterItem.characterCode;
        }

        changeCharacterModel(characterCode);
    }

    public virtual void loadStartLevel() {
        loadStartLevel(GameLevels.Current.code);// GameConfigs.defaultGameLevelCode);
    }

    public virtual void loadStartLevel(string levelCode) {

        GameDraggableEditor.ChangeStateEditing(GameDraggableEditEnum.StateNotEditing);
        startLevel(levelCode);
    }

    public virtual void loadActor(string characterCode, string displayType) {

        GameActorDataItem actorDataItem = new GameActorDataItem();
        actorDataItem.code = characterCode;
        actorDataItem.type = BaseDataObjectKeys.character;
        actorDataItem.data_type = GameSpawnType.zonedType;
        actorDataItem.display_type = displayType;

        //for (int i = 0; i < actorDataItem.currentSpawnAmount; i++) {
        loadActor(actorDataItem);
        //}
    }

    public virtual void loadActor(
        string characterCode,
        string characterType,
        string spawnType,
        string displayType,
        Vector3 pos,
        Quaternion rot,
        bool overrideLoading = false) {

        GameActorDataItem actorDataItem = new GameActorDataItem();
        actorDataItem.code = characterCode;
        actorDataItem.type = characterType;
        actorDataItem.data_type = spawnType;
        actorDataItem.display_type = displayType;
        actorDataItem.position_data.FromVector3(pos);
        actorDataItem.rotation_data.FromVector3(rot.eulerAngles);
        actorDataItem.overrideLoading = overrideLoading;

        //for (int i = 0; i < actor.currentSpawnAmount; i++) {
        loadActor(actorDataItem);
        //}
    }

    public virtual void loadActor(GameActorDataItem data) {
        StartCoroutine(loadActorCo(data));
    }

    public virtual void loadItem(string itemCode, string itemType, string spawnType, Vector3 pos) {

        GameItemData data = new GameItemData();
        data.code = itemCode;
        data.type = itemType;
        data.data_type = spawnType;
        data.position_data.FromVector3(pos);

        // DEFAULT ITEM LOADING

        //for (int i = 0; i < item.currentSpawnAmount; i++) {
        loadItem(data);
        //} 
    }

    public virtual void loadItem(string itemCode) {

        GameItemData data = new GameItemData();
        data.code = itemCode;

        // DEFAULT ITEM LOADING

        //for (int i = 0; i < item.currentSpawnAmount; i++) {
        loadItem(data);
        //}
    }

    public virtual void loadItem(GameItemData data) {
        StartCoroutine(loadItemCo(data));
    }

    public virtual Vector3 currentPlayerPosition {
        get {
            return getCurrentPlayerPosition();
        }
    }

    public virtual Vector3 getCurrentPlayerPosition() {
        Vector3 currentPlayerPosition = Vector3.zero;
        if (currentPlayerController != null) {
            if (currentPlayerController.gameObject != null) {
                currentPlayerPosition = currentPlayerController.gameObject.transform.position;
            }
        }
        return currentPlayerPosition;
    }

    public virtual Vector3 getRandomSpawnLocation() {
        Vector3 spawnLocation = Vector3.zero;
        Vector3 currentPlayerPosition = getCurrentPlayerPosition();

        Vector3 boundaryBottomLeftPosition = boundaryEdgeObjectBottomLeft.transform.position;
        Vector3 boundaryBottomRightPosition = boundaryEdgeObjectBottomRight.transform.position;
        Vector3 boundaryTopLeftPosition = boundaryEdgeObjectTopLeft.transform.position;
        Vector3 boundaryTopRightPosition = boundaryEdgeObjectTopRight.transform.position;

        float playerTopLeft = currentPlayerPosition.z - 50f;
        float playerTopRight = currentPlayerPosition.z + 50f;
        float playerBottomLeft = currentPlayerPosition.x - 50f;
        float playerBottomRight = currentPlayerPosition.x + 50f;

        //Rect rect = new Rect(0, 0, 150, 150);
        //if (rect.Contains())
        //    print("Inside");

        if (playerBottomLeft < boundaryBottomLeftPosition.x) {
            playerBottomLeft = boundaryBottomLeftPosition.x;
        }
        else if (playerBottomRight > boundaryBottomRightPosition.x) {
            playerBottomRight = boundaryBottomRightPosition.x;
        }
        else if (playerTopRight < boundaryTopRightPosition.z) {
            playerTopRight = boundaryTopRightPosition.z;
        }
        else if (playerTopLeft < boundaryTopLeftPosition.z) {
            playerTopLeft = boundaryTopLeftPosition.z;
        }

        spawnLocation.z = UnityEngine.Random.Range(playerTopLeft, playerTopRight);
        spawnLocation.x = UnityEngine.Random.Range(playerBottomLeft, playerBottomRight);
        spawnLocation.y = 0f;

        return spawnLocation;
    }

    //bool loadingCharacterContainer = false;

    IEnumerator loadActorCo(GameActorDataItem data) {

        //if (loadingCharacterContainer) {
        //    yield break; 
        //}

        //loadingCharacterContainer = true;

        GameCharacter gameCharacter = GameCharacters.Instance.GetById(data.code);

        if (gameCharacter == null) {
            //loadingCharacterContainer = false;
            yield break;
        }

        string modelPath = ContentPaths.appCacheVersionSharedPrefabCharacters;
        modelPath = PathUtil.Combine(modelPath, "GamePlayerObject");

        // TODO data and pooling and network

        GameObject prefabObject = PrefabsPool.PoolPrefab(modelPath);

        Vector3 spawnLocation = data.position_data.GetVector3();

        //Debug.Log("loadActorCo:" + " data.json:" + data.ToJson());
        //Debug.Log("loadActorCo:" + " modelPath:" + modelPath);
        //Debug.Log("loadActorCo:" + " gameCharacter:" + gameCharacter.code);

        if (data.data_type == GameSpawnType.zonedType) {
            // get left/right spawn location
            string leftMiddle = "left-middle";
            string rightMiddle = "right-middle";
            string spawnCode = rightMiddle;

            if (currentGameZone == GameZoneKeys.goal_right) {
                spawnCode = rightMiddle;
            }
            else if (currentGameZone == GameZoneKeys.goal_left) {
                spawnCode = leftMiddle;
            }

            //LogUtil.Log("spawnCode:" + spawnCode);

            GamePlayerSpawn spawn = GameAIController.GetSpawn(spawnCode);

            if (spawn != null) {
                spawnLocation = spawn.gameObject.transform.position;
            }
            else {

                // get random
                if (currentGameZone == GameZoneKeys.goal_right) {
                    spawnLocation = Vector3.zero.WithX(80f).WithZ(currentPlayerPosition.z);// UnityEngine.Random.Range(-20, 20));
                }
                else if (currentGameZone == GameZoneKeys.goal_left) {
                    spawnLocation = Vector3.zero.WithX(-80f).WithZ(currentPlayerPosition.z);// UnityEngine.Random.Range(-20, 20));
                }
            }

            if (spawnLocation == Vector3.zero) {
                spawnLocation = getRandomSpawnLocation();
            }
        }
        else if (data.data_type == GameSpawnType.randomType) {
            // get random
            spawnLocation = getRandomSpawnLocation();
        }
        else if (data.data_type == GameSpawnType.explicitType) {
            // get random
            spawnLocation = data.position_data.GetVector3();
        }
        else if (data.data_type == GameSpawnType.pointsType) {
            // FIND spawn location
        }

        if (spawnLocation == Vector3.zero) {
            spawnLocation = getRandomSpawnLocation();
        }

        if (data.data_type == GameSpawnType.centeredType) {
            spawnLocation = Vector3.zero;
        }

        if (prefabObject == null) {
            //loadingCharacterContainer = false;
            yield break;
        }

        GameObject characterObject = GameObjectHelper.CreateGameObject(
                                         prefabObject, spawnLocation, Quaternion.identity, GameConfigs.usePooledGamePlayers) as GameObject;

        //Debug.Log("loadActorCo:" + " characterObject:" + characterObject.name);

        if (characterObject != null) {

            characterObject.transform.parent = levelActorsContainerObject.transform;

            characterObject.transform.localScale = Vector3.one;
            //characterObject.transform.localPosition = Vector3.zero;
            characterObject.transform.position = spawnLocation;

            GamePlayerController characterGamePlayerController
                = characterObject.Get<GamePlayerController>();

            if (characterGamePlayerController != null) {

                if (data.display_type == GameActorType.player) {
                    characterGamePlayerController.Init(
                        GamePlayerControllerState.ControllerPlayer,
                        GamePlayerContextState.ContextInput,
                        data.overrideLoading);

                    characterGamePlayerController.attackRange = 12f;
                }
                else if (data.display_type == GameActorType.sidekick) {
                    characterGamePlayerController.Init(
                        GamePlayerControllerState.ControllerSidekick,
                        GamePlayerContextState.ContextFollowAgent,
                        data.overrideLoading);

                    characterGamePlayerController.attackRange = 12f;
                }
                else { //if (data.display_type == GameActorType.enemy) {                        
                    //characterGamePlayerController.currentTarget = getCurrentPlayerController.gameObject.transform;
                    //characterGamePlayerController.ChangeContextState(GamePlayerContextState.ContextFollowAgentAttack);
                    //characterGamePlayerController.ChangePlayerState(GamePlayerControllerState.ControllerAgent);
                    characterGamePlayerController.Init(
                        GamePlayerControllerState.ControllerAgent,
                        GamePlayerContextState.ContextFollowAgentAttack,
                        data.overrideLoading);

                    characterGamePlayerController.attackRange = 12f;
                }

                characterGamePlayerController.LoadCharacter(data.code);

                characterGamePlayerController.transform.localScale
                    = data.scale_data.GetVector3();

            }
        }

        //loadingCharacterContainer = false;
    }

    IEnumerator loadItemCo(GameItemData data) {

        if (data == null) {
            yield break;
        }

        GameItem item = GameItems.Instance.GetById(data.code);

        if (item == null) {
            //Debug.Log("loadItemCo:" + "Item not found" + " code:" + data.code);
            yield break;
        }

        string path = Path.Combine(
                          ContentPaths.appCacheVersionSharedPrefabLevelItems,
                          item.data.GetModel().code);

        GameObject prefabObject = PrefabsPool.PoolPrefab(path);
        Vector3 spawnLocation = Vector3.zero;

        //Debug.Log("loadItemCo:" + " data.json:" + data.ToJson());

        if (data.data_type == GameSpawnType.zonedType) {

            // get left/right spawn location
            //string leftMiddle = "left-middle";
            //string rightMiddle = "right-middle";
            //string spawnCode = rightMiddle;
            if (currentGameZone == GameZoneKeys.goal_right) {
                //spawnCode = rightMiddle;
            }
            else if (currentGameZone == GameZoneKeys.goal_left) {
                //spawnCode = leftMiddle;
            }

            // LogUtil.Log("spawnCode:" + spawnCode);

            //GamePlayerSpawn spawn = GameAIController.GetSpawn(spawnCode);
            //if(spawn != null) {
            //    spawnLocation = spawn.gameObject.transform.position;
            //}
            //else {

            // get random
            if (currentGameZone == GameZoneKeys.goal_right) {

                spawnLocation = Vector3.zero
                    .WithX(UnityEngine.Random.Range(
                    0, gameBounds.boundaryTopRight.transform.position.x))
                        .WithY(50f)
                        .WithZ(UnityEngine.Random.Range(
                    boundaryBottomLeft.transform.position.z,
                    boundaryTopLeft.transform.position.z));
            }
            else if (currentGameZone == GameZoneKeys.goal_left) {

                spawnLocation = Vector3.zero
                    .WithX(UnityEngine.Random.Range(
                    gameBounds.boundaryTopLeft.transform.position.x, 0))
                        .WithY(50f)
                        .WithZ(UnityEngine.Random.Range(
                    gameBounds.boundaryBottomLeft.transform.position.z,
                    gameBounds.boundaryTopLeft.transform.position.z));
            }
            //}

        }
        else if (data.data_type == GameSpawnType.explicitType) {
            // get random
            spawnLocation = data.position_data.GetVector3();
        }
        else if (data.data_type == GameSpawnType.pointsType) {
            // FIND spawn location
        }
        else if (data.data_type == GameSpawnType.centeredType) {
            spawnLocation = Vector3.zero;
        }
        else {//if (data.data_type == GameSpawnType.randomType) {
            // get random
            spawnLocation = getRandomSpawnLocation().WithY(50f);
        }

        if (spawnLocation == Vector3.zero) {
            spawnLocation = getRandomSpawnLocation().WithY(50f);
        }

        if (prefabObject == null) {
            yield break;
        }

        GameObject spawnObj = GameObjectHelper.CreateGameObject(
                                  prefabObject, spawnLocation, Quaternion.identity,
                                  GameConfigs.usePooledItems) as GameObject;

        if (spawnObj != null && levelActorsContainerObject != null) {
            spawnObj.transform.parent = levelActorsContainerObject.transform;

            // Stamp what this was spawned as before anything else can see it. Pooled items are
            // reused, so this overwrites whatever the previous life left behind rather than
            // assuming a fresh object.
            BaseGamePlayerItem spawnItem =
                spawnObj.GetComponentInChildren<BaseGamePlayerItem>(true);

            if (spawnItem != null) {
                spawnItem.itemCode = data.code;
                spawnItem.itemType = data.type;
            }

            GamePlayerIndicator.AddIndicator(spawnObj, item.code);
        }
    }

    // ---------------------------------------------------------------------
    // GAME OBJECT LEVEL START LOAD

    internal virtual void queueGameObjectTypeData(
        string type, string code, string data_type, string display_type, Vector3 pos, Quaternion rot) {

        GameObjectQueueItem queueItem = new GameObjectQueueItem();
        queueItem.type = type;
        queueItem.code = code;
        queueItem.data_type = data_type;
        queueItem.display_type = display_type;
        queueItem.pos = pos;
        queueItem.rot = rot;

        queueGameObjectTypeData(queueItem);
    }

    internal virtual void checkQueueGameObjectTypeData() {

        if (queueGameObjectItems == null) {
            queueGameObjectItems = new List<GameObjectQueueItem>();
        }
    }

    internal virtual void queueGameObjectTypeData(GameObjectQueueItem queueItem) {

        checkQueueGameObjectTypeData();

        queueGameObjectItems.Add(queueItem);
    }

    internal virtual void clearQueueGameObjectTypeData() {

        checkQueueGameObjectTypeData();

        queueGameObjectItems.Clear();
    }

    internal virtual void processQueueGameObjectTypeData() {

        if (queueGameObjectItems != null) {

            foreach (GameObjectQueueItem queueItem in queueGameObjectItems) {

                if (queueItem.type == BaseDataObjectKeys.character) {

                    loadActor(
                        queueItem.code,
                        queueItem.type,
                        queueItem.data_type,
                        queueItem.display_type,
                        queueItem.pos,
                        queueItem.rot,
                        true);
                }
            }

        }

        clearQueueGameObjectTypeData();
    }

    // ---------------------------------------------------------------------
    // RESETS

    public virtual void resetLevelActors() {
        if (levelActorsContainerObject != null) {
            levelActorsContainerObject.DestroyChildren(GameConfigs.usePooledGamePlayers);
        }

        // The level population just changed wholesale -- drop the cached counts rather than let
        // the throttled item refresh hand the next round the last one's numbers.
        itemsCountTime = -1f;
        characterActorsCountFrame = -1;
    }

    public virtual void resetCurrentGamePlayer() {
        if (currentGamePlayerController != null) {
            currentGamePlayerController.Reset();
        }
    }

    public virtual void reset() {

        resetRuntimeData();

        resetLevel();
    }

    //-------------------------------------------------------------------------

    public static void ResetLevelAssetCacheItems(bool removeCached = false) {
        if (GameController.isInst) {
            GameController.Instance.resetLevelAssetCacheItems(removeCached);
        }
    }

    public virtual void resetLevelAssetCacheItems(bool removeCached = false) {
        resetLevelAssetCacheItems(levelItemsContainerObject, removeCached);
    }

    public virtual void resetLevelAssetCacheItems(GameObject go, bool removeCached = false) {

        if (go == null) {
            return;
        }

        bool cached = resetLevelAssetCacheItem(go, removeCached);

        if (!cached || removeCached) {

            foreach (GameObjectInfinitePartItem partItem in
                go.GetList<GameObjectInfinitePartItem>()) {

                partItem.DestroyItems(removeCached);
            }

            foreach (GameObjectInfinitePart part in
                go.GetList<GameObjectInfinitePart>()) {

                part.DestroyItems(removeCached);
            }

            foreach (GameObjectInfiniteContainer container in
                go.GetList<GameObjectInfiniteContainer>()) {

                container.DestroyItems(removeCached);
            }
        }
    }

    //-------------------------------------------------------------------------

    public static bool ResetLevelAssetCacheItem(GameObject go, bool removeCached = false) {
        if (GameController.isInst) {
            return GameController.Instance.resetLevelAssetCacheItem(go, removeCached);
        }

        return false;
    }

    public virtual bool resetLevelAssetCacheItem(GameObject go, bool removeCached = false) {

        bool cached = false;

        if (go == null) {
            return cached;
        }

        foreach (GameObjectInfiniteAssetCache item in
            go.GetList<GameObjectInfiniteAssetCache>()) {

            if (removeCached) {
                item.gameObject.Remove<GameObjectInfiniteAssetCache>();
            }
            else {
                cached = true;
                item.gameObject.DestroyGameObject();
            }
        }

        if (!cached || removeCached) {

            foreach (GameObjectInfiniteAssetItem item in
                go.GetList<GameObjectInfiniteAssetItem>()) {

                item.gameObject.Remove<GameObjectInfiniteAssetItem>();

                item.gameObject.DestroyGameObject();
            }

            foreach (GameObjectInfiniteAsset item in
                go.GetList<GameObjectInfiniteAsset>()) {

                item.gameObject.Remove<GameObjectInfiniteAsset>();

                item.gameObject.DestroyGameObject();
            }
        }

        return cached;
    }

    //-------------------------------------------------------------------------

    public virtual void resetLevel() {

        stopDirectors();

#if USE_GAME_LIB_GAMES_UI
        GameUIController.HideGameCanvas();
#endif

        GameController.ResetLevelAssetCacheItems(true);

        GameDraggableEditor.ClearLevelItems(levelItemsContainerObject);
        GameDraggableEditor.ResetCurrentGrabbedObject();
        GameDraggableEditor.HideAllEditDialogs();

        ObjectPoolKeyedManager.clearPooled();
    }

    public virtual void resetRuntimeData() {

        resetCurrentGamePlayer();
        resetLevelActors();

        runtimeData = new GameGameRuntimeData();
        runtimeData.ResetTime(defaultLevelTime);
        isGameOver = false;

        // The countdown is a REAL elapsed-time subtraction now, so its stamp belongs to the round
        // that is starting -- a stale one would bill the new round for the gap since the last.
        lastGameTimeCountdown = -1f;
    }

    public virtual void handlePostLoadLevelAssetsGameplayType() {

        handleGametypeReset();

        handleGametypeInit();

        if (isGameplayWorldTypeStationary()) {

            if (containerInfinity != null) {
                //containerInfinity.Reset();
            }
        }
    }

    // ---------------------------------------------------------------------
    // CHARACTER TYPES

    public virtual void loadCharacterTypes() {
        foreach (GameCharacterType type in GameCharacterTypes.Instance.GetAll()) {
            if (!gameCharacterTypes.Contains(type.code)) {
                gameCharacterTypes.Add(type.code);
            }
        }
    }

    public virtual void cycleCharacterTypesNext() {
        currentCharacterTypeIndex++;
        cycleCharacterTypes(currentCharacterTypeIndex);
    }

    public virtual void cycleCharacterTypesPrevious() {
        currentCharacterTypeIndex--;
        cycleCharacterTypes(currentCharacterTypeIndex);
    }

    public virtual void cycleCharacterTypes(int updatedIndex) {

        if (updatedIndex > gameCharacterTypes.Count - 1) {
            currentCharacterTypeIndex = 0;
        }
        else if (updatedIndex < 0) {
            currentCharacterTypeIndex = gameCharacterTypes.Count - 1;
        }
        else {
            currentCharacterTypeIndex = updatedIndex;
        }

        if (currentGamePlayerController != null) {
            currentGamePlayerController.LoadCharacter(gameCharacterTypes[currentCharacterTypeIndex]);
        }
    }


    // ---------------------------------------------------------------------
    // GAME MODES

    public virtual void restartGame() {
        reset();
        prepareGame(GameLevels.Current.code);
    }

    public virtual void startGame(string levelCode) {
        //GameController.Reset();
        changeGameState(GameStateGlobal.GameStarted);
    }

    public virtual void stopGame() {
        processLevelStats();
        stopDirectors();
    }

    public virtual void prepareGame(string levelCode) {

        //GameController.Reset();

        // RELEASE THE GAME-OVER LATCH. checkForGameOver does all its work inside `if (!isGameOver)`,
        // and nothing was clearing the flag: resetRuntimeData() is the only thing that sets it back
        // to false, it is reached only from reset(), and the two calls to reset() on this path
        // (here and in startGame) are both commented out. restartGame() calls it, which is why
        // RESTARTING a level always worked.
        //
        // So the first round to end set isGameOver = true and it stayed true for the life of the
        // process: the SECOND level played through to its end and then simply never asked for
        // results -- no game over, no panel, the worlds backer left on screen. Exactly one line is
        // needed here; calling the full reset() would also tear down the level actors and swap the
        // runtime data, which is what the commented-out call was presumably avoiding.
        isGameOver = false;

        Debug.Log("prepareGame:" + " levelCode:" + levelCode);

        // Free the level being left BEFORE the next one's assets land, so the two never
        // have to be resident at once. This is a loading screen -- a long frame here is
        // invisible, and it is the cheapest memory the game will ever get. Forced,
        // because a level load is worth a collection every single time and cannot be
        // spammed the way a menu transition can.

        MemoryUtil.CollectAtSafePoint("level-prepare-" + levelCode, true);

        loadLevelAssets(levelCode);

#if USE_GAME_LIB_GAMES_UI
        GameHUD.Instance.SetLevelInit(GameLevels.Current);

        GameHUD.Instance.AnimateIn();
#endif
        //return;

        changeGameState(GameStateGlobal.GamePrepare);
    }

    public virtual void gameContentDisplay(string contentDisplayCodeTo) {
        contentDisplayCode = contentDisplayCodeTo;
        changeGameState(GameStateGlobal.GameContentDisplay);
    }

    // Pause and resume only mean something inside a round that is still going. Resume ends in
    // gameRunningStateRun(), which sets GameStarted unconditionally, so a pause tapped in the
    // game-over -> Results window (the HUD button is still live there), or a ResumeGame() from a
    // dialog closed at Results or the menu (community close, RPG health/energy), put a "running"
    // state on top of the Results UI: GameStarted + uiVisible, isGameRunning false, HUD inactive,
    // and nothing left to advance it. Seen by the UI toolkit track twice, iter 26.
    public virtual bool isRoundPausable {
        get {
            if (isGameOver) {
                return false;
            }

            return gameState != GameStateGlobal.GameNotStarted
                && gameState != GameStateGlobal.GameResults
                && gameState != GameStateGlobal.GameQuit;
        }
    }

    public virtual void pauseGame() {
        if (!isRoundPausable) {
            return;
        }

        changeGameState(GameStateGlobal.GamePause);
    }

    public virtual void resumeGame() {
        if (!isRoundPausable) {
            return;
        }

        changeGameState(GameStateGlobal.GameResume);
    }

    public virtual void quitGame() {
        reset();
        changeGameState(GameStateGlobal.GameQuit);
    }

    public virtual void resultsGameDelayed() {
        Invoke("resultsGame", .5f);
    }

    public virtual void resultsGame() {
        changeGameState(GameStateGlobal.GameResults);
    }

    public virtual void togglePauseGame() {
        if (gameState == GameStateGlobal.GamePause) {
            resumeGame();
        }
        else {
            pauseGame();
        }
    }

    // -------------------------------------------------------
    // DIRECTORS

    public virtual void runDirectorsDelayed(float delay) {
        StartCoroutine(runDirectorsDelayedCo(delay));
    }

    IEnumerator runDirectorsDelayedCo(float delay) {
        yield return new WaitForSeconds(delay);
        runDirectors();

        //getCurrentPlayerController.GamePlayerModelHolderEaseIn();
        //getCurrentPlayerController.PlayerEffectWarpFadeOut();
    }

    public virtual void runDirectors() {
        updateDirectors(true);
    }

    public virtual void stopDirectors() {
        updateDirectors(false);
    }

    readonly List<GameDataDirector> directorsMergedBase = new List<GameDataDirector>();

    public virtual void updateDirectors(bool run) {

        bool runAI = run;
        bool runItem = run;

        if (run) {

            List<GameDataDirector> directorsLevels = GameLevels.Current.data.directors;
            List<GameDataDirector> directorsWorld = GameWorlds.Current.data.directors;

            // Merged into a scratch list: this used to AddRange the level's directors into the
            // WORLD's own data list, which grew every round and let a level inherit the previous
            // level's entries. The "only when the world has directors" rule is kept as it was.
            List<GameDataDirector> directors = directorsMergedBase;
            directors.Clear();

            if (directorsWorld != null) {
                directors.AddRange(directorsWorld);
            }

            if (directorsLevels != null && directors.Count > 0) {
                directors.AddRange(directorsLevels);
            }

            if (directors != null) {
                foreach (GameDataDirector director in directors) {
                    if (director.code == GameDataDirectorType.enemy
                       || director.code == GameDataDirectorType.sidekick) {
                        runAI = director.run;
                        GameAIController.UpdateDirector(director);
                    }
                    else if (director.code == GameDataDirectorType.item
                            || director.code == GameDataDirectorType.weapon) {
                        runItem = director.run;
                        GameItemController.UpdateDirector(director);
                    }
                }
            }
        }

        updateDirectorAI(runAI);
        updateDirectorItem(runItem);
    }

    public virtual void updateDirectorAI(bool run) {
        GameAIController.Run(run);
    }

    public virtual void updateDirectorItem(bool run) {
        GameItemController.Run(run);
    }

    // -------------------------------------------------------
    // GAME STATES / HANDLERS

    public virtual void gameSetTimeScale(float timeScale) {
        Time.timeScale = timeScale;
    }

    // STOPPED

    public virtual void gameRunningStateStopped() {
        gameRunningStateStopped(1f);
    }

    public virtual void gameRunningStateStopped(float timeScale) {
        gameRunningStateToken++;   // supersedes any pending delayed pause
        gameSetTimeScale(timeScale);
        gameRunningState = GameRunningState.STOPPED;
        lastGameState = gameState;
        gameState = GameStateGlobal.GameNotStarted;
    }

    // PAUSED

    // The 1s delay is DELIBERATE: it covers the pause menu's show choreography
    // (durationDelayShow .5 + durationShow .45 == .95s) so the menu is already on screen when the
    // freeze lands. Freezing immediately was tried and reverted (2026-07-23) — UIPanelPause now
    // animates on the UNSCALED clock, so the menu does still slide in at Time.timeScale == 0, but
    // the player was left staring at a frozen game with NO menu for that ~1s. The unscaled clock
    // stays: it makes the entrance robust if the freeze ever lands mid-animation.
    public virtual void gameRunningStatePause() {
        gameRunningStatePauseDelayed(1);
    }

    // Bumped every time the running state is (re)decided. A delayed pause captures the value it
    // was scheduled with, so it can tell whether something SUPERSEDED it (resume/quit/restart, or
    // another pause) during the delay window. Deliberately NOT a gameState comparison: the pause
    // flow does not guarantee gameState == GamePause for the whole window, and an over-strict
    // check silently swallowed the freeze entirely (menu opened, game never paused, 2026-07-23).
    private int gameRunningStateToken = 0;

    public virtual void gameRunningStatePauseDelayed(float delay) {
        StartCoroutine(gameRunningStatePauseDelayedCo(delay));
    }

    IEnumerator gameRunningStatePauseDelayedCo(float delay) {

        int token = ++gameRunningStateToken;

        yield return new WaitForSeconds(delay);

        // The game can be RESUMED (or quit) inside the delay window, and nothing cancels this
        // coroutine — without this guard it lands timeScale=0 on an already-resumed game: gameplay
        // frozen with no pause menu, and the pause button now reads as "resume".
        // (Surfaced as pause lag/hang/"takes lots of clicks", 2026-07-21.)
        if (token != gameRunningStateToken) {
            yield break;
        }

        gameRunningStatePause(0f);
    }

    public virtual void gameRunningStatePause(float timeScale) {
        gameSetTimeScale(timeScale);
        gameRunningState = GameRunningState.PAUSED;
        lastGameState = gameState;
        gameState = GameStateGlobal.GamePause;
    }

    // RUN

    public virtual void gameRunningStateRun() {
        gameRunningStateRun(1f);
    }

    public virtual void gameRunningStateRun(float timeScale) {
        gameRunningStateToken++;   // supersedes any pending delayed pause (this is the resume path)
        gameSetTimeScale(timeScale);
        gameRunningState = GameRunningState.RUNNING;
        lastGameState = gameState;
        gameState = GameStateGlobal.GameStarted;
    }

    // CONTENT

    public virtual void gameRunningStateContent() {
        gameRunningStateContent(1f);
    }

    public virtual void gameRunningStateContent(float timeScale) {
        gameRunningStateToken++;   // supersedes any pending delayed pause
        gameRunningState = GameRunningState.PAUSED;
        lastGameState = gameState;
        gameState = GameStateGlobal.GameContentDisplay;
        gameSetTimeScale(timeScale);
    }

    // OVERLAY

    public virtual void gameRunningStateOverlay() {
        gameRunningStateOverlay(1f);
    }

    public virtual void gameRunningStateOverlay(float timeScale) {
        gameRunningStateToken++;   // supersedes any pending delayed pause
        gameRunningState = GameRunningState.PAUSED;
        lastGameState = gameState;
        gameState = GameStateGlobal.GameOverlay;
        gameSetTimeScale(timeScale);
    }

    // EVENTS ON

    public virtual void onGameOverlay() {
        handleOverlay();
    }

    //

    public virtual void handleOverlay() {
        // handled externally
    }

    public virtual void onGameContentDisplay() {
        // Show runtime content display data
        //GameRunningStatePause();

        if (contentDisplayCode == GameContentDisplayTypes.gamePlayerOutOfBounds) {

            gamePlayerOutOfBoundsDelayed(3f);

#if USE_GAME_LIB_GAMES_UI
            UIPanelDialogBackground.ShowDefault();
            UIPanelDialogDisplay.SetTitle("OUT OF BOUNDS");
            //UIPanelDialogDisplay.SetDescription("RUN, BUT STAY IN BOUNDS...");
            UIPanelDialogDisplay.ShowDefault();
#endif
        }
        else if (contentDisplayCode == GameContentDisplayTypes.gameEnergy) {
#if USE_GAME_LIB_GAMES_UI
            UIPanelDialogBackground.ShowDefault();
#endif
            handleContentDialogEnergy();
        }
        else if (contentDisplayCode == GameContentDisplayTypes.gameHealth) {
#if USE_GAME_LIB_GAMES_UI
            UIPanelDialogBackground.ShowDefault();
#endif
            handleContentDialogHealth();
        }
        else if (contentDisplayCode == GameContentDisplayTypes.gameXP) {
#if USE_GAME_LIB_GAMES_UI
            UIPanelDialogBackground.ShowDefault();
#endif
            handleContentDialogXP();
        }
        else {

#if USE_GAME_LIB_GAMES_UI
            //AppContentStates.Instance.isAppContentStateGameTrainingChoiceQuiz
            UIPanelDialogBackground.HideAll();
#endif
        }

        //GameRunningStateRun();
    }

    public virtual void handleContentTutorial() {

        if (contentDisplayCode == GameContentDisplayTypes.gameTutorial) {
            //UIPanelDialogBackground.ShowDefault();
        }
    }

    public virtual void handleContentTips() {

        if (contentDisplayCode == GameContentDisplayTypes.gameTips) {
            //UIPanelDialogBackground.ShowDefault();
        }
    }

    public virtual void handleContentOverview() {

        if (contentDisplayCode == GameContentDisplayTypes.gameModeContentOverview) {

            // onGamePrepare asks for the overview in the same call that starts the level, so the
            // READY dialog opened under the loader + tips and both were on screen (owner,
            // 2026-10-31: "the loader with tips loads; when the prepare is ready, the player hits
            // PLAY, and only then should the READY dialog ease in. No overlap"). While the level
            // is initializing, initLevelFinishCo shows READY after PLAY instead. The HUD's
            // M.A.N. 9000 re-show runs over a live round, where levelInitializing is false.
            if (levelInitializing) {
                return;
            }

#if USE_GAME_LIB_GAMES_UI
            UIPanelOverviewMode.ShowDefault();
#endif
        }
    }

    public virtual void handleContentDialogEnergy() {
#if USE_GAME_LIB_GAMES_UI
        //UIPanelDialogRPGHealth.HideAll();
        //UIPanelDialogRPGXP.HideAll();
        UIPanelDialogRPGEnergy.ShowDefault();
#endif
    }

    public virtual void handleContentDialogHealth() {
#if USE_GAME_LIB_GAMES_UI
        //UIPanelDialogRPGEnergy.HideAll();
        //UIPanelDialogRPGXP.HideAll();
        UIPanelDialogRPGHealth.ShowDefault();
#endif
    }

    public virtual void handleContentDialogXP() {
#if USE_GAME_LIB_GAMES_UI
        //UIPanelDialogRPGEnergy.HideAll();
        //UIPanelDialogRPGHealth.HideAll();
        UIPanelDialogRPGXP.ShowDefault();
#endif
    }

    public virtual void onGameContentDisplayPause() {
        GameDraggableEditor.HideAllEditDialogs();
        //UIPanelDialogBackground.ShowDefault();
        gameRunningStatePause();
    }

    public virtual void onGameContentDisplayResume() {
        GameDraggableEditor.HideAllEditDialogs();

#if USE_GAME_LIB_GAMES_UI
        UIPanelDialogBackground.HideAll();
#endif
        gameRunningStateRun();
    }

    public virtual void onGameOverlayPause() {
        GameDraggableEditor.HideAllEditDialogs();
        //UIPanelDialogBackground.ShowDefault();
        gameRunningStatePause();
    }

    public virtual void onGameOverlayResume() {
        GameDraggableEditor.HideAllEditDialogs();
        //UIPanelDialogBackground.HideAll();
        gameRunningStateRun();
    }

    public virtual void onGamePrepare(bool startGame) {

        //LogUtil.Log("GAME START FLOW: STEP #7: onGamePrepare: startGame:" + startGame);

        //GameController.ResetRuntimeData();

        //GameUIController.HideUI(true);

#if USE_GAME_LIB_GAMES_UI
        GameUIController.HideHUD();
#endif
        if (allowedEditing) {
            GameDraggableEditor.ShowUIPanelEditButton();
        }

        if (startGame) {
            GameController.StartGame(GameLevels.Current.code);
        }
    }

    public virtual void onGameStarted() {

        //LogUtil.Log("GAME START FLOW: STEP #8: onGameStarted");

        startLevelStats();

        handleGameStart();

#if USE_GAME_LIB_GAMES_UI
        GameUIController.HideUI(true);
        GameUIController.ShowHUD();
#endif

        if (allowedEditing) {
            GameDraggableEditor.ShowUIPanelEditButton();
        }

        gameRunningStateRun();

#if USE_GAME_LIB_GAMES_UI
        GameUIController.ShowGameCanvas();
#endif

        AnalyticsNetworks.LogEventLevelStart();

        // the round spawns from the bot level it started with (content gating, iter 35)
        GameContentGate.BeginRound();

        runDirectorsDelayed(runDirectorsDelay);

        processQueues();
    }

    public virtual void processQueues() {

        StartCoroutine(processQueuesCo());
    }

    IEnumerator processQueuesCo() {
        yield return new WaitForSeconds(2);

        processQueueGameObjectTypeData();
    }

    public virtual void onGameQuit() {

        // Cleanup

#if USE_GAME_LIB_GAMES_UI
        GameUIController.HideHUD();
#endif

        GameDraggableEditor.HideAllEditDialogs();
        GameDraggableEditor.HideAllUIEditPanels();

        AnalyticsNetworks.LogEventLevelQuit();

        Messenger<string>.Broadcast(GameMessages.gameLevelQuit, GameLevels.Current.code);

#if USE_GAME_LIB_GAMES_UI
        // Back
        GameUIController.ShowUI();
#endif

        //ChangeGameState(GameStateGlobal.GameResults);

        quitGameRunning();
    }

    public virtual void quitGameRunning() {
        releaseLevelInitializing();
        reset();
        stopDirectors();
        gameRunningStateStopped();
        Time.timeScale = 1f;
    }

    public virtual void onGamePause() {

        Messenger<string>.Broadcast(GameMessages.gameLevelPause, GameLevels.Current.code);

#if USE_GAME_LIB_GAMES_UI
        // Show pause, resume, quit menu
        GameUIController.ShowUIPanelPause();
#endif

        //UIPanelDialogBackground.ShowDefault();
        gameRunningStatePause();
    }

    public virtual void onGameResume() {

        GameDraggableEditor.HideAllEditDialogs();

#if USE_GAME_LIB_GAMES_UI
        GameUIController.ShowHUD();
        GameUIController.HideUIPanelPause();
        UIPanelDialogBackground.HideAll();
#endif

        gameRunningStateRun();

        Messenger<string>.Broadcast(GameMessages.gameLevelResume, GameLevels.Current.code);
    }

    public virtual void onGameNotStarted() {
        //
    }

    public virtual void onGameResults() {

        // A round that reached Results has finished loading. Results' Back is plain UI navigation
        // (NavigateBack) and never passes onGameQuit, so this is the last point a stuck flag can
        // be caught before the menu's next PLAY -- or Results' own continue -- hits the gate.
        releaseLevelInitializing();

#if USE_GAME_LIB_GAMES_UI
        GameUIPanelOverlays.Instance.ShowOverlayWhiteStatic();
#endif

        stopGame();

        // TODO log actions/scores

        //Dictionary<string, object> data = new Dictionary<string, object>();
        //data.

        AnalyticsNetworks.LogEventLevelResults();
    }

    public virtual void changeGameState(GameStateGlobal gameStateTo) {
        lastGameState = gameState;
        gameState = gameStateTo;

        // Memory reclamation is driven from the one place that already knows whether a
        // frame spike would be felt. While the round is live MemoryUtil only slices
        // incrementally; a full collect and an asset unload wait for a transition, where
        // a long frame is already hidden behind a screen change.

        bool memoryBusy = gameState == GameStateGlobal.GameStarted
            || gameState == GameStateGlobal.GameResume;

        MemoryUtil.SetBusy(memoryBusy);

        // GamePrepare is deliberately absent -- prepareGame() already collects, and it
        // does it BEFORE loading rather than after.

        if (gameState == GameStateGlobal.GameResults
            || gameState == GameStateGlobal.GameQuit) {

            MemoryUtil.CollectAtSafePoint("game-state-" + gameStateTo);
        }

        Messenger<GameStateGlobal>.Broadcast(GameMessages.gameActionState, gameState);

        if (gameState == GameStateGlobal.GameStarted) {
            onGameStarted();
        }
        else if (gameState == GameStateGlobal.GamePause) {
            onGamePause();
        }
        else if (gameState == GameStateGlobal.GameResume) {
            onGameResume();
        }
        else if (gameState == GameStateGlobal.GameQuit) {
            onGameQuit();
        }
        else if (gameState == GameStateGlobal.GameNotStarted) {
            onGameNotStarted();
        }
        else if (gameState == GameStateGlobal.GameResults) {
            onGameResults();
        }
        else if (gameState == GameStateGlobal.GameContentDisplay) {
            onGameContentDisplay();
        }
        else if (gameState == GameStateGlobal.GameOverlay) {
            onGameOverlay();
        }
        else if (gameState == GameStateGlobal.GamePrepare) {
            onGamePrepare(true);
        }
    }

    public bool isGameRunning {
        get {
            if (gameState == GameStateGlobal.GameStarted) {
                return true;
            }
            return false;
        }
    }

    public bool isGamePaused {
        get {
            if (gameState == GameStateGlobal.GamePause) {
                return true;
            }
            return false;
        }
    }

    public bool isGameContentDisplay {
        get {
            if (gameState == GameStateGlobal.GameContentDisplay) {
                return true;
            }
            return false;
        }
    }

    // -------------------------------------------------------

    // GAME CAMERA

    public virtual void initCameras() {

        if (camerasAlwaysOn == null) {
            camerasAlwaysOn = new List<Camera>();

            if (cameraContainersAlwaysOn != null) {
                foreach (Camera cam
                         in cameraContainersAlwaysOn.GetComponentsInChildren<Camera>()) {
                    if (!camerasAlwaysOn.Contains(cam)) {
                        camerasAlwaysOn.Add(cam);
                    }
                }
            }
        }

        if (camerasGame == null) {
            camerasGame = new List<Camera>();
            if (camerasContainerGame != null) {
                foreach (Camera cam
                         in camerasContainerGame.GetComponentsInChildren<Camera>()) {
                    if (!camerasGame.Contains(cam)) {
                        camerasGame.Add(cam);
                    }
                }
            }
        }

        if (camerasUI == null) {
            camerasUI = new List<Camera>();
            if (cameraContainersUI != null) {
                foreach (Camera cam
                         in cameraContainersUI.GetComponentsInChildren<Camera>()) {
                    if (!camerasUI.Contains(cam)) {
                        camerasUI.Add(cam);
                    }
                }
            }
        }

        if (camerasBackground == null) {
            camerasBackground = new List<Camera>();
            if (cameraContainersBackground != null) {
                foreach (Camera cam
                         in cameraContainersBackground.GetComponentsInChildren<Camera>()) {
                    if (!camerasBackground.Contains(cam)) {
                        camerasBackground.Add(cam);
                    }
                }
            }
        }

#if ENABLE_FEATURE_AR

        if (camerasAR == null) {
            camerasAR = new List<Camera>();
            if (cameraContainersAR != null) {
                foreach (Camera cam
                         in cameraContainersAR.GetComponentsInChildren<Camera>()) {
                    if (!camerasAR.Contains(cam)) {
                        camerasAR.Add(cam);
                    }
                }
            }
        }
#endif
    }

    public virtual void showCameras(List<Camera> cams, bool includeParent = false) {
        StartCoroutine(showCamerasCo(cams, includeParent));
    }

    public virtual void hideCameras(List<Camera> cams, bool includeParent = false) {
        StartCoroutine(hideCamerasCo(cams, includeParent));
    }

    public virtual IEnumerator showCamerasCo(List<Camera> cams, bool includeParent = false) {

        foreach (Camera cam in cams) {
            if (cam != null) {
                if (cam.gameObject != null) {

                    if (includeParent) {
                        if (cam.transform.parent != null) {
                            cam.transform.parent.gameObject.Show();
                        }
                    }

                    cam.gameObject.Show();

                    TweenUtil.FadeToObject(cam.gameObject, 1f, .5f, .5f);
                }
            }
        }
        yield return new WaitForSeconds(2f);
    }

    public virtual IEnumerator hideCamerasCo(List<Camera> cams, bool includeParent = false) {
        foreach (Camera cam in cams) {
            if (cam != null) {
                if (cam.gameObject != null) {
                    TweenUtil.FadeToObject(cam.gameObject, 0f, .5f, .5f);
                }
            }
        }

        yield return new WaitForSeconds(1f);

        foreach (Camera cam in cams) {
            if (cam != null) {
                if (cam.gameObject != null) {

                    cam.gameObject.Hide();

                    if (includeParent) {
                        if (cam.transform.parent != null) {
                            cam.transform.parent.gameObject.Hide();
                        }
                    }
                }
            }
        }
    }

    public virtual void handleCamerasInGame() {
        showCameras(camerasGame);
        hideCameras(camerasUI);
        hideCameras(camerasBackground);
#if ENABLE_FEATURE_AR
        hideCameras(camerasAR, true);
#endif
    }

    public virtual void handleCamerasInUI() {
        hideCameras(camerasGame);
        showCameras(camerasUI);
        showCameras(camerasBackground);
#if ENABLE_FEATURE_AR
        hideCameras(camerasAR, true);
#endif
    }

    public virtual void handleCamerasInAR() {
        hideCameras(camerasGame);
        showCameras(camerasUI);
        hideCameras(camerasBackground);
#if ENABLE_FEATURE_AR
        showCameras(camerasAR, true);
#endif
    }

    public virtual void changeGameCameraMode(GameCameraView cameraViewTo) {
        if (cameraViewTo == cameraView) {
            return;
        }
        else {
            cameraView = cameraViewTo;
        }

        LogUtil.Log("ChangeGameCameraMode:cameraViewTo: " + cameraViewTo);

        if (cameraGame != null
           && cameraGameGround != null) {

            if (cameraView == GameCameraView.ViewSide) {

                Vector3 positionTo = Vector3.zero;
                Vector3 rotationTo = Vector3.zero.WithX(30);

                changeGameCameraProperties(
                    cameraGame.gameObject, positionTo, rotationTo, 2f);

                changeGameCameraProperties(
                    cameraGameGround.gameObject, positionTo, rotationTo, 2f);
            }
            else if (cameraView == GameCameraView.ViewSideTop) {

                Vector3 positionTo = Vector3.zero;
                Vector3 rotationTo = Vector3.zero.WithX(80);

                changeGameCameraProperties(
                    cameraGame.gameObject, positionTo, rotationTo, 2f);

                changeGameCameraProperties(
                    cameraGameGround.gameObject, positionTo, rotationTo, 2f);
            }
            else if (cameraView == GameCameraView.ViewBackTilt) {

                Vector3 positionTo = Vector3.zero;
                Vector3 rotationTo = Vector3.zero.WithX(45).WithY(90);

                changeGameCameraProperties(
                    cameraGame.gameObject, positionTo, rotationTo, 2f);

                changeGameCameraProperties(
                    cameraGameGround.gameObject, positionTo, rotationTo, 2f);
            }
            else if (cameraView == GameCameraView.ViewBackTop) {

                Vector3 positionTo = Vector3.zero;
                Vector3 rotationTo = Vector3.zero.WithX(80).WithY(90);

                changeGameCameraProperties(
                    cameraGame.gameObject, positionTo, rotationTo, 2f);

                changeGameCameraProperties(
                    cameraGameGround.gameObject, positionTo, rotationTo, 2f);
            }
        }
    }

    public virtual void changeGameCameraProperties(
        GameObject cameraObject, Vector3 positionTo, Vector3 rotationTo, float timeDelay) {
        //cameraObject.transform.rotation = Quaternion.Euler(rotationTo);
        //iTween.RotateTo(cameraObject, rotationTo, timeDelay);

        TweenUtil.RotateToObject(cameraObject, rotationTo, .5f, timeDelay);

        //UITweenerUtil.RotateTo(cameraObject, UITweener.Method.Linear, UITweener.Style.Once, .5f, timeDelay, rotationTo);
    }

    public virtual void cycleGameCameraMode() {

        LogUtil.Log("CycleGameCameraMode: " + cameraView);

        if (cameraView == GameCameraView.ViewSide) {
            changeGameCameraMode(GameCameraView.ViewSideTop);
        }
        else if (cameraView == GameCameraView.ViewSideTop) {
            changeGameCameraMode(GameCameraView.ViewBackTilt);
        }
        else if (cameraView == GameCameraView.ViewBackTilt) {
            changeGameCameraMode(GameCameraView.ViewBackTop);
        }
        else if (cameraView == GameCameraView.ViewBackTop) {
            changeGameCameraMode(GameCameraView.ViewSide);
        }
    }

    // -------------------------------------------------------

    // GAME PLAYER BOUNDS

    public virtual void gamePlayerOutOfBounds() {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (AppModes.Instance.isAppModeGameTraining) {
            return;
        }

        GameAudioController.PlaySoundPlayerOutOfBounds();

        gameContentDisplay(GameContentDisplayTypes.gamePlayerOutOfBounds);
    }

    public virtual void gamePlayerOutOfBoundsDelayed(float delay) {
        StartCoroutine(gamePlayerOutOfBoundsDelayedCo(delay));
    }

    IEnumerator gamePlayerOutOfBoundsDelayedCo(float delay) {

        yield return new WaitForSeconds(delay);

        //LogUtil.Log("GamePlayerOutOfBoundsDelayed:");

        runtimeData.outOfBounds = true;

        //LogUtil.Log("GamePlayerOutOfBoundsDelayed:runtimeData.outOfBounds:" + runtimeData.outOfBounds);

        lastGameState = gameState;
        gameState = GameStateGlobal.GameStarted;

        //LogUtil.Log("GamePlayerOutOfBoundsDelayed:gameState:" + gameState);

        checkForGameOver();
    }

    // -------------------------------------------------------

    // GAME PLAYER GOAL ZONE

    public virtual void goalZoneChange() {
        if (currentGameZone == GameZoneKeys.goal_left) {
            goalZoneChange(GameZoneKeys.goal_right);
        }
        else if (currentGameZone == GameZoneKeys.goal_right) {
            goalZoneChange(GameZoneKeys.goal_left);
        }
    }

    public virtual void goalZoneChange(string zone) {
        //if(currentGameZone == goalZone) {
        //    return;
        //}

        if (zone == GameZoneKeys.goal_left) {
            currentGameZone = zone;
        }
        else if (zone == GameZoneKeys.goal_right) {
            currentGameZone = zone;
        }

        handleGoalZoneChange();
    }

    // -------------------------------------------------------

    // HANDLE GOAL ZONE CHANGE

    public virtual void handleGoalZoneChange() {
        if (currentGameZone == GameZoneKeys.goal_left) {
            // move goal markers
        }
        else if (currentGameZone == GameZoneKeys.goal_right) {
            // move goal markers
        }
    }
    // -------------------------------------------------------

    // GAME PLAYER GOAL ZONE COUNTDOWN

    public virtual void gamePlayerGoalZoneCountdown(GameObject goalObject) {

    }

    // -------------------------------------------------------

    // GAME PLAYER GOAL ZONE

    public virtual void gamePlayerGoalZone(GameObject goalObject) {

    }

    public virtual void gamePlayerGoalZoneDelayed(GameObject goalObject, float delay) {
        StartCoroutine(gamePlayerGoalZoneDelayedCo(goalObject, delay));
    }

    IEnumerator gamePlayerGoalZoneDelayedCo(GameObject goalObject, float delay) {

        yield return new WaitForSeconds(delay);

        //LogUtil.Log("gamePlayerGoalZoneDelayedCo:");

        goalZoneChange();
    }

    // GAME RUNTIME DATA

    public virtual void gameRuntimeTimeExtend(double extendAmount) {
        if (runtimeData != null) {
            runtimeData.AppendTime(extendAmount);
        }
    }

    // -------------------------------------------------------

    // STATS HANDLING

    public virtual void processLevelStats() {
        StartCoroutine(processLevelStatsCo());
    }

    // The round's win or loss total. A game with another idea of a win (a race place) overrides it.
    public virtual void processLevelWinLoss() {

        if (runtimeData.localPlayerWin) {
            GamePlayerProgress.Instance.SetStatTotal(GameStatCodes.wins, 1f);
        }
        else {
            GamePlayerProgress.Instance.SetStatTotal(GameStatCodes.losses, 1f);
        }
    }

    IEnumerator processLevelStatsCo() {

        // END OF LEVEL PROCESSING WHILE SETTING UP RESULTS

        yield return new WaitForSeconds(.5f);

        // TOTAL SCORES

        GamePlayerProgress.SetStatScore(currentGamePlayerController.runtimeData.score);
        GamePlayerProgress.SetStatXP(currentGamePlayerController.runtimeData.totalXPValue);

        yield return new WaitForEndOfFrame();

        // HIGH SCORES

        GamePlayerProgress.SetStatHighScore(currentGamePlayerController.runtimeData.score);
        GamePlayerProgress.SetStatHighScores(currentGamePlayerController.runtimeData.scores);
        GamePlayerProgress.SetStatHighXP(currentGamePlayerController.runtimeData.totalXPValue);

        yield return new WaitForEndOfFrame();

        // WINS / LOSSES

        processLevelWinLoss();

        // HANDLE RPG

        GameProfileRPGs.Current.AddCurrency(currentGamePlayerController.runtimeData.coins);

        // TODO by skill/RPG

        GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressXP(
            currentGamePlayerController.runtimeData.totalXPValue);

        GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressEnergyAndHealth(
            -UnityEngine.Random.Range(.01f, .05f),
            -UnityEngine.Random.Range(.01f, .05f));

#if USE_GAME_LIB_GAMES_UI
        GameUIPanelResults.Instance.UpdateDisplay(currentGamePlayerController.runtimeData, 0f);
#endif

        yield return new WaitForEndOfFrame();

        // STOP ALL STAT COUNTS / TIMERS

        endLevelStats();

        yield return new WaitForEndOfFrame();

        GamePlayerProgress.Instance.ProcessProgressRuntimeAchievements();

        yield return new WaitForEndOfFrame();

        // PROCESS GAME TYPE SPECIFIC STATS MODE DATA
        // COLLECTION

        processProgressCollections(
            runtimeData, currentGamePlayerController.runtimeData);

        // The collections step credits currency AFTER the last save above (the one inside
        // ProcessProgressRuntimeAchievements), and SyncProfile below writes nothing unless cloud
        // sync is on -- so without this the round's coins reached disk only at the NEXT save, and
        // an app kill on Results lost them. save() skips unchanged blobs, so this writes the rpg
        // file and little else.
        GameState.SaveProfile();

        yield return new WaitForEndOfFrame();

        if (!isAdvancing) {
            advanceToResults();
        }

        GameState.SyncProfile();

        yield return new WaitForEndOfFrame();

        GamePlayerProgress.Instance.ProcessProgressLeaderboards();

        // Do NOT put a GC.Collect() back here. advanceToResults() above lands on
        // GameStateGlobal.GameResults, and changeGameState hands that to
        // MemoryUtil.CollectAtSafePoint -- which collects AND unloads, off the
        // gameplay frame and coalesced against everything else that asked.
    }

    //public static void ProcessProgressCollections(
    //    GameGameRuntimeData runtimeData, GamePlayerRuntimeData playerRuntimeData) {
    //    processProgressCollections(runtimeData, playerRuntimeData);
    //}

    public virtual void processProgressCollections(
        GameGameRuntimeData gameRuntimeData, GamePlayerRuntimeData playerRuntimeData) {
        // PROCESS GAME TYPE SPECIFIC STATS MODE DATA
        // COLLECTION

        if (AppModes.Instance.isAppModeGameArcade
           || AppModes.Instance.isAppModeGameChallenge
           || AppModes.Instance.isAppModeGameMission) {

#if USE_GAME_LIB_GAMES
            double collectScore = AppContentCollects.Current.ScoreCompleted(
                                      BaseDataObjectKeys.mission, gameRuntimeData, playerRuntimeData);

            // CHECK ON ADDING BY ALREADY COMPLETED...
            GameProfileRPGs.Current.AddCurrency(collectScore);
#endif
        }

#if USE_GAME_LIB_GAMES
        // a tutorial round, won or lost, marks its tutorial done (saved by the caller)
        GameTutorials.RecordRound();
#endif
    }

    public virtual void advanceToResults() {
        isAdvancing = true;
        Invoke("advanceToResultsDelayed", .5f);
    }

    public virtual void advanceToResultsDelayed() {

#if USE_GAME_LIB_GAMES_UI
        GameUIController.ShowUIPanelDialogResults();
#endif
        //GameAudio.StartGameLoop(4);
        isAdvancing = false;
        gameRunningStateStopped();

        broadcastResultsDelayed();
    }

    public virtual void broadcastResultsDelayed(float delay) {
        Invoke("broadcastResultsDelayed", .5f);
    }

    public virtual void broadcastResultsDelayed() {
        Messenger<string>.Broadcast(GameMessages.gameLevelEnd, GameLevels.Current.code);
    }

    //public virtual void ProcessStatShot() {
    //    GamePlayerProgress.Instance.SetStatTotal(GameStatCodes.shots, 1f);
    //}

    //public virtual void ProcessStatDestroy() {
    //    GamePlayerProgress.Instance.SetStatTotal(GameStatCodes.destroyed, 1f);
    //}

    public virtual void startLevelStats() {
        GamePlayerProgress.Instance.ProcessProgressPack("default");
        GamePlayerProgress.Instance.ProcessProgressAction(GameLevels.Current.code);
        GamePlayerProgress.Instance.ProcessProgressAction(AppModes.Current.code);
    }

    public virtual void endLevelStats() {
        GamePlayerProgress.Instance.EndProcessProgressPack("default");
        GamePlayerProgress.Instance.EndProcessProgressAction(GameLevels.Current.code);
        GamePlayerProgress.Instance.EndProcessProgressAction(AppModes.Current.code);
    }


    // -------------------------------------------------------

    // GAME SCORE/CHECK GAME OVER


    // Charge the round clock the time that has actually elapsed since the previous tick.
    //
    // checkForGameOver runs behind the IsTimerPerf(gameUpdateAll) gate, which passes about 30
    // times a second while frames run far faster, so Time.deltaTime -- the delta of the single
    // frame the tick landed on -- throws away the time of every frame the gate skipped. That made
    // a "90 second" round run for minutes, by a factor that moved with framerate.
    //
    // A subclass that overrides checkForGameOver must call THIS, not SubtractTime(Time.deltaTime):
    // the app's own override did the latter and silently kept the bug (measured 0.25x real time).
    public virtual void SubtractRoundTimeElapsed() {

        float gameTimeNow = Time.time;
        float gameTimeDelta = gameTimeNow - lastGameTimeCountdown;

        if (lastGameTimeCountdown < 0f
           || gameTimeDelta < 0f
           || gameTimeDelta > gameTimeCountdownGapLimit) {
            // First tick of this round, or the countdown was not running in between (level load,
            // results, menu). Charge a single frame and re-stamp.
            gameTimeDelta = Time.deltaTime;
        }

        lastGameTimeCountdown = gameTimeNow;

        runtimeData.SubtractTime(gameTimeDelta);
    }

    public virtual void checkForGameOver() {

        //LogUtil.Log("CheckForGameOver:isGameOver:" + isGameOver);
        //LogUtil.Log("CheckForGameOver:isGameRunning:" + isGameRunning);

        if (isGameRunning) {

            // Check player health/status
            // Go to results if health gone

            // if time expired on current round advance to next.

            //LogUtil.Log("runtimeData:" + runtimeData.currentLevelTime);

            // Check for out of ammo
            // Check if user destroyed or completed mission
            // destroyed all destructable objects
            //if(runtimeData.ammo == 0
            //  || IsLevelDestructableItemsComplete()) {

            // TODO HANDLE MODES

            if (!isGameOver) {

                bool gameOverMode = false;

                if (AppModes.Instance.isAppModeGameArcade) {
                    if ((currentGamePlayerController.runtimeData.health <= 0f
                       || runtimeData.timeExpired)
                       // TODO move to config/controller type
                       && !isGameplayTypeRunner()) {
                        gameOverMode = true;
                    }
                }
                else if (AppModes.Instance.isAppModeGameChallenge) {
                    if ((currentGamePlayerController.runtimeData.health <= 0f
                       || runtimeData.timeExpired)
                       // TODO move to config/controller type
                       && !isGameplayTypeRunner()) {
                        gameOverMode = true;
                    }
                }
                else if (AppModes.Instance.isAppModeGameMission) {
                    if ((currentGamePlayerController.runtimeData.health <= 0f
                       || runtimeData.timeExpired)
                       // TODO move to config/controller type
                       && !isGameplayTypeRunner()) {
                        gameOverMode = true;

                    }
                }
                else if (AppModes.Instance.isAppModeGameTraining) {

                    // TODO other modes

                    if (runtimeData.timeExpired) {
                        //gameOverMode = true;
                    }
                }

                if (runtimeData.outOfBounds) {
                    //LogUtil.Log("CheckForGameOver:runtimeData.outOfBounds:" + runtimeData.outOfBounds);
                    gameOverMode = true;
                    //LogUtil.Log("CheckForGameOver:gameOverMode:" + gameOverMode);
                }

                if (gameOverMode) {
                    isGameOver = true;
                    resultsGameDelayed();
                }

                // THE ROUND CLOCK MUST RUN ON REAL SECONDS.
                //
                // This is the only tick the countdown gets, and it sits behind the
                // IsTimerPerf(gameUpdateAll) gate in Update. That gate's interval is
                // (1/30) * GameObjectTimer.currentModifier and currentModifier is 30/currentFPS,
                // so the interval works out at roughly one frame period on any device -- the gate
                // passes about every OTHER frame. Subtracting Time.deltaTime, the delta of the
                // single frame the tick landed on, therefore threw away the time of every frame
                // the gate skipped: a 90 second round ran for something closer to 180 seconds,
                // and the exact factor moved with framerate, so it was not even the same round
                // length on two devices.
                //
                // Subtract the time actually elapsed since the previous tick instead. The rest of
                // checkForGameOver keeps its current gated cadence, which is why the fix is here
                // and not a second SubtractTime call above the gate.

                SubtractRoundTimeElapsed();

                //if(runtimeData.timeExpired) {
                // Change level/flash
                //ChangeLevelFlash();
                //}
            }
        }
    }

    // -------------------------------------------------------

    // HANDLE TOUCH MOVEMENT - TODO MOVE TO UI CONTROLLER

    public virtual bool handleTouchInputPoint(Vector3 point) {
        //&& currentGamePlayerController.thirdPersonController.aimingDirection != Vector3.zero) {

        bool handled = false;

        if (isGameplayTypeDasher()) {

            if (!isGameRunning) {
                return handled;
            }

            if (!InputSystem.CheckIfAllowedTouch(point)) {
                return handled;
            }

            //bool controlInputTouchFinger = GameProfiles.Current.GetControlInputTouchFinger();
            bool controlInputTouchOnScreen = GameProfiles.Current.GetControlInputTouchOnScreen();

            if (currentGamePlayerController != null) {
                var playerPos = currentGamePlayerController.transform.position;
                var touchPos = Camera.main.ScreenToWorldPoint(point);

                var direction = touchPos - playerPos;
                direction.Normalize();
                var directionNormal = direction.normalized;

                //touchPos.Normalize();
                //var touchPosNormalized = touchPos.normalized;

                // VIEWPORT coordinates, 0..1 across the screen. This used to be
                // `point.normalized` -- a unit vector, which has nothing to do with where on
                // the screen the touch is, so the corner test below could never fire and
                // finger-navigate ran over the on-screen controls it exists to avoid.
                var pointNormalized = point;
                pointNormalized.x = Screen.width > 0 ? point.x / Screen.width : 0f;
                pointNormalized.y = Screen.height > 0 ? point.y / Screen.height : 0f;
                pointNormalized.z = 0f;

                //LogUtil.Log("directionNormal:" + directionNormal);
                //LogUtil.Log("controlInputTouchOnScreen:" + controlInputTouchOnScreen);

                updateFingerNavigate = true;

                if (controlInputTouchOnScreen) {
                    // If on screen controls are on don't do touch navigate just off the edge of the
                    /// backer on the virtual joystick to prevent random movements.

                    var center = Vector3.zero;//.WithX(Screen.width/2).WithY(Screen.height/2);

                    var directionAllow = touchPos - center;
                    directionAllow.Normalize();
                    //var directionAllowNormal = directionAllow.normalized;

                    //LogUtil.Log("directionAllowNormal:" + directionAllowNormal);
                    //LogUtil.Log("touchPos:" + touchPos);
                    //LogUtil.Log("pointNormalized:" + pointNormalized);
                    //LogUtil.Log("point:" + point);

                    if (pointNormalized.y < .2f) {
                        if (pointNormalized.x < .2f) {
                            updateFingerNavigate = false;
                        }

                        if (pointNormalized.x > .8f) {
                            updateFingerNavigate = false;
                        }
                    }

                    //LogUtil.Log("updateFingerNavigate:" + updateFingerNavigate);
                }

                if (updateFingerNavigate) {

                    handled = true;

                    //Debug.Log("updateFingerNavigate: directionNormal.x" + directionNormal.x + " directionNormal.y:" + directionNormal.y);

                    sendInputAxisMoveMessage(directionNormal.x, directionNormal.y);
                }
            }
        }

        return handled;
    }

    public virtual void sendInputAxisMoveMessage(float x, float y) {
        Vector3 axisInput = Vector3.zero;
        axisInput.x = x;
        axisInput.y = y;

        sendInputAxisMessage(InputSystemKeys.moveKey, axisInput);
    }

    public virtual void sendInputAxisMessage(string axisNameTo, Vector3 axisInputTo) {
        Messenger<string, Vector3>.Broadcast(
            InputSystemEvents.inputAxis,
            InputSystemEvents.inputAxis + "-" + axisNameTo, axisInputTo
        );
    }

    // -------------------------------------------------------

    // LEVEL ITEMS, DATA, RANDOMIZER

    public virtual string getGameLevelGridKey(Vector3 gridPos) {
        string key = "pos" +
                     "-" + ((int)gridPos.x).ToString() +
                     "-" + ((int)gridPos.y).ToString() +
                     "-" + ((int)gridPos.z).ToString();
        //LogUtil.Log("gameLevelKey:" + key);
        return key;
    }

    public virtual bool isGameLevelGridSpaceFilled(Vector3 gridPos) {

        bool filled = false;

        checkGameLevelGrid();

        string key = getGameLevelGridKey(gridPos);

        if (levelGrid.ContainsKey(key)) {
            filled = true;
        }

        LogUtil.Log("gameLevelSpaceFilled: key:" + key + " filled:" + filled);

        return filled;
    }

    public virtual void setGameLevelGridSpaceFilled(Vector3 gridPos, GameLevelItemAsset asset) {

        checkGameLevelGrid();

        string key = getGameLevelGridKey(gridPos);

        if (levelGrid.ContainsKey(key)) {
            levelGrid[key] = asset;
            LogUtil.Log("SetLevelSpaceFilled: key:" + key);
        }
        else {
            levelGrid.Add(key, asset);
            LogUtil.Log("SetLevelSpaceFilled: key:" + key);
        }
    }

    public virtual void checkGameLevelItems() {
        if (levelItems == null) {
            levelItems = new List<GameLevelItemAsset>();
        }
    }

    public virtual void checkGameLevelGrid() {
        if (levelGrid == null) {
            levelGrid = new Dictionary<string, GameLevelItemAsset>();
        }
    }

    public virtual void clearGameLevelItems() {

        Debug.Log("clearGameLevelItems:");

        checkGameLevelItems();

        if (levelItems != null) {
            levelItems.Clear();
        }
    }

    public virtual void clearGameLevelGrid() {

        Debug.Log("clearGameLevelGrid:");

        checkGameLevelGrid();

        if (levelGrid != null) {
            levelGrid.Clear();
        }
    }

    public virtual List<GameLevelItemAsset> getLevelRandomized() {

        List<GameLevelItemAsset> levelItems = new List<GameLevelItemAsset>();

        return getLevelRandomized(levelItems);
    }

    public virtual Vector3 getRandomVectorInGameBounds() {
        return Vector3.zero
            .WithX(UnityEngine.Random.Range(
            gameBounds.boundaryTopLeft.transform.position.x,
            gameBounds.boundaryTopRight.transform.position.x))
            .WithY(UnityEngine.Random.Range(.1f, gameBounds.boundaryTopCeiling.transform.position.y / 4));
    }

    public virtual List<GameLevelItemAsset> getLevelRandomizedGrid() {
        return getLevelRandomizedGrid(GameLevelGridData.GetDefault());
    }

    public virtual List<GameLevelItemAsset> getLevelRandomizedGrid(GameLevelGridData gameLevelGridData) {

        clearGameLevelItems();
        clearGameLevelGrid();

        /*
            if(randomChance <= 8) {
    
                // Fill level item
    
                for(int a = 0; a < UnityEngine.Random.Range(1, 5); a++) {
    
                    Vector3 gridPos = Vector3.zero
                     .WithX(((gridBoxSize * x)))
                     .WithY(((gridBoxSize * y)) + 1)
                     .WithZ(((gridBoxSize * z) + gridBoxSize + (a * 5)) - gridWidth / 2);
    
                    GameLevelItemAsset asset = GameController.GetLevelItemAssetFull(gridPos, "padding-1", 5,
                        GameLevelItemAssetPhysicsType.physicsOnStart, true, false, false, false,
                        Vector2.zero.WithX(1f).WithY(1f),
                        Vector2.zero.WithX(0f).WithY(0f));
    
                    levelItems.Add(asset);
                }
            }
        */

        return levelItems;
    }

    public virtual List<GameLevelItemAsset> getLevelRandomizedGridAssets(GameLevelGridData gameLevelGridData) {

        clearGameLevelItems();
        clearGameLevelGrid();

        return levelItems;
    }

    public virtual GameLevelItemAsset getLevelItemAsset(
        GameLevelItemAssetData data) {

        return getLevelItemAssetRandom(data);
    }

    public virtual GameLevelItemAsset getLevelItemAssetRandom(
        GameLevelItemAssetData data) {

        data.position_data = new Vector3Data(getRandomVectorInGameBounds());

        return getLevelItemAssetFull(data);
    }

    public virtual void syncLevelItem(Vector3 gridPos, GameLevelItemAssetData data) {
        if (!isGameLevelGridSpaceFilled(gridPos)) {
            //&& GameController.CheckBounds(gridPos)) {

            GameLevelItemAsset asset = getLevelItemAssetFull(data);

            asset.local_position_data = new Vector3Data();
            asset.local_position_data = data.local_position_data;

            asset.local_rotation_data = new Vector3Data();
            asset.local_rotation_data = data.local_rotation_data;

            asset.scale_data = new Vector3Data();
            asset.scale_data = data.scale_data;

            levelItems.Add(asset);

            setGameLevelGridSpaceFilled(gridPos, asset);
        }
    }

    public virtual GameLevelItemAsset getLevelItemAssetFull(
        GameLevelItemAssetData data) {

        GameLevelItemAssetStep step = new GameLevelItemAssetStep();
        step.position_data = data.position_data;

        step.scale_data = data.scale_data;
        //step.scale.FromVector3(
        //    Vector3.one *
        //    UnityEngine.Random.Range(data.range_scale.x, data.range_scale.y));

        //rangeScale, 1.2f));

        step.rotation_data = data.rotation_data;//
        //Vector3.zero
        //.WithX(data.range_rotation.x)
        //.WithY(data.range_rotation.y)
        //.WithZ(data.range_rotation.z)
        //);//
        //UnityEngine.Random.Range(data.range_rotation.x, data.range_rotation.y)));

        //step.rotation.FromVector3(Vector3.zero.WithZ(UnityEngine.Random.Range(-.1f, .1f)));

        GameLevelItemAsset asset = new GameLevelItemAsset();

        if (data.limit == 0) {
            asset.code = data.code;
        }
        else {
            asset.code = data.code + "-" + UnityEngine.Random.Range(1, (int)data.limit).ToString();
        }

        asset.type = data.type;
        asset.data_type = data.data_type;
        asset.display_type = data.display_type;

        asset.physics_type = data.physics_type;
        asset.destructable = data.destructable;
        asset.reactive = data.reactive;
        asset.kinematic = data.kinematic;
        asset.gravity = data.gravity;
        asset.steps.Add(step);

        return asset;
    }

    public virtual List<GameLevelItemAsset> getLevelRandomized(List<GameLevelItemAsset> levelItems) {

        for (int i = 0; i < UnityEngine.Random.Range(3, 9); i++) {

            GameLevelItemAssetData data = new GameLevelItemAssetData();
            data.code = "portal";
            data.limit = 5;
            data.destructable = true;
            data.gravity = true;
            data.kinematic = true;
            data.physics_type = GameLevelItemAssetPhysicsType.physicsStatic;
            //data.range_rotation = Vector2.zero.WithX(.7f).WithY(1.2f);
            //data.range_rotation = Vector2.zero.WithX(-.1f).WithY(.1f);

            GameLevelItemAsset asset = getLevelItemAssetRandom(data);

            levelItems.Add(asset);
        }


        for (int i = 0; i < UnityEngine.Random.Range(5, 20); i++) {

            GameLevelItemAssetData data = new GameLevelItemAssetData();
            data.code = "box";
            data.limit = 3;
            data.destructable = true;
            data.gravity = true;
            data.kinematic = true;
            data.physics_type = GameLevelItemAssetPhysicsType.physicsStatic;
            //data.range_rotation = Vector2.zero.WithX(.7f).WithY(1.2f);
            //data.range_rotation = Vector2.zero.WithX(-.1f).WithY(.1f);

            GameLevelItemAsset asset = getLevelItemAssetRandom(data);

            levelItems.Add(asset);
        }

        /*
        for(int i = 0; i < UnityEngine.Random.Range(0, 3); i++) {
            GameLevelItemAssetStep step = new GameLevelItemAssetStep();
            step.position.FromVector3(GetRandomVectorInGameBounds());
            step.scale.FromVector3(Vector3.one * UnityEngine.Random.Range(.7f, 1.2f));
            step.rotation.FromVector3(Vector3.zero.WithZ(UnityEngine.Random.Range(-.1f, .1f)));
            GameLevelItemAsset asset = new GameLevelItemAsset();
            asset.asset_code = "stone" + UnityEngine.Random.Range(1, 2).ToString();
            asset.physics_type = GameLevelItemAssetPhysicsType.physicsStatic;
            asset.destructable = false;
            asset.reactive = false;
            asset.kinematic = false;
            asset.gravity = false;
            asset.steps.Add(step);
            levelItems.Add(asset);
        }
        */

        return levelItems;
    }

    // -------------------------------------------------------

    // UPDATE

    public static bool touchHandled = false;

    internal virtual void handleInputTouch() {

        bool mousePressed = InputSystem.isMousePressed;
        //bool mouseSecondaryPressed = InputSystem.isMouseSecondaryPressed;
        bool touchPressed = InputSystem.isTouchPressed;
        bool handled = false;

        //bool controlInputTouchFinger = GameProfiles.Current.GetControlInputTouchFinger();
        //bool controlInputTouchOnScreen = GameProfiles.Current.GetControlInputTouchOnScreen();

        //if(controlInputTouchFinger) {

        // A held move stick owns movement outright; finger-navigate would fight it every frame.
        bool moveStickHeld = GameTouchInputAxis.externalMoveHeld;

        // Pointers a UI control has captured are skipped by id, not by position -- a stick
        // follows its thumb off its own rect, and the aim thumb then steered the player.
        if (moveStickHeld) {
            // handled stays false
        }
        else if (touchPressed) {
            foreach (Touch touch in Input.touches) {

                if (Engine.UI.UIPlatform.IsInputHeldByUI(touch.fingerId)) {
                    continue;
                }

                handled = handleTouchInputPoint(touch.position);

                if (handled)
                    break;
            }
        }
        else if (mousePressed) {
            if (!Engine.UI.UIPlatform.IsInputHeldByUI(Engine.UI.UIPlatform.mouseInputId)) {
                handled = handleTouchInputPoint(Input.mousePosition);
            }
        }
        else {
            if (currentPlayerController != null) {

                // reset handled in input axis, might be keyboard input so don't reset.
                //if(getCurrentPlayerController.controllerData.thirdPersonController != null) {
                //    getCurrentPlayerController.controllerData.thirdPersonController.verticalInput = 0f;
                //    getCurrentPlayerController.controllerData.thirdPersonController.horizontalInput = 0f;
                //    getCurrentPlayerController.controllerData.thirdPersonController.verticalInput2 = 0f;
                //    getCurrentPlayerController.controllerData.thirdPersonController.horizontalInput2 = 0f;
                //}
            }
        }

        //}

        // Let go once when the finger lifts. Finger-navigate only ever SETS the move axis, and
        // the legacy pad's idle ResetPad used to be what zeroed it every frame -- the toolkit HUD
        // turns that off (touchDrivenExternally), so the player kept running to the last point.
        // Zero input lets the controller's speed smoothing ease to a stop, as before.
        if (touchHandled && !handled) {
            sendInputAxisMessage(InputSystemKeys.moveKey,
                moveStickHeld ? GameTouchInputAxis.externalMoveAxis : Vector3.zero);
        }

        touchHandled = handled;
    }

    internal virtual void handleInput() {

        handleGameInput();

        if (isGameplayTypeDasher()) {
            handleInputTouch();
        }
        else if (isGameplayTypeRunner()) {
            //handleInputTouch();
        }
    }

    public enum GamePlayerDirection {
        None,
        Up,
        Down,
        Left,
        Right,
        LowerLeftDiagonal,
        UpperLeftDiagonal,
        LowerRightDiagonal,
        UpperRightDiagonal
    }

    public virtual void handleGameInputDirection(GamePlayerDirection direction) {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        //if (controllerData == null) {
        //    return;
        //}

        if (isGameplayTypeRunner()) {

            if (direction == GamePlayerDirection.Up) {
                gamePlayerJump();
            }
            else if (direction == GamePlayerDirection.Down) {
                //GameController.GamePlayerSlide(Vector3.zero.WithZ(3f));
                //GameController.GamePlayerAttack();
                gamePlayerSlide(Vector3.zero.WithZ(.15f));
            }
            else if (direction == GamePlayerDirection.Left
                    || direction == GamePlayerDirection.LowerLeftDiagonal
                    || direction == GamePlayerDirection.UpperLeftDiagonal) {
                //GameController.GamePlayerMove(Vector3.zero.WithX(-16f), rangeStart, rangeEnd);

                Vector3 pos = containerInfinity.SwitchLineLeft();

                //Debug.Log("handleGameInputDirection:left:" + pos);

                gamePlayerMove(pos);
            }
            else if (direction == GamePlayerDirection.Right
                    || direction == GamePlayerDirection.LowerRightDiagonal
                    || direction == GamePlayerDirection.UpperRightDiagonal) {
                //GameController.GamePlayerMove(Vector3.zero.WithX(16f), rangeStart, rangeEnd);

                Vector3 pos = containerInfinity.SwitchLineRight();

                //Debug.Log("handleGameInputDirection:right:" + pos);

                gamePlayerMove(pos);
            }
            else {

                ////infiniteSpeed += .3f * Time.deltaTime;

                //speedInfinite = Mathf.Clamp(speedInfinite, 0, 400);

                //GameController.GamePlayerSetSpeed(speedInfinite);
                ////GameController.SendInputAxisMoveMessage(0, 1);
            }
        }
    }


    // TODO move to player controller and events

    public virtual void OnInputSwipe(InputSystemSwipeDirection direction, Vector3 pos, float velocity) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        //if (controllerData == null) {
        //    return;
        //}

        if (isGameplayTypeRunner()) {

            if (direction == InputSystemSwipeDirection.Up) {
                handleGameInputDirection(GamePlayerDirection.Up);
            }
            else if (direction == InputSystemSwipeDirection.Down) {
                handleGameInputDirection(GamePlayerDirection.Down);
            }
            else if (direction == InputSystemSwipeDirection.Left
                    || direction == InputSystemSwipeDirection.LowerLeftDiagonal
                    || direction == InputSystemSwipeDirection.UpperLeftDiagonal) {
                handleGameInputDirection(GamePlayerDirection.Left);
            }
            else if (direction == InputSystemSwipeDirection.Right
                    || direction == InputSystemSwipeDirection.LowerRightDiagonal
                    || direction == InputSystemSwipeDirection.UpperRightDiagonal) {
                handleGameInputDirection(GamePlayerDirection.Right);
            }
            else {
                handleGameInputDirection(GamePlayerDirection.None);
            }
        }
    }

    internal virtual void handleGameInput() {

        if (isGameplayTypeRunner()) {

            if (InputSystem.isUpPressDown) {
                handleGameInputDirection(GamePlayerDirection.Up);
            }
            else if (InputSystem.isDownPressDown) {
                handleGameInputDirection(GamePlayerDirection.Down);
            }
            else if (InputSystem.isLeftPressDown) {
                handleGameInputDirection(GamePlayerDirection.Left);
            }
            else if (InputSystem.isRightPressDown) {
                handleGameInputDirection(GamePlayerDirection.Right);
            }
            else {
                handleGameInputDirection(GamePlayerDirection.None);
            }
        }
        else if (isGameplayTypeDasher()) {
            //DetectSwipe();
            InputSystem.UpdateTouchLaunch();
        }
    }


    // ------------------------------------------------------------------------
    // CURVE INFINITE HANDLING

    // ------------------------------------------------------------------------
    // CURVE ENABLED

    // get

    public static bool CurveInfiniteEnabledGet() {
        if (GameController.isInst) {
            return GameController.Instance.curveInfiniteEnabledGet();
        }

        return true;
    }

    public bool curveInfiniteEnabledGet() {

        if (runtimeData == null) {
            return true;
        }

        return runtimeData.curveEnabled;
    }

    // set

    public static void CurveInfiniteEnabledSet(bool val) {
        if (GameController.isInst) {
            GameController.Instance.curveInfiniteEnabledSet(val);
        }
    }

    public void curveInfiniteEnabledSet(bool val) {

        if (runtimeData == null) {
            return;
        }

        runtimeData.curveEnabled = val;
    }

    // ------------------------------------------------------------------------
    // CURVE AMOUNT

    // get

    public static Vector4 CurveInfiniteAmountGet() {
        if (GameController.isInst) {
            return GameController.Instance.curveInfiniteAmountGet();
        }

        return Vector4.zero;
    }

    public Vector4 curveInfiniteAmountGet() {

        if (runtimeData == null) {
            return Vector4.zero;
        }

        return runtimeData.curveInfiniteAmount;
    }

    // set

    public static void CurveInfiniteAmountSet(Vector4 val) {
        if (GameController.isInst) {
            GameController.Instance.curveInfiniteAmountSet(val);
        }
    }

    public void curveInfiniteAmountSet(Vector4 val) {

        if (runtimeData == null) {
            return;
        }

        runtimeData.curveInfiniteAmount = val;
    }

    // ------------------------------------------------------------------------
    // CURVE DISTANCE

    // get

    public static float CurveInfiniteDistanceGet() {
        if (GameController.isInst) {
            return GameController.Instance.curveInfiniteDistanceGet();
        }

        return 50f;
    }

    public float curveInfiniteDistanceGet() {

        if (runtimeData == null) {
            return 50f;
        }

        return runtimeData.curveInfiniteDistance;
    }

    // set

    public static void CurveInfiniteDistanceSet(float val) {
        if (GameController.isInst) {
            GameController.Instance.curveInfiniteDistanceSet(val);
        }
    }

    public void curveInfiniteDistanceSet(float val) {

        if (runtimeData == null) {
            return;
        }

        runtimeData.curveInfiniteDistance = val;
    }

    // ------------------------------------------------------------------------
    // ASSETS CONTEXT

    public virtual string GameAssetPresetCode(string assetCode) {

        GamePreset assetPreset = GamePresets.Instance.GetById(assetCode);

        if (assetPreset != null) {

            GamePresetItem presetItem = assetPreset.GetItemRandomByProbability(assetPreset.data.items);

            if (presetItem != null) {
                assetCode = presetItem.code;
            }
        }
        else {
            //Debug.Log("GamePreset NOT FOUND: " + assetCode);
        }

        return assetCode;
    }

    //

    public virtual void GameAssetObjectContextGet(
        GameObjectInfinteData data, string assetCode, GameObject go) {

        // Handle template by level/world/character

        // CUSTOM GAME BLOCK

        if (assetCode == data.codeGameBlockFloor) {

            GameAssetObjectContextGetBlock(data, assetCode, go);
        }

        // CUSTOM GAME BLOCK LOW

        else if (assetCode == data.codeGameBlockLow) {

            GameAssetObjectContextGetBlockLow(data, assetCode, go);
        }

        // CUSTOM GAME BLOCK HIGH

        else if (assetCode == data.codeGameBlockHigh) {

            GameAssetObjectContextGetBlockHigh(data, assetCode, go);
        }

        // CUSTOM GAME SIDE

        else if (assetCode == data.codeGameSide) {

            GameAssetObjectContextGetSide(data, assetCode, go);
        }

        // CUSTOM GAME WORLD FLOOR

        else if (assetCode == data.codeGameFloor) {

            GameAssetObjectContextGetWorldFloor(data, assetCode, go);
        }

        // CUSTOM GAME BLOCK EMPTY

        else if (assetCode == data.codeGameBlockEmpty) {

            GameAssetObjectContextGetBlockEmpty(data, assetCode, go);
        }

        // CUSTOM GAME BLOCK FULL

        else if (assetCode == data.codeGameBlockFull) {

            GameAssetObjectContextGetBlockFull(data, assetCode, go);
        }
    }

    public virtual void GameAssetObjectContextGetBlockFull(
        GameObjectInfinteData data, string assetCode, GameObject go) {

    }

    public virtual void GameAssetObjectContextGetBlockEmpty(
        GameObjectInfinteData data, string assetCode, GameObject go) {

    }

    public virtual void GameAssetObjectContextGetBlock(
        GameObjectInfinteData data, string assetCode, GameObject go) {

        /*
        foreach (GameObjectInactive container in
                go.GetList<GameObjectInactive>()) {

            if (!container.type.IsEqualLowercase(BaseDataObjectKeys.container)
                && !container.code.IsEqualLowercase(BaseDataObjectKeys.assets)) {

                continue;
            }

            foreach (GameObjectInactive asset in
                container.gameObject.GetList<GameObjectInactive>()) {

                // handle main object

                if (asset.type.IsEqualLowercase(BaseDataObjectKeys.asset)
                    && asset.code.IsEqualLowercase(BaseDataObjectKeys.main)) {

                    // replace main asset with template one

                    GameObject assetObject = asset.gameObject;

                    assetObject.DestroyChildren();

                    // asset-game-block-world-tiger-1
                    string codeAsset = "";

                    codeAsset = StringUtil.Dashed(BaseDataObjectKeys.asset,
                                            assetCode, GameWorlds.Current.code);

                    codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

                    GameObject goMain = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                    if (goMain == null) {
                        codeAsset = StringUtil.Dashed(assetCode, BaseDataObjectKeys.defaultKey);
                    }

                    goMain = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                    if (goMain == null) {
                        continue;
                    }

                    goMain.transform.parent = assetObject.transform;
                }
                
                if (asset.type.IsEqualLowercase(BaseDataObjectKeys.asset)
                    && asset.code.IsEqualLowercase(BaseDataObjectKeys.environment)) {

                    float chance = UnityEngine.Random.Range(0, 10);

                    if (chance < 3) {
                        
                        GameObject goAsset = GameAssetObjectContextItem(assetCode, BaseDataObjectKeys.environment, asset);

                        goAsset.transform.localPosition = MathUtil.RandomRange(-.3f, .3f, 0, 0, -data.distanceTickZ, data.distanceTickZ);
                        goAsset.transform.localScale = MathUtil.RandomRange(1f, 4f);
                        goAsset.transform.localRotation = Quaternion.Euler(MathUtil.RandomRangeY(0, 360));
                    }
                }
            }
        }  
        */

        //return go;
    }

    public virtual void GameAssetObjectContextGetBlockLow(
        GameObjectInfinteData data, string assetCode, GameObject go) {

    }

    public virtual void GameAssetObjectContextGetBlockHigh(
        GameObjectInfinteData data, string assetCode, GameObject go) {

    }

    public virtual GameObject GameAssetObjectContextItem(
        GameObject assetObject, string assetCode, string key = "", int maxCount = 1) {

        if (assetObject != null
           && assetObject.transform != null
           && (assetObject.transform.childCount == 0
           || assetObject.transform.childCount <= maxCount)) {

            //if(assetObject.transform.childCount == 0) {
            //    assetObject.DestroyChildren();
            //}

            string codeAsset = "";

            codeAsset = StringUtil.Dashed(assetCode, key, GameWorlds.Current.code);

            codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

            GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

            if (goAsset == null) {
                codeAsset = StringUtil.Dashed(assetCode, key, BaseDataObjectKeys.defaultKey);
                goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);
            }

            if (goAsset == null) {
                codeAsset = StringUtil.Dashed(assetCode, BaseDataObjectKeys.defaultKey);
                goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);
            }

            if (goAsset != null) {
                goAsset.transform.parent = assetObject.transform;
                goAsset.transform.position = assetObject.transform.position;

                goAsset.SetOnly<GameObjectInfiniteAssetItem>();

                return goAsset;
            }
        }

        return null;
    }

    /*
    public virtual void GameAssetObjectContextLoad(GameObject assetObject, string assetCode, string key = "") {

        if(assetObject != null 
            && assetObject.transform != null 
            && assetObject.transform.childCount == 0) {

            assetObject.DestroyChildren();

            // asset-game-block-world-tiger-1
            string codeAsset = "";

            codeAsset = StringUtil.Dashed(BaseDataObjectKeys.asset, key,
                assetCode, GameWorlds.Current.code);

            codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, key, codeAsset));

            GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

            if(goAsset == null) {
                codeAsset = StringUtil.Dashed(assetCode, key, BaseDataObjectKeys.defaultKey);
                goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);
            }

            if(goAsset == null) {
                continue;
            }

            goAsset.transform.parent = assetObject.transform;
            goAsset.transform.position = assetObject.transform.position;

            goAsset.SetOnly<GameObjectInfiniteAssetItem>();
        }
    }

    public virtual GameObject GameAssetObjectContextItem(string assetCode, string key, GameObjectInactive asset) {

        GameObject assetObject = asset.gameObject;

        if(assetObject != null 
            && assetObject.transform != null 
            && assetObject.transform.childCount == 0) {

            assetObject.DestroyChildren();

            string codeAsset = "";

            codeAsset = StringUtil.Dashed(
                assetCode, key, GameWorlds.Current.code);

            codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

            GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

            if (goAsset == null) {
                codeAsset = StringUtil.Dashed(assetCode, key, BaseDataObjectKeys.defaultKey);
                goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);
            }

            if (goAsset != null) {
                goAsset.transform.parent = assetObject.transform;
            }
        }

        return goAsset;
    }
    */

    public virtual void GameAssetObjectContextGetWorldFloor(
        GameObjectInfinteData data, string assetCode, GameObject go) {

    }

    public virtual void GameAssetObjectContextGetSide(
        GameObjectInfinteData data, string assetCode, GameObject go) {

        /*
        foreach (GameObjectInactive container in
            go.GetList<GameObjectInactive>()) {

            if (!container.type.IsEqualLowercase(BaseDataObjectKeys.container)
                && !container.code.IsEqualLowercase(BaseDataObjectKeys.assets)) {

                continue;
            }


            foreach (GameObjectInactive asset in
                container.gameObject.GetList<GameObjectInactive>()) {

                // handle main object

                // TERRAIN

                if (asset.type.IsEqualLowercase(BaseDataObjectKeys.asset)
                    && asset.code.IsEqualLowercase(BaseDataObjectKeys.terrain)) {

                    // replace main asset with template one

                    GameObject assetObject = asset.gameObject;

                    assetObject.DestroyChildren();

                    // asset-game-block-world-tiger-1
                    string codeAsset = "";

                    codeAsset = StringUtil.Dashed(assetCode, asset.code, GameWorlds.Current.code);

                    codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

                    GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                    if (goAsset == null) {
                        codeAsset = StringUtil.Dashed(assetCode, asset.code, BaseDataObjectKeys.defaultKey);
                    }

                    goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                    if (goAsset == null) {
                        continue;
                    }

                    goAsset.transform.parent = assetObject.transform;
                }

                // BUMPER

                else if (asset.type.IsEqualLowercase(BaseDataObjectKeys.asset)
                    && asset.code.IsEqualLowercase(BaseDataObjectKeys.bumper)) {

                    // replace main asset with template one

                    GameObject assetObject = asset.gameObject;

                    assetObject.DestroyChildren();

                    // ADD SIDE BLOCKS 

                    for(int i = 0; i < 8; i++) {

                        string codeAsset = "";

                        codeAsset = StringUtil.Dashed(
                            assetCode, asset.code, "blocks", GameWorlds.Current.code);

                        codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

                        //codeAsset = StringUtil.Dashed(assetCode, asset.code, BaseDataObjectKeys.defaultKey);

                        GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            codeAsset = StringUtil.Dashed(assetCode, BaseDataObjectKeys.defaultKey);
                        }

                        goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            continue;
                        }

                        goAsset.transform.parent = assetObject.transform;
                        goAsset.transform.position = assetObject.transform.position;

                        float posX = 0;
                        float widthX = 128;
                        float itemX = data.distanceTickZ;

                        posX = (i + 1) * itemX;
                        posX = posX - widthX / 2;

                        goAsset.transform.localPosition = Vector3.zero.WithX(posX);

                        if(codeAsset.Contains("plant")) {
                            goAsset.transform.localRotation = Quaternion.Euler(MathUtil.RandomRangeY(0, 360));
                            goAsset.transform.localScale = MathUtil.RandomRange(1f, 4f);
                        }

                        //goAsset.transform.localPosition = MathUtil.RandomRange(-64, 64, 1, 1, 2, 256);
                        //goAsset.transform.localScale = MathUtil.RandomRange(1f, 4f);
                        //goAsset.transform.localRotation = Quaternion.Euler(MathUtil.RandomRangeY(0, 360));
                    }
                }

                // ENVIRONMENT

                else if (asset.type.IsEqualLowercase(BaseDataObjectKeys.asset)
                    && asset.code.IsEqualLowercase(BaseDataObjectKeys.environment)) {

                    // replace main asset with template one

                    GameObject assetObject = asset.gameObject;

                    assetObject.DestroyChildren();

                    // ADD TREES 

                    for(int i = 0; i < 6; i++) {

                        string codeAsset = "";

                        codeAsset = StringUtil.Dashed(
                            assetCode, asset.code, "trees", GameWorlds.Current.code);

                        codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

                        //codeAsset = StringUtil.Dashed(assetCode, asset.code, BaseDataObjectKeys.defaultKey);

                        GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            codeAsset = StringUtil.Dashed(assetCode, BaseDataObjectKeys.defaultKey);
                        }

                        goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            continue;
                        }

                        goAsset.transform.parent = assetObject.transform;
                        goAsset.transform.position = assetObject.transform.position;

                        goAsset.transform.localPosition = MathUtil.RandomRange(-64, 64, 1, 1, 8, 256);
                        goAsset.transform.localScale = MathUtil.RandomRange(1f, 4f);
                        goAsset.transform.localRotation = Quaternion.Euler(MathUtil.RandomRangeY(0, 360));
                    }

                    // ADD PLANTS 

                    for(int i = 0; i < 6; i++) {

                        string codeAsset = "";

                        codeAsset = StringUtil.Dashed(
                            assetCode, asset.code, "plants", GameWorlds.Current.code);

                        codeAsset = GameAssetPresetCode(StringUtil.Dashed(BaseDataObjectKeys.asset, codeAsset));

                        //codeAsset = StringUtil.Dashed(assetCode, asset.code, BaseDataObjectKeys.defaultKey);

                        GameObject goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            codeAsset = StringUtil.Dashed(assetCode, BaseDataObjectKeys.defaultKey);
                        }

                        goAsset = AppContentAssets.LoadAssetLevelAssets(codeAsset, assetObject.transform.position);

                        if(goAsset == null) {
                            continue;
                        }

                        goAsset.transform.parent = assetObject.transform;
                        goAsset.transform.position = assetObject.transform.position;

                        goAsset.transform.localPosition = MathUtil.RandomRange(-64, 64, 1, 1, 2, 256);
                        goAsset.transform.localScale = MathUtil.RandomRange(1f, 4f);
                        goAsset.transform.localRotation = Quaternion.Euler(MathUtil.RandomRangeY(0, 360));
                    }

                }
            }
        }
        */

        //return go;
    }

    public virtual GameDataObject GetLevelAssetDynamicObject(GameObjectInfinteData data, double x, double y, double z) {

        if (data.dataObjects == null) {
            return null;
        }

        foreach (GameDataObject obj in data.dataObjects) {
            if (obj.grid_data.x == x
               && obj.grid_data.y == y
               && obj.grid_data.z == z) {
                return obj;
            }
        }

        return null;
    }

    public virtual void LoadPartDynamicByIndexPart(GameObjectInfinteData data, int indexItem, bool clear = false) {

        /*

        // Use off screen location to spawn before move

        Vector3 spawnLocation = Vector3.zero.WithY(5000);

        // --------------------------------------------------------------------
        // ADD PART ITEMS CONTAINER

        GameObject go = LoadAssetLevelPlaceholder(data, data.codeGamePartItems, spawnLocation, indexItem);

        if (go == null) {
            return;
        }

        go.DestroyChildren();

        go.name = StringUtil.Dashed(data.code, indexItem.ToString());
        go.transform.parent = data.parentContainer.transform;

        // --------------------------------------------------------------------
        // PART ITEMS       

        GameObjectInfinitePart part = go.Get<GameObjectInfinitePart>();

        if (part == null) {
            Debug.Log("GameObjectInfinitePart not found part:" + data.codeGamePartItems);
            return;
        }

        part.index = indexItem;
        Vector3 bounds = part.bounds;

        //Vector3 infinityPosition = go.transform.position.WithZ(   
        //    (((indexItem + 1) * bounds.z) - bounds.z) + distance.z);

        go.transform.position = go.transform.position.WithZ(
            (((indexItem + 1) * bounds.z) - bounds.z) + data.distance.z);

        if (indexItem > data.partBackCount) {
            LoadPartDynamicByIndexPartData(data, indexItem);
        }

        // --------------------------------------------------------------------
        // LOAD ENVIRONMENT

        LoadLevelAssetsPeriodic(data, go, indexItem, clear);

        // --------------------------------------------------------------------
        // LINES

        LoadLevelAssetsLines(data, go, indexItem, spawnLocation);
        */
    }

    public virtual void LoadLevelAssetsLines(GameObjectInfinteData data, GameObject go, int indexItem, Vector3 spawnLocation) {

    }

    public virtual void LoadLevelAssetsPeriodic(GameObjectInfinteData data, GameObject parentGo, int indexItem, bool clear = true) {

        StartCoroutine(LoadLevelAssetsPeriodicCo(data, parentGo, indexItem, clear));
    }

    IEnumerator LoadLevelAssetsPeriodicCo(
        GameObjectInfinteData data, GameObject parentGo, int indexItem, bool clear = true) {

        yield return null;

        /*
        //if (((indexItem + 1) * data.distanceTickZ) % data.distanceTickZ == 0) {
        if((indexItem + 1) % (data.distanceTickZ / 2) == 0) { // every 8

            // Load terrain and ambience

            GameObject go = AppContentAssets.LoadAssetLevelAssets(data.codeGameFloor, parentGo.transform.position);

            if(go == null) {
                Debug.Log("Asset not found levelassets/" + data.codeGameFloor);
                yield return null;
            }

            go.transform.parent = parentGo.transform;

            go.transform.localPosition = go.transform.localPosition.WithY(-data.distanceTickZ);
        }
        
        */
    }

    void LoadLevelAssetDynamicByIndex(GameObjectInfinteData data, int indexItem, bool clear = false) {

        LoadPartDynamicByIndexPart(data, indexItem, clear);
    }

    public GameObject LoadAssetLevelPlaceholder(GameObjectInfinteData data, string assetCode, Vector3 spawnLocation, int indexItem) {

        GameObject goAssetBlock = AppContentAssets.LoadAssetLevelAssets(assetCode, spawnLocation);

        if (goAssetBlock == null) {
            //Debug.Log("Asset not found levelassets/" + assetCode);
        }
        else {
            GameAssetObjectContextGet(data, assetCode, goAssetBlock);
        }

        return goAssetBlock;
    }

    public void LoadPartDynamicByIndexPartData(GameObjectInfinteData data, int indexItem, bool clear = false) {

        // Get current index part

        // Cycle through index parts until new index part needed

        // Get new index part and continue 

        if (data.data == null) {
            data.data = new GameLevelLayout();
        }

        if (data.currentLevelGridIndex == -1) {

            data.data = GameLevels.GetGameLevelLayoutFromPresets(
                GameLevels.Current.data.layout_presets, BaseDataObjectKeys.dynamicKey);

            data.dataObjects = GameLevels.GetGameLevelLayoutObjects(data.data);
        }

        data.currentLevelGridIndex += 1;

        if (data.currentLevelGridIndex >= data.data.GetGridHeight()) {
            data.currentLevelGridIndex = -1;
        }
    }

    public static void LoadInitialParts(GameObjectInfinteData data) {
        if (GameController.isInst) {
            GameController.Instance.loadInitialParts(data);
        }
    }

    public void loadInitialParts(GameObjectInfinteData data) {

        // Add initial parts that can spawn other parts
        // Fill out parts to boundaries

        for (int i = 0; i < (int)data.rangeBoundsMax.z / data.distanceTickZ; i++) {

            bool shouldClear = false;

            if (i < data.partStartCount) {
                shouldClear = true;
            }

            LoadLevelAssetDynamicByIndex(data, i, shouldClear);

            data.padIndex = i;
            data.lastLoadIndex = i;
        }

        // Place 10 parts back from view

        for (int i = 0; i < data.partBackCount; i++) {
            LoadLevelAssetDynamicByIndex(data, -i, true);
        }
    }

    public static void UpdateParts(GameObjectInfinteData data) {
        if (GameController.isInst) {
            GameController.Instance.updatePartsStationary(data);
        }
    }

    public virtual void updatePartsStationary(GameObjectInfinteData data) {

        //StartCoroutine(updatePartsStationaryCo(data));
        //}

        //public IEnumerator updatePartsStationaryCo(GameObjectInfinteData data) {

        // index is 31 range 1000 
        // rangeBoundsMax.z / distanceTickZ;

        data.currentIndex = (int)(-data.distance.z / data.distanceTickZ);
        int loadIndex = data.currentIndex + data.padIndex;

        if (data.lastLoadIndex < loadIndex) {

            //Debug.Log("LoadingPart");

            LoadLevelAssetDynamicByIndex(data, loadIndex);

            data.lastLoadIndex = loadIndex;
        }

        //yield return null;
    }

    // ------------------------------------------------------------------------
    // HANDLE

    internal virtual void handleGameStart() {

        if (isGameplayWorldTypeStationary()) {
            handleInfiniteCurve();
        }
    }

    internal virtual void handleInfiniteCurve() {

        if (!isGameRunning) {
            return;
        }

        if (currentGamePlayerController == null) {
            return;
        }

        if (curveInfiniteEnabledGet()
           && currentGamePlayerController.GamePlayerMoveSpeedGet() > 15f) {
            runtimeData.curve.x = UnityEngine.Random.Range(-5, 5);
            runtimeData.curve.z = UnityEngine.Random.Range(-4, 4);
        }
        else {
            runtimeData.curve.x = 0;
            runtimeData.curve.z = 0;
        }

        //Debug.Log("handleInfiniteCurve:" + runtimeData.curve);

        Invoke("handleInfiniteCurve", UnityEngine.Random.Range(5, 10));
    }

    internal virtual void handleGametypeInit() {

        if (isGameplayWorldTypeStationary()) {
            //if (controllerInfinity == null) {
            controllerInfinity = gameObject.Get<GameObjectInfiniteController>();
            //}

            //if (containerInfinity == null) {
            containerInfinity = gameObject.Get<GameObjectInfiniteContainer>();
            //}
        }
    }

    internal virtual void handleGametypeReset() {

        if (isGameplayWorldTypeStationary()) {

            if (containerInfinity != null) {
                //containerInfinity.Reset();
                containerInfinity.gameObject.DestroyGameObject();
                containerInfinity = null;
            }

            if (controllerInfinity != null) {
                controllerInfinity.gameObject.DestroyGameObject();
                controllerInfinity = null;
            }
        }
    }

    internal virtual void handleUpdateStationary() {

        if (currentGamePlayerController == null) {
            return;
        }

        if (containerInfinity == null) {
            handleGametypeInit();
        }

        if (containerInfinity == null
           || controllerInfinity == null) {
            return;
        }

        if (GameConfigs.isGameRunning) {

            if (!curveInfiniteEnabledGet()) {
                runtimeData.curve = Vector4.zero;
                runtimeData.curveInfiniteAmount = runtimeData.curve;
            }

            float speedThrottle =
                (currentGamePlayerController.controllerData.speedInfinite / currentGamePlayerController.controllerData.speedInfiniteMax) * .1f;

            containerInfinity.UpdatePositionPartsZ(
                (-currentGamePlayerController.controllerData.moveGamePlayerPosition.z *
                currentGamePlayerController.controllerData.speedInfinite) * Time.deltaTime);

            // .15f *
            //Debug.Log("speedThrottle:" + speedThrottle);
            //Debug.Log("currentGamePlayerController.controllerData.speedInfinite:" + currentGamePlayerController.controllerData.speedInfinite);
            //Debug.Log("currentGamePlayerController.controllerData.moveGamePlayerPosition.z:" + currentGamePlayerController.controllerData.moveGamePlayerPosition.z);

            runtimeData.curveInfiniteAmount =
                Vector4.Lerp(
                runtimeData.curveInfiniteAmount, runtimeData.curve, speedThrottle * Time.deltaTime);
        }
    }

    internal virtual void handleUpdate() {

        handleInput();

        if (IsGameplayWorldTypeDefault()) {
            handleUpdateDefault();
        }
        else if (isGameplayWorldTypeStationary()) {
            //handleUpdateStationary();
        }
    }

    internal virtual void handleUpdateDefault() {
        if (IsGameplayWorldTypeDefault()) {
            // handleLateUpdateDefault();
        }
        else if (isGameplayWorldTypeStationary()) {
            //handleUpdateStationary();
        }

    }

    internal virtual void handleFixedUpdate() {

        //handleInput();

        if (IsGameplayWorldTypeDefault()) {
            //handleLateUpdateDefault();
        }
        else if (isGameplayWorldTypeStationary()) {
            //handleUpdateStationary();
        }
    }


    internal virtual void handleLateUpdate() {

        //handleInput();

        if (IsGameplayWorldTypeDefault()) {
            handleLateUpdateDefault();
        }
        else if (isGameplayWorldTypeStationary()) {
            handleUpdateStationary();
        }
    }

    internal virtual void handleLateUpdateDefault() {


    }

    public virtual void setFramerate(int frameRate) {

        if (renderingTargetFramerateLast != frameRate) {

            renderingTargetFramerate = frameRate;

            setVSyncCount(0);  // VSync must be disabled for target framerate

            Application.targetFrameRate = renderingTargetFramerate;

            renderingTargetFramerateLast = renderingTargetFramerate;
        }
    }

    public virtual void setVSyncCount(int vsyncCount = 0) {
        if (renderingVSyncCountLast != vsyncCount) {
            QualitySettings.vSyncCount = renderingVSyncCount;
            renderingVSyncCountLast = renderingVSyncCount;
        }
    }


    // ------------------------------------------------------------------------
    // UPDATE

    // Update is called once per frame

    public virtual void Update() {

        //if(Application.isEditor) {
        setFramerate(renderingTargetFramerate);
        //}

        // TOOLS

        if (GameKeyCodes.isActionProfileSave) {
            GameState.SaveProfile();
        }
        else if (GameKeyCodes.isActionProfileSync) {
            GameState.SyncProfile();
        }

        // MEMORY

        // busy has to follow the signal that actually tracks a live level. It was pushed
        // ONLY from changeGameState, off gameState == GameStarted -- but gameState is
        // already GameStarted at the MAIN MENU and does not change when a round begins, so
        // once the first round ended (GameResults -> SetBusy(false)) it never went true
        // again. Measured live: isGameRunning True for a whole round with busy False and
        // twelve full collects behind it -- exactly the window MemoryUtil exists to keep
        // blocking collections out of.
        //
        // SetBusy early-returns when the value has not changed, so this costs a bool
        // compare per frame, and the false edge is still the safe point that services
        // everything the round queued up. Placed ABOVE the isGameRunning early-return so
        // the END of a round is seen at all.

        MemoryUtil.SetBusy(GameConfigs.isGameRunning);

        // UPDATE

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (gameState == GameStateGlobal.GamePause
           || GameDraggableEditor.appEditState == GameDraggableEditEnum.StateEditing) {
            return;
        }

        handleUpdate();

        if (!gameObjectTimer.IsTimerPerf(
               GameObjectTimerKeys.gameUpdateAll)) {
            return;
        }

        if (isGameRunning) {
            checkForGameOver();
        }

        currentTimeBlockBase += Time.deltaTime;

        if (currentTimeBlockBase > actionIntervalBase) {
            currentTimeBlockBase = 0.0f;
        }
    }

    public virtual void FixedUpdate() {

        // UPDATE

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (gameState == GameStateGlobal.GamePause
           || GameDraggableEditor.appEditState == GameDraggableEditEnum.StateEditing) {
            return;
        }

        handleFixedUpdate();
    }

    public virtual void LateUpdate() {

        // UPDATE

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (gameState == GameStateGlobal.GamePause
           || GameDraggableEditor.appEditState == GameDraggableEditEnum.StateEditing) {
            return;
        }

        handleLateUpdate();
    }
}