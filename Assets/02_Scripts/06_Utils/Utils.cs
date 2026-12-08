using System;
using UnityEngine;
using Object = UnityEngine.Object;

public static class Utils
{
    public static T GetOrAddComponent<T>(GameObject target) where T : Component
    {
        if (target == null)
            return null;

        T component = target.GetComponent<T>();
        if (component == null)
            component = target.AddComponent<T>();

        return component;
    }

    public static GameObject FindChild(GameObject target, string name = null, bool recursive = false, bool includeInactive = false)
    {
        Transform childTransform = FindChild<Transform>(target, name, recursive, includeInactive);
        if (childTransform == null)
            return null;

        return childTransform.gameObject;
    }

    public static T FindChild<T>(GameObject target, string name = null, bool recursive = false, bool includeInactive = false) where T : Object
    {
        if (target == null)
            return null;

        if (!recursive)
        {
            for (int i = 0; i < target.transform.childCount; i++)
            {
                Transform childTransform = target.transform.GetChild(i);
                if (!includeInactive && !childTransform.gameObject.activeSelf)
                    continue;

                if (string.IsNullOrEmpty(name) || childTransform.name == name)
                {
                    T component = childTransform.GetComponent<T>();
                    if (component != null)
                        return component;
                }
            }
        }
        else
        {
            foreach (T component in target.GetComponentsInChildren<T>(includeInactive))
            {
                if (string.IsNullOrEmpty(name) || component.name == name)
                    return component;
            }
        }

        return null;
    }

    public static T ParseEnum<T>(string value, T defaultValue = default) where T : struct, Enum
    {
        if (string.IsNullOrEmpty(value))
            return defaultValue;

        if (Enum.TryParse(value, true, out T result))
            return result;

        return defaultValue;
    }
}
