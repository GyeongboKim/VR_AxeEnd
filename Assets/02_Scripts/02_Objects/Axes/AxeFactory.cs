using System;
using UnityEngine;

public static class AxeFactory
{
    public static Type GetComponentType(Define.AxeType axeType)
    {
        switch (axeType)
        {
            case Define.AxeType.Big:
                return typeof(BigAxe);
            case Define.AxeType.Glass:
                return typeof(GlassAxe);
            case Define.AxeType.Magnet:
                return typeof(MagnetAxe);
            case Define.AxeType.Siamese:
                return typeof(SiameseAxe);
            case Define.AxeType.Phantom:
                return typeof(PhantomAxe);
            case Define.AxeType.DuckDoll:
                return typeof(DuckDollWeapon);
            case Define.AxeType.WizardRightHand:
                return typeof(WizardRightHandWeapon);
            case Define.AxeType.WizardLeftHand:
                return typeof(WizardLeftHandWeapon);
            case Define.AxeType.Lightning:
                return typeof(LightningWeapon);
            case Define.AxeType.Basic:
            default:
                return typeof(AxeBase);
        }
    }

    public static AxeBase EnsureAxeComponent(GameObject go, Define.AxeType axeType)
    {
        if (go == null)
            return null;

        Type expectedType = GetComponentType(axeType);
        AxeBase[] existingList = go.GetComponents<AxeBase>();
        AxeBase matched = null;

        for (int i = 0; i < existingList.Length; i++)
        {
            AxeBase candidate = existingList[i];
            if (candidate == null)
                continue;

            if (candidate.GetType() == expectedType && matched == null)
            {
                matched = candidate;
            }
            else
            {
                candidate.enabled = false;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(candidate);
                else
                    UnityEngine.Object.DestroyImmediate(candidate);
            }
        }

        if (matched == null)
            matched = (AxeBase)go.AddComponent(expectedType);

        matched.enabled = true;
        return matched;
    }
}
