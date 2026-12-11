using System.Collections.Generic;

public static class DataDefaults
{
    public static Dictionary<int, Data.StageData> CreateDefaultStages()
    {
        Data.StageDataLoader loader = new Data.StageDataLoader();
        Define.BossType[] bossCycle =
        {
            Define.BossType.Mirror,
            Define.BossType.Crab,
            Define.BossType.Tilted,
            Define.BossType.Blackout,
            Define.BossType.Twin
        };

        int[] normalScores = { 100, 240, 450, 720, 1050, 1450, 1950, 2600, 3400, 4300 };
        int[] bossScores = { 180, 360, 650, 960, 1350, 1850, 2450, 3200, 4100, 5200 };

        int stageId = 1;
        for (int round = 1; round <= Define.TOTAL_ROUNDS; round++)
        {
            Define.BossType bossType = bossCycle[(round - 1) % bossCycle.Length];

            loader.stages.Add(new Data.StageData
            {
                stageId = stageId++,
                round = round,
                stageType = Define.StageType.Normal,
                bossType = Define.BossType.None,
                commonPattern = Define.BossCommonPattern.None,
                targetScore = normalScores[round - 1],
                targetPrefabKey = "Target_Normal.prefab",
                bonusTime = 0f
            });

            loader.stages.Add(new Data.StageData
            {
                stageId = stageId++,
                round = round,
                stageType = Define.StageType.Boss,
                bossType = bossType,
                commonPattern = Define.BossCommonPattern.None,
                targetScore = bossScores[round - 1],
                targetPrefabKey = $"Target_Boss_{bossType}.prefab",
                bonusTime = 0f
            });
        }

        return loader.MakeDict();
    }

    public static Dictionary<int, Data.TargetZoneConfigData> CreateDefaultTargetZones()
    {
        Data.TargetZoneConfigDataLoader loader = new Data.TargetZoneConfigDataLoader();
        loader.zones.Add(new Data.TargetZoneConfigData { zoneIndex = 1, baseScore = 50, defaultRadius = 0.12f, defaultMultiplier = 1.0f });
        loader.zones.Add(new Data.TargetZoneConfigData { zoneIndex = 2, baseScore = 40, defaultRadius = 0.24f, defaultMultiplier = 1.0f });
        loader.zones.Add(new Data.TargetZoneConfigData { zoneIndex = 3, baseScore = 30, defaultRadius = 0.36f, defaultMultiplier = 1.0f });
        loader.zones.Add(new Data.TargetZoneConfigData { zoneIndex = 4, baseScore = 20, defaultRadius = 0.48f, defaultMultiplier = 1.0f });
        loader.zones.Add(new Data.TargetZoneConfigData { zoneIndex = 5, baseScore = 10, defaultRadius = 0.60f, defaultMultiplier = 1.0f });
        return loader.MakeDict();
    }

    public static Dictionary<Define.AxeType, Data.AxeData> CreateDefaultAxes()
    {
        Data.AxeDataLoader loader = new Data.AxeDataLoader();
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Basic, displayName = "기본 도끼", prefabKey = "Axe_Basic.prefab", hitScoreMultiplier = 1.0f, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Big, displayName = "큰 도끼", prefabKey = "Axe_Big.prefab", hitScoreMultiplier = Define.BIG_AXE_HIT_MULTIPLIER, requiresTwoHands = true, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Glass, displayName = "유리 도끼", prefabKey = "Axe_Glass.prefab", hitScoreMultiplier = Define.GLASS_AXE_HIT_MULTIPLIER, breaksOutsideInnerZones = true, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Magnet, displayName = "자석 도끼", prefabKey = "Axe_Magnet.prefab", hitScoreMultiplier = 1.0f, createsMagneticField = true, magneticFieldRadius = Define.MAGNET_DEFAULT_RADIUS, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Siamese, displayName = "샴 도끼", prefabKey = "Axe_Siamese.prefab", hitScoreMultiplier = 1.0f, bladeCount = 2, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Phantom, displayName = "환영 도끼", prefabKey = "Axe_Phantom.prefab", hitScoreMultiplier = 1.0f, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.DuckDoll, displayName = "오리 인형", prefabKey = "Axe_DuckDoll.prefab", hitScoreMultiplier = Define.DUCK_DOLL_HIT_MULTIPLIER, isInfiniteThrows = true, isReplacementWeapon = true, fixedTimeLimit = Define.DUCK_DOLL_FIXED_TIME });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.WizardRightHand, displayName = "마법사의 오른손", prefabKey = "Weapon_WizardRightHand.prefab", hitScoreMultiplier = 0.0f, isReplacementWeapon = true, dealsNoScore = true, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.WizardLeftHand, displayName = "마법사의 왼손", prefabKey = "Weapon_WizardLeftHand.prefab", hitScoreMultiplier = 0.0f, isReplacementWeapon = true, dealsNoScore = true, fixedTimeLimit = Define.SECONDS_PER_AXE });
        loader.axes.Add(new Data.AxeData { axeType = Define.AxeType.Lightning, displayName = "번개", prefabKey = "Weapon_Lightning.prefab", hitScoreMultiplier = 0.0f, isReplacementWeapon = true, dealsNoScore = true, fixedTimeLimit = Define.SECONDS_PER_AXE });
        return loader.MakeDict();
    }

    public static Dictionary<int, Data.UpgradeCardData> CreateDefaultUpgradeCards()
    {
        Data.UpgradeCardDataLoader loader = new Data.UpgradeCardDataLoader();

        // Zone Upgrades (5)
        loader.cards.Add(new Data.UpgradeCardData { cardId = 101, title = "N구역 기본 점수 +30", description = "과녁 구역 강화: N구역의 기본 점수가 30점 영구 상승합니다.", iconKey = "Icon_bullseye.sprite", category = Define.UpgradeCategory.ZoneUpgrade, zoneUpgradeType = Define.ZoneUpgradeType.BaseScorePlus30, intValue = Define.ZONE_UPGRADE_SCORE_BONUS });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 102, title = "N구역 배율 +0.5x", description = "과녁 구역 강화: N구역 적중 시 적용되는 점수 배율이 +0.5x 영구 상승합니다.", iconKey = "Icon_upgrade.sprite", category = Define.UpgradeCategory.ZoneUpgrade, zoneUpgradeType = Define.ZoneUpgradeType.MultiplierPlus05, floatValue = Define.ZONE_UPGRADE_MULTIPLIER_BONUS });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 103, title = "N구역 판정 범위 확장", description = "과녁 구역 강화: N구역의 면적(두께)이 영구 확장되어 맞추기 쉬워집니다.", iconKey = "Icon_expand.sprite", category = Define.UpgradeCategory.ZoneUpgrade, zoneUpgradeType = Define.ZoneUpgradeType.RangeExpand, floatValue = Define.ZONE_UPGRADE_RANGE_STEP });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 104, title = "+70점 황금 스티커", description = "과녁 구역 강화: N구역 내부에 +70점 황금 스티커를 영구 부착합니다. (구역 배율 적용)", iconKey = "Icon_star-medal.sprite", category = Define.UpgradeCategory.ZoneUpgrade, zoneUpgradeType = Define.ZoneUpgradeType.GoldenStickerPlus70, intValue = Define.GOLDEN_STICKER_SCORE });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 105, title = "모든 구역 기본 점수 +10×라운드", description = "모든 구역(1~5구역)의 기본 점수가 +10 × 현재 라운드 수만큼 영구 상승합니다.", iconKey = "Icon_plain-circle.sprite", category = Define.UpgradeCategory.ZoneUpgrade, zoneUpgradeType = Define.ZoneUpgradeType.AllZonesScorePerRound, intValue = Define.ALL_ZONES_ROUND_SCORE_STEP });

        // Axe & Replacement Weapon Upgrades (9)
        loader.cards.Add(new Data.UpgradeCardData { cardId = 201, title = "기본 도끼", description = "도끼 획득: 기본 도끼 1개를 슬롯에 추가합니다. (보유 한도 최대 10개)", iconKey = "Icon_wood-axe.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.AddBasicAxe, intValue = 1, floatValue = 1.0f });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 202, title = "큰 도끼", description = "도끼 획득: 양손 투척 전용 큰 도끼를 슬롯에 추가합니다. 적중 시 구역 점수의 x2 배율을 얻습니다.", iconKey = "Icon_battle-axe.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.AddBigAxe, intValue = 1, floatValue = Define.BIG_AXE_HIT_MULTIPLIER });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 203, title = "유리 도끼 +1", description = "도끼 획득: 유리 도끼 1개를 슬롯에 추가합니다. 1~2구역 외 적중·빗맞춤 시 영구 파괴되며, 적중 시 x4 배율을 얻습니다.", iconKey = "Icon_shattered-glass.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.AddGlassAxe, intValue = 1, floatValue = Define.GLASS_AXE_HIT_MULTIPLIER });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 204, title = "오리 인형 교체", description = "교체 무기: 기본 도끼 1개를 교체(없으면 보관함 보관)합니다. 첫 투척 후 7초 동안 무한 투척 가능하며 점수는 x0.1 배율로 적용됩니다.", iconKey = "Icon_rubber-duck.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.ReplaceDuckDoll, isReplacement = true, floatValue = Define.DUCK_DOLL_HIT_MULTIPLIER });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 205, title = "모든 도끼에 +10점", description = "도끼 강화: 보유한 모든 도끼 적중 점수에 +10 × (누적 획득 횟수)점을 영구 추가합니다.", iconKey = "Icon_anvil-impact.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.AllAxesBonusPlus10, intValue = Define.ALL_AXES_BONUS_STEP });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 206, title = "자석 도끼", description = "도끼 획득: 적중한 위치에 스테이지 종료까지 유지되는 자기장(중앙 구역 크기)을 생성하는 자석 도끼를 슬롯에 추가합니다.", iconKey = "Icon_magnet.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.AddMagnetAxe, intValue = 1, floatValue = Define.MAGNET_DEFAULT_RADIUS });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 207, title = "마법사의 오른손", description = "교체 무기: 기본 도끼 1개를 교체(없으면 보관함 보관)합니다. 꽂힌 도끼를 맞춘 뒤 원하는 과녁 구역으로 옮겨줍니다. (직접 점수 없음)", iconKey = "Icon_magic-palm.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.ReplaceWizardRightHand, isReplacement = true });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 208, title = "마법사의 왼손", description = "교체 무기: 기본 도끼 1개를 교체(없으면 보관함 보관)합니다. 해당 스테이지 동안 과녁 거리를 1/5만큼 앞으로 당겨옵니다. (직접 점수 없음)", iconKey = "Icon_magic-palm-left.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.ReplaceWizardLeftHand, isReplacement = true, floatValue = Define.WIZARD_LEFT_HAND_PULL_RATIO });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 209, title = "번개", description = "교체 무기: 기본 도끼 1개를 교체(없으면 보관함 보관)합니다. 적중 시 현재 과녁에 박힌 모든 도끼의 점수와 특수 효과를 한 번 더 적용합니다.", iconKey = "Icon_lightning-helix.sprite", category = Define.UpgradeCategory.AxeUpgrade, axeUpgradeType = Define.AxeUpgradeType.ReplaceLightning, isReplacement = true });

        // Boss Relics (8 - Global Pool with Meta Unlock Order)
        loader.cards.Add(new Data.UpgradeCardData { cardId = 301, title = "환영 도끼", description = "도끼를 던질 때마다 투명한 분신 도끼 1개가 함께 날아가 같은 구역을 한 번 더 타격합니다.", iconKey = "Icon_two-shadows.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.PhantomAxe, unlockedByDefault = true, unlockOrder = 0, intValue = 1, floatValue = 1.0f });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 302, title = "완벽한 반사경", description = "앞으로 모든 스테이지에서 1구역(중앙) 적중 시 인접한 2구역의 점수도 함께 합산됩니다.", iconKey = "Icon_mirror-mirror.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.PerfectReflector, unlockedByDefault = true, unlockOrder = 0, floatValue = 1.0f });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 303, title = "거울 방패", description = "점수 미달성 패배 시 1회 방어(발동 후 소모)하며, 현재 점수를 유지한 채 해당 스테이지(일반·보스 무관)를 다시 진행합니다.", iconKey = "Icon_shield-reflect.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.MirrorShield, unlockedByDefault = true, unlockOrder = 0, intValue = 1 });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 304, title = "제 손 아닌데요", description = "양손에 동시에 도끼를 쥐고 던질 수 있으며, 양손으로 각각 던진 도끼들이 같은 구역에 꽂히면 두 도끼 점수 합에 x2 배율이 적용됩니다.", iconKey = "Icon_double-shot.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.NotMyHands, unlockedByDefault = false, unlockOrder = 1, floatValue = Define.DUAL_HIT_MULTIPLIER });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 305, title = "황금 집게발", description = "과녁의 가장 바깥쪽 구역(4구역, 5구역)의 기본 점수가 1구역(중앙)과 동일한 50점으로 고정됩니다.", iconKey = "Icon_crab-claw.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.GoldenClaws, unlockedByDefault = false, unlockOrder = 2, intValue = 50 });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 306, title = "게걸음 가속", description = "직전 투척 후 3초 이내에 연속 투척할 때마다 콤보 배율(+0.3x씩 누적, 최대 +3.0x)이 적용됩니다.", iconKey = "Icon_sprint.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.CrabwalkAcceleration, unlockedByDefault = false, unlockOrder = 3, floatValue = Define.CRABWALK_COMBO_STEP });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 307, title = "샴 도끼", description = "보유 중인 도끼류 1개를 Y자 모양(날 2개)으로 변형합니다. 두 날이 꽂힌 위치를 각각 점수 판정하여 합산합니다.", iconKey = "Icon_double-axe.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.SiameseAxe, unlockedByDefault = false, unlockOrder = 4, intValue = 2, floatValue = 1.0f });
        loader.cards.Add(new Data.UpgradeCardData { cardId = 308, title = "복사기", description = "보유 중인 도끼, 교체 무기 또는 보스 유물 중 1개를 복제합니다.", iconKey = "Icon_copy.sprite", category = Define.UpgradeCategory.BossRelic, bossRelicType = Define.BossRelicType.Copier, unlockedByDefault = false, unlockOrder = 5, intValue = 1 });

        return loader.MakeDict();
    }

    public static Dictionary<Define.BossType, Data.BossData> CreateDefaultBosses()
    {
        Data.BossDataLoader loader = new Data.BossDataLoader();
        loader.bosses.Add(new Data.BossData
        {
            bossType = Define.BossType.Mirror,
            displayName = "거울 과녁",
            prefabKey = "Target_Boss_Mirror.prefab",
            gimmickInterval = Define.MIRROR_BOSS_CYCLE_INTERVAL,
            telegraphDuration = Define.MIRROR_BOSS_TELEGRAPH_TIME,
            phase2GimmickInterval = Define.MIRROR_BOSS_PHASE2_CYCLE_INTERVAL,
            phase2TelegraphDuration = Define.MIRROR_BOSS_PHASE2_TELEGRAPH_TIME,
            targetCount = 1,
            phase2TargetCount = 1,
            trapStickerCount = 1,
            gooseCount = Define.GOOSE_PATTERN_COUNT
        });
        loader.bosses.Add(new Data.BossData
        {
            bossType = Define.BossType.Crab,
            displayName = "게 과녁",
            prefabKey = "Target_Boss_Crab.prefab",
            moveSpeed = 2.5f,
            moveRange = 2.0f,
            phase2MoveSpeedMultiplier = Define.CRAB_BOSS_PHASE2_SPEED_MULTIPLIER,
            targetCount = 1,
            phase2TargetCount = 1,
            trapStickerCount = 1,
            gooseCount = Define.GOOSE_PATTERN_COUNT
        });
        loader.bosses.Add(new Data.BossData
        {
            bossType = Define.BossType.Tilted,
            displayName = "누운 과녁",
            prefabKey = "Target_Boss_Tilted.prefab",
            tiltAngle = Define.TILTED_BOSS_ANGLE,
            phase2TiltAngle = Define.TILTED_BOSS_PHASE2_ANGLE,
            targetCount = 1,
            phase2TargetCount = 1,
            trapStickerCount = 1,
            gooseCount = Define.GOOSE_PATTERN_COUNT
        });
        loader.bosses.Add(new Data.BossData
        {
            bossType = Define.BossType.Blackout,
            displayName = "암전 과녁",
            prefabKey = "Target_Boss_Blackout.prefab",
            blackoutDelay = Define.BLACKOUT_BOSS_DELAY,
            phase2BlackoutDelay = Define.BLACKOUT_BOSS_PHASE2_DELAY,
            targetCount = 1,
            phase2TargetCount = 1,
            trapStickerCount = 1,
            gooseCount = Define.GOOSE_PATTERN_COUNT
        });
        loader.bosses.Add(new Data.BossData
        {
            bossType = Define.BossType.Twin,
            displayName = "쌍둥이 과녁",
            prefabKey = "Target_Boss_Twin.prefab",
            targetCount = 2,
            phase2TargetCount = Define.TWIN_BOSS_PHASE2_TARGET_COUNT,
            trapStickerCount = 1,
            gooseCount = Define.GOOSE_PATTERN_COUNT
        });
        return loader.MakeDict();
    }
}
