using System;
using CozyGame.Input;
using CozyGame.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyGame.Interaction
{
    public sealed class ContainerInspector : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private InspectConfigSO _config;
        [SerializeField] private PhysicsHandGrabber _grabber;
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerCameraLook _look;
        [SerializeField] private Camera _camera;
        [SerializeField] private Volume _blurVolume;

        private GrabbablePhysicsObject _current;
        private Vector3 _originPosition;
        private Quaternion _originRotation;
        private bool _isTransitioning;
        private bool _isSecondaryPending;
        private bool _isRotatingContainer;
        private float _secondaryPressTime;
        private Vector2 _secondaryPressPointer;
        private Vector2 _lastSecondaryPointer;

        public event Action<GrabbablePhysicsObject> Entered;
        public event Action<GrabbablePhysicsObject> Exited;

        public bool IsInspecting => _current != null;
        public bool IsRotatingContainer => _isRotatingContainer;

        private void OnEnable()
        {
            _grabber.ContainerClicked += HandleContainerClicked;
            _input.SecondaryPressed += HandleSecondaryPressed;
            _input.SecondaryReleased += HandleSecondaryReleased;
        }

        private void Update()
        {
            if (_current == null || _isTransitioning || !_isSecondaryPending)
            {
                return;
            }

            Vector2 currentPointer = _input.PointerPosition;
            float elapsed = Time.unscaledTime - _secondaryPressTime;
            float moved = Vector2.Distance(currentPointer, _secondaryPressPointer);

            if (!_isRotatingContainer && (elapsed >= _config.ExitClickMaxSeconds || moved >= _config.ExitClickMaxPixels))
            {
                _isRotatingContainer = true;
                _lastSecondaryPointer = currentPointer;
                _grabber.SetMinigameCursorState(HandCursorState.Rotating);
            }

            if (_isRotatingContainer)
            {
                Vector2 delta = currentPointer - _lastSecondaryPointer;
                _lastSecondaryPointer = currentPointer;

                Transform cam = _camera.transform;
                Quaternion yaw = Quaternion.AngleAxis(-delta.x * _config.InspectRotateSensitivity, cam.up);
                Quaternion pitch = Quaternion.AngleAxis(delta.y * _config.InspectRotateSensitivity, cam.right);
                _current.transform.rotation = yaw * pitch * _current.transform.rotation;
                _grabber.SetMinigameCursorState(HandCursorState.Rotating);
            }
        }

        private void OnDisable()
        {
            _grabber.ContainerClicked -= HandleContainerClicked;
            _input.SecondaryPressed -= HandleSecondaryPressed;
            _input.SecondaryReleased -= HandleSecondaryReleased;
        }

        public void CompleteWithExtractedFigure(GrabbablePhysicsObject extractedFigure)
        {
            if (_current == null || _isTransitioning)
            {
                return;
            }

            _isSecondaryPending = false;
            _isRotatingContainer = false;
            _ = ExitAndGrabFigureAsync(extractedFigure);
        }

        private void HandleContainerClicked(GrabbablePhysicsObject container)
        {
            if (_current != null || _isTransitioning)
            {
                return;
            }

            _ = EnterAsync(container);
        }

        private void HandleSecondaryPressed()
        {
            if (_current == null || _isTransitioning)
            {
                return;
            }

            _isSecondaryPending = true;
            _isRotatingContainer = false;
            _secondaryPressTime = Time.unscaledTime;
            _secondaryPressPointer = _input.PointerPosition;
            _lastSecondaryPointer = _secondaryPressPointer;
        }

        private void HandleSecondaryReleased()
        {
            if (!_isSecondaryPending)
            {
                return;
            }

            bool wasRotating = _isRotatingContainer;
            _isSecondaryPending = false;
            _isRotatingContainer = false;

            if (!wasRotating && _current != null && !_isTransitioning)
            {
                _ = ExitAsync();
            }
        }

        private async Awaitable EnterAsync(GrabbablePhysicsObject container)
        {
            _isTransitioning = true;
            _current = container;
            _originPosition = container.transform.position;
            _originRotation = container.transform.rotation;

            _grabber.SetInteractionEnabled(false);
            _movement.SetMovementEnabled(false);
            _look.SetLookEnabled(false);
            container.SetInspectMode(true);

            Transform cam = _camera.transform;
            Vector3 targetPosition = cam.position + cam.forward * _config.DistanceFromCamera + cam.up * _config.VerticalOffset;
            Quaternion targetRotation = cam.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Euler(_config.TiltEuler);

            await AnimateAsync(container.transform, _originPosition, _originRotation, targetPosition, targetRotation, _config.EnterDuration, 0f, 1f);

            _isTransitioning = false;
            Entered?.Invoke(container);
        }

        private async Awaitable ExitAsync()
        {
            _isTransitioning = true;
            GrabbablePhysicsObject container = _current;
            Transform t = container.transform;

            await AnimateAsync(t, t.position, t.rotation, _originPosition, _originRotation, _config.ExitDuration, 1f, 0f);

            container.SetInspectMode(false);
            _current = null;
            _grabber.SetInteractionEnabled(true);
            _movement.SetMovementEnabled(true);
            _look.SetLookEnabled(true);

            _isTransitioning = false;
            Exited?.Invoke(container);
        }

        private async Awaitable ExitAndGrabFigureAsync(GrabbablePhysicsObject extractedFigure)
        {
            _isTransitioning = true;
            GrabbablePhysicsObject container = _current;
            Transform t = container.transform;

            await AnimateAsync(t, t.position, t.rotation, _originPosition, _originRotation, _config.ExitDuration, 1f, 0f);

            container.SetInspectMode(false);
            extractedFigure.SetInspectMode(false);
            _current = null;
            _grabber.SetInteractionEnabled(true);
            _movement.SetMovementEnabled(true);
            _look.SetLookEnabled(true);
            if (_input.IsPrimaryHeld)
            {
                _grabber.ForceGrab(extractedFigure);
            }

            _isTransitioning = false;
            Exited?.Invoke(container);
        }

        private async Awaitable AnimateAsync(Transform target, Vector3 fromPos, Quaternion fromRot, Vector3 toPos, Quaternion toRot, float duration, float blurFrom, float blurTo)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                target.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, t), Quaternion.Slerp(fromRot, toRot, t));
                _blurVolume.weight = Mathf.Lerp(blurFrom, blurTo, t);

                await Awaitable.NextFrameAsync(destroyCancellationToken);
                elapsed += Time.deltaTime;
            }

            target.SetPositionAndRotation(toPos, toRot);
            _blurVolume.weight = blurTo;
        }
    }
}
