using System.Collections.Generic;
using UnityEngine;

public class MagneticFieldZone : MonoBehaviour
{
    public AxeBase SourceAxe { get; private set; }
    public float FieldRadius { get; private set; } = Define.MAGNET_DEFAULT_RADIUS;
    public float CaptureRadius => Mathf.Max(FieldRadius * 1.85f, 0.22f);
    public float PullStrength { get; private set; } = 28f;

    GameObject _visualSphere;
    Renderer _visualRenderer;
    Vector3 _baseSphereScale = Vector3.one * 0.24f;
    Material _runtimeMat;
    readonly List<AxeBase> _axesSnapshot = new List<AxeBase>();

    public void Setup(Transform targetCenter, Vector3 worldHitPoint, float radius, AxeBase sourceAxe, Material sharedVisualMat = null)
    {
        SourceAxe = sourceAxe;
        FieldRadius = Mathf.Max(0.06f, radius);
        PullStrength = 28f;

        if (targetCenter != null)
            transform.SetParent(targetCenter, true);
        transform.position = worldHitPoint;

        EnsureVisualSphere(sharedVisualMat);
        UpdateSphereScale();

        bool blackout = Managers.Game != null && Managers.Game.IsBlackoutActive;
        SetVisualsVisible(!blackout);
    }

    void Update()
    {
        if (_visualSphere == null)
            return;

        float pulse = 1.0f + 0.08f * Mathf.Sin(Time.time * 5.5f);
        _visualSphere.transform.localScale = _baseSphereScale * pulse;
    }

    void FixedUpdate()
    {
        if (Managers.Object == null || Managers.Object.ActiveAxes.Count == 0)
            return;

        if (Managers.Game != null && Managers.Game.State != Define.GameState.Playing)
            return;

        _axesSnapshot.Clear();
        foreach (AxeBase active in Managers.Object.ActiveAxes)
            _axesSnapshot.Add(active);

        for (int i = 0; i < _axesSnapshot.Count; i++)
        {
            AxeBase axe = _axesSnapshot[i];
            if (axe != null && axe != SourceAxe && axe.State == Define.AxeState.Thrown && axe.AxeType != Define.AxeType.Phantom)
                ApplyMagneticPullToAxe(axe, Time.fixedDeltaTime);
        }
    }

    public bool ApplyMagneticPullToAxe(AxeBase axe, float deltaTime)
    {
        if (axe == null || axe == SourceAxe || axe.State != Define.AxeState.Thrown || axe.Rb == null || deltaTime <= 0f)
            return false;

        Vector3 vel = axe.Rb.linearVelocity;
        float speed = vel.magnitude;
        if (speed < 0.05f)
            return false;

        Vector3 nextPos = axe.transform.position + vel * deltaTime;
        Vector3 closest = ClosestPointOnSegment(axe.transform.position, nextPos, transform.position);
        if (Vector3.Distance(closest, transform.position) > CaptureRadius)
            return false;

        Vector3 toCenter = transform.position - axe.transform.position;
        if (toCenter.sqrMagnitude > 0.00001f)
        {
            Vector3 desiredVel = toCenter.normalized * speed;
            axe.Rb.linearVelocity = Vector3.Lerp(vel, desiredVel, Mathf.Clamp01(PullStrength * deltaTime));

            Vector3 dir = vel / speed;
            Vector3 targetAxisPoint = transform.position - dir * Vector3.Dot(toCenter, dir);
            axe.transform.position = Vector3.MoveTowards(axe.transform.position, targetAxisPoint, speed * 0.45f * deltaTime);
        }

        return true;
    }

    public void BoostField()
    {
        FieldRadius = Mathf.Min(0.36f, FieldRadius * 1.25f);
        PullStrength = Mathf.Min(60f, PullStrength * 1.25f);
        UpdateSphereScale();
    }

    public void SetVisualsVisible(bool visible)
    {
        if (_visualRenderer != null)
            _visualRenderer.enabled = visible;
    }

    void EnsureVisualSphere(Material sharedVisualMat)
    {
        if (_visualSphere == null)
        {
            Transform existing = transform.Find("FieldSphere");
            if (existing != null)
                _visualSphere = existing.gameObject;
        }

        if (_visualSphere == null)
        {
            _visualSphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _visualSphere.name = "FieldSphere";
            _visualSphere.transform.SetParent(transform, false);

            Collider col = _visualSphere.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }
        }

        _visualRenderer = _visualSphere.GetComponent<Renderer>();
        if (_visualRenderer != null)
            _visualRenderer.sharedMaterial = sharedVisualMat != null ? sharedVisualMat : GetOrCreateRuntimeMaterial();
    }

    void UpdateSphereScale()
    {
        float diameter = FieldRadius * 2f;
        _baseSphereScale = new Vector3(diameter, diameter, diameter);
        if (_visualSphere != null)
            _visualSphere.transform.localScale = _baseSphereScale;
    }

    Material GetOrCreateRuntimeMaterial()
    {
        if (_runtimeMat != null)
            return _runtimeMat;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        _runtimeMat = new Material(shader);
        Color aura = new Color(0.95f, 0.25f, 0.55f, 0.28f);
        if (_runtimeMat.HasProperty("_BaseColor"))
            _runtimeMat.SetColor("_BaseColor", aura);
        _runtimeMat.color = aura;
        if (_runtimeMat.HasProperty("_Surface"))
            _runtimeMat.SetFloat("_Surface", 1f);
        if (_runtimeMat.HasProperty("_SrcBlend"))
            _runtimeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (_runtimeMat.HasProperty("_DstBlend"))
            _runtimeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (_runtimeMat.HasProperty("_ZWrite"))
            _runtimeMat.SetInt("_ZWrite", 0);
        _runtimeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        _runtimeMat.renderQueue = 3000;
        return _runtimeMat;
    }

    static Vector3 ClosestPointOnSegment(Vector3 a, Vector3 b, Vector3 p)
    {
        Vector3 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq <= 0.000001f)
            return a;

        float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / lenSq);
        return a + ab * t;
    }
}
