using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class VRThrowController : MonoBehaviour
{
    [Header("VR References")]
    [SerializeField] VRPlayerRig _playerRig;
    [SerializeField] VRUIRayPointer _uiRayPointer;
    [SerializeField] float _throwVelocityScale = 1.35f;
    [SerializeField] float _minThrowSpeed = 2.0f;

    [Header("Desktop Test Fallback (Auto when no HMD)")]
    [SerializeField] float _desktopMoveSpeed = 2.5f;
    [SerializeField] float _desktopThrowSpeed = 14.0f;
    [SerializeField] float _desktopUpwardArc = 1.6f;

    AxeBase _heldAxe;
    Define.HandSide _heldHand = Define.HandSide.None;
    bool _awaitingResolution;
    bool _desktopHolding;
    float _regrabCooldown;

    readonly Queue<Vector3> _leftVelHistory = new Queue<Vector3>();
    readonly Queue<Vector3> _rightVelHistory = new Queue<Vector3>();
    Vector3 _prevLeftPos;
    Vector3 _prevRightPos;
    bool _hasPrevHandPos;

    void Awake()
    {
        if (_playerRig == null)
            _playerRig = GetComponent<VRPlayerRig>();
        if (_uiRayPointer == null)
            _uiRayPointer = GetComponentInChildren<VRUIRayPointer>();
        if (_uiRayPointer == null)
            _uiRayPointer = gameObject.AddComponent<VRUIRayPointer>();
    }

    void Start()
    {
        if (!OVRManager.isHmdPresent && _playerRig != null && _playerRig.OvrCameraRig != null)
        {
            Transform trackingSpace = _playerRig.OvrCameraRig.trackingSpace;
            if (trackingSpace != null && trackingSpace.localPosition.y < 0.5f)
                trackingSpace.localPosition = new Vector3(0f, 1.6f, 0f);
        }
    }

    void OnEnable()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnPenaltyAxeConsumed += HandlePenaltyAxeConsumed;
            Managers.Game.OnAxeTimedOut += HandleAxeTimedOut;
            Managers.Game.OnActiveWeaponChanged += HandleActiveWeaponChanged;
            Managers.Game.OnStateChanged += HandleGameStateChanged;
        }
    }

    void OnDisable()
    {
        if (Managers.Game != null)
        {
            Managers.Game.OnPenaltyAxeConsumed -= HandlePenaltyAxeConsumed;
            Managers.Game.OnAxeTimedOut -= HandleAxeTimedOut;
            Managers.Game.OnActiveWeaponChanged -= HandleActiveWeaponChanged;
            Managers.Game.OnStateChanged -= HandleGameStateChanged;
        }
    }

    public void OnStageStarted()
    {
        ReleaseAndDespawnHeldAxe();
        _awaitingResolution = false;
        _desktopHolding = false;
        _regrabCooldown = 0f;
    }

    void Update()
    {
        if (Managers.Game == null)
            return;

        if (_regrabCooldown > 0f)
            _regrabCooldown -= Time.deltaTime;

        UpdateHandVelocitySamples();

        if (OVRManager.isHmdPresent)
            UpdateVRInput();
        else
            UpdateDesktopFallback();
    }

    void UpdateVRInput()
    {
        Transform rightHand = _playerRig != null ? _playerRig.RightHandTransform : null;
        Transform leftHand = _playerRig != null ? _playerRig.LeftHandTransform : null;
        bool isMenuState = Managers.Game.State != Define.GameState.Playing;

        _uiRayPointer.UpdatePointer(rightHand != null ? rightHand : leftHand, isMenuState);

        bool rightDown = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        bool rightUp = OVRInput.GetUp(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        bool rightHeld = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.RTouch);

        bool leftDown = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);
        bool leftUp = OVRInput.GetUp(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);
        bool leftHeld = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, OVRInput.Controller.LTouch);

        if (isMenuState)
        {
            if (rightDown || leftDown)
            {
                if (_uiRayPointer.TryClickHoveredUI())
                    _playerRig?.TriggerHaptic(rightDown ? Define.HandSide.Right : Define.HandSide.Left, 0.3f, 0.3f, 0.05f);
            }
            return;
        }

        if (_heldAxe == null)
        {
            if (rightDown && _uiRayPointer.IsHoveringUI)
            {
                if (_uiRayPointer.TryClickHoveredUI())
                {
                    _playerRig?.TriggerHaptic(Define.HandSide.Right, 0.3f, 0.3f, 0.05f);
                    return;
                }
            }

            if (!CanGrabNextWeapon())
                return;

            if (rightDown && rightHand != null)
                GrabCurrentWeapon(Define.HandSide.Right, rightHand);
            else if (leftDown && leftHand != null)
                GrabCurrentWeapon(Define.HandSide.Left, leftHand);
        }
        else
        {
            bool requiresTwoHands = _heldAxe.AxeData != null && _heldAxe.AxeData.requiresTwoHands;

            if (requiresTwoHands)
            {
                if (rightUp || leftUp)
                {
                    if (!rightHeld && !leftHeld)
                        ReleaseAndThrowVR(_heldHand);
                    else if (rightHeld && leftHeld)
                        return;
                    else
                        ReleaseAndThrowVR(rightUp ? Define.HandSide.Right : Define.HandSide.Left);
                }
                return;
            }

            if ((_heldHand == Define.HandSide.Right && rightUp) ||
                (_heldHand == Define.HandSide.Left && leftUp))
            {
                ReleaseAndThrowVR(_heldHand);
            }
        }
    }

    void UpdateDesktopFallback()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        Transform rigRoot = _playerRig != null ? _playerRig.transform : transform;
        if (kb != null)
        {
            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += Vector3.forward;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move += Vector3.back;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += Vector3.right;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move += Vector3.left;

            if (move.sqrMagnitude > 0.001f)
                rigRoot.position += move.normalized * (_desktopMoveSpeed * Time.deltaTime);

            if (Managers.Game.State == Define.GameState.Playing)
            {
                if (kb.digit1Key.wasPressedThisFrame) Managers.Game.EquipStorageWeapon(0);
                if (kb.digit2Key.wasPressedThisFrame) Managers.Game.EquipStorageWeapon(1);
                if (kb.digit3Key.wasPressedThisFrame) Managers.Game.EquipStorageWeapon(2);
            }
            else if ((Managers.Game.State == Define.GameState.GameOver || Managers.Game.State == Define.GameState.Ending) &&
                     kb.rKey.wasPressedThisFrame)
            {
                Managers.UI?.CloseAllPopupUI();
                Managers.Game.StartNewRun();
                return;
            }
        }

        if (Managers.Game.State != Define.GameState.Playing || mouse == null)
            return;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
                return;

            if (_heldAxe == null && CanGrabNextWeapon())
            {
                Transform cam = GetHeadOrCameraTransform();
                if (cam != null)
                {
                    GrabCurrentWeapon(Define.HandSide.Right, cam, new Vector3(0.22f, -0.18f, 0.55f));
                    _desktopHolding = _heldAxe != null;
                }
            }
        }

        if (_desktopHolding && mouse.leftButton.wasReleasedThisFrame)
        {
            _desktopHolding = false;
            if (_heldAxe != null)
                ThrowFromMouseRay(mouse.position.ReadValue());
        }
    }

    bool CanGrabNextWeapon()
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return false;

        if (!Managers.Game.HasActiveWeapon)
            return false;

        if (_awaitingResolution || _regrabCooldown > 0f)
            return false;

        return true;
    }

    void GrabCurrentWeapon(Define.HandSide hand, Transform attachParent, Vector3 localOffset = default)
    {
        if (Managers.Object == null || attachParent == null)
            return;

        Define.AxeType weaponType = Managers.Game.CurrentWeaponType;
        Vector3 spawnPos = attachParent.TransformPoint(localOffset);
        AxeBase axe = Managers.Object.SpawnAxe(weaponType, spawnPos, attachParent.rotation, attachParent);
        if (axe == null)
            return;

        axe.transform.localPosition = localOffset;
        axe.transform.localRotation = Quaternion.identity;

        _heldAxe = axe;
        _heldHand = hand;
        _heldAxe.OnGrab(hand);
        _playerRig?.TriggerHaptic(hand, 0.35f, 0.3f, 0.06f);
    }

    void ReleaseAndThrowVR(Define.HandSide hand)
    {
        if (_heldAxe == null)
            return;

        Vector3 controllerVel = GetWorldHandVelocity(hand) * _throwVelocityScale;
        if (controllerVel.magnitude < _minThrowSpeed)
        {
            Transform handTf = hand == Define.HandSide.Left
                ? (_playerRig != null ? _playerRig.LeftHandTransform : null)
                : (_playerRig != null ? _playerRig.RightHandTransform : null);
            Vector3 forward = handTf != null ? handTf.forward : Vector3.forward;
            controllerVel = forward * _minThrowSpeed;
        }

        Vector3 angularVel = _heldAxe.transform.right * 12f;
        ExecuteThrow(_heldAxe, controllerVel, angularVel, hand);
    }

    void ThrowFromMouseRay(Vector2 screenPosition)
    {
        Camera cam = GetHeadCamera();
        Vector3 dir = cam != null
            ? cam.ScreenPointToRay(screenPosition).direction.normalized
            : Vector3.forward;

        Vector3 velocity = dir * _desktopThrowSpeed + Vector3.up * _desktopUpwardArc;
        Vector3 angularVel = (cam != null ? cam.transform.right : Vector3.right) * 14f;
        ExecuteThrow(_heldAxe, velocity, angularVel, Define.HandSide.Right);
    }

    void ExecuteThrow(AxeBase axe, Vector3 velocity, Vector3 angularVelocity, Define.HandSide hand)
    {
        bool isInfinite = axe.AxeData != null && axe.AxeData.isInfiniteThrows;

        _heldAxe = null;
        _heldHand = Define.HandSide.None;

        if (isInfinite)
        {
            _awaitingResolution = false;
            _regrabCooldown = 0.08f;
        }
        else
        {
            _awaitingResolution = true;
            axe.OnResolved += HandleThrownAxeResolved;
        }

        axe.OnReleaseThrow(velocity, angularVelocity);
        _playerRig?.TriggerHaptic(hand, 0.55f, 0.6f, 0.08f);
    }

    void HandleThrownAxeResolved(AxeBase axe, bool hitTarget)
    {
        if (axe != null)
            axe.OnResolved -= HandleThrownAxeResolved;

        _awaitingResolution = false;
    }

    void HandlePenaltyAxeConsumed(Define.AxeType consumedType, bool brokeGlass)
    {
        ReleaseAndDespawnHeldAxe();
        _awaitingResolution = false;
        _desktopHolding = false;
    }

    void HandleAxeTimedOut(Define.AxeType timedOutType)
    {
        ReleaseAndDespawnHeldAxe();
        _awaitingResolution = false;
        _desktopHolding = false;
    }

    void HandleActiveWeaponChanged(Define.AxeType newType, bool isStorageWeapon)
    {
        if (_heldAxe != null && _heldAxe.AxeType != newType)
        {
            ReleaseAndDespawnHeldAxe();
            _desktopHolding = false;
        }
    }

    void HandleGameStateChanged(Define.GameState newState)
    {
        if (newState != Define.GameState.Playing)
        {
            ReleaseAndDespawnHeldAxe();
            _awaitingResolution = false;
            _desktopHolding = false;
        }
    }

    void ReleaseAndDespawnHeldAxe()
    {
        if (_heldAxe == null)
            return;

        AxeBase toDespawn = _heldAxe;
        _heldAxe = null;
        _heldHand = Define.HandSide.None;

        toDespawn.OnResolved -= HandleThrownAxeResolved;
        if (Managers.Object != null)
            Managers.Object.DespawnAxe(toDespawn);
        else
            Destroy(toDespawn.gameObject);
    }

    void UpdateHandVelocitySamples()
    {
        if (_playerRig == null)
            return;

        Transform left = _playerRig.LeftHandTransform;
        Transform right = _playerRig.RightHandTransform;

        if (!_hasPrevHandPos)
        {
            _prevLeftPos = left != null ? left.position : Vector3.zero;
            _prevRightPos = right != null ? right.position : Vector3.zero;
            _hasPrevHandPos = true;
            return;
        }

        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        if (left != null)
        {
            EnqueueVelocity(_leftVelHistory, (left.position - _prevLeftPos) / dt);
            _prevLeftPos = left.position;
        }
        if (right != null)
        {
            EnqueueVelocity(_rightVelHistory, (right.position - _prevRightPos) / dt);
            _prevRightPos = right.position;
        }
    }

    static void EnqueueVelocity(Queue<Vector3> queue, Vector3 vel)
    {
        queue.Enqueue(vel);
        while (queue.Count > 6)
            queue.Dequeue();
    }

    Vector3 GetWorldHandVelocity(Define.HandSide hand)
    {
        OVRInput.Controller controller = hand == Define.HandSide.Left
            ? OVRInput.Controller.LTouch
            : OVRInput.Controller.RTouch;

        Vector3 ovrLocalVel = OVRInput.GetLocalControllerVelocity(controller);
        if (ovrLocalVel.sqrMagnitude > 0.04f)
        {
            Transform trackingSpace = _playerRig != null && _playerRig.OvrCameraRig != null
                ? _playerRig.OvrCameraRig.trackingSpace
                : null;
            return trackingSpace != null ? trackingSpace.TransformDirection(ovrLocalVel) : ovrLocalVel;
        }

        Queue<Vector3> history = hand == Define.HandSide.Left ? _leftVelHistory : _rightVelHistory;
        if (history.Count == 0)
            return Vector3.zero;

        Vector3 sum = Vector3.zero;
        foreach (Vector3 v in history)
            sum += v;
        return sum / history.Count;
    }

    Transform GetHeadOrCameraTransform()
    {
        if (_playerRig != null && _playerRig.HeadTransform != null)
            return _playerRig.HeadTransform;

        Camera cam = Camera.main;
        return cam != null ? cam.transform : null;
    }

    Camera GetHeadCamera()
    {
        Transform head = GetHeadOrCameraTransform();
        if (head != null)
        {
            Camera cam = head.GetComponent<Camera>();
            if (cam != null)
                return cam;
        }
        return Camera.main;
    }
}
