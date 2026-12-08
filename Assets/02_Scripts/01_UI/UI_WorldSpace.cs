using UnityEngine;

public class UI_WorldSpace : UI_Base
{
    [SerializeField] protected bool _billboardToHead = false;
    [SerializeField] protected bool _yawOnlyBillboard = true;

    Canvas _canvas;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        _canvas = gameObject.GetOrAddComponent<Canvas>();
        _canvas.renderMode = RenderMode.WorldSpace;
        _canvas.worldCamera = GetHeadCamera();

        return true;
    }

    protected virtual void LateUpdate()
    {
        if (!_billboardToHead)
            return;

        Transform head = GetHeadTransform();
        if (head == null)
            return;

        Vector3 dir = transform.position - head.position;
        if (_yawOnlyBillboard)
            dir.y = 0f;

        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir.normalized);
    }

    public void PlaceInFrontOfHead(float distance = 2.0f, float heightOffset = 0f)
    {
        Transform head = GetHeadTransform();
        if (head == null)
            return;

        Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = head.forward;

        forward.Normalize();
        transform.position = head.position + forward * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(forward);
    }

    public virtual void CloseWorldSpaceUI()
    {
        Managers.UI.CloseWorldSpaceUI(this);
    }

    Transform GetHeadTransform()
    {
        if (Managers.Object != null && Managers.Object.PlayerRig != null && Managers.Object.PlayerRig.HeadTransform != null)
            return Managers.Object.PlayerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }

    Camera GetHeadCamera()
    {
        Transform head = GetHeadTransform();
        if (head != null)
        {
            Camera headCam = head.GetComponent<Camera>();
            if (headCam != null)
                return headCam;
        }

        return Camera.main;
    }
}
