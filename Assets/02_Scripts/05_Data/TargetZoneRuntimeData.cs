using System;
using UnityEngine;

[Serializable]
public class TargetZoneRuntimeData
{
    public Define.TargetZone Zone;
    public int InitialBaseScore;
    public int BaseScore;
    public float ScoreMultiplier = 1.0f;
    public float RangeScale = 1.0f;
    public float BaseRadius = 0.12f;
    public int GoldenStickerCount;
    public bool HasTrapSticker;
    public bool BaseScoreFixedToCenter;

    public int AddedBaseBonus => BaseScore - InitialBaseScore;

    public void Reset(Data.TargetZoneConfigData config)
    {
        if (config == null)
            return;

        Zone = (Define.TargetZone)Mathf.Clamp(config.zoneIndex, 1, Define.TARGET_ZONE_COUNT);
        InitialBaseScore = config.baseScore;
        BaseScore = config.baseScore;
        ScoreMultiplier = config.defaultMultiplier > 0f ? config.defaultMultiplier : 1.0f;
        RangeScale = 1.0f;
        BaseRadius = config.defaultRadius > 0f ? config.defaultRadius : 0.12f * (int)Zone;
        GoldenStickerCount = 0;
        HasTrapSticker = false;
        BaseScoreFixedToCenter = false;
    }

    public int GetEffectiveBaseScore(int centerZoneBaseScore, bool invertUpgradeBonus = false)
    {
        if (invertUpgradeBonus)
        {
            int rawBase = BaseScoreFixedToCenter ? 50 : InitialBaseScore;
            return rawBase - AddedBaseBonus;
        }

        // GoldenClaws relic fixes Zone 4 & 5 base score to 50 (matching Zone 1 base score).
        if (BaseScoreFixedToCenter)
            return 50;

        return BaseScore;
    }

    public float GetEffectiveRadius()
    {
        return BaseRadius * RangeScale;
    }
}
