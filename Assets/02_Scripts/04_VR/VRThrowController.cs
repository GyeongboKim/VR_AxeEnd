using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class VRThrowController : MonoBehaviour
{
    [Header("VR References")]
    [SerializeField] VRPlayerRig _playerRig;
    [SerializeField] VRUIRayPointer _uiRayPointer;
    [SerializeField] float _throwVelocityScale = 1.38f;
    [SerializeField] float _minThrowSpeed = 2.2f;
    [SerializeField] float _leverArmVelocityScale = 0.65f;
    [SerializeField] float _throwArcLoftRatio = 0.085f;
    [SerializeField, Range(0f, 1f)] float _spinAssistStrength = 0.58f;

    [Header("Desktop Test Fallback (Auto when no HMD)")]
    [SerializeField] float _desktopMoveSpeed = 2.5f;
    [SerializeField] float _desktopTurnSpeed = 115f;
    [SerializeField] float _desktopMouseLookSensitivity = 0.18f;
    [SerializeField] float _desktopThrowSpeed = 14.0f;
    [SerializeField] float _desktopUpwardArc = 1.6f;
    [SerializeField] float _desktopSpinSpeed = 22.0f;

    public struct VRHandInputSample
    {
        public float IndexAxis;
        public bool IndexButtonDown;
        public bool IndexButtonHeld;
        public bool FaceOneHeld;
        public bool FaceTwoHeld;
        public bool FaceOneDown;
        public bool FaceTwoDown;
    }

    public struct HandKinematicsSample
    {
        public float Time;
        public Vector3 WorldPos;
        public Vector3 LinearVel;
        public Vector3 AngularVel;
    }

    public class HandGrabTracker
    {
        public const float GrabIndexThreshold = 0.55f;
        public const float ReleaseIndexThreshold = 0.20f;

        public bool IsGrabComboActive { get; private set; }
        public bool IsAnyGrabButtonHeld { get; private set; }
        public bool IsRearmed { get; private set; } = true;
        public bool CanTriggerGrab => IsGrabComboActive && IsRearmed;

        public void Update(VRHandInputSample sample)
        {
            bool hasAnalog = sample.IndexAxis > 0.001f;
            bool indexPressedForGrab = sample.IndexButtonHeld || sample.IndexAxis >= GrabIndexThreshold;
            bool indexHeldForKeep = hasAnalog ? (sample.IndexAxis >= ReleaseIndexThreshold) : sample.IndexButtonHeld;
            bool faceHeld = sample.FaceOneHeld || sample.FaceTwoHeld;

            IsGrabComboActive = indexPressedForGrab && faceHeld;
            IsAnyGrabButtonHeld = indexHeldForKeep || faceHeld;

            if (!IsAnyGrabButtonHeld)
                IsRearmed = true;
        }

        public void ConsumeGrab()
        {
            IsRearmed = false;
        }

        public void DisarmUntilAllReleased()
        {
            IsRearmed = false;
        }

        public void Reset()
        {
            IsGrabComboActive = false;
            IsAnyGrabButtonHeld = false;
            IsRearmed = true;
        }
    }

    AxeBase _leftHeldAxe;
    AxeBase _rightHeldAxe;
    readonly HashSet<AxeBase> _inFlightAxes = new HashSet<AxeBase>();
    readonly List<RaycastResult> _desktopUiRaycastResults = new List<RaycastResult>();
    bool _desktopHoldingRight;
    bool _desktopHoldingLeft;
    bool _twoHandLatched;
    bool _rightRackLatched;
    bool _leftRackLatched;
    bool _prevRightIndexPressed;
    bool _prevLeftIndexPressed;
    float _regrabCooldown;
    float _desktopPitch;

    int HeldCount => (_leftHeldAxe != null ? 1 : 0) + (_rightHeldAxe != null ? 1 : 0);
    public int HeldWeaponCount => HeldCount;

    readonly HandGrabTracker _leftGrabTracker = new HandGrabTracker();
    readonly HandGrabTracker _rightGrabTracker = new HandGrabTracker();
    readonly List<HandKinematicsSample> _leftKinematicsHistory = new List<HandKinematicsSample>();
    readonly List<HandKinematicsSample> _rightKinematicsHistory = new List<HandKinematicsSample>();
    Vector3 _prevLeftPos;
    Vector3 _prevRightPos;
    Quaternion _prevLeftRot = Quaternion.identity;
    Quaternion _prevRightRot = Quaternion.identity;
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
        if (WizardRightHandWeapon.ActiveSelector != null)
            WizardRightHandWeapon.ActiveSelector.CancelSelectionAndResolve();

        ReleaseAndDespawnAllHeldAxes();
        ClearInFlightSubscriptions();
        _desktopHoldingRight = false;
        _desktopHoldingLeft = false;
        _twoHandLatched = false;
        _rightRackLatched = false;
        _leftRackLatched = false;
        _prevRightIndexPressed = false;
        _prevLeftIndexPressed = false;
        _regrabCooldown = 0f;
        _leftGrabTracker.DisarmUntilAllReleased();
        _rightGrabTracker.DisarmUntilAllReleased();
    }

    public bool SelectActiveWeaponFromRack(Define.HandSide preferredHand = Define.HandSide.Right)
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return false;

        Define.HandSide hand = preferredHand == Define.HandSide.Left ? Define.HandSide.Left : Define.HandSide.Right;
        if (GetHeldAxe(hand) != null)
        {
            Define.HandSide altHand = hand == Define.HandSide.Right ? Define.HandSide.Left : Define.HandSide.Right;
            if (Managers.Game.IsDualWieldEnabled && GetHeldAxe(altHand) == null)
                hand = altHand;
            else
                return false;
        }

        if (!CanGrabForHand(hand))
            return false;

        if (OVRManager.isHmdPresent)
        {
            Transform handTf = GetHandTransform(hand);
            if (handTf == null)
                return false;

            GrabForHand(hand, handTf, useGripOffset: true);
            if (GetHeldAxe(hand) == null)
                return false;

            SetRackLatched(hand, true);
            GetGrabTracker(hand).DisarmUntilAllReleased();
            _playerRig?.TriggerHaptic(hand, 0.4f, 0.35f, 0.06f);
            TargetBase.RaiseSpecialActionFeedback("거치대에서 도끼를 집었습니다! 트리거+A/B로 쥐고 던지세요", new Color(0.55f, 0.92f, 1f));
            return true;
        }

        Transform cam = GetHeadOrCameraTransform();
        if (cam == null)
            return false;

        Vector3 offset = hand == Define.HandSide.Left
            ? new Vector3(-0.22f, -0.18f, 0.55f)
            : new Vector3(0.22f, -0.18f, 0.55f);
        GrabForHand(hand, cam, offset);
        if (GetHeldAxe(hand) == null)
            return false;

        _desktopHoldingRight = false;
        _desktopHoldingLeft = false;
        TargetBase.RaiseSpecialActionFeedback("거치대에서 도끼를 집었습니다! 과녁을 보고 좌클릭으로 던지세요", new Color(0.55f, 0.92f, 1f));
        return true;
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
        bool dualWield = Managers.Game.IsDualWieldEnabled;

        VRHandInputSample rightSample = SampleOVRHandInput(OVRInput.Controller.RTouch, ref _prevRightIndexPressed);
        VRHandInputSample leftSample = SampleOVRHandInput(OVRInput.Controller.LTouch, ref _prevLeftIndexPressed);
        _rightGrabTracker.Update(rightSample);
        _leftGrabTracker.Update(leftSample);

        UpdateRackLatchRelease(Define.HandSide.Right, rightSample, _rightGrabTracker);
        UpdateRackLatchRelease(Define.HandSide.Left, leftSample, _leftGrabTracker);

        Transform rayOrigin = rightHand != null ? rightHand : leftHand;
        if (dualWield && _rightHeldAxe != null && _leftHeldAxe == null && leftHand != null)
            rayOrigin = leftHand;

        if (WizardRightHandWeapon.IsAwaitingZoneSelection)
        {
            _uiRayPointer.UpdatePointer(rayOrigin, showAlways: true, includeTargetSurface: true);

            bool rightDownSel = rightSample.IndexButtonDown || rightSample.FaceOneDown || rightSample.FaceTwoDown;
            bool leftDownSel = leftSample.IndexButtonDown || leftSample.FaceOneDown || leftSample.FaceTwoDown;
            if (rightDownSel || leftDownSel)
            {
                if (rightDownSel) _rightGrabTracker.DisarmUntilAllReleased();
                if (leftDownSel) _leftGrabTracker.DisarmUntilAllReleased();

                Transform selectOrigin = rightDownSel && rightHand != null ? rightHand : (leftHand != null ? leftHand : rayOrigin);
                if (selectOrigin != null &&
                    WizardRightHandWeapon.TryConfirmZoneSelectionByRay(new Ray(selectOrigin.position, selectOrigin.forward)))
                {
                    _playerRig?.TriggerHaptic(rightDownSel ? Define.HandSide.Right : Define.HandSide.Left, 0.45f, 0.45f, 0.07f);
                }
            }
            return;
        }

        _uiRayPointer.UpdatePointer(rayOrigin, isMenuState);

        if (_uiRayPointer.IsDraggingSlider && !rightSample.IndexButtonHeld && !leftSample.IndexButtonHeld)
            _uiRayPointer.ReleaseActiveControl();

        if (isMenuState)
        {
            if (rightSample.IndexButtonDown || leftSample.IndexButtonDown)
            {
                Define.HandSide clickHand = rightSample.IndexButtonDown ? Define.HandSide.Right : Define.HandSide.Left;
                if (_uiRayPointer.TryClickHoveredUI(clickHand))
                {
                    if (rightSample.IndexButtonDown) _rightGrabTracker.DisarmUntilAllReleased();
                    if (leftSample.IndexButtonDown) _leftGrabTracker.DisarmUntilAllReleased();
                    _playerRig?.TriggerHaptic(clickHand, 0.3f, 0.3f, 0.05f);
                }
            }
            return;
        }

        AxeBase activeSingleHeld = GetSingleHeldAxe(out Define.HandSide primaryHand);
        if (activeSingleHeld != null && activeSingleHeld.RequiresTwoHands)
        {
            Define.HandSide otherHand = primaryHand == Define.HandSide.Right ? Define.HandSide.Left : Define.HandSide.Right;
            HandGrabTracker otherTracker = GetGrabTracker(otherHand);
            if (GetRackLatched(primaryHand))
            {
                if (otherTracker.IsGrabComboActive)
                {
                    _twoHandLatched = true;
                    otherTracker.ConsumeGrab();
                    SetRackLatched(primaryHand, false);
                    _playerRig?.TriggerHaptic(otherHand, 0.4f, 0.35f, 0.06f);
                }
                else
                {
                    UpdateTwoHandedHeldPose(activeSingleHeld, primaryHand, _rightGrabTracker.IsAnyGrabButtonHeld, _leftGrabTracker.IsAnyGrabButtonHeld);
                    return;
                }
            }

            if (!_twoHandLatched && otherTracker.IsGrabComboActive)
            {
                _twoHandLatched = true;
                otherTracker.ConsumeGrab();
                _playerRig?.TriggerHaptic(otherHand, 0.4f, 0.35f, 0.06f);
            }

            if (!_rightGrabTracker.IsAnyGrabButtonHeld && !_leftGrabTracker.IsAnyGrabButtonHeld)
            {
                if (_twoHandLatched)
                    ReleaseAndThrowTwoHandedVR(primaryHand, otherHand, activeSingleHeld);
                else
                    CancelHeldAxeWithoutThrow(primaryHand, "큰 도끼는 양손으로 함께 잡은 뒤 모두 놓아 던지세요!");

                _twoHandLatched = false;
                return;
            }

            UpdateTwoHandedHeldPose(activeSingleHeld, primaryHand, _rightGrabTracker.IsAnyGrabButtonHeld, _leftGrabTracker.IsAnyGrabButtonHeld);
            return;
        }

        if (dualWield)
        {
            if (((rightSample.IndexButtonDown && _rightHeldAxe == null) || (leftSample.IndexButtonDown && _leftHeldAxe == null)) &&
                _uiRayPointer.IsHoveringUI)
            {
                Define.HandSide clickHand = rightSample.IndexButtonDown && _rightHeldAxe == null
                    ? Define.HandSide.Right
                    : Define.HandSide.Left;
                if (_uiRayPointer.TryClickHoveredUI(clickHand))
                {
                    if (clickHand == Define.HandSide.Right) _rightGrabTracker.DisarmUntilAllReleased();
                    else _leftGrabTracker.DisarmUntilAllReleased();
                    _playerRig?.TriggerHaptic(clickHand, 0.3f, 0.3f, 0.05f);
                    return;
                }
            }

            if (_rightHeldAxe == null && _rightGrabTracker.CanTriggerGrab && !_uiRayPointer.IsHoveringUI &&
                rightHand != null && CanGrabForHand(Define.HandSide.Right))
            {
                _rightGrabTracker.ConsumeGrab();
                GrabForHand(Define.HandSide.Right, rightHand, useGripOffset: true);
            }

            if (_leftHeldAxe == null && _leftGrabTracker.CanTriggerGrab && !_uiRayPointer.IsHoveringUI &&
                leftHand != null && CanGrabForHand(Define.HandSide.Left))
            {
                _leftGrabTracker.ConsumeGrab();
                GrabForHand(Define.HandSide.Left, leftHand, useGripOffset: true);
            }

            if (_rightHeldAxe != null && !_rightHeldAxe.RequiresTwoHands && !_rightRackLatched && !_rightGrabTracker.IsAnyGrabButtonHeld)
                ReleaseAndThrowVR(Define.HandSide.Right);
            if (_leftHeldAxe != null && !_leftHeldAxe.RequiresTwoHands && !_leftRackLatched && !_leftGrabTracker.IsAnyGrabButtonHeld)
                ReleaseAndThrowVR(Define.HandSide.Left);

            return;
        }

        if (activeSingleHeld == null)
        {
            if ((rightSample.IndexButtonDown || leftSample.IndexButtonDown) && _uiRayPointer.IsHoveringUI)
            {
                Define.HandSide clickHand = rightSample.IndexButtonDown ? Define.HandSide.Right : Define.HandSide.Left;
                if (_uiRayPointer.TryClickHoveredUI(clickHand))
                {
                    if (rightSample.IndexButtonDown) _rightGrabTracker.DisarmUntilAllReleased();
                    if (leftSample.IndexButtonDown) _leftGrabTracker.DisarmUntilAllReleased();
                    _playerRig?.TriggerHaptic(clickHand, 0.3f, 0.3f, 0.05f);
                    return;
                }
            }

            if (_rightGrabTracker.CanTriggerGrab && !_uiRayPointer.IsHoveringUI && rightHand != null && CanGrabForHand(Define.HandSide.Right))
            {
                _rightGrabTracker.ConsumeGrab();
                GrabForHand(Define.HandSide.Right, rightHand, useGripOffset: true);
            }
            else if (_leftGrabTracker.CanTriggerGrab && !_uiRayPointer.IsHoveringUI && leftHand != null && CanGrabForHand(Define.HandSide.Left))
            {
                _leftGrabTracker.ConsumeGrab();
                GrabForHand(Define.HandSide.Left, leftHand, useGripOffset: true);
            }
        }
        else if (!GetRackLatched(primaryHand))
        {
            HandGrabTracker singleTracker = GetGrabTracker(primaryHand);
            if (!singleTracker.IsAnyGrabButtonHeld)
                ReleaseAndThrowVR(primaryHand);
        }
    }

    void UpdateRackLatchRelease(Define.HandSide hand, VRHandInputSample sample, HandGrabTracker tracker)
    {
        if (!GetRackLatched(hand) || GetHeldAxe(hand) == null)
            return;

        if (sample.IndexButtonDown || tracker.IsGrabComboActive)
        {
            SetRackLatched(hand, false);
            if (tracker.IsGrabComboActive)
                tracker.ConsumeGrab();
        }
    }

    bool GetRackLatched(Define.HandSide hand) => hand == Define.HandSide.Left ? _leftRackLatched : _rightRackLatched;

    void SetRackLatched(Define.HandSide hand, bool latched)
    {
        if (hand == Define.HandSide.Left) _leftRackLatched = latched;
        else if (hand == Define.HandSide.Right) _rightRackLatched = latched;
    }

    static VRHandInputSample SampleOVRHandInput(OVRInput.Controller controller, ref bool prevIndexPressed)
    {
        float indexAxis = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, controller);
        bool analogDown = !prevIndexPressed && indexAxis >= HandGrabTracker.GrabIndexThreshold;
        prevIndexPressed = indexAxis >= HandGrabTracker.ReleaseIndexThreshold;

        return new VRHandInputSample
        {
            IndexAxis = indexAxis,
            IndexButtonDown = OVRInput.GetDown(OVRInput.Button.PrimaryIndexTrigger, controller) || analogDown,
            IndexButtonHeld = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, controller) || indexAxis >= HandGrabTracker.GrabIndexThreshold,
            FaceOneHeld = OVRInput.Get(OVRInput.Button.One, controller),
            FaceTwoHeld = OVRInput.Get(OVRInput.Button.Two, controller),
            FaceOneDown = OVRInput.GetDown(OVRInput.Button.One, controller),
            FaceTwoDown = OVRInput.GetDown(OVRInput.Button.Two, controller)
        };
    }

    HandGrabTracker GetGrabTracker(Define.HandSide hand)
    {
        return hand == Define.HandSide.Left ? _leftGrabTracker : _rightGrabTracker;
    }

    void UpdateDesktopFallback()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        Transform rigRoot = _playerRig != null ? _playerRig.transform : transform;
        if (kb != null)
        {
            float yawDelta = 0f;
            if (kb.qKey.isPressed) yawDelta -= _desktopTurnSpeed * Time.deltaTime;
            if (kb.eKey.isPressed) yawDelta += _desktopTurnSpeed * Time.deltaTime;
            if (Mathf.Abs(yawDelta) > 0.0001f)
                rigRoot.Rotate(Vector3.up, yawDelta, Space.World);

            Vector3 forwardFlat = Vector3.ProjectOnPlane(rigRoot.forward, Vector3.up);
            if (forwardFlat.sqrMagnitude < 0.0001f)
                forwardFlat = Vector3.forward;
            forwardFlat.Normalize();
            Vector3 rightFlat = Vector3.Cross(Vector3.up, forwardFlat).normalized;

            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += forwardFlat;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move -= forwardFlat;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += rightFlat;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move -= rightFlat;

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

        bool dualWield = Managers.Game.IsDualWieldEnabled;
        bool mouseLookHeld = mouse != null && (mouse.middleButton.isPressed || (!dualWield && mouse.rightButton.isPressed));
        if (mouseLookHeld)
        {
            Vector2 delta = mouse.delta.ReadValue();
            if (Mathf.Abs(delta.x) > 0.001f)
                rigRoot.Rotate(Vector3.up, delta.x * _desktopMouseLookSensitivity, Space.World);

            if (Mathf.Abs(delta.y) > 0.001f)
            {
                _desktopPitch = Mathf.Clamp(_desktopPitch - delta.y * _desktopMouseLookSensitivity, -35f, 35f);
                Transform pitchTarget = _playerRig != null && _playerRig.OvrCameraRig != null && _playerRig.OvrCameraRig.trackingSpace != null
                    ? _playerRig.OvrCameraRig.trackingSpace
                    : GetHeadOrCameraTransform();
                if (pitchTarget != null)
                    pitchTarget.localRotation = Quaternion.Euler(_desktopPitch, 0f, 0f);
            }
        }

        if (Managers.Game.State != Define.GameState.Playing || mouse == null)
            return;

        if (WizardRightHandWeapon.IsAwaitingZoneSelection)
        {
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame && WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone1)) return;
                if (kb.digit2Key.wasPressedThisFrame && WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone2)) return;
                if (kb.digit3Key.wasPressedThisFrame && WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone3)) return;
                if (kb.digit4Key.wasPressedThisFrame && WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone4)) return;
                if (kb.digit5Key.wasPressedThisFrame && WizardRightHandWeapon.TryConfirmZoneSelectionByZone(Define.TargetZone.Zone5)) return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                Camera cam = GetHeadCamera();
                if (cam != null)
                    WizardRightHandWeapon.TryConfirmZoneSelectionByRay(cam.ScreenPointToRay(mouse.position.ReadValue()));
            }
            return;
        }

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (TryHandleDesktopUIOrRackClick(mouse.position.ReadValue()))
                return;

            if (_rightHeldAxe != null)
            {
                _desktopHoldingRight = true;
                return;
            }

            if (CanGrabForHand(Define.HandSide.Right))
            {
                Transform cam = GetHeadOrCameraTransform();
                if (cam != null)
                {
                    GrabForHand(Define.HandSide.Right, cam, new Vector3(0.22f, -0.18f, 0.55f));
                    _desktopHoldingRight = _rightHeldAxe != null;
                }
            }
        }

        if (_desktopHoldingRight && mouse.leftButton.wasReleasedThisFrame)
        {
            _desktopHoldingRight = false;
            if (_rightHeldAxe != null)
                ThrowFromMouseRay(Define.HandSide.Right, mouse.position.ReadValue());
        }

        if (dualWield)
        {
            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (TryHandleDesktopUIOrRackClick(mouse.position.ReadValue()))
                    return;

                if (_leftHeldAxe != null)
                {
                    _desktopHoldingLeft = true;
                    return;
                }

                if (CanGrabForHand(Define.HandSide.Left))
                {
                    Transform cam = GetHeadOrCameraTransform();
                    if (cam != null)
                    {
                        GrabForHand(Define.HandSide.Left, cam, new Vector3(-0.22f, -0.18f, 0.55f));
                        _desktopHoldingLeft = _leftHeldAxe != null;
                    }
                }
            }

            if (_desktopHoldingLeft && mouse.rightButton.wasReleasedThisFrame)
            {
                _desktopHoldingLeft = false;
                if (_leftHeldAxe != null)
                    ThrowFromMouseRay(Define.HandSide.Left, mouse.position.ReadValue());
            }
        }
    }

    bool TryHandleDesktopUIOrRackClick(Vector2 screenPosition)
    {
        if (EventSystem.current != null)
        {
            PointerEventData ped = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };
            _desktopUiRaycastResults.Clear();
            EventSystem.current.RaycastAll(ped, _desktopUiRaycastResults);
            for (int i = 0; i < _desktopUiRaycastResults.Count; i++)
            {
                GameObject hitGo = _desktopUiRaycastResults[i].gameObject;
                if (hitGo == null)
                    continue;

                if (hitGo.GetComponentInParent<Selectable>() != null)
                    return true;
            }
        }

        Camera cam = GetHeadCamera();
        if (cam != null &&
            Physics.Raycast(cam.ScreenPointToRay(screenPosition), out RaycastHit hit, 12f, 1 << 5, QueryTriggerInteraction.Collide))
        {
            AxeRackSlotHitbox rackSlot = hit.collider.GetComponentInParent<AxeRackSlotHitbox>();
            if (rackSlot != null && rackSlot.CanSelect)
                return rackSlot.Select(Define.HandSide.Right);

            AxeRackInteractable rack = hit.collider.GetComponentInParent<AxeRackInteractable>();
            if (rack != null && rack.CanSelect)
                return rack.SelectFromRack(Define.HandSide.Right);

            Button btn = hit.collider.GetComponentInParent<Button>();
            if (btn != null && btn.interactable)
            {
                btn.onClick.Invoke();
                return true;
            }
        }

        return false;
    }

    bool CanGrabForHand(Define.HandSide hand)
    {
        if (Managers.Game == null || Managers.Game.State != Define.GameState.Playing)
            return false;

        if (!Managers.Game.HasActiveWeapon || _regrabCooldown > 0f)
            return false;

        if (GetHeldAxe(hand) != null)
            return false;

        bool dualWield = Managers.Game.IsDualWieldEnabled;
        if (!dualWield)
        {
            if (HeldCount > 0 || _inFlightAxes.Count > 0)
                return false;
        }
        else if (HeldCount >= 2)
        {
            return false;
        }

        return Managers.Game.TryPeekWeaponForHandSlot(HeldCount, out _);
    }

    void GrabForHand(Define.HandSide hand, Transform attachParent, Vector3 localOffset = default, bool useGripOffset = false)
    {
        if (Managers.Object == null || Managers.Game == null || attachParent == null)
            return;

        if (!Managers.Game.TryPeekWeaponForHandSlot(HeldCount, out Define.AxeType weaponType))
            return;

        Vector3 spawnPos = attachParent.TransformPoint(localOffset);
        AxeBase axe = Managers.Object.SpawnAxe(weaponType, spawnPos, attachParent.rotation, attachParent);
        if (axe == null)
            return;

        if (useGripOffset)
        {
            axe.transform.localPosition = localOffset + axe.HandGripLocalOffset;
            axe.transform.localRotation = axe.HandGripLocalRotation;
        }
        else
        {
            axe.transform.localPosition = localOffset;
            axe.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
        }

        SetHeldAxe(hand, axe);
        axe.OnGrab(hand);

        if (axe.RequiresTwoHands)
        {
            Define.HandSide otherHand = hand == Define.HandSide.Right ? Define.HandSide.Left : Define.HandSide.Right;
            HandGrabTracker otherTracker = GetGrabTracker(otherHand);
            _twoHandLatched = otherTracker.IsGrabComboActive;
            if (_twoHandLatched)
                otherTracker.ConsumeGrab();
        }

        _playerRig?.TriggerHaptic(hand, 0.35f, 0.3f, 0.06f);
    }

    void UpdateTwoHandedHeldPose(AxeBase axe, Define.HandSide primaryHand, bool rightHeld, bool leftHeld)
    {
        if (axe == null || _playerRig == null)
            return;

        Transform rightHand = _playerRig.RightHandTransform;
        Transform leftHand = _playerRig.LeftHandTransform;
        Transform primaryTf = primaryHand == Define.HandSide.Left ? leftHand : rightHand;
        Transform secondaryTf = primaryHand == Define.HandSide.Left ? rightHand : leftHand;
        bool primaryHeld = primaryHand == Define.HandSide.Left ? leftHeld : rightHeld;
        bool secondaryHeld = primaryHand == Define.HandSide.Left ? rightHeld : leftHeld;

        if (_twoHandLatched && primaryTf != null && secondaryTf != null && primaryHeld && secondaryHeld)
        {
            Vector3 shaftVec = secondaryTf.position - primaryTf.position;
            if (shaftVec.sqrMagnitude >= 0.0049f)
            {
                Vector3 upDir = shaftVec.normalized;
                Vector3 avgForward = primaryTf.forward + secondaryTf.forward;
                Vector3 bladeForward = Vector3.ProjectOnPlane(avgForward.sqrMagnitude > 0.001f ? avgForward : primaryTf.forward, upDir);
                if (bladeForward.sqrMagnitude < 0.001f)
                    bladeForward = Vector3.ProjectOnPlane(Vector3.forward, upDir);
                if (bladeForward.sqrMagnitude < 0.001f)
                    bladeForward = Vector3.Cross(upDir, Vector3.right);
                bladeForward.Normalize();

                Quaternion targetRot = Quaternion.LookRotation(bladeForward, upDir);
                axe.transform.SetParent(null, true);
                axe.transform.SetPositionAndRotation(primaryTf.position + (targetRot * axe.HandGripLocalOffset), targetRot);
                return;
            }
        }

        Transform activeHandTf = (secondaryHeld && !primaryHeld && secondaryTf != null) ? secondaryTf : primaryTf;
        if (activeHandTf != null && axe.transform.parent != activeHandTf)
        {
            axe.transform.SetParent(activeHandTf, true);
            axe.transform.localPosition = axe.HandGripLocalOffset;
            axe.transform.localRotation = axe.HandGripLocalRotation;
        }
    }

    void CancelHeldAxeWithoutThrow(Define.HandSide hand, string feedbackMessage = null)
    {
        DespawnHeldAxeForHand(hand);
        Managers.Game?.NotifyWeaponDroppedWithoutThrow();
        if (!string.IsNullOrEmpty(feedbackMessage))
            TargetBase.RaiseSpecialActionFeedback(feedbackMessage, new Color(0.95f, 0.8f, 0.35f));
    }

    void ReleaseAndThrowVR(Define.HandSide velocityHand, Define.HandSide axeHand = Define.HandSide.None)
    {
        Define.HandSide targetHand = axeHand != Define.HandSide.None ? axeHand : velocityHand;
        AxeBase axe = GetHeldAxe(targetHand);
        if (axe == null)
            return;

        Transform handTf = GetHandTransform(velocityHand);
        List<HandKinematicsSample> history = velocityHand == Define.HandSide.Left ? _leftKinematicsHistory : _rightKinematicsHistory;
        ComputeThrowKinematicsFromHistory(history, handTf, axe, out Vector3 linearVel, out Vector3 angularVel);
        ExecuteThrow(axe, linearVel, angularVel, targetHand);
    }

    void ReleaseAndThrowTwoHandedVR(Define.HandSide primaryHand, Define.HandSide secondaryHand, AxeBase axe)
    {
        if (axe == null)
            return;

        Transform primaryTf = GetHandTransform(primaryHand);
        Transform secondaryTf = GetHandTransform(secondaryHand);
        List<HandKinematicsSample> primaryHistory = primaryHand == Define.HandSide.Left ? _leftKinematicsHistory : _rightKinematicsHistory;
        List<HandKinematicsSample> secondaryHistory = secondaryHand == Define.HandSide.Left ? _leftKinematicsHistory : _rightKinematicsHistory;

        ComputeThrowKinematicsFromHistory(primaryHistory, primaryTf, axe, out Vector3 primaryLin, out Vector3 primaryAng);
        ComputeThrowKinematicsFromHistory(secondaryHistory, secondaryTf, axe, out Vector3 secondaryLin, out Vector3 secondaryAng);

        Vector3 blendedLin = Vector3.Lerp(primaryLin, secondaryLin, 0.45f);
        float maxSpeed = Mathf.Max(primaryLin.magnitude, secondaryLin.magnitude);
        if (blendedLin.sqrMagnitude > 0.01f && maxSpeed > blendedLin.magnitude)
            blendedLin = blendedLin.normalized * Mathf.Lerp(blendedLin.magnitude, maxSpeed, 0.5f);

        float rawSpin = Vector3.Dot(Vector3.Lerp(primaryAng, secondaryAng, 0.5f), axe.transform.right);
        float harmonizedSpin = ComputeTargetHarmonizedSpin(axe, blendedLin, rawSpin);
        Vector3 spinAxis = axe.transform.right;
        Vector3 avgAng = Vector3.Lerp(primaryAng, secondaryAng, 0.5f);
        Vector3 offAxis = avgAng - spinAxis * Vector3.Dot(avgAng, spinAxis);
        Vector3 blendedAng = spinAxis * harmonizedSpin + offAxis * 0.15f;

        ExecuteThrow(axe, blendedLin, blendedAng, primaryHand);
        _playerRig?.TriggerHaptic(secondaryHand, 0.5f, 0.55f, 0.08f);
    }

    public void ComputeThrowKinematicsFromHistory(
        IReadOnlyList<HandKinematicsSample> history,
        Transform handTf,
        AxeBase axe,
        out Vector3 outLinearVel,
        out Vector3 outAngularVel)
    {
        float peakSpeed = 0f;
        Vector3 weightedDir = Vector3.zero;
        Vector3 weightedAng = Vector3.zero;
        float angWeightSum = 0f;

        if (history != null && history.Count > 0)
        {
            float latestTime = history[history.Count - 1].Time;
            float windowStart = latestTime - 0.090f;
            float maxSpeed1 = 0f;
            float maxSpeed2 = 0f;
            int validCount = 0;

            for (int i = history.Count - 1; i >= 0; i--)
            {
                HandKinematicsSample s = history[i];
                if (s.Time < windowStart && validCount > 0)
                    break;

                float speed = s.LinearVel.magnitude;
                validCount++;

                if (speed >= maxSpeed1)
                {
                    maxSpeed2 = maxSpeed1;
                    maxSpeed1 = speed;
                }
                else if (speed > maxSpeed2)
                {
                    maxSpeed2 = speed;
                }

                if (speed > 0.05f)
                    weightedDir += s.LinearVel * speed;

                float angSpeed = s.AngularVel.magnitude;
                float angWeight = Mathf.Max(0.1f, angSpeed);
                weightedAng += s.AngularVel * angWeight;
                angWeightSum += angWeight;
            }

            peakSpeed = validCount >= 2 ? (maxSpeed1 + maxSpeed2) * 0.5f : maxSpeed1;
        }

        Vector3 dir = weightedDir.sqrMagnitude > 0.0001f
            ? weightedDir.normalized
            : (handTf != null ? handTf.forward : Vector3.forward);
        Vector3 peakAngVel = angWeightSum > 0.0001f ? (weightedAng / angWeightSum) : Vector3.zero;

        Vector3 baseLinearVel = dir * peakSpeed;
        Vector3 handPos = handTf != null ? handTf.position : axe.transform.position;
        Vector3 comWorld = axe.transform.TransformPoint(axe.CenterOfMassLocalOffset);
        Vector3 leverVel = Vector3.Cross(peakAngVel, comWorld - handPos) * _leverArmVelocityScale;

        outLinearVel = (baseLinearVel + leverVel) * _throwVelocityScale;
        float horizSpeed = new Vector2(outLinearVel.x, outLinearVel.z).magnitude;
        outLinearVel.y += Mathf.Clamp(horizSpeed * _throwArcLoftRatio, 0f, 1.35f);

        if (outLinearVel.magnitude < _minThrowSpeed)
        {
            Vector3 forward = handTf != null ? handTf.forward : Vector3.forward;
            outLinearVel = forward * _minThrowSpeed;
        }

        Vector3 spinAxis = axe.transform.right;
        float wristSpin = Vector3.Dot(peakAngVel, spinAxis);
        float rawSpin = wristSpin >= -3.5f
            ? Mathf.Max(10f, wristSpin * 0.85f + outLinearVel.magnitude * 1.15f)
            : Mathf.Clamp(wristSpin * 0.95f, -32f, -10f);

        float finalSpin = ComputeTargetHarmonizedSpin(axe, outLinearVel, rawSpin);
        Vector3 offAxis = peakAngVel - spinAxis * wristSpin;
        outAngularVel = spinAxis * finalSpin + offAxis * 0.15f;
    }

    float ComputeTargetHarmonizedSpin(AxeBase axe, Vector3 linearVel, float rawSpin)
    {
        if (axe == null || !axe.RequiresBladeAlignmentToStick || rawSpin < 0f || _spinAssistStrength <= 0.01f)
            return rawSpin >= 0f ? Mathf.Clamp(rawSpin, 10f, 34f) : Mathf.Clamp(rawSpin, -32f, -10f);

        if (Managers.Object == null || Managers.Object.ActiveTargets.Count == 0 || linearVel.sqrMagnitude < 1f)
            return Mathf.Clamp(rawSpin, 10f, 34f);

        Vector3 velDir = linearVel.normalized;
        TargetBase bestTarget = null;
        float bestDot = 0.60f;
        for (int i = 0; i < Managers.Object.ActiveTargets.Count; i++)
        {
            TargetBase t = Managers.Object.ActiveTargets[i];
            if (t == null || t.TargetCenter == null)
                continue;

            Vector3 toTarget = t.TargetCenter.position - axe.transform.position;
            if (toTarget.sqrMagnitude < 0.04f)
                continue;

            float dot = Vector3.Dot(velDir, toTarget.normalized);
            if (dot > bestDot)
            {
                bestDot = dot;
                bestTarget = t;
            }
        }

        if (bestTarget == null || bestTarget.TargetCenter == null)
            return Mathf.Clamp(rawSpin, 10f, 34f);

        Vector3 intoBoard = bestTarget.TargetCenter.forward;
        float speedAlongNormal = Vector3.Dot(linearVel, intoBoard);
        float distAlongNormal = Vector3.Dot(bestTarget.TargetCenter.position - axe.transform.position, intoBoard);
        if (speedAlongNormal <= 1.5f || distAlongNormal <= 0.4f)
            return Mathf.Clamp(rawSpin, 10f, 34f);

        float tHit = distAlongNormal / speedAlongNormal;
        Vector3 spinAxis = axe.transform.right;
        float currentAngleRad = Vector3.SignedAngle(axe.transform.forward, intoBoard, spinAxis) * Mathf.Deg2Rad;
        if (currentAngleRad < 0f)
            currentAngleRad += Mathf.PI * 2f;

        float rawTotalRad = Mathf.Abs(rawSpin) * tHit;
        int minRevs = tHit >= 0.20f ? 1 : 0;
        int revs = Mathf.Clamp(Mathf.RoundToInt((rawTotalRad - currentAngleRad) / (Mathf.PI * 2f)), minRevs, 3);
        float idealSpin = (currentAngleRad + revs * Mathf.PI * 2f) / tHit;
        float assistedSpin = Mathf.Lerp(rawSpin, idealSpin, _spinAssistStrength);
        return Mathf.Clamp(assistedSpin, 10f, 34f);
    }

    Transform GetHandTransform(Define.HandSide hand)
    {
        if (_playerRig == null)
            return null;

        return hand == Define.HandSide.Left ? _playerRig.LeftHandTransform : _playerRig.RightHandTransform;
    }

    void ThrowFromMouseRay(Define.HandSide hand, Vector2 screenPosition)
    {
        AxeBase axe = GetHeldAxe(hand);
        if (axe == null)
            return;

        Camera cam = GetHeadCamera();
        Vector3 dir = cam != null
            ? cam.ScreenPointToRay(screenPosition).direction.normalized
            : Vector3.forward;

        Vector3 velocity = dir * _desktopThrowSpeed + Vector3.up * _desktopUpwardArc;
        float spin = ComputeTargetHarmonizedSpin(axe, velocity, _desktopSpinSpeed);
        Vector3 angularVel = axe.transform.right * spin;
        ExecuteThrow(axe, velocity, angularVel, hand);
    }

    void ExecuteThrow(AxeBase axe, Vector3 velocity, Vector3 angularVelocity, Define.HandSide hand)
    {
        bool isInfinite = axe.AllowsInfiniteThrows;

        SetHeldAxe(hand, null);
        SetRackLatched(hand, false);

        if (isInfinite)
        {
            _regrabCooldown = 0.08f;
        }
        else
        {
            _inFlightAxes.Add(axe);
            axe.OnResolved += HandleThrownAxeResolved;
        }

        axe.OnReleaseThrow(velocity, angularVelocity);
        _playerRig?.TriggerHaptic(hand, 0.55f, 0.6f, 0.08f);

        AxeBase remainingHeld = GetSingleHeldAxe(out _);
        if (remainingHeld != null && Managers.Game != null && Managers.Game.HasActiveWeapon)
            Managers.Game.NotifyWeaponGrabbed(remainingHeld.AxeType);
    }

    void HandleThrownAxeResolved(AxeBase axe, bool hitTarget)
    {
        if (axe != null)
        {
            axe.OnResolved -= HandleThrownAxeResolved;
            _inFlightAxes.Remove(axe);
        }
    }

    void HandlePenaltyAxeConsumed(Define.AxeType consumedType, bool brokeGlass)
    {
        ReleaseAndDespawnAllHeldAxes();
        ClearInFlightSubscriptions();
        _desktopHoldingRight = false;
        _desktopHoldingLeft = false;
        _twoHandLatched = false;
        _rightRackLatched = false;
        _leftRackLatched = false;
        _leftGrabTracker.DisarmUntilAllReleased();
        _rightGrabTracker.DisarmUntilAllReleased();
    }

    void HandleAxeTimedOut(Define.AxeType timedOutType)
    {
        ReleaseAndDespawnAllHeldAxes();
        ClearInFlightSubscriptions();
        _desktopHoldingRight = false;
        _desktopHoldingLeft = false;
        _twoHandLatched = false;
        _rightRackLatched = false;
        _leftRackLatched = false;
        _leftGrabTracker.DisarmUntilAllReleased();
        _rightGrabTracker.DisarmUntilAllReleased();
    }

    void HandleActiveWeaponChanged(Define.AxeType newType, bool isStorageWeapon)
    {
        if (isStorageWeapon)
        {
            ReleaseAndDespawnAllHeldAxes();
            _desktopHoldingRight = false;
            _desktopHoldingLeft = false;
            _twoHandLatched = false;
            _rightRackLatched = false;
            _leftRackLatched = false;
        }
    }

    void HandleGameStateChanged(Define.GameState newState)
    {
        if (newState != Define.GameState.Playing)
        {
            if (WizardRightHandWeapon.ActiveSelector != null)
                WizardRightHandWeapon.ActiveSelector.CancelSelectionAndResolve();

            ReleaseAndDespawnAllHeldAxes();
            ClearInFlightSubscriptions();
            _desktopHoldingRight = false;
            _desktopHoldingLeft = false;
            _twoHandLatched = false;
            _rightRackLatched = false;
            _leftRackLatched = false;
            _leftGrabTracker.DisarmUntilAllReleased();
            _rightGrabTracker.DisarmUntilAllReleased();
        }
    }

    AxeBase GetHeldAxe(Define.HandSide hand)
    {
        if (hand == Define.HandSide.Left) return _leftHeldAxe;
        if (hand == Define.HandSide.Right) return _rightHeldAxe;
        return null;
    }

    void SetHeldAxe(Define.HandSide hand, AxeBase axe)
    {
        if (hand == Define.HandSide.Left) _leftHeldAxe = axe;
        else if (hand == Define.HandSide.Right) _rightHeldAxe = axe;
    }

    AxeBase GetSingleHeldAxe(out Define.HandSide hand)
    {
        if (_rightHeldAxe != null)
        {
            hand = Define.HandSide.Right;
            return _rightHeldAxe;
        }
        if (_leftHeldAxe != null)
        {
            hand = Define.HandSide.Left;
            return _leftHeldAxe;
        }
        hand = Define.HandSide.None;
        return null;
    }

    void ReleaseAndDespawnAllHeldAxes()
    {
        DespawnHeldAxeForHand(Define.HandSide.Left);
        DespawnHeldAxeForHand(Define.HandSide.Right);
    }

    void DespawnHeldAxeForHand(Define.HandSide hand)
    {
        AxeBase toDespawn = GetHeldAxe(hand);
        if (toDespawn == null)
            return;

        SetHeldAxe(hand, null);
        SetRackLatched(hand, false);
        toDespawn.OnResolved -= HandleThrownAxeResolved;
        _inFlightAxes.Remove(toDespawn);

        if (Managers.Object != null)
            Managers.Object.DespawnAxe(toDespawn);
        else
            Destroy(toDespawn.gameObject);
    }

    void ClearInFlightSubscriptions()
    {
        foreach (AxeBase axe in _inFlightAxes)
        {
            if (axe != null)
                axe.OnResolved -= HandleThrownAxeResolved;
        }
        _inFlightAxes.Clear();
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
            _prevLeftRot = left != null ? left.rotation : Quaternion.identity;
            _prevRightRot = right != null ? right.rotation : Quaternion.identity;
            _hasPrevHandPos = true;
            return;
        }

        float dt = Mathf.Max(0.0001f, Time.deltaTime);
        Transform trackingSpace = _playerRig.OvrCameraRig != null
            ? _playerRig.OvrCameraRig.trackingSpace
            : null;

        if (left != null)
            SampleSingleHandKinematics(left, OVRInput.Controller.LTouch, trackingSpace, ref _prevLeftPos, ref _prevLeftRot, _leftKinematicsHistory, dt);
        if (right != null)
            SampleSingleHandKinematics(right, OVRInput.Controller.RTouch, trackingSpace, ref _prevRightPos, ref _prevRightRot, _rightKinematicsHistory, dt);
    }

    static void SampleSingleHandKinematics(
        Transform handTf,
        OVRInput.Controller controller,
        Transform trackingSpace,
        ref Vector3 prevPos,
        ref Quaternion prevRot,
        List<HandKinematicsSample> history,
        float dt)
    {
        Vector3 deltaVel = (handTf.position - prevPos) / dt;
        Vector3 deltaAngVel = DeltaRotToAngularVelocity(handTf.rotation * Quaternion.Inverse(prevRot), dt);

        prevPos = handTf.position;
        prevRot = handTf.rotation;

        Vector3 ovrLocalVel = OVRInput.GetLocalControllerVelocity(controller);
        Vector3 ovrWorldVel = trackingSpace != null ? trackingSpace.TransformVector(ovrLocalVel) : ovrLocalVel;
        Vector3 linearVel = ovrWorldVel.sqrMagnitude > 0.01f
            ? Vector3.Lerp(ovrWorldVel, deltaVel, 0.25f)
            : deltaVel;
        if (linearVel.sqrMagnitude > 625f)
            linearVel = linearVel.normalized * 25f;

        Vector3 ovrLocalAng = OVRInput.GetLocalControllerAngularVelocityCw(controller);
        Vector3 ovrWorldAng = trackingSpace != null ? trackingSpace.TransformVector(ovrLocalAng) : ovrLocalAng;
        Vector3 angularVel = ovrWorldAng.sqrMagnitude > 0.01f ? ovrWorldAng : deltaAngVel;
        if (angularVel.sqrMagnitude > 1600f)
            angularVel = angularVel.normalized * 40f;

        float now = Time.time;
        history.Add(new HandKinematicsSample
        {
            Time = now,
            WorldPos = handTf.position,
            LinearVel = linearVel,
            AngularVel = angularVel
        });

        while (history.Count > 2 && now - history[0].Time > 0.10f)
            history.RemoveAt(0);
    }

    static Vector3 DeltaRotToAngularVelocity(Quaternion deltaRot, float dt)
    {
        deltaRot.ToAngleAxis(out float angleDeg, out Vector3 axis);
        if (angleDeg > 180f)
            angleDeg -= 360f;
        if (Mathf.Abs(angleDeg) < 0.001f || axis.sqrMagnitude < 0.0001f || float.IsNaN(axis.x))
            return Vector3.zero;

        return axis.normalized * (angleDeg * Mathf.Deg2Rad / dt);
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
