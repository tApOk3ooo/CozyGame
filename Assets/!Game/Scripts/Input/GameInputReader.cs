using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyGame.Input
{
    [CreateAssetMenu(fileName = "GameInputReader", menuName = "CozyGame/Input/Game Input Reader")]
    public sealed class GameInputReader : ScriptableObject
    {
        [SerializeField] private InputActionAsset _inputActions;
        [SerializeField] private string _actionMapName = "Player";

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _pointerPositionAction;
        private InputAction _scrollAction;
        private InputAction _primaryAction;
        private InputAction _secondaryAction;
        private InputAction _cameraRotateAction;

        public event Action PrimaryPressed;
        public event Action PrimaryReleased;
        public event Action SecondaryPressed;
        public event Action SecondaryReleased;

        public Vector2 MoveInput => _moveAction.ReadValue<Vector2>();
        public Vector2 LookDelta => _lookAction.ReadValue<Vector2>();
        public Vector2 PointerPosition => ReadPointerPosition();
        public float ScrollDelta => _scrollAction.ReadValue<Vector2>().y;
        public bool IsPrimaryHeld => _primaryAction.IsPressed();
        public bool IsSecondaryHeld => _secondaryAction.IsPressed();
        public bool IsCameraRotateHeld => _cameraRotateAction.IsPressed();

        private void OnEnable()
        {
            EnsureEnabled();
        }

        private void OnDisable()
        {
            if (_primaryAction != null)
            {
                _primaryAction.started -= HandlePrimaryStarted;
                _primaryAction.canceled -= HandlePrimaryCanceled;
            }

            if (_secondaryAction != null)
            {
                _secondaryAction.started -= HandleSecondaryStarted;
                _secondaryAction.canceled -= HandleSecondaryCanceled;
            }

            if (_moveAction != null && _moveAction.actionMap != null)
            {
                _moveAction.actionMap.Disable();
            }

            _moveAction = null;
        }

        public void EnsureEnabled()
        {
            if (_inputActions == null)
            {
                return;
            }

            if (_moveAction == null)
            {
                BindActions();
            }

            if (_moveAction != null && !_moveAction.actionMap.enabled)
            {
                _moveAction.actionMap.Enable();
            }
        }

        private void BindActions()
        {
            InputActionMap map = _inputActions.FindActionMap(_actionMapName, throwIfNotFound: true);

            _moveAction = map.FindAction("Move", throwIfNotFound: true);
            _lookAction = map.FindAction("Look", throwIfNotFound: true);
            _pointerPositionAction = map.FindAction("PointerPosition", throwIfNotFound: true);
            _scrollAction = map.FindAction("Scroll", throwIfNotFound: true);
            _primaryAction = map.FindAction("PrimaryAction", throwIfNotFound: true);
            _secondaryAction = map.FindAction("SecondaryAction", throwIfNotFound: true);
            _cameraRotateAction = map.FindAction("CameraRotateHold", throwIfNotFound: true);

            _primaryAction.started -= HandlePrimaryStarted;
            _primaryAction.started += HandlePrimaryStarted;
            _primaryAction.canceled -= HandlePrimaryCanceled;
            _primaryAction.canceled += HandlePrimaryCanceled;
            _secondaryAction.started -= HandleSecondaryStarted;
            _secondaryAction.started += HandleSecondaryStarted;
            _secondaryAction.canceled -= HandleSecondaryCanceled;
            _secondaryAction.canceled += HandleSecondaryCanceled;
        }

        private void HandlePrimaryStarted(InputAction.CallbackContext context)
        {
            PrimaryPressed?.Invoke();
        }

        private void HandlePrimaryCanceled(InputAction.CallbackContext context)
        {
            PrimaryReleased?.Invoke();
        }

        private void HandleSecondaryStarted(InputAction.CallbackContext context)
        {
            SecondaryPressed?.Invoke();
        }

        private void HandleSecondaryCanceled(InputAction.CallbackContext context)
        {
            SecondaryReleased?.Invoke();
        }

        private Vector2 ReadPointerPosition()
        {
            Vector2 pos = _pointerPositionAction.ReadValue<Vector2>();
            if (pos.sqrMagnitude > 0.001f)
            {
                return pos;
            }

            if (Mouse.current != null)
            {
                return Mouse.current.position.ReadValue();
            }

            return pos;
        }
    }
}
