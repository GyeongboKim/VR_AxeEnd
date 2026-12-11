using UnityEngine;
using UnityEngine.UI;

public class VRUIRayPointer : MonoBehaviour
{
    [SerializeField] float _maxRayDistance = 10f;
    [SerializeField] LayerMask _uiLayerMask = 1 << 5;
    [SerializeField] Color _idleColor = new Color(0.4f, 0.8f, 1f, 0.7f);
    [SerializeField] Color _hoverColor = new Color(0.2f, 1f, 0.5f, 1f);

    public bool IsHoveringUI => HoveredButton != null || HoveredSlider != null || HoveredRackSlot != null || HoveredRack != null || _activeDragSlider != null;
    public Button HoveredButton { get; private set; }
    public Slider HoveredSlider { get; private set; }
    public AxeRackSlotHitbox HoveredRackSlot { get; private set; }
    public AxeRackInteractable HoveredRack { get; private set; }
    public bool IsDraggingSlider => _activeDragSlider != null;
    public Vector3 HitPoint { get; private set; }

    LineRenderer _lineRenderer;
    Transform _rayOrigin;
    Slider _activeDragSlider;

    void Awake()
    {
        EnsureLineRenderer();
    }

    public void SetRayOrigin(Transform origin)
    {
        _rayOrigin = origin;
    }

    public void UpdatePointer(Transform origin, bool showAlways, bool includeTargetSurface = false)
    {
        if (origin != null)
            _rayOrigin = origin;

        if (_rayOrigin == null)
        {
            HoveredButton = null;
            HoveredSlider = null;
            HoveredRackSlot = null;
            HoveredRack = null;
            _activeDragSlider = null;
            if (_lineRenderer != null)
                _lineRenderer.enabled = false;
            return;
        }

        Ray ray = new Ray(_rayOrigin.position, _rayOrigin.forward);
        Button hitButton = null;
        Slider hitSlider = null;
        AxeRackSlotHitbox hitRackSlot = null;
        AxeRackInteractable hitRack = null;
        bool hoveringTarget = false;
        Vector3 endPoint = _rayOrigin.position + _rayOrigin.forward * _maxRayDistance;

        if (Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, _uiLayerMask, QueryTriggerInteraction.Collide))
        {
            endPoint = hit.point;
            hitSlider = hit.collider.GetComponentInParent<Slider>();
            if (hitSlider != null && !hitSlider.interactable)
                hitSlider = null;

            if (hitSlider == null)
            {
                hitButton = hit.collider.GetComponentInParent<Button>();
                if (hitButton != null && !hitButton.interactable)
                    hitButton = null;
            }

            if (hitSlider == null && hitButton == null)
            {
                hitRackSlot = hit.collider.GetComponentInParent<AxeRackSlotHitbox>();
                if (hitRackSlot != null && !hitRackSlot.CanSelect)
                    hitRackSlot = null;

                if (hitRackSlot == null)
                {
                    hitRack = hit.collider.GetComponentInParent<AxeRackInteractable>();
                    if (hitRack != null && !hitRack.CanSelect)
                        hitRack = null;
                }
            }
        }
        else if (includeTargetSurface &&
                 Physics.Raycast(ray, out RaycastHit targetHit, _maxRayDistance, ~0, QueryTriggerInteraction.Ignore) &&
                 targetHit.collider != null &&
                 targetHit.collider.GetComponentInParent<TargetBase>() != null)
        {
            endPoint = targetHit.point;
            hoveringTarget = true;
        }

        HoveredButton = hitButton;
        HoveredSlider = hitSlider;
        HoveredRackSlot = hitRackSlot;
        HoveredRack = hitRack;
        HitPoint = endPoint;

        if (_activeDragSlider != null)
            ApplyRayToSlider(_activeDragSlider, ray);

        bool hasHoverOrDrag = HoveredButton != null || HoveredSlider != null || HoveredRackSlot != null || HoveredRack != null || _activeDragSlider != null || hoveringTarget;
        bool shouldShow = showAlways || hasHoverOrDrag;
        if (_lineRenderer != null)
        {
            _lineRenderer.enabled = shouldShow;
            if (shouldShow)
            {
                _lineRenderer.SetPosition(0, _rayOrigin.position);
                _lineRenderer.SetPosition(1, endPoint);
                Color c = hasHoverOrDrag ? _hoverColor : _idleColor;
                _lineRenderer.startColor = c;
                _lineRenderer.endColor = c;
            }
        }
    }

    public bool TryClickHoveredUI(Define.HandSide hand = Define.HandSide.Right)
    {
        if (HoveredSlider != null && HoveredSlider.interactable)
        {
            _activeDragSlider = HoveredSlider;
            if (_rayOrigin != null)
                ApplyRayToSlider(_activeDragSlider, new Ray(_rayOrigin.position, _rayOrigin.forward));
            return true;
        }

        if (HoveredButton != null && HoveredButton.interactable)
        {
            HoveredButton.onClick.Invoke();
            return true;
        }

        if (HoveredRackSlot != null && HoveredRackSlot.CanSelect)
            return HoveredRackSlot.Select(hand);

        if (HoveredRack != null && HoveredRack.CanSelect)
            return HoveredRack.SelectFromRack(hand);

        return false;
    }

    public void ReleaseActiveControl()
    {
        _activeDragSlider = null;
    }

    static void ApplyRayToSlider(Slider slider, Ray ray)
    {
        if (slider == null || !slider.interactable)
            return;

        RectTransform trackRt = slider.handleRect != null && slider.handleRect.parent is RectTransform parentRt
            ? parentRt
            : slider.GetComponent<RectTransform>();
        if (trackRt == null)
            return;

        Plane plane = new Plane(trackRt.forward, trackRt.position);
        if (!plane.Raycast(ray, out float enter) || enter <= 0f)
            return;

        Vector3 worldPoint = ray.GetPoint(enter);
        Vector3 localPoint = trackRt.InverseTransformPoint(worldPoint);
        Rect rect = trackRt.rect;
        if (rect.width <= 0.0001f)
            return;

        float normalized = Mathf.Clamp01((localPoint.x - rect.xMin) / rect.width);
        if (slider.direction == Slider.Direction.RightToLeft)
            normalized = 1f - normalized;

        slider.normalizedValue = normalized;
    }

    void EnsureLineRenderer()
    {
        _lineRenderer = GetComponent<LineRenderer>();
        if (_lineRenderer == null)
            _lineRenderer = gameObject.AddComponent<LineRenderer>();

        _lineRenderer.positionCount = 2;
        _lineRenderer.startWidth = 0.006f;
        _lineRenderer.endWidth = 0.003f;
        _lineRenderer.useWorldSpace = true;
        _lineRenderer.enabled = false;

        if (_lineRenderer.sharedMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                _lineRenderer.material = new Material(shader);
        }
    }
}
