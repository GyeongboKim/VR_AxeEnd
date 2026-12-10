using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_LoadingScene : UI_Scene
{
    enum Texts
    {
        LoadingTitleText,
        LoadingStatusText,
        LoadingPercentText,
    }

    enum Images
    {
        LoadingFillImage,
    }

    LoadingScene _loadingScene;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BindText(typeof(Texts));
        BindImage(typeof(Images));

        _loadingScene = Managers.Scene != null ? Managers.Scene.CurrentScene as LoadingScene : null;
        if (_loadingScene == null)
            _loadingScene = Object.FindAnyObjectByType<LoadingScene>();

        if (_loadingScene != null)
        {
            _loadingScene.OnProgressUpdated -= HandleProgressUpdated;
            _loadingScene.OnProgressUpdated += HandleProgressUpdated;
            HandleProgressUpdated(_loadingScene.Progress, _loadingScene.StatusText);
        }
        else
        {
            HandleProgressUpdated(0f, "로딩 준비 중...");
        }

        return true;
    }

    void OnDestroy()
    {
        if (_loadingScene != null)
            _loadingScene.OnProgressUpdated -= HandleProgressUpdated;
    }

    void HandleProgressUpdated(float progress, string status)
    {
        float clamped = Mathf.Clamp01(progress);

        TMP_Text title = GetText((int)Texts.LoadingTitleText);
        if (title != null)
            title.text = "AXEND VR";

        TMP_Text statusText = GetText((int)Texts.LoadingStatusText);
        if (statusText != null)
            statusText.text = string.IsNullOrEmpty(status) ? "불러오는 중..." : status;

        TMP_Text percentText = GetText((int)Texts.LoadingPercentText);
        if (percentText != null)
            percentText.text = $"{Mathf.RoundToInt(clamped * 100f)}%";

        Image fill = GetImage((int)Images.LoadingFillImage);
        if (fill != null)
            fill.fillAmount = clamped;
    }
}
