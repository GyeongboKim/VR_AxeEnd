using System.Collections.Generic;
using UnityEngine;

public class AxeRackSlotHitbox : MonoBehaviour
{
    public AxeRackInteractable Owner { get; private set; }
    public int QueueIndex { get; private set; }

    public bool CanSelect => Owner != null && Owner.CanSelectSlot(QueueIndex);

    public void Bind(AxeRackInteractable owner, int queueIndex)
    {
        Owner = owner;
        QueueIndex = queueIndex;
    }

    public bool Select(Define.HandSide preferredHand = Define.HandSide.Right)
    {
        return Owner != null && Owner.SelectSlotFromRack(QueueIndex, preferredHand);
    }
}

public class AxeRackInteractable : MonoBehaviour
{
    public static readonly Vector3 DefaultFencePosition = new Vector3(1.52f, 0f, 0.30f);
    public static readonly Vector3 DefaultFenceEuler = new Vector3(0f, 65f, 0f);
    public const float DefaultFenceScale = 0.88f;

    const float RACK_START_X = -1.10f;
    const float RACK_DEFAULT_STEP_X = 0.24f;
    const float RACK_MAX_SPAN_X = 2.16f;
    const float POP_DURATION = 0.18f;

    sealed class RackSlotEntry
    {
        public GameObject RootGo;
        public Transform VisualPivot;
        public BoxCollider Collider;
        public AxeRackSlotHitbox Hitbox;
        public GameObject VisualGo;
        public Renderer[] Renderers;
        public Define.AxeType DisplayedType;
        public bool HasVisual;
        public int LastSerial;
        public float PopTimer;
    }

    readonly List<RackSlotEntry> _slots = new List<RackSlotEntry>();
    readonly List<Define.AxeType> _lastQueueSnapshot = new List<Define.AxeType>();
    readonly List<int> _lastSerialSnapshot = new List<int>();

    Define.GameState _lastGameState = Define.GameState.None;
    bool _lastHoldingState;
    bool _lastFrontLockedState;
    bool _lastBlackoutState;
    bool _lastUsingStorageState;
    int _lastHeldQueueCount;
    VRThrowController _cachedThrowController;

    public int DisplayedSlotCount { get; private set; }
    public int ActiveQueueSlotCount => Managers.Game != null ? Managers.Game.StageAxeQueue.Count : 0;

    public Define.AxeType DisplayedWeaponType
    {
        get
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].RootGo != null && _slots[i].RootGo.activeSelf)
                    return _slots[i].DisplayedType;
            }
            return Managers.Game != null ? Managers.Game.CurrentWeaponType : Define.AxeType.Basic;
        }
    }

    public bool HasDisplayedVisual => DisplayedSlotCount > 0;

    public bool CanSelect
    {
        get
        {
            if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
                return false;

            int count = Managers.Game.StageAxeQueue.Count;
            for (int i = 0; i < count; i++)
            {
                if (CanSelectSlot(i))
                    return true;
            }
            return false;
        }
    }

    public bool CanSelectSlot(int queueIndex)
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return false;

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        if (queueIndex < 0 || queueIndex >= queue.Count)
            return false;

        if (queueIndex == 0)
        {
            return !Managers.Game.IsUsingStorageWeapon &&
                   !Managers.Game.IsHoldingActiveWeapon &&
                   !Managers.Game.IsFrontQueuedAxeLocked;
        }

        return Managers.Game.CanPromoteQueuedAxe(queueIndex);
    }

    void Awake()
    {
        EnsureSetup();
    }

    void OnEnable()
    {
        EnsureSetup();
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted += HandleStageStarted;
            Managers.Game.OnActiveWeaponChanged += HandleActiveWeaponChanged;
            Managers.Game.OnInventoryChanged += HandleInventoryChanged;
            Managers.Game.OnBlackoutStateChanged += HandleBlackoutChanged;
            Managers.Game.OnStateChanged += HandleStateChanged;
        }
        RefreshRackVisual();
    }

    void OnDisable()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnStageStarted -= HandleStageStarted;
            Managers.Game.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
            Managers.Game.OnInventoryChanged -= HandleInventoryChanged;
            Managers.Game.OnBlackoutStateChanged -= HandleBlackoutChanged;
            Managers.Game.OnStateChanged -= HandleStateChanged;
        }
    }

    void Update()
    {
        if (IsVisualStateDirty())
            RefreshRackVisual();

        UpdateSlotPopAnimations();
    }

    public void EnsureSetup()
    {
        gameObject.layer = 5;

        // Remove legacy single-anchor objects / giant root collider so per-slot hitboxes receive raycasts cleanly.
        BoxCollider legacyRootCol = GetComponent<BoxCollider>();
        if (legacyRootCol != null)
        {
            if (Application.isPlaying) Destroy(legacyRootCol);
            else DestroyImmediate(legacyRootCol);
        }

        Transform legacyAnchor = transform.Find("RackWeaponAnchor");
        if (legacyAnchor != null)
        {
            if (Application.isPlaying) Destroy(legacyAnchor.gameObject);
            else DestroyImmediate(legacyAnchor.gameObject);
        }
    }

    public bool SelectFromRack(Define.HandSide preferredHand = Define.HandSide.Right)
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return false;

        int count = Managers.Game.StageAxeQueue.Count;
        for (int i = 0; i < count; i++)
        {
            if (CanSelectSlot(i))
                return SelectSlotFromRack(i, preferredHand);
        }

        return false;
    }

    public bool SelectSlotFromRack(int queueIndex, Define.HandSide preferredHand = Define.HandSide.Right)
    {
        if (!CanSelectSlot(queueIndex))
            return false;

        if (_cachedThrowController == null)
            _cachedThrowController = Object.FindAnyObjectByType<VRThrowController>();

        if (queueIndex == 0)
        {
            bool picked = _cachedThrowController != null && _cachedThrowController.SelectActiveWeaponFromRack(preferredHand);
            if (picked)
                RefreshRackVisual();
            return picked;
        }

        if (!Managers.Game.MoveQueuedAxeToFront(queueIndex))
            return false;

        if (Managers.Game.MinReorderableQueueIndex == 0 && _cachedThrowController != null)
        {
            _cachedThrowController.SelectActiveWeaponFromRack(preferredHand);
        }
        else
        {
            TargetBase.RaiseSpecialActionFeedback("다음 투척 순서로 배치했습니다!", new Color(0.55f, 1f, 0.72f));
        }

        RefreshRackVisual();
        return true;
    }

    public void SetBlackoutVisibility(bool visible)
    {
        bool blackoutHidden = !visible || (Managers.Game != null && Managers.Game.IsBlackoutActive);
        for (int i = 0; i < _slots.Count; i++)
        {
            RackSlotEntry slot = _slots[i];
            if (slot.RootGo != null && slot.RootGo.activeSelf)
                ApplyRendererVisibility(slot, !blackoutHidden);
        }
    }

    public Transform GetSlotTransform(int queueIndex)
    {
        if (queueIndex < 0 || queueIndex >= _slots.Count)
            return null;
        return _slots[queueIndex].RootGo != null ? _slots[queueIndex].RootGo.transform : null;
    }

    public void RefreshRackVisual()
    {
        EnsureSetup();

        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing || Managers.Game.StageAxeQueue.Count == 0)
        {
            DisplayedSlotCount = 0;
            for (int i = 0; i < _slots.Count; i++)
            {
                if (_slots[i].RootGo != null)
                    _slots[i].RootGo.SetActive(false);
                if (_slots[i].Collider != null)
                    _slots[i].Collider.enabled = false;
            }
            CaptureSnapshot(0);
            return;
        }

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        int queueCount = queue.Count;
        int heldFromQueue = ComputeHeldFrontCount(queue);
        EnsureSlotPoolSize(queueCount);

        float stepX = queueCount <= 10
            ? RACK_DEFAULT_STEP_X
            : (RACK_MAX_SPAN_X / Mathf.Max(1, queueCount - 1));
        float colliderWidth = Mathf.Clamp(stepX * 0.86f, 0.085f, 0.20f);
        float parentScale = Mathf.Max(0.01f, transform.localScale.x);
        bool blackoutHidden = Managers.Game.IsBlackoutActive;

        int visibleCount = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            RackSlotEntry entry = _slots[i];
            if (i >= queueCount)
            {
                if (entry.RootGo != null)
                    entry.RootGo.SetActive(false);
                if (entry.Collider != null)
                    entry.Collider.enabled = false;
                entry.LastSerial = 0;
                continue;
            }

            Define.AxeType axeType = queue[i];
            int serial = Managers.Game.GetQueuedAxeSerial(i);
            bool slotVisible = i >= heldFromQueue;

            entry.Hitbox?.Bind(this, i);

            float x = RACK_START_X + i * stepX;
            float t = Mathf.Clamp01((x - RACK_START_X) / RACK_MAX_SPAN_X);
            float railY = 0.77f + 0.045f * Mathf.Sin(t * Mathf.PI);
            float denseZOffset = (queueCount > 10 && (i % 2 == 1)) ? -0.016f : 0f;

            entry.RootGo.transform.localPosition = new Vector3(x, railY, -0.04f + denseZOffset);
            entry.RootGo.transform.localRotation = Quaternion.identity;
            entry.RootGo.transform.localScale = Vector3.one;

            if (entry.Collider != null)
            {
                entry.Collider.center = Vector3.zero;
                entry.Collider.size = new Vector3(colliderWidth, 0.56f, 0.26f);
                entry.Collider.enabled = slotVisible && CanSelectSlot(i);
            }

            if (!slotVisible)
            {
                entry.RootGo.SetActive(false);
                entry.LastSerial = serial;
                continue;
            }

            entry.RootGo.SetActive(true);
            visibleCount++;

            if (!entry.HasVisual || entry.DisplayedType != axeType || entry.VisualGo == null)
                RebuildSlotVisual(entry, axeType, i);

            if (entry.LastSerial != 0 && entry.LastSerial != serial)
                entry.PopTimer = POP_DURATION;
            entry.LastSerial = serial;

            ApplyPoseForType(entry, axeType, parentScale);
            ApplyRendererVisibility(entry, !blackoutHidden);
        }

        DisplayedSlotCount = visibleCount;
        CaptureSnapshot(heldFromQueue);
    }

    int ComputeHeldFrontCount(IReadOnlyList<Define.AxeType> queue)
    {
        if (Managers.Game == null || queue == null || queue.Count == 0)
            return 0;

        int heldFromQueue = 0;
        if (!Managers.Game.IsUsingStorageWeapon && Managers.Game.IsHoldingActiveWeapon)
        {
            if (Managers.Game.IsInfiniteThrowWeapon(queue[0]))
            {
                heldFromQueue = 1;
            }
            else
            {
                if (_cachedThrowController == null)
                    _cachedThrowController = Object.FindAnyObjectByType<VRThrowController>();

                int held = _cachedThrowController != null && _cachedThrowController.HeldWeaponCount > 0
                    ? _cachedThrowController.HeldWeaponCount
                    : 1;
                heldFromQueue = Mathf.Clamp(held, 1, queue.Count);
            }
        }

        if (Managers.Game.IsFrontQueuedAxeLocked)
            heldFromQueue = Mathf.Max(heldFromQueue, 1);

        return heldFromQueue;
    }

    bool IsVisualStateDirty()
    {
        if (Managers.Game == null)
            return false;

        if (Managers.Game.State != _lastGameState ||
            Managers.Game.IsHoldingActiveWeapon != _lastHoldingState ||
            Managers.Game.IsFrontQueuedAxeLocked != _lastFrontLockedState ||
            Managers.Game.IsBlackoutActive != _lastBlackoutState ||
            Managers.Game.IsUsingStorageWeapon != _lastUsingStorageState)
        {
            return true;
        }

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        if (queue.Count != _lastQueueSnapshot.Count)
            return true;

        int heldCount = ComputeHeldFrontCount(queue);
        if (heldCount != _lastHeldQueueCount)
            return true;

        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i] != _lastQueueSnapshot[i] ||
                (i < _lastSerialSnapshot.Count && Managers.Game.GetQueuedAxeSerial(i) != _lastSerialSnapshot[i]))
            {
                return true;
            }
        }

        return false;
    }

    void CaptureSnapshot(int heldCount)
    {
        _lastQueueSnapshot.Clear();
        _lastSerialSnapshot.Clear();

        if (Managers.Game == null)
        {
            _lastGameState = Define.GameState.None;
            _lastHoldingState = false;
            _lastFrontLockedState = false;
            _lastBlackoutState = false;
            _lastUsingStorageState = false;
            _lastHeldQueueCount = 0;
            return;
        }

        _lastGameState = Managers.Game.State;
        _lastHoldingState = Managers.Game.IsHoldingActiveWeapon;
        _lastFrontLockedState = Managers.Game.IsFrontQueuedAxeLocked;
        _lastBlackoutState = Managers.Game.IsBlackoutActive;
        _lastUsingStorageState = Managers.Game.IsUsingStorageWeapon;
        _lastHeldQueueCount = heldCount;

        IReadOnlyList<Define.AxeType> queue = Managers.Game.StageAxeQueue;
        for (int i = 0; i < queue.Count; i++)
        {
            _lastQueueSnapshot.Add(queue[i]);
            _lastSerialSnapshot.Add(Managers.Game.GetQueuedAxeSerial(i));
        }
    }

    void EnsureSlotPoolSize(int requiredCount)
    {
        for (int i = _slots.Count; i < requiredCount; i++)
        {
            Transform existing = transform.Find($"RackSlot_{i}");
            GameObject slotGo = existing != null ? existing.gameObject : new GameObject($"RackSlot_{i}");
            slotGo.layer = 5;
            slotGo.transform.SetParent(transform, false);

            BoxCollider col = slotGo.GetComponent<BoxCollider>();
            if (col == null)
                col = slotGo.AddComponent<BoxCollider>();
            col.isTrigger = true;

            AxeRackSlotHitbox hitbox = slotGo.GetComponent<AxeRackSlotHitbox>();
            if (hitbox == null)
                hitbox = slotGo.AddComponent<AxeRackSlotHitbox>();
            hitbox.Bind(this, i);

            Transform pivot = slotGo.transform.Find("VisualPivot");
            if (pivot == null)
            {
                GameObject pivotGo = new GameObject("VisualPivot");
                pivotGo.layer = 5;
                pivotGo.transform.SetParent(slotGo.transform, false);
                pivot = pivotGo.transform;
            }

            _slots.Add(new RackSlotEntry
            {
                RootGo = slotGo,
                VisualPivot = pivot,
                Collider = col,
                Hitbox = hitbox,
            });
        }
    }

    void RebuildSlotVisual(RackSlotEntry entry, Define.AxeType axeType, int slotIdx)
    {
        if (entry.VisualGo != null)
        {
            if (Application.isPlaying)
                Destroy(entry.VisualGo);
            else
                DestroyImmediate(entry.VisualGo);
            entry.VisualGo = null;
        }

        entry.DisplayedType = axeType;
        entry.HasVisual = true;

        GameObject prefab = LoadWeaponPrefab(axeType);
        if (prefab != null)
        {
            entry.VisualGo = Instantiate(prefab, entry.VisualPivot, false);
            entry.VisualGo.name = $"RackDisplay_{slotIdx}_{axeType}";
        }
        else
        {
            entry.VisualGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            entry.VisualGo.name = $"RackDisplayFallback_{slotIdx}_{axeType}";
            entry.VisualGo.transform.SetParent(entry.VisualPivot, false);
            entry.VisualGo.transform.localScale = new Vector3(0.12f, 0.35f, 0.12f);
        }

        StripRuntimeBehavioursFromVisual(entry.VisualGo);
        entry.Renderers = entry.VisualGo.GetComponentsInChildren<Renderer>(true);
    }

    static void ApplyPoseForType(RackSlotEntry entry, Define.AxeType axeType, float parentScale)
    {
        if (entry.VisualPivot == null)
            return;

        Vector3 localPos;
        Quaternion localRot;

        switch (axeType)
        {
            case Define.AxeType.DuckDoll:
                localPos = new Vector3(0f, -0.02f, -0.02f);
                localRot = Quaternion.LookRotation(Vector3.back, Vector3.up);
                break;

            case Define.AxeType.WizardRightHand:
            case Define.AxeType.WizardLeftHand:
            case Define.AxeType.Lightning:
                localPos = new Vector3(0f, 0f, -0.015f);
                localRot = Quaternion.LookRotation(new Vector3(-0.12f, 0.08f, -0.99f), new Vector3(0.18f, 0.98f, 0.08f));
                break;

            default:
                localPos = axeType == Define.AxeType.Big
                    ? new Vector3(0f, 0.04f, -0.006f)
                    : (axeType == Define.AxeType.Siamese
                        ? new Vector3(0f, 0f, -0.016f)
                        : new Vector3(0f, 0f, 0.004f));
                Vector3 upDir = new Vector3(-0.23f, -0.973f, 0f).normalized;
                Vector3 fwdDir = new Vector3(-0.973f, 0.23f, 0f).normalized;
                localRot = Quaternion.LookRotation(fwdDir, upDir);
                break;
        }

        entry.VisualPivot.localPosition = localPos;
        entry.VisualPivot.localRotation = localRot;

        float baseScale = 1f / parentScale;
        float popMul = entry.PopTimer > 0f ? (1f + 0.12f * (entry.PopTimer / POP_DURATION)) : 1f;
        entry.VisualPivot.localScale = Vector3.one * (baseScale * popMul);
    }

    void UpdateSlotPopAnimations()
    {
        float parentScale = Mathf.Max(0.01f, transform.localScale.x);
        float baseScale = 1f / parentScale;

        for (int i = 0; i < _slots.Count; i++)
        {
            RackSlotEntry entry = _slots[i];
            if (entry.PopTimer <= 0f || entry.VisualPivot == null)
                continue;

            entry.PopTimer = Mathf.Max(0f, entry.PopTimer - Time.deltaTime);
            float popMul = entry.PopTimer > 0f ? (1f + 0.12f * (entry.PopTimer / POP_DURATION)) : 1f;
            entry.VisualPivot.localScale = Vector3.one * (baseScale * popMul);
        }
    }

    static void ApplyRendererVisibility(RackSlotEntry entry, bool visible)
    {
        if (entry == null || entry.Renderers == null || entry.Renderers.Length == 0)
            return;

        for (int i = 0; i < entry.Renderers.Length; i++)
        {
            if (entry.Renderers[i] != null)
                entry.Renderers[i].enabled = visible;
        }
    }

    static GameObject LoadWeaponPrefab(Define.AxeType axeType)
    {
        if (Managers.Resource == null)
            return null;

        if (Managers.Data != null &&
            Managers.Data.AxeDict.TryGetValue(axeType, out Data.AxeData data) &&
            !string.IsNullOrEmpty(data.prefabKey))
        {
            GameObject byData = Managers.Resource.Load<GameObject>(data.prefabKey);
            if (byData != null)
                return byData;
        }

        string fallbackKey = axeType switch
        {
            Define.AxeType.WizardRightHand => "Weapon_WizardRightHand.prefab",
            Define.AxeType.WizardLeftHand => "Weapon_WizardLeftHand.prefab",
            Define.AxeType.Lightning => "Weapon_Lightning.prefab",
            _ => $"Axe_{axeType}.prefab"
        };

        return Managers.Resource.Load<GameObject>(fallbackKey);
    }

    static void StripRuntimeBehavioursFromVisual(GameObject visualRoot)
    {
        if (visualRoot == null)
            return;

        List<AxeBase> axes = new List<AxeBase>(visualRoot.GetComponentsInChildren<AxeBase>(true));
        for (int i = 0; i < axes.Count; i++)
        {
            if (axes[i] == null) continue;
            if (Application.isPlaying) Destroy(axes[i]);
            else DestroyImmediate(axes[i]);
        }

        List<MagneticFieldZone> fields = new List<MagneticFieldZone>(visualRoot.GetComponentsInChildren<MagneticFieldZone>(true));
        for (int i = 0; i < fields.Count; i++)
        {
            if (fields[i] == null) continue;
            if (Application.isPlaying) Destroy(fields[i]);
            else DestroyImmediate(fields[i]);
        }

        Rigidbody[] rbs = visualRoot.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < rbs.Length; i++)
        {
            if (rbs[i] == null) continue;
            if (Application.isPlaying) Destroy(rbs[i]);
            else DestroyImmediate(rbs[i]);
        }

        Collider[] cols = visualRoot.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            if (Application.isPlaying) Destroy(cols[i]);
            else DestroyImmediate(cols[i]);
        }

        Transform[] children = visualRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null)
                children[i].gameObject.layer = 5;
        }
    }

    void HandleStageStarted(int round, Define.StageType stageType, Define.BossType bossType) => RefreshRackVisual();
    void HandleActiveWeaponChanged(Define.AxeType weaponType, bool isStorage) => RefreshRackVisual();
    void HandleInventoryChanged() => RefreshRackVisual();
    void HandleBlackoutChanged(bool isBlackout) => RefreshRackVisual();
    void HandleStateChanged(Define.GameState newState) => RefreshRackVisual();
}
