using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AxeEndPrototypeBuilder
{
    const string MAT_DIR = "Assets/@Resources/Art/Materials/Prototype";
    const string MODELS_DIR = "Assets/@Resources/Art/Models/Props";
    const string ICONS_DIR = "Assets/@Resources/Art/Sprites/Icons";
    const string KENNEY_ADV_DIR = "Assets/00_Externals/kenney_ui-pack-adventure/PNG/Default";
    const string KENNEY_UI_PACK_DIR = "Assets/00_Externals/kenney_ui-pack/PNG";
    const string PREFAB_AXE_DIR = "Assets/@Resources/Prefabs/Axes";
    const string PREFAB_TARGET_DIR = "Assets/@Resources/Prefabs/Targets";
    const string PREFAB_UI_DIR = "Assets/@Resources/Prefabs/UI";
    const string PREFAB_ENV_DIR = "Assets/@Resources/Prefabs/Environment";
    const string DATA_DIR = "Assets/@Resources/Datas";
    const string RPGPP_MAT_DIR = "Assets/00_Externals/RPGPP_LT/Materials";
    const string RPGPP_PREFAB_DIR = "Assets/00_Externals/RPGPP_LT/Prefabs";
    const string GLOWING_TARGET_PREFAB = "Assets/00_Externals/Glowing Rifts/Archery Target/ArcheryTarget.prefab";
    const string GLOWING_TARGET_MAT_DIR = "Assets/00_Externals/Glowing Rifts/Archery Target/Materials";
    const string USER_ARCHERY_TARGET_FBX = MODELS_DIR + "/ArcheryTarget.fbx";
    const string INIT_SCENE_PATH = "Assets/01_Scenes/InitScene.unity";
    const string LOBBY_SCENE_PATH = "Assets/01_Scenes/LobbyScene.unity";
    const string LOADING_SCENE_PATH = "Assets/01_Scenes/LoadingScene.unity";
    const string GAME_SCENE_PATH = "Assets/01_Scenes/GameScene.unity";
    const string TEST_SCENE_PATH = "Assets/01_Scenes/TestScene.unity";
    const string OVR_RIG_PREFAB_PATH = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";
    const string TMP_ESSENTIALS_PACKAGE = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";

    const string MODEL_AXE_SMALL = MODELS_DIR + "/Axe Small by Quaternius - o54NXjRI4V.glb";
    const string MODEL_AXE_BIG = MODELS_DIR + "/Axe by Quaternius - FkzZ6I1zjT.glb";
    const string MODEL_MAGNET = MODELS_DIR + "/Magnet by Poly by Google - 7dHLjQ8eZhu.glb";
    const string MODEL_DUCK = MODELS_DIR + "/Rubber Duck by Poly by Google - 9pffFcv7LSm.glb";
    const string MODEL_HAND = MODELS_DIR + "/Rigged Hand by J-Toastie - BEy8jbxm6A.glb";
    const string MODEL_CRAB = MODELS_DIR + "/Crab by jeremy - bmZ6-LnPmp0.glb";
    const string MODEL_GULL = MODELS_DIR + "/Flying gull by Poly by Google - eMNhHDZakYp.glb";
    const string MODEL_LIGHTNING = MODELS_DIR + "/Lightning bolt by Poly by Google - 8rX_fFhz6XH.glb";

    static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

    static readonly Dictionary<string, string> IconFileToAddressMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "bullseye.png", "Icon_bullseye.sprite" },
        { "upgrade.png", "Icon_upgrade.sprite" },
        { "expand.png", "Icon_expand.sprite" },
        { "star-medal.png", "Icon_star-medal.sprite" },
        { "wood-axe.png", "Icon_wood-axe.sprite" },
        { "battle-axe.png", "Icon_battle-axe.sprite" },
        { "cracked-glass.png", "Icon_shattered-glass.sprite" },
        { "duck.png", "Icon_rubber-duck.sprite" },
        { "anvil-impact.png", "Icon_anvil-impact.sprite" },
        { "magnet.png", "Icon_magnet.sprite" },
        { "magic-palm.png", "Icon_magic-palm.sprite" },
        { "magic-palm-left.png", "Icon_magic-palm-left.sprite" },
        { "shadow-grasp.png", "Icon_shadow-grasp.sprite" },
        { "plain-circle.png", "Icon_plain-circle.sprite" },
        { "lightning-helix.png", "Icon_lightning-helix.sprite" },
        { "lightning.png", "Icon_lightning.sprite" },
        { "thunder.png", "Icon_lightning.sprite" },
        { "shadow-follower.png", "Icon_two-shadows.sprite" },
        { "mirror-mirror.png", "Icon_mirror-mirror.sprite" },
        { "shield.png", "Icon_shield-reflect.sprite" },
        { "hand-of-god.png", "Icon_double-shot.sprite" },
        { "crab-claw.png", "Icon_crab-claw.sprite" },
        { "sad-crab.png", "Icon_sprint.sprite" },
        { "crossed-axes.png", "Icon_double-axe.sprite" },
        { "double-diaphragm.png", "Icon_copy.sprite" },
    };

    struct KenneyUISkin
    {
        public Sprite PanelDark;
        public Sprite PanelFrame;
        public Sprite PanelSteel;
        public Sprite Banner;
        public Sprite ButtonBrown;
        public Sprite ButtonGrey;
        public Sprite ButtonRed;
        public Sprite ProgressBg;
        public Sprite ProgressGreen;
        public Sprite ProgressBlue;
        public Sprite RoundFlatGreen;
        public Sprite RoundFlatBlue;
        public Sprite RectBlue;
        public Sprite SquareBlue;
        public Sprite ArrowUp;
        public Sprite ArrowDown;
    }

    [MenuItem("Tools/AXEND/1. Build All (Prefabs + Addressables + GameScene)")]
    public static void BuildAll()
    {
        EnsureDirectories();
        ImportTMPResourcesIfNeeded();
        EnsureGlbModelsImported();
        UpgradeExternalMaterialsToURP();
        ConfigureIconSprites();
        KenneyUISkin skin = ConfigureKenneyUISprites();

        TMP_FontAsset defaultFont = LoadDefaultTMPFont();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();

        CreateAxePrefabs(mats);
        CreateTargetPrefabs(mats);
        CreateEnvironmentPrefabs();
        CreateUIPrefabs(defaultFont, skin);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();
        BuildAllScenes(mats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] BuildAll (Prefabs + Kenney UI + 3D Lobby + Addressables + All 5 Scenes) completed.");
    }

    [MenuItem("Tools/AXEND/4. Build Target & Obstacle Prefabs Only")]
    public static void BuildTargetAndObstaclePrefabsOnly()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();
        CreateTargetPrefabs(mats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] BuildTargetAndObstaclePrefabsOnly (Target_Normal, Target_Boss_Mirror/Crab/Tilted/Blackout/Twin, Target_Sticker_Golden/Trap, Obstacle_Goose + Addressables) completed.");
    }

    [MenuItem("Tools/AXEND/6. Build Axe & Target Prefabs Only")]
    public static void BuildAxeAndTargetPrefabsOnly()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();
        CreateAxePrefabs(mats);
        CreateTargetPrefabs(mats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] BuildAxeAndTargetPrefabsOnly completed.");
    }

    public static void RebuildLightningWeaponPrefab()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();
        CreateLightningWeaponPrefab(mats);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] RebuildLightningWeaponPrefab completed.");
    }

    [MenuItem("Tools/AXEND/2. Sync Addressables Only (PreLoad)")]
    public static void SyncAllAddressables()
    {
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
        if (settings == null)
        {
            Debug.LogError("[AxeEndPrototypeBuilder] AddressableAssetSettings not found/created.");
            return;
        }

        string[] requiredLabels = { Define.DEFAULT_PRELOAD_LABEL, "LobbyScene", "GameScene" };
        for (int i = 0; i < requiredLabels.Length; i++)
        {
            if (!settings.GetLabels().Contains(requiredLabels[i]))
                settings.AddLabel(requiredLabels[i], false);
        }

        // Use FastMode (AssetDatabase) for instant Editor PlayMode loading without bundle rebuild
        for (int i = 0; i < settings.DataBuilders.Count; i++)
        {
            if (settings.DataBuilders[i] != null && settings.DataBuilders[i].GetType().Name.Contains("FastMode"))
            {
                settings.ActivePlayModeDataBuilderIndex = i;
                break;
            }
        }

        AddressableAssetGroup datasGroup = GetOrCreateGroup(settings, "Datas");
        AddressableAssetGroup axesGroup = GetOrCreateGroup(settings, "Prefabs_Axes");
        AddressableAssetGroup targetsGroup = GetOrCreateGroup(settings, "Prefabs_Targets");
        AddressableAssetGroup uiGroup = GetOrCreateGroup(settings, "Prefabs_UI");
        AddressableAssetGroup envGroup = GetOrCreateGroup(settings, "Prefabs_Environment");
        AddressableAssetGroup iconsGroup = GetOrCreateGroup(settings, "Sprites_Icons");

        int totalRegistered = 0;

        totalRegistered += RegisterDirectoryEntries(settings, datasGroup, DATA_DIR, "*.json", fileName => fileName, Define.DEFAULT_PRELOAD_LABEL);
        totalRegistered += RegisterDirectoryEntries(settings, axesGroup, PREFAB_AXE_DIR, "*.prefab", fileName => fileName, Define.DEFAULT_PRELOAD_LABEL);
        totalRegistered += RegisterDirectoryEntries(settings, targetsGroup, PREFAB_TARGET_DIR, "*.prefab", fileName => fileName, Define.DEFAULT_PRELOAD_LABEL);
        totalRegistered += RegisterDirectoryEntries(settings, uiGroup, PREFAB_UI_DIR, "*.prefab", fileName => fileName, Define.DEFAULT_PRELOAD_LABEL);
        totalRegistered += RegisterSingleEntry(settings, envGroup, $"{PREFAB_ENV_DIR}/Env_LobbyDiorama.prefab", "Env_LobbyDiorama.prefab", "LobbyScene");
        totalRegistered += RegisterSingleEntry(settings, envGroup, $"{PREFAB_ENV_DIR}/Env_GameDiorama.prefab", "Env_GameDiorama.prefab", "GameScene");
        totalRegistered += RegisterDirectoryEntries(settings, iconsGroup, ICONS_DIR, "*.png", fileName =>
        {
            if (IconFileToAddressMap.TryGetValue(fileName, out string mapped))
                return mapped;
            return $"Icon_{Path.GetFileNameWithoutExtension(fileName)}.sprite";
        }, Define.DEFAULT_PRELOAD_LABEL);

        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        Debug.Log($"[AxeEndPrototypeBuilder] Synced {totalRegistered} Addressables entries across PreLoad & LobbyScene.");
    }

    [MenuItem("Tools/AXEND/5. Rebuild Weapon & Target Prefabs + Sync Addressables")]
    public static void RebuildPrefabsAndSyncAddressables()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        ConfigureIconSprites();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();

        CreateAxePrefabs(mats);
        CreateTargetPrefabs(mats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] RebuildPrefabsAndSyncAddressables completed.");
    }

    [MenuItem("Tools/AXEND/6. Rebuild Weapon Prefabs Only + Sync Addressables")]
    public static void RebuildWeaponPrefabsOnly()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();

        CreateAxePrefabs(mats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] RebuildWeaponPrefabsOnly completed.");
    }

    [MenuItem("Tools/AXEND/7. Rebuild HUD, Environment & Goose Prefabs + Sync Addressables")]
    public static void RebuildHudEnvironmentAndGoosePrefabs()
    {
        EnsureDirectories();
        EnsureGlbModelsImported();
        ConfigureIconSprites();
        KenneyUISkin skin = ConfigureKenneyUISprites();
        TMP_FontAsset defaultFont = LoadDefaultTMPFont();
        Dictionary<string, Material> mats = CreatePrototypeMaterials();

        CreateGooseObstaclePrefab(mats);
        CreateGameEnvironmentPrefab();
        CreateGameHUDPrefab(defaultFont, skin);
        CreateRewardPopupPrefab(defaultFont, skin);
        CreateLobbySceneUIPrefab(defaultFont, skin);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        SyncAllAddressables();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[AxeEndPrototypeBuilder] RebuildHudEnvironmentAndGoosePrefabs completed.");
    }

    [MenuItem("Tools/AXEND/3. Run Core Logic & Addressables Self-Test")]
    public static void RunCoreLogicSelfTest()
    {
        List<string> failures = new List<string>();
        void Assert(bool condition, string name)
        {
            if (condition)
                Debug.Log($"[PASS] {name}");
            else
            {
                Debug.LogError($"[FAIL] {name}");
                failures.Add(name);
            }
        }

        GameObject existingManagers = GameObject.Find("@Managers");
        if (existingManagers != null)
            Object.DestroyImmediate(existingManagers);

        GameManagerEx gm = new GameManagerEx();
        gm.ResetMetaUnlocks();
        gm.StartNewRun();

        // 1. Timer does NOT start until weapon is grabbed
        float initialTime = gm.RemainingTime;
        gm.OnUpdate(3.0f);
        Assert(Mathf.Approximately(gm.RemainingTime, initialTime) && !gm.IsWeaponTimerRunning,
            "Timer stays paused before weapon grab");

        gm.NotifyWeaponGrabbed(gm.CurrentWeaponType);
        gm.OnUpdate(2.5f);
        Assert(gm.IsWeaponTimerRunning && Mathf.Approximately(gm.RemainingTime, initialTime - 2.5f),
            "Timer counts down after weapon grab");

        gm.SetWeaponTimerPaused(true);
        float pausedTime = gm.RemainingTime;
        gm.OnUpdate(2.0f);
        Assert(Mathf.Approximately(gm.RemainingTime, pausedTime),
            "SetWeaponTimerPaused freezes countdown");
        gm.SetWeaponTimerPaused(false);

        // 2. Sticker scoring applies zone multiplier
        TargetZoneRuntimeData z1 = gm.GetZoneSpec(Define.TargetZone.Zone1);
        z1.ScoreMultiplier = 2.0f;
        int goldenScore = gm.CalculateHitScore(Define.TargetZone.Zone1, Define.AxeType.Basic, hitGoldenSticker: true);
        int trapScore = gm.CalculateHitScore(Define.TargetZone.Zone1, Define.AxeType.Basic, hitTrapSticker: true);
        Assert(goldenScore == 240, $"Golden sticker multiplies with zone multiplier (got {goldenScore})");
        Assert(trapScore == -40, $"Trap sticker multiplies with zone multiplier (got {trapScore})");

        // 3. Immediate Stage Clear when TargetScore reached
        gm.AddScore(gm.TargetScore);
        Assert(gm.State == Define.GameState.RewardSelect, "AddScore immediately clears stage on reaching TargetScore");

        // 4. Non-repeating random boss cycle (1~5R & 6~10R) + Phase 2 scaling
        HashSet<Define.BossType> firstHalfBosses = new HashSet<Define.BossType>();
        HashSet<Define.BossType> secondHalfBosses = new HashSet<Define.BossType>();
        for (int r = 1; r <= 5; r++)
        {
            gm.StartStage(r, Define.StageType.Boss);
            firstHalfBosses.Add(gm.CurrentBossType);
        }
        for (int r = 6; r <= 10; r++)
        {
            gm.StartStage(r, Define.StageType.Boss);
            secondHalfBosses.Add(gm.CurrentBossType);
        }
        Assert(firstHalfBosses.Count == 5, $"Rounds 1~5 contain all 5 unique bosses (count={firstHalfBosses.Count})");
        Assert(secondHalfBosses.Count == 5, $"Rounds 6~10 contain all 5 unique bosses (count={secondHalfBosses.Count})");
        Assert(Mathf.Approximately(gm.GetEffectiveBlackoutDelay(Define.BossType.Blackout, 2), 4f),
            "Blackout Phase 1 delay is 4s");
        Assert(Mathf.Approximately(gm.GetEffectiveBlackoutDelay(Define.BossType.Blackout, 7), 2f),
            "Blackout Phase 2 delay is 2s");

        // 5. Twin Boss 1:1 (Phase 1) vs 1:1:1 (Phase 2)
        gm.StartStage(2, Define.StageType.Boss, Define.BossType.Twin, keepCurrentScore: false);
        gm.RegisterTwinHit(0, Define.TargetZone.Zone2, 40);
        Assert(gm.CurrentScore == 0, "Twin Phase 1 does not score on single-target hit");
        gm.RegisterTwinHit(1, Define.TargetZone.Zone2, 40);
        Assert(gm.CurrentScore == 80, $"Twin Phase 1 scores on 1:1 match (score={gm.CurrentScore})");

        gm.StartStage(7, Define.StageType.Boss, Define.BossType.Twin, keepCurrentScore: false);
        gm.RegisterTwinHit(0, Define.TargetZone.Zone2, 40);
        gm.RegisterTwinHit(1, Define.TargetZone.Zone2, 40);
        Assert(gm.CurrentScore == 0, "Twin Phase 2 waits for 3rd target (1:1:1)");
        gm.RegisterTwinHit(2, Define.TargetZone.Zone2, 40);
        Assert(gm.CurrentScore == 120, $"Twin Phase 2 scores on 1:1:1 match (score={gm.CurrentScore})");

        // 6. Out-of-zone penalty removes front axe and permanently breaks Glass Axe
        gm.StartNewRun();
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.AddGlassAxe,
            intValue = 1
        });
        gm.StartStage(1, Define.StageType.Boss, Define.BossType.Mirror, keepCurrentScore: false);
        for (int i = 0; i < 3; i++)
        {
            gm.RegisterThrow(Define.AxeType.Basic);
            gm.NotifyThrownWeaponResolved(Define.AxeType.Basic);
        }
        Assert(gm.CurrentWeaponType == Define.AxeType.Glass && gm.GlassAxeCount == 1,
            "Glass axe becomes active after throwing 3 basic axes");
        gm.ApplyOutOfZonePenalty();
        Assert(gm.GlassAxeCount == 0, "Out-of-zone penalty permanently breaks active Glass axe");

        // 6b. Storage box overflow rule + Twin Boss 2x + Axe Reordering + DuckDoll first-throw 7s timer
        gm.StartNewRun();
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.AddBigAxe,
            intValue = 1
        });
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.ReplaceDuckDoll,
            isReplacement = true
        });
        Assert(gm.AxeSlots.Count == 4 &&
               gm.AxeSlots.Contains(Define.AxeType.DuckDoll) &&
               gm.StorageWeapons.Count == 0,
            "With Basic axe owned, replacement weapon swaps Basic in-place instead of using Storage");

        gm.StartStage(2, Define.StageType.Boss, Define.BossType.Twin, keepCurrentScore: false);
        Assert(gm.IsTwinAxeDoubledStage && gm.RemainingAxes == 8 && gm.StageMaxAxeCount == 8 && gm.AxeSlots.Count == 4,
            $"Twin Boss temporarily doubles stage axe queue 4 -> 8 (rem={gm.RemainingAxes}, max={gm.StageMaxAxeCount}, slots={gm.AxeSlots.Count})");

        gm.StartStage(3, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
        Assert(!gm.IsTwinAxeDoubledStage && gm.RemainingAxes == 4 && gm.CurrentWeaponType == Define.AxeType.DuckDoll,
            $"Non-Twin stage restores normal axe count 4 (rem={gm.RemainingAxes}, current={gm.CurrentWeaponType})");

        bool movedBigFront = gm.MoveQueuedAxeToFront(3);
        Assert(movedBigFront &&
               gm.CurrentWeaponType == Define.AxeType.Big &&
               gm.StageAxeQueue[0] == Define.AxeType.Big &&
               gm.AxeSlots[0] == Define.AxeType.Big,
            $"MoveQueuedAxeToFront promotes BigAxe to slot 0 and updates CurrentWeaponType & AxeSlots (current={gm.CurrentWeaponType})");

        gm.NotifyWeaponGrabbed(gm.CurrentWeaponType);
        Assert(!gm.IsFrontQueuedAxeLocked &&
               gm.MoveQueuedAxeByOffset(0, 1) &&
               gm.CurrentWeaponType == Define.AxeType.DuckDoll,
            "Grabbing a non-infinite weapon keeps slot 0 reorderable so rack/UI remain responsive");

        // Wrap-around reordering on first row ▲ and last row ▼ + serial tracking
        gm.NotifyWeaponDroppedWithoutThrow();
        int serialBeforeWrap0 = gm.GetQueuedAxeSerial(0);
        int serialBeforeWrap1 = gm.GetQueuedAxeSerial(1);
        int serialBeforeWrapLast = gm.GetQueuedAxeSerial(gm.RemainingAxes - 1);
        Assert(gm.CanMoveQueuedAxe(0, -1) && gm.CanMoveQueuedAxe(gm.RemainingAxes - 1, 1),
            "First row Up and last row Down wrap-around moves are allowed");
        Assert(gm.MoveQueuedAxeByOffset(0, -1) &&
               gm.GetQueuedAxeSerial(0) == serialBeforeWrap1 &&
               gm.GetQueuedAxeSerial(gm.RemainingAxes - 1) == serialBeforeWrap0,
            "Wrap-around Up on row 0 rotates front axe to last slot");
        Assert(gm.MoveQueuedAxeByOffset(gm.RemainingAxes - 1, 1) &&
               gm.GetQueuedAxeSerial(0) == serialBeforeWrap0 &&
               gm.GetQueuedAxeSerial(gm.RemainingAxes - 1) == serialBeforeWrapLast,
            "Wrap-around Down on last row rotates last axe back to slot 0");

        gm.StartStage(4, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
        Assert(gm.CurrentWeaponType == Define.AxeType.DuckDoll &&
               Mathf.Approximately(gm.RemainingTime, 7f) &&
               !gm.IsWeaponTimerRunning,
            $"Reordered DuckDoll persists as first weapon with 7s paused timer (first={gm.CurrentWeaponType})");

        gm.NotifyWeaponGrabbed(Define.AxeType.DuckDoll);
        gm.OnUpdate(3.0f);
        Assert(Mathf.Approximately(gm.RemainingTime, 7f) &&
               !gm.IsWeaponTimerRunning &&
               !gm.HasStartedInfiniteThrowWindow,
            $"Grabbing DuckDoll without throwing keeps 7.0s timer paused (time={gm.RemainingTime}, running={gm.IsWeaponTimerRunning})");

        gm.RegisterThrow(Define.AxeType.DuckDoll);
        Assert(gm.HasStartedInfiniteThrowWindow &&
               gm.IsWeaponTimerRunning &&
               gm.IsFrontQueuedAxeLocked &&
               gm.CurrentWeaponType == Define.AxeType.DuckDoll,
            "First throw of DuckDoll starts 7s timer, locks slot 0, and keeps DuckDoll active");

        gm.OnUpdate(3.5f);
        gm.RegisterThrow(Define.AxeType.DuckDoll);
        Assert(gm.CurrentWeaponType == Define.AxeType.DuckDoll &&
               Mathf.Approximately(gm.RemainingTime, 3.5f),
            $"Subsequent DuckDoll throws do not reset 7s countdown (remaining={gm.RemainingTime:F2})");

        gm.OnUpdate(3.6f);
        Assert(gm.CurrentWeaponType == Define.AxeType.Big &&
               gm.RemainingAxes == 3,
            $"DuckDoll switches to next queued axe after 7s expires (current={gm.CurrentWeaponType}, rem={gm.RemainingAxes})");

        // 7. Storage box stores replacement weapons when NO Basic axe remains, then swaps once Basic is gained
        gm.AxeSlots.Clear();
        gm.AxeSlots.Add(Define.AxeType.Big);
        Assert(gm.CanStoreReplacementWeapon && gm.CanAcquireReplacementWeapon,
            "Can acquire & store replacement weapon into Storage when no Basic axe exists");
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.ReplaceLightning,
            isReplacement = true
        });
        Assert(gm.StorageWeapons.Count == 1 &&
               gm.StorageWeapons[0] == Define.AxeType.Lightning &&
               !gm.CanApplyStoredReplacementWeapon(0),
            "Replacement weapon stores in Storage when no Basic axe exists and awaits Basic axe");
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.AddBasicAxe,
            intValue = 1
        });
        gm.StartStage(4, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
        bool swappedFromStorage = gm.TryApplyStoredReplacementWeapon(0);
        Assert(swappedFromStorage &&
               gm.StorageWeapons.Count == 0 &&
               gm.AxeSlots.Contains(Define.AxeType.Lightning),
            "Applying stored weapon replaces Basic axe in AxeSlots and clears storage slot");

        // 7a. Boss clear queues Boss Relic + (1 + round/2) bonus normal reward cards & Card SubCategories
        Assert(GameManagerEx.GetBossBonusNormalRewardCount(1) == 1 &&
               GameManagerEx.GetBossBonusNormalRewardCount(2) == 2 &&
               GameManagerEx.GetBossBonusNormalRewardCount(4) == 3 &&
               GameManagerEx.GetBossBonusNormalRewardCount(6) == 4 &&
               GameManagerEx.GetBossBonusNormalRewardCount(9) == 5,
            "Boss bonus normal reward count follows 1 + round / 2");

        gm.StartNewRun();
        gm.StartStage(4, Define.StageType.Boss, Define.BossType.Mirror, keepCurrentScore: false);
        gm.AddScore(gm.TargetScore);
        Assert(gm.State == Define.GameState.RewardSelect &&
               gm.PendingRewardPickCount == 4 &&
               gm.CurrentBossBonusNormalTotal == 3 &&
               gm.PeekPendingRewardPoolType() == Define.StageType.Boss,
            $"R4 Boss clear queues 1 Boss Relic + 3 Normal cards (pending={gm.PendingRewardPickCount})");
        Assert(gm.ConsumePendingRewardPick() && gm.PeekPendingRewardPoolType() == Define.StageType.Normal,
            "After picking Boss Relic, remaining picks switch to Normal reward pool");

        Assert(GameManagerEx.GetCardSubCategoryLabel(Managers.Data.UpgradeCardDict[101]) == "과녁 구역 강화" &&
               GameManagerEx.GetCardSubCategoryLabel(Managers.Data.UpgradeCardDict[201]) == "도끼 획득" &&
               GameManagerEx.GetCardSubCategoryLabel(Managers.Data.UpgradeCardDict[204]) == "교체 무기" &&
               GameManagerEx.GetCardSubCategoryLabel(Managers.Data.UpgradeCardDict[205]) == "도끼 강화" &&
               GameManagerEx.GetCardSubCategoryLabel(Managers.Data.UpgradeCardDict[301]) == "보스 유물",
            "Card sub-category labels distinguish ZoneUpgrade, AxeGain, ReplacementWeapon, AxeEnhance, and BossRelic");

        // 7b. Verify new design updates (Trap invert, AllZones+10*R, WizardLeft 1/5, NotMyHands same-zone x2, Lightning)
        gm.StartNewRun();
        TargetZoneRuntimeData trapZone = gm.GetZoneSpec(Define.TargetZone.Zone1);
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.ZoneUpgrade,
            zoneUpgradeType = Define.ZoneUpgradeType.BaseScorePlus30,
            intValue = 30
        }, Define.TargetZone.Zone1);
        trapZone.ScoreMultiplier = 2.0f;
        int trapInvertedScore = gm.CalculateHitScore(Define.TargetZone.Zone1, Define.AxeType.Basic, hitTrapSticker: true);
        Assert(trapInvertedScore == -100, $"Trap sticker inverts Zone1 +30 bonus ((50-30-70)*2 == -100, got {trapInvertedScore})");

        gm.StartStage(3, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
        int z1Before = gm.GetZoneSpec(Define.TargetZone.Zone1).BaseScore;
        int z5Before = gm.GetZoneSpec(Define.TargetZone.Zone5).BaseScore;
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.ZoneUpgrade,
            zoneUpgradeType = Define.ZoneUpgradeType.AllZonesScorePerRound,
            intValue = 10
        }, Define.TargetZone.Miss);
        Assert(gm.GetZoneSpec(Define.TargetZone.Zone1).BaseScore == z1Before + 30 &&
               gm.GetZoneSpec(Define.TargetZone.Zone5).BaseScore == z5Before + 30,
            "AllZonesScorePerRound in Round 3 adds +30 to all 5 zones");

        Assert(Mathf.Approximately(Define.WIZARD_LEFT_HAND_PULL_RATIO, 0.20f),
            $"WizardLeftHand pull ratio is 1/5 (got {Define.WIZARD_LEFT_HAND_PULL_RATIO})");

        gm.StartNewRun();
        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.BossRelic,
            bossRelicType = Define.BossRelicType.NotMyHands
        });
        int firstHand = gm.EvaluateDualHandSameZoneBonus(Define.HandSide.Left, 1001, Define.TargetZone.Zone1, 50);
        int oppositeSameZone = gm.EvaluateDualHandSameZoneBonus(Define.HandSide.Right, 1001, Define.TargetZone.Zone1, 50);
        int sameHand1 = gm.EvaluateDualHandSameZoneBonus(Define.HandSide.Right, 1001, Define.TargetZone.Zone1, 50);
        int sameHand2 = gm.EvaluateDualHandSameZoneBonus(Define.HandSide.Right, 1001, Define.TargetZone.Zone1, 50);
        Assert(firstHand == 0 && oppositeSameZone == 100 && sameHand1 == 0 && sameHand2 == 0,
            $"NotMyHands opposite-hand same-zone x2 bonus works (got {oppositeSameZone}, sameHand={sameHand2})");

        gm.ApplyUpgradeCard(new Data.UpgradeCardData
        {
            category = Define.UpgradeCategory.AxeUpgrade,
            axeUpgradeType = Define.AxeUpgradeType.ReplaceLightning,
            isReplacement = true
        });
        Assert(gm.AxeSlots.Contains(Define.AxeType.Lightning),
            "ReplaceLightning swaps Basic axe in-place in AxeSlots as Lightning");

        // 8. Pure Addressables verification
        AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
        Assert(settings != null, "AddressableAssetSettings exists");
        if (settings != null)
        {
            Assert(settings.GetLabels().Contains(Define.DEFAULT_PRELOAD_LABEL), "Addressables has 'PreLoad' label");

            HashSet<string> preLoadAddresses = new HashSet<string>();
            foreach (AddressableAssetGroup grp in settings.groups)
            {
                if (grp == null) continue;
                foreach (AddressableAssetEntry entry in grp.entries)
                {
                    if (entry != null && entry.labels.Contains(Define.DEFAULT_PRELOAD_LABEL))
                        preLoadAddresses.Add(entry.address);
                }
            }

            string[] requiredAddresses =
            {
                Define.DATA_STAGE_JSON,
                Define.DATA_TARGET_ZONE_JSON,
                Define.DATA_AXE_JSON,
                Define.DATA_UPGRADE_CARD_JSON,
                Define.DATA_BOSS_JSON,
                "Axe_Basic.prefab",
                "Axe_Big.prefab",
                "Axe_Glass.prefab",
                "Axe_Magnet.prefab",
                "Axe_Siamese.prefab",
                "Axe_Phantom.prefab",
                "Axe_DuckDoll.prefab",
                "Weapon_WizardRightHand.prefab",
                "Weapon_WizardLeftHand.prefab",
                "Weapon_Lightning.prefab",
                "Target_Normal.prefab",
                "Target_Boss_Mirror.prefab",
                "Target_Boss_Crab.prefab",
                "Target_Boss_Tilted.prefab",
                "Target_Boss_Blackout.prefab",
                "Target_Boss_Twin.prefab",
                "Target_Sticker_Golden.prefab",
                "Target_Sticker_Trap.prefab",
                "Obstacle_Goose.prefab",
                "UI_GameHUD.prefab",
                "UI_RewardPopup.prefab",
                "UI_ResultPopup.prefab",
                "UI_LobbyScene.prefab",
                "UI_LoadingScene.prefab",
            };

            foreach (string addr in requiredAddresses)
                Assert(preLoadAddresses.Contains(addr), $"Addressables PreLoad contains '{addr}'");

            foreach (KeyValuePair<string, string> kv in IconFileToAddressMap)
            {
                if (File.Exists($"{ICONS_DIR}/{kv.Key}"))
                    Assert(preLoadAddresses.Contains(kv.Value), $"Addressables PreLoad contains icon '{kv.Value}'");
            }

            HashSet<string> lobbyAddresses = new HashSet<string>();
            HashSet<string> gameEnvAddresses = new HashSet<string>();
            foreach (AddressableAssetGroup grp in settings.groups)
            {
                if (grp == null) continue;
                foreach (AddressableAssetEntry entry in grp.entries)
                {
                    if (entry == null) continue;
                    if (entry.labels.Contains("LobbyScene"))
                        lobbyAddresses.Add(entry.address);
                    if (entry.labels.Contains("GameScene"))
                        gameEnvAddresses.Add(entry.address);
                }
            }
            Assert(lobbyAddresses.Contains("Env_LobbyDiorama.prefab"), "Addressables LobbyScene contains 'Env_LobbyDiorama.prefab'");
            Assert(gameEnvAddresses.Contains("Env_GameDiorama.prefab"), "Addressables GameScene contains 'Env_GameDiorama.prefab'");
        }

        // 8b. RPGPP_LT URP upgrade & UI_LobbyScene sub-panels
        Material rpgMat = AssetDatabase.LoadAssetAtPath<Material>($"{RPGPP_MAT_DIR}/rpgpp_lt_mat_a.mat");
        Assert(rpgMat != null && rpgMat.shader != null && rpgMat.shader.name.Contains("Universal Render Pipeline"),
            "RPGPP_LT material upgraded to URP");

        GameObject lobbyUiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_UI_DIR}/UI_LobbyScene.prefab");
        Assert(lobbyUiPrefab != null &&
               lobbyUiPrefab.transform.Find("MainPanel") != null &&
               lobbyUiPrefab.transform.Find("SettingsPanel") != null &&
               lobbyUiPrefab.transform.Find("CodexPanel") != null &&
               lobbyUiPrefab.transform.Find("GuidePanel") != null,
            "UI_LobbyScene contains MainPanel, SettingsPanel, CodexPanel, GuidePanel");

        // 9. Singleton & SceneManagerEx verification
        Assert(object.ReferenceEquals(GameManagerEx.Instance, Managers.Game), "Managers.Game uses Singleton<GameManagerEx>");
        Assert(object.ReferenceEquals(DataManager.Instance, Managers.Data), "Managers.Data uses Singleton<DataManager>");
        Assert(object.ReferenceEquals(SceneManagerEx.Instance, Managers.Scene), "Managers.Scene uses Singleton<SceneManagerEx>");
        Assert(Managers.Scene.GetSceneName(Define.Scene.Init) == "InitScene", "SceneName Init == InitScene");
        Assert(Managers.Scene.GetSceneName(Define.Scene.Lobby) == "LobbyScene", "SceneName Lobby == LobbyScene");
        Assert(Managers.Scene.GetSceneName(Define.Scene.Loading) == "LoadingScene", "SceneName Loading == LoadingScene");
        Assert(Managers.Scene.GetSceneName(Define.Scene.Game) == "GameScene", "SceneName Game == GameScene");
        Assert(Managers.Scene.GetSceneName(Define.Scene.Test) == "TestScene", "SceneName Test == TestScene");

        // 10. All 5 Scenes Asset integrity
        Scene initScene = EditorSceneManager.OpenScene(INIT_SCENE_PATH, OpenSceneMode.Single);
        Assert(initScene.IsValid() && Object.FindAnyObjectByType<InitScene>() != null, "InitScene opens with InitScene");

        Scene lobbyScene = EditorSceneManager.OpenScene(LOBBY_SCENE_PATH, OpenSceneMode.Single);
        Assert(lobbyScene.IsValid() && Object.FindAnyObjectByType<LobbyScene>() != null, "LobbyScene opens with LobbyScene");

        Scene loadingScene = EditorSceneManager.OpenScene(LOADING_SCENE_PATH, OpenSceneMode.Single);
        Assert(loadingScene.IsValid() && Object.FindAnyObjectByType<LoadingScene>() != null, "LoadingScene opens with LoadingScene");

        Scene testScene = EditorSceneManager.OpenScene(TEST_SCENE_PATH, OpenSceneMode.Single);
        Assert(testScene.IsValid() && Object.FindAnyObjectByType<GameScene>() != null, "TestScene opens with GameScene");

        Scene scene = EditorSceneManager.OpenScene(GAME_SCENE_PATH, OpenSceneMode.Single);
        Assert(scene.IsValid(), "GameScene opens cleanly");
        Assert(Object.FindAnyObjectByType<GameScene>() != null, "GameScene has GameScene component");
        Assert(Object.FindAnyObjectByType<StageController>() != null, "GameScene has StageController");
        Assert(Object.FindAnyObjectByType<VRPlayerRig>() != null, "GameScene has VRPlayerRig");
        Assert(Object.FindAnyObjectByType<VRThrowController>() != null, "GameScene has VRThrowController");
        Assert(Object.FindAnyObjectByType<PlayZoneBounds>() != null, "GameScene has PlayZoneBounds");

        if (failures.Count > 0)
            throw new Exception($"RunCoreLogicSelfTest failed {failures.Count} check(s): {string.Join(", ", failures)}");

        Debug.Log("[AxeEndPrototypeBuilder] All RunCoreLogicSelfTest checks PASSED!");
    }

    public static void VerifyAxeRefactorSelfTest()
    {
        List<string> failures = new List<string>();
        List<GameObject> tempObjects = new List<GameObject>();

        void Assert(bool condition, string name)
        {
            if (condition)
                Debug.Log($"[PASS] {name}");
            else
            {
                Debug.LogError($"[FAIL] {name}");
                failures.Add(name);
            }
        }

        try
        {
            GameManagerEx.ResetInstance();
            ObjectManager.ResetInstance();
            DataManager.ResetInstance();
            ResourceManager.ResetInstance();

            foreach (string dir in new[] { PREFAB_AXE_DIR, PREFAB_TARGET_DIR })
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string file in Directory.GetFiles(dir, "*.prefab", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = file.Replace('\\', '/');
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab != null)
                        Managers.Resource.RegisterAssetForEditorTest(Path.GetFileName(assetPath), prefab);
                }
            }

            Managers.Data.Init(forceReload: true);
            GameManagerEx gm = Managers.Game;
            gm.ResetMetaUnlocks();
            gm.StartNewRun();

            // 1. AxeFactory mapping for all 10 AxeTypes
            Assert(AxeFactory.GetComponentType(Define.AxeType.Basic) == typeof(AxeBase), "AxeFactory maps Basic -> AxeBase");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Big) == typeof(BigAxe), "AxeFactory maps Big -> BigAxe");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Glass) == typeof(GlassAxe), "AxeFactory maps Glass -> GlassAxe");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Magnet) == typeof(MagnetAxe), "AxeFactory maps Magnet -> MagnetAxe");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Siamese) == typeof(SiameseAxe), "AxeFactory maps Siamese -> SiameseAxe");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Phantom) == typeof(PhantomAxe), "AxeFactory maps Phantom -> PhantomAxe");
            Assert(AxeFactory.GetComponentType(Define.AxeType.DuckDoll) == typeof(DuckDollWeapon), "AxeFactory maps DuckDoll -> DuckDollWeapon");
            Assert(AxeFactory.GetComponentType(Define.AxeType.WizardRightHand) == typeof(WizardRightHandWeapon), "AxeFactory maps WizardRightHand -> WizardRightHandWeapon");
            Assert(AxeFactory.GetComponentType(Define.AxeType.WizardLeftHand) == typeof(WizardLeftHandWeapon), "AxeFactory maps WizardLeftHand -> WizardLeftHandWeapon");
            Assert(AxeFactory.GetComponentType(Define.AxeType.Lightning) == typeof(LightningWeapon), "AxeFactory maps Lightning -> LightningWeapon");

            // 2. Temporary Target setup
            GameObject targetGo = new GameObject("SelfTest_Target");
            tempObjects.Add(targetGo);
            TargetBase target = targetGo.AddComponent<TargetBase>();
            target.Init();
            target.ApplyZoneSpecs(gm.ZoneSpecs);

            // 3. AxeBase state transitions: Idle -> Grabbed -> Thrown -> MissPending -> Resolved
            GameObject basicMissGo = new GameObject("SelfTest_BasicMiss");
            tempObjects.Add(basicMissGo);
            AxeBase basicMissAxe = AxeFactory.EnsureAxeComponent(basicMissGo, Define.AxeType.Basic);
            basicMissAxe.Init();
            Assert(basicMissAxe.State == Define.AxeState.Idle, "AxeBase starts in Idle state");
            basicMissAxe.OnGrab(Define.HandSide.Right);
            Assert(basicMissAxe.State == Define.AxeState.Grabbed, "AxeBase transitions to Grabbed");
            basicMissAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            Assert(basicMissAxe.State == Define.AxeState.Thrown, "AxeBase transitions to Thrown");
            basicMissAxe.BeginMissSequence(0.5f);
            Assert(basicMissAxe.State == Define.AxeState.MissPending, "AxeBase transitions to MissPending on delayed miss");
            bool missResolvedHit = true;
            basicMissAxe.OnResolved += (_, hitTarget) => missResolvedHit = hitTarget;
            basicMissAxe.OnMiss();
            Assert(basicMissAxe.State == Define.AxeState.Resolved && !missResolvedHit, "AxeBase transitions to Resolved(hit=false) on OnMiss");

            // 4. AxeBase hit -> Stuck
            GameObject basicHitGo = new GameObject("SelfTest_BasicHit");
            tempObjects.Add(basicHitGo);
            AxeBase basicHitAxe = AxeFactory.EnsureAxeComponent(basicHitGo, Define.AxeType.Basic);
            basicHitAxe.Init();
            basicHitAxe.OnGrab(Define.HandSide.Right);
            basicHitAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int basicScore = target.OnAxeHit(basicHitAxe, target.TargetCenter.position);
            Assert(basicHitAxe.State == Define.AxeState.Stuck && basicScore == 50 && basicHitAxe.StuckInfo.PrimaryZone == Define.TargetZone.Zone1,
                $"BasicAxe sticks in Zone1 with score 50 (got state={basicHitAxe.State}, score={basicScore})");

            // 5. GlassAxe shatter outside Zone 1~2 & 4x score inside Zone 1
            gm.StartNewRun();
            gm.ApplyUpgradeCard(new Data.UpgradeCardData
            {
                category = Define.UpgradeCategory.AxeUpgrade,
                axeUpgradeType = Define.AxeUpgradeType.AddGlassAxe,
                intValue = 1
            });
            gm.StartStage(1, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            target.ApplyZoneSpecs(gm.ZoneSpecs);

            GameObject glassShatterGo = new GameObject("SelfTest_GlassShatter");
            tempObjects.Add(glassShatterGo);
            GlassAxe glassShatter = (GlassAxe)AxeFactory.EnsureAxeComponent(glassShatterGo, Define.AxeType.Glass);
            glassShatter.Init();
            glassShatter.SetInfo(Managers.Data.AxeDict[Define.AxeType.Glass]);
            glassShatter.OnGrab(Define.HandSide.Right);
            glassShatter.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int glassZone3Score = target.OnAxeHit(glassShatter, target.TargetCenter.position + new Vector3(0.30f, 0f, 0f));
            Assert(glassZone3Score == 0 && glassShatter.State == Define.AxeState.Resolved && gm.GlassAxeCount == 0,
                $"GlassAxe shatters on Zone3 hit and permanently removes GlassAxe (score={glassZone3Score}, state={glassShatter.State}, count={gm.GlassAxeCount})");

            gm.ApplyUpgradeCard(new Data.UpgradeCardData
            {
                category = Define.UpgradeCategory.AxeUpgrade,
                axeUpgradeType = Define.AxeUpgradeType.AddGlassAxe,
                intValue = 1
            });
            GameObject glassHitGo = new GameObject("SelfTest_GlassHit");
            tempObjects.Add(glassHitGo);
            GlassAxe glassHit = (GlassAxe)AxeFactory.EnsureAxeComponent(glassHitGo, Define.AxeType.Glass);
            glassHit.Init();
            glassHit.SetInfo(Managers.Data.AxeDict[Define.AxeType.Glass]);
            glassHit.OnGrab(Define.HandSide.Right);
            glassHit.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int glassZone1Score = target.OnAxeHit(glassHit, target.TargetCenter.position);
            Assert(glassHit.State == Define.AxeState.Stuck && glassZone1Score == 200,
                $"GlassAxe sticks in Zone1 with 4x score 200 (state={glassHit.State}, score={glassZone1Score})");

            // 6. SiameseAxe dual-blade hit + LightningWeapon reapply
            gm.StartNewRun();
            gm.StartStage(3, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            target.ApplyZoneSpecs(gm.ZoneSpecs);

            GameObject siameseGo = new GameObject("SelfTest_Siamese");
            tempObjects.Add(siameseGo);
            GameObject bladeAGo = new GameObject("SiameseBladePointA");
            GameObject bladeBGo = new GameObject("SiameseBladePointB");
            bladeAGo.transform.SetParent(siameseGo.transform, false);
            bladeBGo.transform.SetParent(siameseGo.transform, false);
            bladeAGo.transform.position = target.TargetCenter.position;
            bladeBGo.transform.position = target.TargetCenter.position + new Vector3(0.18f, 0f, 0f);

            SiameseAxe siamese = (SiameseAxe)AxeFactory.EnsureAxeComponent(siameseGo, Define.AxeType.Siamese);
            siamese.Init();
            siamese.SetInfo(Managers.Data.AxeDict[Define.AxeType.Siamese]);
            siamese.SetBladePoints(bladeAGo.transform, bladeBGo.transform);
            Managers.Object.ActiveAxes.Add(siamese);
            siamese.OnGrab(Define.HandSide.Right);
            siamese.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);

            int siameseScore = siamese.ResolveDualBladeHitOnTarget(
                target,
                new BladeContactInfo(bladeAGo.transform.position, Define.StickerHitFlags.GoldenBonus),
                new BladeContactInfo(bladeBGo.transform.position, Define.StickerHitFlags.None));

            Assert(siamese.State == Define.AxeState.Stuck &&
                   siamese.StuckInfo.PrimaryZone == Define.TargetZone.Zone1 &&
                   siamese.StuckInfo.PrimaryBlade.HasGoldenSticker &&
                   siamese.SecondaryBladeHit.Zone == Define.TargetZone.Zone2 &&
                   siameseScore == 160,
                $"SiameseAxe hits Zone1(+70 golden) + Zone2 = 160 (got {siameseScore}, primary={siamese.StuckInfo.PrimaryZone}, secondary={siamese.SecondaryBladeHit.Zone})");

            GameObject lightningGo = new GameObject("SelfTest_Lightning");
            tempObjects.Add(lightningGo);
            LightningWeapon lightning = (LightningWeapon)AxeFactory.EnsureAxeComponent(lightningGo, Define.AxeType.Lightning);
            lightning.Init();
            lightning.SetInfo(Managers.Data.AxeDict[Define.AxeType.Lightning]);
            lightning.OnGrab(Define.HandSide.Right);
            lightning.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int lightningScore = target.OnAxeHit(lightning, target.TargetCenter.position);
            Assert(lightning.State == Define.AxeState.Resolved && lightningScore == 160,
                $"LightningWeapon reapplies SiameseAxe dual-blade score 160 (got {lightningScore}, state={lightning.State})");

            // 7. Multi-axe 3D rack lineup verification (3->4 axes, held slot hide, 10-axe span fit)
            gm.StartNewRun();
            GameObject rackGo = new GameObject("SelfTest_AxeRack");
            tempObjects.Add(rackGo);
            rackGo.transform.position = AxeRackInteractable.DefaultFencePosition;
            rackGo.transform.rotation = Quaternion.Euler(AxeRackInteractable.DefaultFenceEuler);
            rackGo.transform.localScale = Vector3.one * AxeRackInteractable.DefaultFenceScale;
            AxeRackInteractable rack = rackGo.AddComponent<AxeRackInteractable>();
            rack.RefreshRackVisual();
            Assert(rack.DisplayedSlotCount == 3 && rack.CanSelectSlot(0) && rack.CanSelectSlot(2),
                $"Multi-axe rack displays all 3 queued axes side-by-side (got {rack.DisplayedSlotCount})");

            gm.NotifyWeaponGrabbed(gm.CurrentWeaponType);
            rack.RefreshRackVisual();
            Assert(rack.DisplayedSlotCount == 2 && !rack.CanSelectSlot(0) && rack.CanSelectSlot(1),
                $"Holding slot 0 hides slot 0 on rack while keeping slots 1..2 visible (got {rack.DisplayedSlotCount})");
            gm.NotifyWeaponDroppedWithoutThrow();

            for (int extra = gm.AxeSlots.Count; extra < Define.MAX_AXE_COUNT; extra++)
            {
                gm.ApplyUpgradeCard(new Data.UpgradeCardData
                {
                    category = Define.UpgradeCategory.AxeUpgrade,
                    axeUpgradeType = Define.AxeUpgradeType.AddBasicAxe,
                    intValue = 1
                });
            }
            gm.StartStage(3, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            rack.RefreshRackVisual();
            Transform firstSlotTf = rack.GetSlotTransform(0);
            Transform tenthSlotTf = rack.GetSlotTransform(9);
            Assert(rack.DisplayedSlotCount == 10 &&
                   firstSlotTf != null && tenthSlotTf != null &&
                   firstSlotTf.localPosition.x >= -1.15f && tenthSlotTf.localPosition.x <= 1.12f,
                $"10 axes fit cleanly in 1 horizontal row on rack (count={rack.DisplayedSlotCount}, x0={firstSlotTf?.localPosition.x:F2}, x9={tenthSlotTf?.localPosition.x:F2})");
        }
        finally
        {
            for (int i = 0; i < tempObjects.Count; i++)
            {
                if (tempObjects[i] != null)
                    Object.DestroyImmediate(tempObjects[i]);
            }

            ObjectManager.Instance.ActiveAxes.Clear();
            GameManagerEx.ResetInstance();
            ObjectManager.ResetInstance();
            DataManager.ResetInstance();
        }

        if (failures.Count > 0)
            throw new Exception($"VerifyAxeRefactorSelfTest failed {failures.Count} check(s): {string.Join(", ", failures)}");

        Debug.Log("[AxeEndPrototypeBuilder] All VerifyAxeRefactorSelfTest checks PASSED!");
    }

    [MenuItem("Tools/AXEND/5. Run Priority 1 Gameplay Self-Test")]
    public static void VerifyPriority1GameplaySelfTest()
    {
        List<string> failures = new List<string>();
        List<GameObject> tempObjects = new List<GameObject>();
        bool savedStage4Pattern = false;
        Define.BossCommonPattern origStage4Pattern = Define.BossCommonPattern.None;

        void Assert(bool condition, string name)
        {
            if (condition)
                Debug.Log($"[PASS] {name}");
            else
            {
                Debug.LogError($"[FAIL] {name}");
                failures.Add(name);
            }
        }

        try
        {
            GameManagerEx.ResetInstance();
            ObjectManager.ResetInstance();
            DataManager.ResetInstance();
            ResourceManager.ResetInstance();

            foreach (string dir in new[] { PREFAB_AXE_DIR, PREFAB_TARGET_DIR })
            {
                if (!Directory.Exists(dir)) continue;
                foreach (string file in Directory.GetFiles(dir, "*.prefab", SearchOption.TopDirectoryOnly))
                {
                    string assetPath = file.Replace('\\', '/');
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab != null)
                        Managers.Resource.RegisterAssetForEditorTest(Path.GetFileName(assetPath), prefab);
                }
            }

            Managers.Data.Init(forceReload: true);
            GameManagerEx gm = Managers.Game;
            gm.ResetMetaUnlocks();

            // 1. Mirror Boss: cycle/telegraph Phase 1 vs Phase 2, reflection, headshot bypasses MirrorShield, dodge resolves cleanly
            gm.StartNewRun();
            gm.ApplyUpgradeCard(new Data.UpgradeCardData
            {
                category = Define.UpgradeCategory.BossRelic,
                bossRelicType = Define.BossRelicType.MirrorShield
            });
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Mirror, keepCurrentScore: false);

            TargetBase mirrorRaw = Managers.Object.SpawnTargetForStage("Target_Boss_Mirror.prefab", new Vector3(0f, 0f, 4f), Quaternion.identity, Define.StageType.Boss, Define.BossType.Mirror);
            MirrorBossTarget mirrorTarget = mirrorRaw as MirrorBossTarget;
            Assert(mirrorTarget != null, "MirrorBossTarget component spawned");
            if (mirrorTarget != null)
            {
                Assert(Mathf.Approximately(mirrorTarget.CycleInterval, 5f) && Mathf.Approximately(mirrorTarget.TelegraphDuration, 1f),
                    "Mirror Phase 1 cycle is 5s with 1s telegraph");
                mirrorTarget.AdvanceGimmickTimer(4.2f);
                Assert(!mirrorTarget.IsMirrorActive && mirrorTarget.IsTelegraphing,
                    "Mirror Phase 1 enters telegraph 1s before switching");
                mirrorTarget.AdvanceGimmickTimer(0.9f);
                Assert(mirrorTarget.IsMirrorActive && !mirrorTarget.IsTelegraphing,
                    "Mirror Phase 1 switches to MirrorActive at 5s");

                gm.StartStage(7, Define.StageType.Boss, Define.BossType.Mirror, keepCurrentScore: false);
                mirrorTarget.OnStageStart();
                Assert(Mathf.Approximately(mirrorTarget.CycleInterval, 4f) && Mathf.Approximately(mirrorTarget.TelegraphDuration, 0f),
                    "Mirror Phase 2 cycle is 4s with no telegraph");
                mirrorTarget.AdvanceGimmickTimer(3.5f);
                Assert(!mirrorTarget.IsMirrorActive && !mirrorTarget.IsTelegraphing,
                    "Mirror Phase 2 has no telegraph before switching");
                mirrorTarget.AdvanceGimmickTimer(0.6f);
                Assert(mirrorTarget.IsMirrorActive, "Mirror Phase 2 switches to MirrorActive at 4s");

                mirrorTarget.ForceSetMirrorState(false);
                AxeBase normalHitAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
                normalHitAxe.OnGrab(Define.HandSide.Right);
                normalHitAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
                int normalHitScore = mirrorTarget.OnAxeHit(normalHitAxe, mirrorTarget.TargetCenter.position);
                Assert(normalHitScore > 0 && normalHitAxe.State == Define.AxeState.Stuck,
                    $"Mirror Boss scores normally when mirror is inactive (score={normalHitScore})");

                GameObject headGo = new GameObject("SelfTest_MirrorHead");
                tempObjects.Add(headGo);
                headGo.transform.position = new Vector3(0f, 1.6f, 0f);

                mirrorTarget.ForceSetMirrorState(true);
                AxeBase reflectAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
                reflectAxe.OnGrab(Define.HandSide.Right);
                reflectAxe.OnReleaseThrow(Vector3.forward * 12f, Vector3.zero);
                int reflectedScore = mirrorTarget.OnAxeHit(reflectAxe, mirrorTarget.TargetCenter.position);
                Assert(reflectedScore == 0 &&
                       reflectAxe.State == Define.AxeState.Reflected &&
                       reflectAxe.IsReflectionPending &&
                       mirrorTarget.IsWarningRed,
                    "Mirror Boss enters 0.5s red warning and holds axe before reflecting");

                mirrorTarget.AdvanceGimmickTimer(0.25f);
                Assert(mirrorTarget.IsWarningRed &&
                       reflectAxe.IsReflectionPending &&
                       !reflectAxe.EvaluateReflectedFlightStep(headGo.transform),
                    "Mirror Boss stays red and does not launch axe before 0.5s warning elapses");

                mirrorTarget.AdvanceGimmickTimer(0.30f);
                Assert(!mirrorTarget.IsWarningRed && !reflectAxe.IsReflectionPending,
                    "Mirror Boss launches reflected axe after 0.5s warning");

                reflectAxe.transform.position = headGo.transform.position;
                bool headshotHandled = reflectAxe.EvaluateReflectedFlightStep(headGo.transform);
                Assert(headshotHandled && gm.State == Define.GameState.GameOver,
                    "Mirror reflected headshot triggers instant GameOver even with MirrorShield");

                gm.StartNewRun();
                gm.StartStage(2, Define.StageType.Boss, Define.BossType.Mirror, keepCurrentScore: false);
                mirrorTarget.OnStageStart();
                mirrorTarget.ForceSetMirrorState(true);
                AxeBase dodgeAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
                dodgeAxe.OnGrab(Define.HandSide.Right);
                dodgeAxe.OnReleaseThrow(Vector3.forward * 12f, Vector3.zero);
                mirrorTarget.OnAxeHit(dodgeAxe, mirrorTarget.TargetCenter.position);
                mirrorTarget.AdvanceGimmickTimer(0.55f);

                headGo.transform.position = new Vector3(2.5f, 1.6f, 0f);
                dodgeAxe.transform.position = new Vector3(0f, 1.6f, -2.0f);
                bool dodgeHandled = dodgeAxe.EvaluateReflectedFlightStep(headGo.transform);
                Assert(dodgeHandled && dodgeAxe.State == Define.AxeState.Resolved && gm.State == Define.GameState.Playing,
                    "Dodging Mirror reflected axe resolves cleanly without GameOver");
            }

            // 2. Crab Boss: Phase 1 vs Phase 2 speed & WizardLeftHand pull preserves anchor
            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Crab, keepCurrentScore: false);
            CrabBossTarget crabTarget = Managers.Object.SpawnTargetForStage("Target_Boss_Crab.prefab", new Vector3(0f, 0f, 4f), Quaternion.identity, Define.StageType.Boss, Define.BossType.Crab) as CrabBossTarget;
            Assert(crabTarget != null, "CrabBossTarget component spawned");
            if (crabTarget != null)
            {
                Assert(Mathf.Approximately(crabTarget.EffectiveMoveSpeed, 2.5f), $"Crab Phase 1 speed is 2.5 (got {crabTarget.EffectiveMoveSpeed})");
                crabTarget.StepMovement(0.5f);
                float phase1MovedX = crabTarget.transform.position.x;
                Assert(Mathf.Abs(phase1MovedX) > 0.5f, $"Crab Phase 1 moves laterally (x={phase1MovedX})");

                gm.StartStage(7, Define.StageType.Boss, Define.BossType.Crab, keepCurrentScore: false);
                crabTarget.transform.position = new Vector3(0f, 0f, 4f);
                crabTarget.OnStageStart();
                Assert(Mathf.Approximately(crabTarget.EffectiveMoveSpeed, 3.75f), $"Crab Phase 2 speed is 3.75 (1.5x, got {crabTarget.EffectiveMoveSpeed})");

                GameObject playerPosGo = new GameObject("SelfTest_PlayerPos");
                tempObjects.Add(playerPosGo);
                playerPosGo.transform.position = Vector3.zero;
                crabTarget.PullCloserToward(playerPosGo.transform, Define.WIZARD_LEFT_HAND_PULL_RATIO);
                float pulledZ = crabTarget.transform.position.z;
                crabTarget.StepMovement(0.25f);
                Assert(Mathf.Approximately(pulledZ, 3.2f) && Mathf.Approximately(crabTarget.transform.position.z, 3.2f),
                    $"Crab Boss PullCloserToward updates oscillation anchor Z to 3.2 (got {crabTarget.transform.position.z})");
            }

            // 3. Tilted Boss: Phase 1 (45 deg) vs Phase 2 (30 deg) & hit evaluation
            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Tilted, keepCurrentScore: false);
            TiltedBossTarget tiltedTarget = Managers.Object.SpawnTargetForStage("Target_Boss_Tilted.prefab", new Vector3(0f, 0f, 4f), Quaternion.identity, Define.StageType.Boss, Define.BossType.Tilted) as TiltedBossTarget;
            Assert(tiltedTarget != null, "TiltedBossTarget component spawned");
            if (tiltedTarget != null)
            {
                Assert(Mathf.Approximately(tiltedTarget.CurrentGroundTiltAngle, 45f) &&
                       Mathf.Approximately(tiltedTarget.CurrentBackReclineDegrees, 45f),
                    $"Tilted Phase 1 ground tilt is 45 deg (got {tiltedTarget.CurrentGroundTiltAngle})");
                float phase1UpDot = Mathf.Abs(Vector3.Dot(tiltedTarget.TargetCenter.forward, Vector3.up));

                gm.StartStage(7, Define.StageType.Boss, Define.BossType.Tilted, keepCurrentScore: false);
                tiltedTarget.OnStageStart();
                Assert(Mathf.Approximately(tiltedTarget.CurrentGroundTiltAngle, 30f) &&
                       Mathf.Approximately(tiltedTarget.CurrentBackReclineDegrees, 60f),
                    $"Tilted Phase 2 ground tilt is 30 deg (got {tiltedTarget.CurrentGroundTiltAngle})");
                float phase2UpDot = Mathf.Abs(Vector3.Dot(tiltedTarget.TargetCenter.forward, Vector3.up));
                Assert(phase2UpDot > phase1UpDot, "Tilted Phase 2 reclines further backward than Phase 1");
                Assert(tiltedTarget.EvaluateZone(tiltedTarget.TargetCenter.position) == Define.TargetZone.Zone1 &&
                       tiltedTarget.EvaluateZone(tiltedTarget.TargetCenter.position + tiltedTarget.TargetCenter.right * 0.18f) == Define.TargetZone.Zone2,
                    "Tilted TargetCenter evaluates Zone1 and Zone2 accurately");
            }

            // 4. Blackout Boss & StageController lighting / visibility restoration
            GameObject dirLightGo = new GameObject("SelfTest_DirLight");
            tempObjects.Add(dirLightGo);
            Light dirLight = dirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.intensity = 1.25f;

            GameObject stageCtrlGo = new GameObject("SelfTest_StageController");
            tempObjects.Add(stageCtrlGo);
            StageController stageCtrl = stageCtrlGo.AddComponent<StageController>();
            GameObject spawnPtGo = new GameObject("SelfTest_SpawnPt");
            tempObjects.Add(spawnPtGo);
            spawnPtGo.transform.position = new Vector3(0f, 0f, 4f);
            stageCtrl.Configure(spawnPtGo.transform, null, null);
            stageCtrl.BindEvents();

            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Blackout, keepCurrentScore: false);
            BlackoutBossTarget blackoutTarget = Managers.Object.CurrentTarget as BlackoutBossTarget;
            Assert(blackoutTarget != null, "StageController spawns BlackoutBossTarget");

            AxeBase blackoutStuckAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
            blackoutStuckAxe.OnGrab(Define.HandSide.Right);
            blackoutStuckAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            if (blackoutTarget != null)
                blackoutTarget.OnAxeHit(blackoutStuckAxe, blackoutTarget.TargetCenter.position);

            gm.OnUpdate(4.1f);
            Renderer targetRend = blackoutTarget != null ? blackoutTarget.GetComponentInChildren<Renderer>(true) : null;
            Renderer axeRend = blackoutStuckAxe.GetComponentInChildren<Renderer>(true);
            Light playerLight = stageCtrlGo.GetComponentInChildren<Light>(true);
            Assert(gm.IsBlackoutActive &&
                   Mathf.Approximately(dirLight.intensity, 0f) &&
                   playerLight != null && playerLight.enabled &&
                   (targetRend == null || !targetRend.enabled) &&
                   (axeRend == null || !axeRend.enabled),
                "Blackout dims directional light, enables player light, and hides target & stuck axe renderers");

            gm.StartStage(3, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            Assert(!gm.IsBlackoutActive &&
                   Mathf.Approximately(dirLight.intensity, 1.25f) &&
                   (playerLight == null || !playerLight.enabled),
                "Blackout restores directional light and disables player light on stage transition");

            // 5. Twin Boss multi-target spawning (Phase 1 = 2 targets, Phase 2 = 3 targets)
            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Twin, keepCurrentScore: false);
            Assert(Managers.Object.ActiveTargets.Count == 2 &&
                   Managers.Object.ActiveTargets[0] is TwinBossTarget &&
                   Managers.Object.ActiveTargets[1] is TwinBossTarget,
                $"Twin Boss Phase 1 spawns 2 TwinBossTargets (count={Managers.Object.ActiveTargets.Count})");
            Managers.Object.ActiveTargets[0].OnAxeHit(null, Managers.Object.ActiveTargets[0].TargetCenter.position);
            Assert(gm.CurrentScore == 0, "Twin Phase 1 waits for second target match");
            Managers.Object.ActiveTargets[1].OnAxeHit(null, Managers.Object.ActiveTargets[1].TargetCenter.position);
            Assert(gm.CurrentScore == 100, $"Twin Phase 1 scores 100 on 1:1 Zone1 match (score={gm.CurrentScore})");

            gm.StartStage(7, Define.StageType.Boss, Define.BossType.Twin, keepCurrentScore: false);
            Assert(Managers.Object.ActiveTargets.Count == 3,
                $"Twin Boss Phase 2 spawns 3 TwinBossTargets (count={Managers.Object.ActiveTargets.Count})");
            Managers.Object.ActiveTargets[0].OnAxeHit(null, Managers.Object.ActiveTargets[0].TargetCenter.position + Vector3.right * 0.18f);
            Managers.Object.ActiveTargets[1].OnAxeHit(null, Managers.Object.ActiveTargets[1].TargetCenter.position + Vector3.right * 0.18f);
            Assert(gm.CurrentScore == 0, "Twin Phase 2 waits for 3rd target Zone2 match");
            Managers.Object.ActiveTargets[2].OnAxeHit(null, Managers.Object.ActiveTargets[2].TargetCenter.position + Vector3.right * 0.18f);
            Assert(gm.CurrentScore == 120, $"Twin Phase 2 scores 120 on 1:1:1 Zone2 match (score={gm.CurrentScore})");

            // 6. Goose Common Pattern: 3 spawn, shatters GlassAxe without respawn, respawns on score settlement
            if (Managers.Data.StageDict.TryGetValue(4, out Data.StageData stage4Data))
            {
                origStage4Pattern = stage4Data.commonPattern;
                savedStage4Pattern = true;
                stage4Data.commonPattern = Define.BossCommonPattern.Goose;
            }

            gm.StartNewRun();
            gm.ApplyUpgradeCard(new Data.UpgradeCardData
            {
                category = Define.UpgradeCategory.AxeUpgrade,
                axeUpgradeType = Define.AxeUpgradeType.AddGlassAxe,
                intValue = 1
            });
            gm.StartStage(2, Define.StageType.Boss, Define.BossType.Crab, keepCurrentScore: false);
            Assert(Managers.Object.ActiveGeese.Count == 3, $"Goose pattern spawns 3 geese (count={Managers.Object.ActiveGeese.Count})");

            if (Managers.Object.ActiveGeese.Count > 0)
            {
                GooseObstacle goose0 = Managers.Object.ActiveGeese[0];
                GlassAxe gooseGlass = (GlassAxe)Managers.Object.SpawnAxe(Define.AxeType.Glass, Vector3.zero, Quaternion.identity);
                gooseGlass.OnGrab(Define.HandSide.Right);
                gooseGlass.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
                goose0.OnHitByAxe(gooseGlass);
                Assert(!goose0.IsAlive && gooseGlass.State == Define.AxeState.Resolved && gm.GlassAxeCount == 0,
                    "Hitting Goose deactivates goose and permanently shatters GlassAxe without respawning");

                AxeBase scoreAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
                scoreAxe.OnGrab(Define.HandSide.Right);
                scoreAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
                Managers.Object.CurrentTarget.OnAxeHit(scoreAxe, Managers.Object.CurrentTarget.TargetCenter.position);
                Assert(goose0.IsAlive, "Defeated goose respawns when positive score is settled");
            }

            if (savedStage4Pattern && Managers.Data.StageDict.TryGetValue(4, out Data.StageData restoreStage4))
                restoreStage4.commonPattern = origStage4Pattern;

            stageCtrl.UnbindEvents();

            // 7. Magnet Axe: spawns MagneticFieldZone, pulls incoming Thrown axe, clears on stage end
            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            TargetBase magnetHost = Managers.Object.CurrentTarget;
            MagnetAxe magnetAxe = (MagnetAxe)Managers.Object.SpawnAxe(Define.AxeType.Magnet, Vector3.zero, Quaternion.identity);
            magnetAxe.OnGrab(Define.HandSide.Right);
            magnetAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            magnetHost.OnAxeHit(magnetAxe, magnetHost.TargetCenter.position + new Vector3(0.20f, 0f, 0f));

            Assert(Managers.Object.ActiveMagneticFields.Count == 1,
                $"MagnetAxe creates 1 MagneticFieldZone on stick (count={Managers.Object.ActiveMagneticFields.Count})");

            MagneticFieldZone activeField = null;
            foreach (MagneticFieldZone f in Managers.Object.ActiveMagneticFields)
            {
                activeField = f;
                break;
            }

            if (activeField != null)
            {
                AxeBase pulledAxe = Managers.Object.SpawnAxe(
                    Define.AxeType.Basic,
                    activeField.transform.position + new Vector3(0.14f, 0f, -0.25f),
                    Quaternion.identity);
                pulledAxe.OnGrab(Define.HandSide.Right);
                pulledAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
                bool didPull = activeField.ApplyMagneticPullToAxe(pulledAxe, 0.02f);
                Assert(didPull && pulledAxe.Rb.linearVelocity.x < -0.1f,
                    $"MagneticFieldZone pulls incoming Thrown axe toward field center (vx={pulledAxe.Rb.linearVelocity.x:F2})");
            }

            Managers.Object.ClearAxes();
            Assert(Managers.Object.ActiveMagneticFields.Count == 0, "ClearAxes cleans up all MagneticFieldZones");

            // 8. Phantom Axe Boss Relic: synchronous extra hit in same zone without extra queue consumption
            Managers.Object.ClearAxes();
            gm.StartNewRun();
            gm.ApplyUpgradeCard(new Data.UpgradeCardData
            {
                category = Define.UpgradeCategory.BossRelic,
                bossRelicType = Define.BossRelicType.PhantomAxe
            });
            gm.StartStage(1, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            TargetBase phantomHost = Managers.Object.CurrentTarget;
            AxeBase mainAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
            mainAxe.OnGrab(Define.HandSide.Right);
            mainAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            phantomHost.OnAxeHit(mainAxe, phantomHost.TargetCenter.position);
            Assert(gm.CurrentScore == 100 && gm.State == Define.GameState.RewardSelect,
                $"PhantomAxe relic adds +50 clone strike in Zone1 -> 100 pts immediate clear (score={gm.CurrentScore}, state={gm.State})");

            // 9. Wizard's Right Hand: hits stuck axe -> pauses timer -> zone selection relocates -> Lightning reapplies new zone
            Managers.Object.ClearAxes();
            gm.StartNewRun();
            gm.StartStage(2, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            TargetBase wizHost = Managers.Object.CurrentTarget;

            AxeBase stuckAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
            stuckAxe.OnGrab(Define.HandSide.Right);
            stuckAxe.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int z5Score = wizHost.OnAxeHit(stuckAxe, wizHost.TargetCenter.position + new Vector3(0.54f, 0f, 0f));
            Assert(z5Score == 10 && stuckAxe.StuckInfo.PrimaryZone == Define.TargetZone.Zone5,
                $"BasicAxe sticks in Zone5 for 10 pts (score={z5Score}, zone={stuckAxe.StuckInfo.PrimaryZone})");

            WizardRightHandWeapon wizRight = (WizardRightHandWeapon)Managers.Object.SpawnAxe(Define.AxeType.WizardRightHand, Vector3.zero, Quaternion.identity);
            wizRight.OnGrab(Define.HandSide.Right);
            wizRight.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int wizScore = wizHost.OnAxeHit(wizRight, stuckAxe.transform.position);
            Assert(wizScore == 0 && WizardRightHandWeapon.IsAwaitingZoneSelection && gm.IsWeaponTimerPaused,
                "WizardRightHand hitting stuck axe enters zone selection and pauses weapon timer");

            bool confirmed = WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone1);
            Assert(confirmed &&
                   !WizardRightHandWeapon.IsAwaitingZoneSelection &&
                   !gm.IsWeaponTimerPaused &&
                   stuckAxe.StuckInfo.PrimaryZone == Define.TargetZone.Zone1 &&
                   gm.CurrentScore == 10,
                $"WizardRightHand relocates stuck axe to Zone1 with 0 direct score (zone={stuckAxe.StuckInfo.PrimaryZone}, score={gm.CurrentScore})");

            LightningWeapon postWizLightning = (LightningWeapon)Managers.Object.SpawnAxe(Define.AxeType.Lightning, Vector3.zero, Quaternion.identity);
            postWizLightning.OnGrab(Define.HandSide.Right);
            postWizLightning.OnReleaseThrow(Vector3.forward * 10f, Vector3.zero);
            int postWizLightningScore = wizHost.OnAxeHit(postWizLightning, wizHost.TargetCenter.position);
            Assert(postWizLightningScore == 50 && gm.CurrentScore == 60,
                $"Lightning after WizardRightHand relocation scores relocated Zone1 (50 pts -> total 60, got {postWizLightningScore}/{gm.CurrentScore})");

            // 10. Axe Mesh Forward Alignment & Blade/Handle Embed Pose
            Managers.Object.ClearAxes();
            gm.StartNewRun();
            gm.StartStage(1, Define.StageType.Normal, Define.BossType.None, keepCurrentScore: false);
            TargetBase embedTarget = Managers.Object.SpawnTargetForStage("Target_Normal.prefab", new Vector3(0f, 0f, 4f), Quaternion.identity, Define.StageType.Normal, Define.BossType.None);

            GameObject basicPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_AXE_DIR}/Axe_Basic.prefab");
            BoxCollider basicPrefabCol = basicPrefab != null ? basicPrefab.GetComponent<BoxCollider>() : null;
            Assert(basicPrefabCol != null && basicPrefabCol.size.z > basicPrefabCol.size.x * 1.8f,
                $"Axe_Basic prefab forward depth > lateral thickness (size={basicPrefabCol?.size})");

            AxeBase awkwardAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.Euler(5f, 75f, 65f));
            awkwardAxe.OnGrab(Define.HandSide.Right);
            awkwardAxe.transform.rotation = Quaternion.Euler(5f, 75f, 65f);
            awkwardAxe.OnReleaseThrow(Vector3.forward * 12f, Vector3.right * 22f);
            awkwardAxe.transform.rotation = Quaternion.Euler(5f, 75f, 65f);
            embedTarget.OnAxeHit(awkwardAxe, embedTarget.TargetCenter.position);
            float forwardDot = Vector3.Dot(awkwardAxe.transform.forward, embedTarget.TargetCenter.forward);
            float rightDot = Mathf.Abs(Vector3.Dot(awkwardAxe.transform.right, embedTarget.TargetCenter.forward));
            Assert(awkwardAxe.State == Define.AxeState.Stuck && forwardDot > 0.70f && rightDot < 0.35f,
                $"Blade-first embed aligns forward into target and stands upright (forwardDot={forwardDot:F2}, rightDot={rightDot:F2})");

            AxeBase handleFirstAxe = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.LookRotation(Vector3.up, -Vector3.forward));
            handleFirstAxe.OnGrab(Define.HandSide.Right);
            handleFirstAxe.transform.rotation = Quaternion.LookRotation(Vector3.up, -Vector3.forward);
            handleFirstAxe.OnReleaseThrow(Vector3.forward * 12f, Vector3.right * 22f);
            handleFirstAxe.transform.rotation = Quaternion.LookRotation(Vector3.up, -Vector3.forward);
            embedTarget.OnAxeHit(handleFirstAxe, embedTarget.TargetCenter.position + Vector3.right * 0.16f);
            float handleButtDot = Vector3.Dot(-handleFirstAxe.transform.up, embedTarget.TargetCenter.forward);
            Assert(handleFirstAxe.State == Define.AxeState.Stuck && handleButtDot > 0.70f,
                $"Handle-first embed drives handle butt into target (handleButtDot={handleButtDot:F2})");

            // 11. Gull movement-aligned facing & 3-Canvas UI_GameHUD layout verification
            GooseObstacle patrolGoose = Managers.Object.SpawnGoose(new Vector3(0f, 1.2f, 2.8f), Quaternion.identity);
            Assert(patrolGoose != null, "Obstacle_Goose prefab spawns cleanly");
            if (patrolGoose != null)
            {
                patrolGoose.ConfigurePatrol(new Vector3(0f, 1.2f, 2.8f), Quaternion.identity, 1.35f, 2.0f, 0f, 0f);
                float rightFaceDot = Vector3.Dot(patrolGoose.transform.forward, patrolGoose.CurrentMoveDirection);
                float zLeakRight = Mathf.Abs(Vector3.Dot(patrolGoose.transform.forward, Vector3.forward));

                patrolGoose.ConfigurePatrol(new Vector3(0f, 1.2f, 2.8f), Quaternion.identity, 1.35f, 2.0f, 2.0f, 0f);
                float leftFaceDot = Vector3.Dot(patrolGoose.transform.forward, patrolGoose.CurrentMoveDirection);
                float zLeakLeft = Mathf.Abs(Vector3.Dot(patrolGoose.transform.forward, Vector3.forward));

                Assert(rightFaceDot > 0.98f && leftFaceDot > 0.98f && zLeakRight < 0.05f && zLeakLeft < 0.05f,
                    $"Gull faces patrol movement direction instead of player/target (rightDot={rightFaceDot:F2}, leftDot={leftFaceDot:F2})");
            }

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFAB_UI_DIR}/UI_GameHUD.prefab");
            Transform frontCanvas = hudPrefab != null ? hudPrefab.transform.Find("FrontStatusCanvas") : null;
            Transform leftCanvas = hudPrefab != null ? hudPrefab.transform.Find("LeftStorageCanvas") : null;
            Transform rightCanvas = hudPrefab != null ? hudPrefab.transform.Find("RightAxeRackCanvas") : null;
            Assert(hudPrefab != null &&
                   hudPrefab.GetComponent<Canvas>() == null &&
                   frontCanvas != null && frontCanvas.GetComponent<Canvas>() != null &&
                   leftCanvas != null && leftCanvas.GetComponent<Canvas>() != null && leftCanvas.localPosition.x < -1.0f &&
                   rightCanvas != null && rightCanvas.GetComponent<Canvas>() != null && rightCanvas.localPosition.x > 1.0f &&
                   hudPrefab.transform.Find("RightAxeRackCanvas/AxeSlotsPanel/AxeRowMainBtn0") != null,
                "UI_GameHUD uses 3 independent WorldSpace Canvases (Front, Left crate, Right rack with reorder rows)");

            gm.StartNewRun();
            GameObject hudInst = Object.Instantiate(hudPrefab);
            tempObjects.Add(hudInst);
            UI_GameHUD hudComp = hudInst.GetComponent<UI_GameHUD>();
            hudComp.Init();
            hudComp.RefreshAll();
            Transform rowUp0 = hudInst.transform.Find("RightAxeRackCanvas/AxeSlotsPanel/AxeRowUpBtn0");
            Transform rowDownLast = hudInst.transform.Find("RightAxeRackCanvas/AxeSlotsPanel/AxeRowDownBtn2");
            Transform rowDownMid = hudInst.transform.Find("RightAxeRackCanvas/AxeSlotsPanel/AxeRowDownBtn1");
            Assert(rowUp0 != null && rowUp0.gameObject.activeSelf &&
                   rowDownLast != null && rowDownLast.gameObject.activeSelf &&
                   rowDownMid != null && rowDownMid.gameObject.activeSelf &&
                   rowUp0.GetComponent<UnityEngine.UI.Button>()?.interactable == true &&
                   rowDownLast.GetComponent<UnityEngine.UI.Button>()?.interactable == true,
                "Rack UI keeps both up and down arrows active & bright on every row");

            GameObject rackGo = new GameObject("SelfTest_AxeRack");
            tempObjects.Add(rackGo);
            rackGo.transform.position = AxeRackInteractable.DefaultFencePosition;
            rackGo.transform.rotation = Quaternion.Euler(AxeRackInteractable.DefaultFenceEuler);
            rackGo.transform.localScale = Vector3.one * AxeRackInteractable.DefaultFenceScale;
            AxeRackInteractable rackComp = rackGo.AddComponent<AxeRackInteractable>();
            rackComp.EnsureSetup();
            rackComp.RefreshRackVisual();
            Assert(rackComp.DisplayedSlotCount == 3 && rackComp.DisplayedWeaponType == gm.CurrentWeaponType,
                $"AxeRackInteractable displays all 3 queued weapons side-by-side (count={rackComp.DisplayedSlotCount}, front={rackComp.DisplayedWeaponType})");
            gm.NotifyWeaponGrabbed(gm.CurrentWeaponType);
            rackComp.RefreshRackVisual();
            Assert(rackComp.DisplayedSlotCount == 2 && !rackComp.CanSelectSlot(0) && rackComp.CanSelectSlot(1),
                $"AxeRackInteractable hides only slot 0 while weapon is held and keeps slots 1..2 on rack (count={rackComp.DisplayedSlotCount})");

            // 12. VR Pinch-Grip State Machine (Index + A/B, Release-All Throw) & Axe Throw/Impact Physics
            VRThrowController.HandGrabTracker tracker = new VRThrowController.HandGrabTracker();
            tracker.Update(new VRThrowController.VRHandInputSample { IndexAxis = 1.0f, IndexButtonHeld = true });
            Assert(!tracker.CanTriggerGrab, "Index trigger alone does not trigger axe grab");

            tracker.Update(new VRThrowController.VRHandInputSample { FaceOneHeld = true });
            Assert(!tracker.CanTriggerGrab, "Face button (A/B) alone does not trigger axe grab");

            tracker.Update(new VRThrowController.VRHandInputSample { IndexAxis = 0.8f, FaceOneHeld = true });
            Assert(tracker.CanTriggerGrab, "Index + A triggers axe grab");
            tracker.ConsumeGrab();
            Assert(!tracker.CanTriggerGrab, "Consumed grab does not re-trigger while held");

            tracker.Update(new VRThrowController.VRHandInputSample { IndexAxis = 0f, FaceOneHeld = true });
            Assert(tracker.IsAnyGrabButtonHeld, "Releasing index while still holding A keeps axe held");

            tracker.Update(new VRThrowController.VRHandInputSample { IndexAxis = 0f, FaceOneHeld = false, FaceTwoHeld = true });
            Assert(tracker.IsAnyGrabButtonHeld, "Switching to B keeps axe held without throwing");

            tracker.Update(new VRThrowController.VRHandInputSample());
            Assert(!tracker.IsAnyGrabButtonHeld && tracker.IsRearmed, "Releasing ALL grab buttons triggers throw and rearms tracker");

            tracker.Update(new VRThrowController.VRHandInputSample { IndexAxis = 0.9f, FaceOneHeld = true });
            tracker.DisarmUntilAllReleased();
            Assert(!tracker.CanTriggerGrab, "DisarmUntilAllReleased prevents immediate grab while buttons remain held");
            tracker.Update(new VRThrowController.VRHandInputSample());
            Assert(tracker.IsRearmed, "Tracker rearms once all buttons are released after disarm");

            GameObject throwCtrlGo = new GameObject("SelfTest_VRThrowController");
            tempObjects.Add(throwCtrlGo);
            VRThrowController testThrowCtrl = throwCtrlGo.AddComponent<VRThrowController>();
            AxeBase physBasic = Managers.Object.SpawnAxe(Define.AxeType.Basic, Vector3.zero, Quaternion.identity);
            AxeBase physBig = Managers.Object.SpawnAxe(Define.AxeType.Big, Vector3.zero, Quaternion.identity);
            AxeBase physDuck = Managers.Object.SpawnAxe(Define.AxeType.DuckDoll, Vector3.zero, Quaternion.identity);
            Assert(physBasic.CenterOfMassLocalOffset.y > 0.05f &&
                   physBig.PhysicalMass > physBasic.PhysicalMass &&
                   physBasic.RequiresBladeAlignmentToStick &&
                   !physDuck.RequiresBladeAlignmentToStick,
                "Weapon physical profiles define head-heavy CoM, heavier BigAxe mass, and non-bladed DuckDoll");

            List<VRThrowController.HandKinematicsSample> fakeSamples = new List<VRThrowController.HandKinematicsSample>
            {
                new VRThrowController.HandKinematicsSample
                {
                    Time = 1.00f,
                    WorldPos = new Vector3(0f, 1.2f, 0f),
                    LinearVel = new Vector3(0f, 1.0f, 8.0f),
                    AngularVel = physBasic.transform.right * 14f
                },
                new VRThrowController.HandKinematicsSample
                {
                    Time = 1.03f,
                    WorldPos = new Vector3(0f, 1.2f, 0.2f),
                    LinearVel = new Vector3(0f, 0.2f, 3.0f),
                    AngularVel = physBasic.transform.right * 10f
                }
            };
            testThrowCtrl.ComputeThrowKinematicsFromHistory(fakeSamples, null, physBasic, out Vector3 kinLin, out Vector3 kinAng);
            Assert(kinLin.z > 7.0f && Vector3.Dot(kinAng, physBasic.transform.right) >= 10f,
                $"Peak-window throw kinematics preserve peak swing speed & wrist spin (kinLin={kinLin}, kinAng={kinAng})");

            physBasic.OnGrab(Define.HandSide.Right);
            physBasic.OnReleaseThrow(Vector3.forward * 10f, physBasic.transform.right * 12f);
            physBasic.ApplyPhysicalBounceOffTarget(embedTarget.TargetCenter.forward, Vector3.forward * 10f, showFeedback: false);
            Assert(physBasic.State == Define.AxeState.MissPending &&
                   Vector3.Dot(physBasic.Rb.linearVelocity, embedTarget.TargetCenter.forward) < 0f,
                $"Physical bounce rebounds outward off target and enters MissPending (state={physBasic.State}, vel={physBasic.Rb.linearVelocity})");
        }
        finally
        {
            if (savedStage4Pattern && Managers.Data != null && Managers.Data.StageDict.TryGetValue(4, out Data.StageData restoreStage4))
                restoreStage4.commonPattern = origStage4Pattern;

            if (WizardRightHandWeapon.ActiveSelector != null)
                WizardRightHandWeapon.ActiveSelector.CancelSelectionAndResolve();

            for (int i = 0; i < tempObjects.Count; i++)
            {
                if (tempObjects[i] != null)
                    Object.DestroyImmediate(tempObjects[i]);
            }

            ObjectManager.Instance.Clear();
            GameManagerEx.Instance.Clear();
            ResourceManager.Instance.Clear();
            GameManagerEx.ResetInstance();
            ObjectManager.ResetInstance();
            DataManager.ResetInstance();
            ResourceManager.ResetInstance();
        }

        if (failures.Count > 0)
            throw new Exception($"VerifyPriority1GameplaySelfTest failed {failures.Count} check(s): {string.Join(", ", failures)}");

        Debug.Log("[AxeEndPrototypeBuilder] All VerifyPriority1GameplaySelfTest checks PASSED!");
    }

    static AddressableAssetGroup GetOrCreateGroup(AddressableAssetSettings settings, string groupName)
    {
        AddressableAssetGroup group = settings.FindGroup(groupName);
        if (group == null)
        {
            group = settings.CreateGroup(
                groupName,
                false,
                false,
                true,
                null,
                typeof(BundledAssetGroupSchema),
                typeof(ContentUpdateGroupSchema));
        }

        return group;
    }

    static int RegisterDirectoryEntries(
        AddressableAssetSettings settings,
        AddressableAssetGroup group,
        string directory,
        string searchPattern,
        Func<string, string> addressResolver,
        string label)
    {
        if (!Directory.Exists(directory))
            return 0;

        string[] files = Directory.GetFiles(directory, searchPattern, SearchOption.TopDirectoryOnly);
        int count = 0;

        for (int i = 0; i < files.Length; i++)
        {
            string assetPath = files[i].Replace('\\', '/');
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
                continue;

            string fileName = Path.GetFileName(assetPath);
            string address = addressResolver(fileName);
            AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
            entry.address = address;
            entry.labels.Clear();
            entry.SetLabel(label, true, true, false);
            count++;
        }

        return count;
    }

    static int RegisterSingleEntry(
        AddressableAssetSettings settings,
        AddressableAssetGroup group,
        string assetPath,
        string address,
        string label)
    {
        if (!File.Exists(assetPath))
            return 0;

        string guid = AssetDatabase.AssetPathToGUID(assetPath);
        if (string.IsNullOrEmpty(guid))
            return 0;

        AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
        entry.address = address;
        entry.labels.Clear();
        entry.SetLabel(label, true, true, false);
        return 1;
    }

    static void EnsureDirectories()
    {
        string[] dirs =
        {
            "Assets/01_Scenes",
            "Assets/@Resources",
            "Assets/@Resources/Art",
            "Assets/@Resources/Art/Materials",
            MAT_DIR,
            "Assets/@Resources/Prefabs",
            PREFAB_AXE_DIR,
            PREFAB_TARGET_DIR,
            PREFAB_UI_DIR,
            PREFAB_ENV_DIR,
        };

        foreach (string dir in dirs)
        {
            if (!AssetDatabase.IsValidFolder(dir))
            {
                string parent = Path.GetDirectoryName(dir)?.Replace('\\', '/');
                string folderName = Path.GetFileName(dir);
                if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(folderName))
                    AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }

    static void ImportTMPResourcesIfNeeded()
    {
        if (File.Exists("Assets/TextMesh Pro/Resources/TMP Settings.asset"))
            return;

        if (File.Exists(TMP_ESSENTIALS_PACKAGE))
        {
            AssetDatabase.ImportPackage(TMP_ESSENTIALS_PACKAGE, false);
            AssetDatabase.Refresh();
        }
    }

    static void EnsureGlbModelsImported()
    {
        if (!Directory.Exists(MODELS_DIR))
            return;

        string[] glbFiles = Directory.GetFiles(MODELS_DIR, "*.glb", SearchOption.AllDirectories);
        for (int i = 0; i < glbFiles.Length; i++)
        {
            string assetPath = glbFiles[i].Replace('\\', '/');
            if (AssetDatabase.LoadAssetAtPath<GameObject>(assetPath) == null)
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }
    }

    static void ConfigureIconSprites()
    {
        if (!Directory.Exists(ICONS_DIR))
            return;

        string[] pngFiles = Directory.GetFiles(ICONS_DIR, "*.png", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < pngFiles.Length; i++)
        {
            string assetPath = pngFiles[i].Replace('\\', '/');
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                continue;

            bool needsReimport = importer.textureType != TextureImporterType.Sprite ||
                                 importer.spriteImportMode != SpriteImportMode.Single ||
                                 !importer.alphaIsTransparency ||
                                 importer.mipmapEnabled;

            if (needsReimport)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }

    static TMP_FontAsset LoadDefaultTMPFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(
            "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
    }

    static Dictionary<string, Material> CreatePrototypeMaterials()
    {
        Dictionary<string, Material> mats = new Dictionary<string, Material>();
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        mats["Wood"] = CreateOrUpdateMaterial("Mat_Proto_Wood", urpLit, new Color(0.45f, 0.27f, 0.14f, 1f));
        mats["Steel"] = CreateOrUpdateMaterial("Mat_Proto_Steel", urpLit, new Color(0.75f, 0.78f, 0.84f, 1f), metallic: 0.7f, smoothness: 0.65f);
        mats["BigSteel"] = CreateOrUpdateMaterial("Mat_Proto_BigSteel", urpLit, new Color(0.32f, 0.35f, 0.42f, 1f), metallic: 0.8f, smoothness: 0.55f);
        mats["Glass"] = CreateOrUpdateMaterial("Mat_Proto_Glass", urpLit, new Color(0.55f, 0.90f, 1.0f, 0.48f), metallic: 0.1f, smoothness: 0.95f, transparent: true);
        mats["Phantom"] = CreateOrUpdateMaterial("Mat_Proto_Phantom", urpLit, new Color(0.30f, 0.95f, 0.90f, 0.45f), metallic: 0.0f, smoothness: 0.8f, transparent: true);
        mats["Magnet"] = CreateOrUpdateMaterial("Mat_Proto_Magnet", urpLit, new Color(0.90f, 0.22f, 0.22f, 1f), metallic: 0.4f, smoothness: 0.6f);
        mats["Duck"] = CreateOrUpdateMaterial("Mat_Proto_Duck", urpLit, new Color(1.0f, 0.85f, 0.10f, 1f));
        mats["WizardRight"] = CreateOrUpdateMaterial("Mat_Proto_WizardRight", urpLit, new Color(0.65f, 0.30f, 0.95f, 1f));
        mats["WizardLeft"] = CreateOrUpdateMaterial("Mat_Proto_WizardLeft", urpLit, new Color(0.25f, 0.55f, 0.98f, 1f));
        mats["Lightning"] = CreateOrUpdateMaterial("Mat_Proto_Lightning", urpLit, new Color(1.0f, 0.92f, 0.20f, 1f), metallic: 0.35f, smoothness: 0.85f);
        mats["Mirror"] = CreateOrUpdateMaterial("Mat_Proto_Mirror", urpLit, new Color(0.86f, 0.92f, 0.98f, 1f), metallic: 1.0f, smoothness: 0.98f);
        mats["MirrorTelegraph"] = CreateOrUpdateMaterial("Mat_Proto_MirrorTelegraph", urpLit, new Color(0.75f, 0.95f, 1f, 0.55f), metallic: 0.3f, smoothness: 0.9f, transparent: true);
        Material mirrorWarnMat = CreateOrUpdateMaterial("Mat_Proto_MirrorWarning", urpLit, new Color(1.0f, 0.12f, 0.12f, 1f), metallic: 0.65f, smoothness: 0.90f);
        if (mirrorWarnMat.HasProperty("_EmissionColor"))
        {
            mirrorWarnMat.EnableKeyword("_EMISSION");
            mirrorWarnMat.SetColor("_EmissionColor", new Color(0.85f, 0.08f, 0.08f, 1f));
            EditorUtility.SetDirty(mirrorWarnMat);
        }
        mats["MirrorWarning"] = mirrorWarnMat;
        mats["MagneticField"] = CreateOrUpdateMaterial("Mat_Proto_MagneticField", urpLit, new Color(0.95f, 0.25f, 0.55f, 0.28f), metallic: 0.0f, smoothness: 0.7f, transparent: true);

        mats["Zone1"] = CreateOrUpdateMaterial("Mat_Proto_Zone1", urpLit, new Color(0.92f, 0.18f, 0.18f, 1f));
        mats["Zone2"] = CreateOrUpdateMaterial("Mat_Proto_Zone2", urpLit, new Color(0.98f, 0.80f, 0.15f, 1f));
        mats["Zone3"] = CreateOrUpdateMaterial("Mat_Proto_Zone3", urpLit, new Color(0.20f, 0.55f, 0.95f, 1f));
        mats["Zone4"] = CreateOrUpdateMaterial("Mat_Proto_Zone4", urpLit, new Color(0.18f, 0.20f, 0.24f, 1f));
        mats["Zone5"] = CreateOrUpdateMaterial("Mat_Proto_Zone5", urpLit, new Color(0.92f, 0.92f, 0.92f, 1f));
        mats["GoldenSticker"] = CreateOrUpdateMaterial("Mat_Proto_GoldenSticker", urpLit, new Color(0.15f, 0.88f, 0.32f, 1f), metallic: 0.35f, smoothness: 0.80f);
        mats["TrapSticker"] = CreateOrUpdateMaterial("Mat_Proto_TrapSticker", urpLit, new Color(0.62f, 0.18f, 0.92f, 1f), metallic: 0.30f, smoothness: 0.75f);

        mats["PlayZone"] = CreateOrUpdateMaterial("Mat_Proto_PlayZone", urpLit, new Color(0.2f, 0.9f, 0.4f, 0.55f), transparent: true);
        mats["Floor"] = CreateOrUpdateMaterial("Mat_Proto_Floor", urpLit, new Color(0.23f, 0.25f, 0.29f, 1f));
        mats["Grass"] = CreateOrUpdateMaterial("Mat_Proto_Grass", urpLit, new Color(0.32f, 0.52f, 0.24f, 1f), metallic: 0f, smoothness: 0.1f);
        mats["Wall"] = CreateOrUpdateMaterial("Mat_Proto_Wall", urpLit, new Color(0.32f, 0.34f, 0.39f, 1f));

        return mats;
    }

    static void UpgradeExternalMaterialsToURP()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? urpLit;
        if (urpLit == null)
            return;

        Material mainMat = AssetDatabase.LoadAssetAtPath<Material>($"{RPGPP_MAT_DIR}/rpgpp_lt_mat_a.mat");
        if (mainMat != null)
        {
            Texture tex = mainMat.HasProperty("_MainTex") ? mainMat.GetTexture("_MainTex") : null;
            if (tex == null && mainMat.HasProperty("_BaseMap"))
                tex = mainMat.GetTexture("_BaseMap");
            if (tex == null)
                tex = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("0bb174f69c9851a48b09bf7d8180c39e"));

            mainMat.shader = urpLit;
            if (tex != null && mainMat.HasProperty("_BaseMap"))
                mainMat.SetTexture("_BaseMap", tex);
            if (mainMat.HasProperty(BaseColorProp))
                mainMat.SetColor(BaseColorProp, Color.white);
            if (mainMat.HasProperty("_Smoothness"))
                mainMat.SetFloat("_Smoothness", 0.15f);
            if (mainMat.HasProperty("_Metallic"))
                mainMat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mainMat);
        }

        Material cloudMat = AssetDatabase.LoadAssetAtPath<Material>($"{RPGPP_MAT_DIR}/rpgpp_lt_cloud_a.mat");
        if (cloudMat != null)
        {
            cloudMat.shader = urpLit;
            if (cloudMat.HasProperty(BaseColorProp))
                cloudMat.SetColor(BaseColorProp, new Color(0.96f, 0.97f, 1f, 1f));
            if (cloudMat.HasProperty("_Smoothness"))
                cloudMat.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(cloudMat);
        }

        Material skyMat = AssetDatabase.LoadAssetAtPath<Material>($"{RPGPP_MAT_DIR}/rpgpp_lt_sky_a.mat");
        if (skyMat != null && urpUnlit != null)
        {
            Texture skyTex = skyMat.HasProperty("_MainTex") ? skyMat.GetTexture("_MainTex") : null;
            if (skyTex == null && skyMat.HasProperty("_BaseMap"))
                skyTex = skyMat.GetTexture("_BaseMap");
            if (skyTex == null)
                skyTex = AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath("5c4fa0e44769f8f46a06d96031e56a4e"));

            skyMat.shader = urpUnlit;
            if (skyTex != null && skyMat.HasProperty("_BaseMap"))
                skyMat.SetTexture("_BaseMap", skyTex);
            if (skyMat.HasProperty(BaseColorProp))
                skyMat.SetColor(BaseColorProp, Color.white);
            EditorUtility.SetDirty(skyMat);
        }
    }

    static KenneyUISkin ConfigureKenneyUISprites()
    {
        KenneyUISkin skin = new KenneyUISkin
        {
            PanelDark = LoadOrConvertKenneySprite("panel_brown_dark.png", new Vector4(16f, 16f, 16f, 16f)),
            PanelFrame = LoadOrConvertKenneySprite("panel_brown_corners_a.png", new Vector4(16f, 16f, 16f, 16f)),
            PanelSteel = LoadOrConvertKenneySprite("panel_grey_bolts_dark.png", new Vector4(16f, 16f, 16f, 16f)),
            Banner = LoadOrConvertKenneySprite("banner_modern.png", new Vector4(24f, 12f, 24f, 12f)),
            ButtonBrown = LoadOrConvertKenneySprite("button_brown.png", new Vector4(14f, 14f, 14f, 14f)),
            ButtonGrey = LoadOrConvertKenneySprite("button_grey.png", new Vector4(14f, 14f, 14f, 14f)),
            ButtonRed = LoadOrConvertKenneySprite("button_red.png", new Vector4(14f, 14f, 14f, 14f)),
            ProgressBg = LoadOrConvertKenneySprite("progress_white_border.png", new Vector4(6f, 6f, 6f, 6f)),
            ProgressGreen = LoadOrConvertKenneySprite("progress_green.png", new Vector4(6f, 6f, 6f, 6f)),
            ProgressBlue = LoadOrConvertKenneySprite("progress_blue.png", new Vector4(6f, 6f, 6f, 6f)),
            RoundFlatGreen = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Green/Default/button_round_flat.png", Vector4.zero),
            RoundFlatBlue = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Blue/Default/button_round_flat.png", Vector4.zero),
            RectBlue = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Blue/Default/button_rectangle_depth_flat.png", new Vector4(12f, 12f, 12f, 8f)),
            SquareBlue = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Blue/Default/button_square_depth_flat.png", new Vector4(12f, 12f, 12f, 8f)),
            ArrowUp = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Extra/Default/icon_arrow_up_light.png", Vector4.zero),
            ArrowDown = LoadOrConvertSpriteAtPath($"{KENNEY_UI_PACK_DIR}/Extra/Default/icon_arrow_down_light.png", Vector4.zero),
        };
        return skin;
    }

    static Sprite LoadOrConvertKenneySprite(string fileName, Vector4 border)
    {
        return LoadOrConvertSpriteAtPath($"{KENNEY_ADV_DIR}/{fileName}", border);
    }

    static Sprite LoadOrConvertSpriteAtPath(string path, Vector4 border)
    {
        if (!File.Exists(path))
            return null;

        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer != null)
        {
            bool changed = importer.textureType != TextureImporterType.Sprite ||
                           importer.spriteImportMode != SpriteImportMode.Single ||
                           !importer.alphaIsTransparency ||
                           importer.mipmapEnabled ||
                           importer.spriteBorder != border;
            if (changed)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.spriteBorder = border;
                importer.SaveAndReimport();
            }
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Material CreateOrUpdateMaterial(string fileName, Shader shader, Color color, float metallic = 0f, float smoothness = 0.4f, bool transparent = false)
    {
        string path = $"{MAT_DIR}/{fileName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        if (mat.HasProperty(BaseColorProp))
            mat.SetColor(BaseColorProp, color);
        mat.color = color;

        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);

        if (transparent)
        {
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend"))
                mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite"))
                mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
        }
        else
        {
            if (mat.HasProperty("_Surface"))
                mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_ZWrite"))
                mat.SetInt("_ZWrite", 1);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 2000;
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void CreateAxePrefabs(Dictionary<string, Material> mats)
    {
        Quaternion smallAxeForwardRot = Quaternion.Euler(0f, 90f, 0f);
        Quaternion bigAxeForwardRot = Quaternion.Euler(0f, 0f, 26.5f);

        CreateWeaponPrefab(Define.AxeType.Basic, "Axe_Basic.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Steel"], null, false, false, smallAxeForwardRot);
        CreateWeaponPrefab(Define.AxeType.Big, "Axe_Big.prefab", MODEL_AXE_BIG, 0.68f, mats["Wood"], mats["BigSteel"], null, false, false, bigAxeForwardRot);
        CreateWeaponPrefab(Define.AxeType.Glass, "Axe_Glass.prefab", MODEL_AXE_SMALL, 0.44f, mats["Glass"], mats["Glass"], mats["Glass"], false, false, smallAxeForwardRot);
        CreateWeaponPrefab(Define.AxeType.Magnet, "Axe_Magnet.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Magnet"], null, false, true, smallAxeForwardRot);
        CreateWeaponPrefab(Define.AxeType.Siamese, "Axe_Siamese.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Steel"], null, false, false);
        CreateWeaponPrefab(Define.AxeType.Phantom, "Axe_Phantom.prefab", MODEL_AXE_SMALL, 0.44f, mats["Phantom"], mats["Phantom"], mats["Phantom"], false, false, smallAxeForwardRot);
        CreateWeaponPrefab(Define.AxeType.DuckDoll, "Axe_DuckDoll.prefab", MODEL_DUCK, 0.18f, mats["Duck"], mats["Duck"], null, false, false);
        CreateWeaponPrefab(Define.AxeType.WizardRightHand, "Weapon_WizardRightHand.prefab", MODEL_HAND, 0.24f, mats["WizardRight"], mats["WizardRight"], mats["WizardRight"], false, false);
        CreateWeaponPrefab(Define.AxeType.WizardLeftHand, "Weapon_WizardLeftHand.prefab", MODEL_HAND, 0.24f, mats["WizardLeft"], mats["WizardLeft"], mats["WizardLeft"], true, false);
        CreateLightningWeaponPrefab(mats);
    }

    static void CreateLightningWeaponPrefab(Dictionary<string, Material> mats)
    {
        string foundModelPath = File.Exists(MODEL_LIGHTNING)
            ? MODEL_LIGHTNING
            : FindModelAssetByKeywords("thunder", "lightning");
        if (!string.IsNullOrEmpty(foundModelPath))
        {
            CreateWeaponPrefab(Define.AxeType.Lightning, "Weapon_Lightning.prefab", foundModelPath, 0.36f, mats["Lightning"], mats["Lightning"], null, false, false);
            return;
        }

        string path = $"{PREFAB_AXE_DIR}/Weapon_Lightning.prefab";
        GameObject root = new GameObject("Weapon_Lightning");

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 0.8f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        root.AddComponent(AxeFactory.GetComponentType(Define.AxeType.Lightning));

        GameObject seg1 = CreateVisualPart("BoltUpper", PrimitiveType.Cube, root.transform,
            new Vector3(0.025f, 0.11f, 0f), Quaternion.Euler(0f, 0f, -24f), new Vector3(0.045f, 0.17f, 0.03f), mats["Lightning"]);
        GameObject seg2 = CreateVisualPart("BoltMid", PrimitiveType.Cube, root.transform,
            new Vector3(-0.01f, 0.0f, 0f), Quaternion.Euler(0f, 0f, 38f), new Vector3(0.045f, 0.14f, 0.03f), mats["Lightning"]);
        GameObject seg3 = CreateVisualPart("BoltLower", PrimitiveType.Cube, root.transform,
            new Vector3(-0.025f, -0.11f, 0f), Quaternion.Euler(0f, 0f, -26f), new Vector3(0.040f, 0.17f, 0.03f), mats["Lightning"]);

        foreach (Collider c in new[] { seg1.GetComponent<Collider>(), seg2.GetComponent<Collider>(), seg3.GetComponent<Collider>() })
        {
            if (c != null)
                Object.DestroyImmediate(c);
        }

        AddRootBoxColliderFromRenderers(root);
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    static string FindModelAssetByKeywords(params string[] keywords)
    {
        if (!Directory.Exists(MODELS_DIR) || keywords == null || keywords.Length == 0)
            return null;

        string[] files = Directory.GetFiles(MODELS_DIR, "*.*", SearchOption.TopDirectoryOnly);
        for (int i = 0; i < files.Length; i++)
        {
            string ext = Path.GetExtension(files[i]).ToLowerInvariant();
            if (ext != ".glb" && ext != ".fbx" && ext != ".gltf")
                continue;

            string fileName = Path.GetFileName(files[i]).ToLowerInvariant();
            for (int k = 0; k < keywords.Length; k++)
            {
                if (fileName.Contains(keywords[k].ToLowerInvariant()))
                    return files[i].Replace('\\', '/');
            }
        }
        return null;
    }

    static void CreateWeaponPrefab(
        Define.AxeType axeType,
        string prefabFileName,
        string modelPath,
        float targetMaxDimension,
        Material fallbackHandleMat,
        Material fallbackHeadMat,
        Material overrideMaterial,
        bool mirrorX,
        bool attachMagnet,
        Quaternion modelRotationOffset = default)
    {
        string path = $"{PREFAB_AXE_DIR}/{prefabFileName}";
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabFileName));

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1.0f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        bool isSiamese = axeType == Define.AxeType.Siamese;
        AxeBase axe = (AxeBase)root.AddComponent(AxeFactory.GetComponentType(axeType));
        Transform bladeA = null;
        Transform bladeB = null;

        GameObject modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);

        if (isSiamese && modelAsset != null)
        {
            BuildSiameseYShapeModel(root, modelAsset, targetMaxDimension, out bladeA, out bladeB);
            AddRootBoxColliderFromRenderers(root);
        }
        else if (modelAsset != null)
        {
            GameObject visual = InstantiateNormalizedModel("Model", modelAsset, root.transform, targetMaxDimension, overrideMaterial, mirrorX, modelRotationOffset);

            if (attachMagnet)
            {
                GameObject magnetAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_MAGNET);
                if (magnetAsset != null)
                {
                    GameObject magnetVisual = InstantiateNormalizedModel("MagnetAttachment", magnetAsset, visual.transform, 0.14f, null, false);
                    magnetVisual.transform.localPosition = new Vector3(0f, 0.12f, 0.02f);
                }
                else
                {
                    CreateVisualPart("MagnetAttachment", PrimitiveType.Cube, root.transform,
                        new Vector3(0f, 0.13f, 0.09f), Quaternion.identity, new Vector3(0.06f, 0.06f, 0.06f), fallbackHeadMat);
                }
            }

            AddRootBoxColliderFromRenderers(root);
        }
        else
        {
            // Primitive fallback if model asset not available
            CreateVisualPart("Handle", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(0.038f, 0.22f, 0.038f), fallbackHandleMat);

            if (isSiamese)
            {
                GameObject bladeObjA = CreateVisualPart("BladeA", PrimitiveType.Cube, root.transform,
                    new Vector3(-0.07f, 0.16f, 0.07f), Quaternion.Euler(0f, -15f, 18f), new Vector3(0.03f, 0.14f, 0.13f), fallbackHeadMat);
                GameObject bladeObjB = CreateVisualPart("BladeB", PrimitiveType.Cube, root.transform,
                    new Vector3(0.07f, 0.16f, 0.07f), Quaternion.Euler(0f, 15f, -18f), new Vector3(0.03f, 0.14f, 0.13f), fallbackHeadMat);
                bladeA = CreateBladePoint("SiameseBladePointA", bladeObjA.transform, new Vector3(0f, 0f, 0.45f));
                bladeB = CreateBladePoint("SiameseBladePointB", bladeObjB.transform, new Vector3(0f, 0f, 0.45f));
            }
            else
            {
                CreateVisualPart("Blade", PrimitiveType.Cube, root.transform,
                    new Vector3(0f, 0.13f, 0.07f), Quaternion.identity, new Vector3(0.032f, 0.15f, 0.14f), fallbackHeadMat);
            }
        }

        if (axe is SiameseAxe)
        {
            SerializedObject so = new SerializedObject(axe);
            so.FindProperty("_siameseBladePointA").objectReferenceValue = bladeA;
            so.FindProperty("_siameseBladePointB").objectReferenceValue = bladeB;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
    }

    static Transform CreateBladePoint(string name, Transform parent, Vector3 localPos)
    {
        GameObject pt = new GameObject(name);
        pt.transform.SetParent(parent, false);
        pt.transform.localPosition = localPos;
        return pt.transform;
    }

    static void BuildSiameseYShapeModel(
        GameObject root,
        GameObject modelAsset,
        float targetMaxDimension,
        out Transform bladeA,
        out Transform bladeB)
    {
        Transform axeNode = modelAsset.transform.Find("Axe_small");
        Transform handleSrc = axeNode != null ? axeNode.Find("Handle") : null;
        Transform bladeSrc = axeNode != null ? axeNode.Find("Blade") : null;
        Mesh handleMesh = handleSrc != null ? handleSrc.GetComponent<MeshFilter>()?.sharedMesh : null;
        Material[] handleMats = handleSrc != null ? handleSrc.GetComponent<MeshRenderer>()?.sharedMaterials : null;
        Mesh bladeMesh = bladeSrc != null ? bladeSrc.GetComponent<MeshFilter>()?.sharedMesh : null;
        Material[] bladeMats = bladeSrc != null ? bladeSrc.GetComponent<MeshRenderer>()?.sharedMaterials : null;

        if (axeNode == null || handleMesh == null || bladeMesh == null)
        {
            InstantiateNormalizedModel("Model", modelAsset, root.transform, targetMaxDimension, null, false);
            bladeA = CreateBladePoint("SiameseBladePointA", root.transform, new Vector3(-0.064f, 0.114f, 0.055f));
            bladeB = CreateBladePoint("SiameseBladePointB", root.transform, new Vector3(0.064f, 0.114f, 0.055f));
            return;
        }

        const float normScale = 0.27945352f;
        Quaternion forwardBaseRot = Quaternion.Euler(0f, 90f, 0f) * axeNode.localRotation;
        Vector3 partScale = axeNode.localScale * normScale;

        float pivotY = 0.50f * normScale;
        float yOff = -0.01f * normScale;
        float xSep = 0.020f * normScale;
        const float yawDeg = 28f;
        const float rollDeg = 12f;

        GameObject model = new GameObject("Model");
        model.transform.SetParent(root.transform, false);

        GameObject handleGo = CreateMeshNode("Handle", model.transform, Vector3.zero, forwardBaseRot, partScale, handleMesh, handleMats);

        GameObject leftPivot = new GameObject("Blade_Left_Pivot");
        leftPivot.transform.SetParent(model.transform, false);
        leftPivot.transform.localPosition = new Vector3(-xSep, pivotY + yOff, 0f);
        leftPivot.transform.localRotation = Quaternion.Euler(0f, -yawDeg, rollDeg);
        GameObject leftBladeGo = CreateMeshNode("Blade_Left", leftPivot.transform, new Vector3(0f, -pivotY, 0f), forwardBaseRot, partScale, bladeMesh, bladeMats);

        GameObject rightPivot = new GameObject("Blade_Right_Pivot");
        rightPivot.transform.SetParent(model.transform, false);
        rightPivot.transform.localPosition = new Vector3(xSep, pivotY + yOff, 0f);
        rightPivot.transform.localRotation = Quaternion.Euler(0f, yawDeg, -rollDeg);
        GameObject rightBladeGo = CreateMeshNode("Blade_Right", rightPivot.transform, new Vector3(0f, -pivotY, 0f), forwardBaseRot, partScale, bladeMesh, bladeMats);

        MeshFilter[] meshFilters =
        {
            handleGo.GetComponent<MeshFilter>(),
            leftBladeGo.GetComponent<MeshFilter>(),
            rightBladeGo.GetComponent<MeshFilter>()
        };
        Bounds combined = ComputeLocalBounds(root.transform, meshFilters);
        model.transform.localPosition = -combined.center;

        bladeA = CreateBladePoint("SiameseBladePointA", root.transform, ComputeSubmeshCenterInRoot(root.transform, meshFilters[1], 2));
        bladeB = CreateBladePoint("SiameseBladePointB", root.transform, ComputeSubmeshCenterInRoot(root.transform, meshFilters[2], 2));
    }

    static GameObject CreateMeshNode(string name, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Mesh mesh, Material[] mats)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        return go;
    }

    static Bounds ComputeLocalBounds(Transform rootT, MeshFilter[] meshFilters)
    {
        Bounds combined = default;
        bool initialized = false;
        for (int m = 0; m < meshFilters.Length; m++)
        {
            MeshFilter mf = meshFilters[m];
            Vector3[] verts = mf.sharedMesh.vertices;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 p = rootT.InverseTransformPoint(mf.transform.TransformPoint(verts[i]));
                if (!initialized)
                {
                    combined = new Bounds(p, Vector3.zero);
                    initialized = true;
                }
                else
                {
                    combined.Encapsulate(p);
                }
            }
        }
        return combined;
    }

    static Vector3 ComputeSubmeshCenterInRoot(Transform rootT, MeshFilter mf, int submeshIndex)
    {
        Mesh mesh = mf.sharedMesh;
        if (mesh == null || submeshIndex < 0 || submeshIndex >= mesh.subMeshCount)
            return Vector3.zero;

        Vector3[] verts = mesh.vertices;
        int[] tris = mesh.GetTriangles(submeshIndex);
        HashSet<int> unique = new HashSet<int>(tris);
        Vector3 sum = Vector3.zero;
        foreach (int vi in unique)
            sum += rootT.InverseTransformPoint(mf.transform.TransformPoint(verts[vi]));

        return unique.Count > 0 ? sum / unique.Count : Vector3.zero;
    }

    static GameObject InstantiateNormalizedModel(
        string childName,
        GameObject modelAsset,
        Transform parent,
        float targetMaxDimension,
        Material overrideMat,
        bool mirrorX,
        Quaternion modelRotationOffset = default)
    {
        GameObject holder = new GameObject(childName);
        holder.transform.SetParent(parent, false);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        if (instance == null)
            instance = Object.Instantiate(modelAsset);

        instance.name = "MeshRoot";
        instance.transform.SetParent(holder.transform, false);

        bool hasCustomRot = modelRotationOffset.x != 0f || modelRotationOffset.y != 0f ||
                            modelRotationOffset.z != 0f || modelRotationOffset.w != 0f;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = hasCustomRot ? modelRotationOffset : Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        // Remove any colliders inside imported GLB so root BoxCollider provides clean unified physics
        Collider[] childCols = instance.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < childCols.Length; i++)
            Object.DestroyImmediate(childCols[i]);

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length > 0)
        {
            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                combined.Encapsulate(renderers[i].bounds);

            float maxDim = Mathf.Max(combined.size.x, Mathf.Max(combined.size.y, combined.size.z));
            float scale = maxDim > 0.0001f ? targetMaxDimension / maxDim : 1f;

            instance.transform.localScale = new Vector3(mirrorX ? -scale : scale, scale, scale);

            Bounds scaledBounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                scaledBounds.Encapsulate(renderers[i].bounds);
            instance.transform.localPosition = -holder.transform.InverseTransformPoint(scaledBounds.center);

            if (overrideMat != null)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = new Material[renderers[i].sharedMaterials.Length];
                    for (int m = 0; m < mats.Length; m++)
                        mats[m] = overrideMat;
                    renderers[i].sharedMaterials = mats;
                }
            }
        }

        return holder;
    }

    static void AddRootBoxColliderFromRenderers(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        BoxCollider col = root.AddComponent<BoxCollider>();
        if (renderers.Length == 0)
        {
            col.size = new Vector3(0.18f, 0.40f, 0.18f);
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        col.center = root.transform.InverseTransformPoint(bounds.center);
        Vector3 size = bounds.size;
        col.size = new Vector3(Mathf.Max(0.06f, size.x), Mathf.Max(0.06f, size.y), Mathf.Max(0.06f, size.z));
    }

    static GameObject CreateVisualPart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 localScale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null && mat != null)
            rend.sharedMaterial = mat;

        return go;
    }

    static GameObject LoadArcheryTargetSourceAsset()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GLOWING_TARGET_PREFAB);
        if (prefab != null)
            return prefab;

        return AssetDatabase.LoadAssetAtPath<GameObject>(USER_ARCHERY_TARGET_FBX);
    }

    static void ApplyArcheryTargetMaterialsIfNeeded(GameObject archeryInstance)
    {
        if (archeryInstance == null)
            return;

        Material plankMat = AssetDatabase.LoadAssetAtPath<Material>($"{GLOWING_TARGET_MAT_DIR}/Plank.mat");
        Material fabricMat = AssetDatabase.LoadAssetAtPath<Material>($"{GLOWING_TARGET_MAT_DIR}/Fabric.mat");
        Material targetMat = AssetDatabase.LoadAssetAtPath<Material>($"{GLOWING_TARGET_MAT_DIR}/Target.mat");

        Transform standTf = archeryInstance.transform.Find("Stand");
        if (standTf != null && plankMat != null)
        {
            Renderer r = standTf.GetComponent<Renderer>();
            if (r != null)
                r.sharedMaterial = plankMat;
        }

        Transform targetTf = archeryInstance.transform.Find("Target");
        if (targetTf != null && fabricMat != null && targetMat != null)
        {
            Renderer r = targetTf.GetComponent<Renderer>();
            if (r != null)
                r.sharedMaterials = new[] { fabricMat, targetMat };
        }
    }

    static GameObject CreateBaseTargetRoot<TTarget>(string rootName, Dictionary<string, Material> mats, bool includeStand) where TTarget : TargetBase
    {
        GameObject root = new GameObject(rootName);
        TTarget target = root.AddComponent<TTarget>();

        GameObject center = new GameObject("TargetCenter");
        center.transform.SetParent(root.transform, false);

        GameObject archeryAsset = LoadArcheryTargetSourceAsset();
        Transform scalableVisual = null;

        if (archeryAsset != null)
        {
            const float modelScale = 1.10f;
            float baseOffsetY = includeStand ? 0.0074f * modelScale : 0.22f;

            GameObject modelGo = (GameObject)PrefabUtility.InstantiatePrefab(archeryAsset);
            if (modelGo == null)
                modelGo = Object.Instantiate(archeryAsset);

            modelGo.name = "ArcheryTargetModel";
            modelGo.transform.SetParent(root.transform, false);
            ApplyArcheryTargetMaterialsIfNeeded(modelGo);

            Collider[] childCols = modelGo.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < childCols.Length; i++)
                Object.DestroyImmediate(childCols[i]);

            if (!includeStand)
            {
                Transform standTf = modelGo.transform.Find("Stand");
                if (standTf != null)
                    Object.DestroyImmediate(standTf.gameObject);
            }

            // Rotate 180 deg around Y so the painted bullseye faces -Z (toward the player at z = 0)
            // and center the mesh's +0.0706 X offset so bullseye center sits at local X = 0.
            modelGo.transform.localScale = Vector3.one * modelScale;
            modelGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            modelGo.transform.localPosition = new Vector3(0.0706f * modelScale, baseOffsetY, 0f);

            scalableVisual = modelGo.transform.Find("Target");

            // Align TargetCenter to the exact UV(0.5, 0.5) bullseye surface point and 20 deg face tilt.
            center.transform.localPosition = new Vector3(
                0f,
                baseOffsetY + 1.0517f * modelScale,
                -0.0987f * modelScale);
            center.transform.localRotation = Quaternion.Euler(20f, 0f, 0f);
        }
        else
        {
            float fallbackHeight = includeStand ? 1.20f : 1.30f;
            center.transform.localPosition = new Vector3(0f, fallbackHeight, 0f);
            if (includeStand)
            {
                GameObject stand = CreateVisualPart("StandPole", PrimitiveType.Cylinder, root.transform,
                    new Vector3(0f, 0.60f, 0.14f), Quaternion.identity, new Vector3(0.10f, 0.60f, 0.10f), mats["Wood"]);
                Collider standCol = stand.GetComponent<Collider>();
                if (standCol != null) Object.DestroyImmediate(standCol);
            }
        }

        BoxCollider hitCollider = center.AddComponent<BoxCollider>();
        hitCollider.size = new Vector3(1.20f, 1.20f, 0.16f);
        hitCollider.center = new Vector3(0f, 0f, 0.07f);

        SerializedObject so = new SerializedObject(target);
        so.FindProperty("_targetCenter").objectReferenceValue = center.transform;
        so.FindProperty("_hitSurfaceCollider").objectReferenceValue = hitCollider;
        so.FindProperty("_scalableTargetVisual").objectReferenceValue = scalableVisual;
        so.FindProperty("_defaultOuterRadius").floatValue = 0.60f;
        SerializedProperty ringsProp = so.FindProperty("_zoneVisualRings");
        ringsProp.arraySize = 0;

        if (typeof(TTarget) == typeof(TiltedBossTarget))
        {
            GameObject pivotGo = new GameObject("TiltPivot");
            pivotGo.transform.SetParent(root.transform, false);
            pivotGo.transform.localPosition = center.transform.localPosition;
            pivotGo.transform.localRotation = Quaternion.identity;

            center.transform.SetParent(pivotGo.transform, true);
            Transform archeryTf = root.transform.Find("ArcheryTargetModel");
            if (archeryTf != null)
                archeryTf.SetParent(pivotGo.transform, true);

            so.FindProperty("_tiltPivot").objectReferenceValue = pivotGo.transform;
        }
        else if (typeof(TTarget) == typeof(MirrorBossTarget))
        {
            GameObject disc = CreateVisualPart("MirrorSurfaceDisc", PrimitiveType.Cylinder, center.transform,
                new Vector3(0f, 0f, -0.008f), Quaternion.Euler(90f, 0f, 0f), new Vector3(1.20f, 0.004f, 1.20f), mats["Mirror"]);
            Collider discCol = disc.GetComponent<Collider>();
            if (discCol != null) Object.DestroyImmediate(discCol);
            disc.SetActive(false);

            so.FindProperty("_mirrorSurfaceObject").objectReferenceValue = disc;
            so.FindProperty("_mirrorSurfaceRenderer").objectReferenceValue = disc.GetComponent<Renderer>();
            so.FindProperty("_mirrorMaterial").objectReferenceValue = mats["Mirror"];
            so.FindProperty("_telegraphMaterial").objectReferenceValue = mats["MirrorTelegraph"];
            so.FindProperty("_warningRedMaterial").objectReferenceValue = mats["MirrorWarning"];
        }

        so.ApplyModifiedPropertiesWithoutUndo();
        return root;
    }

    static void CreateTargetPrefabs(Dictionary<string, Material> mats)
    {
        // Target_Normal.prefab
        string targetPath = $"{PREFAB_TARGET_DIR}/Target_Normal.prefab";
        GameObject root = CreateBaseTargetRoot<TargetBase>("Target_Normal", mats, includeStand: true);
        PrefabUtility.SaveAsPrefabAsset(root, targetPath);
        Object.DestroyImmediate(root);

        // Target_Boss_Mirror.prefab
        string mirrorPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Mirror.prefab";
        GameObject mirrorRoot = CreateBaseTargetRoot<MirrorBossTarget>("Target_Boss_Mirror", mats, includeStand: true);
        PrefabUtility.SaveAsPrefabAsset(mirrorRoot, mirrorPath);
        Object.DestroyImmediate(mirrorRoot);

        // Target_Boss_Crab.prefab
        string crabTargetPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Crab.prefab";
        GameObject crabRoot = CreateBaseTargetRoot<CrabBossTarget>("Target_Boss_Crab", mats, includeStand: false);
        Rigidbody crabRb = crabRoot.AddComponent<Rigidbody>();
        crabRb.isKinematic = true;
        crabRb.useGravity = false;
        GameObject crabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_CRAB);
        if (crabAsset != null)
        {
            GameObject crabModel = InstantiateNormalizedModel("CrabModel", crabAsset, crabRoot.transform, 1.55f, null, false);
            crabModel.transform.localPosition = new Vector3(0f, 0.42f, 0.14f);
        }
        else
        {
            GameObject fallbackBody = CreateVisualPart("CrabFallbackBody", PrimitiveType.Sphere, crabRoot.transform,
                new Vector3(0f, 0.42f, 0.14f), Quaternion.identity, new Vector3(1.1f, 0.45f, 0.6f), mats["Magnet"]);
            Collider bodyCol = fallbackBody.GetComponent<Collider>();
            if (bodyCol != null) Object.DestroyImmediate(bodyCol);
        }
        PrefabUtility.SaveAsPrefabAsset(crabRoot, crabTargetPath);
        Object.DestroyImmediate(crabRoot);

        // Target_Boss_Tilted.prefab
        string tiltedPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Tilted.prefab";
        GameObject tiltedRoot = CreateBaseTargetRoot<TiltedBossTarget>("Target_Boss_Tilted", mats, includeStand: false);
        PrefabUtility.SaveAsPrefabAsset(tiltedRoot, tiltedPath);
        Object.DestroyImmediate(tiltedRoot);

        // Target_Boss_Blackout.prefab
        string blackoutPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Blackout.prefab";
        GameObject blackoutRoot = CreateBaseTargetRoot<BlackoutBossTarget>("Target_Boss_Blackout", mats, includeStand: true);
        PrefabUtility.SaveAsPrefabAsset(blackoutRoot, blackoutPath);
        Object.DestroyImmediate(blackoutRoot);

        // Target_Boss_Twin.prefab
        string twinPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Twin.prefab";
        GameObject twinRoot = CreateBaseTargetRoot<TwinBossTarget>("Target_Boss_Twin", mats, includeStand: true);
        PrefabUtility.SaveAsPrefabAsset(twinRoot, twinPath);
        Object.DestroyImmediate(twinRoot);

        // Target_Sticker_Golden.prefab (+70 Green Sticker)
        string stickerPath = $"{PREFAB_TARGET_DIR}/Target_Sticker_Golden.prefab";
        GameObject stickerRoot = new GameObject("Target_Sticker_Golden");
        TargetSticker sticker = stickerRoot.AddComponent<TargetSticker>();
        sticker.Setup(Define.StickerType.GoldenBonus, Define.TargetZone.Zone1);

        SphereCollider triggerCol = stickerRoot.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 0.055f;

        GameObject badge = CreateVisualPart("Badge", PrimitiveType.Cylinder, stickerRoot.transform,
            Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.08f, 0.006f, 0.08f), mats["GoldenSticker"]);
        Collider badgeCol = badge.GetComponent<Collider>();
        if (badgeCol != null) Object.DestroyImmediate(badgeCol);

        PrefabUtility.SaveAsPrefabAsset(stickerRoot, stickerPath);
        Object.DestroyImmediate(stickerRoot);

        // Target_Sticker_Trap.prefab (-70 Purple Trap Sticker)
        string trapStickerPath = $"{PREFAB_TARGET_DIR}/Target_Sticker_Trap.prefab";
        GameObject trapRoot = new GameObject("Target_Sticker_Trap");
        TargetSticker trapSticker = trapRoot.AddComponent<TargetSticker>();
        trapSticker.Setup(Define.StickerType.Trap, Define.TargetZone.Zone1);

        SphereCollider trapCol = trapRoot.AddComponent<SphereCollider>();
        trapCol.isTrigger = true;
        trapCol.radius = 0.055f;

        GameObject trapBadge = CreateVisualPart("Badge", PrimitiveType.Cylinder, trapRoot.transform,
            Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.08f, 0.006f, 0.08f), mats["TrapSticker"]);
        Collider trapBadgeCol = trapBadge.GetComponent<Collider>();
        if (trapBadgeCol != null) Object.DestroyImmediate(trapBadgeCol);

        PrefabUtility.SaveAsPrefabAsset(trapRoot, trapStickerPath);
        Object.DestroyImmediate(trapRoot);

        // Obstacle_Goose.prefab
        CreateGooseObstaclePrefab(mats);
    }

    static void CreateGooseObstaclePrefab(Dictionary<string, Material> mats)
    {
        string goosePath = $"{PREFAB_TARGET_DIR}/Obstacle_Goose.prefab";
        GameObject gooseRoot = new GameObject("Obstacle_Goose");
        Rigidbody gooseRb = gooseRoot.AddComponent<Rigidbody>();
        gooseRb.isKinematic = true;
        gooseRb.useGravity = false;
        gooseRoot.AddComponent<GooseObstacle>();
        GameObject gullAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_GULL);
        if (gullAsset != null)
        {
            InstantiateNormalizedModel("GullModel", gullAsset, gooseRoot.transform, 0.65f, null, false, Quaternion.Euler(0f, 90f, 0f));
        }
        else
        {
            GameObject fallbackGull = CreateVisualPart("GullFallbackBody", PrimitiveType.Sphere, gooseRoot.transform,
                Vector3.zero, Quaternion.identity, new Vector3(0.55f, 0.25f, 0.45f), mats["Zone5"]);
            Collider gullCol = fallbackGull.GetComponent<Collider>();
            if (gullCol != null) Object.DestroyImmediate(gullCol);
        }
        AddRootBoxColliderFromRenderers(gooseRoot);
        PrefabUtility.SaveAsPrefabAsset(gooseRoot, goosePath);
        Object.DestroyImmediate(gooseRoot);
    }

    static void CreateEnvironmentPrefabs()
    {
        GameObject root = new GameObject("Env_LobbyDiorama");

        // Grass ground tiles around standing zone
        for (int gx = -1; gx <= 1; gx++)
        {
            for (int gz = -1; gz <= 2; gz++)
            {
                PlaceEnvAsset(root.transform,
                    $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_terrain_grass_01.prefab",
                    new Vector3(gx * 18f, 0f, gz * 18f),
                    0f,
                    1.5f,
                    alignTopToZero: true);
            }
        }

        // Wooden walkway leading forward from player spawn
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_wood_path_01a.prefab", new Vector3(0f, 0f, -0.5f), 0f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_wood_path_01b.prefab", new Vector3(0f, 0f, 3.8f), 0f, 1.2f);

        // Decorative archery targets flanking the view lane (UI sits at center z=2.9)
        PlaceEnvAsset(root.transform, GLOWING_TARGET_PREFAB, new Vector3(-3.8f, 0f, 5.6f), 25f, 1.15f);
        PlaceEnvAsset(root.transform, GLOWING_TARGET_PREFAB, new Vector3(3.8f, 0f, 5.6f), -25f, 1.15f);

        // Medieval buildings & sheds
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Buildings/Bld_closed/rpgpp_lt_building_01.prefab", new Vector3(-9.5f, 0f, 11.5f), 38f, 1.25f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_shed_wood_01.prefab", new Vector3(8.5f, 0f, 10.0f), -32f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_awning_standing_01a.prefab", new Vector3(-6.2f, 0f, 4.5f), 55f, 1.1f);

        // Wooden fences, barrels, crates, and axe weapon table on sides
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab", new Vector3(-5.0f, 0f, 7.2f), 15f, 1.15f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_fence_wood_01b.prefab", new Vector3(5.0f, 0f, 7.2f), -15f, 1.15f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_barrel_01.prefab", new Vector3(-4.6f, 0f, 3.2f), 10f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_crate_01.prefab", new Vector3(-5.2f, 0f, 2.3f), 30f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_barrel_02.prefab", new Vector3(4.6f, 0f, 3.0f), -20f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Wood/rpgpp_lt_log_wood_01.prefab", new Vector3(5.3f, 0f, 4.1f), 40f, 1.1f);

        GameObject table = PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Tables/rpgpp_lt_table_01.prefab", new Vector3(4.4f, 0f, 1.8f), -35f, 1.1f);
        GameObject axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_AXE_SMALL);
        if (table != null && axeAsset != null)
        {
            GameObject tableAxe = InstantiateNormalizedModel("LobbyDisplayAxe", axeAsset, root.transform, 0.48f, null, false);
            Renderer tableRend = table.GetComponentInChildren<Renderer>();
            float tableTopY = tableRend != null ? tableRend.bounds.max.y : 0.85f;
            tableAxe.transform.position = new Vector3(4.4f, tableTopY + 0.04f, 1.8f);
            tableAxe.transform.rotation = Quaternion.Euler(82f, -20f, 15f);
        }

        // Surrounding trees, hills, rocks, mountain & sky clouds
        Vector3[] treeSpots =
        {
            new Vector3(-11f, 0f, 3f), new Vector3(-13f, 0f, 16f), new Vector3(-6f, 0f, 16f),
            new Vector3(0f, 0f, 19f), new Vector3(7f, 0f, 16f), new Vector3(13f, 0f, 14f),
            new Vector3(11f, 0f, 3f), new Vector3(-10f, 0f, -6f), new Vector3(10f, 0f, -6f),
        };
        string[] treePrefabs =
        {
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_01.prefab",
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab",
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab",
        };
        for (int i = 0; i < treeSpots.Length; i++)
            PlaceEnvAsset(root.transform, treePrefabs[i % treePrefabs.Length], treeSpots[i], i * 47f, 1.2f + (i % 3) * 0.15f);

        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Rocks/rpgpp_lt_rock_01.prefab", new Vector3(-7.5f, 0f, 6.5f), 20f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Rocks/rpgpp_lt_rock_02.prefab", new Vector3(7.4f, 0f, 6.8f), -45f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_hill_small_01.prefab", new Vector3(-18f, 0f, 22f), 15f, 1.6f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_hill_small_02.prefab", new Vector3(18f, 0f, 22f), -20f, 1.6f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_mountain_01.prefab", new Vector3(0f, 0f, 38f), 0f, 2.2f);

        PlaceEnvAssetAtWorldPos(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Sky/rpgpp_lt_cloud_01.prefab", new Vector3(-10f, 14f, 24f), 10f, 1.6f);
        PlaceEnvAssetAtWorldPos(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Sky/rpgpp_lt_cloud_02.prefab", new Vector3(12f, 16f, 28f), -15f, 1.8f);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_ENV_DIR}/Env_LobbyDiorama.prefab");
        Object.DestroyImmediate(root);

        CreateGameEnvironmentPrefab();
    }

    static void CreateGameEnvironmentPrefab()
    {
        GameObject root = new GameObject("Env_GameDiorama");

        // Grass ground tiles covering player standing zone (0,0,0), target zone (0,0,4), and village backdrop
        for (int gx = -1; gx <= 1; gx++)
        {
            for (int gz = -1; gz <= 3; gz++)
            {
                PlaceEnvAsset(root.transform,
                    $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_terrain_grass_01.prefab",
                    new Vector3(gx * 18f, 0f, gz * 18f),
                    0f,
                    1.5f,
                    alignTopToZero: true);
            }
        }

        // Offset (+0.5, 0, +9.0) places the medieval village backdrop behind TargetSpawnPoint (0, 0, 4.0)
        // matching the exact composition in the reference screenshot.
        Vector3 backdropOffset = new Vector3(0.5f, 0f, 9.0f);

        // Wooden planks behind-right of the target
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_wood_path_01a.prefab", new Vector3(0f, 0f, -0.5f) + backdropOffset, 0f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_wood_path_01b.prefab", new Vector3(0f, 0f, 3.8f) + backdropOffset, 0f, 1.2f);

        // Background decorative target behind the right table
        PlaceEnvAsset(root.transform, GLOWING_TARGET_PREFAB, new Vector3(3.8f, 0f, 5.6f) + backdropOffset, -25f, 1.15f);

        // Medieval cabin (left-back), blue awning, and wooden shed (right-back)
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Buildings/Bld_closed/rpgpp_lt_building_01.prefab", new Vector3(-9.5f, 0f, 11.5f) + backdropOffset, 38f, 1.25f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_shed_wood_01.prefab", new Vector3(8.5f, 0f, 10.0f) + backdropOffset, -32f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_awning_standing_01a.prefab", new Vector3(-6.2f, 0f, 4.5f) + backdropOffset, 55f, 1.1f);

        // Fences, barrels, crates, logs, and weapon table
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_fence_wood_01a.prefab", new Vector3(-5.0f, 0f, 7.2f) + backdropOffset, 15f, 1.15f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_fence_wood_01b.prefab", new Vector3(5.0f, 0f, 7.2f) + backdropOffset, -15f, 1.15f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_barrel_01.prefab", new Vector3(-4.6f, 0f, 3.2f) + backdropOffset, 10f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_crate_01.prefab", new Vector3(-5.2f, 0f, 2.3f) + backdropOffset, 30f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_barrel_02.prefab", new Vector3(4.6f, 0f, 3.0f) + backdropOffset, -20f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Wood/rpgpp_lt_log_wood_01.prefab", new Vector3(5.3f, 0f, 4.1f) + backdropOffset, 40f, 1.1f);

        // Near-player interactive station props matching the PlayZone mockup:
        // Left: open slatted storage crate ("보관함"), Right: wooden axe rack ("거치대")
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Containers/rpgpp_lt_crate_01.prefab", new Vector3(-1.45f, 0f, 0.12f), 14f, 1.18f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Exterior/Wood_path/rpgpp_lt_fence_wood_01b.prefab", AxeRackInteractable.DefaultFencePosition, AxeRackInteractable.DefaultFenceEuler.y, AxeRackInteractable.DefaultFenceScale);

        GameObject axeAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_AXE_SMALL);

        Vector3 tablePos = new Vector3(4.4f, 0f, 1.8f) + backdropOffset;
        GameObject table = PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Props/Tables/rpgpp_lt_table_01.prefab", tablePos, -35f, 1.1f);
        if (table != null && axeAsset != null)
        {
            GameObject tableAxe = InstantiateNormalizedModel("GameDisplayAxe", axeAsset, root.transform, 0.48f, null, false);
            Renderer tableRend = table.GetComponentInChildren<Renderer>();
            float tableTopY = tableRend != null ? tableRend.bounds.max.y : 0.85f;
            tableAxe.transform.position = new Vector3(tablePos.x, tableTopY + 0.04f, tablePos.z);
            tableAxe.transform.rotation = Quaternion.Euler(82f, -20f, 15f);
        }

        // Left pine tree & right multi-branched tree framing the target lane, plus surrounding forest
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab", new Vector3(-7.2f, 0f, 6.2f), 329f, 1.35f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab", new Vector3(7.6f, 0f, 6.2f), 16f, 1.50f);

        Vector3[] backTreeSpots =
        {
            new Vector3(-11f, 0f, 3f) + backdropOffset,
            new Vector3(-13f, 0f, 16f) + backdropOffset,
            new Vector3(-6f, 0f, 16f) + backdropOffset,
            new Vector3(0f, 0f, 19f) + backdropOffset,
            new Vector3(7f, 0f, 16f) + backdropOffset,
            new Vector3(13f, 0f, 14f) + backdropOffset,
            new Vector3(11f, 0f, 3f) + backdropOffset,
            new Vector3(-10f, 0f, -6f),
            new Vector3(10f, 0f, -6f),
        };
        string[] treePrefabs =
        {
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_01.prefab",
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_pine_01.prefab",
            $"{RPGPP_PREFAB_DIR}/Nature/Vegetation/Trees/rpgpp_lt_tree_02.prefab",
        };
        for (int i = 0; i < backTreeSpots.Length; i++)
            PlaceEnvAsset(root.transform, treePrefabs[i % treePrefabs.Length], backTreeSpots[i], i * 47f, 1.2f + (i % 3) * 0.15f);

        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Rocks/rpgpp_lt_rock_01.prefab", new Vector3(-7.5f, 0f, 6.5f) + backdropOffset, 20f, 1.2f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Rocks/rpgpp_lt_rock_02.prefab", new Vector3(7.4f, 0f, 6.8f) + backdropOffset, -45f, 1.1f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_hill_small_01.prefab", new Vector3(-18f, 0f, 22f) + backdropOffset, 15f, 1.6f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_hill_small_02.prefab", new Vector3(18f, 0f, 22f) + backdropOffset, -20f, 1.6f);
        PlaceEnvAsset(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Terrain/rpgpp_lt_mountain_01.prefab", new Vector3(0f, 0f, 38f) + backdropOffset, 0f, 2.2f);

        PlaceEnvAssetAtWorldPos(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Sky/rpgpp_lt_cloud_01.prefab", new Vector3(-10f, 14f, 24f) + backdropOffset, 10f, 1.6f);
        PlaceEnvAssetAtWorldPos(root.transform, $"{RPGPP_PREFAB_DIR}/Nature/Sky/rpgpp_lt_cloud_02.prefab", new Vector3(12f, 16f, 28f) + backdropOffset, -15f, 1.8f);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_ENV_DIR}/Env_GameDiorama.prefab");
        Object.DestroyImmediate(root);
    }

    static GameObject PlaceEnvAsset(Transform parent, string assetPath, Vector3 xzPos, float rotY, float scale, bool alignTopToZero = false)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (asset == null)
            return null;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (go == null)
            go = Object.Instantiate(asset);

        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(xzPos.x, 0f, xzPos.z);
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            Object.DestroyImmediate(cols[i]);

        Renderer[] rends = go.GetComponentsInChildren<Renderer>(true);
        if (rends.Length > 0)
        {
            Bounds bounds = rends[0].bounds;
            for (int i = 1; i < rends.Length; i++)
                bounds.Encapsulate(rends[i].bounds);

            float deltaY = alignTopToZero ? -bounds.max.y : -bounds.min.y;
            go.transform.position += new Vector3(0f, deltaY, 0f);
        }

        return go;
    }

    static GameObject PlaceEnvAssetAtWorldPos(Transform parent, string assetPath, Vector3 worldPos, float rotY, float scale)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
        if (asset == null)
            return null;

        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
        if (go == null)
            go = Object.Instantiate(asset);

        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        go.transform.localScale = Vector3.one * scale;

        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            Object.DestroyImmediate(cols[i]);

        return go;
    }

    static void CreateUIPrefabs(TMP_FontAsset font, KenneyUISkin skin)
    {
        CreateGameHUDPrefab(font, skin);
        CreateRewardPopupPrefab(font, skin);
        CreateResultPopupPrefab(font, skin);
        CreateLobbySceneUIPrefab(font, skin);
        CreateLoadingSceneUIPrefab(font, skin);
    }

    static void CreateGameHUDPrefab(TMP_FontAsset font, KenneyUISkin skin)
    {
        GameObject root = new GameObject("UI_GameHUD");
        root.layer = 5;
        root.AddComponent<UI_GameHUD>();

        Vector3 eyeOrigin = new Vector3(0f, 1.55f, 0f);

        // 1. Front-top HUD Canvas (Stage, Timer, Score, Warning, HitFeedback)
        GameObject frontCanvas = CreateChildWorldCanvas("FrontStatusCanvas", root.transform,
            new Vector2(700f, 240f), 0.0021f, new Vector3(0f, 2.35f, 3.45f), Quaternion.Euler(6f, 0f, 0f));
        RectTransform topPanel = CreatePanel("TopPanel", frontCanvas.transform, Vector2.zero, new Vector2(680f, 224f),
            new Color(0.95f, 0.92f, 0.88f, 0.92f), skin.PanelDark);
        CreateTMPText("StageText", topPanel, font, "R1 일반 스테이지", 30, new Vector2(0f, 75f), new Vector2(640f, 45f), Color.white, FontStyles.Bold);
        CreateTMPText("TimerText", topPanel, font, "그랩 대기 (15.0s)", 28, new Vector2(0f, 32f), new Vector2(640f, 40f), new Color(0.85f, 0.95f, 1f));
        CreateTMPText("ScoreText", topPanel, font, "점수: 0 / 100", 30, new Vector2(0f, -12f), new Vector2(640f, 42f), new Color(1f, 0.92f, 0.45f), FontStyles.Bold);

        RectTransform barBg = CreatePanel("ScoreBarBg", topPanel, new Vector2(0f, -48f), new Vector2(560f, 22f),
            new Color(0.25f, 0.25f, 0.28f, 1f), skin.ProgressBg);
        GameObject fillGo = new GameObject("ScoreFillImage", typeof(RectTransform), typeof(Image));
        fillGo.layer = 5;
        fillGo.transform.SetParent(barBg, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(3f, 3f);
        fillRt.offsetMax = new Vector2(-3f, -3f);
        Image fillImg = fillGo.GetComponent<Image>();
        if (skin.ProgressGreen != null)
        {
            fillImg.sprite = skin.ProgressGreen;
            fillImg.color = Color.white;
        }
        else
        {
            fillImg.color = new Color(0.25f, 0.85f, 0.45f, 1f);
        }
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        CreateTMPText("WarningText", topPanel, font, "", 24, new Vector2(0f, -78f), new Vector2(640f, 32f), new Color(1f, 0.35f, 0.35f), FontStyles.Bold);
        CreateTMPText("HitFeedbackText", topPanel, font, "", 26, new Vector2(0f, -110f), new Vector2(640f, 36f), new Color(0.45f, 1f, 0.65f), FontStyles.Bold);

        // 2. Left Gaze Canvas hovering above the Storage Crate ("보관함")
        Vector3 leftPos = new Vector3(-1.42f, 1.18f, 0.22f);
        Quaternion leftRot = Quaternion.LookRotation(leftPos - eyeOrigin, Vector3.up);
        GameObject leftCanvas = CreateChildWorldCanvas("LeftStorageCanvas", root.transform,
            new Vector2(360f, 330f), 0.00145f, leftPos, leftRot);
        RectTransform storagePanel = CreatePanel("StoragePanel", leftCanvas.transform, Vector2.zero, new Vector2(340f, 310f),
            new Color(0.95f, 0.95f, 0.95f, 0.94f), skin.PanelSteel);
        CreateTMPText("StorageHeader", storagePanel, font, "보관함 (교체 대기)", 24, new Vector2(0f, 122f), new Vector2(310f, 34f), new Color(0.85f, 0.92f, 1f), FontStyles.Bold);
        CreateTMPText("StorageHintText", storagePanel, font, "기본 도끼 없을 때 보관 · PC 1~3", 14, new Vector2(0f, 90f), new Vector2(310f, 24f), new Color(0.85f, 0.88f, 0.94f));

        for (int i = 0; i < Define.MAX_STORAGE_COUNT; i++)
        {
            float yPos = 32f - i * 68f;
            CreateButtonWithLabel($"StorageBtn{i}", $"StorageText{i}", storagePanel, font,
                new Vector2(0f, yPos), new Vector2(300f, 60f), $"보관함 {i + 1}\n(비어있음)", 17,
                Color.white, skin.RectBlue != null ? skin.RectBlue : skin.ButtonGrey);
        }

        // 3. Right Gaze Canvas hovering above the Axe Rack ("거치대") with Reorder Controls
        Vector3 rightPos = new Vector3(1.40f, 1.50f, 0.36f);
        Quaternion rightRot = Quaternion.LookRotation(rightPos - eyeOrigin, Vector3.up);
        GameObject rightCanvas = CreateChildWorldCanvas("RightAxeRackCanvas", root.transform,
            new Vector2(456f, 460f), 0.00150f, rightPos, rightRot);
        RectTransform axeRackPanel = CreatePanel("AxeSlotsPanel", rightCanvas.transform, Vector2.zero, new Vector2(436f, 440f),
            new Color(0.95f, 0.95f, 0.95f, 0.94f), skin.PanelSteel);
        CreateTMPText("AxeCountText", axeRackPanel, font, "도끼 거치대: 3 / 3", 25, new Vector2(0f, 190f), new Vector2(400f, 36f), Color.white, FontStyles.Bold);
        CreateTMPText("AxeOrderHintText", axeRackPanel, font, "1번 클릭: 도끼 집기 · 대기 클릭/▲▼: 순서 변경", 14, new Vector2(0f, 156f), new Vector2(400f, 26f), new Color(0.86f, 0.90f, 0.96f));
        TMP_Text slotsTxt = CreateTMPText("AxeSlotsText", axeRackPanel, font, "", 21, new Vector2(0f, -10f), new Vector2(370f, 80f), new Color(1f, 0.92f, 0.65f), FontStyles.Bold);
        slotsTxt.alignment = TextAlignmentOptions.Center;

        Sprite mainSprite = skin.RectBlue != null ? skin.RectBlue : skin.ButtonBrown;
        Sprite squareSprite = skin.SquareBlue != null ? skin.SquareBlue : skin.ButtonGrey;
        for (int row = 0; row < 6; row++)
        {
            float yPos = 112f - row * 50f;
            CreateButtonWithLabel($"AxeRowMainBtn{row}", $"AxeRowText{row}", axeRackPanel, font,
                new Vector2(-56f, yPos), new Vector2(284f, 44f), $"{row + 1}. 기본 도끼", 17,
                Color.white, mainSprite);
            CreateArrowIconButton($"AxeRowUpBtn{row}", $"AxeRowUpIcon{row}", axeRackPanel, font,
                new Vector2(122f, yPos), new Vector2(50f, 44f), squareSprite, skin.ArrowUp, "▲");
            CreateArrowIconButton($"AxeRowDownBtn{row}", $"AxeRowDownIcon{row}", axeRackPanel, font,
                new Vector2(178f, yPos), new Vector2(50f, 44f), squareSprite, skin.ArrowDown, "▼");
        }

        CreateButtonWithLabel("AxePagePrevBtn", "AxePagePrevText", axeRackPanel, font,
            new Vector2(-120f, -188f), new Vector2(96f, 38f), "◀ 이전", 17,
            Color.white, mainSprite);
        CreateTMPText("AxePageText", axeRackPanel, font, "1 / 1", 19, new Vector2(0f, -188f), new Vector2(120f, 36f), Color.white, FontStyles.Bold);
        CreateButtonWithLabel("AxePageNextBtn", "AxePageNextText", axeRackPanel, font,
            new Vector2(120f, -188f), new Vector2(96f, 38f), "다음 ▶", 17,
            Color.white, mainSprite);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_GameHUD.prefab");
        Object.DestroyImmediate(root);
    }

    static GameObject CreateChildWorldCanvas(string name, Transform parent, Vector2 size, float worldScale, Vector3 localPos, Quaternion localRot)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        go.transform.SetParent(parent, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition3D = localPos;
        rt.localRotation = localRot;
        rt.localScale = Vector3.one * worldScale;

        return go;
    }

    static void CreateRewardPopupPrefab(TMP_FontAsset font, KenneyUISkin skin)
    {
        GameObject root = CreateWorldCanvas("UI_RewardPopup", new Vector2(1120f, 640f), 0.0018f, new Vector3(0f, 1.65f, 2.1f));
        root.AddComponent<UI_RewardPopup>();

        RectTransform bg = CreatePanel("PopupBg", root.transform, Vector2.zero, new Vector2(1080f, 600f),
            new Color(0.95f, 0.92f, 0.88f, 0.97f), skin.PanelDark);
        RectTransform banner = CreatePanel("HeaderBanner", bg, new Vector2(0f, 238f), new Vector2(720f, 70f), Color.white, skin.Banner);
        CreateTMPText("HeaderText", banner, font, "스테이지 클리어! 강화 선택", 34, new Vector2(0f, 4f), new Vector2(680f, 52f), Color.white, FontStyles.Bold);
        CreateTMPText("SubHeaderText", bg, font, "아래 3가지 중 1가지를 선택하세요.", 22, new Vector2(0f, 178f), new Vector2(980f, 36f), new Color(0.92f, 0.90f, 0.84f));

        for (int i = 0; i < Define.REWARD_CHOICE_COUNT; i++)
        {
            float xPos = (i - 1) * 335f;
            Button cardBtn = CreateBareButton($"CardBtn{i}", bg, new Vector2(xPos, -38f), new Vector2(310f, 385f),
                new Color(0.36f, 0.25f, 0.16f, 1f), skin.PanelFrame);
            CreateTMPText($"CardCategory{i}", cardBtn.transform, font, "카테고리", 19, new Vector2(0f, 158f), new Vector2(280f, 32f), new Color(1f, 0.86f, 0.42f), FontStyles.Bold);

            GameObject iconGo = new GameObject($"CardIcon{i}", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(cardBtn.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0f, 92f);
            iconRt.sizeDelta = new Vector2(82f, 82f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            CreateTMPText($"CardTitle{i}", cardBtn.transform, font, "강화 이름", 24, new Vector2(0f, 16f), new Vector2(280f, 56f), Color.white, FontStyles.Bold);
            TMP_Text desc = CreateTMPText($"CardDesc{i}", cardBtn.transform, font, "강화 설명", 19, new Vector2(0f, -95f), new Vector2(275f, 150f), new Color(0.92f, 0.94f, 0.96f));
            desc.textWrappingMode = TextWrappingModes.Normal;
        }

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_RewardPopup.prefab");
        Object.DestroyImmediate(root);
    }

    static void CreateResultPopupPrefab(TMP_FontAsset font, KenneyUISkin skin)
    {
        GameObject root = CreateWorldCanvas("UI_ResultPopup", new Vector2(820f, 460f), 0.0018f, new Vector3(0f, 1.65f, 2.0f));
        root.AddComponent<UI_ResultPopup>();

        RectTransform bg = CreatePanel("ResultBg", root.transform, Vector2.zero, new Vector2(780f, 420f),
            new Color(0.95f, 0.92f, 0.88f, 0.97f), skin.PanelDark);
        CreateTMPText("ResultTitleText", bg, font, "게임 오버", 42, new Vector2(0f, 130f), new Vector2(700f, 64f), new Color(1f, 0.45f, 0.40f), FontStyles.Bold);
        CreateTMPText("ResultDetailText", bg, font, "도달 라운드: R1\n점수: 0 / 100", 26, new Vector2(0f, 15f), new Vector2(700f, 140f), Color.white);
        CreateButtonWithLabel("RestartBtn", "RestartBtnText", bg, font,
            new Vector2(-175f, -130f), new Vector2(310f, 74f), "새 런 시작 (R)", 26,
            new Color(0.18f, 0.56f, 0.30f, 1f), skin.ButtonBrown);
        CreateButtonWithLabel("LobbyBtn", "LobbyBtnText", bg, font,
            new Vector2(175f, -130f), new Vector2(310f, 74f), "로비로 이동", 26,
            new Color(0.85f, 0.92f, 1f, 1f), skin.ButtonGrey);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_ResultPopup.prefab");
        Object.DestroyImmediate(root);
    }

    static void CreateLobbySceneUIPrefab(TMP_FontAsset font, KenneyUISkin skin)
    {
        GameObject root = CreateWorldCanvas("UI_LobbyScene", new Vector2(1240f, 740f), 0.0021f, new Vector3(0f, 1.75f, 2.9f));
        root.AddComponent<UI_LobbyScene>();

        // 1) Main Panel
        RectTransform mainPanel = CreatePanel("MainPanel", root.transform, Vector2.zero, new Vector2(960f, 640f),
            new Color(0.96f, 0.93f, 0.89f, 0.96f), skin.PanelDark);

        RectTransform titleBanner = CreatePanel("TitleBanner", mainPanel, new Vector2(0f, 232f), new Vector2(680f, 108f), Color.white, skin.Banner);
        CreateTMPText("TitleText", titleBanner, font, "AXEND VR", 58, new Vector2(0f, 6f), new Vector2(640f, 82f), new Color(1f, 0.94f, 0.72f), FontStyles.Bold);
        CreateTMPText("UnlockInfoText", mainPanel, font, "해금된 보스 유물: 3 / 8종", 22, new Vector2(0f, 118f), new Vector2(840f, 38f), new Color(0.82f, 0.94f, 1f));

        CreateButtonWithLabel("StartBtn", "StartBtnText", mainPanel, font,
            new Vector2(0f, 6f), new Vector2(540f, 92f), "게임 시작", 34,
            new Color(0.18f, 0.56f, 0.30f, 1f), skin.ButtonBrown);

        CreateButtonWithLabel("CodexBtn", "CodexBtnText", mainPanel, font,
            new Vector2(-240f, -110f), new Vector2(225f, 76f), "유물 도감", 24,
            Color.white, skin.ButtonGrey);
        CreateButtonWithLabel("SettingsBtn", "SettingsBtnText", mainPanel, font,
            new Vector2(0f, -110f), new Vector2(225f, 76f), "사운드 설정", 24,
            Color.white, skin.ButtonGrey);
        CreateButtonWithLabel("GuideBtn", "GuideBtnText", mainPanel, font,
            new Vector2(240f, -110f), new Vector2(225f, 76f), "조작 · 규칙", 24,
            Color.white, skin.ButtonGrey);

        CreateButtonWithLabel("QuitBtn", "QuitBtnText", mainPanel, font,
            new Vector2(0f, -218f), new Vector2(300f, 66f), "게임 종료", 24,
            Color.white, skin.ButtonRed);

        // 2) Settings Panel
        RectTransform settingsPanel = CreatePanel("SettingsPanel", root.transform, Vector2.zero, new Vector2(900f, 560f),
            new Color(0.96f, 0.93f, 0.89f, 0.97f), skin.PanelDark);
        RectTransform setBanner = CreatePanel("SettingsBanner", settingsPanel, new Vector2(0f, 205f), new Vector2(540f, 80f), Color.white, skin.Banner);
        CreateTMPText("SettingsHeader", setBanner, font, "사운드 설정", 36, new Vector2(0f, 4f), new Vector2(500f, 54f), Color.white, FontStyles.Bold);

        CreateVolumeRow(settingsPanel, font, skin, "배경음 (BGM)", "BgmSlider", "BgmValueText", "BgmFillImage", "BgmMinusBtn", "BgmPlusBtn", 80f, skin.ProgressGreen, skin.RoundFlatGreen);
        CreateVolumeRow(settingsPanel, font, skin, "효과음 (SFX)", "SfxSlider", "SfxValueText", "SfxFillImage", "SfxMinusBtn", "SfxPlusBtn", -35f, skin.ProgressBlue, skin.RoundFlatBlue);

        CreateButtonWithLabel("SettingsResetBtn", "SettingsResetBtnText", settingsPanel, font,
            new Vector2(-170f, -175f), new Vector2(280f, 70f), "기본값 초기화", 24, Color.white, skin.ButtonGrey);
        CreateButtonWithLabel("SettingsBackBtn", "SettingsBackBtnText", settingsPanel, font,
            new Vector2(170f, -175f), new Vector2(280f, 70f), "뒤로 가기", 24, new Color(0.24f, 0.44f, 0.68f, 1f), skin.ButtonBrown);

        // 3) Boss Relic Codex Panel (2x4 Grid)
        RectTransform codexPanel = CreatePanel("CodexPanel", root.transform, Vector2.zero, new Vector2(1200f, 710f),
            new Color(0.96f, 0.93f, 0.89f, 0.97f), skin.PanelDark);
        RectTransform codexBanner = CreatePanel("CodexBanner", codexPanel, new Vector2(0f, 290f), new Vector2(580f, 76f), Color.white, skin.Banner);
        CreateTMPText("CodexHeader", codexBanner, font, "보스 유물 도감", 34, new Vector2(0f, 4f), new Vector2(540f, 52f), Color.white, FontStyles.Bold);
        CreateTMPText("CodexCountText", codexPanel, font, "해금 현황: 3 / 8종", 22, new Vector2(0f, 228f), new Vector2(500f, 34f), new Color(0.85f, 0.95f, 1f));

        for (int i = 0; i < 8; i++)
        {
            int col = i % 4;
            int row = i / 4;
            float xPos = (col - 1.5f) * 282f;
            float yPos = row == 0 ? 100f : -105f;

            RectTransform card = CreatePanel($"RelicCard{i}", codexPanel, new Vector2(xPos, yPos), new Vector2(266f, 190f),
                new Color(0.95f, 0.95f, 0.98f, 0.96f), skin.PanelSteel);

            GameObject iconGo = new GameObject($"RelicIcon{i}", typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(card, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0f, 52f);
            iconRt.sizeDelta = new Vector2(62f, 62f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            CreateTMPText($"RelicName{i}", card, font, $"유물 {i + 1}", 19, new Vector2(0f, -2f), new Vector2(246f, 30f), new Color(1f, 0.92f, 0.55f), FontStyles.Bold);
            TMP_Text rDesc = CreateTMPText($"RelicDesc{i}", card, font, "유물 설명", 14, new Vector2(0f, -50f), new Vector2(242f, 68f), new Color(0.92f, 0.93f, 0.96f));
            rDesc.textWrappingMode = TextWrappingModes.Normal;
        }

        CreateButtonWithLabel("ResetUnlockBtn", "ResetUnlockBtnText", codexPanel, font,
            new Vector2(-190f, -275f), new Vector2(300f, 68f), "해금 초기화", 24, Color.white, skin.ButtonRed);
        CreateButtonWithLabel("CodexBackBtn", "CodexBackBtnText", codexPanel, font,
            new Vector2(190f, -275f), new Vector2(300f, 68f), "뒤로 가기", 24, new Color(0.24f, 0.44f, 0.68f, 1f), skin.ButtonBrown);

        // 4) Controls & Rules Guide Panel
        RectTransform guidePanel = CreatePanel("GuidePanel", root.transform, Vector2.zero, new Vector2(1140f, 660f),
            new Color(0.96f, 0.93f, 0.89f, 0.97f), skin.PanelDark);
        RectTransform guideBanner = CreatePanel("GuideBanner", guidePanel, new Vector2(0f, 260f), new Vector2(580f, 76f), Color.white, skin.Banner);
        CreateTMPText("GuideHeader", guideBanner, font, "조작법 및 게임 규칙", 34, new Vector2(0f, 4f), new Vector2(540f, 52f), Color.white, FontStyles.Bold);

        RectTransform leftBox = CreatePanel("GuideLeftBox", guidePanel, new Vector2(-265f, -15f), new Vector2(500f, 390f),
            new Color(0.45f, 0.48f, 0.55f, 0.98f), skin.PanelSteel);
        TMP_Text guideL = CreateTMPText("GuideLeftText", leftBox, font, "", 20, Vector2.zero, new Vector2(450f, 345f), Color.white);
        guideL.alignment = TextAlignmentOptions.TopLeft;
        guideL.textWrappingMode = TextWrappingModes.Normal;

        RectTransform rightBox = CreatePanel("GuideRightBox", guidePanel, new Vector2(265f, -15f), new Vector2(500f, 390f),
            new Color(0.45f, 0.48f, 0.55f, 0.98f), skin.PanelSteel);
        TMP_Text guideR = CreateTMPText("GuideRightText", rightBox, font, "", 20, Vector2.zero, new Vector2(450f, 345f), Color.white);
        guideR.alignment = TextAlignmentOptions.TopLeft;
        guideR.textWrappingMode = TextWrappingModes.Normal;

        CreateButtonWithLabel("GuideBackBtn", "GuideBackBtnText", guidePanel, font,
            new Vector2(0f, -255f), new Vector2(320f, 68f), "뒤로 가기", 24, new Color(0.24f, 0.44f, 0.68f, 1f), skin.ButtonBrown);

        settingsPanel.gameObject.SetActive(false);
        codexPanel.gameObject.SetActive(false);
        guidePanel.gameObject.SetActive(false);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_LobbyScene.prefab");
        Object.DestroyImmediate(root);
    }

    static void CreateVolumeRow(
        RectTransform parent,
        TMP_FontAsset font,
        KenneyUISkin skin,
        string label,
        string sliderName,
        string valueTextName,
        string fillName,
        string minusBtnName,
        string plusBtnName,
        float yPos,
        Sprite fillSprite,
        Sprite handleSprite)
    {
        CreateTMPText($"{fillName}_Label", parent, font, label, 26, new Vector2(-260f, yPos), new Vector2(230f, 44f), Color.white, FontStyles.Bold);

        CreateButtonWithLabel(minusBtnName, $"{minusBtnName}_Text", parent, font,
            new Vector2(-95f, yPos), new Vector2(60f, 56f), "-", 32, Color.white, skin.ButtonGrey);

        GameObject sliderGo = new GameObject(sliderName, typeof(RectTransform), typeof(Slider), typeof(BoxCollider));
        sliderGo.layer = 5;
        sliderGo.transform.SetParent(parent, false);
        RectTransform sliderRt = sliderGo.GetComponent<RectTransform>();
        sliderRt.anchoredPosition = new Vector2(105f, yPos);
        sliderRt.sizeDelta = new Vector2(280f, 36f);

        BoxCollider sliderCol = sliderGo.GetComponent<BoxCollider>();
        sliderCol.isTrigger = true;
        sliderCol.size = new Vector3(304f, 54f, 14f);

        GameObject bgGo = new GameObject($"{fillName}_Bg", typeof(RectTransform), typeof(Image));
        bgGo.layer = 5;
        bgGo.transform.SetParent(sliderRt, false);
        RectTransform bgRt = bgGo.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        Image bgImg = bgGo.GetComponent<Image>();
        if (skin.ProgressBg != null)
        {
            bgImg.sprite = skin.ProgressBg;
            bgImg.type = Image.Type.Sliced;
        }
        bgImg.color = new Color(0.22f, 0.22f, 0.26f, 1f);

        GameObject fillAreaGo = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaGo.layer = 5;
        fillAreaGo.transform.SetParent(sliderRt, false);
        RectTransform fillAreaRt = fillAreaGo.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = Vector2.zero;
        fillAreaRt.anchorMax = Vector2.one;
        fillAreaRt.offsetMin = new Vector2(4f, 4f);
        fillAreaRt.offsetMax = new Vector2(-4f, -4f);

        GameObject fillGo = new GameObject(fillName, typeof(RectTransform), typeof(Image));
        fillGo.layer = 5;
        fillGo.transform.SetParent(fillAreaRt, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = fillSprite;
        fillImg.color = fillSprite != null ? Color.white : new Color(0.3f, 0.85f, 0.45f, 1f);
        fillImg.type = fillSprite != null ? Image.Type.Sliced : Image.Type.Simple;

        GameObject handleAreaGo = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaGo.layer = 5;
        handleAreaGo.transform.SetParent(sliderRt, false);
        RectTransform handleAreaRt = handleAreaGo.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(10f, 0f);
        handleAreaRt.offsetMax = new Vector2(-10f, 0f);

        GameObject handleGo = new GameObject($"{sliderName}_Handle", typeof(RectTransform), typeof(Image));
        handleGo.layer = 5;
        handleGo.transform.SetParent(handleAreaRt, false);
        RectTransform handleRt = handleGo.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(48f, 48f);
        Image handleImg = handleGo.GetComponent<Image>();
        if (handleSprite != null)
        {
            handleImg.sprite = handleSprite;
            handleImg.color = Color.white;
        }
        else
        {
            handleImg.color = fillSprite == skin.ProgressBlue
                ? new Color(0.20f, 0.65f, 0.95f, 1f)
                : new Color(0.25f, 0.85f, 0.45f, 1f);
        }
        handleImg.preserveAspect = true;

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleImg;
        slider.value = 0.8f;

        CreateButtonWithLabel(plusBtnName, $"{plusBtnName}_Text", parent, font,
            new Vector2(305f, yPos), new Vector2(60f, 56f), "+", 32, Color.white, skin.ButtonGrey);

        CreateTMPText(valueTextName, parent, font, "80%", 24, new Vector2(390f, yPos), new Vector2(85f, 44f), new Color(1f, 0.92f, 0.55f), FontStyles.Bold);
    }

    static void CreateLoadingSceneUIPrefab(TMP_FontAsset font, KenneyUISkin skin)
    {
        GameObject root = CreateWorldCanvas("UI_LoadingScene", new Vector2(900f, 420f), 0.0022f, new Vector3(0f, 1.75f, 2.8f));
        root.AddComponent<UI_LoadingScene>();

        RectTransform bg = CreatePanel("LoadingBg", root.transform, Vector2.zero, new Vector2(840f, 360f),
            new Color(0.95f, 0.92f, 0.88f, 0.95f), skin.PanelDark);
        RectTransform banner = CreatePanel("LoadingBanner", bg, new Vector2(0f, 112f), new Vector2(540f, 74f), Color.white, skin.Banner);
        CreateTMPText("LoadingTitleText", banner, font, "AXEND VR", 44, new Vector2(0f, 4f), new Vector2(500f, 58f), new Color(1f, 0.94f, 0.72f), FontStyles.Bold);
        CreateTMPText("LoadingStatusText", bg, font, "리소스 불러오는 중...", 26, new Vector2(0f, 26f), new Vector2(760f, 42f), Color.white);

        RectTransform barBg = CreatePanel("LoadingBarBg", bg, new Vector2(0f, -35f), new Vector2(680f, 36f),
            new Color(0.25f, 0.25f, 0.28f, 1f), skin.ProgressBg);
        GameObject fillGo = new GameObject("LoadingFillImage", typeof(RectTransform), typeof(Image));
        fillGo.layer = 5;
        fillGo.transform.SetParent(barBg, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(4f, 4f);
        fillRt.offsetMax = new Vector2(-4f, -4f);
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = skin.ProgressGreen;
        fillImg.color = skin.ProgressGreen != null ? Color.white : new Color(0.25f, 0.85f, 0.45f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0f;

        CreateTMPText("LoadingPercentText", bg, font, "0%", 28, new Vector2(0f, -95f), new Vector2(200f, 42f), new Color(0.8f, 0.95f, 1f), FontStyles.Bold);

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_LoadingScene.prefab");
        Object.DestroyImmediate(root);
    }

    static GameObject CreateWorldCanvas(string name, Vector2 size, float worldScale, Vector3 defaultPos)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = size;
        rt.anchoredPosition3D = defaultPos;
        rt.localScale = Vector3.one * worldScale;

        return go;
    }

    static RectTransform CreatePanel(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color color, Sprite slicedSprite = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.layer = 5;
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        if (slicedSprite != null)
        {
            img.sprite = slicedSprite;
            img.type = Image.Type.Sliced;
        }
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    static void CreateArrowIconButton(
        string btnName,
        string iconName,
        Transform parent,
        TMP_FontAsset font,
        Vector2 anchoredPos,
        Vector2 size,
        Sprite bgSprite,
        Sprite arrowSprite,
        string fallbackSymbol)
    {
        Button btn = CreateBareButton(btnName, parent, anchoredPos, size, Color.white, bgSprite);
        if (arrowSprite != null)
        {
            GameObject iconGo = new GameObject(iconName, typeof(RectTransform), typeof(Image));
            iconGo.layer = 5;
            iconGo.transform.SetParent(btn.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(0f, 2.5f);
            iconRt.sizeDelta = new Vector2(22f, 18f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.sprite = arrowSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }
        else
        {
            CreateTMPText(iconName, btn.transform, font, fallbackSymbol, 18, Vector2.zero, size - new Vector2(8f, 6f), Color.white, FontStyles.Bold);
        }
    }

    static TMP_Text CreateTMPText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string content,
        float fontSize,
        Vector2 anchoredPos,
        Vector2 size,
        Color color,
        FontStyles style = FontStyles.Normal)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.layer = 5;
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (font != null)
            tmp.font = font;
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static Button CreateBareButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color bgColor, Sprite slicedSprite = null)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(BoxCollider));
        go.layer = 5;
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        if (slicedSprite != null)
        {
            img.sprite = slicedSprite;
            img.type = Image.Type.Sliced;
        }
        img.color = bgColor;

        Button btn = go.GetComponent<Button>();
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.45f, 0.45f, 0.48f, 0.65f);
        btn.colors = colors;

        BoxCollider col = go.GetComponent<BoxCollider>();
        col.isTrigger = true;
        col.size = new Vector3(size.x, size.y, 12f);

        return btn;
    }

    static void CreateButtonWithLabel(
        string btnName,
        string labelName,
        Transform parent,
        TMP_FontAsset font,
        Vector2 anchoredPos,
        Vector2 size,
        string labelText,
        float fontSize,
        Color bgColor,
        Sprite slicedSprite = null)
    {
        Button btn = CreateBareButton(btnName, parent, anchoredPos, size, bgColor, slicedSprite);
        CreateTMPText(labelName, btn.transform, font, labelText, fontSize, Vector2.zero, size - new Vector2(16f, 8f), Color.white, FontStyles.Bold);
    }

    static void BuildAllScenes(Dictionary<string, Material> mats)
    {
        BuildInitScene();
        BuildLobbyScene(mats);
        BuildLoadingScene();
        BuildCombatScene(mats, TEST_SCENE_PATH, isTestScene: true);
        BuildCombatScene(mats, GAME_SCENE_PATH, isTestScene: false);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(INIT_SCENE_PATH, true),
            new EditorBuildSettingsScene(LOBBY_SCENE_PATH, true),
            new EditorBuildSettingsScene(LOADING_SCENE_PATH, true),
            new EditorBuildSettingsScene(GAME_SCENE_PATH, true),
            new EditorBuildSettingsScene(TEST_SCENE_PATH, true),
        };
    }

    static void BuildInitScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.0f;

        GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 1.6f, 0f);

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject root = new GameObject("@InitScene");
        root.AddComponent<InitScene>();

        EditorSceneManager.SaveScene(scene, INIT_SCENE_PATH);
    }

    static void BuildLobbyScene(Dictionary<string, Material> mats)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1f, 0.96f, 0.88f, 1f);
        lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

        // Safety grass floor beneath Env_LobbyDiorama
        GameObject floor = CreateVisualPart("LobbySafetyFloor", PrimitiveType.Plane, null,
            new Vector3(0f, -0.05f, 0f), Quaternion.identity, new Vector3(6f, 1f, 6f), mats["Grass"]);
        floor.isStatic = true;

        AttachPlayerRig(out VRPlayerRig vrRig, out VRUIRayPointer rayPointer, attachThrowController: true);
        _ = rayPointer;

        if (vrRig != null)
        {
            foreach (Camera cam in vrRig.GetComponentsInChildren<Camera>(true))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.52f, 0.77f, 0.96f, 1f);
            }
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject root = new GameObject("@LobbyScene");
        root.AddComponent<LobbyScene>();

        EditorSceneManager.SaveScene(scene, LOBBY_SCENE_PATH);
    }

    static void BuildLoadingScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.0f;

        AttachPlayerRig(out VRPlayerRig vrRig, out VRUIRayPointer rayPointer, attachThrowController: false);
        _ = vrRig;
        _ = rayPointer;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject root = new GameObject("@LoadingScene");
        root.AddComponent<LoadingScene>();

        EditorSceneManager.SaveScene(scene, LOADING_SCENE_PATH);
    }

    static void BuildCombatScene(Dictionary<string, Material> mats, string scenePath, bool isTestScene)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject lightGo = new GameObject("Directional Light");
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.color = new Color(1f, 0.96f, 0.88f, 1f);
        lightGo.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

        GameObject floor = CreateVisualPart("Ground", PrimitiveType.Plane, null,
            new Vector3(0f, -0.02f, 0f), Quaternion.identity, new Vector3(6f, 1f, 6f), mats["Grass"]);
        floor.isStatic = true;

        GameObject playZoneGo = CreateVisualPart("PlayZone", PrimitiveType.Cylinder, null,
            new Vector3(0f, 0.02f, 0f), Quaternion.identity, new Vector3(2.0f, 0.01f, 2.0f), mats["PlayZone"]);
        Collider padCol = playZoneGo.GetComponent<Collider>();
        if (padCol != null) Object.DestroyImmediate(padCol);
        PlayZoneBounds playZone = playZoneGo.AddComponent<PlayZoneBounds>();
        SerializedObject pzSo = new SerializedObject(playZone);
        pzSo.FindProperty("_zoneVisualRenderer").objectReferenceValue = playZoneGo.GetComponent<Renderer>();
        pzSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject targetSpawnGo = new GameObject("TargetSpawnPoint");
        targetSpawnGo.transform.position = new Vector3(0f, 0f, 4.0f);

        VRThrowController throwCtrl = AttachPlayerRig(out VRPlayerRig vrRig, out _, attachThrowController: true);
        if (vrRig != null)
        {
            foreach (Camera cam in vrRig.GetComponentsInChildren<Camera>(true))
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.52f, 0.77f, 0.96f, 1f);
            }
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        GameObject sceneRoot = new GameObject(isTestScene ? "@TestScene" : "@GameScene");
        StageController stageController = sceneRoot.AddComponent<StageController>();
        stageController.Configure(targetSpawnGo.transform, playZone, throwCtrl);

        GameScene gameScene = sceneRoot.AddComponent<GameScene>();
        SerializedObject gsSo = new SerializedObject(gameScene);
        gsSo.FindProperty("_stageController").objectReferenceValue = stageController;
        gsSo.FindProperty("_isTestScene").boolValue = isTestScene;
        gsSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, scenePath);
    }

    static VRThrowController AttachPlayerRig(out VRPlayerRig vrRig, out VRUIRayPointer rayPointer, bool attachThrowController)
    {
        GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(OVR_RIG_PREFAB_PATH);
        GameObject rigInstance;
        if (rigPrefab != null)
        {
            rigInstance = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab);
            rigInstance.name = "OVRCameraRig";
        }
        else
        {
            rigInstance = new GameObject("OVRCameraRig");
            GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(rigInstance.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        }

        rigInstance.transform.position = Vector3.zero;
        vrRig = rigInstance.AddComponent<VRPlayerRig>();
        rayPointer = rigInstance.AddComponent<VRUIRayPointer>();

        if (!attachThrowController)
            return null;

        VRThrowController throwCtrl = rigInstance.AddComponent<VRThrowController>();
        SerializedObject tcSo = new SerializedObject(throwCtrl);
        tcSo.FindProperty("_playerRig").objectReferenceValue = vrRig;
        tcSo.FindProperty("_uiRayPointer").objectReferenceValue = rayPointer;
        tcSo.ApplyModifiedPropertiesWithoutUndo();
        return throwCtrl;
    }
}
