using System;
using CozyGame.Input;
using UnityEngine;

namespace CozyGame.Interaction
{
    public enum HandCursorState
    {
        Idle = 0,
        Hover = 1,
        Grabbing = 2,
        Rotating = 3
    }

    public sealed class PhysicsHandGrabber : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private HandGrabConfigSO _config;
        [SerializeField] private Camera _playerCamera;

        private GrabbablePhysicsObject _hoveredObject;
        private GrabbablePhysicsObject _grabbedObject;
        private GrabbablePhysicsObject _pendingContainer;
        private GrabbablePhysicsObject _lastClickedFigure;

        private Vector3 _hoverHitPoint;
        private Vector3 _pendingContainerHitPoint;
        private float _liftOffset;
        private float _fallbackDistance;
        private float _containerPressTime;
        private float _figurePressTime;
        private float _lastFigureClickTime;
        private Vector2 _containerPressPointer;
        private Vector3 _frozenHoldPosition;
        private bool _wasRotatingLastFrame;
        private bool _isInteractionEnabled = true;
        private HandCursorState _currentCursorState;

        public event Action<HandCursorState> CursorStateChanged;
        public event Action<GrabbablePhysicsObject> ContainerClicked;
        public event Action<GrabbablePhysicsObject> HoverChanged;

        public bool IsObjectHeld => _grabbedObject != null || _pendingContainer != null;

        private void OnEnable()
        {
            _input.PrimaryPressed += HandlePrimaryPressed;
            _input.PrimaryReleased += HandlePrimaryReleased;
        }

        private void Update()
        {
            if (!_isInteractionEnabled)
            {
                return;
            }

            UpdateScrollLift();

            if (_pendingContainer != null)
            {
                EvaluatePendingContainer();
            }

            if (_grabbedObject != null)
            {
                UpdateGrabbedObject();
                return;
            }

            UpdateHover();
        }

        private void OnDisable()
        {
            _input.PrimaryPressed -= HandlePrimaryPressed;
            _input.PrimaryReleased -= HandlePrimaryReleased;

            if (_grabbedObject != null)
            {
                _grabbedObject.EndGrab();
                _grabbedObject = null;
            }

            _pendingContainer = null;
            SetCursorState(HandCursorState.Idle);
        }

        private void HandlePrimaryPressed()
        {
            if (!_isInteractionEnabled || _hoveredObject == null)
            {
                return;
            }

            if (_hoveredObject.IsContainer && !IsEmptyContainer(_hoveredObject))
            {
                _pendingContainer = _hoveredObject;
                _pendingContainerHitPoint = _hoverHitPoint;
                _containerPressTime = Time.unscaledTime;
                _containerPressPointer = _input.PointerPosition;
                return;
            }

            if (_hoveredObject == _lastClickedFigure && Time.unscaledTime - _lastFigureClickTime <= _config.DoubleClickSeconds)
            {
                _lastClickedFigure = null;
                _hoveredObject.StandUpright();
                return;
            }

            _figurePressTime = Time.unscaledTime;
            StartGrab(_hoveredObject, _hoverHitPoint);
        }

        private void HandlePrimaryReleased()
        {
            if (_pendingContainer != null)
            {
                GrabbablePhysicsObject clicked = _pendingContainer;
                _pendingContainer = null;
                ContainerClicked?.Invoke(clicked);
                return;
            }

            if (_grabbedObject != null)
            {
                GrabbablePhysicsObject released = _grabbedObject;
                released.EndGrab();
                _grabbedObject = null;
                _wasRotatingLastFrame = false;

                if (!released.IsContainer && Time.unscaledTime - _figurePressTime <= _config.HoldThresholdSeconds)
                {
                    _lastClickedFigure = released;
                    _lastFigureClickTime = Time.unscaledTime;
                }
                else
                {
                    _lastClickedFigure = null;
                }

                UpdateHover();
            }
        }

        private void EvaluatePendingContainer()
        {
            float elapsed = Time.unscaledTime - _containerPressTime;
            float movedPixels = Vector2.Distance(_input.PointerPosition, _containerPressPointer);

            if (elapsed >= _config.HoldThresholdSeconds || movedPixels >= _config.DragPixelThreshold)
            {
                GrabbablePhysicsObject containerToGrab = _pendingContainer;
                _pendingContainer = null;
                StartGrab(containerToGrab, _pendingContainerHitPoint);
            }
        }

        private void StartGrab(GrabbablePhysicsObject target, Vector3 hitPoint)
        {
            _grabbedObject = target;
            SetHovered(null);
            _liftOffset = _config.MinLiftOffset;
            _fallbackDistance = Mathf.Clamp(Vector3.Distance(_playerCamera.transform.position, hitPoint), 0.8f, _config.MaxReachDistance);
            _wasRotatingLastFrame = false;

            target.BeginGrab(hitPoint);
            SetCursorState(HandCursorState.Grabbing);
        }

        private void UpdateGrabbedObject()
        {
            if (_input.IsSecondaryHeld)
            {
                if (!_wasRotatingLastFrame)
                {
                    _frozenHoldPosition = _grabbedObject.GrabPointWorld;
                    _wasRotatingLastFrame = true;
                }

                _grabbedObject.SetGrabTarget(_frozenHoldPosition);
                _grabbedObject.RotateByDelta(_input.LookDelta, _playerCamera.transform);
                SetCursorState(HandCursorState.Rotating);
                return;
            }

            _wasRotatingLastFrame = false;

            Ray ray = _playerCamera.ScreenPointToRay(_input.PointerPosition);
            Vector3 targetPosition;

            if (Physics.Raycast(ray, out RaycastHit hit, _config.MaxReachDistance, _config.SurfaceLayerMask, QueryTriggerInteraction.Ignore))
            {
                targetPosition = hit.point + Vector3.up * _liftOffset;
            }
            else
            {
                targetPosition = ray.origin + ray.direction * _fallbackDistance;
            }

            _grabbedObject.SetGrabTarget(targetPosition);
            SetCursorState(HandCursorState.Grabbing);
        }

        private void UpdateHover()
        {
            Ray ray = _playerCamera.ScreenPointToRay(_input.PointerPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, _config.MaxReachDistance, _config.GrabbableLayerMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.TryGetComponent(out GrabbablePhysicsObject grabbable))
                {
                    SetHovered(grabbable);
                    _hoverHitPoint = hit.point;
                    SetCursorState(HandCursorState.Hover);
                    return;
                }
            }

            SetHovered(null);
            SetCursorState(HandCursorState.Idle);
        }

        public void ForceGrab(GrabbablePhysicsObject target)
        {
            StartGrab(target, target.CurrentPosition);
        }

        public void SetMinigameCursorState(HandCursorState state)
        {
            if (_isInteractionEnabled)
            {
                return;
            }

            SetCursorState(state);
        }

        public void SetInteractionEnabled(bool isEnabled)
        {
            _isInteractionEnabled = isEnabled;

            if (!isEnabled)
            {
                SetHovered(null);
                _pendingContainer = null;
                SetCursorState(HandCursorState.Idle);
            }
        }

        private void SetHovered(GrabbablePhysicsObject target)
        {
            if (_hoveredObject == target)
            {
                return;
            }

            if (_hoveredObject != null)
            {
                _hoveredObject.SetHighlighted(false, _config.HighlightColor, _config.HighlightStrength);
            }

            _hoveredObject = target;
            HoverChanged?.Invoke(target);

            if (target != null)
            {
                target.SetHighlighted(true, _config.HighlightColor, _config.HighlightStrength);
            }
        }

        private void UpdateScrollLift()
        {
            if (_grabbedObject == null)
            {
                return;
            }

            float scroll = _input.ScrollDelta;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                float step = Mathf.Sign(scroll) * _config.ScrollLiftStep;
                _liftOffset = Mathf.Clamp(_liftOffset + step, _config.MinLiftOffset, _config.MaxLiftOffset);
            }
        }

        private bool IsEmptyContainer(GrabbablePhysicsObject target)
        {
            return target.TryGetComponent(out ContainerOpenable openable)
                && openable.Type == ContainerType.Bag
                && openable.State == ContainerOpenState.Empty;
        }

        private void SetCursorState(HandCursorState state)
        {
            if (_currentCursorState == state)
            {
                return;
            }

            _currentCursorState = state;
            CursorStateChanged?.Invoke(state);
        }
    }
}
