using System.Collections.Generic;
using UnityEngine;

public class WizardRightHandWeapon : SpecialWeaponBase
{
    public override Define.AxeType DefaultAxeType => Define.AxeType.WizardRightHand;

    public static WizardRightHandWeapon ActiveSelector { get; private set; }
    public static bool IsAwaitingZoneSelection => ActiveSelector != null && ActiveSelector._isSelectingZone;

    [SerializeField] float _stuckAxeSearchRadius = 0.45f;

    AxeBase _selectedStuckAxe;
    TargetBase _sourceTarget;
    bool _isSelectingZone;
    int _selectionStartFrame = -1;

    public override int ResolveHitOnTarget(
        TargetBase target,
        BladeContactInfo contact,
        bool isDualSimultaneousHit = false)
    {
        if (target == null)
            return 0;

        Define.TargetZone hitZone = target.EvaluateZone(contact.WorldPoint);
        if (target.TryHandleBossGimmick(this, contact.WorldPoint, hitZone))
            return 0;

        AxeBase stuckAxe = FindClosestStuckAxe(target, contact.WorldPoint, _stuckAxeSearchRadius);
        if (stuckAxe == null)
        {
            TargetBase.RaiseSpecialActionFeedback("마법사의 오른손: 꽂힌 도끼를 맞추지 못했습니다!", new Color(0.85f, 0.7f, 1f));
            ResolveSpecialHitAndDespawn();
            return 0;
        }

        BeginZoneSelection(target, stuckAxe);
        return 0;
    }

    protected override int ExecuteSpecialHit(TargetBase target, BladeHitResult hitResult)
    {
        return 0;
    }

    void OnTriggerEnter(Collider other)
    {
        if (State != Define.AxeState.Thrown || _isSelectingZone || other == null)
            return;

        AxeBase hitAxe = other.GetComponentInParent<AxeBase>();
        if (hitAxe == null || hitAxe == this || hitAxe.State != Define.AxeState.Stuck)
            return;

        TargetBase host = hitAxe.StuckInfo.Target != null
            ? hitAxe.StuckInfo.Target
            : (Managers.Object != null ? Managers.Object.CurrentTarget : null);
        if (host == null)
            return;

        if (host.TryHandleBossGimmick(this, hitAxe.transform.position, hitAxe.StuckInfo.PrimaryZone))
            return;

        BeginZoneSelection(host, hitAxe);
    }

    public static bool TryConfirmZoneSelectionByRay(Ray ray, bool ignoreSameFrameGuard = false)
    {
        if (!IsAwaitingZoneSelection)
            return false;

        if (!ignoreSameFrameGuard && Time.frameCount == ActiveSelector._selectionStartFrame)
            return false;

        RaycastHit[] hits = Physics.RaycastAll(ray, 20f, ~0, QueryTriggerInteraction.Ignore);
        if (hits != null && hits.Length > 0)
        {
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length; i++)
            {
                TargetBase hitTarget = hits[i].collider != null
                    ? hits[i].collider.GetComponentInParent<TargetBase>()
                    : null;
                if (hitTarget == null)
                    continue;

                Define.TargetZone zone = hitTarget.EvaluateZone(hits[i].point);
                if (zone == Define.TargetZone.Miss)
                {
                    Vector3 local = hitTarget.TargetCenter.InverseTransformPoint(hits[i].point);
                    float radial = new Vector2(local.x, local.y).magnitude;
                    float outerR = hitTarget.GetZoneOuterRadius(Define.TargetZone.Zone5);
                    if (radial <= outerR * 1.15f)
                        zone = Define.TargetZone.Zone5;
                    else
                        return false;
                }

                ActiveSelector.CompleteRelocation(hitTarget, hits[i].point, zone);
                return true;
            }
        }

        TargetBase fallbackTarget = ActiveSelector._sourceTarget;
        if (fallbackTarget != null && fallbackTarget.TargetCenter != null)
        {
            Transform center = fallbackTarget.TargetCenter;
            Plane targetPlane = new Plane(center.forward, center.position);
            if (targetPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                Vector3 planePoint = ray.GetPoint(enter);
                Define.TargetZone zone = fallbackTarget.EvaluateZone(planePoint);
                if (zone != Define.TargetZone.Miss)
                {
                    ActiveSelector.CompleteRelocation(fallbackTarget, planePoint, zone);
                    return true;
                }
            }
        }

        return false;
    }

    public static bool TryConfirmZoneSelectionByZone(Define.TargetZone zone, TargetBase explicitTarget = null)
    {
        if (!IsAwaitingZoneSelection || zone == Define.TargetZone.Miss)
            return false;

        TargetBase destTarget = explicitTarget != null ? explicitTarget : ActiveSelector._sourceTarget;
        if (destTarget == null || destTarget.TargetCenter == null)
            return false;

        float innerR = zone == Define.TargetZone.Zone1
            ? 0f
            : destTarget.GetZoneOuterRadius((Define.TargetZone)((int)zone - 1));
        float outerR = destTarget.GetZoneOuterRadius(zone);
        float midR = (innerR + outerR) * 0.5f;

        float angle = 0f;
        if (ActiveSelector._selectedStuckAxe != null)
        {
            Vector3 local = destTarget.TargetCenter.InverseTransformPoint(ActiveSelector._selectedStuckAxe.transform.position);
            if (new Vector2(local.x, local.y).sqrMagnitude > 0.0001f)
                angle = Mathf.Atan2(local.y, local.x);
        }

        Vector3 destWorld = destTarget.TargetCenter.TransformPoint(new Vector3(Mathf.Cos(angle) * midR, Mathf.Sin(angle) * midR, 0f));
        ActiveSelector.CompleteRelocation(destTarget, destWorld, zone);
        return true;
    }

    public void CancelSelectionAndResolve()
    {
        ReleaseSelectionState();
        if (State != Define.AxeState.Resolved)
            ResolveSpecialHitAndDespawn();
    }

    void BeginZoneSelection(TargetBase target, AxeBase stuckAxe)
    {
        if (ActiveSelector != null && ActiveSelector != this)
            ActiveSelector.CancelSelectionAndResolve();

        _sourceTarget = target;
        _selectedStuckAxe = stuckAxe;
        _isSelectingZone = true;
        _selectionStartFrame = Time.frameCount;
        ActiveSelector = this;

        if (Rb != null)
        {
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            Rb.isKinematic = true;
        }

        SetCollidersEnabled(false);
        if (target != null && target.TargetCenter != null)
        {
            transform.SetParent(target.TargetCenter, true);
            transform.position = stuckAxe.transform.position - target.TargetCenter.forward * 0.12f;
        }

        Managers.Game?.SetWeaponTimerPaused(true);
        TargetBase.RaiseSpecialActionFeedback("마법사의 오른손! 옮길 과녁 구역을 조준하고 트리거(클릭/1~5)!", new Color(0.82f, 0.58f, 1f));
    }

    void CompleteRelocation(TargetBase destTarget, Vector3 destWorldPoint, Define.TargetZone destZone)
    {
        if (_selectedStuckAxe != null && _selectedStuckAxe.State == Define.AxeState.Stuck && destTarget != null)
        {
            TargetBase oldTarget = _selectedStuckAxe.StuckInfo.Target;
            Define.TargetZone oldZone = _selectedStuckAxe.StuckInfo.PrimaryZone;

            _selectedStuckAxe.OnRelocatedOnTarget(destTarget.TargetCenter, destWorldPoint, destZone);

            if (Managers.Game != null && destTarget.BossType == Define.BossType.Twin && destTarget.TwinTargetIndex >= 0)
            {
                int newScore = Managers.Game.CalculateHitScore(_selectedStuckAxe.StuckInfo.PrimaryBlade, _selectedStuckAxe.AxeType);
                Managers.Game.RelocateUnmatchedTwinHit(
                    oldTarget != null ? oldTarget.TwinTargetIndex : -1,
                    oldZone,
                    destTarget.TwinTargetIndex,
                    destZone,
                    newScore);
            }

            TargetBase.RaiseSpecialActionFeedback($"마법사의 오른손! 도끼를 {(int)destZone}구역으로 이동!", new Color(0.75f, 0.55f, 1f));
        }

        ReleaseSelectionState();
        ResolveSpecialHitAndDespawn();
    }

    AxeBase FindClosestStuckAxe(TargetBase target, Vector3 worldHitPoint, float maxRadius)
    {
        AxeBase bestAxe = null;
        float bestDist = maxRadius;

        IEnumerable<AxeBase> candidates = Managers.Object != null && Managers.Object.ActiveAxes.Count > 0
            ? (IEnumerable<AxeBase>)Managers.Object.ActiveAxes
            : FindObjectsByType<AxeBase>();

        foreach (AxeBase candidate in candidates)
        {
            if (candidate == null || candidate == this || candidate.State != Define.AxeState.Stuck)
                continue;

            if (target != null && candidate.StuckInfo.Target != null && candidate.StuckInfo.Target != target)
                continue;

            float dPos = Vector3.Distance(worldHitPoint, candidate.transform.position);
            float dBlade = candidate.StuckInfo.IsValid
                ? Vector3.Distance(worldHitPoint, candidate.StuckInfo.PrimaryBlade.WorldPoint)
                : dPos;
            float dist = Mathf.Min(dPos, dBlade);

            if (dist <= bestDist)
            {
                bestDist = dist;
                bestAxe = candidate;
            }
        }

        return bestAxe;
    }

    void ReleaseSelectionState()
    {
        bool wasSelecting = _isSelectingZone || ActiveSelector == this;
        _isSelectingZone = false;
        _selectedStuckAxe = null;
        _sourceTarget = null;
        _selectionStartFrame = -1;

        if (ActiveSelector == this)
            ActiveSelector = null;

        if (wasSelecting)
            Managers.Game?.SetWeaponTimerPaused(false);
    }

    void OnDisable()
    {
        ReleaseSelectionState();
    }

    protected override void ResetState()
    {
        ReleaseSelectionState();
        base.ResetState();
    }
}
