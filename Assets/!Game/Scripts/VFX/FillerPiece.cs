using System;
using UnityEngine;

namespace CozyGame.VFX
{
    public sealed class FillerPiece : MonoBehaviour
    {
        [SerializeField] private Rigidbody _rigidbody;

        private FillerType _type;
        private float _remainingLifetime;
        private bool _isActive;

        public event Action<FillerPiece> Expired;

        public FillerType Type => _type;

        private void Update()
        {
            if (!_isActive)
            {
                return;
            }

            _remainingLifetime -= Time.deltaTime;
            if (_remainingLifetime <= 0f)
            {
                _isActive = false;
                Expired?.Invoke(this);
            }
        }

        public void Launch(FillerType type, Vector3 position, Quaternion rotation, Vector3 velocity, Vector3 angularVelocity, float lifetime)
        {
            _type = type;
            _remainingLifetime = lifetime;
            _isActive = true;

            transform.SetPositionAndRotation(position, rotation);
            _rigidbody.linearVelocity = velocity;
            _rigidbody.angularVelocity = angularVelocity;
        }

        public void ResetPiece()
        {
            _isActive = false;
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
        }
    }
}
