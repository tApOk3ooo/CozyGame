using CozyGame.Input;
using UnityEngine;

namespace CozyGame.Interaction
{
    public sealed class ContainerMinigameController : MonoBehaviour
    {
        private enum DragMode
        {
            None = 0,
            Open = 1,
            Pull = 2,
            Close = 3
        }

        [SerializeField] private GameInputReader _input;
        [SerializeField] private ContainerInspector _inspector;
        [SerializeField] private PhysicsHandGrabber _grabber;
        [SerializeField] private Camera _camera;
        [SerializeField] private float _tearDragPixels = 200f;
        [SerializeField] private float _lidDragPixels = 170f;
        [SerializeField] private float _pullDragPixels = 190f;
        [SerializeField] private float _horizontalWiggleSensitivity = 0.0004f;

        private ContainerOpenable _activeContainer;
        private DragMode _dragMode;
        private Vector2 _lastPointerPosition;

        private void OnEnable()
        {
            _inspector.Entered += HandleInspectEntered;
            _inspector.Exited += HandleInspectExited;
            _input.PrimaryPressed += HandlePrimaryPressed;
            _input.PrimaryReleased += HandlePrimaryReleased;
        }

        private void Update()
        {
            if (_activeContainer == null || _activeContainer.IsAutoCompleting)
            {
                return;
            }

            Vector2 currentPointer = _input.PointerPosition;
            Vector2 pointerDelta = currentPointer - _lastPointerPosition;
            _lastPointerPosition = currentPointer;

            if (_inspector.IsRotatingContainer)
            {
                return;
            }

            if (_dragMode == DragMode.None)
            {
                UpdateHandleHover(currentPointer);
                return;
            }

            _grabber.SetMinigameCursorState(HandCursorState.Grabbing);

            if (_dragMode == DragMode.Open || _dragMode == DragMode.Close)
            {
                if (_activeContainer.Type == ContainerType.Bag)
                {
                    float screenToLocalSign = Vector3.Dot(_camera.transform.right, _activeContainer.transform.right);
                    float localSign = pointerDelta.x * screenToLocalSign;
                    if (_activeContainer.AdvanceOpen(Mathf.Abs(pointerDelta.x) / _tearDragPixels, localSign))
                    {
                        _dragMode = DragMode.None;
                    }
                }
                else
                {
                    float signedDelta = pointerDelta.y / _lidDragPixels;
                    if (_activeContainer.AdvanceBoxLid(signedDelta))
                    {
                        _dragMode = DragMode.None;
                    }
                }
            }
            else if (_dragMode == DragMode.Pull)
            {
                float deltaHeight = (pointerDelta.y / _pullDragPixels) * _activeContainer.PullSpan;
                float deltaX = pointerDelta.x * _horizontalWiggleSensitivity;

                GrabbablePhysicsObject extracted = _activeContainer.AdvancePhysicalPull(deltaHeight, deltaX);
                if (extracted != null)
                {
                    FinishExtraction(extracted);
                }
            }
        }

        private void OnDisable()
        {
            _inspector.Entered -= HandleInspectEntered;
            _inspector.Exited -= HandleInspectExited;
            _input.PrimaryPressed -= HandlePrimaryPressed;
            _input.PrimaryReleased -= HandlePrimaryReleased;
        }

        private void HandleInspectEntered(GrabbablePhysicsObject target)
        {
            if (target.TryGetComponent(out ContainerOpenable openable))
            {
                _activeContainer = openable;
                _activeContainer.EnterInspectSession();
                _lastPointerPosition = _input.PointerPosition;
            }
        }

        private void HandleInspectExited(GrabbablePhysicsObject target)
        {
            if (_activeContainer != null)
            {
                _activeContainer.ExitInspectSession();
            }

            _activeContainer = null;
            _dragMode = DragMode.None;
        }

        private void HandlePrimaryPressed()
        {
            if (_activeContainer == null || _activeContainer.IsAutoCompleting)
            {
                return;
            }

            _lastPointerPosition = _input.PointerPosition;
            Ray ray = _camera.ScreenPointToRay(_lastPointerPosition);

            Collider openHandle = _activeContainer.OpenHandleCollider;
            if (openHandle != null && openHandle.Raycast(ray, out RaycastHit _, 2.5f))
            {
                _dragMode = DragMode.Open;
                _grabber.SetMinigameCursorState(HandCursorState.Grabbing);
                return;
            }

            Collider pullHandle = _activeContainer.PullHandleCollider;
            Collider closeHandle = _activeContainer.CloseHandleCollider;
            RaycastHit pullHit = default;
            RaycastHit closeHit = default;
            bool hitPull = pullHandle != null && pullHandle.Raycast(ray, out pullHit, 2.5f);
            bool hitClose = closeHandle != null && closeHandle.Raycast(ray, out closeHit, 2.5f);

            if (hitClose && (!hitPull || closeHit.distance <= pullHit.distance))
            {
                _dragMode = DragMode.Close;
                _grabber.SetMinigameCursorState(HandCursorState.Grabbing);
                return;
            }

            if (hitPull)
            {
                _dragMode = DragMode.Pull;
                _activeContainer.BeginPhysicalPull();
                _grabber.SetMinigameCursorState(HandCursorState.Grabbing);
            }
        }

        private void HandlePrimaryReleased()
        {
            if (_dragMode == DragMode.None || _activeContainer == null)
            {
                _dragMode = DragMode.None;
                return;
            }

            DragMode releasedMode = _dragMode;
            _dragMode = DragMode.None;
            _ = HandleReleaseSnapAsync(_activeContainer, releasedMode);
        }

        private async Awaitable HandleReleaseSnapAsync(ContainerOpenable container, DragMode mode)
        {
            if (container.Type == ContainerType.Box && (mode == DragMode.Open || mode == DragMode.Close))
            {
                await container.HandleBoxReleaseAsync(destroyCancellationToken);
                return;
            }

            if (mode == DragMode.Open)
            {
                await container.TryFinishOpenAsync(destroyCancellationToken);
            }
            else if (mode == DragMode.Pull)
            {
                GrabbablePhysicsObject extracted = await container.ReleaseOrSnapPullAsync(destroyCancellationToken);
                if (extracted != null && _activeContainer == container)
                {
                    FinishExtraction(extracted);
                }
            }
        }

        private void FinishExtraction(GrabbablePhysicsObject extracted)
        {
            _dragMode = DragMode.None;
            _activeContainer = null;
            _inspector.CompleteWithExtractedFigure(extracted);
        }

        private void UpdateHandleHover(Vector2 pointerPosition)
        {
            Ray ray = _camera.ScreenPointToRay(pointerPosition);
            bool hovering = IsHit(_activeContainer.OpenHandleCollider, ray)
                || IsHit(_activeContainer.PullHandleCollider, ray)
                || IsHit(_activeContainer.CloseHandleCollider, ray);

            _grabber.SetMinigameCursorState(hovering ? HandCursorState.Hover : HandCursorState.Idle);
        }

        private bool IsHit(Collider handle, Ray ray)
        {
            return handle != null && handle.Raycast(ray, out RaycastHit _, 2.5f);
        }
    }
}
