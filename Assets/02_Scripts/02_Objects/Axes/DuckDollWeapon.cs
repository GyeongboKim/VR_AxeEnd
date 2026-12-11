using UnityEngine;

public class DuckDollWeapon : AxeBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.DuckDoll;
    public override bool AllowsInfiniteThrows => true;

    public override float PhysicalMass => 0.28f;
    public override Vector3 CenterOfMassLocalOffset => Vector3.zero;
    public override Vector3 HandGripLocalOffset => new Vector3(0f, 0.02f, 0.02f);
    public override Quaternion HandGripLocalRotation => Quaternion.identity;
    public override bool RequiresBladeAlignmentToStick => false;

    protected override Vector3 BladeEmbedLocalPoint => new Vector3(0f, 0.01f, 0.04f);
    protected override bool CanStickHandleFirst => false;
}
