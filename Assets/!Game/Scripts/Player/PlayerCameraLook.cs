using CozyGame.Input;
using CozyGame.Interaction;
using UnityEngine;

namespace CozyGame.Player
{
    public sealed class PlayerCameraLook : MonoBehaviour
    {
        [SerializeField] private GameInputReader _input;
        [SerializeField] private PlayerMovementConfigSO _config;
        [SerializeField] private PhysicsHandGrabber _handGrabber;
        [SerializeField] private Transform _yawBody;
        [SerializeField] private Transform _pitchPivot;

        private float _pitch;
        private bool _isLookEnabled = true;
        private bool _isEdgeLookSuppressed;
        private bool _hasPointerInitialized;
        private bool _hasPointerMoved;
        private Vector2 _initialPointer;

        private void Start()
        {
            _pitch = NormalizeAngle(_pitchPivot.localEulerAngles.x);
        }

        private void LateUpdate()
        {
            if (!_isLookEnabled || !Application.isFocused || Screen.width <= 0 || Screen.height <= 0)
            {
                return;
            }

            if (_handGrabber.IsObjectHeld)
            {
                _isEdgeLookSuppressed = true;
                return;
            }

            Vector2 pointer = _input.PointerPosition;
            if (!IsPointerReady(pointer))
            {
                return;
            }

            Vector2 normalized = new Vector2(pointer.x / Screen.width, pointer.y / Screen.height);

            if (normalized.x < 0f || normalized.x > 1f || normalized.y < 0f || normalized.y > 1f)
            {
                return;
            }

            float yawInput = GetEdgeFactor(normalized.x);
            float pitchInput = GetEdgeFactor(normalized.y);

            if (yawInput == 0f && pitchInput == 0f)
            {
                _isEdgeLookSuppressed = false;
                return;
            }

            if (_isEdgeLookSuppressed)
            {
                return;
            }

            float speed = _config.MaxEdgeTurnSpeed * Time.deltaTime;
            _yawBody.Rotate(Vector3.up, yawInput * speed, Space.World);

            _pitch = Mathf.Clamp(_pitch - pitchInput * speed, _config.MinPitch, _config.MaxPitch);
            _pitchPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void SetLookEnabled(bool isEnabled)
        {
            _isLookEnabled = isEnabled;
        }

        private bool IsPointerReady(Vector2 pointer)
        {
            if (pointer.sqrMagnitude < 0.001f)
            {
                return false;
            }

            if (!_hasPointerInitialized)
            {
                _hasPointerInitialized = true;
                _initialPointer = pointer;
                return false;
            }

            if (!_hasPointerMoved)
            {
                if ((pointer - _initialPointer).sqrMagnitude < 1f)
                {
                    return false;
                }

                _hasPointerMoved = true;
            }

            return true;
        }

        private float GetEdgeFactor(float normalizedAxis)
        {
            float zone = _config.EdgeZone;
            float strength = 0f;
            float sign = 0f;

            if (normalizedAxis < zone)
            {
                strength = (zone - normalizedAxis) / zone;
                sign = -1f;
            }
            else if (normalizedAxis > 1f - zone)
            {
                strength = (normalizedAxis - (1f - zone)) / zone;
                sign = 1f;
            }

            return sign * Mathf.Pow(Mathf.Clamp01(strength), _config.EdgeSpeedPower);
        }

        private float NormalizeAngle(float angle)
        {
            if (angle > 180f)
            {
                angle -= 360f;
            }

            return angle;
        }
    }
}
