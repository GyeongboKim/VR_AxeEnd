using UnityEngine;

public class TargetSticker : MonoBehaviour
{
    [SerializeField] Define.StickerType _stickerType = Define.StickerType.GoldenBonus;
    [SerializeField] Define.TargetZone _assignedZone = Define.TargetZone.Zone1;

    public Define.StickerType StickerType
    {
        get => _stickerType;
        set => _stickerType = value;
    }

    public Define.TargetZone AssignedZone
    {
        get => _assignedZone;
        set => _assignedZone = value;
    }

    public void Setup(Define.StickerType stickerType, Define.TargetZone assignedZone)
    {
        _stickerType = stickerType;
        _assignedZone = assignedZone;
    }
}
