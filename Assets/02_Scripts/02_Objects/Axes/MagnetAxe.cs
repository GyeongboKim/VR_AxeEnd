using UnityEngine;

public class MagnetAxe : AxeBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.Magnet;
    public override float PhysicalMass => 1.15f;

    public float MagneticFieldRadius => AxeData != null && AxeData.magneticFieldRadius > 0f
        ? AxeData.magneticFieldRadius
        : Define.MAGNET_DEFAULT_RADIUS;

    MagneticFieldZone _activeField;

    public override void OnStickToTarget(Transform targetTransform, Vector3 hitPoint, Define.TargetZone zone)
    {
        base.OnStickToTarget(targetTransform, hitPoint, zone);

        float zone1Radius = StuckInfo.Target != null
            ? StuckInfo.Target.GetZoneOuterRadius(Define.TargetZone.Zone1)
            : MagneticFieldRadius;
        float effectiveRadius = Mathf.Max(MagneticFieldRadius, zone1Radius);

        if (_activeField == null && Managers.Object != null)
            _activeField = Managers.Object.SpawnMagneticField(targetTransform, hitPoint, effectiveRadius, this);
    }

    public override void OnLightningReapplied()
    {
        if (_activeField != null)
        {
            _activeField.BoostField();
            return;
        }

        if (Managers.Object != null && StuckInfo.IsValid)
        {
            float zone1Radius = StuckInfo.Target.GetZoneOuterRadius(Define.TargetZone.Zone1);
            float effectiveRadius = Mathf.Max(MagneticFieldRadius, zone1Radius);
            _activeField = Managers.Object.SpawnMagneticField(
                StuckInfo.Target.TargetCenter,
                StuckInfo.PrimaryBlade.WorldPoint,
                effectiveRadius,
                this);
        }
    }

    protected override void ResetState()
    {
        base.ResetState();
        _activeField = null;
    }
}
