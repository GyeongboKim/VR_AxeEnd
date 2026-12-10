using UnityEngine;
using UnityEngine.UI;

public class VRUIRayPointer : MonoBehaviour
{
    [SerializeField] float _maxRayDistance = 10f;
    [SerializeField] LayerMask _uiLayerMask = 1 << 5;
    [SerializeField] Color _idleColor = new Color(0.4f, 0.8f, 1f, 0.7f);
    [SerializeField] Color _hoverColor = new Color(0.2f, 1f, 0.5f, 1f);

    public bool IsHoveringUI => HoveredButton != null;
    public Button HoveredButton { get; private set; }
    public Vector3 HitPoint { get; private set; }

    LineRenderer _lineRenderer;
    Transform _rayOrigin;

    void Awake()
    {
        EnsureLineRenderer();
    }

    public void SetRayOrigin(Transform origin)
    {
        _rayOrigin = origin;
    }

    public void UpdatePointer(Transform origin, bool showAlways)
    {
        if (origin != null)
            _rayOrigin = origin;

        if (_rayOrigin == null)
        {
            HoveredButton = null;
            if (_lineRenderer != null)
                _lineRenderer.enabled = false;
            return;
        }

        Ray ray = new Ray(_rayOrigin.position, _rayOrigin.forward);
        Button hitButton = null;
        Vector3 endPoint = _rayOrigin.position + _rayOrigin.forward * _maxRayDistance;

        if (Physics.Raycast(ray, out RaycastHit hit, _maxRayDistance, _uiLayerMask, QueryTriggerInteraction.Collide))
        {
            endPoint = hit.point;
            hitButton = hit.collider.GetComponentInParent<Button>();
            if (hitButton != null && !hitButton.interactable)
                hitButton = null;
        }

        HoveredButton = hitButton;
        HitPoint = endPoint;

        bool shouldShow = showAlways || HoveredButton != null;
        if (_lineRenderer != null)
        {
            _lineRenderer.enabled = shouldShow;
            if (shouldShow)
            {
                _lineRenderer.SetPosition(0, _rayOrigin.position);
                _lineRenderer.SetPosition(1, endPoint);
                Color c = HoveredButton != null ? _hoverColor : _idleColor;
                _lineRenderer.startColor = c;
                _lineRenderer.endColor = c;
            }
        }
    }

    public bool TryClickHoveredUI()
    {
        if (HoveredButton == null || !HoveredButton.interactable)
            return false;

        HoveredButton.onClick.Invoke();
        return true;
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
