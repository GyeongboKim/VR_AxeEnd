using System.Collections.Generic;
using UnityEngine;

public class ObjectManager : Singleton<ObjectManager>
{
    public VRPlayerRig PlayerRig { get; private set; }
    public TargetBase CurrentTarget { get; private set; }
    public HashSet<AxeBase> ActiveAxes { get; } = new HashSet<AxeBase>();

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

        AxeBase axe = Utils.GetOrAddComponent<AxeBase>(go);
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
        List<AxeBase> axesToRemove = new List<AxeBase>(ActiveAxes);
        for (int i = 0; i < axesToRemove.Count; i++)
            DespawnAxe(axesToRemove[i]);

        ActiveAxes.Clear();
    }

    public T SpawnTarget<T>(string prefabKey, Vector3 position, Quaternion rotation) where T : TargetBase
    {
        DespawnCurrentTarget();

        GameObject go = Managers.Resource.Instantiate(prefabKey, position, rotation, null, pooling: false);
        if (go == null)
            return null;

        T target = Utils.GetOrAddComponent<T>(go);
        CurrentTarget = target;
        target.Init();

        if (Managers.Game != null)
            target.ApplyZoneSpecs(Managers.Game.ZoneSpecs);

        target.OnStageStart();
        return target;
    }

    public void DespawnCurrentTarget()
    {
        if (CurrentTarget == null)
            return;

        CurrentTarget.OnStageEnd();
        Managers.Resource.Destroy(CurrentTarget.gameObject);
        CurrentTarget = null;
    }

    public GameObject SpawnEffect(string prefabKey, Vector3 position, Quaternion rotation, bool pooling = true)
    {
        return Managers.Resource.Instantiate(prefabKey, position, rotation, null, pooling);
    }

    public void Clear()
    {
        List<AxeBase> axesToRemove = new List<AxeBase>(ActiveAxes);
        for (int i = 0; i < axesToRemove.Count; i++)
            DespawnAxe(axesToRemove[i]);

        ActiveAxes.Clear();
        DespawnCurrentTarget();
        PlayerRig = null;
    }
}
