using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

public static class KoreanFontBootstrap
{
    static TMP_FontAsset s_koreanFallback;

#if UNITY_EDITOR
    [InitializeOnLoadMethod]
    static void InitEditorFallback()
    {
        AssemblyReloadEvents.beforeAssemblyReload -= CleanupEditorFallback;
        AssemblyReloadEvents.beforeAssemblyReload += CleanupEditorFallback;

        EditorApplication.playModeStateChanged -= HandlePlayModeStateChanged;
        EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;

        EditorApplication.delayCall -= EnsureKoreanFallback;
        EditorApplication.delayCall += EnsureKoreanFallback;
    }

    static void HandlePlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            EditorApplication.delayCall -= EnsureKoreanFallback;
            EditorApplication.delayCall += EnsureKoreanFallback;
        }
    }

    static void CleanupEditorFallback()
    {
        if (TMP_Settings.instance != null && TMP_Settings.fallbackFontAssets != null)
        {
            if (s_koreanFallback != null)
                TMP_Settings.fallbackFontAssets.Remove(s_koreanFallback);
            TMP_Settings.fallbackFontAssets.RemoveAll(f => f == null);
        }

        if (s_koreanFallback != null)
        {
            DestroyFontAssetSafely(s_koreanFallback);
            s_koreanFallback = null;
        }
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void EnsureKoreanFallback()
    {
        if (TMP_Settings.instance == null)
            return;

        if (TMP_Settings.fallbackFontAssets == null)
            TMP_Settings.fallbackFontAssets = new List<TMP_FontAsset>();
        else
            TMP_Settings.fallbackFontAssets.RemoveAll(f => f == null);

        if (s_koreanFallback == null)
            s_koreanFallback = CreateKoreanFallbackFontAsset();

        if (s_koreanFallback == null)
            return;

        if (!TMP_Settings.fallbackFontAssets.Contains(s_koreanFallback))
            TMP_Settings.fallbackFontAssets.Add(s_koreanFallback);

        RefreshAllLoadedTexts();
    }

    static TMP_FontAsset CreateKoreanFallbackFontAsset()
    {
        FontEngine.InitializeFontEngine();

        (string family, string style)[] familyCandidates =
        {
            ("Malgun Gothic", "Regular"),
            ("맑은 고딕", "Regular"),
            ("Noto Sans CJK KR", "Regular"),
            ("Noto Sans KR", "Regular"),
            ("NanumGothic", "Regular"),
            ("Apple SD Gothic Neo", "Regular"),
            ("AppleGothic", "Regular"),
        };

        for (int i = 0; i < familyCandidates.Length; i++)
        {
            TMP_FontAsset candidate = TMP_FontAsset.CreateFontAsset(
                familyCandidates[i].family,
                familyCandidates[i].style,
                90);
            if (TryValidateKoreanFontAsset(candidate))
                return ConfigureFallbackFontAsset(candidate);
        }

        string[] filePathCandidates =
        {
            @"C:\Windows\Fonts\malgun.ttf",
            @"C:\Windows\Fonts\malgunbd.ttf",
            @"C:\Windows\Fonts\HanSantteutDotum-Regular.ttf",
            @"C:\Windows\Fonts\NotoSansKR-VF.ttf",
            "/system/fonts/NotoSansCJK-Regular.ttc",
            "/system/fonts/NotoSansKR-Regular.otf",
            "/system/fonts/SamsungKorean-Regular.ttf",
        };

        for (int i = 0; i < filePathCandidates.Length; i++)
        {
            string path = filePathCandidates[i];
            if (!File.Exists(path))
                continue;

            TMP_FontAsset candidate = TMP_FontAsset.CreateFontAsset(
                path,
                0,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024);
            if (TryValidateKoreanFontAsset(candidate))
                return ConfigureFallbackFontAsset(candidate);
        }

        Debug.LogWarning("[KoreanFontBootstrap] Could not locate or load a Korean OS font for TMP fallback.");
        return null;
    }

    static bool TryValidateKoreanFontAsset(TMP_FontAsset candidate)
    {
        if (candidate == null)
            return false;

        if (candidate.HasCharacter('가', searchFallbacks: false, tryAddCharacter: true))
            return true;

        DestroyFontAssetSafely(candidate);
        return false;
    }

    static TMP_FontAsset ConfigureFallbackFontAsset(TMP_FontAsset fontAsset)
    {
        fontAsset.name = "OS_Korean_Fallback";
        fontAsset.isMultiAtlasTexturesEnabled = true;

#if UNITY_EDITOR
        HideFlags flags = HideFlags.DontSave;
#else
        HideFlags flags = HideFlags.DontUnloadUnusedAsset;
#endif
        fontAsset.hideFlags = flags;

        if (fontAsset.material != null)
            fontAsset.material.hideFlags = flags;

        if (fontAsset.atlasTextures != null)
        {
            for (int i = 0; i < fontAsset.atlasTextures.Length; i++)
            {
                if (fontAsset.atlasTextures[i] != null)
                    fontAsset.atlasTextures[i].hideFlags = flags;
            }
        }

        return fontAsset;
    }

    static void DestroyFontAssetSafely(TMP_FontAsset fontAsset)
    {
        if (fontAsset == null)
            return;

        if (Application.isPlaying)
            Object.Destroy(fontAsset);
        else
            Object.DestroyImmediate(fontAsset);
    }

    static void RefreshAllLoadedTexts()
    {
        if (s_koreanFallback != null)
            TMPro_EventManager.ON_FONT_PROPERTY_CHANGED(true, s_koreanFallback);

        TMP_Text[] sceneTexts = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < sceneTexts.Length; i++)
        {
            if (sceneTexts[i] != null)
                sceneTexts[i].ForceMeshUpdate(true, true);
        }

#if UNITY_EDITOR
        PrefabStage prefabStage = PrefabStageUtility.GetCurrentPrefabStage();
        if (prefabStage != null && prefabStage.prefabContentsRoot != null)
        {
            TMP_Text[] prefabTexts = prefabStage.prefabContentsRoot.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < prefabTexts.Length; i++)
            {
                if (prefabTexts[i] != null)
                    prefabTexts[i].ForceMeshUpdate(true, true);
            }
        }

        SceneView.RepaintAll();
#endif
    }
}
