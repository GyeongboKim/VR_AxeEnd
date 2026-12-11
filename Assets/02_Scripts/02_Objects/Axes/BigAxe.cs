using UnityEngine;

public class BigAxe : AxeBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.Big;
    public override bool RequiresTwoHands => true;

    public override float PhysicalMass => 1.85f;
    public override Vector3 CenterOfMassLocalOffset => new Vector3(0f, 0.125f, 0.030f);
    public override Vector3 HandGripLocalOffset => new Vector3(0f, 0.175f, 0.018f);

    protected override Vector3 BladeEmbedLocalPoint => new Vector3(0f, 0.15f, 0.16f);
    protected override Vector3 HandleEmbedLocalPoint => new Vector3(0f, -0.28f, 0.0f);
    protected override Vector3 BladeEdgeTopLocal => BladeEmbedLocalPoint + new Vector3(0f, 0.085f, -0.008f);
    protected override Vector3 BladeEdgeBottomLocal => BladeEmbedLocalPoint + new Vector3(0f, -0.085f, -0.012f);
}
