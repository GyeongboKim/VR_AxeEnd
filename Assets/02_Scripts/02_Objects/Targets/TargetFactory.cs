using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

public static class TargetFactory
{
    static readonly Dictionary<Define.BossType, Type> _bossTypeMap = BuildBossTypeMap();

    public static Type GetComponentType(Define.StageType stageType, Define.BossType bossType)
    {
        if (stageType != Define.StageType.Boss || bossType == Define.BossType.None)
            return typeof(TargetBase);

        return _bossTypeMap.TryGetValue(bossType, out Type targetType) ? targetType : typeof(TargetBase);
    }

    public static TargetBase EnsureTargetComponent(GameObject go, Define.StageType stageType, Define.BossType bossType)
    {
        TargetBase target = EnsureTargetComponentCore(go, stageType, bossType);
        InitializeBossIfNeeded(target, stageType, bossType, round: 0);
        return target;
    }

    public static TargetBase EnsureTargetComponent(GameObject go, Data.StageData stageData)
    {
        if (go == null)
            return null;

        Define.StageType stageType = stageData != null ? stageData.stageType : Define.StageType.Normal;
        Define.BossType bossType = stageData != null ? stageData.bossType : Define.BossType.None;
        int round = stageData != null ? stageData.round : 0;

        TargetBase target = EnsureTargetComponentCore(go, stageType, bossType);
        InitializeBossIfNeeded(target, stageType, bossType, round);
        return target;
    }

    static TargetBase EnsureTargetComponentCore(GameObject go, Define.StageType stageType, Define.BossType bossType)
    {
        if (go == null)
            return null;

        Type expectedType = GetComponentType(stageType, bossType);
        TargetBase[] existing = go.GetComponents<TargetBase>();
        TargetBase matched = null;
        TargetBase template = existing.Length > 0 ? existing[0] : null;

        for (int i = 0; i < existing.Length; i++)
        {
            TargetBase candidate = existing[i];
            if (candidate != null && candidate.GetType() == expectedType && matched == null)
            {
                matched = candidate;
                break;
            }
        }

        if (matched == null)
        {
            matched = (TargetBase)go.AddComponent(expectedType);
            if (template != null)
                matched.CopyConfigurationFrom(template);
        }

        for (int i = 0; i < existing.Length; i++)
        {
            TargetBase old = existing[i];
            if (old == null || old == matched)
                continue;

            old.enabled = false;
            if (Application.isPlaying)
                Object.Destroy(old);
            else
                Object.DestroyImmediate(old);
        }

        matched.enabled = true;
        return matched;
    }

    static void InitializeBossIfNeeded(TargetBase target, Define.StageType stageType, Define.BossType bossType, int round)
    {
        if (target == null || stageType != Define.StageType.Boss || bossType == Define.BossType.None)
            return;

        DataManager dataManager = DataManager.Instance;
        if (dataManager == null)
            return;

        if (!dataManager.IsInitialized && (dataManager.BossDict == null || dataManager.BossDict.Count == 0))
            dataManager.Init();

        if (dataManager.BossDict != null && dataManager.BossDict.TryGetValue(bossType, out Data.BossData bossData))
            target.InitBossData(bossData, round);
    }

    static Dictionary<Define.BossType, Type> BuildBossTypeMap()
    {
        Dictionary<Define.BossType, Type> map = new Dictionary<Define.BossType, Type>();
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();

        for (int a = 0; a < assemblies.Length; a++)
        {
            Type[] types;
            try
            {
                types = assemblies[a].GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types;
            }

            if (types == null)
                continue;

            for (int t = 0; t < types.Length; t++)
            {
                Type type = types[t];
                if (type == null || type.IsAbstract || !typeof(TargetBase).IsAssignableFrom(type))
                    continue;

                BossTargetAttribute attr = type.GetCustomAttribute<BossTargetAttribute>(inherit: false);
                if (attr == null || attr.BossType == Define.BossType.None)
                    continue;

                if (map.TryGetValue(attr.BossType, out Type existingType) && existingType != type)
                {
                    Debug.LogWarning($"[TargetFactory] Duplicate BossTarget mapping for {attr.BossType}: {existingType.Name} -> {type.Name}");
                }

                map[attr.BossType] = type;
            }
        }

        return map;
    }
}
