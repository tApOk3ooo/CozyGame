using CozyGame.Input;
using UnityEngine;

namespace CozyGame.Player
{
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private PlayerMovementConfigSO _config;
        [SerializeField] private CharacterController _controller;
        [SerializeField] private Transform _cameraOrientation;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private bool _isMovementEnabled = true;

        private void OnEnable()
        {
            _input.EnsureEnabled();
        }

        private void Start()
        {
            _input.EnsureEnabled();
        }

        private void Update()
        {
            if (!_isMovementEnabled)
            {
                ApplyMovement(Vector2.zero);
                return;
            }

            ApplyMovement(_input.MoveInput);
        }

        public void SetMovementEnabled(bool isEnabled)
        {
            _isMovementEnabled = isEnabled;
        }

        private void ApplyMovement(Vector2 moveInput)
        {
            Vector3 forward = _cameraOrientation.forward;
            forward.y = 0f;
            forward.Normalize();

            Vector3 right = _cameraOrientation.right;
            right.y = 0f;
            right.Normalize();

            Vector3 targetVelocity = (forward * moveInput.y + right * moveInput.x) * _config.MoveSpeed;
            float rate = moveInput.sqrMagnitude > 0.001f ? _config.Acceleration : _config.Deceleration;

            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVelocity, rate * Time.deltaTime);

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -2f;
            }
            else
            {
                _verticalVelocity += _config.Gravity * Time.deltaTime;
            }

            Vector3 motion = _horizontalVelocity;
            motion.y = _verticalVelocity;
            _controller.Move(motion * Time.deltaTime);
        }
    }
}
