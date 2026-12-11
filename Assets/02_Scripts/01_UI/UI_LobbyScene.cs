using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class UI_LobbyScene : UI_Scene
{
    const int RELIC_SLOT_COUNT = 8;

    enum Objects
    {
        MainPanel,
        SettingsPanel,
        CodexPanel,
        GuidePanel,
    }

    enum Texts
    {
        TitleText,
        UnlockInfoText,
        StartBtnText,
        CodexBtnText,
        SettingsBtnText,
        GuideBtnText,
        QuitBtnText,
        BgmValueText,
        SfxValueText,
        CodexCountText,
        RelicName0,
        RelicDesc0,
        RelicName1,
        RelicDesc1,
        RelicName2,
        RelicDesc2,
        RelicName3,
        RelicDesc3,
        RelicName4,
        RelicDesc4,
        RelicName5,
        RelicDesc5,
        RelicName6,
        RelicDesc6,
        RelicName7,
        RelicDesc7,
        GuideLeftText,
        GuideRightText,
    }

    enum Images
    {
        BgmFillImage,
        SfxFillImage,
        RelicIcon0,
        RelicIcon1,
        RelicIcon2,
        RelicIcon3,
        RelicIcon4,
        RelicIcon5,
        RelicIcon6,
        RelicIcon7,
    }

    enum Buttons
    {
        StartBtn,
        CodexBtn,
        SettingsBtn,
        GuideBtn,
        QuitBtn,
        BgmMinusBtn,
        BgmPlusBtn,
        SfxMinusBtn,
        SfxPlusBtn,
        SettingsResetBtn,
        SettingsBackBtn,
        ResetUnlockBtn,
        CodexBackBtn,
        GuideBackBtn,
    }

    enum Sliders
    {
        BgmSlider,
        SfxSlider,
    }

    Objects _activePanel = Objects.MainPanel;
    bool _isStarting;
    bool _updatingSliders;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BindObject(typeof(Objects));
        BindText(typeof(Texts));
        BindImage(typeof(Images));
        BindButton(typeof(Buttons));
        BindSlider(typeof(Sliders));

        BindButtonActions();
        BindSliderActions();
        RefreshGuideTexts();
        ShowPanel(Objects.MainPanel);
        return true;
    }

    void Update()
    {
        if (_isStarting || _activePanel != Objects.MainPanel)
            return;

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            OnClickStart();
    }

    void BindButtonActions()
    {
        AddClick(Buttons.StartBtn, OnClickStart);
        AddClick(Buttons.CodexBtn, () => ShowPanel(Objects.CodexPanel));
        AddClick(Buttons.SettingsBtn, () => ShowPanel(Objects.SettingsPanel));
        AddClick(Buttons.GuideBtn, () => ShowPanel(Objects.GuidePanel));
        AddClick(Buttons.QuitBtn, OnClickQuit);

        AddClick(Buttons.BgmMinusBtn, () => AdjustVolume(Define.Sound.Bgm, -0.1f));
        AddClick(Buttons.BgmPlusBtn, () => AdjustVolume(Define.Sound.Bgm, 0.1f));
        AddClick(Buttons.SfxMinusBtn, () => AdjustVolume(Define.Sound.Effect, -0.1f));
        AddClick(Buttons.SfxPlusBtn, () => AdjustVolume(Define.Sound.Effect, 0.1f));
        AddClick(Buttons.SettingsResetBtn, OnClickResetSettings);
        AddClick(Buttons.SettingsBackBtn, () => ShowPanel(Objects.MainPanel));

        AddClick(Buttons.ResetUnlockBtn, OnClickResetUnlocks);
        AddClick(Buttons.CodexBackBtn, () => ShowPanel(Objects.MainPanel));

        AddClick(Buttons.GuideBackBtn, () => ShowPanel(Objects.MainPanel));
    }

    void BindSliderActions()
    {
        Slider bgmSlider = GetSlider((int)Sliders.BgmSlider);
        if (bgmSlider != null)
            bgmSlider.onValueChanged.AddListener(val => OnSliderVolumeChanged(Define.Sound.Bgm, val));

        Slider sfxSlider = GetSlider((int)Sliders.SfxSlider);
        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(val => OnSliderVolumeChanged(Define.Sound.Effect, val));
    }

    void AddClick(Buttons btnEnum, UnityEngine.Events.UnityAction action)
    {
        Button btn = GetButton((int)btnEnum);
        if (btn != null)
            btn.onClick.AddListener(action);
    }

    void ShowPanel(Objects panel)
    {
        _activePanel = panel;

        for (int i = 0; i <= (int)Objects.GuidePanel; i++)
        {
            GameObject go = GetObject(i);
            if (go != null)
                go.SetActive(i == (int)panel);
        }

        switch (panel)
        {
            case Objects.MainPanel:
                RefreshMainInfo();
                break;
            case Objects.SettingsPanel:
                RefreshSettings();
                break;
            case Objects.CodexPanel:
                RefreshCodex();
                break;
        }
    }

    public void RefreshMainInfo()
    {
        Managers.Game?.EnsureMetaUnlocksLoaded();

        TMP_Text title = GetText((int)Texts.TitleText);
        if (title != null)
            title.text = "AXEND VR";

        TMP_Text unlockInfo = GetText((int)Texts.UnlockInfoText);
        if (unlockInfo != null)
        {
            int unlockedCount = Managers.Game != null ? Managers.Game.UnlockedBossRelics.Count : 0;
            unlockInfo.text = $"해금된 보스 유물: {unlockedCount} / {RELIC_SLOT_COUNT}종   |   검지 트리거 / Space 시작";
        }

        SetText(Texts.StartBtnText, "게임 시작");
        SetText(Texts.CodexBtnText, "유물 도감");
        SetText(Texts.SettingsBtnText, "사운드 설정");
        SetText(Texts.GuideBtnText, "조작 · 규칙");
        SetText(Texts.QuitBtnText, "게임 종료");
    }

    void RefreshSettings()
    {
        float bgm = Managers.Sound != null ? Mathf.Clamp01(Managers.Sound.BgmVolume) : 0.8f;
        float sfx = Managers.Sound != null ? Mathf.Clamp01(Managers.Sound.EffectVolume) : 0.8f;

        _updatingSliders = true;

        Slider bgmSlider = GetSlider((int)Sliders.BgmSlider);
        if (bgmSlider != null)
            bgmSlider.SetValueWithoutNotify(bgm);

        Slider sfxSlider = GetSlider((int)Sliders.SfxSlider);
        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(sfx);

        _updatingSliders = false;

        ApplyVolumeVisuals(bgm, sfx);
    }

    void ApplyVolumeVisuals(float bgm, float sfx)
    {
        SetText(Texts.BgmValueText, $"{Mathf.RoundToInt(bgm * 100f)}%");
        SetText(Texts.SfxValueText, $"{Mathf.RoundToInt(sfx * 100f)}%");

        Image bgmFill = GetImage((int)Images.BgmFillImage);
        if (bgmFill != null)
        {
            if (bgmFill.type == Image.Type.Filled)
                bgmFill.fillAmount = bgm;
            bgmFill.enabled = bgm > 0.005f;
        }

        Image sfxFill = GetImage((int)Images.SfxFillImage);
        if (sfxFill != null)
        {
            if (sfxFill.type == Image.Type.Filled)
                sfxFill.fillAmount = sfx;
            sfxFill.enabled = sfx > 0.005f;
        }
    }

    void OnSliderVolumeChanged(Define.Sound soundType, float value)
    {
        if (_updatingSliders)
            return;

        float clamped = Mathf.Clamp01(value);
        Managers.Sound?.SetVolume(soundType, clamped);

        float bgm = soundType == Define.Sound.Bgm
            ? clamped
            : (Managers.Sound != null ? Managers.Sound.BgmVolume : 0.8f);
        float sfx = soundType == Define.Sound.Effect
            ? clamped
            : (Managers.Sound != null ? Managers.Sound.EffectVolume : 0.8f);
        ApplyVolumeVisuals(bgm, sfx);
    }

    void AdjustVolume(Define.Sound soundType, float delta)
    {
        if (Managers.Sound == null)
            return;

        float current = soundType == Define.Sound.Bgm ? Managers.Sound.BgmVolume : Managers.Sound.EffectVolume;
        float next = Mathf.Clamp01(Mathf.Round((current + delta) * 10f) / 10f);
        Managers.Sound.SetVolume(soundType, next);
        Managers.Object?.PlayerRig?.TriggerHaptic(Define.HandSide.Right, 0.25f, 0.25f, 0.04f);
        RefreshSettings();
    }

    void OnClickResetSettings()
    {
        if (Managers.Sound != null)
        {
            Managers.Sound.SetVolume(Define.Sound.Bgm, 0.8f);
            Managers.Sound.SetVolume(Define.Sound.Effect, 0.8f);
        }
        RefreshSettings();
    }

    void RefreshCodex()
    {
        Managers.Game?.EnsureMetaUnlocksLoaded();

        List<Data.UpgradeCardData> relics = new List<Data.UpgradeCardData>();
        if (Managers.Data != null)
        {
            foreach (Data.UpgradeCardData card in Managers.Data.UpgradeCardDict.Values)
            {
                if (card != null && card.category == Define.UpgradeCategory.BossRelic)
                    relics.Add(card);
            }
        }

        relics.Sort((a, b) =>
        {
            int cmp = a.unlockOrder.CompareTo(b.unlockOrder);
            return cmp != 0 ? cmp : a.cardId.CompareTo(b.cardId);
        });

        int unlockedCount = 0;
        for (int i = 0; i < RELIC_SLOT_COUNT; i++)
        {
            TMP_Text nameTxt = GetText((int)Texts.RelicName0 + i * 2);
            TMP_Text descTxt = GetText((int)Texts.RelicDesc0 + i * 2);
            Image iconImg = GetImage((int)Images.RelicIcon0 + i);

            if (i >= relics.Count)
            {
                if (nameTxt != null) nameTxt.text = "-";
                if (descTxt != null) descTxt.text = string.Empty;
                if (iconImg != null) iconImg.enabled = false;
                continue;
            }

            Data.UpgradeCardData relic = relics[i];
            bool unlocked = Managers.Game != null && Managers.Game.UnlockedBossRelics.Contains(relic.bossRelicType);
            if (unlocked)
                unlockedCount++;

            if (iconImg != null)
            {
                Sprite sp = Managers.Resource != null ? Managers.Resource.Load<Sprite>(relic.iconKey) : null;
                iconImg.sprite = sp;
                iconImg.enabled = sp != null;
                iconImg.color = unlocked ? Color.white : new Color(0.12f, 0.12f, 0.15f, 0.92f);
            }

            if (nameTxt != null)
            {
                nameTxt.text = unlocked ? relic.title : "??? (미해금)";
                nameTxt.color = unlocked ? new Color(1f, 0.92f, 0.55f) : new Color(0.65f, 0.65f, 0.70f);
            }

            if (descTxt != null)
            {
                descTxt.text = unlocked
                    ? relic.description
                    : $"보스 누적 {relic.unlockOrder}회 처치 시 유물 풀에 해금";
                descTxt.color = unlocked ? new Color(0.92f, 0.93f, 0.96f) : new Color(0.60f, 0.62f, 0.66f);
            }
        }

        SetText(Texts.CodexCountText, $"해금 현황: {unlockedCount} / {Mathf.Max(RELIC_SLOT_COUNT, relics.Count)}종");
    }

    void OnClickResetUnlocks()
    {
        Managers.Game?.ResetMetaUnlocks();
        RefreshCodex();
    }

    void RefreshGuideTexts()
    {
        SetText(Texts.GuideLeftText,
            "<color=#FFE875><b>[조작 방법]</b></color>\n\n" +
            "• <b>VR (검지 트리거 단일 조작)</b>\n" +
            "  - 트리거 누름/놓기: 도끼 그랩 및 투척\n" +
            "  - 좌측 보관함 / 우측 거치대 시선+트리거:\n" +
            "    교체 무기 장착 · 도끼 순서 변경\n\n" +
            "• <b>PC 에디터 테스트</b>\n" +
            "  - 좌클릭 홀드 → 릴리즈: 도끼 투척\n" +
            "  - Q / E 또는 우클릭 드래그: 좌우 시선 회전\n" +
            "  - WASD: 발판 이동  |  1~3 키: 보관함");

        SetText(Texts.GuideRightText,
            "<color=#FFE875><b>[핵심 규칙]</b></color>\n\n" +
            "• <b>1~5구역 점수:</b> 중앙 50 ~ 외곽 10점\n" +
            "  경계 접촉 시 안쪽 높은 구역 인정\n" +
            "  손잡이·중첩 꽂힘 모두 허용\n" +
            "• <b>제한 시간:</b> 도끼 1개당 15초 (그랩 시 시작)\n" +
            "• <b>발판 이탈:</b> 2초 유예 후 3초마다 1개 소모\n" +
            "• <b>진행 루프:</b> 일반 ↔ 보스 총 10라운드\n" +
            "  목표 점수 달성 시 즉시 클리어!");
    }

    void SetText(Texts key, string value)
    {
        TMP_Text txt = GetText((int)key);
        if (txt != null)
            txt.text = value;
    }

    void OnClickStart()
    {
        if (_isStarting)
            return;

        _isStarting = true;
        LobbyScene lobby = Managers.Scene != null ? Managers.Scene.CurrentScene as LobbyScene : null;
        if (lobby != null)
            lobby.StartGameFromLobby();
        else
            Managers.Scene?.LoadSceneWithLoading(Define.Scene.Game);
    }

    void OnClickQuit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
