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
    const string PREFAB_AXE_DIR = "Assets/@Resources/Prefabs/Axes";
    const string PREFAB_TARGET_DIR = "Assets/@Resources/Prefabs/Targets";
    const string PREFAB_UI_DIR = "Assets/@Resources/Prefabs/UI";
    const string PREFAB_ENV_DIR = "Assets/@Resources/Prefabs/Environment";
    const string DATA_DIR = "Assets/@Resources/Datas";
    const string RPGPP_MAT_DIR = "Assets/00_Externals/RPGPP_LT/Materials";
    const string RPGPP_PREFAB_DIR = "Assets/00_Externals/RPGPP_LT/Prefabs";
    const string GLOWING_TARGET_PREFAB = "Assets/00_Externals/Glowing Rifts/Archery Target/ArcheryTarget.prefab";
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
        Debug.Log("[AxeEndPrototypeBuilder] BuildTargetAndObstaclePrefabsOnly (Target_Normal, Target_Boss_Crab, Target_Sticker_Golden, Obstacle_Goose + Addressables) completed.");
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
        totalRegistered += RegisterDirectoryEntries(settings, envGroup, PREFAB_ENV_DIR, "*.prefab", fileName => fileName, "LobbyScene");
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
        for (int i = 0; i < 3; i++)
        {
            gm.RegisterThrow(Define.AxeType.Basic);
            gm.NotifyThrownWeaponResolved(Define.AxeType.Basic);
        }
        Assert(gm.CurrentWeaponType == Define.AxeType.Glass && gm.GlassAxeCount == 1,
            "Glass axe becomes active after throwing 3 basic axes");
        gm.ApplyOutOfZonePenalty();
        Assert(gm.GlassAxeCount == 0, "Out-of-zone penalty permanently breaks active Glass axe");

        // 7. Replacement weapon requires Basic axe
        gm.AxeSlots.Clear();
        gm.AxeSlots.Add(Define.AxeType.Big);
        Assert(!gm.CanAddStorageWeapon, "Cannot acquire replacement weapon without Basic axe");
        gm.AxeSlots.Add(Define.AxeType.Basic);
        Assert(gm.CanAddStorageWeapon, "Can acquire replacement weapon when Basic axe is owned");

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
                "Target_Normal.prefab",
                "Target_Boss_Crab.prefab",
                "Target_Sticker_Golden.prefab",
                "Obstacle_Goose.prefab",
                "UI_GameHUD.prefab",
                "UI_RewardPopup.prefab",
                "UI_ResultPopup.prefab",
                "UI_LobbyScene.prefab",
                "UI_LoadingScene.prefab",
            };

            foreach (string addr in requiredAddresses)
                Assert(preLoadAddresses.Contains(addr), $"Addressables PreLoad contains '{addr}'");

            foreach (string iconAddr in IconFileToAddressMap.Values)
                Assert(preLoadAddresses.Contains(iconAddr), $"Addressables PreLoad contains icon '{iconAddr}'");

            HashSet<string> lobbyAddresses = new HashSet<string>();
            foreach (AddressableAssetGroup grp in settings.groups)
            {
                if (grp == null) continue;
                foreach (AddressableAssetEntry entry in grp.entries)
                {
                    if (entry != null && entry.labels.Contains("LobbyScene"))
                        lobbyAddresses.Add(entry.address);
                }
            }
            Assert(lobbyAddresses.Contains("Env_LobbyDiorama.prefab"), "Addressables LobbyScene contains 'Env_LobbyDiorama.prefab'");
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
            entry.SetLabel(label, true, true, false);
            count++;
        }

        return count;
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

        mats["Zone1"] = CreateOrUpdateMaterial("Mat_Proto_Zone1", urpLit, new Color(0.92f, 0.18f, 0.18f, 1f));
        mats["Zone2"] = CreateOrUpdateMaterial("Mat_Proto_Zone2", urpLit, new Color(0.98f, 0.80f, 0.15f, 1f));
        mats["Zone3"] = CreateOrUpdateMaterial("Mat_Proto_Zone3", urpLit, new Color(0.20f, 0.55f, 0.95f, 1f));
        mats["Zone4"] = CreateOrUpdateMaterial("Mat_Proto_Zone4", urpLit, new Color(0.18f, 0.20f, 0.24f, 1f));
        mats["Zone5"] = CreateOrUpdateMaterial("Mat_Proto_Zone5", urpLit, new Color(0.92f, 0.92f, 0.92f, 1f));
        mats["GoldenSticker"] = CreateOrUpdateMaterial("Mat_Proto_GoldenSticker", urpLit, new Color(1.0f, 0.84f, 0.08f, 1f), metallic: 0.6f, smoothness: 0.85f);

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
        };
        return skin;
    }

    static Sprite LoadOrConvertKenneySprite(string fileName, Vector4 border)
    {
        string path = $"{KENNEY_ADV_DIR}/{fileName}";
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
        CreateWeaponPrefab("Axe_Basic.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Steel"], null, false, false, false);
        CreateWeaponPrefab("Axe_Big.prefab", MODEL_AXE_BIG, 0.68f, mats["Wood"], mats["BigSteel"], null, false, false, false);
        CreateWeaponPrefab("Axe_Glass.prefab", MODEL_AXE_SMALL, 0.44f, mats["Glass"], mats["Glass"], mats["Glass"], false, false, false);
        CreateWeaponPrefab("Axe_Magnet.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Magnet"], null, false, false, true);
        CreateWeaponPrefab("Axe_Siamese.prefab", MODEL_AXE_SMALL, 0.44f, mats["Wood"], mats["Steel"], null, true, false, false);
        CreateWeaponPrefab("Axe_Phantom.prefab", MODEL_AXE_SMALL, 0.44f, mats["Phantom"], mats["Phantom"], mats["Phantom"], false, false, false);
        CreateWeaponPrefab("Axe_DuckDoll.prefab", MODEL_DUCK, 0.18f, mats["Duck"], mats["Duck"], null, false, false, false);
        CreateWeaponPrefab("Weapon_WizardRightHand.prefab", MODEL_HAND, 0.24f, mats["WizardRight"], mats["WizardRight"], mats["WizardRight"], false, false, false);
        CreateWeaponPrefab("Weapon_WizardLeftHand.prefab", MODEL_HAND, 0.24f, mats["WizardLeft"], mats["WizardLeft"], mats["WizardLeft"], false, true, false);
    }

    static void CreateWeaponPrefab(
        string prefabFileName,
        string modelPath,
        float targetMaxDimension,
        Material fallbackHandleMat,
        Material fallbackHeadMat,
        Material overrideMaterial,
        bool isSiamese,
        bool mirrorX,
        bool attachMagnet)
    {
        string path = $"{PREFAB_AXE_DIR}/{prefabFileName}";
        GameObject root = new GameObject(Path.GetFileNameWithoutExtension(prefabFileName));

        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = 1.0f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        AxeBase axe = root.AddComponent<AxeBase>();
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
            GameObject visual = InstantiateNormalizedModel("Model", modelAsset, root.transform, targetMaxDimension, overrideMaterial, mirrorX);

            if (attachMagnet)
            {
                GameObject magnetAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_MAGNET);
                if (magnetAsset != null)
                {
                    GameObject magnetVisual = InstantiateNormalizedModel("MagnetAttachment", magnetAsset, visual.transform, 0.14f, null, false);
                    magnetVisual.transform.localPosition = new Vector3(0f, 0.12f, 0.06f);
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

        if (isSiamese)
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
        bool mirrorX)
    {
        GameObject holder = new GameObject(childName);
        holder.transform.SetParent(parent, false);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset);
        if (instance == null)
            instance = Object.Instantiate(modelAsset);

        instance.name = "MeshRoot";
        instance.transform.SetParent(holder.transform, false);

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
            Vector3 centerOffset = combined.center * scale;
            if (mirrorX) centerOffset.x = -centerOffset.x;
            instance.transform.localPosition = -centerOffset;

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

    static GameObject CreateBaseTargetRoot(string rootName, Dictionary<string, Material> mats, bool includeStandPole)
    {
        GameObject root = new GameObject(rootName);
        TargetBase target = root.AddComponent<TargetBase>();

        GameObject center = new GameObject("TargetCenter");
        center.transform.SetParent(root.transform, false);

        if (includeStandPole)
        {
            GameObject stand = CreateVisualPart("StandPole", PrimitiveType.Cylinder, root.transform,
                new Vector3(0f, -0.85f, 0.14f), Quaternion.identity, new Vector3(0.10f, 0.85f, 0.10f), mats["Wood"]);
            Collider standCol = stand.GetComponent<Collider>();
            if (standCol != null) Object.DestroyImmediate(standCol);
        }

        BoxCollider hitCollider = center.AddComponent<BoxCollider>();
        hitCollider.size = new Vector3(1.20f, 1.20f, 0.10f);
        hitCollider.center = Vector3.zero;

        Transform[] rings = new Transform[Define.TARGET_ZONE_COUNT];
        float[] radii = { 0.12f, 0.24f, 0.36f, 0.48f, 0.60f };
        string[] matKeys = { "Zone1", "Zone2", "Zone3", "Zone4", "Zone5" };

        for (int i = 0; i < Define.TARGET_ZONE_COUNT; i++)
        {
            float diameter = radii[i] * 2f;
            float zOffset = -0.002f * (Define.TARGET_ZONE_COUNT - i);
            GameObject ring = CreateVisualPart(
                $"Zone{i + 1}",
                PrimitiveType.Cylinder,
                center.transform,
                new Vector3(0f, 0f, zOffset),
                Quaternion.Euler(90f, 0f, 0f),
                new Vector3(diameter, 0.025f, diameter),
                mats[matKeys[i]]);

            Collider ringCol = ring.GetComponent<Collider>();
            if (ringCol != null) Object.DestroyImmediate(ringCol);

            rings[i] = ring.transform;
        }

        SerializedObject so = new SerializedObject(target);
        so.FindProperty("_targetCenter").objectReferenceValue = center.transform;
        so.FindProperty("_hitSurfaceCollider").objectReferenceValue = hitCollider;
        SerializedProperty ringsProp = so.FindProperty("_zoneVisualRings");
        ringsProp.arraySize = Define.TARGET_ZONE_COUNT;
        for (int i = 0; i < Define.TARGET_ZONE_COUNT; i++)
            ringsProp.GetArrayElementAtIndex(i).objectReferenceValue = rings[i];
        so.ApplyModifiedPropertiesWithoutUndo();

        return root;
    }

    static void CreateTargetPrefabs(Dictionary<string, Material> mats)
    {
        // Target_Normal.prefab
        string targetPath = $"{PREFAB_TARGET_DIR}/Target_Normal.prefab";
        GameObject root = CreateBaseTargetRoot("Target_Normal", mats, includeStandPole: true);
        PrefabUtility.SaveAsPrefabAsset(root, targetPath);
        Object.DestroyImmediate(root);

        // Target_Boss_Crab.prefab
        string crabTargetPath = $"{PREFAB_TARGET_DIR}/Target_Boss_Crab.prefab";
        GameObject crabRoot = CreateBaseTargetRoot("Target_Boss_Crab", mats, includeStandPole: false);
        GameObject crabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_CRAB);
        if (crabAsset != null)
        {
            GameObject crabModel = InstantiateNormalizedModel("CrabModel", crabAsset, crabRoot.transform, 1.55f, null, false);
            crabModel.transform.localPosition = new Vector3(0f, -0.62f, 0.14f);
        }
        else
        {
            GameObject fallbackBody = CreateVisualPart("CrabFallbackBody", PrimitiveType.Sphere, crabRoot.transform,
                new Vector3(0f, -0.62f, 0.14f), Quaternion.identity, new Vector3(1.1f, 0.45f, 0.6f), mats["Magnet"]);
            Collider bodyCol = fallbackBody.GetComponent<Collider>();
            if (bodyCol != null) Object.DestroyImmediate(bodyCol);
        }
        PrefabUtility.SaveAsPrefabAsset(crabRoot, crabTargetPath);
        Object.DestroyImmediate(crabRoot);

        // Target_Sticker_Golden.prefab
        string stickerPath = $"{PREFAB_TARGET_DIR}/Target_Sticker_Golden.prefab";
        GameObject stickerRoot = new GameObject("Target_Sticker_Golden");
        TargetSticker sticker = stickerRoot.AddComponent<TargetSticker>();
        sticker.Setup(Define.StickerType.GoldenBonus, Define.TargetZone.Zone1);

        SphereCollider triggerCol = stickerRoot.AddComponent<SphereCollider>();
        triggerCol.isTrigger = true;
        triggerCol.radius = 0.055f;

        GameObject badge = CreateVisualPart("Badge", PrimitiveType.Cylinder, stickerRoot.transform,
            Vector3.zero, Quaternion.Euler(90f, 0f, 0f), new Vector3(0.08f, 0.008f, 0.08f), mats["GoldenSticker"]);
        Collider badgeCol = badge.GetComponent<Collider>();
        if (badgeCol != null) Object.DestroyImmediate(badgeCol);

        PrefabUtility.SaveAsPrefabAsset(stickerRoot, stickerPath);
        Object.DestroyImmediate(stickerRoot);

        // Obstacle_Goose.prefab
        string goosePath = $"{PREFAB_TARGET_DIR}/Obstacle_Goose.prefab";
        GameObject gooseRoot = new GameObject("Obstacle_Goose");
        GameObject gullAsset = AssetDatabase.LoadAssetAtPath<GameObject>(MODEL_GULL);
        if (gullAsset != null)
        {
            InstantiateNormalizedModel("GullModel", gullAsset, gooseRoot.transform, 0.65f, null, false);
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
        GameObject root = CreateWorldCanvas("UI_GameHUD", new Vector2(1300f, 760f), 0.0022f, new Vector3(0f, 2.25f, 3.4f));
        root.AddComponent<UI_GameHUD>();

        RectTransform topPanel = CreatePanel("TopPanel", root.transform, new Vector2(0f, 250f), new Vector2(680f, 220f),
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

        RectTransform leftPanel = CreatePanel("AxeSlotsPanel", root.transform, new Vector2(-470f, -210f), new Vector2(320f, 260f),
            new Color(0.95f, 0.95f, 0.95f, 0.92f), skin.PanelSteel);
        CreateTMPText("AxeCountText", leftPanel, font, "도끼: 3 / 3", 26, new Vector2(0f, 95f), new Vector2(290f, 38f), Color.white, FontStyles.Bold);
        TMP_Text slotsTxt = CreateTMPText("AxeSlotsText", leftPanel, font, "▶ 기본 도끼", 21, new Vector2(0f, -18f), new Vector2(280f, 175f), new Color(0.92f, 0.92f, 0.96f));
        slotsTxt.alignment = TextAlignmentOptions.TopLeft;

        RectTransform rightPanel = CreatePanel("StoragePanel", root.transform, new Vector2(470f, -210f), new Vector2(320f, 260f),
            new Color(0.95f, 0.95f, 0.95f, 0.92f), skin.PanelSteel);
        CreateTMPText("StorageHeader", rightPanel, font, "보관함 (교체 무기)", 24, new Vector2(0f, 98f), new Vector2(290f, 34f), new Color(0.85f, 0.92f, 1f), FontStyles.Bold);

        for (int i = 0; i < Define.MAX_STORAGE_COUNT; i++)
        {
            float yPos = 38f - i * 64f;
            CreateButtonWithLabel($"StorageBtn{i}", $"StorageText{i}", rightPanel, font,
                new Vector2(0f, yPos), new Vector2(280f, 54f), $"보관함 {i + 1}\n(비어있음)", 19,
                new Color(0.85f, 0.92f, 1f, 1f), skin.ButtonGrey);
        }

        PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_UI_DIR}/UI_GameHUD.prefab");
        Object.DestroyImmediate(root);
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

        CreateVolumeRow(settingsPanel, font, skin, "배경음 (BGM)", "BgmValueText", "BgmFillImage", "BgmMinusBtn", "BgmPlusBtn", 80f, skin.ProgressGreen);
        CreateVolumeRow(settingsPanel, font, skin, "효과음 (SFX)", "SfxValueText", "SfxFillImage", "SfxMinusBtn", "SfxPlusBtn", -35f, skin.ProgressBlue);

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
            new Color(0.95f, 0.95f, 0.98f, 0.95f), skin.PanelFrame);
        TMP_Text guideL = CreateTMPText("GuideLeftText", leftBox, font, "", 20, Vector2.zero, new Vector2(450f, 345f), Color.white);
        guideL.alignment = TextAlignmentOptions.TopLeft;
        guideL.textWrappingMode = TextWrappingModes.Normal;

        RectTransform rightBox = CreatePanel("GuideRightBox", guidePanel, new Vector2(265f, -15f), new Vector2(500f, 390f),
            new Color(0.95f, 0.95f, 0.98f, 0.95f), skin.PanelFrame);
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
        string valueTextName,
        string fillName,
        string minusBtnName,
        string plusBtnName,
        float yPos,
        Sprite fillSprite)
    {
        CreateTMPText($"{fillName}_Label", parent, font, label, 26, new Vector2(-250f, yPos), new Vector2(240f, 44f), Color.white, FontStyles.Bold);

        CreateButtonWithLabel(minusBtnName, $"{minusBtnName}_Text", parent, font,
            new Vector2(-80f, yPos), new Vector2(64f, 60f), "-", 32, Color.white, skin.ButtonGrey);

        RectTransform barBg = CreatePanel($"{fillName}_Bg", parent, new Vector2(115f, yPos), new Vector2(280f, 34f),
            new Color(0.25f, 0.25f, 0.28f, 1f), skin.ProgressBg);
        GameObject fillGo = new GameObject(fillName, typeof(RectTransform), typeof(Image));
        fillGo.layer = 5;
        fillGo.transform.SetParent(barBg, false);
        RectTransform fillRt = fillGo.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = new Vector2(4f, 4f);
        fillRt.offsetMax = new Vector2(-4f, -4f);
        Image fillImg = fillGo.GetComponent<Image>();
        fillImg.sprite = fillSprite;
        fillImg.color = fillSprite != null ? Color.white : new Color(0.3f, 0.85f, 0.45f, 1f);
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.fillAmount = 0.8f;

        CreateButtonWithLabel(plusBtnName, $"{plusBtnName}_Text", parent, font,
            new Vector2(305f, yPos), new Vector2(64f, 60f), "+", 32, Color.white, skin.ButtonGrey);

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
        return rt;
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
        light.intensity = 1.1f;
        lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);

        GameObject floor = CreateVisualPart("Ground", PrimitiveType.Plane, null,
            Vector3.zero, Quaternion.identity, new Vector3(2.5f, 1f, 3.0f), mats["Floor"]);
        floor.isStatic = true;

        GameObject playZoneGo = CreateVisualPart("PlayZone", PrimitiveType.Cylinder, null,
            new Vector3(0f, 0.01f, 0f), Quaternion.identity, new Vector3(2.0f, 0.01f, 2.0f), mats["PlayZone"]);
        Collider padCol = playZoneGo.GetComponent<Collider>();
        if (padCol != null) Object.DestroyImmediate(padCol);
        PlayZoneBounds playZone = playZoneGo.AddComponent<PlayZoneBounds>();
        SerializedObject pzSo = new SerializedObject(playZone);
        pzSo.FindProperty("_zoneVisualRenderer").objectReferenceValue = playZoneGo.GetComponent<Renderer>();
        pzSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject targetSpawnGo = new GameObject("TargetSpawnPoint");
        targetSpawnGo.transform.position = new Vector3(0f, 1.5f, 4.0f);

        VRThrowController throwCtrl = AttachPlayerRig(out _, out _, attachThrowController: true);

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
