using System.Collections.Generic;
using UnityEngine;

public class ObjectManager : Singleton<ObjectManager>
{
    public VRPlayerRig PlayerRig { get; private set; }
    public TargetBase CurrentTarget => _activeTargets.Count > 0 ? _activeTargets[0] : null;
    public IReadOnlyList<TargetBase> ActiveTargets => _activeTargets;
    public HashSet<AxeBase> ActiveAxes { get; } = new HashSet<AxeBase>();
    public HashSet<MagneticFieldZone> ActiveMagneticFields { get; } = new HashSet<MagneticFieldZone>();
    public List<GooseObstacle> ActiveGeese { get; } = new List<GooseObstacle>();

    readonly List<TargetBase> _activeTargets = new List<TargetBase>();

    public void RegisterPlayerRig(VRPlayerRig rig)
    {
        if (rig != null)
            PlayerRig = rig;
    }

    public void UnregisterPlayerRig(VRPlayerRig rig)
    {
        if (PlayerRig == rig)
            PlayerRig = null;
    }

    public AxeBase SpawnAxe(Define.AxeType axeType, Vector3 position, Quaternion rotation, Transform parent = null)
    {
        Data.AxeData axeData = null;
        string prefabKey = "Axe_Basic.prefab";

        if (Managers.Data != null && Managers.Data.AxeDict.TryGetValue(axeType, out axeData) && !string.IsNullOrEmpty(axeData.prefabKey))
            prefabKey = axeData.prefabKey;

        GameObject go = Managers.Resource.Load<GameObject>(prefabKey) != null
            ? Managers.Resource.Instantiate(prefabKey, position, rotation, parent, pooling: true)
            : null;

        if (go == null && prefabKey != "Axe_Basic.prefab" && Managers.Resource.Load<GameObject>("Axe_Basic.prefab") != null)
            go = Managers.Resource.Instantiate("Axe_Basic.prefab", position, rotation, parent, pooling: true);

        if (go == null)
            return null;

        AxeBase axe = AxeFactory.EnsureAxeComponent(go, axeType);
        axe.Init();
        if (axeData != null)
            axe.SetInfo(axeData);
        else
            axe.SetAxeTypeFallback(axeType);

        foreach (AxeBase existing in ActiveAxes)
        {
            if (existing != null && existing != axe)
                axe.IgnoreCollisionsWith(existing);
        }

        ActiveAxes.Add(axe);
        return axe;
    }

    public void DespawnAxe(AxeBase axe)
    {
        if (axe == null)
            return;

        ActiveAxes.Remove(axe);
        Managers.Resource.Destroy(axe.gameObject);
    }

    public void ClearAxes()
    {
        ClearMagneticFields();

        List<AxeBase> axesToRemove = new List<AxeBase>(ActiveAxes);
        for (int i = 0; i < axesToRemove.Count; i++)
            DespawnAxe(axesToRemove[i]);

        ActiveAxes.Clear();
    }

    public MagneticFieldZone SpawnMagneticField(Transform targetCenter, Vector3 worldHitPoint, float radius, AxeBase sourceAxe)
    {
        GameObject fieldGo = new GameObject("MagneticFieldZone");
        MagneticFieldZone zone = fieldGo.AddComponent<MagneticFieldZone>();
        zone.Setup(targetCenter, worldHitPoint, radius, sourceAxe);
        ActiveMagneticFields.Add(zone);
        return zone;
    }

    public void ClearMagneticFields()
    {
        foreach (MagneticFieldZone field in ActiveMagneticFields)
        {
            if (field == null)
                continue;

            if (Application.isPlaying)
                Object.Destroy(field.gameObject);
            else
                Object.DestroyImmediate(field.gameObject);
        }

        ActiveMagneticFields.Clear();
    }

    public GooseObstacle SpawnGoose(Vector3 position, Quaternion rotation)
    {
        GameObject go = Managers.Resource.Load<GameObject>("Obstacle_Goose.prefab") != null
            ? Managers.Resource.Instantiate("Obstacle_Goose.prefab", position, rotation, null, pooling: false)
            : null;

        if (go == null)
        {
            go = new GameObject("Obstacle_Goose");
            go.transform.SetPositionAndRotation(position, rotation);
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.55f, 0.25f, 0.45f);
        }

        GooseObstacle goose = Utils.GetOrAddComponent<GooseObstacle>(go);
        goose.Init();
        ActiveGeese.Add(goose);
        return goose;
    }

    public void RespawnDefeatedGeese()
    {
        for (int i = 0; i < ActiveGeese.Count; i++)
        {
            GooseObstacle goose = ActiveGeese[i];
            if (goose != null && !goose.IsAlive)
                goose.Respawn();
        }
    }

    public void ClearGeese()
    {
        for (int i = 0; i < ActiveGeese.Count; i++)
        {
            GooseObstacle goose = ActiveGeese[i];
            if (goose == null)
                continue;

            if (Application.isPlaying)
                Managers.Resource.Destroy(goose.gameObject);
            else
                Object.DestroyImmediate(goose.gameObject);
        }

        ActiveGeese.Clear();
    }

    public T SpawnTarget<T>(string prefabKey, Vector3 position, Quaternion rotation) where T : TargetBase
    {
        DespawnAllTargets();

        GameObject go = Managers.Resource.Instantiate(prefabKey, position, rotation, null, pooling: false);
        if (go == null)
            return null;

        T target = Utils.GetOrAddComponent<T>(go);
        _activeTargets.Add(target);
        target.Init();

        if (Managers.Game != null)
            target.ApplyZoneSpecs(Managers.Game.ZoneSpecs);

        target.OnStageStart();
        return target;
    }

    public TargetBase SpawnTargetForStage(
        string prefabKey,
        Vector3 position,
        Quaternion rotation,
        Define.StageType stageType,
        Define.BossType bossType,
        int twinIndex = -1,
        bool clearExisting = true)
    {
        if (clearExisting)
            DespawnAllTargets();

        GameObject go = !string.IsNullOrEmpty(prefabKey) && Managers.Resource.Load<GameObject>(prefabKey) != null
            ? Managers.Resource.Instantiate(prefabKey, position, rotation, null, pooling: false)
            : null;

        if (go == null && prefabKey != "Target_Normal.prefab" && Managers.Resource.Load<GameObject>("Target_Normal.prefab") != null)
            go = Managers.Resource.Instantiate("Target_Normal.prefab", position, rotation, null, pooling: false);

        if (go == null)
        {
            go = new GameObject($"Target_{bossType}");
            go.transform.SetPositionAndRotation(position, rotation);
            GameObject center = new GameObject("TargetCenter");
            center.transform.SetParent(go.transform, false);
            center.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            BoxCollider col = center.AddComponent<BoxCollider>();
            col.size = new Vector3(1.2f, 1.2f, 0.16f);
            col.center = new Vector3(0f, 0f, 0.07f);
            go.AddComponent<TargetBase>();
        }

        TargetBase target = TargetFactory.EnsureTargetComponent(go, stageType, bossType);
        target.SetTwinTargetIndex(twinIndex);
        _activeTargets.Add(target);
        target.Init();

        if (Managers.Game != null)
            target.ApplyZoneSpecs(Managers.Game.ZoneSpecs);

        target.OnStageStart();
        return target;
    }

    public void DespawnAllTargets()
    {
        ClearMagneticFields();

        for (int i = 0; i < _activeTargets.Count; i++)
        {
            TargetBase target = _activeTargets[i];
            if (target == null)
                continue;

            target.OnStageEnd();
            if (Application.isPlaying)
                Managers.Resource.Destroy(target.gameObject);
            else
                Object.DestroyImmediate(target.gameObject);
        }

        _activeTargets.Clear();
    }

    public void DespawnCurrentTarget()
    {
        DespawnAllTargets();
    }

    public GameObject SpawnEffect(string prefabKey, Vector3 position, Quaternion rotation, bool pooling = true)
    {
        return Managers.Resource.Instantiate(prefabKey, position, rotation, null, pooling);
    }

    public void Clear()
    {
        ClearAxes();
        ClearGeese();
        DespawnAllTargets();
        PlayerRig = null;
    }
}
