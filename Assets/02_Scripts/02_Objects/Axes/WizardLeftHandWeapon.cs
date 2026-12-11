using UnityEngine;

public class WizardLeftHandWeapon : SpecialWeaponBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.WizardLeftHand;

    protected override int ExecuteSpecialHit(TargetBase target, BladeHitResult hitResult)
    {
        Transform playerTf = TargetBase.GetPlayerHeadOrCameraTransform();
        TargetBase[] allTargets = FindObjectsByType<TargetBase>();
        for (int i = 0; i < allTargets.Length; i++)
        {
            if (allTargets[i] != null)
                allTargets[i].PullCloserToward(playerTf, Define.WIZARD_LEFT_HAND_PULL_RATIO);
        }

        Managers.Game?.RegisterTargetPullByWizardLeftHand();
        TargetBase.RaiseSpecialActionFeedback("마법사의 왼손! 과녁 거리 1/5 당김", new Color(0.55f, 0.85f, 1f));
        return 0;
    }
}
