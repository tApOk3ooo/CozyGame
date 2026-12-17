using UnityEngine;

namespace CozyGame.Audio
{
    public sealed class PlayerFootstepAudio : MonoBehaviour
    {
        [SerializeField] private CharacterController _controller;
        [SerializeField] private float _stepDistance = 1.2f;
        [SerializeField] private float _firstStepDistance = 0.25f;
        [SerializeField] private float _minMoveSpeed = 0.4f;
        [SerializeField, Range(0f, 1f)] private float _volumeScale = 0.7f;

        private float _distanceAccumulated;
        private Vector3 _previousPosition;
        private bool _wasMoving;

        private void Start()
        {
            _previousPosition = transform.position;
        }

        private void LateUpdate()
        {
            Vector3 currentPosition = transform.position;
            Vector3 delta = currentPosition - _previousPosition;
            _previousPosition = currentPosition;
            delta.y = 0f;

            float horizontalDistance = delta.magnitude;
            float speed = Time.deltaTime > 0f ? horizontalDistance / Time.deltaTime : 0f;

            if (!_controller.isGrounded || speed < _minMoveSpeed)
            {
                _distanceAccumulated = 0f;
                _wasMoving = false;
                return;
            }

            if (!_wasMoving)
            {
                _wasMoving = true;
                _distanceAccumulated = Mathf.Max(0f, _stepDistance - _firstStepDistance);
            }

            _distanceAccumulated += horizontalDistance;
            if (_distanceAccumulated >= _stepDistance)
            {
                _distanceAccumulated -= _stepDistance;
                AudioManager.Instance?.PlayAtPoint(SoundId.Footstep, currentPosition, _volumeScale);
            }
        }
    }
}
