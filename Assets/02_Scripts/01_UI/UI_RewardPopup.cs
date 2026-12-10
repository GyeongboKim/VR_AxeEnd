using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_RewardPopup : UI_Popup
{
    enum Texts
    {
        HeaderText,
        SubHeaderText,
        CardCategory0,
        CardTitle0,
        CardDesc0,
        CardCategory1,
        CardTitle1,
        CardDesc1,
        CardCategory2,
        CardTitle2,
        CardDesc2,
    }

    enum Images
    {
        CardIcon0,
        CardIcon1,
        CardIcon2,
    }

    enum Buttons
    {
        CardBtn0,
        CardBtn1,
        CardBtn2,
    }

    struct CopierCandidate
    {
        public string CategoryLabel;
        public string Title;
        public string Description;
        public Action ApplyAction;
    }

    readonly List<GameManagerEx.RewardChoiceEntry> _currentChoices = new List<GameManagerEx.RewardChoiceEntry>();
    readonly List<CopierCandidate> _copierCandidates = new List<CopierCandidate>();
    bool _showingCopierMode;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        BindText(typeof(Texts));
        BindImage(typeof(Images));
        BindButton(typeof(Buttons));

        for (int i = 0; i < Define.REWARD_CHOICE_COUNT; i++)
        {
            int idx = i;
            Button btn = GetButton((int)Buttons.CardBtn0 + i);
            if (btn != null)
                btn.onClick.AddListener(() => OnClickCard(idx));
        }

        PlaceInFrontOfHead(2.1f, 0.05f);
        RefreshChoices();
        return true;
    }

    public void PlaceInFrontOfHead(float distance = 2.1f, float heightOffset = 0.05f)
    {
        Transform head = GetHeadTransform();
        if (head == null)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.forward;

        forward.Normalize();
        transform.position = head.position + forward * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(forward);
    }

    public void RefreshChoices()
    {
        _showingCopierMode = false;
        _currentChoices.Clear();

        if (Managers.Game == null)
            return;

        bool isBoss = Managers.Game.CurrentStageType == Define.StageType.Boss;
        TMP_Text header = GetText((int)Texts.HeaderText);
        TMP_Text subHeader = GetText((int)Texts.SubHeaderText);

        if (header != null)
            header.text = isBoss ? "보스 처치! 보스 유물 선택" : "스테이지 클리어! 강화 카드 선택";
        if (subHeader != null)
            subHeader.text = isBoss
                ? "모든 구역 기본 점수 +10점 영구 증가! 유물 1종을 선택하세요."
                : "아래 3가지 강화 중 1가지를 선택하세요.";

        _currentChoices.AddRange(Managers.Game.GetRewardChoiceEntries(Managers.Game.CurrentStageType, Define.REWARD_CHOICE_COUNT));

        for (int i = 0; i < Define.REWARD_CHOICE_COUNT; i++)
        {
            Button btn = GetButton((int)Buttons.CardBtn0 + i);
            TMP_Text cat = GetText((int)Texts.CardCategory0 + i * 3);
            TMP_Text title = GetText((int)Texts.CardTitle0 + i * 3);
            TMP_Text desc = GetText((int)Texts.CardDesc0 + i * 3);
            Image iconImg = GetImage((int)Images.CardIcon0 + i);

            if (i < _currentChoices.Count && _currentChoices[i].Card != null)
            {
                GameManagerEx.RewardChoiceEntry entry = _currentChoices[i];
                if (btn != null) btn.gameObject.SetActive(true);
                if (cat != null) cat.text = GetCategoryLabel(entry.Card.category);
                if (title != null) title.text = entry.DisplayTitle;
                if (desc != null) desc.text = entry.Card.description;

                if (iconImg != null)
                {
                    Sprite sp = Managers.Resource != null ? Managers.Resource.Load<Sprite>(entry.Card.iconKey) : null;
                    iconImg.sprite = sp;
                    iconImg.enabled = sp != null;
                }
            }
            else
            {
                if (btn != null) btn.gameObject.SetActive(false);
            }
        }
    }

    void OnClickCard(int index)
    {
        if (Managers.Game == null)
            return;

        if (_showingCopierMode)
        {
            if (index >= 0 && index < _copierCandidates.Count)
            {
                _copierCandidates[index].ApplyAction?.Invoke();
                FinishAndAdvance();
            }
            return;
        }

        if (index < 0 || index >= _currentChoices.Count)
            return;

        GameManagerEx.RewardChoiceEntry chosen = _currentChoices[index];
        Managers.Game.ApplyUpgradeCard(chosen.Card, chosen.TargetZone);

        if (Managers.Game.PendingCopierSelection && ShowCopierCandidates())
            return;

        FinishAndAdvance();
    }

    bool ShowCopierCandidates()
    {
        _copierCandidates.Clear();

        if (Managers.Game.CanAddAxeSlot)
        {
            for (int i = 0; i < Managers.Game.AxeSlots.Count && _copierCandidates.Count < Define.REWARD_CHOICE_COUNT; i++)
            {
                int slotIdx = i;
                Define.AxeType axeType = Managers.Game.AxeSlots[i];
                _copierCandidates.Add(new CopierCandidate
                {
                    CategoryLabel = "도끼 복제",
                    Title = $"{axeType} 복제",
                    Description = "선택한 도끼를 슬롯에 1개 복제합니다.",
                    ApplyAction = () => Managers.Game.CopyAxeSlot(slotIdx)
                });
            }
        }

        if (Managers.Game.StorageWeapons.Count < Define.MAX_STORAGE_COUNT)
        {
            for (int i = 0; i < Managers.Game.StorageWeapons.Count && _copierCandidates.Count < Define.REWARD_CHOICE_COUNT; i++)
            {
                int storageIdx = i;
                Define.AxeType weaponType = Managers.Game.StorageWeapons[i];
                _copierCandidates.Add(new CopierCandidate
                {
                    CategoryLabel = "보관함 복제",
                    Title = $"{weaponType} 복제",
                    Description = "선택한 교체 무기를 보관함에 1개 복제합니다.",
                    ApplyAction = () => Managers.Game.CopyStorageWeapon(storageIdx)
                });
            }
        }

        foreach (Define.BossRelicType relic in Managers.Game.ActiveRelics)
        {
            if (_copierCandidates.Count >= Define.REWARD_CHOICE_COUNT)
                break;
            if (relic == Define.BossRelicType.None || relic == Define.BossRelicType.Copier)
                continue;

            Define.BossRelicType captured = relic;
            _copierCandidates.Add(new CopierCandidate
            {
                CategoryLabel = "유물 복제",
                Title = $"{captured} 복제",
                Description = "보유 중인 보스 유물 효과를 중첩 복제합니다.",
                ApplyAction = () => Managers.Game.CopyBossRelic(captured)
            });
        }

        if (_copierCandidates.Count == 0)
            return false;

        _showingCopierMode = true;
        TMP_Text header = GetText((int)Texts.HeaderText);
        TMP_Text subHeader = GetText((int)Texts.SubHeaderText);
        if (header != null) header.text = "복사기 발동! 복제할 대상 선택";
        if (subHeader != null) subHeader.text = "보유 중인 도끼 / 교체 무기 / 유물 중 1개를 선택하세요.";

        for (int i = 0; i < Define.REWARD_CHOICE_COUNT; i++)
        {
            Button btn = GetButton((int)Buttons.CardBtn0 + i);
            TMP_Text cat = GetText((int)Texts.CardCategory0 + i * 3);
            TMP_Text title = GetText((int)Texts.CardTitle0 + i * 3);
            TMP_Text desc = GetText((int)Texts.CardDesc0 + i * 3);
            Image iconImg = GetImage((int)Images.CardIcon0 + i);

            if (i < _copierCandidates.Count)
            {
                if (btn != null) btn.gameObject.SetActive(true);
                if (cat != null) cat.text = _copierCandidates[i].CategoryLabel;
                if (title != null) title.text = _copierCandidates[i].Title;
                if (desc != null) desc.text = _copierCandidates[i].Description;
                if (iconImg != null) iconImg.enabled = false;
            }
            else
            {
                if (btn != null) btn.gameObject.SetActive(false);
            }
        }

        return true;
    }

    void FinishAndAdvance()
    {
        ClosePopupUI();
        Managers.Game.AdvanceToNextStage();
    }

    static string GetCategoryLabel(Define.UpgradeCategory category)
    {
        switch (category)
        {
            case Define.UpgradeCategory.ZoneUpgrade: return "과녁 구역 강화";
            case Define.UpgradeCategory.AxeUpgrade: return "도끼 / 무기 강화";
            case Define.UpgradeCategory.BossRelic: return "보스 유물";
            default: return category.ToString();
        }
    }

    static Transform GetHeadTransform()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            return Managers.Object.PlayerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }
}
