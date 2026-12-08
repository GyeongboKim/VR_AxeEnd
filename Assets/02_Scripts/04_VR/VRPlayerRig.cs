using System.Collections;
using UnityEngine;

public class VRPlayerRig : BaseController
{
    [SerializeField] OVRCameraRig _ovrCameraRig;
    [SerializeField] Transform _headTransform;
    [SerializeField] Transform _leftHandTransform;
    [SerializeField] Transform _rightHandTransform;

    public OVRCameraRig OvrCameraRig => _ovrCameraRig;
    public Transform HeadTransform => _headTransform;
    public Transform LeftHandTransform => _leftHandTransform;
    public Transform RightHandTransform => _rightHandTransform;

    Coroutine _coLeftHaptic;
    Coroutine _coRightHaptic;

    public override bool Init()
    {
        if (!base.Init())
            return false;

        ObjectType = Define.GameObjectType.Player;
        ResolveRigReferences();
        return true;
    }

    void OnEnable()
    {
        ResolveRigReferences();
        Managers.Object?.RegisterPlayerRig(this);
    }

    void OnDisable()
    {
        if (!Managers.IsQuitting)
            Managers.Object?.UnregisterPlayerRig(this);
    }

    public void ResolveRigReferences()
    {
        if (_ovrCameraRig == null)
            _ovrCameraRig = GetComponentInChildren<OVRCameraRig>(true);

        if (_ovrCameraRig != null)
        {
            if (_headTransform == null)
                _headTransform = _ovrCameraRig.centerEyeAnchor;
            if (_leftHandTransform == null)
                _leftHandTransform = _ovrCameraRig.leftHandAnchor != null
                    ? _ovrCameraRig.leftHandAnchor
                    : _ovrCameraRig.leftControllerAnchor;
            if (_rightHandTransform == null)
                _rightHandTransform = _ovrCameraRig.rightHandAnchor != null
                    ? _ovrCameraRig.rightHandAnchor
                    : _ovrCameraRig.rightControllerAnchor;
        }

        if (_headTransform == null && Camera.main != null)
            _headTransform = Camera.main.transform;
    }

    public void TriggerHaptic(Define.HandSide hand, float frequency = 0.5f, float amplitude = 0.5f, float duration = 0.1f)
    {
        if (hand == Define.HandSide.None)
            return;

        if (hand == Define.HandSide.Both)
        {
            StartHapticRoutine(Define.HandSide.Left, OVRInput.Controller.LTouch, frequency, amplitude, duration);
            StartHapticRoutine(Define.HandSide.Right, OVRInput.Controller.RTouch, frequency, amplitude, duration);
        }
        else if (hand == Define.HandSide.Left)
        {
            StartHapticRoutine(Define.HandSide.Left, OVRInput.Controller.LTouch, frequency, amplitude, duration);
        }
        else if (hand == Define.HandSide.Right)
        {
            StartHapticRoutine(Define.HandSide.Right, OVRInput.Controller.RTouch, frequency, amplitude, duration);
        }
    }

    void StartHapticRoutine(Define.HandSide side, OVRInput.Controller mask, float frequency, float amplitude, float duration)
    {
        if (side == Define.HandSide.Left)
        {
            if (_coLeftHaptic != null)
                StopCoroutine(_coLeftHaptic);
            _coLeftHaptic = StartCoroutine(CoHaptic(mask, frequency, amplitude, duration));
        }
        else
        {
            if (_coRightHaptic != null)
                StopCoroutine(_coRightHaptic);
            _coRightHaptic = StartCoroutine(CoHaptic(mask, frequency, amplitude, duration));
        }
    }

    IEnumerator CoHaptic(OVRInput.Controller mask, float frequency, float amplitude, float duration)
    {
        OVRInput.SetControllerVibration(frequency, amplitude, mask);
        yield return new WaitForSecondsRealtime(Mathf.Max(0.01f, duration));
        OVRInput.SetControllerVibration(0f, 0f, mask);
    }
}
