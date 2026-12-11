using System;
using UnityEngine;

[Serializable]
public struct BladeContactInfo
{
    public Vector3 WorldPoint;
    public Define.StickerHitFlags Stickers;

    public BladeContactInfo(Vector3 worldPoint, Define.StickerHitFlags stickers = Define.StickerHitFlags.None)
    {
        WorldPoint = worldPoint;
        Stickers = stickers;
    }

    public bool HasGoldenSticker => (Stickers & Define.StickerHitFlags.GoldenBonus) != 0;
    public bool HasTrapSticker => (Stickers & Define.StickerHitFlags.Trap) != 0;
}

[Serializable]
public struct BladeHitResult
{
    public Vector3 WorldPoint;
    public Define.TargetZone Zone;
    public Define.StickerHitFlags Stickers;

    public BladeHitResult(
        Vector3 worldPoint,
        Define.TargetZone zone,
        Define.StickerHitFlags stickers = Define.StickerHitFlags.None)
    {
        WorldPoint = worldPoint;
        Zone = zone;
        Stickers = stickers;
    }

    public BladeHitResult(BladeContactInfo contact, Define.TargetZone zone)
    {
        WorldPoint = contact.WorldPoint;
        Zone = zone;
        Stickers = contact.Stickers;
    }

    public bool HasGoldenSticker => (Stickers & Define.StickerHitFlags.GoldenBonus) != 0;
    public bool HasTrapSticker => (Stickers & Define.StickerHitFlags.Trap) != 0;
    public bool IsHit => Zone != Define.TargetZone.Miss;
}

[Serializable]
public struct AxeStuckInfo
{
    public TargetBase Target;
    public BladeHitResult PrimaryBlade;

    public AxeStuckInfo(TargetBase target, BladeHitResult primaryBlade)
    {
        Target = target;
        PrimaryBlade = primaryBlade;
    }

    public Define.TargetZone PrimaryZone => PrimaryBlade.Zone;
    public bool IsValid => Target != null && PrimaryBlade.IsHit;
}
