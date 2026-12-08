using System;
using System.Collections.Generic;

namespace Data
{
    #region StageData
    [Serializable]
    public class StageData
    {
        public int stageId;
        public int round;
        public Define.StageType stageType = Define.StageType.Normal;
        public Define.BossType bossType = Define.BossType.None;
        public Define.BossCommonPattern commonPattern = Define.BossCommonPattern.None;
        public int targetScore;
        public string targetPrefabKey;
        public float bonusTime;
    }

    [Serializable]
    public class StageDataLoader : ILoader<int, StageData>
    {
        public List<StageData> stages = new List<StageData>();

        public Dictionary<int, StageData> MakeDict()
        {
            Dictionary<int, StageData> dict = new Dictionary<int, StageData>();
            foreach (StageData stage in stages)
            {
                dict[stage.stageId] = stage;
            }
            return dict;
        }
    }
    #endregion

    #region TargetZoneConfigData
    [Serializable]
    public class TargetZoneConfigData
    {
        public int zoneIndex;
        public int baseScore;
        public float defaultRadius;
        public float defaultMultiplier = 1.0f;
    }

    [Serializable]
    public class TargetZoneConfigDataLoader : ILoader<int, TargetZoneConfigData>
    {
        public List<TargetZoneConfigData> zones = new List<TargetZoneConfigData>();

        public Dictionary<int, TargetZoneConfigData> MakeDict()
        {
            Dictionary<int, TargetZoneConfigData> dict = new Dictionary<int, TargetZoneConfigData>();
            foreach (TargetZoneConfigData zone in zones)
            {
                dict[zone.zoneIndex] = zone;
            }
            return dict;
        }
    }
    #endregion

    #region AxeData
    [Serializable]
    public class AxeData
    {
        public Define.AxeType axeType = Define.AxeType.Basic;
        public string displayName;
        public string prefabKey;
        public float hitScoreMultiplier = 1.0f;
        public bool requiresTwoHands;
        public bool breaksOutsideInnerZones;
        public bool isInfiniteThrows;
        public bool isReplacementWeapon;
        public bool dealsNoScore;
        public bool createsMagneticField;
        public float magneticFieldRadius;
        public int bladeCount = 1;
        public float fixedTimeLimit = Define.SECONDS_PER_AXE;
    }

    [Serializable]
    public class AxeDataLoader : ILoader<Define.AxeType, AxeData>
    {
        public List<AxeData> axes = new List<AxeData>();

        public Dictionary<Define.AxeType, AxeData> MakeDict()
        {
            Dictionary<Define.AxeType, AxeData> dict = new Dictionary<Define.AxeType, AxeData>();
            foreach (AxeData axe in axes)
            {
                dict[axe.axeType] = axe;
            }
            return dict;
        }
    }
    #endregion

    #region UpgradeCardData
    [Serializable]
    public class UpgradeCardData
    {
        public int cardId;
        public string title;
        public string description;
        public string iconKey;
        public Define.UpgradeCategory category = Define.UpgradeCategory.ZoneUpgrade;
        public Define.ZoneUpgradeType zoneUpgradeType = Define.ZoneUpgradeType.None;
        public Define.AxeUpgradeType axeUpgradeType = Define.AxeUpgradeType.None;
        public Define.BossRelicType bossRelicType = Define.BossRelicType.None;
        public bool isReplacement;
        public bool unlockedByDefault = true;
        public int unlockOrder;
        public int intValue;
        public float floatValue;
    }

    [Serializable]
    public class UpgradeCardDataLoader : ILoader<int, UpgradeCardData>
    {
        public List<UpgradeCardData> cards = new List<UpgradeCardData>();

        public Dictionary<int, UpgradeCardData> MakeDict()
        {
            Dictionary<int, UpgradeCardData> dict = new Dictionary<int, UpgradeCardData>();
            foreach (UpgradeCardData card in cards)
            {
                dict[card.cardId] = card;
            }
            return dict;
        }
    }
    #endregion

    #region BossData
    [Serializable]
    public class BossData
    {
        public Define.BossType bossType = Define.BossType.None;
        public string displayName;
        public string prefabKey;
        public float gimmickInterval;
        public float telegraphDuration;
        public float moveSpeed;
        public float moveRange;
        public float tiltAngle;
        public float blackoutDelay;
        public int targetCount = 1;
        public float phase2GimmickInterval;
        public float phase2TelegraphDuration;
        public float phase2MoveSpeedMultiplier = 1.0f;
        public float phase2TiltAngle;
        public float phase2BlackoutDelay;
        public int phase2TargetCount = 1;
        public int trapStickerCount = 1;
        public int gooseCount = Define.GOOSE_PATTERN_COUNT;
    }

    [Serializable]
    public class BossDataLoader : ILoader<Define.BossType, BossData>
    {
        public List<BossData> bosses = new List<BossData>();

        public Dictionary<Define.BossType, BossData> MakeDict()
        {
            Dictionary<Define.BossType, BossData> dict = new Dictionary<Define.BossType, BossData>();
            foreach (BossData boss in bosses)
            {
                dict[boss.bossType] = boss;
            }
            return dict;
        }
    }
    #endregion
}
