using Input = Engine.InputCompat;
using System;
using System.Collections;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.AI;

// using Engine.Data.Json;
using Engine.Events;
using Engine.Game;
using Engine.Game.Actor;
using Engine.Game.Controllers;
using Engine.Utility;
using Engine.Game.Data;
using Engine.Game.App;
using Engine.Game.App.BaseApp;

public class BaseGamePlayerController : GameActor {

    public float intervalUpdateAll = 0.033f;
    public float lastUpdateAll = 0;

    public bool AllowUpdateAll {

        get {

            if (lastUpdateAll +
                intervalUpdateAll < Time.time) {
                lastUpdateAll = Time.time;
                return true;
            }

            return false;
        }
    }

    //
    //

    //public string uuid = "";
    public string characterCode = ProfileConfigs.defaultGameCharacterCode;
    public Transform currentTarget;

    // data
    public GameCharacter gameCharacter;

    // asset
    public GameCustomPlayer gameCustomPlayer;


    // player effects
    public GameObject gamePlayerEffectParticleObjects;
    public ParticleSystem gamePlayerEffectWarp;
    public ParticleSystem gamePlayerEffectCircleFollow;
    public ParticleSystem gamePlayerEffectCircle;
    public ParticleSystem gamePlayerEffectCircleStars;
    public ParticleSystem gamePlayerEffectAttack;
    public ParticleSystem gamePlayerEffectSkill;
    public ParticleSystem gamePlayerEffectSlide;
    public GameObject gamePlayerEffectMarker;
    public GameObject gamePlayerEffectHit;
    public ParticleSystem gamePlayerEffectDeath;

    // appearance/context
    public ActorShadow actorShadow;

    // models/objects
    public GameObject gamePlayerModel;
    public GameObject gamePlayerHolder;
    public GameObject gamePlayerShadow;
    public GameObject gamePlayerEnemyTarget;
    public GameObject gamePlayerSidekickTarget;
    public GameObject gamePlayerModelTarget;
    public GameObject gamePlayerModelHolder;
    public GameObject gamePlayerModelHolderModel;
    public GameObject gamePlayerModelHolderWeapons;
    public GameObject gamePlayerModelHolderWeaponsHolder;
    public GameObject gamePlayerModelHolderItems;
    public GameObject gamePlayerModelHolderSkills;
    public GameObject gamePlayerSpawner;
    public Vector3 initialGamePlayerWeaponContainer = Vector3.zero;
    public Vector3 currentGamePlayerWeaponContainer = Vector3.zero;

    //gamePlayerModelHolderWeapons.transform.position

    // attack
    public GameObject weaponObject;

    // skill
    public GameObject skillObject;

    // states
    public GamePlayerControllerState controllerState = GamePlayerControllerState.ControllerNotSet;
    public GamePlayerContextState contextState = GamePlayerContextState.ContextNotSet;

    // controller runtime state
    public GamePlayerControllerData controllerData;

    // runtime data
    public GamePlayerRuntimeData runtimeData;
    public GamePlayerItemsData itemsData;

    // initialize
    public float initialMaxWalkSpeed = 5f;
    public float initialMaxTrotSpeed = 15f;
    public float initialMaxRunSpeed = 20f;
    public float initialMaxJumpHeight = .5f;
    public float initialMaxExtraJumpHeight = 1f;
    public float characterSlopeLimit = 45;
    public float characterStepOffset = .3f;
    public float characterRadius = 1.88f;
    public float characterHeight = 4.88f;
    public Vector3 characterCenter = new Vector3(0f, 2.39f, 0f);
    GameObject gameObjectLoad = null;

    // weapons
    public Dictionary<string, GamePlayerWeapon> weapons = new Dictionary<string, GamePlayerWeapon>();
    public GamePlayerWeapon weaponPrimary;
    public GamePlayerWeapon weaponSecondary;


#if USE_GAME_LIB_GAMEVERSES
    // network
    public Gameverses.GameNetworkPlayerContainer currentNetworkPlayerContainer;
#endif

    // CAMS
    public GameCameraSmoothFollow gameCameraSmoothFollow;
    public GameCameraSmoothFollow gameCameraSmoothFollowGround;
    //

    public GameObject gamePlayerEffectsBoost;
    public GameObject gamePlayerEffectsContainer;
    public GameObject gamePlayerEffectsGround;
    public GameObject gamePlayerTrailContainer;
    public GameObject gamePlayerTrailGround;
    public GameObject gamePlayerTrailBoost;

    // If this is an enemy see if we should attack

    public float attackRange = 12f;
    // within 6 yards
    public float attackDistance = 10f;

    // Chest height for the ray attack's origin -- see CastAttack.
    public float attackHeightOffset = 1.2f;

    // Controllers already paid in the current CastAttack, so two colliders on one actor cannot
    // score twice. Reused rather than allocated per cast.
    List<GamePlayerController> castAttackHandled = new List<GamePlayerController>();
    public float lastStateEvaded = 0f;
    public float lastCollision = 0f;
    public float intervalCollision = .2f;

    // Contact damage the player takes off a one-unit bar from an enemy body or
    // a damage obstacle, and the minimum gap between two hits landing on the
    // same actor. A collision event reports EVERY contact point, so without a
    // gap a single brush against a dog charged four or five times over.

    public float damageContact = .05f;
    public float intervalHit = .3f;
    public float intervalHitPlayer = .4f;

    // Hits a NON-PLAYER actor survives. Nothing authors a hit limit for an agent:
    // the character rpgs block carries only 1.0 multipliers, and runtimeData.hitLimit
    // is the player's field default of 10. This is the named fallback that
    // UpdateCharacterRuntimeState stamps onto every non-player actor, so the agent
    // death check can read an authored value instead of re-rolling Random.Range
    // every gated frame.

    public static double agentHitLimitDefault = 3;

    // Score for killing an enemy, awarded in Die() where the kill is already
    // credited. Above the 10 a landed ray hit scores and the 1 a second the player
    // earns for surviving, so the kill is the payoff rather than the hits into it.

    public static double scoreKill = 25;

    // PROTOTYPE kill switch, same idiom as UIPlatform.toolkitViewsEnabled.
    // OFF (default): LoadWeapon still early-returns for every non-player, so nothing
    // changes. ON: agents and sidekicks load a weapon from the same inventory the
    // player uses, and an armed agent fires on the AI action tick. Flip it before the
    // level loads -- weapons are bound during LoadCharacterCo.

    public static bool agentWeaponsEnabled = false;

    // quality settings

    public float currentFPS = 60f;

    GameDamageManager gameDamageManager;

    // --------------------------------------------------------------------
    // INIT

    public virtual void Awake() {

    }

    public override void Start() {
        //Init(controllerState);

        HidePlayerShadow();
        ShowPlayerSpawner();
    }

    public override void OnEnable() {
        //MessengerObject<InputTouchInfo>.AddListener(MessengerObjectMessageType.OnEventInputDown, OnInputDown);
        //MessengerObject<InputTouchInfo>.AddListener(MessengerObjectMessageType.OnEventInputUp, OnInputUp);

        Messenger<string, Vector3>.AddListener(
            InputSystemEvents.inputAxis, OnInputAxis);//"input-axis-" + axisName, axisInput);

        Messenger<string, string>.AddListener(
            GamePlayerMessages.PlayerAnimation, OnPlayerAnimation);

        Messenger<string>.AddListener(GameMessages.gameLevelStart, OnGameLevelStart);

        Messenger<string>.AddListener(GameMessages.gameInitLevelStart, OnGameInitLevelStart);

        Messenger.AddListener(GameMessages.gameLevelPlayerReady, OnGameLevelPlayerReady);


#if USE_GAME_LIB_GAMEVERSES
        Gameverses.GameMessenger<string, Gameverses.GameNetworkAniStates>.AddListener(
            Gameverses.GameNetworkPlayerMessages.PlayerAnimation, OnNetworkPlayerAnimation);

        Gameverses.GameMessenger<string, float>.AddListener(
            Gameverses.GameNetworkPlayerMessages.PlayerInputAxisHorizontal, OnNetworkPlayerInputAxisHorizontal);

        Gameverses.GameMessenger<string, float>.AddListener(
            Gameverses.GameNetworkPlayerMessages.PlayerInputAxisVertical, OnNetworkPlayerInputAxisVertical);

        Gameverses.GameMessenger<string, float>.AddListener(
            Gameverses.GameNetworkPlayerMessages.PlayerSpeed, OnNetworkPlayerSpeed);

        Gameverses.GameMessenger<Gameverses.GameNetworkingAction, Vector3, Vector3>.AddListener(
            Gameverses.GameNetworkingMessages.ActionEvent, OnNetworkActionEvent);
#endif

        Messenger<GameAudioData>.AddListener(GameAudioMessages.eventAudioVolumeChanged, OnAudioVolumeChangeEventHandler);

    }

    public override void OnDisable() {
        //MessengerObject<InputTouchInfo>.RemoveListener(MessengerObjectMessageType.OnEventInputDown, OnInputDown);
        //MessengerObject<InputTouchInfo>.RemoveListener(MessengerObjectMessageType.OnEventInputUp, OnInputUp);
        Messenger<string, Vector3>.RemoveListener(
            InputSystemEvents.inputAxis, OnInputAxis);//"input-axis-" + axisName, axisInput); 

        Messenger<string, string>.RemoveListener(
            GamePlayerMessages.PlayerAnimation, OnPlayerAnimation);

        Messenger<string>.RemoveListener(GameMessages.gameLevelStart, OnGameLevelStart);

        Messenger<string>.RemoveListener(GameMessages.gameInitLevelStart, OnGameInitLevelStart);

        Messenger.RemoveListener(GameMessages.gameLevelPlayerReady, OnGameLevelPlayerReady);

#if USE_GAME_LIB_GAMEVERSES
        Gameverses.GameMessenger<string, Gameverses.GameNetworkAniStates>.RemoveListener(
            Gameverses.GameNetworkPlayerMessages.PlayerAnimation, OnNetworkPlayerAnimation);

        Gameverses.GameMessenger<string, float>.RemoveListener(
            Gameverses.GameNetworkPlayerMessages.PlayerInputAxisHorizontal, OnNetworkPlayerInputAxisHorizontal);

        Gameverses.GameMessenger<string, float>.RemoveListener(
            Gameverses.GameNetworkPlayerMessages.PlayerInputAxisVertical, OnNetworkPlayerInputAxisVertical);

        Gameverses.GameMessenger<string, float>.RemoveListener(
            Gameverses.GameNetworkPlayerMessages.PlayerSpeed, OnNetworkPlayerSpeed);

        Gameverses.GameMessenger<Gameverses.GameNetworkingAction, Vector3, Vector3>.RemoveListener(
            Gameverses.GameNetworkingMessages.ActionEvent, OnNetworkActionEvent);
#endif

        Messenger<GameAudioData>.RemoveListener(GameAudioMessages.eventAudioVolumeChanged, OnAudioVolumeChangeEventHandler);

    }

    void OnAudioVolumeChangeEventHandler(GameAudioData gameAudioData) {

        if (gameAudioData.code == BaseDataObjectKeys.effects) {

            if (currentControllerData == null) {
                return;
            }

            if (currentControllerData.audioObjectFootstepsSource == null) {
                return;
            }

            currentControllerData.audioObjectFootstepsSource.volume = (float)gameAudioData.volume;

        }
        else if (gameAudioData.code == BaseDataObjectKeys.music) {
        }
    }

    public virtual void OnInputAxis(string name, Vector3 axisInput) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (controllerData == null) {
            return;
        }

        //float distance = Math.Abs(currentControllerData.effectWarpEnd - currentControllerData.effectWarpCurrent);

        //bool effectWarpOn = distance < 5 ? false : true;

        // main
        //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

        if (name == InputSystemEvents.inputAxisMove) {

            // INITIAL D-PAD

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (isEntering || isExiting || currentControllerData.effectWarpEnabled) { // || currentControllerData.effectWarpEnabled) {
                return;
            }

            if (currentControllerData.thirdPersonController != null) {

                //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

                if (!axisInput.IsBiggerThanDeadzone(axisDeadZone)) {
                    axisInput.x = 0f;
                    axisInput.y = 0f;
                }

                //if(axisInput.x != 0 || axisInput.y != 0) {
                //Debug.Log("axisInput x:" + axisInput.x + " y:" + axisInput.y);
                //}


                if (axisInput.x != 0 || axisInput.y != 0) {
                    //Debug.Log("axisInput x:" + axisInput.x + " y:" + axisInput.y);
                }

                //if(!GameController.isFingerNavigating) {
                HandleThirdPersonControllerAxis(axisInput);
            }
        }
        else if (name == InputSystemEvents.inputAxisAttack) {

            // SECONDARY D-PAD for DUAL STICK

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (currentControllerData.thirdPersonController != null) {

                //LogUtil.Log("OnInputAxis ATTACK:" + name + "input:" + axisInput);

                if (!axisInput.IsBiggerThanDeadzone(axisDeadZone)) {
                    axisInput.x = 0f;
                    axisInput.y = 0f;
                }

                currentControllerData.thirdPersonController.horizontalInput2 = axisInput.x;
                currentControllerData.thirdPersonController.verticalInput2 = axisInput.y;

            }
        }
        else if (name == InputSystemEvents.inputAxisMoveHorizontal) {

            // INITIAL D-PAD ONLY FOR HORIZONTAL MOVEMENT

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (currentControllerData.thirdPersonController != null) {

                //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

                if (axisInput.IsBiggerThanDeadzone(axisDeadZone)) {

                    currentControllerData.thirdPersonController.horizontalInput = axisInput.x;
                    currentControllerData.thirdPersonController.verticalInput = 0f;//currentControllerData.thirdPersonController.verticalInput;
                }

                if (axisInput.y > .7f) {
                    //LogUtil.Log("axisInput.y:" + axisInput.y);
                    Jump();
                }
                else {
                    JumpStop();
                }

            }
        }
        else if (name == InputSystemEvents.inputAxisMoveVertical) {

            // INITIAL D-PAD ONLY FOR VERTICAL MOVEMENT

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (currentControllerData.thirdPersonController != null) {

                if (axisInput.IsBiggerThanDeadzone(axisDeadZone)) {
                    //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);
                    currentControllerData.thirdPersonController.horizontalInput = 0f;//axisInput.x;
                    currentControllerData.thirdPersonController.verticalInput = axisInput.y;
                }
            }
        }
        else if (name == InputSystemEvents.inputAxisAttack2DSide2) {

            // INITIAL D-PAD ONLY FOR SIDE SCROLLER ATTACK 2 

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (currentControllerData.thirdPersonController != null) {

                //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

                //currentControllerData.thirdPersonController.horizontalInput = axisInput.x;
                //currentControllerData.thirdPersonController.verticalInput = 0f;

                if (axisInput.IsBiggerThanDeadzone(axisDeadZone)) {

                    if (controllerState == GamePlayerControllerState.ControllerPlayer) {
                        gamePlayerModelHolderModel
                                .transform.LookAt(-Vector3.zero.WithX(axisInput.x).WithY(axisInput.y));
                    }
                }
                else {
                    //GameController.CurrentGamePlayerController.gamePlayerModel.transform.rotation
                    //       = Quaternion.Euler(Vector3.zero);
                }


            }
        }
        else if (name == InputSystemEvents.inputAxisAttack2DSide) {

            // INITIAL D-PAD ONLY FOR SIDE SCROLLER ATTACK 1

            //LogUtil.Log("OnInputAxis:" + name + "input:" + axisInput);

            if (currentControllerData.thirdPersonController != null) {

                if (axisInput.IsBiggerThanDeadzone(axisDeadZone)) {
                    //LogUtil.Log("OnInputAxis ATTACK:" + name + "input:" + axisInput);

                    currentControllerData.thirdPersonController.horizontalInput2 = -axisInput.x;
                    currentControllerData.thirdPersonController.verticalInput2 = 0f;//axisInput.y;

                    //UpdateAim(axisInput.x, axisInput.y);
                }
            }
        }
    }

    public virtual void HandleThirdPersonControllerAxis(Vector3 axisInput) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        // Belt and braces on the hottest path in the game. mountData is constructed at its
        // declaration now, so this should never be null -- but this method runs on EVERY
        // input-axis broadcast, and when it did throw, the cost was not one exception: it was
        // ~438 exception stringifications per frame and 87% of all gameplay allocation. A null
        // check is free; rebuilding a stack trace several hundred times a frame is not.
        if (currentControllerData.mountData != null
            && currentControllerData.mountData.isMountedVehicle) {

            currentControllerData.mountData.SetMountVehicleAxis(axisInput.x, axisInput.y);
        }
        else if (currentControllerData.thirdPersonController != null) {

            currentControllerData.thirdPersonController.horizontalInput = axisInput.x;
            currentControllerData.thirdPersonController.verticalInput = axisInput.y;

            //if(axisInput.x != 0 && axisInput.y != 0) {
            //    Debug.Log("HandleThirdPersonControllerAxis: axisInput.x:" + axisInput.x + " axisInput.y:" + axisInput.y);
            //}
        }
    }

    public virtual void SetThirdPersonControllerAxisAlt(Vector3 axisInput) {

    }

#if USE_GAME_LIB_GAMEVERSES
    public virtual void OnNetworkActionEvent(Gameverses.GameNetworkingAction actionEvent, Vector3 pos, Vector3 direction) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (actionEvent.uuidOwner == uniqueId) {
            AnimatePlayer(actionEvent.code);
        }
    }

    public virtual void OnNetworkPlayerAnimation(string uid, Gameverses.GameNetworkAniStates aniState) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (uniqueId == uid && !isMe) {
            if (currentControllerData.lastNetworkAniState != currentControllerData.currentNetworkAniState) {
                currentControllerData.lastNetworkAniState = currentControllerData.currentNetworkAniState;

                if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.walk) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.run) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.attack1) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.attack2) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.death) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.skill1) {

                }
                else if (currentControllerData.currentNetworkAniState == Gameverses.GameNetworkAniStates.skill2) {

                }
            }
        }
    }

    public virtual void OnNetworkPlayerInputAxisHorizontal(string uid, float horizontalInput) {
        if (uniqueId == uid && !isMe) {
            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.horizontalInput = horizontalInput;
            }
        }
    }

    public virtual void OnNetworkPlayerInputAxisVertical(string uid, float verticalInput) {
        if (uniqueId == uid && !isMe) {
            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.verticalInput = verticalInput;
            }
        }
    }

    public virtual void OnNetworkPlayerSpeed(string uid, float speed) {
        if (uniqueId == uid && !isMe) {
            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.moveSpeed = speed;
            }
        }
    }
#endif

    public override void OnInputDown(InputTouchInfo touchInfo) {
        LogUtil.Log("OnInputDown GameActor");

    }

    public virtual void OnGameLevelStart(string levelCode) {
        // Button pressed to run game after load

        if (IsPlayerControlled) {
            //GamePlayerModelHolderEaseOut(5, .1f, 0);
            //GamePlayerModelHolderEaseIn(0, 1, .2f);
        }
    }

    public virtual void OnGameInitLevelStart(string levelCode) {
        // Button pressed to run game after load

        //if(IsPlayerControlled) {
        GamePlayerModelHolderEaseStartByType();
        //}
    }

    public virtual void OnGameLevelPlayerReady() {

        if (IsPlayerControlled) {
            LoadPlayerReadyState();
        }
    }

    // ------------------------------------------------------------------------
    // DATA

    public virtual void SetRuntimeData(GamePlayerRuntimeData data) {
        if (data == null) {
            data = new GamePlayerRuntimeData();
        }

        runtimeData = data;

        // TODO sync if needed... to update 
        // runtime expensive states that can't be polled.
    }

    public virtual void SetControllerData(GamePlayerControllerData data) {
        if (data == null) {
            data = new GamePlayerControllerData();
        }

        controllerData = data;

        // TODO sync if needed... to update 
        // runtime expensive states that can't be polled.
    }

    public virtual void SetItemsData(GamePlayerItemsData data) {
        if (data == null) {
            data = new GamePlayerItemsData();
        }

        itemsData = data;

        // TODO sync if needed... to update 
        // runtime expensive states that can't be polled.
    }

    // ------------------------------------------------------------------------

    public virtual void Init(
        GamePlayerControllerState controllerStateTo,
        GamePlayerContextState contextStateTo, bool overrideLoading = false) {


        if (overrideLoading) {
            StopAllCoroutines();
            currentControllerData.loadingCharacter = false;

            //Debug.Log("GameCharacter:Init:" +
            //" overrideLoading:" +
            //overrideLoading);

            //Debug.Log("GameCharacter:Init:" +
            //" currentControllerData.loadingCharacter:" +
            //currentControllerData.loadingCharacter);

        }

        SetUp(controllerStateTo, contextStateTo);

    }

    // ------------------------------------------------------------------------
    // SPEED

    public virtual float gamePlayerMoveSpeed {
        get {
            return GamePlayerMoveSpeedGet();
        }
        set {
            GamePlayerMoveSpeedSet(value);
        }
    }

    public virtual void GamePlayerMoveSpeedSet(float moveSpeedTo) {

        if (currentControllerData.thirdPersonController != null) {
            controllerData.thirdPersonController.SetSpeed(moveSpeedTo);
        }
    }

    public virtual float GamePlayerMoveSpeedGet() {

        float currentSpeed = 0f;

        if (controllerData == null) {
            return currentSpeed;
        }

        if (currentControllerData.thirdPersonController != null) {
            currentSpeed = currentControllerData.thirdPersonController.GetSpeed();
        }

        if (contextState == GamePlayerContextState.ContextFollowAgent
            || contextState == GamePlayerContextState.ContextFollowAgentAttack
            || contextState == GamePlayerContextState.ContextRandom) {

            if (currentControllerData.navMeshAgent != null) {

                if (currentControllerData.navMeshAgent.enabled) {
                    //currentSpeed = navAgent.velocity.magnitude + 20;

                    if (currentControllerData.navMeshAgent.velocity.magnitude > 0f) {
                        currentSpeed = 15f;
                    }
                    else {
                        currentSpeed = 0;
                    }

                    if (currentControllerData.navMeshAgent.remainingDistance <
                        currentControllerData.navMeshAgent.stoppingDistance + 1) {
                        currentSpeed = 0;
                    }

                    if (currentSpeed <
                        currentControllerData.navMeshAgent.speed) {
                        //currentSpeed = 0;
                    }
                }
            }
        }

        return currentSpeed;
    }

    // ------------------------------------------------------------------------
    // REWARDS / ITEMS

    public virtual void HandleItemStateGoalFly(double val) {

        // TODO add item multi collect here

        //if(runtimeData.goalFly > 0) {
        //    return; // only one fly at a time for now...
        //}

        if (runtimeData.goalFly > 0 && val > 0) {
            return;
        }

        runtimeData.goalFly += val;
        runtimeData.goalFly = (double)Mathf.Clamp((float)runtimeData.goalFly, 0f, 5f);
    }

    public virtual void HandleItemStateCurrency(double val) {

        runtimeData.coins += val;

        if (GameController.IsGameplayWorldTypeStationary()) {
            SpeedUp(Vector3.zero.WithZ(.10f));
        }
    }

    public virtual void HandleItemStateSpecial(double val) {

        runtimeData.specials += val;

        if (GameController.IsGameplayWorldTypeStationary()) {
            SpeedUp(Vector3.zero.WithZ(.5f));
        }
    }

    public virtual void HandleItemStateScore(double val) {

        runtimeData.score += val;
    }

    public virtual void HandleItemStateScores(double val) {

        runtimeData.scores += val;
    }

    public virtual void HandleItemStateHitCount(double val) {
        runtimeData.hitCount += val;
    }

    public virtual void HandleItemStateHealth(double val) {
        HandleItemStateHitCount(-1);
        runtimeData.health += (float)val;
    }

    public virtual void HandleItemStateSpeedModifier(double val, double duration) {
        currentControllerData.modifierItemSpeedCurrent *= (float)val;
        currentControllerData.modifierItemSpeedLerpTime = (float)duration;

        currentControllerData.modifierItemSpeedLerp = 0f;
    }

    public virtual void HandleItemStateScaleModifier(double val, double duration) {
        currentControllerData.modifierItemScaleCurrent *= (float)val;
        currentControllerData.modifierItemScaleLerpTime = (float)duration;

        currentControllerData.modifierItemScaleLerp = 0f;

        ////Debug.Log("HandleItemStateScaleModifier::" + " val:" + val + " duration:" + duration);
        ////Debug.Log("HandleItemStateScaleModifier::" + " currentControllerData.modifierItemScaleCurrent:" + currentControllerData.modifierItemScaleCurrent);
        ////Debug.Log("HandleItemStateScaleModifier::" + " currentControllerData.modifierItemScaleLerpTime:" + currentControllerData.modifierItemScaleLerpTime);
        ////Debug.Log("HandleItemStateScaleModifier::" + " currentControllerData.modifierItemScaleLerp:" + currentControllerData.modifierItemScaleLerp);
    }

    public virtual void HandleItemStateFlyModifier(double val, double duration) {
        currentControllerData.modifierItemFlyCurrent *= (float)val;
        currentControllerData.modifierItemFlyLerpTime = (float)duration;

        currentControllerData.modifierItemFlyLerp = 0f;

        ////Debug.Log("HandleItemStateFlyModifier::" + " val:" + val + " duration:" + duration);
        ////Debug.Log("HandleItemStateFlyModifier::" + " currentControllerData.modifierItemFlyCurrent:" + currentControllerData.modifierItemFlyCurrent);
        ////Debug.Log("HandleItemStateFlyModifier::" + " currentControllerData.modifierItemFlyLerpTime:" + currentControllerData.modifierItemFlyLerpTime);
        ////Debug.Log("HandleItemStateFlyModifier::" + " currentControllerData.modifierItemFlyLerp:" + currentControllerData.modifierItemFlyLerp);
    }

    public virtual void HandleItemUse(GameItem gameItem) {

        GameDataObjectItem data = gameItem.data;

        if (data == null) {
            return;
        }

        //Messenger.Broadcast(GameMessages.gameActionItem)

        float modifier = 1f;

        GameDataItemRPG rpg = new GameDataItemRPG();

        if (data.HasRPGs()) {
            rpg = data.GetRPG();

            ////Debug.Log("HandleItemUse::" + " rpg:" + rpg.ToJson());

            HandleItemStateSpeedModifier(rpg.speed, rpg.duration);
            HandleItemStateScaleModifier(rpg.scale, rpg.duration);
            HandleItemStateFlyModifier(rpg.fly, rpg.duration);
        }

        // rewards

        if (data.HasRewards()) {

            List<GameDataItemReward> items = data.rewards;

            bool broadcastEvent = false;
            object broadcastVal = null;

            foreach (GameDataItemReward item in items) {

                broadcastEvent = false;
                broadcastVal = null;

                if (item.val == null) {
                    continue;
                }

                if (item.type.IsEqualLowercase(GameDataItemReward.xp)) {

                    double val = item.valDouble * modifier;

                    GamePlayerProgress.SetStatXP(val);

                    GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressXP(val);

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.currency)) {

                    double val = item.valDouble * modifier;

                    GamePlayerProgress.SetStatCoins(val);
                    GamePlayerProgress.SetStatCoinsPickup(val);

                    HandleItemStateCurrency(val);

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.health)) {

                    double val = item.valDouble * modifier;

                    HandleItemStateHealth(val);

                    GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressEnergy(val); // refill
                    GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressHealth(val); // refill                        

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.weapon)) {

                    double val = item.valDouble * modifier;

                    //GamePlayerProgress.SetStatCoins(val);
                    //GamePlayerProgress.SetStatCoinsPickup(val);     

                    //HandleItemStateCurrency(val);

                    GameController.CurrentGamePlayerController.LoadWeapon(item.code);//.LoadWeaponNext();

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.goalFly)) {

                    double val = item.valDouble * modifier;

                    HandleItemStateGoalFly(val);

                    GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressEnergy(val); // refill
                    GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressHealth(val); // refill                        

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.letter)) {

                    string val = item.valString;

                    GamePlayerProgress.SetStatLetters(1);

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.specials)) {

                    double val = item.valDouble;

                    GamePlayerProgress.SetStatSpecials(val);

                    HandleItemStateSpecial(val);

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.score)) {

                    double val = item.valDouble;

                    GamePlayerProgress.SetStatScore(val);

                    HandleItemStateScore(val);

                    broadcastEvent = true;
                    broadcastVal = val;
                }
                else if (item.type.IsEqualLowercase(GameDataItemReward.scores)) {

                    double val = item.valDouble;

                    GamePlayerProgress.SetStatScores(val);

                    HandleItemStateScores(val);

                    broadcastEvent = true;
                    broadcastVal = val;
                }

                if (broadcastEvent) {
                    Messenger<string, string, object>.Broadcast(GameMessages.gameActionItem, gameItem.code, item.type, broadcastVal);
                }

            }
        }

        // sounds

        GameAudio.PlayEffect(GameAudioEffects.audio_effect_ui_button_1);

        if (data.HasSounds()) {

            data.PlaySoundType(GameDataActionKeys.reward);
        }
    }

    // ------------------------------------------------------------------------
    // EFFECTS

    // LINE RENDERERS

    public virtual void PlayerEffectTrailGroundFadeIn() {

        TweenUtil.FadeToObject(gamePlayerTrailGround, 1f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerTrailGround,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 1f);
    }

    public virtual void PlayerEffectTrailGroundFadeOut() {

        TweenUtil.FadeToObject(gamePlayerTrailGround, 0f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerTrailGround,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 0f);
    }

    public virtual void PlayerEffectTrailBoostFadeIn() {

        TweenUtil.FadeToObject(gamePlayerTrailBoost, 1f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerTrailBoost,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 1f);
    }

    public virtual void PlayerEffectTrailBoostFadeOut() {

        TweenUtil.FadeToObject(gamePlayerTrailBoost, 0f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerTrailBoost,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 0f);
    }

    public virtual bool CheckTrailRendererBoost() {
        if (currentControllerData.trailRendererBoost == null && gamePlayerTrailBoost != null) {
            currentControllerData.trailRendererBoost = gamePlayerTrailBoost.Get<TrailRenderer>();
            return true;
        }
        return false;
    }

    public virtual bool CheckTrailRendererGround() {
        if (currentControllerData.trailRendererGround == null && gamePlayerTrailGround != null) {
            currentControllerData.trailRendererGround = gamePlayerTrailGround.Get<TrailRenderer>();
            return true;
        }
        return false;
    }

    public virtual void PlayerEffectTrailBoostTime(float time) {
        if (gamePlayerTrailBoost != null) {
            CheckTrailRendererBoost();

            if (currentControllerData.trailRendererBoost != null) {
                currentControllerData.trailRendererBoost.time = time;
            }
        }
    }

    public virtual void PlayerEffectTrailGroundTime(float time) {
        if (gamePlayerTrailGround != null) {
            CheckTrailRendererGround();

            if (currentControllerData.trailRendererGround != null) {
                currentControllerData.trailRendererGround.time = time;
            }
        }
    }

    public virtual void HandlePlayerEffectTrailGroundTick() {
        if (gamePlayerTrailGround != null) {

            // UPDATE color randomly
            // TODO add other conditions to get colors, health, power etc
            // Currently randomize player colors for effect

            CheckTrailRendererGround();

            if (currentControllerData.trailRendererGround != null) {

                //Color colorTo = GameCustomController.GetRandomizedColorFromContextEffects();
                //currentControllerData.trailRendererGround.gameObject.ColorTo(colorTo, 1f, 0f);
            }
        }
    }

    public virtual void HandlePlayerEffectTrailBoostTick() {
        if (gamePlayerTrailBoost != null) {

            // UPDATE color randomly
            // TODO add other conditions to get colors, health, power etc
            // Currently randomize player colors for effect

            CheckTrailRendererBoost();

            if (gamePlayerTrailBoost != null) {

                //Color colorTo = GameCustomController.GetRandomizedColorFromContextEffects();
                //currentControllerData.trailRendererBoost.gameObject.ColorTo(colorTo, 1f, 0f);
            }
        }
    }

    // ------------------------------------------------------------------------
    // EFFECTS ACTION

    public virtual void PlayEffectHit() {

        if (gamePlayerEffectHit != null) {
            gamePlayerEffectHit.PlayParticleSystem(true);
            ;
        }
    }

    // ------------------------------------------------------------------------
    // EFFECTS FOLLOW - GROUND/BACK/HEAD ETC

    public bool playerEffectsGroundShow {
        get {

            if (FPSDisplay.isUnder20FPS) {
                return false;
            }

            return true;
        }
    }

    public virtual void PlayerEffectsGroundFadeIn() {

        if (!playerEffectsGroundShow) {
            return;
        }

        TweenUtil.FadeToObject(gamePlayerEffectsGround, 1f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerEffectsGround,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 1f);
    }

    public virtual void PlayerEffectsGroundFadeOut() {

        if (!playerEffectsGroundShow) {
            return;
        }

        TweenUtil.FadeToObject(gamePlayerEffectsGround, 0f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerEffectsGround,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 0f);
    }

    public virtual void PlayerEffectEffectsBoostFadeIn() {

        TweenUtil.FadeToObject(gamePlayerEffectsBoost, 1f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerEffectsBoost,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 1f);
    }

    public virtual void PlayerEffectEffectsBoostFadeOut() {

        TweenUtil.FadeToObject(gamePlayerEffectsBoost, 0f, 1f, .5f);

        //UITweenerUtil.FadeTo(gamePlayerEffectsBoost,
        //    UITweener.Method.Linear, UITweener.Style.Once, 1f, .5f, 0f);
    }

    public virtual void PlayerEffectsBoostTime(float time) {
        if (gamePlayerEffectsBoost != null) {
            gamePlayerEffectsBoost.SetParticleSystemEmissionRate(time, true);
        }
    }

    public virtual void PlayerEffectsGroundTime(float time) {

        if (!playerEffectsGroundShow) {
            return;
        }

        if (gamePlayerEffectsGround != null) {
            gamePlayerEffectsGround.SetParticleSystemEmissionRate(time, true);
        }
    }

    public virtual void HandlePlayerEffectsObjectTick(
        ref GameObject effectsObject,
        ref Color colorCurrent,
        ref Color colorLast,
        ref float lastTime,
        float speed,
        float alpha = 1.0f) {

        // UPDATE color randomly
        // TODO add other conditions to get colors, health, power etc
        // Currently randomize player colors for effect

        currentControllerData.updateTimeHandlePlayerEffectsObjectTick = 0;
        currentControllerData.immediateHandlePlayerEffectsObjectTick = lastTime < 0 ? true : false;


        if (lastTime < 5 && lastTime >= 0) {
            lastTime += Time.deltaTime;
        }
        else {
            lastTime = 0;
            colorCurrent =
                GameCustomController.GetRandomizedColorFromContextEffects();
        }

        if (currentControllerData.immediateHandlePlayerEffectsObjectTick) {
            currentControllerData.updateTimeHandlePlayerEffectsObjectTick = 1;
        }
        else {
            currentControllerData.updateTimeHandlePlayerEffectsObjectTick = lastTime / speed;
        }

        colorCurrent.a = alpha;
        colorLast.a = alpha;

        colorLast =
            Color.Lerp(colorLast,
            colorCurrent,
            currentControllerData.updateTimeHandlePlayerEffectsObjectTick);

        effectsObject.SetParticleSystemStartColor(colorLast, true);
    }

    public virtual void HandlePlayerEffectsTick() {

        //if (currentControllerData.lastPlayerEffectsTrailUpdate + 4 < Time.time) {
        //currentControllerData.lastPlayerEffectsTrailUpdate = Time.time;
        //HandlePlayerEffectTrailBoostTick();            
        //HandlePlayerEffectTrailGroundTick();  
        //}

        HandlePlayerEffectsGroundTick();
        HandlePlayerEffectsBoostTick();
        HandlePlayerEffectsIndicatorTick();
    }

    public virtual void HandlePlayerEffectsGroundTick() {

        if (!playerEffectsGroundShow) {
            return;
        }

        if (gamePlayerEffectsGround != null) {

            HandlePlayerEffectsObjectTick(ref gamePlayerEffectsGround,
                ref currentControllerData.gamePlayerEffectsGroundColorCurrent,
                ref currentControllerData.gamePlayerEffectsGroundColorLast,
                ref currentControllerData.lastPlayerEffectsGroundUpdate,
                5, .95f);
        }
    }

    public virtual void HandlePlayerEffectsBoostTick() {
        if (gamePlayerEffectsBoost != null) {

            HandlePlayerEffectsObjectTick(ref gamePlayerEffectsBoost,
                ref currentControllerData.gamePlayerEffectsBoostColorCurrent,
                ref currentControllerData.gamePlayerEffectsBoostColorLast,
                ref currentControllerData.lastPlayerEffectsBoostUpdate,
                3, .3f);
        }
    }

    public virtual void HandlePlayerEffectsIndicatorTick() {
        if (gamePlayerShadow != null) {

            HandlePlayerEffectsObjectTick(ref gamePlayerShadow,
                ref currentControllerData.gamePlayerEffectsIndicatorColorCurrent,
                ref currentControllerData.gamePlayerEffectsIndicatorColorLast,
                ref currentControllerData.lastPlayerEffectsIndicatorUpdate,
                3,
                .3f);
        }
    }

    // ------------------------------------------------------------------------
    // ACTOR ENTERING/EXITING

    void GamePlayerModelActorEnteringSet(float delay, bool val) {
        StartCoroutine(GamePlayerModelActorEnteringSetCo(delay, val));
    }

    IEnumerator GamePlayerModelActorEnteringSetCo(float delay, bool val) {
        yield return new WaitForSeconds(delay);

        currentControllerData.actorEntering = val;
    }

    public virtual void GamePlayerModelHolderEase(float height = 0, float time = .5f, float delay = 0) {

        // Gameplay object (not NGUI UI): explicit internal backend so coexistence
        // routing never attaches NGUI tweener components to actor transforms.
        TweenMeta easeMeta = TweenUtil.GetMetaDefault(
            TweenLib.internalEasing, gamePlayerModelHolder, time, delay, true,
            TweenCoord.local, TweenEaseType.quadEaseInOut, TweenLoopType.once);

        TweenUtil.MoveToObject(
            easeMeta, gamePlayerModelHolder.transform.localPosition.WithY(height));
    }

    public virtual void GamePlayerModelHolderEaseIn(float height = 0, float time = .5f, float delay = .1f) {

        //if(IsPlayerControlled || IsSidekickControlled) {
        PlayerEffectWarpFadeOut();
        //}

        GamePlayerModelHolderEase(height, time, delay);

        GamePlayerModelActorEnteringSet(delay, false);
    }

    public virtual void GamePlayerModelHolderEaseOut(float height = 0, float time = .5f, float delay = 0) {

        //if(IsPlayerControlled || IsSidekickControlled) {
        PlayerEffectWarpFadeIn();
        //}

        GamePlayerModelHolderEase(height, time, delay);
    }

    public virtual void GamePlayerModelHolderEaseStartByType() {

        if (GameController.IsGameplayTypeRunner()) {

            GamePlayerModelHolderEaseOut(5f, .1f, 0f);

            if (!IsPlayerControlled) {
                GamePlayerModelHolderEaseIn(0, .3f, .3f);
            }
        }
        else if (GameController.IsGameplayTypeDasher()) {

            GamePlayerModelHolderEaseOut(10f, .1f, 0f);

            if (!IsPlayerControlled) {
                GamePlayerModelHolderEaseIn(0, .1f, 0f);
            }

            HandlePlayerEffectWarpAnimateStart();
        }
    }

    public virtual void GamePlayerModelHolderEaseReadyByType() {

        if (GameController.IsGameplayTypeRunner()) {
            //if(IsPlayerControlled) {
            GamePlayerModelHolderEaseIn(0, .3f, .3f);
            //}
        }
        else if (GameController.IsGameplayTypeDasher()) {
            //if(IsPlayerControlled) {
            GamePlayerModelHolderEaseIn(0, 1f, 1f);
            //}

            HandlePlayerEffectWarpAnimateStart();
        }
    }

    public virtual void GamePlayerModelHolderEaseEndByType() {

        if (GameController.IsGameplayTypeRunner()) {

            GamePlayerModelHolderEaseOut(0, .1f, 0);
        }
        else if (GameController.IsGameplayTypeDasher()) {

            GamePlayerModelHolderEaseOut(10, 1f, 0);
        }
    }

    // ------------------------------------------------------------------------
    // WARP

    public virtual void PlayerEffectWarpFadeOut() {

        PlayerEffectWarpAnimate(200, 0);
    }

    public virtual void PlayerEffectWarpFadeIn() {

        PlayerEffectWarpAnimate(0, 200);
    }

    public virtual void PlayerEffectWarpAnimate(float fromEmission, float toEmission) {
        currentControllerData.effectWarpStart = fromEmission;
        currentControllerData.effectWarpEnd = toEmission;
        currentControllerData.effectWarpEnabled = true;
    }

    public virtual void HandlePlayerEffectWarpAnimateTick() {

        if (IsAgentControlled) {
            return;
        }

        if (currentControllerData.effectWarpEnabled) {

            float fadeSpeed = currentControllerData.effectWarpFadeSpeed;

            currentControllerData.effectWarpPosition = gameObject.transform.position;

            if (!IsPlayerControlled) {
                fadeSpeed = currentControllerData.effectWarpFadeSpeed * 1.5f;
            }

            if (currentControllerData.effectWarpCurrent < currentControllerData.effectWarpEnd
                && currentControllerData.effectWarpStart < currentControllerData.effectWarpEnd) {
                currentControllerData.effectWarpCurrent += (Time.deltaTime * fadeSpeed);
                SetPlayerEffectWarp(currentControllerData.effectWarpCurrent);
                //Debug.Log("HandlePlayerEffectWarpAnimateTick:LESSTHAN" +
                //    " currentControllerData.effectWarpCurrent: " + currentControllerData.effectWarpCurrent +
                //    " currentControllerData.effectWarpStart:" + currentControllerData.effectWarpStart +
                //    " currentControllerData.effectWarpEnd:" + currentControllerData.effectWarpEnd);
            }
            else if (currentControllerData.effectWarpCurrent > currentControllerData.effectWarpEnd
                && currentControllerData.effectWarpStart > currentControllerData.effectWarpEnd) {
                currentControllerData.effectWarpCurrent -= (Time.deltaTime * fadeSpeed);
                SetPlayerEffectWarp(currentControllerData.effectWarpCurrent);
                //Debug.Log("HandlePlayerEffectWarpAnimateTick:GREATERTHAN" +
                //    " currentControllerData.effectWarpCurrent: " + currentControllerData.effectWarpCurrent +
                //    " currentControllerData.effectWarpStart:" + currentControllerData.effectWarpStart +
                //    " currentControllerData.effectWarpEnd:" + currentControllerData.effectWarpEnd);
            }
            else {
                // Finished -- including a warp asked to animate to where it already is (current ==
                // end). Keeping the flag set there latched it for good, and effectWarpEnabled blocks
                // move input and locks rotation.
                currentControllerData.effectWarpEnabled = false;
                currentControllerData.effectWarpCurrent = currentControllerData.effectWarpEnd;
                SetPlayerEffectWarp(currentControllerData.effectWarpCurrent);
                //Debug.Log("HandlePlayerEffectWarpAnimateTick:FINALIZE" +
                //    " currentControllerData.effectWarpCurrent: " + currentControllerData.effectWarpCurrent +
                //    " currentControllerData.effectWarpStart:" + currentControllerData.effectWarpStart +
                //    " currentControllerData.effectWarpEnd:" + currentControllerData.effectWarpEnd);
            }

            // LOCK ROTATION AND POSITIONING WHEN BEAMING

            //if(currentControllerData.effectWarpEnabled) {

            if (currentControllerData.effectWarpEnabled) {

                gameObject.transform.localRotation =
                    Quaternion.Euler(
                        Vector3.zero.WithY(gameObject.transform.localRotation.eulerAngles.y));
                //* Time.deltaTime);

                gameObject.transform.rotation =
                    Quaternion.Euler(
                        Vector3.zero.WithY(gameObject.transform.rotation.eulerAngles.y));
                //* Time.deltaTime);

                //gameObject.transform.position =
                //        Vector3.zero.WithY(currentControllerData.effectWarpPosition.y);
                //* Time.deltaTime;


            }

            //}
        }
    }

    public virtual void HandlePlayerEffectWarpAnimateStart() {
        if (!IsPlayerControlled) {
            currentControllerData.effectWarpEnabled = false;
            currentControllerData.effectWarpStart = 0;
            currentControllerData.effectWarpEnd = 0;
            currentControllerData.effectWarpCurrent = 0;
            SetPlayerEffectWarp(0);
        }
    }

    public virtual void SetPlayerEffectWarp(float rate) {
        if (gamePlayerEffectWarp != null) {

            if (gamePlayerEffectWarp.GetEmissionRate() == rate) {
                return;
            }

            if (rate > 0
                && !gamePlayerEffectWarp.isPlaying) {
                gamePlayerEffectWarp.Play();
            }
            else if (rate <= 0
                     && gamePlayerEffectWarp.isPlaying) {
                gamePlayerEffectWarp.Stop();
            }

            gamePlayerEffectWarp.SetEmissionRate(rate);
        }
    }

    public virtual void ShowPlayerEffectWarp() {
        if (gamePlayerEffectWarp != null) {
            SetPlayerEffectWarp(200);
        }
    }

    public virtual void HidePlayerEffectWarp() {
        if (gamePlayerEffectWarp != null) {
            SetPlayerEffectWarp(0);
        }
    }

    // ------------------------------------------------------------------------
    // PLAYER SHADOW + EFFECTS

    public virtual void ShowPlayerShadow() {
        if (gamePlayerShadow != null) {
            gamePlayerShadow.Show();
        }
    }

    public virtual void HidePlayerShadow() {
        if (gamePlayerShadow != null) {
            gamePlayerShadow.Hide();
        }
    }

    public virtual void ShowPlayerSpawner() {
        if (gamePlayerSpawner != null) {
            gamePlayerSpawner.Show();
        }
    }

    public virtual void HidePlayerSpawner() {
        if (gamePlayerSpawner != null) {
            gamePlayerSpawner.Hide();
        }
    }

    // ------------------------------------------------------------------------
    // PLAYER CIRCLE INDICATOR GROUND

    public virtual void ShowPlayerEffectCircleFollow() {
        if (gamePlayerEffectCircleFollow != null) {
            gamePlayerEffectCircleFollow.Play();
        }
    }

    public virtual void HidePlayerEffectCircleFollow() {
        if (gamePlayerEffectCircleFollow != null) {
            gamePlayerEffectCircleFollow.Pause();
        }
    }

    public virtual void ShowPlayerEffectCircle() {
        if (gamePlayerEffectCircle != null) {
            gamePlayerEffectCircle.Play();
        }
    }

    public virtual void HidePlayerEffectCircle() {
        if (gamePlayerEffectCircle != null) {
            gamePlayerEffectCircle.Pause();
        }
    }

    public virtual void ShowPlayerEffectCircleStars() {
        if (gamePlayerEffectCircleStars != null) {
            gamePlayerEffectCircleStars.Play();
        }
    }

    public virtual void HidePlayerEffectCircleStars() {
        if (gamePlayerEffectCircleStars != null) {
            gamePlayerEffectCircleStars.Pause();
        }
    }

    // ------------------------------------------------------------------------
    // RUNTIME STATES

    public virtual void HandlePlayerAliveState() {

        if (currentControllerData.lastCharacterLoadedCheck + 1 < Time.time) {
            currentControllerData.lastCharacterLoadedCheck = Time.time;

            if (!isCharacterLoaded) {
                //LoadCharacter(characterCode);
            }
        }

        if (runtimeData.health <= 0f) {
            Die();
        }

        //UpdatePhysicsState();
    }

    public virtual void HandlePlayerAliveStateLate() {

        //UpdatePhysicsState();
    }

    public virtual void HandlePlayerAliveStateFixed() {
        //UpdatePhysicsState();
    }

    public virtual void HandlePlayerInactionState() {

        if (!IsPlayerControlled) {
            return;
        }

        // update player controlled players to look at player and animate it inactive

        bool update = false;

        if (controllerData != null) {

            if (currentControllerData.lastIdleActions + UnityEngine.Random.Range(3, 7) < Time.time) {

                currentControllerData.lastIdleActions = Time.time;

                if (currentControllerData.thirdPersonController != null) {

                    if (currentControllerData.thirdPersonController.GetSpeed() == 0f) {
                        update = true;
                    }
                }
            }

            if (!update) {
                return;
            }
        }

        // Look at camera

        // TODO set default
        //OnInputAxis(GameTouchInputAxis.inputAxisMove, Vector3.zero.WithY(-1));

        Idle();
    }

    // ------------------------------------------------------------------------
    // CHARACTER

    public virtual bool isMe {
        get {
            if (uniqueId == UniqueUtil.Instance.currentUniqueId) {
                return true;
            }
            return false;
        }
    }

    public virtual bool isDead {
        get {
            return !isAlive;
        }
    }

    public virtual bool isAlive {
        get {

            bool hasHealth = runtimeData.health > 0f;

            bool notDying = true;

            if (currentControllerData != null) {
                notDying = !currentControllerData.dying;
            }

            return hasHealth && notDying ? true : false;
        }
    }

    public virtual bool isExiting {
        get {

            bool exiting = true;

            if (currentControllerData != null) {
                exiting = currentControllerData.actorExiting;
            }

            return exiting;
        }
    }

    public virtual bool isEntering {
        get {

            bool entering = true;

            if (currentControllerData != null) {
                entering = currentControllerData.actorEntering;
            }

            return entering;
        }
    }

    public virtual bool IsPlayerControlled {
        get {
            if (IsPlayerControlledState
                || uniqueId == UniqueUtil.Instance.currentUniqueId) {
                return true;
            }
            return false;
        }
    }

    // Player controlled by controller/context state only, ignoring uniqueId.
    // Actors are pooled and the player shares the GamePlayerObject prefab with
    // agents, so a recycled instance can still carry the local player's
    // uniqueId. Identity must be decided from state, or that instance stays
    // flagged as the player for its whole next life.

    public virtual bool IsPlayerControlledState {
        get {
            if (controllerState == GamePlayerControllerState.ControllerPlayer
                || contextState == GamePlayerContextState.ContextInput
                || contextState == GamePlayerContextState.ContextInputVehicle
                || contextState == GamePlayerContextState.ContextFollowInput) {
                return true;
            }
            return false;
        }
    }

    public virtual bool IsSidekickControlled {
        get {
            return IsSidekickState();
        }
    }

    public virtual bool IsAssetControlled {
        get {
            return IsAssetState();
        }
    }

    public virtual bool IsAgentControlled {
        get {
            return IsAgentState();
        }
    }

    public virtual bool IsSidekickState() {
        if (controllerState == GamePlayerControllerState.ControllerSidekick) {
            return true;
        }
        return false;
    }

    public virtual bool IsAssetState() {
        if (controllerState == GamePlayerControllerState.ControllerAsset) {
            return true;
        }
        return false;
    }

    public virtual bool IsAgentState() {
        if (controllerState == GamePlayerControllerState.ControllerAgent) {
            return true;
        }
        return false;
    }

    public virtual bool IsPlayerState() {
        if (controllerState == GamePlayerControllerState.ControllerPlayer) {
            return true;
        }
        return false;
    }

    public virtual bool IsNetworkPlayerState() {
        if (controllerState == GamePlayerControllerState.ControllerNetwork) {
            return true;
        }
        return false;
    }

    public virtual bool IsUIState() {
        if (controllerState == GamePlayerControllerState.ControllerUI) {
            return true;
        }
        return false;
    }

    public virtual void ChangePlayerState(GamePlayerControllerState controllerStateTo) {
        StartCoroutine(ChangePlayerStateCo(controllerStateTo));
    }

    public virtual IEnumerator ChangePlayerStateCo(GamePlayerControllerState controllerStateTo) {
        //if (controllerStateTo != controllerState) {
        controllerState = controllerStateTo;

        yield return StartCoroutine(InitControlsCo());

        if (controllerState == GamePlayerControllerState.ControllerAgent) {
            if (currentControllerData.navMeshAgent != null) {
                // TODO load script or look for character input.
                currentControllerData.navMeshAgent.enabled = true;
            }
        }
        else if (controllerState == GamePlayerControllerState.ControllerPlayer) {
            if (currentControllerData.navMeshAgent != null) {

                if (currentControllerData.navMeshAgent.isActiveAndEnabled) {
                    currentControllerData.navMeshAgent.isStopped = true;
                }
                //navMeshAgent.enabled = false;
            }
        }
        else if (controllerState == GamePlayerControllerState.ControllerNetwork) {
            if (currentControllerData.navMeshAgent != null) {
                if (currentControllerData.navMeshAgent.isActiveAndEnabled) {
                    currentControllerData.navMeshAgent.isStopped = true;
                }
                //navMeshAgent.enabled = false;
            }
            ChangeContextState(GamePlayerContextState.ContextNetwork);
        }
        else if (controllerState == GamePlayerControllerState.ControllerUI) {
            if (currentControllerData.navMeshAgent != null) {
                if (currentControllerData.navMeshAgent.isActiveAndEnabled) {
                    currentControllerData.navMeshAgent.isStopped = true;
                }
                //navMeshAgent.enabled = false;  
                if (currentControllerData.thirdPersonController != null) {
                    currentControllerData.thirdPersonController.getUserInput = true;
                }
            }
        }
        //}
    }

    // ------------------------------------------------------------------------
    // CONTROLLER

    public virtual GamePlayerController GetController(Transform transform) {
        if (transform != null) {
            GamePlayerController gamePlayerController =
                transform.GetComponentInChildren<GamePlayerController>();
            if (gamePlayerController != null) {
                return gamePlayerController;
            }

            // A collider CHILD -- GamePlayerCollider, Helmet, Facemask, Main -- has no controller
            // beneath it, only above it, so the search above answered null and the hit was thrown
            // away. Measured: one RaycastAll returned both an actor's GamePlayerObject (resolved)
            // and its GamePlayerCollider (dropped), so whether a ray attack counted depended on
            // which of an actor's colliders the ray happened to reach first. Resolve upward
            // through the collision component, the same way item collection now does.
            return GameController.GetGamePlayerControllerObject(transform.gameObject, false);
        }
        return null;
    }

    public virtual float GetDistanceToGamePlayerCurrent() {
        return GameController.GetGamePlayerControllerDistanceToCurrent(gameObject);
    }

    public virtual bool IsWithinRenderDistanceToGamePlayerCurrent() {
        return GameController.IsGamePlayerControllerWithinRenderDistanceToCurrent(gameObject);
    }

    // ------------------------------------------------------------------------
    // CHARACTER


    public virtual void LoadCharacterAttachedSounds() {

        // TODO footsteps over different terrain
        // Foosteps, breathing etc.

        if (currentControllerData.audioObjectFootsteps == null) {

            if (gameCharacter != null) {

                if (currentControllerData.soundFootsteps == null) {
                    currentControllerData.soundFootsteps = gameCharacter.data.GetSoundByType(GameDataActionKeys.footsteps);
                }

                if (currentControllerData.soundFootsteps != null) {
                    currentControllerData.soundFootstepsCode = currentControllerData.soundFootsteps.code;
                }
            }

            currentControllerData.audioObjectFootsteps = GameAudio.PlayEffectObject(transform, currentControllerData.soundFootstepsCode, true);

            if (currentControllerData.audioObjectFootsteps != null) {

                if (currentControllerData.soundFootstepsAudioObject == null) {
                    currentControllerData.soundFootstepsAudioObject = currentControllerData.audioObjectFootsteps.GetComponent<AudioSource>();
                }

                if (currentControllerData.soundFootstepsAudioObject != null) {

                    currentControllerData.audioObjectFootstepsSource = currentControllerData.soundFootstepsAudioObject;

                    if (currentControllerData.audioObjectFootstepsClip == null && currentControllerData.audioObjectFootstepsSource.clip != null) {
                        currentControllerData.audioObjectFootstepsClip = currentControllerData.soundFootstepsAudioObject.clip;
                    }
                }
            }
        }
    }

    public void UpdateCharacterSounds(double volume) {
        if (currentControllerData == null) {
            return;
        }

        if (currentControllerData.audioObjectFootstepsSource == null) {
            return;
        }

        currentControllerData.audioObjectFootstepsSource.volume = (float)volume;

        if (gamePlayerMoveSpeed > .1f) {
            ////currentControllerData.audioObjectFootstepsSource.volume = 1f;
            currentControllerData.audioPlaySpeed = Mathf.InverseLerp(0, initialMaxRunSpeed, gamePlayerMoveSpeed) + .8f;
            //LogUtil.Log("playSpeed", playSpeed);
            currentControllerData.audioObjectFootstepsSource.pitch = currentControllerData.audioPlaySpeed;
        }
        else {
            currentControllerData.audioObjectFootstepsSource.pitch = 0f;
        }
    }

    public virtual void HandleCharacterAttachedSounds() {

        if (!GameConfigs.isGameRunning) {

            if (controllerData != null) {

                if (currentControllerData.audioObjectFootstepsSource != null) {

                    currentControllerData.audioObjectFootstepsSource.StopIfPlaying();
                }
            }
            return;
        }

        LoadCharacterAttachedSounds();

        UpdateCharacterSounds(GameProfiles.Current.GetAudioEffectsVolume());
    }

    // The footstep loop is one looped AudioSource per actor, started once in
    // LoadCharacterAttachedSounds and then only re-pitched (pitch 0 while standing).
    // HandleCharacterAttachedSounds carries a stop for "round not running", but it is reached
    // through UpdateAlways, which sits behind Update's isGameRunning gate -- so that stop never
    // ran, and every actor's loop kept playing at its last pitch through game over, results, the
    // pause menu and back in the menus. Held here, before the gates: paused while the round is
    // not running or is over, unpaused when it runs again (a plain Stop would never restart,
    // because LoadCharacterAttachedSounds only plays a source it has just created).

    private bool footstepsHeld = false;

    public virtual void SyncFootstepsHeld() {

        if (controllerData == null) {
            return;
        }

        AudioSource source = currentControllerData.audioObjectFootstepsSource;

        if (source == null) {
            return;
        }

        bool hold = !GameConfigs.isGameRunning
            || (GameController.isInst && GameController.Instance.isGameOver);

        if (hold) {

            // Every held frame, not only on the edge: a source created during the hold starts playing.
            if (source.isPlaying) {
                source.Pause();
            }

            footstepsHeld = true;
        }
        else if (footstepsHeld) {

            footstepsHeld = false;
            source.UnPause();
        }
    }

    public virtual bool isCharacterLoaded {
        get {
            return gamePlayerModelHolderModel.transform.childCount > 0;
        }
    }

    public virtual void LoadAnimatedActor() {
        if (controllerData == null) {
            return;
        }

        if (currentControllerData.gamePlayerControllerAnimation == null) {
            return;
        }

        currentControllerData.gamePlayerControllerAnimation.LoadAnimatedActor();
    }

    public virtual void ChangeCharacter(string characterCodeTo) {
        characterCode = characterCodeTo;

        Init(
            GamePlayerControllerState.ControllerPlayer,
            GamePlayerContextState.ContextInput);

        LoadCharacter(characterCode);
    }

    public virtual void LoadCharacter(string characterCodeTo) {

        if (currentControllerData.loadingCharacter) {
            StopAllCoroutines();
            currentControllerData.loadingCharacter = false;
        }

        characterCode = characterCodeTo;

        UpdateCharacterStates();

        //if (currentControllerData.lastCharacterCode != characterCode 
        //    || currentControllerData.lastCharacterCode == null) {

        currentControllerData.lastCharacterCode = characterCode;

        //if (gameObject.activeInHierarchy) {
        StartCoroutine(LoadCharacterCo());
        //}
        //}
    }

    public virtual void UpdateCharacterStates() {

        UpdateCharacterRuntimeState();

        // The model, and everything cached from it, is replaced on load. The
        // old model is pooled rather than destroyed, so a stale reference stays
        // non-null and would route damage to whichever actor reuses it.

        gameDamageManager = null;

        // Drop anything the previous life scheduled on this instance. A pending
        // Remove from an earlier death would otherwise fire on the actor that
        // recycled it.

        CancelInvoke("Remove");
        CancelInvoke("RemoveMe");

        SetControllerData(new GamePlayerControllerData());
    }

    public virtual void UpdateCharacterRuntimeState() {

        // ResetRuntime below replaces mountData while a vehicle may still hold this rider, which left a half-mounted
        // player (model hidden, controllers off, weapons holder destroyed with the level). Get off first.
        if (currentControllerData != null && currentControllerData.mountData != null
            && currentControllerData.mountData.isMountedVehicleObject) {
            Unmount();
        }

        ResetScale();
        ResetPosition();

        SetRuntimeData(new GamePlayerRuntimeData());

        // Init() has already set the controller state by the time LoadCharacter gets
        // here, so this is the one place a fresh runtime data object can be given the
        // non-player hit limit. Without it runtimeData.hitLimit stays the player's
        // default of 10 and every agent would take eleven hits to kill. Tested
        // positively rather than as !IsPlayerControlled: an actor whose state has not
        // been set yet must NOT be handed the agent limit and then become the player.

        if (IsAgentControlled || IsSidekickControlled) {
            runtimeData.hitLimit = agentHitLimitDefault;
        }

        currentControllerData.ResetRuntime();

        currentControllerData.dying = false;
        currentControllerData.actorExiting = false;

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.thirdPersonController.Reset();//.controllerData.removing = false;
        }

        if (currentControllerData.gamePlayerControllerAnimation != null) {
            currentControllerData.gamePlayerControllerAnimation.Reset();
        }
    }

    public virtual IEnumerator LoadCharacterCo() {

        gameCharacter =
            GameCharacters.Instance.GetById(characterCode);

        if (gameCharacter == null) {
            yield break;
        }

        //Debug.Log("LoadCharacterCo:" + " code:" + gameCharacter.code);

        currentControllerData.loadingCharacter = true;

        string prefabCode = gameCharacter.data.GetModel().code;

        //Debug.Log("LoadCharacterCo:" + " prefabCode:" + prefabCode);

        //LogUtil.Log("LoadCharacter:path:" + path);
        if (!string.IsNullOrEmpty(prefabCode)) {
            if (gamePlayerModelHolderModel.transform.childCount > 0) {
                // Remove all current characters
                foreach (Transform t in gamePlayerModelHolderModel.transform) {
                    // Pool safely destroys either way
                    GameObjectHelper.DestroyGameObject(
                        t.gameObject, GameConfigs.usePooledGamePlayers);

                    //LogUtil.Log("LoadCharacter:destroy pooled:t.name:" + t.name);
                }
            }

            yield return new WaitForSeconds(.5f);

            gameObjectLoad = AppContentAssets.LoadAsset(prefabCode);

            if (gameObjectLoad != null) {

                // Wire up custom objects

                gameCustomPlayer = gameObjectLoad.Set<GameCustomPlayer>();

                if (IsPlayerControlled) {

                    GameCustomCharacterData customInfo = gameCustomPlayer.customCharacterData;

                    if (customInfo == null) {
                        customInfo = new GameCustomCharacterData();
                        customInfo.type = GameCustomTypes.defaultType;
                    }

                    gameCustomPlayer.SetActorHero();
                    gameCustomPlayer.Load(customInfo);

                    if (gamePlayerEffectsContainer != null) {
                        gamePlayerEffectsContainer.Show();
                    }
                }
                else {

                    if (gamePlayerEffectsContainer != null) {
                        gamePlayerEffectsContainer.Hide();
                    }

                    gameCustomPlayer.SetActorEnemy();

                }

                // Update character styles

                HandleModelStyles(gameObjectLoad);

                // Update tea data

                if (!IsPlayerControlled
                    && GameAIController.generateType == GameAICharacterGenerateType.team) {
                    //&& contextState == GamePlayerContextState.) {
                    // apply team colors and textures

                    GameTeam team = GameTeams.Current;

                    if (team != null) {
                        if (team.data != null) {

                            GameCustomCharacterData customInfo = new GameCustomCharacterData();

                            customInfo.actorType = GameCustomActorTypes.enemyType;
                            customInfo.presetColorCode = team.data.GetColorPreset().code;//GetColorPresetCode();
                            customInfo.presetTextureCode = team.data.GetTexturePreset().code;
                            customInfo.type = GameCustomTypes.teamType;
                            customInfo.teamCode = team.code;

                            gameCustomPlayer.Load(customInfo);
                        }
                    }
                }

                gameObjectLoad.SetLayerRecursively(gamePlayerModelHolderModel.layer);

                gameObjectLoad.transform.parent = gamePlayerModelHolderModel.transform;

                gameObjectLoad.transform.localScale = Vector3.one;
                gameObjectLoad.transform.position = Vector3.zero;
                gameObjectLoad.transform.localPosition = Vector3.zero;
                gameObjectLoad.transform.rotation = gamePlayerModelHolderModel.transform.rotation;
                gameObjectLoad.transform.localRotation = gamePlayerHolder.transform.localRotation;

                initialScale = transform.localScale;

                // Wire up collision objects

                string collisionTag = "Enemy";

                if (IsPlayerControlled) {
                    collisionTag = "Player";
                }
                else if (IsSidekickControlled) {
                    collisionTag = "Sidekick";
                }

                tag = collisionTag;

                // Every hit area has to be wired, not just the first one found.
                // A character may carry more than one, and an unwired one has no
                // GameDamageManager and no tag, so hits landing on it are lost.

                foreach (GamePlayerCollision gamePlayerCollision
                        in gameObjectLoad.GetComponentsInChildren<GamePlayerCollision>(true)) {

                    gamePlayerCollision.tag = collisionTag;

                    gamePlayerCollision.UpdateGameObjects();
                }

                //Debug.Log("LoadCharacterCo:" + " gameObjectLoad:" + gameObjectLoad.name);

                // load items

                foreach (GamePlayerObjectItem objectItem
                        in gameObjectLoad.GetComponentsInChildren<GamePlayerObjectItem>(true)) {

                    if (IsPlayerControlled) {
                        objectItem.gameObject.Show();
                    }
                    else {
                        objectItem.gameObject.Hide();
                    }
                }

                //LogUtil.Log("LoadCharacter:create game object:gameObjectLoad.name:" + gameObjectLoad.name);

                foreach (Transform t in gameObjectLoad.transform) {
                    //t.localRotation = gamePlayerModelHolderModel.transform.rotation;

                    // TODO config

                    GameObject parentObject = null;

#if USE_GAME_LIB_GAMES_UI
                    parentObject = GameHUD.Instance.containerOffscreenIndicators;
#endif

                    if (IsSidekickControlled || IsPlayerControlled) {
                        GamePlayerIndicator.AddIndicator(parentObject,
                            t.gameObject, "friend1");
                    }
                    else {
                        GamePlayerIndicator.AddIndicator(parentObject,
                            t.gameObject, "bot1");
                    }
                    break;

                }

                yield return new WaitForEndOfFrame();
            }
        }

        yield return StartCoroutine(ChangePlayerStateCo(controllerState));

        LoadWorldIndicator();

        LoadWeapons();

        currentControllerData.loadingCharacter = false;

        // The capsule is sized in InitActorPlayerController, which can run before this
        // coroutine has swapped the model in -- and a pooled actor reused for a
        // different character would otherwise keep the previous life's size. Re-apply
        // now that characterCode is definitely the character on screen. Idempotent.

        ApplyCharacterCapsule();

        ApplyCharacterHUDHeight();

        ResetPosition();

        currentControllerData.initialized = true;

        if (IsPlayerControlled) {
            GetPlayerProgress();
            currentControllerData.lastPlayerEffectsTrailUpdate = 0;
            HandlePlayerEffectsTick();
        }

        LoadEnterExitState();
    }

    // ------------------------------------------------------------------------
    // MODEL STYLES

    public virtual void HandleModelStyles(GameObject go) {
        // Set up shader styles

        // Tune outline shader style and color for type

        if (IsPlayerControlled) {
            // current color
            //go.SetMaterialValue<float>("", "", 1.1f);
        }
        else if (IsSidekickControlled) {
            // green
            //go.SetMaterialValue<float>("", "", 1.1f);
        }
        else if (IsAgentControlled) {
            // red

            //go.SetMaterialValue<float>("", "", 1.1f);
        }
    }

    // ------------------------------------------------------------------------
    // LOADING

    public virtual void LoadEnterExitState() {

        GamePlayerModelHolderEaseStartByType();
    }

    public virtual void LoadPlayerReadyState() {
        //if(IsPlayerControlled) {

        UpdateCharacterRuntimeState();

        GamePlayerModelHolderEaseReadyByType();
        //}
    }

    public void LoadWorldIndicator() {

        // Visible elements after model loaded

        ShowPlayerShadow();
        HidePlayerSpawner();

        if (!IsPlayerControlled) {

            if (gamePlayerShadow != null) {

                Color colorTo = AppColors.colorRed;
                colorTo.a = .3f;

                gamePlayerShadow.SetParticleSystemStartColor(colorTo, true);
            }

            if (FPSDisplay.isUnder30FPS) {
                if (gamePlayerEffectMarker != null) {
                    gamePlayerEffectMarker.Hide();
                }
            }
        }
    }

    // ------------------------------------------------------------------------
    // WEAPONS

    public List<string> weaponInventory;
    public int weaponInventoryIndex = 0;

    public virtual void LoadInventory() {

        ////LogUtil.Log("LoadInventory");

        if (weaponInventory == null) {
            weaponInventory = new List<string>();
        }

        weaponInventory.Clear();

        foreach (GameWeapon weapon in GameWeapons.Instance.GetAll()) {
            if (weapon.active) {
                weaponInventory.Add(weapon.code);
            }
        }

        // TODO load from data
        SetItemsData(new GamePlayerItemsData());
    }

    public virtual void UnloadWeapons() {
        if (gamePlayerModelHolderWeaponsHolder != null) {
            gamePlayerModelHolderWeaponsHolder.DestroyChildren();
        }

        if (weapons == null) {
            weapons = new Dictionary<string, GamePlayerWeapon>();
        }

        weapons.Clear();
    }

    public virtual void LoadWeapons() {

        foreach (GameObjectMountWeaponHolder holder in
                gamePlayerModelHolderModel.GetComponentsInChildren<GameObjectMountWeaponHolder>(true)) {
            gamePlayerModelHolderWeaponsHolder = holder.gameObject;
            gamePlayerModelHolderWeapons = gamePlayerModelHolderWeaponsHolder.transform.parent.gameObject;
        }

        //LogUtil.Log("LoadWeapons");
        if (gamePlayerModelHolderWeaponsHolder != null) {
            // check if character or vehicle has holder for weapons placement

            initialGamePlayerWeaponContainer = gamePlayerModelHolderWeaponsHolder.transform.position;
            currentGamePlayerWeaponContainer = gamePlayerModelHolderWeaponsHolder.transform.position;

            LoadInventory();

            if (weaponInventory != null
                && weaponInventory.Count != 0) {
                LoadWeapon(weaponInventory[weaponInventoryIndex]);
            }
        }
    }

    public virtual void LoadWeaponNext() {
        LoadWeapon(weaponInventoryIndex + 1);
    }

    public virtual void LoadWeaponPrevious() {
        LoadWeapon(weaponInventoryIndex - 1);
    }

    public virtual void LoadWeapon(int index) {
        if (index < 0) {
            index = weaponInventory.Count - 1;
        }
        else if (index > weaponInventory.Count - 1) {
            index = 0;
        }

        weaponInventoryIndex = index;
        LoadWeapon(weaponInventory[weaponInventoryIndex]);
    }

    public virtual void LoadWeapon(string code) {

        UnloadWeapons();

        // PROTOTYPE: agents and sidekicks stay unarmed unless the kill switch is
        // flipped. The weapon data already authors roles for them.

        if (!IsPlayerControlled && !agentWeaponsEnabled) {
            return; // TODO enemy weapons
        }

        GameWeapon gameWeaponData = GameWeapons.Instance.GetByCode(code);

        if (gameWeaponData == null) {
            LogUtil.LogWarning("LoadWeapon: NULL gameWeaponData");
            return;
        }

        if (gameWeaponData.data == null) {
            LogUtil.LogWarning("LoadWeapon: NULL gameWeaponData.data");
            return;
        }

        // Only reachable for a non-player with agentWeaponsEnabled on. Honour the
        // roles the weapon data already authors rather than handing an agent a
        // hero-only weapon. Data that omits roles is left to the old behaviour.

        if (!IsPlayerControlled
            && gameWeaponData.data.roles != null
            && !gameWeaponData.data.isEnemy
            && !gameWeaponData.data.isSidekick) {
            return;
        }

        GameDataModel dataModel = gameWeaponData.data.GetModel();

        if (dataModel == null) {
            LogUtil.LogWarning("LoadWeapon: NULL dataModel");
            return;
        }

        GameObject go = AppContentAssets.LoadAsset("weapon", dataModel.code);

        if (go == null) {
            return;
        }

        go.transform.parent = gamePlayerModelHolderWeaponsHolder.transform;
        go.ResetPosition();
        go.ResetRotation();

        if (GameConfigs.isGameRunning && IsPlayerControlled) {

            Messenger<string, string>.Broadcast(
                GameNotificationMessages.gameQueueTipTip,
                "Weapon Loaded: " + gameWeaponData.display_name,
                gameWeaponData.description);

            //UINotificationDisplayTip.Instance.QueueTip(
            //    "Weapon Loaded: " + gameWeaponData.display_name,
            //    gameWeaponData.description, true);

        }

        if (go != null && weapons.Count == 0) {

            foreach (GamePlayerWeapon weapon in
                    gamePlayerModelHolderWeaponsHolder.GetComponentsInChildren<GamePlayerWeapon>()) {

                weapon.gameWeaponData = gameWeaponData;

                LogUtil.Log("LoadWeapon:weapon.name:" + weapon.name);

                weapons.Add(GamePlayerSlots.slotPrimary, weapon);
                weaponPrimary = weapon;
                break;
            }
        }
    }

    // ------------------------------------------------------------------------
    // OBJECTS IN SPHERE

    public virtual T FindNearest<T>(string codeLike, float distanceRange = 10f) where T : Component {

        T nearest = default(T);
        bool found = false;
        float shortestDistance = distanceRange * 2;

        foreach (Collider collide in Physics.OverlapSphere(transform.position, distanceRange)) {

            Transform t = collide.transform;

            if (t != null) {

                if (t.name.ToLower().Contains(codeLike)) {

                    if (!t.gameObject.Has<T>()) {
                        continue;
                    }

                    T nearObject = t.gameObject.Get<T>();

                    if (nearObject != null) {

                        float currentDistance = Vector3.Distance(
                                                    transform.position,
                                                    nearObject.transform.position);

                        if (currentDistance < shortestDistance) {
                            found = true;
                            shortestDistance = currentDistance;
                            nearest = nearObject;
                        }
                    }
                }
            }
        }

        if (found && nearest != null) {
            return nearest;
        }

        return default(T);
    }

    // ------------------------------------------------------------------------
    // MOUNT VEHICLE

    public virtual void SetControllersState(bool running) {

        if (currentControllerData.characterController == null) {
            return;
        }

        currentControllerData.characterController.enabled = running;
    }

    public virtual void MountNearest() {

        if (currentControllerData.mountData == null) {
            return;
        }

        if (currentControllerData.mountData.isMountedVehicle) {
            Unmount();
        }
        else {
            MountNearest<GameObjectMountVehicle>();
        }
    }

    public virtual void MountNearest<T>() where T : Component {

        //List<T> mounts = new List<T>();
        T nearest = default(T);
        bool found = false;
        float mountRange = 10f;
        float shortestDistance = mountRange * 2;

        foreach (Collider collide in Physics.OverlapSphere(transform.position, mountRange)) {

            Transform t = collide.transform;

            if (t != null) {

                if (t.name.ToLower().Contains("mount")) {

                    T mountObject = t.gameObject.Get<T>();

                    if (mountObject != null) {

                        float currentDistance = Vector3.Distance(
                                                    transform.position,
                                                    mountObject.transform.position);

                        if (currentDistance < shortestDistance) {
                            found = true;
                            shortestDistance = currentDistance;
                            nearest = mountObject;
                        }
                    }

                }
            }
        }

        if (found && nearest != null) {
            Mount(nearest.gameObject);
        }
    }

    public virtual void Mount(GameObject go) {
        if (go.Has<GameObjectMountVehicle>()) {        // MOUNT VEHICLES     
            if (!currentControllerData.mountData.isMountedVehicleObject) {
                currentControllerData.mountData.MountVehicle(gameObject,
                    go.Get<GameObjectMountVehicle>());

                if (currentControllerData.gameModelVisible) {
                    gamePlayerModelHolderModel.Hide();
                    currentControllerData.gameModelVisible = false;
                }

                GameObjectMountWeaponHolder weaponHolder = currentControllerData.mountData.mountVehicle.GetWeaponHolder();

                if (weaponHolder != null) {
                    currentGamePlayerWeaponContainer = weaponHolder.transform.position;
                    //gamePlayerModelHolderWeaponsHolder.transform.position = currentGamePlayerWeaponContainer;

                    gamePlayerModelHolderWeaponsHolder.transform.parent = weaponHolder.transform;
                    gamePlayerModelHolderWeaponsHolder.transform.position = weaponHolder.transform.position;
                    gamePlayerModelHolderWeaponsHolder.transform.rotation = weaponHolder.transform.rotation;
                }

                SetControllersState(false);

                StopNavAgent();
            }
        }
    }

    public virtual void Unmount() {
        if (currentControllerData.mountData.isMountedVehicleObject) {
            currentControllerData.mountData.UnmountVehicle();

            if (!currentControllerData.gameModelVisible) {
                gamePlayerModelHolderModel.Show();
                currentControllerData.gameModelVisible = true;
            }

            //gamePlayerModelHolderWeaponsHolder.transform.position = initialGamePlayerWeaponContainer;

            gamePlayerModelHolderWeaponsHolder.transform.parent = gamePlayerModelHolderWeapons.transform;
            gamePlayerModelHolderWeaponsHolder.transform.localPosition = Vector3.zero;
            gamePlayerModelHolderWeaponsHolder.transform.rotation = gamePlayerModelHolderWeapons.transform.rotation;

            SetControllersState(true);

            StartNavAgent();
        }
    }

    // ------------------------------------------------------------------------
    // AIM

    // The one place that answers "which way is this actor attacking". Both the ray attack
    // (CastAttack) and the weapon launcher's projectile direction come through here, so a
    // bullet and a melee cast can never disagree about where the actor is pointing.
    //
    // It is deliberately NOT the weapon's own transform.forward. The weapon is parented to the
    // `weapon` mount on the model's right-hand BONE, and LoadWeapon zeroes its local rotation,
    // so the gun's forward is whatever the hand happens to be doing: measured live on
    // character-bot-mega-2 facing (0,0,-1), the barrel swung 8deg -> 40deg -> 61deg off the
    // actor's facing across one idle cycle, and firing along it sent bullets sideways.
    //
    // aimingDirection is (0,0,0) whenever the actor is not actively aiming -- measured live --
    // and a zero direction casts nothing, so fall back to the actor's facing.
    public virtual Vector3 GetAttackDirection() {

        if (currentControllerData != null
            && currentControllerData.thirdPersonController != null
            && currentControllerData.thirdPersonController.aimingDirection != Vector3.zero) {
            return currentControllerData.thirdPersonController.aimingDirection.normalized;
        }

        return transform.forward;
    }

    // ------------------------------------------------------------------------
    // CONTROLLER

    public bool controllerReady {
        get {

            if (!GameController.shouldRunGame) {
                return false;
            }

            if (!GameConfigs.isGameRunning) {
                return false;
            }

            if (controllerData == null) {
                return false;
            }

            //return true;

            //if(!gameObject.activeSelf && !gameObject.activeInHierarchy) {
            //return false;
            //}

            if (controllerData != null) {
                if (!currentControllerData.loadingCharacter) {
                    return true;
                }
            }

            return false;
        }
    }

    public virtual bool AllowControllerInteraction() {

        if (controllerData == null) {
            return false;
        }

        if (controllerData.gamePlayerController == null) {
            return false;
        }

        if (isDead) {
            return false;
        }

        if (isExiting) {
            return false;
        }

        if (isEntering) {
            return false;
        }

        return true;
    }

    public virtual bool AllowControllerInteraction(
        GamePlayerController otherGamePlayer) {

        if (controllerData == null) {
            return false;
        }

        if (controllerData.gamePlayerController == null
            || otherGamePlayer == null) {
            return false;
        }

        return AllowControllerInteraction(controllerData.gamePlayerController, otherGamePlayer);
    }

    public virtual bool AllowControllerInteraction(
        GamePlayerController currentGamePlayer,
        GamePlayerController otherGamePlayer) {

        if (currentGamePlayer == null || otherGamePlayer == null) {
            return false;
        }

        if ((currentGamePlayer.IsPlayerControlled && otherGamePlayer.IsSidekickControlled)
            || (otherGamePlayer.IsPlayerControlled && currentGamePlayer.IsSidekickControlled)) {
            return false;
        }

        if (currentGamePlayer.IsSidekickControlled && otherGamePlayer.IsSidekickControlled) {
            return false;
        }

        // A mode with sides: contact and melee follow the same rule as weapons.
        if (GameDamageManager.allowDamage != null
            && currentGamePlayer != otherGamePlayer
            && !GameDamageManager.allowDamage(currentGamePlayer, otherGamePlayer)) {
            return false;
        }

        if (currentGamePlayer.isDead || otherGamePlayer.isDead) {
            return false;
        }

        if (currentGamePlayer.isExiting || otherGamePlayer.isExiting) {
            return false;
        }

        if (currentGamePlayer.isEntering || otherGamePlayer.isEntering) {
            return false;
        }

        return true;
    }

    // ------------------------------------------------------------------------
    // COLLISIONS/TRIGGERS

    string nameGameObstacle = "GameObstacle";
    string nameGameDamageObstacle = "GameDamageObstacle";
    string nameGameItemObject = "GameItemObject";
    string nameGamePlayerCollider = "GamePlayerCollider";
    string nameGameColliderObstacle = "GameColliderObstacle";

    public virtual void HandleCollision(Collision collision) {

        if (!controllerReady) {
            return;
        }

        if (!AllowControllerInteraction()) {
            return;
        }

        // collision.contacts allocates a FRESH ContactPoint[] on every read, and this
        // was reading it twice per collision event. contactCount/GetContact are the
        // non-allocating pair. Loop shape, break and ordering are unchanged.

        if (collision.contactCount > 0) {
            for (int indexContact = 0; indexContact < collision.contactCount; indexContact++) {
                ContactPoint contact = collision.GetContact(indexContact);
                //Debug.DrawRay(contact.point, contact.normal, Color.white);

                Transform t = contact.otherCollider.transform;

                if (t.parent != null) {
                    string parentName = t.parent.name;

                    // Transform.name marshals a NEW string on every read, and this was
                    // read five times per contact point below.

                    string tName = t.name;

                    // TODO make name recursion by depth limit, for now check three above.
                    string parentParentName = "";
                    string parentParentParentName = "";

                    if (t.parent.parent != null) {
                        parentParentName = t.parent.parent.name;
                        if (t.parent.parent.parent != null) {
                            parentParentParentName = t.parent.parent.parent.name;
                        }
                    }

                    bool isGameColliderObstacle = parentName.Contains(nameGameColliderObstacle)
                                      || tName.Contains(nameGameColliderObstacle);

                    if (isGameColliderObstacle) {
                        Physics.IgnoreCollision(contact.thisCollider, contact.otherCollider);
                        return;
                    }

                    bool isObstacle = parentName.Contains(nameGameObstacle)
                                      || tName.Contains(nameGameObstacle);

                    bool isDamageObstacle = parentName.Contains(nameGameDamageObstacle)
                                      || tName.Contains(nameGameDamageObstacle);


                    bool isLevelObject = parentName.Contains(nameGameItemObject)
                                         || parentParentName.Contains(nameGameItemObject)
                                         || parentParentParentName.Contains(nameGameItemObject)
                                         || tName.Contains(nameGameItemObject);

                    bool isPlayerObject =
                        tName.Contains(nameGamePlayerCollider);
                    //|| t.name.Contains("GamePlayerObject");

                    if (!isObstacle && !isLevelObject && !isPlayerObject && !isDamageObstacle) {
                        Physics.IgnoreCollision(contact.thisCollider, contact.otherCollider);
                    }
                    else {

                        if (currentControllerData.lastCollision + currentControllerData.intervalCollision < Time.time) {
                            currentControllerData.lastCollision = Time.time;
                        }
                        else {
                            //    return;
                        }
                    }

                    if (isLevelObject) {
                        GameLevelSprite sprite = t.gameObject.FindTypeAboveRecursive<GameLevelSprite>();
                        if (sprite == null) {
                            sprite = t.parent.gameObject.GetComponentInChildren<GameLevelSprite>();
                        }
                        if (sprite != null) {
                            isLevelObject = true;
                        }
                        else {
                            isLevelObject = false;
                        }
                    }

                    if (isDamageObstacle) {

                        if (IsPlayerControlled) {
                            // If stationary aff move back

                            //  if(GameController.IsGameplayWorldTypeStationary()) {

                            float power = damageContact;

                            Hit(power);

                            //controllerData.currentGamePlayerPosition = t.position.WithZ(16);

                            //GamePlayerBounceSet(250);

                            ////Debug.Log("isDamageObstacle:" + isDamageObstacle);
                        }
                    }

                    if (isObstacle || isLevelObject) {
                        if (IsPlayerControlled) {
                            AudioAttack();
                            ProgressScore(1);
                            GamePlayerProgress.SetStatHitsObstacles(1f);
                        }
                    }
                    else if (isDamageObstacle) {
                        if (IsPlayerControlled) {

                            /*
                                                        
                            float power = .35f;
                            runtimeData.health -= power;

                            //GamePlayerProgress.Instance.ProcessProgressSpins
                            //GameProfileCharacters.currentProgress.SubtractGamePlayerProgressHealth(power); // TODO get by skill upgrade
                            //GameProfileCharacters.currentProgress.SubtractGamePlayerProgressEnergy(power/2f); // TODO get by skill upgrade

                            Vector3 normal = contact.normal;
                            float magnitude = contact.point.sqrMagnitude;

                            // TODO config

                            float hitPower = (magnitude * (float)runtimeData.mass) / 50;

                            //LogUtil.Log("hitPower:" + hitPower);

                            // TODO config

                            AddImpact(normal, Mathf.Clamp(hitPower, 0f, 80f));

                            // we hit an enemy, so we are the player
                            GamePlayerProgress.SetStatHits(1f);
                            Hit(power);
                            */
                        }

                    }
                    else if (isPlayerObject) {

                        if (IsAgentControlled) {
                            ////Debug.Log("HandleCollision:Agent");
                        }
                        else {
                        }

                        // handle stat

                        currentControllerData.collisionController = GameController.GetGamePlayerControllerObject(
                            t.gameObject, false);

                        if (currentControllerData.collisionController != null) {

                            if (!currentControllerData.collisionController.controllerReady) {
                                //break;
                            }

                            // make sure it isn't own colliders or a friend
                            if (currentControllerData.collisionController.uniqueId == uniqueId
                                || !AllowControllerInteraction(currentControllerData.collisionController)) {
                                // It is me, leave it be.
                                break;
                            }

                            // handle hit

                            // TODO config

                            float power = damageContact;

                            //GamePlayerProgress.Instance.ProcessProgressSpins
                            //GameProfileCharacters.currentProgress.SubtractGamePlayerProgressHealth(power); // TODO get by skill upgrade
                            //GameProfileCharacters.currentProgress.SubtractGamePlayerProgressEnergy(power/2f); // TODO get by skill upgrade

                            Vector3 normal = contact.normal;
                            float magnitude = contact.point.sqrMagnitude;

                            // TODO config

                            float hitPower = (magnitude * (float)runtimeData.mass) / 110;

                            //LogUtil.Log("hitPower:" + hitPower);

                            // TODO config

                            AddImpact(normal, Mathf.Clamp(hitPower, 0f, 80f));

                            if (IsPlayerControlled) {
                                // we hit an enemy, so we are the player
                                GamePlayerProgress.SetStatHits(1f);
                                Hit(power);

                            }
                            else {
                                Hit(power);
                                // we hit a player, so we are an enemy
                                GamePlayerProgress.SetStatHitsReceived(1f);
                            }
                        }
                    }
                }
                //break;
            }
        }

        //if (collision.relativeVelocity.magnitude > 2)
        //    audio.Play();      
    }

    // ------------------------------------------------------------------------
    // TRIGGERS PARTICLES

    public virtual void OnParticleCollision(GameObject other) {

        if (!controllerReady) {
            return;
        }

        if (!AllowControllerInteraction()) {
            return;
        }

        if (other.name.Contains("projectile-")) {

            if (lastCollision + intervalCollision < Time.time) {
                lastCollision = Time.time;
            }
            else {
                return;
            }

            if (gameDamageManager == null) {
                gameDamageManager = GetComponentInChildren<GameDamageManager>();
            }

            if (gameDamageManager != null) {
                // todo lookup projectile and power to subtract.                    
                float projectilePower = 3;
                gameDamageManager.ApplyDamage(projectilePower, GameDamageManager.AttackerOf(other));
            }
        }
    }

    // ------------------------------------------------------------------------
    // TRIGGERS OBJECTS

    public virtual void OnTriggerEnter(Collider collider) {

        if (!controllerReady) {
            return;
        }

        if (!AllowControllerInteraction()) {
            return;
        }

        HandleZones(
            GameActionTriggerState.TriggerEnter, collider.gameObject);
    }

    public virtual void OnTriggerExit(Collider collider) {

        if (!controllerReady) {
            return;
        }

        if (!AllowControllerInteraction()) {
            return;
        }

        HandleZones(
            GameActionTriggerState.TriggerExit, collider.gameObject);
    }

    // ------------------------------------------------------------------------
    // ZONES HANDLING

    public virtual void HandleZones(
        GameActionTriggerState triggerState, GameObject go) {

        if (go == null) {
            return;
        }

        string goName = go.name;

        // IF WITHIN ACTION RANGE TRIGGER

        if (goName.Contains(GameActionKeys.GameZoneActionTrigger)) {
            //Debug.Log(GameActionKeys.GameZoneActionTrigger + ":" + goName);

            HandleZonesActionsController(triggerState, go, goName);
        }
        else if (goName.Contains(GameActionKeys.GameZoneActionArea)) {
            //Debug.Log(GameActionKeys.GameZoneActionArea + ":" + goName);

            if (triggerState == GameActionTriggerState.TriggerExit) {
                triggerState = GameActionTriggerState.ActionTriggerExit;
            }
            else {
                triggerState = GameActionTriggerState.ActionTriggerEnter;
            }

            HandleZonesActionsController(triggerState, go, goName);
        }
        else {
            HandleZonesController(triggerState, go, goName);
        }
    }

    // GOALS

    public virtual void HandleZonesController(
        GameActionTriggerState triggerState, GameObject go, string goName) {

        // GENERIC OR GOAL ZONES separate from actions

        if (IsPlayerControlled) {

            // GOALS

            if (goName.Contains(GameActionKeys.GameGoalZone)) {
                LogUtil.Log(GameActionKeys.GameGoalZone + ":" + goName);
                GameController.GamePlayerGoalZone(go);
            }
            else if (goName.Contains(GameActionKeys.GameBadZone)) {
                LogUtil.Log(GameActionKeys.GameBadZone + ":" + goName);
                GameController.GamePlayerOutOfBounds();
            }
            else if (goName.Contains(GameActionKeys.GameBoundaryZone)) {
                LogUtil.Log(GameActionKeys.GameBoundaryZone + ":" + goName);
                // Nothing it is a wall...
            }
            else if (goName.Contains(GameActionKeys.GameZone)) {
                LogUtil.Log(GameActionKeys.GameZone + ":" + goName);
                GameController.GamePlayerGoalZoneCountdown(go);
            }
        }
    }

    // ACTIONS

    public virtual void HandleZonesActionsController(
        GameActionTriggerState triggerState, GameObject go, string goName) {

        GameZoneAction actionItem =
            go.transform.GetComponentInParent<GameZoneAction>();

        if (actionItem == null) {
            return;
        }

        //Debug.Log("HandleZonesActionsController: actionCode:" + actionItem.actionCode);

        GameZoneActionAsset actionTypeItem =
            go.transform.GetComponentInParent<GameZoneActionAsset>();

        if (actionTypeItem == null) {
            return;
        }

        // CHECK action type

        string actionCode = actionItem.actionCode;

        // GET ACTION CODE

        if (IsPlayerControlled) {

            // ACTIONS
            // TRIGGER ACTION ENTER

            // TRIGGER ENTER

            if (triggerState == GameActionTriggerState.TriggerEnter) {

                // SAVE

                // BUILD

                if (actionTypeItem.isActionCodeBuild) {
                    actionTypeItem.ChangeStateCreating();
                }

                // REPAIR

                if (actionTypeItem.isActionCodeRepair) {
                    actionTypeItem.ChangeStateCreating();
                }

                // ATTACK

                // DEFEND
            }

            // TRIGGER EXIT

            if (triggerState == GameActionTriggerState.TriggerExit) {

                // SAVE

                // BUILD

                if (actionTypeItem.isActionCodeBuild) {
                    actionTypeItem.ChangeStateNone();
                }

                // REPAIR

                if (actionTypeItem.isActionCodeRepair) {
                    actionTypeItem.ChangeStateNone();
                }

                // ATTACK

            }

        }

        if (IsSidekickControlled) {

            // TRIGGER

            if (triggerState == GameActionTriggerState.TriggerEnter) {

                if (actionTypeItem.isActionCodeSave) {
                    SetNavAgentDestination(go);
                }
            }
            else if (triggerState == GameActionTriggerState.TriggerExit) {

                if (actionTypeItem.isActionCodeSave) {
                    SetNavAgentDestination(
                        GameController.CurrentGamePlayerController.gameObject);
                }
            }

            // ACTION TRIGGER

            if (triggerState == GameActionTriggerState.ActionTriggerEnter) {

                if (actionTypeItem.isActionCodeSave) {

                    AppContentCollect appContentCollect =
                        AppContentCollects.GetByTypeAndCode(BaseDataObjectKeys.action, actionCode);

                    if (appContentCollect != null) {

                        //Debug.Log(GameActionKeys.GameZoneActionArea + ":" +
                        //"appContentCollect:" +
                        //appContentCollect.code);

                        ExitPlayer();
                    }
                }
            }
        }

        if (IsAgentControlled) {

        }

    }

    // ------------------------------------------------------------------------
    // ANIMATION

    public virtual void AnimatePlayer(string animationName) {
        if (animationName == GameDataActionKeys.skill) {
            InputSkill();
        }
        else if (animationName == GameDataActionKeys.attack) {
            InputAttack();
        }
        else if (animationName == GameDataActionKeys.attack_alt) {
            InputAttackAlt();
        }
        else if (animationName == GameDataActionKeys.attack_right) {
            InputAttackRight();
        }
        else if (animationName == GameDataActionKeys.attack_left) {
            InputAttackLeft();
        }
        else if (animationName == GameDataActionKeys.defend) {
            InputDefend();
        }
        else if (animationName == GameDataActionKeys.defend_alt) {
            InputDefendAlt();
        }
        else if (animationName == GameDataActionKeys.defend_right) {
            InputDefendRight();
        }
        else if (animationName == GameDataActionKeys.defend_left) {
            InputDefendLeft();
        }
        else if (animationName == GameDataActionKeys.death) {
            InputDie();
        }
        else if (animationName == GameDataActionKeys.jump) {
            InputJump();
        }
        else if (animationName == GameDataActionKeys.strafe_left) {
            InputStrafeLeft();
        }
        else if (animationName == GameDataActionKeys.strafe_right) {
            InputStrafeRight();
        }
        else if (animationName == GameDataActionKeys.use) {
            InputUse();
        }
        else if (animationName == GameDataActionKeys.mount) {
            InputMount();
        }
        else if (animationName == GameDataActionKeys.slide) {
            InputSlide();
        }
    }

    public virtual void OnPlayerAnimation(string animationName, string uniqueId) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        LogUtil.Log("OnPlayerAnimation: " + animationName);

        /*
         if(Network.isClient || Network.isServer) {
     
             // call them over the network
         
             if(IsPlayerControlled) {
                 Gameverses.GameNetworkingAction actionEvent = new Gameverses.GameNetworkingAction();
                 actionEvent.uuid = UniqueUtil.CreateUUID4();
                 actionEvent.uuidOwner = uuid;
                 actionEvent.code = animationName;
                 actionEvent.type = Gameverses.GameNetworkingPlayerTypeMessages.PlayerTypeAction;             
             
                 //Gameverses.GameversesGameAPI.Instance.SendActionMessage(actionEvent, Vector3.zero, Vector3.zero);
             }
         }
         else  {
     */
        if (IsPlayerControlled) {
            if (currentControllerData.gamePlayerControllerAnimation != null) {
                AnimatePlayer(animationName);
            }
        }
        //}
    }

    // ------------------------------------------------------------------------
    // STATE/RESET

    public virtual void ResetPositionAir(float y) {

        //if(IsPlayerControlled) {

        //if (GameController.IsGameplayType(GameplayType.gameRunner)) {
        //    return;
        //}

        if (currentControllerData.lastAirCheck > 1f) {
            currentControllerData.lastAirCheck = 0;

            gameObject.transform.position = Vector3.Lerp(
                gameObject.transform.position,
                gameObject.transform.position.WithY(y),
                1 * Time.deltaTime);
        }

        //}
    }

    // DEAD AGENT SETTLE
    //
    // A nav agent has no gravity: alive, the NavMeshAgent holds its height; dead, the agent is off
    // and nothing does, so an actor killed above the ground hung there until Remove(). A game opts
    // in; off by default, so other games are unchanged.

    public static float deadAgentGravity = 40f;
    public static float deadAgentSettleMin = .05f;

    public virtual bool ShouldSettleDeadAgent() {
        return false;
    }

    // One step of the fall. Never rises, never passes the ground.
    public static float SettleHeight(float y, float groundY, ref float fallSpeed, float deltaTime) {

        if (y <= groundY) {
            fallSpeed = 0f;
            return y;
        }

        fallSpeed += deadAgentGravity * deltaTime;

        return Mathf.Max(groundY, y - fallSpeed * deltaTime);
    }

    public virtual void SettleDeadAgent() {

        NavMeshAgent agent = currentControllerData.navMeshAgent;

        if (agent == null || !gameObject.activeInHierarchy || !ShouldSettleDeadAgent()) {
            return;
        }

        NavMeshHit hit;

        if (!NavMesh.SamplePosition(transform.position, out hit, 30f, agent.areaMask)) {
            return;
        }

        float groundY = hit.position.y + agent.baseOffset * transform.lossyScale.y;

        if (transform.position.y - groundY > deadAgentSettleMin) {
            StartCoroutine(SettleDeadAgentCo(groundY));
        }
    }

    protected virtual IEnumerator SettleDeadAgentCo(float groundY) {

        float fallSpeed = 0f;

        yield return null;

        // isDead goes false when the pool hands this actor out again.
        while (isDead && transform.position.y > groundY) {

            transform.position = transform.position.WithY(
                SettleHeight(transform.position.y, groundY, ref fallSpeed, Time.deltaTime));

            yield return null;
        }
    }

    public virtual void ResetPosition() {

        // Reset doubles as Unity's editor Reset callback, so this runs the moment the
        // component is added in the Inspector, before the holder is assigned.

        if (gamePlayerModelHolderModel != null) {
            foreach (Transform t in gamePlayerModelHolderModel.transform) {
                t.position.Reset();
                t.localPosition.Reset();
                t.rotation.Reset();
                t.localRotation.Reset();
                t.rotation = Quaternion.Euler(0f, 0f, 0f);
            }
        }

        if (IsPlayerControlled) {
            if (GameController.IsGameplayTypeRunner()) {
                //return;
            }

            // A placement jump, not movement: no follow-effect streak along it (iter 33).
            StopFollowEffectsForJump();

            gameObject.ResetPosition();

            RestartFollowEffectsAfterJump();
        }
    }

    // FOLLOW EFFECTS WAIT FOR THE ROUND (iter 33, owner: "follow particle systems should only start
    // when the level starts and movement happens, not in placing the character to the start point
    // from last point"). The player's world-space systems (CFX3 Fire Trail, Game, EffectCircleFollow,
    // the embers) emit by distance and leave what they spawned where it spawned, so each placement
    // jump between rounds drew a ~20 unit streak across the map: measured on REPLAY, the level load
    // moved the player (10,18) -> (0,0) -> back, and READY's ResetPosition (0,0) again, 62-124
    // particles along the path each time. They are held stopped and cleared from level init until
    // READY (levelPlayerReadied), and released the frame after - READY's reset is synchronous, so
    // they restart at the start point and draw only once the player moves.
    private bool followEffectsHeld = false;
    private readonly List<ParticleSystem> followEffectsStopped = new List<ParticleSystem>();
    private static readonly List<ParticleSystem> followEffectsScratch = new List<ParticleSystem>();

    public virtual void SyncFollowEffectsHeld() {

        if (!IsPlayerControlled) {
            return;
        }

        bool hold = GameController.isInst && !GameController.Instance.levelPlayerReadied;

        if (hold == followEffectsHeld) {
            return;
        }

        followEffectsHeld = hold;

        if (hold) {

            followEffectsStopped.Clear();

            GetComponentsInChildren<ParticleSystem>(false, followEffectsScratch);

            foreach (ParticleSystem ps in followEffectsScratch) {

                if (ps.main.simulationSpace != ParticleSystemSimulationSpace.World) {
                    continue;
                }

                if (ps.isPlaying) {
                    followEffectsStopped.Add(ps);
                }

                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            followEffectsScratch.Clear();
        }
        else {

            foreach (ParticleSystem ps in followEffectsStopped) {
                if (ps != null) {
                    ps.Clear(false);
                    ps.Play(false);
                }
            }

            followEffectsStopped.Clear();
        }
    }

    // ResetPosition's own guard: a reset can run before initLevelCo clears levelPlayerReadied (the
    // first jump on REPLAY), so the hold alone does not cover it.
    private readonly List<ParticleSystem> followEffectsJumpStopped = new List<ParticleSystem>();

    private void StopFollowEffectsForJump() {

        followEffectsJumpStopped.Clear();

        GetComponentsInChildren<ParticleSystem>(false, followEffectsScratch);

        foreach (ParticleSystem ps in followEffectsScratch) {
            if (ps.main.simulationSpace == ParticleSystemSimulationSpace.World && ps.isPlaying) {
                followEffectsJumpStopped.Add(ps);
                ps.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        followEffectsScratch.Clear();
    }

    private void RestartFollowEffectsAfterJump() {

        // Held ones restart when the hold releases instead.
        if (!followEffectsHeld) {
            foreach (ParticleSystem ps in followEffectsJumpStopped) {
                if (ps != null) {
                    ps.Play(false);
                }
            }
        }
        else {
            foreach (ParticleSystem ps in followEffectsJumpStopped) {
                if (ps != null && !followEffectsStopped.Contains(ps)) {
                    followEffectsStopped.Add(ps);
                }
            }
        }

        followEffectsJumpStopped.Clear();
    }

    public virtual void ResetScale() {

        if (gamePlayerModelHolderModel != null) {
            foreach (Transform t in gamePlayerModelHolderModel.transform) {
                t.localScale = Vector3.one;
            }
        }

        if (IsPlayerControlled) {
            gameObject.ResetScale(1f);
        }
    }

    public virtual void SetUp(
        GamePlayerControllerState controllerStateTo,
        GamePlayerContextState contextStateTo) {

        //if (controllerState != controllerStateTo 
        //    || controllerState == GamePlayerControllerState.ControllerNotSet) {

        controllerState = controllerStateTo;
        contextState = contextStateTo;

        //}

        Reset();
    }

    public virtual void Reset() {

        if (IsPlayerControlledState) {
            uniqueId = UniqueUtil.Instance.currentUniqueId;
        }
        else {
            uniqueId = UniqueUtil.CreateUUID4();
        }

        ResetPosition();

        ReleaseMotionState();
    }

    // The player actor is scene-resident: a replay reuses the same GameObject, the same
    // CharacterController and the same third person controller. Anything still carrying
    // motion when the previous round ended therefore applies itself on the first frame of
    // the new one -- the actor spawns drifting as though something had pushed it. `impact`
    // only decays inside UpdatePhysicsState, which is itself behind the isGameRunning gate,
    // so a round that ends mid-knockback keeps that knockback indefinitely.
    //
    // Reset() doubles as Unity's editor Reset callback, so nothing here may assume the
    // runtime data exists yet.
    public virtual void ReleaseMotionState() {

        if (controllerData != null) {

            controllerData.impact = Vector3.zero;

            if (controllerData.thirdPersonController != null) {
                controllerData.thirdPersonController.ReleaseInputAndMotion();
            }
        }
    }

    public virtual void Remove() {
        if (!IsPlayerControlled) {

            foreach (Transform t in gamePlayerModelHolderModel.transform) {
                GameObjectHelper.DestroyGameObject(t.gameObject, GameConfigs.usePooledGamePlayers);
            }

            GameObjectHelper.DestroyGameObject(gameObject, GameConfigs.usePooledGamePlayers);
        }
    }

    // ------------------------------------------------------------------------
    // COMBAT/HIT/ATTACK

    //MountNearest

    public virtual void SendMount() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.mount,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendUse() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.use,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendJump() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.jump,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendStrafeLeft() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.strafe_left,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendStrafeRight() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.strafe_right,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendBoost() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.boost,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendSkill() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.skill,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendAttack() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.attack,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendAttackAlt() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.attack_alt,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendAttackRight() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.attack_right,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendAttackLeft() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.attack_left,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendDefend() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.defend,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendDefendAlt() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.defend_alt,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendDefendRight() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.defend_right,
            UniqueUtil.Instance.currentUniqueId);
    }

    public virtual void SendDefendLeft() {
        Messenger<string, string>.Broadcast(
            GamePlayerMessages.PlayerAnimation,
            GameDataActionKeys.defend_left,
            UniqueUtil.Instance.currentUniqueId);
    }

    // ------------------------------------------------------------------------
    // ANIMATIONS/TYPES

    public virtual void InputAttack() {
        Attack();
    }

    public virtual void InputAttackAlt() {
        AttackAlt();
    }

    public virtual void InputAttackLeft() {
        AttackLeft();
    }

    public virtual void InputAttackRight() {
        AttackRight();
    }

    public virtual void InputDefend() {
        //Defend();
    }

    public virtual void InputDefendAlt() {
        //DefendAlt();
    }

    public virtual void InputDefendLeft() {
        //DefendLeft();
    }

    public virtual void InputDefendRight() {
        //DefendRight();
    }

    public virtual void InputJump() {
        Jump();
    }

    public virtual void InputMove(Vector3 amount) {
        Move(amount);
    }

    public virtual void InputBoost() {
        Boost();
    }

    // Called each RPG update right after the player's jump values (jumpHeight, extraJumpHeight,
    // gravity, capeFlyGravity) are written, so a game can set its own arc. Not called for the
    // stationary world type, which has its own.
    protected virtual void OnJumpPropertiesSet() {
    }

    public virtual void InputUse() {
        // USE

    }

    public virtual void InputMount() {
        // MOUNT
        MountNearest();
    }

    public virtual void InputSkill() {
        Skill();
    }

    public virtual void InputMagic() {
        //Magic();
    }

    public virtual void InputSlide() {
        InputSlide(Vector3.zero.WithZ(3f));
    }

    public virtual void InputSlide(Vector3 amount) {
        Slide(amount);
    }

    public virtual void InputStrafe(Vector3 amount) {
        Strafe(amount);
    }

    public virtual void InputMove(Vector3 amount, Vector3 rangeStart, Vector3 rangeEnd, bool append = true) {
        Move(amount, rangeStart, rangeEnd, append);
    }

    public virtual void InputStrafeLeft() {
        StrafeLeft();
    }

    public virtual void InputStrafeRight() {
        StrafeRight();
    }

    public virtual void InputDie() {
        Die();
    }

    public virtual void InputSpin() {
        //Skill();
        // Straightarm
    }

    // ------------------------------------------------------------------------
    // HIT

    public virtual void Hit(float power) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (IsPlayerControlled) {

            // Only the enemy branch used to be gated, so the player paid for
            // every contact point of every collision event.

            if (currentControllerData != null) {
                if (currentControllerData.lastHit + intervalHitPlayer < Time.time) {
                    currentControllerData.lastHit = Time.time;
                }
                else {
                    return;
                }
            }

#if USE_GAME_LIB_GAMES_UI
            GameHUD.Instance.ShowHitOne((float)(1.5 - runtimeData.health));
#endif
            // No score for TAKING damage. This used to be ProgressScore(2 * power),
            // which was the only combat score in the game and it paid the player for
            // being hit. The kill is scored in Die() instead.

            DeviceUtil.Vibrate();
        }
        else {
            //bool allow = false;

            if (currentControllerData.lastHit + intervalHit < Time.time) {
                currentControllerData.lastHit = Time.time;
                //allow = true;
            }
            else {
                return;
            }

            // This used to be ProgressScore(-1) on the actor being hit. That is not
            // a private counter on the enemy: ProgressScore broadcasts
            // gameActionScore and writes GamePlayerProgress.SetStatScore, both
            // player-wide, so landing a hit on an enemy docked the player a point.
            // The kill is scored in Die().
        }

        if (GameController.IsGameplayTypeRunner()) {

            currentControllerData.moveGamePlayerPosition =
                currentControllerData.moveGamePlayerPosition.WithZ(-.15f);
        }

        //GameUIPanelOverlays.Instance.ShowOverlayWhiteFlash();
        //GameHUD.Instance.ShowHitOne();

        //if(controllerState == GamePlayerControllerState.ControllerAgent) {
        //    power = power * 1;
        //}
        //else if(IsPlayerControlled) {
        //    power = power * 1;
        //}

        double powerCharacter = 1f;

        if (gameCharacter.data.HasRPGs()) {
            if (controllerData.characterRPG == null) {
                controllerData.characterRPG = gameCharacter.data.GetRPG();
            }
            powerCharacter = 1 / controllerData.characterRPG.power;
        }

        runtimeData.health -= power * (float)powerCharacter;

        PlayEffectHit();

        AudioHit();

        if (runtimeData.health < 0) {
            Die();
        }
    }

    // ------------------------------------------------------------------------
    // IDLE

    public virtual void Idle() {
        if (isDead) {
            return;
        }

        //currentControllerData.thirdPersonController.Idle();

        if (currentControllerData.gamePlayerControllerAnimation != null) {
            currentControllerData.gamePlayerControllerAnimation.Idle();
        }
    }

    // ------------------------------------------------------------------------
    // JUMP

    public virtual void Jump() {
        Jump(.5f);
    }

    public virtual void Jump(float duration) {
        if (isDead) {
            return;
        }

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.thirdPersonController.Jump(duration);
        }

        if (currentControllerData.gamePlayerControllerAnimation != null) {
            currentControllerData.gamePlayerControllerAnimation.Jump();
        }

        if (gamePlayerEffectSkill != null) {
            gamePlayerEffectSkill.Emit(1);
        }

        //Debug.Log("GamePlayerController:Jump");
    }

    public virtual void JumpStop() {
        if (isDead) {
            return;
        }

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.thirdPersonController.JumpStop();
        }
    }

    // ------------------------------------------------------------------------
    // SLIDE

    public virtual void Slide() {
        Slide(Vector3.zero.WithZ(-.1f));
    }

    public virtual void Slide(Vector3 amount) {
        if (isDead) {
            return;
        }

        //GamePlayerBounceSet(-100);

        if (currentControllerData.thirdPersonController != null) {

            if (currentControllerData.thirdPersonController.IsGrounded()) {

                //GamePlayerCollisionEnable(false);
                //GamePlayerCollisionEnableDelayed(true, 1f);

                //GamePlayerCollisionPosition(Vector3.zero.WithY(-0.5f));
                //GamePlayerCollisionPositionDelayed(Vector3.zero, 1f);

                GamePlayerCollisionScale(Vector3.one.WithY(0.70f));
                GamePlayerCollisionScaleDelayed(Vector3.one, 1f);

                currentControllerData.thirdPersonController.Slide(amount);

                currentControllerData.gamePlayerControllerAnimation.Slide();

                //Move(amount);

                currentControllerData.moveGamePlayerPosition += amount;
            }
        }

        if (gamePlayerEffectSlide != null) {
            gamePlayerEffectSlide.Emit(1);
        }
    }

    public virtual void SlideStop() {
        if (isDead) {
            return;
        }

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.thirdPersonController.SlideStop();
        }
    }


    // ------------------------------------------------------------------------
    // SPeedUp

    public virtual void SpeedUp() {
        SpeedUp(Vector3.zero.WithZ(.15f));
    }

    public virtual void SpeedUp(Vector3 amount) {
        if (isDead) {
            return;
        }

        //GamePlayerBounceSet(-100);

        if (currentControllerData.thirdPersonController != null) {

            currentControllerData.thirdPersonController.Slide(amount);

            currentControllerData.moveGamePlayerPosition += amount;
        }

        //if(gamePlayerEffectBoost != null) {
        //    gamePlayerEffectBoost.Emit(1);
        //}
    }

    // ------------------------------------------------------------------------
    // MOVE

    public virtual void Move() {
        Move(Vector3.zero.WithZ(-.5f));
    }

    public virtual void Move(Vector3 amount) {
        if (isDead) {
            return;
        }

        controllerData.moveGamePlayerPositionTo = amount;

        //if (currentControllerData.thirdPersonController != null) {
        //currentControllerData.gamePlayerControllerAnimation.Move();
        //}

        //if (gamePlayerEffectSlide != null) {
        //    gamePlayerEffectSlide.Emit(1);
        //}
    }

    // ------------------------------------------------------------------------
    // SKILL

    public virtual void Skill() {
        if (isDead) {
            return;
        }

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.gamePlayerControllerAnimation.Skill();
        }

        if (gamePlayerEffectSkill != null) {
            gamePlayerEffectSkill.Emit(1);
        }
    }

    // ------------------------------------------------------------------------
    // STRAFE

    // STRAFE LEFT

    public virtual void StrafeLeft() {
        Vector3 dir = transform.TransformPoint(transform.localPosition.WithX(-1));//Vector3.zero.WithX(-1);
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Strafe(dir, power);
    }

    public virtual void StrafeLeft(float power) {
        Vector3 dir = transform.TransformPoint(transform.localPosition.WithX(-1));//Vector3.zero.WithX(-1);
        Strafe(dir, power);
    }

    // STRAFE RIGHT

    public virtual void StrafeRight() {
        Vector3 dir = transform.localPosition.WithX(1);
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Strafe(dir, power);
    }

    public virtual void StrafeRight(float power) {
        Vector3 dir = transform.localPosition.WithX(1);
        Strafe(dir, power);
    }

    // STRAFE BASE

    public virtual void Strafe(Vector3 dir) {
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Strafe(dir, power);
    }

    public virtual void Strafe(Vector3 dir, float power) {

        if (isDead) {
            return;
        }

        if (Time.time > currentControllerData.lastStrafeLeftTime + 1f) {

            GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cuts, 1f);

            if (dir.x < 0) {
                //LogUtil.Log("GamePlayerController:StrafeLeft:");
                currentControllerData.gamePlayerControllerAnimation.StrafeLeft();
                GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cutsLeft, 1f);
                currentControllerData.lastStrafeLeftTime = Time.time;
            }

            StartCoroutine(StrafeCo(dir, power));
        }

        if (Time.time > currentControllerData.lastStrafeRightTime + 1f) {

            GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cuts, 1f);

            if (dir.x > 0) {
                //LogUtil.Log("GamePlayerController:StrafeRight:");
                currentControllerData.gamePlayerControllerAnimation.StrafeRight();
                GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cutsRight, 1f);
                currentControllerData.lastStrafeRightTime = Time.time;
            }

            StartCoroutine(StrafeCo(dir, power));
        }
    }

    public virtual IEnumerator StrafeCo(Vector3 dir, float power) {
        AddForce(dir, power, false);
        yield return new WaitForEndOfFrame();
    }

    // ------------------------------------------------------------------------
    // MOVE BASE

    public virtual void Move(Vector3 dir, Vector3 rangeStart, Vector3 rangeEnd, bool append = true) {

        if (isDead) {
            return;
        }

        if (Time.time > currentControllerData.lastMoveLeftTime + .1f) {

            GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cuts, 1f);

            if (dir.x < 0) {
                //LogUtil.Log("GamePlayerController:StrafeLeft:");
                currentControllerData.gamePlayerControllerAnimation.StrafeLeft();
                GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cutsLeft, 1f);
                currentControllerData.lastMoveLeftTime = Time.time;
            }

            StartCoroutine(MoveCo(dir, rangeStart, rangeEnd));
        }

        if (Time.time > currentControllerData.lastMoveRightTime + .1f) {

            GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cuts, 1f);

            if (dir.x > 0) {
                //LogUtil.Log("GamePlayerController:StrafeRight:");
                currentControllerData.gamePlayerControllerAnimation.StrafeRight();
                GamePlayerProgress.Instance.ProcessProgressTotal(GameStatCodes.cutsRight, 1f);
                currentControllerData.lastMoveRightTime = Time.time;
            }

            StartCoroutine(MoveCo(dir, rangeStart, rangeEnd));
        }
    }

    public virtual IEnumerator MoveCo(Vector3 dir, Vector3 rangeStart, Vector3 rangeEnd, bool append = true) {
        //AddForce(dir, power, false);

        if (append) {
            dir = gameObject.transform.localPosition + dir;
        }

        if (dir.x >= rangeEnd.x) {
            dir.x = rangeEnd.x;
        }

        if (dir.x <= rangeStart.x) {
            dir.x = rangeStart.x;
        }

        if (dir.y >= rangeEnd.y) {
            dir.y = rangeEnd.y;
        }

        if (dir.y <= rangeStart.y) {
            dir.y = rangeStart.y;
        }

        if (dir.z >= rangeEnd.z) {
            dir.z = rangeEnd.z;
        }

        if (dir.z <= rangeStart.z) {
            dir.z = rangeStart.z;
        }

        TweenUtil.MoveToObject(gameObject, dir, .3f, 0f, true, TweenCoord.local);
        yield return new WaitForEndOfFrame();
    }

    // ------------------------------------------------------------------------
    // BOOST

    public virtual void Boost() {
        Vector3 dir = transform.forward;
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Boost(dir, power);
    }

    public virtual void Boost(Vector3 dir) {
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Boost(dir, power);
    }

    public virtual void Boost(float power) {
        Vector3 dir = transform.forward;
        Boost(dir, power);
    }

    public virtual void Boost(Vector3 dir, float power, bool allowY = false) {
        if (isDead) {
            return;
        }
        //LogUtil.Log("GamePlayerController:Boost:");
        if (Time.time > currentControllerData.lastBoostTime + 1f) {
            currentControllerData.lastBoostTime = Time.time;

            currentControllerData.gamePlayerControllerAnimation.Boost();
            GamePlayerProgress.SetStatBoosts(1f);
            StartCoroutine(BoostCo(dir, power, allowY));
        }
    }

    public virtual IEnumerator BoostCo(Vector3 dir, float power, bool allowY = false) {
        AddForce(dir, power, false, allowY);
        yield return new WaitForEndOfFrame();
    }

    // ------------------------------------------------------------------------
    // SPIN

    public virtual void Spin() {
        Vector3 dir = transform.localPosition.WithZ(-1);
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Boost(dir, power);
    }

    public virtual void Spin(Vector3 dir) {
        float power = 10f + 5f * (float)currentControllerData.runtimeRPGData.modifierAttack;
        Boost(dir, power);
    }

    public virtual void Spin(float power) {
        Vector3 dir = transform.localPosition.WithZ(-1);
        Boost(dir, power);
    }

    public virtual void Spin(Vector3 dir, float power) {
        if (isDead) {
            return;
        }
        //LogUtil.Log("GamePlayerController:Spin:");
        if (Time.time > currentControllerData.lastSpinTime + 1f) {
            currentControllerData.lastSpinTime = Time.time;

            //UITweenerUtil.RotateTo(gamePlayerModelHolder, UITweener.Method.Linear, UITweener.Style.Once, .2f, 0f, Vector3.zero.WithY(179));
            //UITweenerUtil.RotateTo(gamePlayerModelHolder, UITweener.Method.Linear, UITweener.Style.Once, .2f, .2f, Vector3.zero.WithY(290));
            //UITweenerUtil.RotateTo(gamePlayerModelHolder, UITweener.Method.Linear, UITweener.Style.Once, .2f, .4f, Vector3.zero.WithY(0));

            currentControllerData.playerSpin = true;

            //iTween.RotateTo(gamePlayerModelHolderModel, iTween.Hash("y", Vector3.zero.WithY(179).y, "time", .2f, "delay", 0f, "easetype", "linear", "space", "local"));
            //iTween.RotateTo(gamePlayerModelHolderModel, iTween.Hash("y", Vector3.zero.WithY(290).y, "time", .2f, "delay", .21f, "easetype", "linear", "space", "local"));
            //iTween.RotateTo(gamePlayerModelHolderModel, iTween.Hash("y", Vector3.zero.WithY(0).y, "time", .2f, "delay", .41f, "easetype", "linear", "space", "local"));

            currentControllerData.gamePlayerControllerAnimation.Spin();
            GamePlayerProgress.SetStatSpins(1f);

            StartCoroutine(SpinCo(dir, power));
        }
    }

    public virtual IEnumerator SpinCo(Vector3 dir, float power) {
        AddForce(dir, power, false);
        yield return new WaitForEndOfFrame();
    }

    // ------------------------------------------------------------------------
    // DIE

    public virtual void Die() {
        Vector3 dir = Vector3.zero.WithZ(1);
        float power = 50f;
        Die(dir, power);
    }

    public virtual void Die(Vector3 dir) {
        float power = 10f;
        Die(dir, power);
    }

    public virtual void Die(float power) {
        Vector3 dir = Vector3.zero.WithZ(1);
        Die(dir, power);
    }

    public virtual void Die(Vector3 dir, float power) {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (currentControllerData.lastDie + .8f < Time.time) {
            currentControllerData.lastDie = Time.time;
        }
        else {
            return;
        }

        if (isDead) {
            //return;
        }

        if (currentControllerData != null) {

            if (currentControllerData.dying || currentControllerData.actorExiting) {
                return;
            }

            StopNavAgent();

            ResetPositionAir(0f);

            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.controllerData.removing = true;
            }

            if (currentControllerData.gamePlayerControllerAnimation != null) {
                currentControllerData.gamePlayerControllerAnimation.Die();
            }

            currentControllerData.impact = Vector3.zero;

            currentControllerData.dying = true;

            // Corpse-inert. A dead actor keeps its CharacterController, which depenetrates
            // against every live capsule it overlaps for the three seconds before Remove()
            // recycles it -- so bodies shove the player and each other. The PLAYER keeps
            // its capsule: its death ends the round and the camera still rides it.
            //
            // Pooled reuse hands GetOrSet<CharacterController> the same disabled component
            // back, so InitActorCharacterController re-enables it on character load.

            if (!IsPlayerControlled) {
                SetControllersState(false);
                SettleDeadAgent();
            }
        }

        if (IsPlayerControlled) {
            GamePlayerProgress.SetStatDeaths(1f);
        }
        else if (IsSidekickControlled) {
            // The player's own sidekick dying is not a kill: this branch used to be a bare else,
            // so it credited a kill, the kill stat and scoreKill to the player.
        }
        else {

            // update players kill runtime value

            GameController.CurrentGamePlayerController.runtimeData.kills += 1;

            GamePlayerProgress.SetStatKills(1f);

            // Score the kill where the kill is already credited. Nothing used to
            // award any score for a kill. ProgressScore writes the CALLER's own
            // runtime data, broadcast and stat, so it has to be sent to the player
            // controller rather than to this dying enemy.

            GameController.CurrentGamePlayerController.ProgressScore(scoreKill);
        }

        /*
        if (gamePlayerEffectDeath != null) {
            gamePlayerEffectDeath.Emit(1);
        }
        */


        if (IsPlayerControlled) {
            GamePlayerModelHolderEaseEndByType();
        }

        runtimeData.health = 0;

        AudioDie();

        // TODO FADE OUT CLEANLY
        /*
        // fade out 
        UnityEngine.SkinnedMeshRenderer[] skinRenderersCharacter 
         = gamePlayerHolder.GetComponentsInChildren<SkinnedMeshRenderer>();
     
        foreach (SkinnedMeshRenderer skinRenderer in skinRenderersCharacter) {
         
            UITweenerUtil.FadeTo(skinRenderer.gameObject, UITweener.Method.Linear, UITweener.Style.Once, 1f, 2f, 0f);        
        }
        */

        Invoke("Remove", 3);

    }

    public virtual void ExitPlayer() {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (currentControllerData.lastExit + 3f < Time.time) {
            currentControllerData.lastExit = Time.time;
        }
        else {
            return;
        }

        if (isDead) {
            return;
        }

        if (currentControllerData != null) {


            if (currentControllerData.actorExiting) {
                return;
            }

            StopNavAgent();

            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.controllerData.removing = true;
            }

            if (currentControllerData.gamePlayerControllerAnimation != null) {
                currentControllerData.gamePlayerControllerAnimation.Jump();
            }

            currentControllerData.actorExiting = true;

            GameController.CurrentGamePlayerController.ProgressSave(1);
            GameController.CurrentGamePlayerController.ProgressScores(1);
            GameController.CurrentGamePlayerController.ProgressScore(1 * 10);

            runtimeData.health = 10;

            AudioAttack();

            GamePlayerModelHolderEaseEndByType();

            //Jump(50);

            //ResetPositionAir(10);

            // TODO FADE OUT CLEANLY
            /*
            // fade out 
            UnityEngine.SkinnedMeshRenderer[] skinRenderersCharacter 
             = gamePlayerHolder.GetComponentsInChildren<SkinnedMeshRenderer>();
         
            foreach (SkinnedMeshRenderer skinRenderer in skinRenderersCharacter) {
             
                UITweenerUtil.FadeTo(skinRenderer.gameObject, UITweener.Method.Linear, UITweener.Style.Once, 1f, 2f, 0f);        
            }
            */

            Invoke("Remove", 2);

        }

    }

    // ------------------------------------------------------------------------
    // ATTACK

    public virtual void AttackAlt() {
        if (isDead) {
            return;
        }
        currentControllerData.gamePlayerControllerAnimation.AttackAlt();
        Invoke("AttackEffect", .5f);
    }

    public virtual void AttackLeft() {
        if (isDead) {
            return;
        }
        currentControllerData.gamePlayerControllerAnimation.AttackLeft();
        Invoke("AttackEffect", .5f);
    }

    public virtual void AttackRight() {
        if (isDead) {
            return;
        }
        currentControllerData.gamePlayerControllerAnimation.AttackRight();
        Invoke("AttackEffect", .5f);
    }

    public virtual void AttackEffect() {
        if (isDead) {
            return;
        }
        if (gamePlayerEffectAttack != null) {
            gamePlayerEffectAttack.Emit(1);
        }
    }

    public virtual void Attack() {
        if (isDead) {
            return;
        }

        bool shouldShoot = true;

        if (weaponPrimary != null) {
            if (weaponPrimary.isAuto) {
                weaponPrimary.Attack();
                shouldShoot = false;
            }
        }

        if (shouldShoot) {
            if (Time.time > currentControllerData.lastAttackTime + 1f) {
                currentControllerData.lastAttackTime = Time.time;
                StartCoroutine(AttackCo());
            }
        }
    }

    public virtual IEnumerator AttackCo() {
        yield return new WaitForSeconds(.5f);
        ActionAttack();
    }

    public virtual void CastAttack() {

        // NEGATED 2026-09-20: this was the only one of the file's 17 controllerReady guards
        // written without the `!`, so CastAttack returned whenever the actor WAS ready and the
        // ray attack -- ScoreAttack / Hit(1f) / InputAttack -- had never run in normal play.
        if (!controllerReady) {
            return;
        }

        if (!GameConfigs.isGameRunning) {
            return;
        }

        // if (Physics.Linecast(transform.position, currentControllerData.thirdPersonController.aimingDirection)) {

        //}

        //if(prefabName.IndexOf("norah") > -1) {
        //   distance = 300f;
        //}
        //else if(prefabName.IndexOf("jaime") > -1) {
        //   distance = 30f;
        //}
        //else {
        //   distance = 6f;
        //}

        RaycastHit[] hits;

        Vector3 directionAttack = GetAttackDirection();

        // Cast from chest height, not from transform.position. The actor's origin sits at its
        // FEET (y ~0.08) while an actor's own colliders span roughly y 0.1-4.3, so a ray from
        // the origin passed underneath every target: measured 0 hits at +0.0 against a target
        // 2.58 m away, 2 hits at +1.0.
        Vector3 originAttack = transform.position + (Vector3.up * attackHeightOffset);

        //Debug.DrawRay(originAttack, directionAttack * attackDistance);

        hits = Physics.RaycastAll(originAttack, directionAttack, attackDistance);

        // ONE ACTOR PAYS ONCE PER CAST. An actor carries two enabled colliders that both resolve
        // to it -- GamePlayerObject and GamePlayerCollider -- so a single torso hit appeared twice
        // in this list and scored twice: measured +20 for one attack where the intended award is
        // +10, and ScoreAttack broadcasts gameActionScore and writes SetStatScore, so the doubling
        // reached the HUD and the saved stat. Hit() happened to be saved by its own intervalHit
        // rate limit, which is why only the score showed it. Reused list, not a new HashSet per
        // cast, because this runs per attack per actor.
        castAttackHandled.Clear();

        int i = 0;
        while (i < hits.Length) {
            RaycastHit hit = hits[i];
            Transform hitObject = hit.transform;

            // No name filter. It used to be `name.IndexOf("Game") > -1`, which discarded a hit on
            // a Helmet, Facemask or Main collider BEFORE anything tried to resolve it, and made
            // whether an attack counted depend on which collider the ray reached. GetController
            // answers null for scenery, so it is the check that belongs here.
            if (hitObject != null) {
                GamePlayerController playerController = GetController(hitObject);

                if (playerController != null
                    && !castAttackHandled.Contains(playerController)) {

                    castAttackHandled.Add(playerController);

                    // AllowControllerInteraction is TRUE when the pair MAY interact -- every
                    // other call site negates it. This guard did not, and it returned rather
                    // than continued, so the ray only ever landed on a pair that is FORBIDDEN
                    // to interact (a sidekick, a dead actor, one entering or exiting) and
                    // abandoned every remaining hit in the list. Skip a disallowed hit and
                    // keep scanning the rest.
                    if (AllowControllerInteraction(playerController)) {

                        ScoreAttack();

                        playerController.Hit(1f);

                        playerController.InputAttack();
                    }
                }
            }

            // Renderer renderer = hit.collider.renderer;
            //if (renderer) {
            //    renderer.material.shader = Shader.Find("Transparent/Diffuse");
            //    renderer.material.color.a = 0.3F;
            //}
            i++;
        }

    }

    public virtual void ScoreAttack() {
        ScoreAttack(10);
    }

    public virtual void ScoreAttack(double score) {
        // ProgressScore, not a direct runtimeData write: the direct write skipped the
        // gameActionScore broadcast and SetStatScore, so ray-hit score never reached the HUD
        // or the saved stat. Every other award in this file goes through ProgressScore.
        //
        // Player only, like every other self-award in this file. CastAttack calls InputAttack on
        // the actor it hits, so a struck enemy swings back through its OWN CastAttack, and a hit
        // on the player landed here on the ENEMY -- whose ProgressScore writes the player-wide
        // SetStatScore. The saved score stat grew with every enemy (and sidekick) hit while the
        // round's own score did not, so stat and Results disagreed.
        if (!IsPlayerControlled) {
            return;
        }

        ProgressScore(score);
    }

    public virtual void ActionAttack() {

        //LogUtil.Log("GamePlayerController:ActionAttack:");

        //currentControllerData.thirdPersonController.ApplyAttack();

        //gamePlayerControllerAnimation.Attack();

        currentControllerData.gamePlayerControllerAnimation.Attack();

        Invoke("AttackEffect", .5f);

        //LogUtil.Log("Attacking:");

        // shoot ray for type of character

        CastAttack();

        AudioAttack();

        // Fire weapons

        if (weaponPrimary != null) {
            weaponPrimary.Attack();
        }


        // TODO wire up to weapons


        /*
     //LoadWeapons();
     
     if(weapons != null) {
         
         LogUtil.Log("Attacking: weapons:" + weapons);
         
         LogUtil.Log("Attacking: weapons.Count:" + weapons.Count);
         
         if(weapons.Count > 0) {
             //weapons[GamePlayerSlots.slotPrimary].AttackPrimary();
             //LogUtil.Log("Attacking: AttackPrimary:" + weapons[GamePlayerSlots.slotPrimary]);
         }
     }
     */
    }

    public virtual void ShootOne() {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        Shoot(1);
    }

    public virtual void Shoot(int number) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        AnimateShoot();

        //GameController.ProcessStatShot();

        runtimeData.savesLaunched += number;
        Messenger<double>.Broadcast(GameMessages.gameActionLaunch, number);
        Messenger<double>.Broadcast(GameMessages.gameActionAmmo, -number);
    }

    public virtual void FindGamePlayerCamera() {
        if (gameCameraSmoothFollow == null || gameCameraSmoothFollowGround == null) {
            foreach (GameCameraSmoothFollow cam in UnityObjectUtil.FindObjects<GameCameraSmoothFollow>()) {
                if (cam.name.Contains("Ground")) {
                    gameCameraSmoothFollowGround = cam;
                }
                else {
                    gameCameraSmoothFollow = cam;
                }
            }
        }
    }

    // ------------------------------------------------------------------------
    // AIM/LAUNCH

    float axisDeadZone = .05f;

    public virtual void UpdateAim(float x, float y) {

        FindGamePlayerCamera();

        GameObject model = gamePlayerModelHolder;
        float cameraAdjustment = 8f;
        axisDeadZone = .05f;

        if (Math.Abs(x) > axisDeadZone
            && Math.Abs(y) > axisDeadZone) {

            currentControllerData.currentPosition = model.transform.position;

            currentControllerData.currentAimPosition = -currentControllerData.currentPosition
                .WithX(currentControllerData.currentPosition.x + (x * 100))
                .WithY(currentControllerData.currentPosition.y + (y * 100));

            //float angle = Vector3.Angle(currentControllerData.currentPosition, currentControllerData.currentAimPosition);
            float dist = Vector3.Distance(currentControllerData.currentPosition, currentControllerData.currentAimPosition);

            model.transform.localScale = Mathf.Clamp(dist * .1f, .5f, 1.3f) * Vector3.one;

            Vector3 lookAtPos = model.transform.position + (currentControllerData.currentAimPosition * 10);

            model.transform.LookAt(lookAtPos);

            float amount = Mathf.Abs(dist);

            if (currentControllerData.gamePlayerEffectAim != null) {

                ParticleSystem.MainModule main = currentControllerData.gamePlayerEffectAim.main;
                main.startLifetime = amount / 400f;
                main.startSpeed = amount;

                currentControllerData.gamePlayerEffectAim.EnableEmission(true);
                currentControllerData.gamePlayerEffectAim.SetEmissionRate(amount * 2);
                //currentControllerData.gamePlayerEffectAim.startLifetime = amount / 400f;
                //currentControllerData.gamePlayerEffectAim.startSpeed = amount;
                currentControllerData.gamePlayerEffectAim.Play();
            }

            //currentControllerData.lineAim..SetLine3D(Color.white, model.transform.position, lookAtPos);

            //LogUtil.Log("UpdateAim:currentControllerData.currentAimPosition:", currentControllerData.currentAimPosition);

            if (gameCameraSmoothFollow != null) {
                gameCameraSmoothFollow.offset.x =
                    (gameCameraSmoothFollow.offsetInitial.x + -(x * cameraAdjustment));

                gameCameraSmoothFollow.offset.y =
                    (gameCameraSmoothFollow.offsetInitial.y + -(y * cameraAdjustment));

                gameCameraSmoothFollow.SetZoom(-((x + y) * cameraAdjustment));
            }
            if (gameCameraSmoothFollowGround != null) {
                gameCameraSmoothFollowGround.offset.x =
                    (gameCameraSmoothFollowGround.offsetInitial.x + -(x * cameraAdjustment));

                gameCameraSmoothFollowGround.offset.y =
                    (gameCameraSmoothFollowGround.offsetInitial.y + -(y * cameraAdjustment));

                gameCameraSmoothFollowGround.SetZoom(-((x + y) * cameraAdjustment));
            }

        }
        else {
            //AnimateShoot();           
            model.transform.localScale = Vector3.one;
            model.transform.rotation = gamePlayerHolder.transform.rotation;
            //model.transform.LookAt(gamePlayerModelHolder.transform.position);

            if (currentControllerData.gamePlayerEffectAim != null) {
                currentControllerData.gamePlayerEffectAim.EnableEmission(false);
                currentControllerData.gamePlayerEffectAim.SetEmissionRate(1);
                currentControllerData.gamePlayerEffectAim.Stop();
            }

            if (gameCameraSmoothFollow != null) {
                gameCameraSmoothFollow.Reset();
            }
            if (gameCameraSmoothFollowGround != null) {
                gameCameraSmoothFollowGround.Reset();
            }
        }
    }

    public virtual void AnimateShoot() {

        if (gamePlayerModelHolderModel != null) {
            foreach (Animation anim in gamePlayerModelHolderModel.GetComponentsInChildren<Animation>()) {
                if (anim != null) {
                    //gamePlayerControllerObject.animation.Play("emo_06");
                    //anim["emo_09"].normalizedSpeed = 2f;
                    anim["emo_09"].normalizedSpeed = 2f;
                    anim.Play("emo_09", PlayMode.StopAll);
                    //anim.Blend("emo_08");
                    //gamePlayerControllerObject.animation.Play("emo_10");
                    //gamePlayerControllerObject.animation.CrossFade("emo_09");
                    break;
                }
            }
        }
    }

    // ------------------------------------------------------------------------
    // AI/NAVAGENT

    public virtual void StartNavAgent() {

        if (!IsPlayerControlled && !isExiting) {
            //&& gameObject.Has<CharacterController>() && !isExiting) {

            if (currentControllerData.navMeshAgent != null) {
                currentControllerData.navMeshAgent.StartAgent();
            }
            if (currentControllerData.navMeshAgentController != null) {
                currentControllerData.navMeshAgentController.StartAgent();
            }
            if (currentControllerData.navMeshAgentFollowController != null) {
                currentControllerData.navMeshAgentFollowController.StartAgent();
            }

            currentControllerData.navAgentRunning = true;
        }
    }

    public virtual void StopNavAgent() {

        if (currentControllerData.navMeshAgent != null) {
            currentControllerData.navMeshAgent.StopAgent();
        }
        if (currentControllerData.navMeshAgentController != null) {
            currentControllerData.navMeshAgentController.StopAgent();
        }
        if (currentControllerData.navMeshAgentFollowController != null) {
            currentControllerData.navMeshAgentFollowController.StopAgent();
        }

        currentControllerData.navAgentRunning = false;
    }

    public virtual void SetNavAgentDestination(GameObject go) {

        currentTarget = go.transform;

        //StopNavAgent();

        //if (currentControllerData.navMeshAgent != null) {
        //    currentControllerData.navMeshAgent.destination = currentTarget.position;
        //}
        if (currentControllerData.navMeshAgentController != null) {
            currentControllerData.navMeshAgentController.nextDestination = currentTarget.position;
        }
        if (currentControllerData.navMeshAgentFollowController != null) {
            currentControllerData.navMeshAgentFollowController.targetFollow = currentTarget;
        }

        //StartNavAgent();
    }
    public virtual void TurnOffNavAgent() {
        if (currentControllerData.navAgentRunning) {
            if (currentControllerData.navMeshAgent != null) {
                //currentControllerData.navMeshAgent.Stop();
                StopNavAgent();
                currentControllerData.navAgentRunning = false;
            }
        }
    }

    public virtual void SyncNavAgent() {

        if (IsAgentState()) {

            /*
         if(navMeshAgent != null) {
             if(navMeshAgent.enabled) {
                 if(navMeshAgent.remainingDistance <= navMeshAgent.stoppingDistance + 1) {
                     //navMeshAgent.Stop();
                 }
             }
         }
         */
            if (isDead) {
                currentControllerData.navAgentRunning = false;
            }
        }
        else if (IsPlayerState()) {
            TurnOffNavAgent();
        }
        else if (IsUIState()) {
            TurnOffNavAgent();
        }
        else if (IsNetworkPlayerState()) {
            TurnOffNavAgent();
            CheckIfShouldRemove();
        }
    }

    // ------------------------------------------------------------------------
    // PROGRESSION

    public virtual void ProgressScores(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.scores += val;

        Messenger<double>.Broadcast(GameMessages.gameActionScores, val);

        GamePlayerProgress.SetStatScores(val);
    }

    public virtual void ProgressScore(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.score += val;

        Messenger<double>.Broadcast(GameMessages.gameActionScore, val);

        GamePlayerProgress.SetStatScore(val);
    }

    public virtual void ProgressAmmo(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.ammo += val;
        runtimeData.collectedAmmo += val;

        Messenger<double>.Broadcast(GameMessages.gameActionAmmo, val);

        GamePlayerProgress.SetStatAmmo(val);
    }

    public virtual void ProgressSave(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.saves += val;
        Messenger<double>.Broadcast(GameMessages.gameActionSave, val);

        GamePlayerProgress.SetStatSaves(val);
    }

    public virtual void ProgressAttack(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.attacks += val;
        Messenger<double>.Broadcast(GameMessages.gameActionAssetAttack, val);

        GamePlayerProgress.SetStatAttacks(val);
    }

    public virtual void ProgressDefend(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.defends += val;
        Messenger<double>.Broadcast(GameMessages.gameActionAssetDefend, val);

        GamePlayerProgress.SetStatDefends(val);
    }

    public virtual void ProgressRepair(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.repairs += val;
        Messenger<double>.Broadcast(GameMessages.gameActionAssetRepair, val);

        GamePlayerProgress.SetStatRepairs(val);
    }

    public virtual void ProgressBuild(double val) {

        if (!GameConfigs.isGameRunning) {
            return;
        }

        runtimeData.builds += val;
        Messenger<double>.Broadcast(GameMessages.gameActionAssetBuild, val);

        GamePlayerProgress.SetStatBuilds(val);
    }

    public virtual void GetPlayerProgress() {
        currentControllerData.currentRPGItem = GameProfileCharacters.Current.GetCurrentCharacterRPG();
        currentControllerData.currentPlayerProgressItem = GameProfileCharacters.Current.GetCurrentCharacterProgress();
    }

    public virtual void UpdatePlayerProgress(float energy, float health) {
        StartCoroutine(UpdatePlayerProgressCo(energy, health));
    }

    public virtual IEnumerator UpdatePlayerProgressCo(float energy, float health) {
        yield return new WaitForEndOfFrame();
        GameProfileCharacters.Current.CurrentCharacterAddGamePlayerProgressEnergyAndHealthRuntime(
            energy, health);
    }

    // ------------------------------------------------------------------------
    // FORCE

    public virtual void Tackle(GamePlayerController gamePlayerControllerTo) {
        Tackle(gamePlayerControllerTo, 1f);
    }

    public virtual void Tackle(GamePlayerController gamePlayerControllerTo, float power) {

        if (gamePlayerControllerTo == null) {
            return;
        }

        if (isDead) {
            return;
        }

        if (!AllowControllerInteraction(gamePlayerControllerTo)) {
            return;
        }


        if (currentControllerData.lastTackle + 1f < Time.time) {
            currentControllerData.lastTackle = Time.time;
        }
        else {
            return;
        }

        transform.LookAt(gamePlayerControllerTo.transform);

        //Jump();

        StopNavAgent();

        //Jump();

        currentControllerData.positionPlayer = transform.position;//.WithY(10);
        currentControllerData.positionTackler = gamePlayerControllerTo.transform.position;

        currentControllerData.gamePlayerControllerAnimation.Attack();

        //Attack();

        AddImpact(currentControllerData.positionTackler - currentControllerData.positionPlayer, power, false);

        StartNavAgent();
    }

    public virtual void AddForce(Vector3 dir, float force) {
        AddImpact(dir, force, false);
    }

    public virtual void AddForce(Vector3 dir, float force, bool damage) {
        AddImpact(dir, force, damage);
    }

    public virtual void AddForce(Vector3 dir, float force, bool damage, bool allowY) {
        AddImpact(dir, force, damage, allowY);
    }

    public virtual void AddImpact(Vector3 dir, float force) {
        AddImpact(dir, force, true);
    }
    // call this function to add an currentControllerData.impact force:
    public virtual void AddImpact(Vector3 dir, float force, bool damage, bool allowY = false) {

        if (isDead || isExiting) {
            currentControllerData.impact = Vector3.zero;
            return;
        }

        dir.Normalize();

        if (dir.y < 0 && allowY) {
            dir.y = 0;//-dir.y; // reflect down force on the ground
        }
        else if (!allowY) {
            dir.y = 0;
        }

        if (damage) {
            force = Mathf.Clamp(force, 0f, 100f);
        }

        //if(IsPlayerControlled 
        //   && runtimeData.goalFly == 0) {
        currentControllerData.impact += dir.normalized * force / (float)runtimeData.mass;
        //}
        if (damage) {
            runtimeData.hitCount++;

            if (IsPlayerControlled && damage) {

                HandlePlayerEffectsStateChange();

                UpdatePlayerProgress(
                    (float)(-.01f * Mathf.Clamp(force / 10f, .3f, 1f)),
                    (float)(-.01f * Mathf.Clamp(force / 10f, .3f, 1f)));
            }
        }

        //Debug.Log("AddImpact:name:" + transform.name + "currentControllerData.impact:" + currentControllerData.impact);
    }

    // call this function to add an currentControllerData.impact force:
    public virtual void AddImpactForce(Vector3 dir, float force) {

        Vector3 delta = dir * force / (float)runtimeData.mass;

        currentControllerData.impact += delta;

        ////Debug.Log("AddImpactForce:" + " delta:" + delta + " dir:" + dir + " force:" + force); 
    }

    internal virtual void GamePlayerBounceSet(float bounce) {

        if (runtimeData == null) {
            return;
        }

        if (GameController.IsGameplayWorldTypeStationary()) {
            // If stationary aff move back

            controllerData.currentGamePlayerPositionBounce =
                controllerData.currentGamePlayerPositionBounce.WithZ(bounce);
        }
    }

    // ------------------------------------------------------------------------
    // UPDATE / GAMEPLAY TYPES

    internal virtual void UpdateStationary() {

        if (GameController.IsGameplayWorldTypeStationary()) {

            if (GameConfigs.isGameRunning) {

                ////Debug.Log("UpdateStationary");

                controllerData.speedInfinite =
                    Mathf.Clamp(
                        Mathf.Lerp(
                            controllerData.speedInfinite,
                            controllerData.speedInfiniteTo, 1f * Time.deltaTime),
                        0, controllerData.speedInfiniteMax);

                GamePlayerMoveSpeedSet(controllerData.speedInfinite);

                ////Debug.Log("controllerData.speedInfinite:" + controllerData.speedInfinite);
                ////Debug.Log("controllerData.GamePlayerMoveSpeedGet:" + GamePlayerMoveSpeedGet());

                /*
                controllerData.currentGamePlayerPositionBounce =
                    Vector3.Lerp(
                        controllerData.currentGamePlayerPositionBounce,
                        Vector3.zero, 1000 * Time.deltaTime);
                        */
                //Messenger<Vector3, float>.Broadcast(
                //    GamePlayerMessages.PlayerCurrentDistance,
                //    controllerData.moveGamePlayerPosition,
                //    controllerData.speedInfinite);
            }
        }
    }

    internal virtual void UpdateStationaryLate() {

        if (GameController.IsGameplayWorldTypeStationary()) {

            if (GameConfigs.isGameRunning) {

                controllerData.currentGamePlayerPosition.z = transform.position.z;

                controllerData.overallGamePlayerPosition.z += controllerData.currentGamePlayerPosition.z;
                //overallGamePlayerPosition.z = currentGamePlayerPosition.z;

                controllerData.moveGamePlayerPosition.z =
                    Mathf.Lerp(controllerData.moveGamePlayerPosition.z,
                        controllerData.currentGamePlayerPosition.z, .3f * Time.deltaTime);

                controllerData.moveGamePlayerPosition.x =
                    Mathf.Lerp(controllerData.moveGamePlayerPosition.x,
                        controllerData.moveGamePlayerPositionTo.x, gamePlayerMoveSpeed / 10f * Time.deltaTime);

                if (controllerData.currentGamePlayerPosition.y < -1) {

                    GamePlayerBounceSet(0);

                    GamePlayerMoveSpeedSet(0);

                    controllerData.moveGamePlayerPosition =
                        controllerData.moveGamePlayerPosition.WithY(-4).WithZ(0);

                    Die();
                }

                transform.position =
                    Vector3.Lerp(
                        transform.position,
                        transform.position
                            .WithX(controllerData.moveGamePlayerPosition.x)
                            .WithZ(-controllerData.moveGamePlayerPosition.z),// * controllerData.currentGamePlayerPositionBounce.z),
                        controllerData.speedInfinite * Time.deltaTime);

            }
        }
    }

    // ------------------------------------------------------------------------
    // UPDATE PHYSICS

    // Below this, an impact has no meaningful motion left in it. It decays by Lerp, which
    // approaches zero without reaching it, so without a floor it stays "almost zero" forever.
    public static float impactMoveThreshold = .0001f;

    // CharacterController.Move DEPENETRATES on every call, even for zero motion. Every actor
    // carries the same oversized capsule, so a call per frame shoves the actor out of whatever
    // it overlaps. While alive the NavMeshAgent re-pins the transform each frame and hides it;
    // once dead the agent is disabled and enemies have no gravity (no third person controller),
    // so the drift accumulates permanently and the corpse creeps off the ground.
    //
    // So only move when there is actually an impact to apply, and never for a dead actor.

    public virtual bool ShouldApplyImpactMove() {

        if (currentControllerData == null) {
            return false;
        }

        if (isDead || isExiting) {
            return false;
        }

        return currentControllerData.impact.sqrMagnitude > impactMoveThreshold;
    }

    public virtual void UpdatePhysicsState() {

        if (!controllerReady) {
            return;
        }

        if (controllerData.lastUpdatePhysics + .2f < Time.time) {
            controllerData.lastUpdatePhysics = Time.time;
        }
        else {
            if (!IsPlayerControlled) {
                //return;
            }
        }

        if (GameController.IsGameplayType(GameplayType.gameDasher)) {

            // The CharacterController can be null/destroyed (e.g. while the game is paused, when the
            // player actor is being torn down). Accessing .enabled on a destroyed Collider throws a
            // NullReferenceException EVERY FRAME from Update -> UpdatePhysicsState, spamming the log and
            // tanking input responsiveness (pre-existing; surfaced as pause lag/hang, 2026-07-20).
            if (ShouldApplyImpactMove()
                && currentControllerData.characterController != null
                && currentControllerData.characterController.enabled) {
                currentControllerData.characterController.Move(currentControllerData.impact * Time.deltaTime);
            }

            // consumes the currentControllerData.impact energy each cycle:
            currentControllerData.impact = Vector3.Lerp(currentControllerData.impact, Vector3.zero, 5 * Time.deltaTime);
            //}

            //Debug.Log("UpdatePhysicStateCo:currentControllerData.impact:" + currentControllerData.impact);
        }

        UpdatePlayerEffectsState();

        //StartCoroutine(UpdatePhysicStateCo());
    }

    public virtual IEnumerator UpdatePhysicStateCo() {

        //Vectrosity.VectorLine.SetLine (Color.red, transform.position, currentControllerData.impact);

        //if (currentControllerData.characterController.enabled) {
        //    currentControllerData.characterController.Move(currentControllerData.impact * Time.deltaTime);
        // }
        if (currentControllerData.characterController.enabled) {
            currentControllerData.characterController.Move(currentControllerData.impact * 3 * Time.deltaTime);
        }

        // consumes the currentControllerData.impact energy each cycle:
        currentControllerData.impact = Vector3.Lerp(currentControllerData.impact, Vector3.zero, 5 * Time.deltaTime);

        //}

        UpdatePlayerEffectsState();

        yield return null;
        //new WaitForFixedUpdate();

    }

    // ------------------------------------------------------------------------
    // UPDATE / EFFECTS

    public virtual void HandlePlayerEffectsStateChange() {
        currentControllerData.lastPlayerEffectsTrailUpdate = 0;
        currentControllerData.lastPlayerEffectsBoostUpdate = -1f;
        currentControllerData.lastPlayerEffectsGroundUpdate = -1f;
        UpdatePlayerEffectsState();
    }

    public virtual void UpdatePlayerEffectsState() {

        if (!controllerReady) {
            return;
        }

        if (IsPlayerControlled) {

            currentControllerData.trailTime =
                (Math.Abs(currentControllerData.impact.x) +
                Math.Abs(currentControllerData.impact.y) +
                Math.Abs(currentControllerData.impact.z)) * 5f;

            PlayerEffectTrailBoostTime(currentControllerData.trailTime * currentControllerData.thirdPersonController.moveSpeed);
            PlayerEffectTrailGroundTime(-currentControllerData.trailTime + currentControllerData.thirdPersonController.moveSpeed);

            HandlePlayerEffectsTick();
        }

        // consumes the currentControllerData.impact energy each cycle:
        //currentControllerData.impact = Vector3.Lerp(currentControllerData.impact, Vector3.zero, 5 * Time.deltaTime);
    }

    // ------------------------------------------------------------------------
    // AUDIO

    public virtual void AudioAttack() {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (currentControllerData.lastAudioPlayedAttack + 1 > Time.time) {
            return;
        }
        else {
            currentControllerData.lastAudioPlayedAttack = Time.time;

            // TODO add random/dynamic set

            if (currentControllerData.soundAttack == null) {

                currentControllerData.soundAttack = gameCharacter.data.GetSoundByType(GameDataActionKeys.attack);
            }

            GameAudio.PlayEffect(currentControllerData.soundAttack.code);
        }
    }

    public virtual void AudioHit() {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (currentControllerData.lastAudioPlayedHit + 1 > Time.time) {
            return;
        }
        else {
            currentControllerData.lastAudioPlayedHit = Time.time;
        }

        if (currentControllerData.soundHit == null) {

            currentControllerData.soundHit = gameCharacter.data.GetSoundByType(GameDataActionKeys.hit);
        }

        GameAudio.PlayEffect(transform, currentControllerData.soundHit.code);
    }

    public virtual void AudioDie() {
        if (!GameConfigs.isGameRunning) {
            return;
        }

        if (currentControllerData.lastAudioPlayedDie + 1 > Time.time) {
            return;
        }
        else {
            currentControllerData.lastAudioPlayedDie = Time.time;
        }

        if (controllerState == GamePlayerControllerState.ControllerPlayer) {

            GameAudioController.PlaySoundPlayerEnd();
        }

        if (currentControllerData.soundDie == null) {
            currentControllerData.soundDie = gameCharacter.data.GetSoundByType(GameDataActionKeys.death);
        }

        GameAudio.PlayEffect(transform, currentControllerData.soundDie.code);
    }

    // ------------------------------------------------------------------------
    // NETWORK

#if USE_GAME_LIB_GAMEVERSES || ENABLE_FEATURE_NETWORKING

    public virtual void UpdateNetworkContainer(string uid) {

        uniqueId = uid;

        if (!AppConfigs.featureEnableNetworking || !GameConfigs.useNetworking) {
            return;
        }

        FindNetworkContainer(uniqueId);

        if (currentNetworkPlayerContainer != null) {
#if NETWORK_USE_UNITY || NETWORK_PHOTON
            currentNetworkPlayerContainer.networkViewObject.observed = currentNetworkPlayerContainer;
#endif
            currentNetworkPlayerContainer.gamePlayer = gameObject;
            if (currentControllerData.thirdPersonController != null) {
                currentNetworkPlayerContainer.currentSpeedNetwork = currentControllerData.thirdPersonController.moveSpeed;
                currentNetworkPlayerContainer.verticalInputNetwork = currentControllerData.thirdPersonController.verticalInput;
                currentNetworkPlayerContainer.horizontalInputNetwork = currentControllerData.thirdPersonController.horizontalInput;
            }
            currentNetworkPlayerContainer.running = true;
        }
    }

    public virtual Gameverses.GameNetworkPlayerContainer FindNetworkContainer(string uid) {

        if (!AppConfigs.featureEnableNetworking || !GameConfigs.useNetworking) {
            return null;
        }

        if (currentNetworkPlayerContainer != null) {
            if (currentNetworkPlayerContainer.uniqueId == uid) {
                return currentNetworkPlayerContainer;
            }
        }

        if (Time.time > currentControllerData.lastNetworkContainerFind + 5f) {
            currentControllerData.lastNetworkContainerFind = Time.time;
            if (GameController.Instance.gameState == GameStateGlobal.GameStarted) {
                foreach (Gameverses.GameNetworkPlayerContainer playerContainer
                         in UnityObjectUtil.FindObjects<Gameverses.GameNetworkPlayerContainer>()) {
                    if (playerContainer.uniqueId == uid) {
                        currentNetworkPlayerContainer = playerContainer;
                        return currentNetworkPlayerContainer;
                    }
                }
            }
        }

        return null;
    }

    public virtual bool HasNetworkContainer(string uid) {

        foreach (Gameverses.GameNetworkPlayerContainer playerContainer
                 in UnityObjectUtil.FindObjects<Gameverses.GameNetworkPlayerContainer>()) {
            if (playerContainer.uniqueId == uid) {
                currentNetworkPlayerContainer = playerContainer;
                return true;
            }
        }

        return false;
    }

    public virtual void UpdateNetworkContainerFromSource(string uid) {

        uniqueId = uid;

        FindNetworkContainer(uniqueId);

        if (currentNetworkPlayerContainer != null) {
            if (currentControllerData.thirdPersonController != null) {
                currentNetworkPlayerContainer.currentSpeedNetwork = currentControllerData.thirdPersonController.moveSpeed;
                currentNetworkPlayerContainer.verticalInputNetwork = currentControllerData.thirdPersonController.verticalInput;
                currentNetworkPlayerContainer.horizontalInputNetwork = currentControllerData.thirdPersonController.horizontalInput;
            }
            currentNetworkPlayerContainer.running = true;
        }
    }
#endif

    // ------------------------------------------------------------------------
    // CONTEXT CONTROLLER

    public virtual void ChangeContextState(GamePlayerContextState contextStateTo) {
        //if (contextStateTo != contextState) {
        contextState = contextStateTo;

        if (currentControllerData.thirdPersonController != null) {
            currentControllerData.thirdPersonController.isNetworked = false;
        }

        if (contextState == GamePlayerContextState.ContextFollowAgent
            || contextState == GamePlayerContextState.ContextFollowAgentAttack
            || contextState == GamePlayerContextState.ContextRandom
            || contextState == GamePlayerContextState.ContextScript) {
            if (currentControllerData.navMeshAgent != null) {
                // TODO load script or look for character input.
                currentControllerData.navMeshAgent.enabled = true;
            }
        }
        else if (contextState == GamePlayerContextState.ContextInput
                 || contextState == GamePlayerContextState.ContextInputVehicle
                 || contextState == GamePlayerContextState.ContextFollowInput) {
            if (currentControllerData.navMeshAgent != null) {
                currentControllerData.navMeshAgent.isStopped = true;
                //navMeshAgent.enabled = false;
            }
        }
        else if (contextState == GamePlayerContextState.ContextNetwork) {
            if (currentControllerData.navMeshAgent != null) {
                currentControllerData.navMeshAgent.isStopped = true;
                //navMeshAgent.enabled = false;
            }
            currentControllerData.thirdPersonController.isNetworked = true;
        }
        else if (contextState == GamePlayerContextState.ContextUI) {
            if (currentControllerData.navMeshAgent != null) {
                currentControllerData.navMeshAgent.isStopped = true;
                //navMeshAgent.enabled = false;
            }
        }
        //}
    }

    // ------------------------------------------------------------------------
    // INPUT

    public override bool HitObject(GameObject go, InputTouchInfo inputTouchInfo) {
        Ray screenRay = Camera.main.ScreenPointToRay(inputTouchInfo.position3d);
        RaycastHit hit;

        if (Physics.Raycast(screenRay, out hit, Mathf.Infinity) && hit.transform != null) {
            if (hit.transform.gameObject == go) {
                LogUtil.Log("HitObject GameActor");
                return true;
            }
        }
        return false;
    }

    public override void OnInputUp(InputTouchInfo touchInfo) {
        //LogUtil.Log("OnInputDown GameActor");
    }

    // ------------------------------------------------------------------------
    // ITEMS

    public virtual void HandleItemProperties() {

        //float tParam = 0f;
        //float valToBeLerped = 15f;
        //float speed = 0.3f;
        //if (tParam < 1) {
        //    tParam += Time.deltaTime * speed; //This will increment tParam based on Time.deltaTime multiplied by a speed multiplier
        //    //valToBeLerped = Mathf.Lerp(0, 3, tParam);
        //}

        // speed

        if (currentControllerData.modifierItemSpeedLerp < 1f) {

            currentControllerData.modifierItemSpeedLerp += Time.deltaTime / (currentControllerData.modifierItemSpeedLerpTime * 1000);

            currentControllerData.modifierItemSpeedCurrent = Mathf.Lerp(
                currentControllerData.modifierItemSpeedCurrent,
                currentControllerData.modifierItemSpeedMin,
                currentControllerData.modifierItemSpeedLerp);

            currentControllerData.modifierItemSpeedCurrent = Mathf.Clamp(
                currentControllerData.modifierItemSpeedCurrent, 0, 5);
        }

        // scale

        if (currentControllerData.modifierItemScaleLerp < 1f) {

            currentControllerData.modifierItemScaleLerp += Time.deltaTime / (currentControllerData.modifierItemScaleLerpTime * 1000);

            currentControllerData.modifierItemScaleCurrent = Mathf.Lerp(
                currentControllerData.modifierItemScaleCurrent,
                currentControllerData.modifierItemScaleMin,
                currentControllerData.modifierItemScaleLerp);

            currentControllerData.modifierItemScaleCurrent = Mathf.Clamp(
                currentControllerData.modifierItemScaleCurrent, 0, 5);
        }

        // fly

        /*
        if (currentControllerData.modifierItemFlyLerp < 1f) {
            
            currentControllerData.modifierItemFlyLerp += Time.deltaTime / (currentControllerData.modifierItemFlyLerpTime * 1000);
            
            currentControllerData.modifierItemFlyCurrent = Mathf.Lerp(
                currentControllerData.modifierItemFlyCurrent, 
                currentControllerData.modifierItemFlyMin, 
                currentControllerData.modifierItemFlyLerp);     
            
            currentControllerData.modifierItemFlyCurrent = Mathf.Clamp(
                currentControllerData.modifierItemFlyCurrent, 0, 5);
        }
        */

        HandleActionGoalNextFlyFlap();
    }

    // ------------------------------------------------------------------------
    // ITEMS - FLY GOALS

    public void HandleActionGoalNextFlyFlap() {

        if (runtimeData.goalFly > 0) {

            GameZoneGoalMarker marker = GameZoneGoalMarker.GetMarker();

            if (marker != null) {

                ////Debug.Log("marker:" + marker.name);
                // goalFly position

                GameObject gameGoalNext = marker.gameObject;

                Vector3 modifierItemGoalNextPosCurrent =
                    GetPositionValue(
                        GamePlayerModifierKeys.modifierItemGoalNextPosCurrent, gameObject.transform.position);

                Vector3 modifierItemGoalNextPosMin =
                    GetPositionValue(
                        GamePlayerModifierKeys.modifierItemGoalNextPosMin, gameObject.transform.position);

                Vector3 modifierItemGoalNextPosMax =
                    GetPositionValue(
                        GamePlayerModifierKeys.modifierItemGoalNextPosMax, gameGoalNext.transform.position);

                float modifierItemGoalNextPosStartTime =
                    GetModifierValue(
                        GamePlayerModifierKeys.modifierItemGoalNextPosStartTime, 0);

                modifierItemGoalNextPosCurrent = gameObject.transform.position;
                modifierItemGoalNextPosMax = gameGoalNext.transform.position;

                //float distanceFull = Vector3.Distance(modifierItemGoalNextPosMin, modifierItemGoalNextPosMax);
                float distanceCurrent = Vector3.Distance(modifierItemGoalNextPosCurrent, modifierItemGoalNextPosMax);

                //float modifierItemGoalNextPosDistance = 
                //        GetModifierValue(
                //           GamePlayerModifierKeys.modifierItemGoalNextPosDistance, distanceFull);

                //float lastTimeGoalFlyFlap = 
                //    GetModifierValue(
                //        GamePlayerTimeKeys.lastTimeGoalFlyFlap, 0);

                // float currentFlyFactor = 0f;
                //float duration = Mathf.RoundToInt(distanceFull / 5f);

                //float steps = Mathf.RoundToInt(distanceFull / 5f);
                //float step = 0.1f;

                // handle step

                //float modifierItemGoalNextPosSteps = 
                //    GetModifierValue(
                //        GamePlayerModifierKeys.modifierItemGoalNextPosSteps, steps);

                //float modifierItemGoalNextPosStep = 
                //    GetModifierValue(
                //       GamePlayerModifierKeys.modifierItemGoalNextPosStep, step);

                //

                if (Mathf.Abs(distanceCurrent) > 3f) {
                    Jump(.75f);
                }

                if (modifierItemGoalNextPosStartTime == 0) {
                    modifierItemGoalNextPosStartTime = Time.time;
                    SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosStartTime, modifierItemGoalNextPosStartTime);
                }

                // easing

                //if (Time.time - modifierItemGoalNextPosStartTime <= duration) {
                //    currentFlyFactor = (float)AnimationEasing.QuadEaseInOut(
                //        Time.time - modifierItemGoalNextPosStartTime, 0, 1, duration);
                //}

                if (gameObject.transform.position.y < UnityEngine.Random.Range(1.3f, 1.8f)) { //UnityEngine.Random.Range(1f, 2f)) {

                    // jagged jumps
                    //if (Mathf.Abs(distanceCurrent) > .5f) {
                    //    Jump(.05f);
                    //}

                    if (GameController.IsGameplayWorldTypeStationary()) {

                    }
                    else {

                        Vector3 dir = gameGoalNext.transform.position - transform.position;
                        dir.y = distanceCurrent / 2f;//UnityEngine.Random.Range(120f, 200f);
                        currentControllerData.impact = Vector3.zero;
                        AddImpactForce(dir, UnityEngine.Random.Range(1.3f, 1.8f));
                    }
                }


                //// TODO - hook to controller type - update controls temporarily
                //Vector3 axisInput = Vector3.zero;
                //float directionX = transform.position.x;

                //axisInput.WithX(directionX/Math.Abs(directionX));

                //OnInputAxis(GameTouchInputAxis.inputAxisMove, axisInput);

                //}

                //modifierItemGoalNextPosMax = MathUtil.LerpPercent(modifierItemGoalNextPosMax, gameGoalNext.transform.position, .1f);

                SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosCurrent, modifierItemGoalNextPosCurrent);
                SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosMin, modifierItemGoalNextPosMin);
                SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosMax, modifierItemGoalNextPosMax);

                //SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosStep, modifierItemGoalNextPosStep);

                if (currentControllerData.thirdPersonController != null) {
                    //if (currentControllerData.thirdPersonController.IsJumping()) {
                    //transform.position = modifierItemGoalNextPosCurrent;
                    //}
                }

                if (Math.Abs(distanceCurrent) < 1) {
                    ResetActionFlyFlap();
                }
            }
        }
    }

    public void ResetActionFlyFlap() {

        HandleItemStateGoalFly(-1);

        SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosCurrent, gameObject.transform.position);
        SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosMin, gameObject.transform.position);
        SetPositionValue(GamePlayerModifierKeys.modifierItemGoalNextPosMax, gameObject.transform.position);
        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosLerp, 0);

        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosStartTime, 0);
        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosCurrent, 0);
        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosDistance, 0);
        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosStep, 0);
        SetModifierValue(GamePlayerModifierKeys.modifierItemGoalNextPosSteps, 0);
    }

    public class GamePlayerModifierKeys {
        public static string modifierItemGoalNextCurrent = "modifierItemGoalNextCurrent";
        public static string modifierItemGoalNextMin = "modifierItemGoalNextMin";
        public static string modifierItemGoalNextMax = "modifierItemGoalNextMax";
        public static string modifierItemGoalNextLerp = "modifierItemGoalNextLerp";
        public static string modifierItemGoalNextPosCurrent = "modifierItemGoalNextPosCurrent";
        public static string modifierItemGoalNextPosMin = "modifierItemGoalNextPosMin";
        public static string modifierItemGoalNextPosMax = "modifierItemGoalNextPosMax";
        public static string modifierItemGoalNextPosLerp = "modifierItemGoalNextPosLerp";
        public static string modifierItemGoalNextPosStartTime = "modifierItemGoalNextPosStartTime";
        public static string modifierItemGoalNextPosDistance = "modifierItemGoalNextPosDistance";
        public static string modifierItemGoalNextPosSteps = "modifierItemGoalNextPosSteps";
        public static string modifierItemGoalNextPosStep = "modifierItemGoalNextPosStep";
    }

    public class GamePlayerTimeKeys {

        public static string lastTimeFlyFlap = "lastTimeFlyFlap";
        public static string lastTimeGoalFlyFlap = "lastTimeGoalFlyFlap";
    }

    public GamePlayerControllerData currentControllerData {
        get {
            return controllerData;
        }
    }

    void SetModifierValue(string key, float val) {

        currentControllerData.modifiers.Set(key, val);

    }

    float GetModifierValue(string key, float defaultValue) {

        if (!currentControllerData.modifiers.ContainsKey(key)) {
            currentControllerData.modifiers.Set(key, defaultValue);
        }

        return currentControllerData.modifiers.Get(key);
    }

    void SetPositionValue(string key, Vector3 val) {

        if (controllerData == null) {
            return;
        }

        currentControllerData.positions.Set(key, val);

    }

    Vector3 GetPositionValue(string key, Vector3 defaultValue) {

        if (!currentControllerData.positions.ContainsKey(key)) {
            currentControllerData.positions.Set(key, defaultValue);
        }

        return currentControllerData.positions.Get(key);
    }

    public Vector3 initialScale = Vector3.one;

    // ------------------------------------------------------------------------
    // ITEMS RPG

    public virtual void HandleRPGProperties() {

        if (IsPlayerControlled) {

            if (currentControllerData.currentRPGItem == null
                || currentControllerData.currentPlayerProgressItem == null
                || currentControllerData.lastRPGModTime < Time.time) {
                currentControllerData.lastRPGModTime = Time.time + 3f;
                GetPlayerProgress();
            }

            currentControllerData.runtimeRPGData.modifierSpeed =
                currentControllerData.currentRPGItem.GetSpeed();

            currentControllerData.runtimeRPGData.modifierEnergy =
                currentControllerData.currentRPGItem.GetEnergy()
                + currentControllerData.currentPlayerProgressItem.GetGamePlayerProgressEnergy();

            currentControllerData.runtimeRPGData.modifierHealth =
                currentControllerData.currentRPGItem.GetHealth()
                + currentControllerData.currentPlayerProgressItem.GetGamePlayerProgressHealth();

            currentControllerData.runtimeRPGData.modifierAttack =
                currentControllerData.currentRPGItem.GetAttack()
                + currentControllerData.currentPlayerProgressItem.GetGamePlayerProgressEnergy();

            currentControllerData.runtimeRPGData.modifierScale =
                currentControllerData.currentRPGItem.GetScale();

            // HANDLE ITEM RUNTIME

            // SCALE

            ////Debug.Log("modifierScale:" + currentControllerData.runtimeRPGData.modifierScale);
            ////Debug.Log("modifierItemScaleCurrent:" + currentControllerData.modifierItemScaleCurrent);

            Vector3 scalePos =
                initialScale
                * Mathf.Clamp((float)currentControllerData.runtimeRPGData.modifierScale
                * currentControllerData.modifierItemScaleCurrent, .4f, 2.4f);

            ////Debug.Log("scalePos:" + scalePos);

            transform.localScale = scalePos;

            // SPEED

            float modifiedItem = Mathf.Clamp
                (currentControllerData.modifierItemSpeedCurrent, .3f, 4f);

            // FLY / JUMP

            float modifiedFly = Mathf.Clamp(
                currentControllerData.modifierItemFlyCurrent, .3f, 4f);

            if (modifiedFly > 1.0) {
                ///Jump();
            }

            // POWER

            float modifiedPower =
                (float)(currentControllerData.runtimeRPGData.modifierSpeed +
                currentControllerData.runtimeRPGData.modifierEnergy);

            float baseWalkSpeed = 5f;
            float baseTrotSpeed = 12f;
            float baseRunSpeed = 24f;

            float modifiedRunSpeed = Mathf.Clamp(baseRunSpeed * modifiedPower, 14, 24) * modifiedItem;
            float modifiedTrotSpeed = Mathf.Clamp(baseTrotSpeed * modifiedPower, 9, 14) * modifiedItem;
            float modifiedWalkSpeed = Mathf.Clamp(baseWalkSpeed * modifiedPower, 4, 8) * modifiedItem;

            if (currentControllerData.thirdPersonController != null) {

                currentControllerData.thirdPersonController.walkSpeed = modifiedRunSpeed;
                currentControllerData.thirdPersonController.trotSpeed = modifiedTrotSpeed;
                currentControllerData.thirdPersonController.runSpeed = modifiedRunSpeed;

                currentControllerData.thirdPersonController.inAirControlAcceleration = 3;
                currentControllerData.thirdPersonController.jumpHeight = .8f;
                currentControllerData.thirdPersonController.extraJumpHeight = 1f;
                currentControllerData.thirdPersonController.trotAfterSeconds = .5f;
                currentControllerData.thirdPersonController.getUserInput = false;
                currentControllerData.thirdPersonController.capeFlyGravity = 8f;
                currentControllerData.thirdPersonController.gravity = 16f;

                if (GameController.IsGameplayWorldTypeStationary()) {
                    currentControllerData.thirdPersonController.inAirControlAcceleration = 7f;
                    currentControllerData.thirdPersonController.jumpHeight = 7f;
                    currentControllerData.thirdPersonController.extraJumpHeight = 7f;
                    currentControllerData.thirdPersonController.gravity = 100f;
                    currentControllerData.thirdPersonController.capeFlyGravity = 100f;


                    currentControllerData.thirdPersonController.walkSpeed = 40f;
                    currentControllerData.thirdPersonController.trotSpeed = 40f;
                    currentControllerData.thirdPersonController.runSpeed = 50f;
                }
                else {
                    OnJumpPropertiesSet();
                }
            }

            if (currentControllerData.gamePlayerControllerAnimation != null) {

                if (currentControllerData.gamePlayerControllerAnimation.animationData != null) {
                    currentControllerData.gamePlayerControllerAnimation.animationData.runSpeedScale =
                        Mathf.Clamp(0.1f * modifiedRunSpeed / baseRunSpeed, 1.5f, 2.8f);

                    currentControllerData.gamePlayerControllerAnimation.animationData.walkSpeedScale =
                        Mathf.Clamp(0.1f * modifiedWalkSpeed / baseWalkSpeed, 1.2f, 1.8f);
                }
            }
        }

    }

    // ------------------------------------------------------------------------
    // HANDLE CONTROLS

    public virtual IEnumerator InitControlsCo() {

        if (gamePlayerHolder != null) {

            // 
            // CHARACTER

            if (gameObject == null) {
                yield break;
            }

            yield return new WaitForEndOfFrame();

            InitActorPlayerController();

            InitActorThirdPersonController();

            // 
            // AGENTS
            InitActorNavMeshAgent();

            InitActorAgentFollow();

            InitActorStateRandom();

            InitActorAnimation();

            InitActorShadow();

            StartNavAgent();

            if (currentControllerData.thirdPersonController != null) {
                currentControllerData.thirdPersonController.Reset();
            }

            if (controllerState == GamePlayerControllerState.ControllerAgent
                || controllerState == GamePlayerControllerState.ControllerSidekick) {
                currentControllerData.navMeshAgent.enabled = true;
            }

            yield return new WaitForEndOfFrame();
        }
    }

    private void InitActorPlayerController() {

        // remove all components

        //Destroy(gameObject.GetComponent<GamePlayerNavMeshAgentFollowController>());
        //Destroy(gameObject.GetComponent<GamePlayerNavMeshAgentController>());
        //Destroy(gameObject.GetComponent<NavMeshAgent>());
        //Destroy(gameObject.GetComponent<GamePlayerControllerAnimation>());
        //Destroy(gameObject.GetComponent<GamePlayerThirdPersonController>());
        //Destroy(gameObject.GetComponent<CharacterController>());

        // COLLISION

        if (currentControllerData.gamePlayerCollision == null) {
            currentControllerData.gamePlayerCollision = gameObject.Get<GamePlayerCollision>();
        }

        // CURRENT GAME CONTROLLER

        currentControllerData.gamePlayerController = GetController(transform);

        // CHARACTER CONTROLLER

        currentControllerData.characterController = gameObject.GetOrSet<CharacterController>();

        // A pooled actor that died with its capsule switched off (see Die) gets the SAME
        // disabled component back here, and an actor whose capsule never re-enables cannot
        // be moved or hit. Re-arm per life, before the sizing below.

        currentControllerData.characterController.enabled = true;

        // slopeLimit and stepOffset had the literals 45 and .3 here while the fields
        // holding exactly those numbers sat unread three thousand lines up. Read them.

        currentControllerData.characterController.slopeLimit = characterSlopeLimit;
        currentControllerData.characterController.stepOffset = characterStepOffset;

        ApplyCharacterCapsule();
    }

    // ------------------------------------------------------------------------
    // CHARACTER HUD HEIGHT
    //
    // The world health bar (GamePlayerHolder/HUD) sits at one prefab height, but the models
    // differ a lot (droid-box top ~1.3, zombie-dog ~3.7 in holder units), so one height either
    // floats far above the small bots or buries the bar in the big ones. An authored hud_height
    // on the character data moves it; absent = the prefab's own value, so every character and
    // game without the field is unchanged. Re-applied per character load like the capsule, so a
    // pooled actor reused for another character takes the new height.

    Vector3 hudPrefabLocalPosition;
    bool hudPrefabLocalPositionRead = false;

    public virtual void ApplyCharacterHUDHeight() {

        if (gamePlayerHolder == null) {
            return;
        }

        Transform hud = gamePlayerHolder.transform.Find("HUD");

        if (hud == null) {
            return;
        }

        if (!hudPrefabLocalPositionRead) {
            hudPrefabLocalPositionRead = true;
            hudPrefabLocalPosition = hud.localPosition;
        }

        GameCharacter characterData = GameCharacters.Instance.GetById(characterCode);

        if (characterData != null
            && characterData.data != null
            && characterData.data.HasHudHeight()) {

            hud.localPosition = hudPrefabLocalPosition.WithY((float)characterData.data.hud_height);
        }
        else {
            hud.localPosition = hudPrefabLocalPosition;
        }
    }

    // ------------------------------------------------------------------------
    // CHARACTER CAPSULE

    /// <summary>
    /// Size the movement capsule for the character this actor is actually wearing.
    ///
    /// Every actor used to get the same capsule -- radius 1.88, height 4.88, centre y
    /// 2.39 -- no matter what was in it. Measured against the shipped models that is
    /// roughly 4x too big for a droid (0.30 tall in model units, so 1.20 in actor-root
    /// units) and too short for the boss (1.90 -> 7.60). An oversized capsule is not
    /// cosmetic: CharacterController depenetrates against it, so a small enemy shoves
    /// the player from well outside its own silhouette, and every actor's pickup reach
    /// is derived from this radius in BaseGamePlayerItem.GetCollectReach.
    ///
    /// The authored size lives on the character record (capsule_radius/height/center_y)
    /// and is OPTIONAL: a character with none keeps the serialised defaults, so this is
    /// additive against data that has not been updated. Read by characterCode rather
    /// than off the gameCharacter field, because InitControlsCo can run before
    /// LoadCharacterCo has populated it.
    /// </summary>
    public virtual void ApplyCharacterCapsule() {

        if (currentControllerData == null
            || currentControllerData.characterController == null) {
            return;
        }

        float radius = characterRadius;
        float height = characterHeight;
        Vector3 center = characterCenter;

        GameCharacter characterData = GameCharacters.Instance.GetById(characterCode);

        if (characterData != null
            && characterData.data != null
            && characterData.data.HasCapsule()) {

            radius = (float)characterData.data.capsule_radius;
            height = (float)characterData.data.capsule_height;
            center = characterCenter.WithY((float)characterData.data.capsule_center_y);
        }

        // Unity silently clamps a capsule shorter than its own diameter into a sphere,
        // which would make an authored "short and wide" actor taller than it asked for
        // without saying so. Do the clamp here so the value we set is the value we get.

        height = Mathf.Max(height, radius * 2f);

        currentControllerData.characterController.radius = radius;
        currentControllerData.characterController.height = height;
        currentControllerData.characterController.center = center;
    }

    private void InitActorThirdPersonController() {
        // 
        // PLAYER CONTROLLERS

        if ((contextState == GamePlayerContextState.ContextInput
            || contextState == GamePlayerContextState.ContextInputVehicle
            || contextState == GamePlayerContextState.ContextFollowInput
            && !IsUIState())
            || IsNetworkPlayerState()) {

            currentControllerData.thirdPersonController =
                gameObject.GetOrSet<GamePlayerThirdPersonController>();

            currentControllerData.thirdPersonController.ownerController = this;
            currentControllerData.thirdPersonController.Init();

            HandleRPGProperties();
        }
    }

    private void InitActorNavMeshAgent() {
        if (ShouldHaveNavAgent()) {

            currentControllerData.navMeshAgent = gameObject.GetOrSet<NavMeshAgent>();

            if (currentControllerData.navMeshAgent != null) {
                //navMeshAgent.enabled = false;
                //if(!IsPlayerControlled) {
                currentControllerData.navMeshAgent.height = 3.19f;
                currentControllerData.navMeshAgent.radius = 1.29f;
                currentControllerData.navMeshAgent.baseOffset = -0.30f;
                currentControllerData.navMeshAgent.stoppingDistance = 2f;
                //}

                currentControllerData.navMeshAgent.speed =
                    12 * (float)(currentControllerData.runtimeRPGData.modifierSpeed +
                currentControllerData.runtimeRPGData.modifierEnergy) +
                UnityEngine.Random.Range(1, 5);

                currentControllerData.navMeshAgent.acceleration =
                    8 * (float)(currentControllerData.runtimeRPGData.modifierSpeed +
                currentControllerData.runtimeRPGData.modifierEnergy) +
                UnityEngine.Random.Range(1, 5);

                currentControllerData.navMeshAgent.angularSpeed =
                    120 + UnityEngine.Random.Range(1, 5);

                if (IsSidekickControlled) {
                    // Speed up sidekicks to take cover better behind you.
                    float adjust = 2.0f;
                    currentControllerData.navMeshAgent.speed *= adjust;
                    currentControllerData.navMeshAgent.acceleration *= adjust;
                    currentControllerData.navMeshAgent.angularSpeed *= adjust;
                }
            }
        }
    }

    private void InitActorAgentFollow() {
        if (contextState == GamePlayerContextState.ContextFollowAgent
            || contextState == GamePlayerContextState.ContextFollowAgentAttack
            && ShouldHaveNavAgent()) {

            currentControllerData.navMeshAgentFollowController = gameObject.GetOrSet<GamePlayerNavMeshAgentFollowController>();
            currentControllerData.navMeshAgentFollowController.agent = currentControllerData.navMeshAgent;

            if (IsSidekickControlled) {
                currentControllerData.navMeshAgentFollowController.agentDistance = 10;
                currentControllerData.navMeshAgentFollowController.targetAttractRange = 20;
                currentControllerData.navMeshAgentFollowController.targetLimitRange = 40;
                //currentControllerData.navMeshAgentFollowController.RunType(GamePlayerFollowAgentType.RangedPursue);
                currentControllerData.navMeshAgentFollowController.RunType(GamePlayerFollowAgentType.RangedThenAlwaysPursue);
                currentControllerData.navMeshAgentFollowController.targetFollow =
                    GameController.CurrentGamePlayerController.gamePlayerSidekickTarget.transform;
            }
            else {
                currentControllerData.navMeshAgentFollowController.targetFollow =
                    GameController.CurrentGamePlayerController.gamePlayerEnemyTarget.transform;
            }
        }
    }

    private void InitActorStateRandom() {
        if (contextState == GamePlayerContextState.ContextRandom
            && ShouldHaveNavAgent()) {

            currentControllerData.navMeshAgentController = gameObject.GetOrSet<GamePlayerNavMeshAgentController>();
            currentControllerData.navMeshAgentController.agent = currentControllerData.navMeshAgent;

            currentControllerData.navMeshAgentController.nextDestination =
                currentControllerData.navMeshAgentController.GetRandomLocation();
        }
    }

    private void InitActorAnimation() {
        // 
        // ANIMATION

        currentControllerData.gamePlayerControllerAnimation = gameObject.GetOrSet<GamePlayerControllerAnimation>();

        currentControllerData.gamePlayerControllerAnimation.Init();

        float smoothing = .8f;

        if (currentControllerData.thirdPersonController != null) {
            smoothing = currentControllerData.thirdPersonController.speedSmoothing;
        }
        else {
            smoothing = currentControllerData.navMeshAgent.velocity.magnitude + 10f;
        }

        currentControllerData.gamePlayerControllerAnimation.animationData.runSpeedScale =
            (smoothing * .15f) * (float)(currentControllerData.runtimeRPGData.modifierSpeed +
            currentControllerData.runtimeRPGData.modifierEnergy);
        // currentControllerData.thirdPersonController.trotSpeed / currentControllerData.thirdPersonController.walkSpeed / 2;

        currentControllerData.gamePlayerControllerAnimation.animationData.walkSpeedScale =
            1f * (float)(currentControllerData.runtimeRPGData.modifierSpeed +
            currentControllerData.runtimeRPGData.modifierEnergy);
        //currentControllerData.thirdPersonController.walkSpeed / currentControllerData.thirdPersonController.walkSpeed;

        currentControllerData.gamePlayerControllerAnimation.animationData.isRunning = true;
    }

    private void InitActorShadow() {
        // 
        // SHADOW

        if (GameConfigs.useShadowStatic) {

            actorShadow = gameObject.GetOrSet<ActorShadow>();

            if (actorShadow != null) {

                actorShadow.objectParent = gamePlayerModelHolderModel;

                if (gamePlayerShadow != null) {
                    actorShadow.objectShadow = gamePlayerShadow;
                }
            }
        }
    }

    // ------------------------------------------------------------------------
    // GAME STATE

    public bool ShouldHaveNavAgent() {

        return (!IsUIState()
            && !(IsPlayerControlled
                && GameController.IsGameplayWorldTypeStationary()));
    }

    public virtual void CheckIfShouldRemove() {
        if (IsNetworkPlayerState()) {
            // if network container is gone remove the player...
#if USE_GAME_LIB_GAMEVERSES
            if (HasNetworkContainer(uniqueId)) {
                // no prob
            }
            else {
#endif
                // remove

                if (currentControllerData.thirdPersonController) {
                    currentControllerData.thirdPersonController.ApplyDie(true);
                }

                TweenUtil.FadeToObject(gameObject, 0f, .3f, .5f);

                Invoke("RemoveMe", 6);
#if USE_GAME_LIB_GAMEVERSES
            }
#endif
        }
    }

    public override void RemoveMe() {
        gamePlayerModelHolderModel.DestroyChildren(GameConfigs.usePooledGamePlayers);
        gameObject.DestroyGameObject(3f, GameConfigs.usePooledGamePlayers);
    }

    // Which model the renderer cache was filled from, and which list it was filled
    // into. See CheckVisibility.

    GameObject renderersResolvedForModel = null;
    List<SkinnedMeshRenderer> renderersResolvedInto = null;

    public virtual bool CheckVisibility() {

        if (!controllerReady) {
            return false;
        }

        if (currentControllerData.renderers == null) {
            currentControllerData.renderers = new List<SkinnedMeshRenderer>();
        }

        // This used to refill whenever the list came back EMPTY, so an actor with no
        // SkinnedMeshRenderer -- a droid, or any actor before its character model has
        // loaded -- re-ran GetComponentsInChildren every gated frame, forever. Key the
        // "already looked" answer on the loaded model instead, the same idiom as
        // actorAnimationResolvedFor in BaseGamePlayerControllerAnimation. The list
        // instance is part of the key because UpdateCharacterStates hands out a new
        // GamePlayerControllerData (and so a new, empty list) on every character load,
        // which a pooled model object reused for the same prefab would otherwise hide.

        GameObject modelCurrent = null;

        if (gamePlayerModelHolderModel != null
            && gamePlayerModelHolderModel.transform.childCount > 0) {
            modelCurrent = gamePlayerModelHolderModel.transform.GetChild(0).gameObject;
        }

        if (renderersResolvedForModel != modelCurrent
            || renderersResolvedInto != currentControllerData.renderers) {

            renderersResolvedForModel = modelCurrent;
            renderersResolvedInto = currentControllerData.renderers;

            currentControllerData.renderers.Clear();

            foreach (SkinnedMeshRenderer rendererSkinned in gamePlayerHolder.GetComponentsInChildren<SkinnedMeshRenderer>()) {
                currentControllerData.renderers.Add(rendererSkinned);
            }
        }

        currentControllerData.visible = false;

        if (currentControllerData.renderers.Count > 0) {
            foreach (SkinnedMeshRenderer rendererSkinned in currentControllerData.renderers) {
                if (rendererSkinned != null) {
                    if (!rendererSkinned.isVisible) {// || !rendererSkinned.IscurrentControllerData.visibleFrom(Camera.main)) {
                        currentControllerData.visible = false;
                    }
                    else {
                        currentControllerData.visible = true;
                        break;
                    }
                }
            }
        }

        //LogUtil.Log("currentControllerData.visible:" + currentControllerData.visible);

        return currentControllerData.visible;
    }

    // ------------------------------------------------------------------------
    // COLLISION

    // enable

    public virtual void GamePlayerCollisionEnable(bool enabled) {

        if (!controllerReady) {
            return;
        }

        currentControllerData.gamePlayerCollision.gameObject.SetActive(enabled);
    }

    public virtual void GamePlayerCollisionEnableDelayed(bool enabled, float delay) {
        StartCoroutine(GamePlayerCollisionEnableDelayedCo(enabled, delay));
    }

    public virtual IEnumerator GamePlayerCollisionEnableDelayedCo(bool enabled, float delay) {

        yield return new WaitForSeconds(delay);

        GamePlayerCollisionEnable(enabled);
    }

    // -0.5
    // position

    public virtual void GamePlayerCollisionPosition(Vector3 pos) {

        if (!controllerReady) {
            return;
        }

        currentControllerData.gamePlayerCollision.gameObject.transform.position = pos;
    }

    public virtual void GamePlayerCollisionPositionDelayed(Vector3 pos, float delay) {
        StartCoroutine(GamePlayerCollisionPositionDelayedCo(pos, delay));
    }

    public virtual IEnumerator GamePlayerCollisionPositionDelayedCo(Vector3 pos, float delay) {

        yield return new WaitForSeconds(delay);

        GamePlayerCollisionScale(pos);
    }

    // scale

    public virtual void GamePlayerCollisionScale(Vector3 scale) {

        if (!controllerReady) {
            return;
        }

        currentControllerData.gamePlayerCollision.gameObject.transform.localScale = scale;
    }

    public virtual void GamePlayerCollisionScaleDelayed(Vector3 scale, float delay) {
        StartCoroutine(GamePlayerCollisionScaleDelayedCo(scale, delay));
    }

    public virtual IEnumerator GamePlayerCollisionScaleDelayedCo(Vector3 scale, float delay) {

        yield return new WaitForSeconds(delay);

        GamePlayerCollisionScale(scale);
    }

    // ------------------------------------------------------------------------
    // UPDATE/GAME TICK

    public virtual void UpdateCommonState() {

        if (!controllerReady) {
            return;
        }

        currentFPS = FPSDisplay.GetCurrentFPS();

        if (InputSystem.isMouseSecondaryPressed) {
            Debug.Log("UpdateCommonState:InputSystem.isMouseSecondaryPressed:" + InputSystem.isMouseSecondaryPressed);
            Jump();
        }

        if (Application.isEditor && IsPlayerControlled) {
            if (Input.GetKeyDown(KeyCode.M)) {
                PlayerEffectWarpFadeIn();
            }
            else if (Input.GetKeyDown(KeyCode.N)) {
                PlayerEffectWarpFadeOut();
            }
            else if (Input.GetKeyDown(KeyCode.J)) {
                GamePlayerModelHolderEaseStartByType();
            }
            else if (Input.GetKeyDown(KeyCode.K)) {
                GamePlayerModelHolderEaseReadyByType();
            }
            else if (Input.GetKeyDown(KeyCode.L)) {
                GamePlayerModelHolderEaseEndByType();
            }
        }

        // visibility
        CheckVisibility();

        // fast stuff    
        HandlePlayerAliveState();
        //HandlePlayerEffectWarpAnimateTick();
        //HandleGamePlayerModelHolderEaseTick();

        if (IsAgentState()) {

            //if(Input.GetMouseButtonDown(0)) {

            //   if(navMeshAgent != null) {
            //       if(navMeshAgent.enabled) {

            //Vector3 worldPoint = new Vector3 (Input.mousePosition.x, Input.mousePosition.y,Camera.main.nearClipPlane);
            //var mousePos = Camera.main.ScreenToWorldPoint (worldPoint);
            //var ray = Camera.main.ScreenPointToRay(mousePos);
            //RaycastHit hit;
            //if(Physics.Raycast(ray.origin,ray.direction, out hit)){
            // print("world point on terrain: "+hit.point+", distance to point: "+hit.distance);
            //navMeshAgent.destination = hit.point;
            //}
            //       }   
            //   }
            //}

            if (runtimeData != null) {

                // Was UnityEngine.Random.Range(2, 4) -- the INT overload, so 2 or 3,
                // redrawn on every gated frame. An agent's toughness changed frame to
                // frame and no authored value could reach it. Same path the player
                // branch below uses; UpdateCharacterRuntimeState seeds hitLimit for
                // non-players from agentHitLimitDefault.

                if (runtimeData.hitCount > runtimeData.hitLimit) {
                    Die();
                }
            }

#if USE_GAME_LIB_GAMEVERSES
            UpdateNetworkContainerFromSource(uniqueId);
#endif

        }
        else if (IsPlayerState()) {

            // SKILL from the action map (key/pad press); nothing else sends it for the player.
            if (GameInputActions.WasSkillPressedByMap()) {
                SendSkill();
            }

            if (currentControllerData.thirdPersonController.aimingDirection != Vector3.zero) {

                //gamePlayerHolder.transform.rotation = Quaternion.LookRotation(currentControllerData.thirdPersonController.aimingDirection);
                gamePlayerModelHolder.transform.rotation =
                    Quaternion.LookRotation(currentControllerData.thirdPersonController.aimingDirection);

                if (currentControllerData.mountData.isMountedVehicle) {
                    currentControllerData.mountData.mountVehicle.SetMountWeaponRotator(
                        Quaternion.LookRotation(currentControllerData.thirdPersonController.aimingDirection));
                }

                // foreach over a Transform boxes a non-generic IEnumerator every
                // frame; childCount/GetChild does not.

                Transform transformModelHolder = gamePlayerModelHolderModel.transform;

                for (int indexChild = 0; indexChild < transformModelHolder.childCount; indexChild++) {
                    transformModelHolder.GetChild(indexChild).localRotation = Quaternion.identity;
                }

                if (currentControllerData.thirdPersonController.aimingDirection.IsBiggerThanDeadzone(axisDeadZone)) {

                    if (currentControllerData.thirdPersonController.aimingDirection != currentControllerData.thirdPersonController.movementDirection) {
                        SendAttack();
                    }
                }
            }
            else {

                // FIRE from the action map with the aim stick idle: shoot along the current facing,
                // through the same SendAttack the aim branch above takes (Attack keeps its own
                // cooldown and auto-weapon rules). Map only, so with the map off nothing changes.
                if (GameInputActions.IsFireHeldByMap()) {
                    SendAttack();
                }

                if (currentControllerData.mountData.isMountedVehicle) {
                    //currentControllerData.mountData.mountVehicle.SetMountWeaponRotatorLocal(Vector3.zero);
                }

                // foreach over a Transform boxes a non-generic IEnumerator every
                // frame; childCount/GetChild does not.

                Transform transformModelHolder = gamePlayerModelHolderModel.transform;

                for (int indexChild = 0; indexChild < transformModelHolder.childCount; indexChild++) {
                    transformModelHolder.GetChild(indexChild).localRotation = Quaternion.identity;
                }
            }

            if (runtimeData.hitCount > runtimeData.hitLimit) {
                Die();
            }

#if USE_GAME_LIB_GAMEVERSES
            UpdateNetworkContainerFromSource(uniqueId);
#endif

        }
        else if (IsUIState()) {

        }
        else if (IsNetworkPlayerState()) {

        }

        bool shouldBeGrounded = true;
        if (currentControllerData.thirdPersonController != null) {
            if (currentControllerData.thirdPersonController.IsJumping()) {
                shouldBeGrounded = false;
            }
        }

        if (shouldBeGrounded && !isEntering && !isExiting) {
            ResetPositionAir(0f);
        }

        if (IsPlayerControlled) {
            HandleItemProperties();
            HandleRPGProperties();
        }

        // periodic      

        bool runUpdate = false;
        if (Time.time > currentControllerData.lastUpdateCommon + 1f) {
            currentControllerData.lastUpdateCommon = Time.time;
            runUpdate = true;

            if (IsPlayerControlled) {
                ProgressScore(1);
            }
        }

        if (!runUpdate) {
            return;
        }

        SyncNavAgent();

    }

    public virtual void UpdateVisibleState() {

        // Handle navagent on/off while jumping

        if (currentControllerData.thirdPersonController != null) {

            if (currentControllerData.thirdPersonController.IsJumping()) {

                if (currentControllerData.navMeshAgent != null) {

                    if (currentControllerData.navMeshAgent.enabled) {

                        currentControllerData.navMeshAgent.isStopped = true;
                    }
                }

                if (gamePlayerShadow != null) {
                    /////gamePlayerShadow.Hide();
                }
            }
            else {
                if (currentControllerData.navMeshAgent != null) {

                    if (!currentControllerData.navMeshAgent.enabled) {

                        currentControllerData.navMeshAgent.enabled = true;
                    }
                    currentControllerData.navMeshAgent.isStopped = false;
                }

                if (gamePlayerShadow != null) {
                    /////gamePlayerShadow.Show();
                }
            }
        }

        if (GameConfigs.useShadowStatic) {

            if (actorShadow != null) {

                if (isCharacterLoaded) {

                    if (!currentControllerData.shadowActive) {

                        actorShadow.gameObject.Show();
                        currentControllerData.shadowActive = true;
                    }
                }
                else {
                    if (currentControllerData.shadowActive) {

                        actorShadow.gameObject.Hide();
                        currentControllerData.shadowActive = false;
                    }
                }
            }
        }

        //if (currentControllerData.dying) {
        //transform.position = Vector3.Lerp(transform.position, transform.position.WithY(1.3f), 1 + Time.deltaTime);
        //}

        // fix after jump
        if (gamePlayerModelHolderModel != null) {

            // Only ever touched the FIRST child (the loop broke immediately), and
            // foreach over a Transform boxes a non-generic IEnumerator every frame.

            if (gamePlayerModelHolderModel.transform.childCount > 0) {

                Transform transformModelChild = gamePlayerModelHolderModel.transform.GetChild(0);

                if (currentControllerData.thirdPersonController != null) {

                    if (!currentControllerData.thirdPersonController.IsJumping()) {

                        transformModelChild.localPosition = Vector3.Lerp(
                            transformModelChild.localPosition,
                            transformModelChild.localPosition.WithY(0),
                            2 + Time.deltaTime);
                    }
                }
            }
        }

        currentControllerData.runUpdate = false;

        if (currentControllerData.currentTimeBlock + currentControllerData.actionInterval < Time.time) {

            currentControllerData.currentTimeBlock = Time.time;

            currentControllerData.runUpdate = true;
        }

        if (controllerState == GamePlayerControllerState.ControllerAgent
            && (contextState == GamePlayerContextState.ContextFollowAgentAttack
            || contextState == GamePlayerContextState.ContextFollowAgent)
            && GameController.Instance.gameState == GameStateGlobal.GameStarted
            && (isAlive || !currentControllerData.actorExiting)) {

            if (currentControllerData.runUpdate) {

                if (GameController.CurrentGamePlayerController.gameObject != null) {

                    currentControllerData.distanceToPlayerControlledGamePlayer = Vector3.Distance(
                        GameController.CurrentGamePlayerController.gameObject.transform.position,
                        transform.position);

                    // check distance for evades

                    if (lastStateEvaded > .3f) {

                        lastStateEvaded += Time.deltaTime;

                        if (currentControllerData.distanceToPlayerControlledGamePlayer <= currentControllerData.distanceEvade) {
                            currentControllerData.isWithinEvadeRange = true;
                        }
                        else {
                            currentControllerData.isWithinEvadeRange = false;
                        }

                        if (currentControllerData.lastIsWithinEvadeRange != currentControllerData.isWithinEvadeRange) {
                            if (currentControllerData.lastIsWithinEvadeRange && !currentControllerData.isWithinEvadeRange) {
                                // evaded!
                                GamePlayerProgress.SetStatEvaded(1f);
                            }
                            currentControllerData.lastIsWithinEvadeRange = currentControllerData.isWithinEvadeRange;
                        }
                    }

                    // CHECK ATTACK/LUNGE/TACKLE/MELEE RANGE

                    if (currentControllerData.distanceToPlayerControlledGamePlayer <= attackRange
                        && currentControllerData.shouldTackle) {
                        //foreach(Collider collide in Physics.OverlapSphere(transform.position, attackRange)) {

                        // Turn towards player and attack!

                        /// TODO
                        currentControllerData.gamePlayerControllerHit
                            = GameController.GetGamePlayerControllerObject(GameController.CurrentGamePlayerController.gameObject, true);

                        if (IsAgentControlled) {

                            if (currentControllerData.gamePlayerControllerHit != null
                                && !currentControllerData.gamePlayerControllerHit.isDead
                                && !currentControllerData.gamePlayerController.isDead) {

                                if (AllowControllerInteraction(currentControllerData.gamePlayerControllerHit)) {

                                    currentControllerData.power = 0;

                                    if (currentControllerData.distanceToPlayerControlledGamePlayer < attackRange / 2f) {
                                        // LEAP AT THEM within three
                                        currentControllerData.power = Mathf.Clamp(150f - currentControllerData.distanceToPlayerControlledGamePlayer / 2, 0f, 80f);
                                    }
                                    else if (currentControllerData.distanceToPlayerControlledGamePlayer < attackRange * 2) {
                                        // PURSUE FASTER
                                        //power = Mathf.Clamp(3.5f + currentControllerData.distanceToPlayerControlledGamePlayer / 2, 0f, 40f);
                                    }

                                    currentControllerData.power = 5f;

                                    if (currentControllerData.power > 0 && currentControllerData.shouldTackle) {
                                        Tackle(currentControllerData.gamePlayerControllerHit, currentControllerData.power);
                                    }

                                    // PROTOTYPE: an armed agent fires on the same
                                    // action tick that drives the tackle, so the
                                    // weapon follows the existing AI cadence rather
                                    // than a second timer -- Attack() keeps its own
                                    // one-second gate. weaponPrimary is null unless
                                    // agentWeaponsEnabled opened LoadWeapon, so this
                                    // is inert by default. Face the target first;
                                    // projectiles leave the weapon pointing forward.

                                    if (agentWeaponsEnabled && weaponPrimary != null) {
                                        transform.LookAt(
                                            currentControllerData.gamePlayerControllerHit.transform);
                                        Attack();
                                    }
                                }
                            }
                        }
                    }

                    // CHECK RANDOM DIE RANGE

                    currentControllerData.shouldRandomlyDie = false;

                    if (currentControllerData.shouldRandomlyDie) {

                        if (currentControllerData.distanceToPlayerControlledGamePlayer >= currentControllerData.distanceRandomDie) {
                            currentControllerData.isInRandomDieRange = true;
                        }
                        else {
                            currentControllerData.isInRandomDieRange = false;
                        }

                        if (currentControllerData.isInRandomDieRange) {
                            if (currentControllerData.lastRandomDie > UnityEngine.Random.Range(
                                    currentControllerData.timeMinimumRandomDie,
                                    currentControllerData.timeMinimumRandomDie + currentControllerData.timeMinimumRandomDie / 2)) {

                                currentControllerData.lastRandomDie = 0;
                                //shouldRandomlyDie = true;
                            }

                            currentControllerData.lastRandomDie += Time.deltaTime;
                        }

                        // TODO review evaded

                        //public float currentControllerData.distanceRandomDie = 30f;
                        //public float currentControllerData.timeMinimumRandomDie = 5f;

                        if (currentControllerData.lastIsInRandomDieRange != currentControllerData.isInRandomDieRange) {
                            if (currentControllerData.lastIsInRandomDieRange && !currentControllerData.isInRandomDieRange) {
                                // out of range random!
                                //GameController.CurrentGamePlayerController.Score(5);
                                //GamePlayerProgress.SetStatEvaded(1f);
                            }
                            currentControllerData.lastIsInRandomDieRange = currentControllerData.isInRandomDieRange;
                        }

                        // TODO mod
                        runtimeData.hitCount += 10;
                    }
                }
            }
        }
        else if (IsPlayerControlled
                 && GameController.Instance.gameState == GameStateGlobal.GameStarted) {
            //float currentSpeed = 0;

            if (currentControllerData.mountData.isMountedVehicle) {
                // the drive component's speed, else the arcade host's; a vehicle with neither reports 0
                GameVehicleDrive driver = currentControllerData.mountData.mountVehicle.driver;
                IGameVehicleMountDriver arcade = currentControllerData.mountData.mountVehicle.arcade;
                currentControllerData.currentSpeed = driver != null ? driver.currentSpeed : arcade != null ? arcade.speed : 0f;
            }
            else {
                currentControllerData.currentSpeed = currentControllerData.thirdPersonController.moveSpeed;
            }
            //LogUtil.Log("currentSpeed:", currentSpeed);

            // Target glides in front of character by speed, enemy targeting

            //Vector3 pos = Vector3.zero;
            currentControllerData.posPlayer.z = Mathf.Clamp(currentControllerData.currentSpeed / 3, 0.3f, 3.5f);

            // Target glides in back of character by speed, sidekick targeting
            // allows player to protect rescue bots/sidekicks/co-bot that are on auto.

            //Vector3 posBack = Vector3.zero;
            currentControllerData.posPlayerBack.z = -Mathf.Clamp(currentControllerData.currentSpeed / 3, 3f, 4.5f);

            if (gamePlayerEnemyTarget != null) {
                gamePlayerEnemyTarget.transform.localPosition = currentControllerData.posPlayer;
            }

            if (gamePlayerSidekickTarget != null) {
                gamePlayerSidekickTarget.transform.localPosition = currentControllerData.posPlayerBack;
            }

            if (gamePlayerModelTarget != null) {
                gamePlayerModelTarget.transform.localPosition = currentControllerData.posPlayer;
            }

            if (currentControllerData.playerSpin) {
                // Clamps automatically angles between 0 and 360 degrees.
                currentControllerData.playerYFilter = 360 * Time.deltaTime;

                gamePlayerModelHolder.transform.localRotation =
                    Quaternion.Euler(0,
                    gamePlayerModelHolder.transform.localRotation.eulerAngles.y + currentControllerData.playerYFilter, 0);

                if (gamePlayerModelHolder.transform.localRotation.eulerAngles.y > 330) {
                    currentControllerData.playerSpin = false;
                    gamePlayerModelHolder.transform.localRotation =
                        Quaternion.Euler(0, 0, 0);
                }
            }
        }

        /*
            // periodic stuff
     
            bool runUpdate = false;
            if(Time.time > currentControllerData.lastUpdate + .3f) {
                currentControllerData.lastUpdate = Time.time;
                runUpdate = true;
            }
     
            if(!runUpdate) {
                return;
            }
     */
    }

    public virtual void UpdateOffscreenState() {

    }

    //void OnDrawGizmosSelected() {
    //    Vector3 p = camera.ScreenToWorldPoint(new Vector3(100, 100, camera.nearClipPlane));
    //    Gizmos.color = Color.yellow;
    //    Gizmos.DrawSphere(p, 0.1F);
    //}

    public virtual void UpdateAlways() {

        currentControllerData.lastAirCheck += Time.deltaTime;

        HandleCharacterAttachedSounds(); // always run to turn off audio when not playing.
        HandlePlayerInactionState();

        //handleGameInput();
    }

    public virtual void UpdateEditorTools() {

        if (IsPlayerControlled) {

            if (Application.isEditor) {

                if (Input.GetKey(KeyCode.LeftControl)) {

                    float power = 100f;
                    if (Input.GetKey(KeyCode.V)) {
                        Boost(Vector3.zero.WithZ(1),
                            power);
                    }
                    else if (Input.GetKey(KeyCode.B)) {
                        Boost(Vector3.zero.WithZ(-1),
                            power);
                    }
                    else if (Input.GetKey(KeyCode.N)) {
                        Strafe(Vector3.zero.WithX(-1),
                            power);
                    }
                    else if (Input.GetKey(KeyCode.M)) {
                        Strafe(Vector3.zero.WithX(1),
                            power);
                    }

                    if (Input.GetKey(KeyCode.RightBracket)) {
                        if (!IsPlayerControlled) {
                            Die();
                        }
                    }
                }
            }
        }
    }

    public virtual void FixedUpdate() {

        if (!gameObjectTimer.IsTimerPerf(
                GameObjectTimerKeys.gameFixedUpdateAll, IsPlayerControlled ? 1 : 2)) {
            return;
        }

        if (!controllerReady) {
            return;
        }

        if (!currentControllerData.initialized) {
            return;
        }

        HandlePlayerAliveStateFixed();
    }

    public virtual void LateUpdate() {

        HandlePlayerEffectWarpAnimateTick();

        UpdateStationaryLate();

        if (!gameObjectTimer.IsTimerPerf(
                GameObjectTimerKeys.gameLateUpdateAll, IsPlayerControlled ? 1 : 2)) {
            return;
        }

        if (!controllerReady) {
            return;
        }

        if (controllerData == null) {
            return;
        }

        if (!currentControllerData.initialized) {
            return;
        }

        HandlePlayerAliveStateLate();
    }

    // SIDEKICK NEAR XP (owner, 2026-10-11). A sidekick's hits never score for the player, but
    // staying near one earns XP over time. Charged from each sidekick's own Update, so there is
    // no actor scan, and at most once per frame however many sidekicks are near: a flat rate,
    // not per sidekick. Called above the IsTimerPerf gate, which ticks a sidekick only every
    // other frame and would drop the time in between.
    //
    // 12 is just past the sidekick follow distance (agentDistance 10, InitActorAgentFollow), so
    // a sidekick at its spot pays and one off chasing an enemy (attract 20, limit 40) does not.
    public static float sidekickNearXPRadius = 12f;
    public static double sidekickNearXPPerSecond = 1;

    private static int sidekickNearXPFrame = -1;

    public virtual void UpdateSidekickNearXP() {

        if (!IsSidekickControlled || sidekickNearXPFrame == Time.frameCount) {
            return;
        }

        GamePlayerController player = GameController.CurrentGamePlayerController;

        if (player == null || (object)player == this || !player.IsPlayerControlled
            || player.runtimeData == null || !player.runtimeData.IsAlive) {
            return;
        }

        if ((player.transform.position - transform.position).sqrMagnitude
            > sidekickNearXPRadius * sidekickNearXPRadius) {
            return;
        }

        sidekickNearXPFrame = Time.frameCount;
        player.runtimeData.sidekickNearTime += Time.deltaTime;
    }

    public override void Update() {

        // Before the gates: the hold matters exactly while the round is NOT running.
        SyncFollowEffectsHeld();
        SyncFootstepsHeld();

        // Run only in game state

        //HandlePlayerEffectWarpAnimateTick();

        if (!controllerReady) {
            return;
        }

        if (!GameConfigs.isGameRunning) {
            return;
        }

        UpdateStationary();

        UpdatePhysicsState();

        HandlePlayerEffectWarpAnimateTick();

        UpdateSidekickNearXP();

        if (!gameObjectTimer.IsTimerPerf(
                GameObjectTimerKeys.gameUpdateAll, IsPlayerControlled ? 1 : 2)) {
            return;
        }

        // Run outside game state as well

        //HandlePlayerEffectWarpAnimateTick();

        if (controllerData != null && !currentControllerData.initialized) {
            return;
        }

        UpdateAlways();

        UpdateVisibleState();

        UpdateCommonState();

        UpdateEditorTools();

        //if(!currentControllerData.visible) {
        //UpdateOffscreenState();
        //return;
        //}
        //else {
        //UpdateVisibleState();
        //}
    }
}