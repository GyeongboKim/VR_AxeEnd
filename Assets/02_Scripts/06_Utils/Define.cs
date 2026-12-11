using System;

public static class Define
{
    public enum Scene
    {
        Unknown,
        Init,
        Title,
        Lobby,
        Loading,
        Game,
        Test,
    }

    public enum Sound
    {
        Bgm,
        Effect,
        SpatialEffect,
        MaxCount,
    }

    public enum UIEvent
    {
        Click,
        PointerDown,
        PointerUp,
        PointerEnter,
        PointerExit,
    }

    public enum GameObjectType
    {
        None,
        Player,
        Axe,
        Target,
        Sticker,
        Effect,
        Env,
        Goose,
        MagneticField,
    }

    public enum GameState
    {
        None,
        Ready,
        Playing,
        RewardSelect,
        StageClear,
        GameOver,
        Ending,
    }

    public enum StageType
    {
        Normal,
        Boss,
    }

    public enum BossType
    {
        None,
        Mirror,
        Crab,
        Tilted,
        Blackout,
        Twin,
    }

    public enum BossCommonPattern
    {
        None,
        TrapSticker,
        Goose,
    }

    public enum AxeType
    {
        Basic,
        Big,
        Glass,
        DuckDoll,
        Phantom,
        Magnet,
        WizardRightHand,
        WizardLeftHand,
        Siamese,
        Lightning,
    }

    public enum AxeState
    {
        Idle = 0,
        Grabbed,
        Thrown,
        Reflected,
        MissPending,
        Stuck,
        Resolved,
    }

    [Flags]
    public enum StickerHitFlags
    {
        None = 0,
        GoldenBonus = 1 << 0,
        Trap = 1 << 1,
    }

    public enum TargetZone
    {
        Miss = 0,
        Zone1 = 1,
        Zone2 = 2,
        Zone3 = 3,
        Zone4 = 4,
        Zone5 = 5,
    }

    public enum StickerType
    {
        None,
        GoldenBonus,
        Trap,
    }

    public enum UpgradeCategory
    {
        ZoneUpgrade,
        AxeUpgrade,
        BossRelic,
    }

    public enum ZoneUpgradeType
    {
        None,
        BaseScorePlus30,
        MultiplierPlus05,
        RangeExpand,
        GoldenStickerPlus70,
        AllZonesScorePerRound,
    }

    public enum AxeUpgradeType
    {
        None,
        AddBasicAxe,
        AddBigAxe,
        AddGlassAxe,
        ReplaceDuckDoll,
        AllAxesBonusPlus10,
        AddMagnetAxe,
        ReplaceWizardRightHand,
        ReplaceWizardLeftHand,
        ReplaceLightning,
    }

    public enum BossRelicType
    {
        None,
        PhantomAxe,
        PerfectReflector,
        MirrorShield,
        NotMyHands,
        GoldenClaws,
        CrabwalkAcceleration,
        SiameseAxe,
        Copier,
    }

    public enum HandSide
    {
        None,
        Left,
        Right,
        Both,
    }

    public const int TARGET_ZONE_COUNT = 5;
    public const int TOTAL_ROUNDS = 10;

    public const int MIN_AXE_COUNT = 1;
    public const int DEFAULT_START_AXE_COUNT = 3;
    public const int MAX_AXE_COUNT = 10;
    public const int MAX_STORAGE_COUNT = 3;
    public const int REWARD_CHOICE_COUNT = 3;

    public const float SECONDS_PER_AXE = 15f;
    public const float DUCK_DOLL_FIXED_TIME = 7f;
    public const float MISS_NEXT_AXE_DELAY = 1f;
    public const float PLAY_ZONE_GRACE_TIME = 2f;
    public const float PLAY_ZONE_PENALTY_INTERVAL = 3f;

    public const float MIRROR_BOSS_CYCLE_INTERVAL = 5f;
    public const float MIRROR_BOSS_TELEGRAPH_TIME = 1f;
    public const float MIRROR_BOSS_PHASE2_CYCLE_INTERVAL = 4f;
    public const float MIRROR_BOSS_PHASE2_TELEGRAPH_TIME = 0f;
    public const float MIRROR_BOSS_REFLECT_WARNING_DELAY = 0.5f;
    public const float CRAB_BOSS_PHASE2_SPEED_MULTIPLIER = 1.5f;
    public const float TILTED_BOSS_ANGLE = 45f;
    public const float TILTED_BOSS_PHASE2_ANGLE = 30f;
    public const float BLACKOUT_BOSS_DELAY = 4f;
    public const float BLACKOUT_BOSS_PHASE2_DELAY = 2f;
    public const int TWIN_BOSS_PHASE2_TARGET_COUNT = 3;
    public const int GOOSE_PATTERN_COUNT = 3;

    public const float CRABWALK_COMBO_WINDOW = 3.0f;
    public const float CRABWALK_COMBO_STEP = 0.3f;
    public const float CRABWALK_MAX_COMBO_BONUS = 3.0f;

    public const int BOSS_CLEAR_ALL_ZONE_BONUS = 10;
    public const int ZONE_UPGRADE_SCORE_BONUS = 30;
    public const int ALL_ZONES_ROUND_SCORE_STEP = 10;
    public const float ZONE_UPGRADE_MULTIPLIER_BONUS = 0.5f;
    public const float ZONE_UPGRADE_RANGE_STEP = 0.15f;
    public const int GOLDEN_STICKER_SCORE = 70;
    public const int TRAP_STICKER_SCORE = -70;
    public const int ALL_AXES_BONUS_STEP = 10;

    public const float BIG_AXE_HIT_MULTIPLIER = 2.0f;
    public const float GLASS_AXE_HIT_MULTIPLIER = 4.0f;
    public const float DUCK_DOLL_HIT_MULTIPLIER = 0.1f;
    public const float DUAL_HIT_MULTIPLIER = 2.0f;
    public const float MAGNET_DEFAULT_RADIUS = 0.12f;
    public const float WIZARD_LEFT_HAND_PULL_RATIO = 0.20f;

    public const string DEFAULT_PRELOAD_LABEL = "PreLoad";

    public const string DATA_STAGE_JSON = "StageData.json";
    public const string DATA_TARGET_ZONE_JSON = "TargetZoneConfigData.json";
    public const string DATA_AXE_JSON = "AxeData.json";
    public const string DATA_UPGRADE_CARD_JSON = "UpgradeCardData.json";
    public const string DATA_BOSS_JSON = "BossData.json";
}
