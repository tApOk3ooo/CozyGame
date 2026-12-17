using UnityEngine;

namespace CozyGame.Interaction
{
    public sealed class GrabbablePhysicsObject : MonoBehaviour
    {
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private bool _isContainer;
        [SerializeField] private float _followStrength = 18f;
        [SerializeField] private float _maxFollowSpeed = 16f;
        [SerializeField] private float _throwVelocityMultiplier = 1f;
        [SerializeField] private float _maxThrowSpeed = 14f;
        [SerializeField] private float _rotateSensitivity = 0.35f;
        [SerializeField] private float _uprightHopSpeed = 1.1f;
        [SerializeField] private Renderer[] _highlightRenderers;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private Color[] _baseColors;
        private MaterialPropertyBlock _propertyBlock;
        private Vector3 _localGrabPoint;
        private Vector3 _targetPosition;
        private Vector3 _smoothedVelocity;
        private bool _isGrabbed;
        private bool _hasPendingRotation;
        private Quaternion _pendingRotation;
        private float _defaultLinearDamping;
        private float _defaultAngularDamping;

        public bool IsContainer => _isContainer;
        public Vector3 CurrentPosition => _rigidbody.position;
        public Vector3 GrabPointWorld => _rigidbody.position + _rigidbody.rotation * _localGrabPoint;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            _baseColors = new Color[_highlightRenderers.Length];
            for (int i = 0; i < _highlightRenderers.Length; i++)
            {
                _baseColors[i] = _highlightRenderers[i].sharedMaterial.GetColor(BaseColorId);
            }

            _defaultLinearDamping = _rigidbody.linearDamping;
            _defaultAngularDamping = _rigidbody.angularDamping;
        }

        private void FixedUpdate()
        {
            if (!_isGrabbed)
            {
                return;
            }

            Vector3 delta = _targetPosition - GrabPointWorld;
            Vector3 desiredVelocity = Vector3.ClampMagnitude(delta * _followStrength, _maxFollowSpeed);
            _rigidbody.linearVelocity = desiredVelocity;
            _smoothedVelocity = Vector3.Lerp(_smoothedVelocity, desiredVelocity, 0.35f);

            if (_hasPendingRotation)
            {
                _rigidbody.MoveRotation(_pendingRotation);
                _rigidbody.angularVelocity = Vector3.zero;
                _hasPendingRotation = false;
            }
        }

        public void BeginGrab(Vector3 worldGrabPoint)
        {
            _isGrabbed = true;
            _localGrabPoint = Quaternion.Inverse(_rigidbody.rotation) * (worldGrabPoint - _rigidbody.position);
            _targetPosition = worldGrabPoint;
            _smoothedVelocity = Vector3.zero;
            _pendingRotation = _rigidbody.rotation;
            _hasPendingRotation = false;

            _rigidbody.useGravity = false;
            _rigidbody.linearDamping = 6f;
            _rigidbody.angularDamping = 12f;
        }

        public void StandUpright()
        {
            Vector3 euler = _rigidbody.rotation.eulerAngles;
            Quaternion upright = Quaternion.Euler(0f, euler.y, 0f);
            _rigidbody.rotation = upright;
            _rigidbody.MoveRotation(upright);
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.linearVelocity = new Vector3(0f, _uprightHopSpeed, 0f);
        }

        public void SetCavityPhysicsMode(bool isFreeInsideCavity)
        {
            _isGrabbed = false;
            _hasPendingRotation = false;

            if (isFreeInsideCavity)
            {
                _rigidbody.isKinematic = false;
                _rigidbody.useGravity = true;
                _rigidbody.linearDamping = 2f;
                _rigidbody.angularDamping = 3f;
            }
            else
            {
                if (!_rigidbody.isKinematic)
                {
                    _rigidbody.linearVelocity = Vector3.zero;
                    _rigidbody.angularVelocity = Vector3.zero;
                }
                _rigidbody.isKinematic = true;
            }
        }

        public void SetHighlighted(bool isHighlighted, Color color, float strength)
        {
            for (int i = 0; i < _highlightRenderers.Length; i++)
            {
                _highlightRenderers[i].GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, isHighlighted ? Color.Lerp(_baseColors[i], color, strength) : _baseColors[i]);
                _highlightRenderers[i].SetPropertyBlock(_propertyBlock);
            }
        }

        public void SetInspectMode(bool isInspecting)
        {
            if (isInspecting && !_rigidbody.isKinematic)
            {
                _rigidbody.linearVelocity = Vector3.zero;
                _rigidbody.angularVelocity = Vector3.zero;
            }

            _rigidbody.isKinematic = isInspecting;
        }

        public void SetGrabTarget(Vector3 worldPosition)
        {
            _targetPosition = worldPosition;
        }

        public void RotateByDelta(Vector2 mouseDelta, Transform cameraTransform)
        {
            Quaternion baseRotation = _hasPendingRotation ? _pendingRotation : _rigidbody.rotation;
            Quaternion yaw = Quaternion.AngleAxis(-mouseDelta.x * _rotateSensitivity, cameraTransform.up);
            Quaternion pitch = Quaternion.AngleAxis(mouseDelta.y * _rotateSensitivity, cameraTransform.right);
            _pendingRotation = yaw * pitch * baseRotation;
            _hasPendingRotation = true;
        }

        public void EndGrab()
        {
            _isGrabbed = false;
            _hasPendingRotation = false;

            _rigidbody.useGravity = true;
            _rigidbody.linearDamping = _defaultLinearDamping;
            _rigidbody.angularDamping = _defaultAngularDamping;
            _rigidbody.linearVelocity = Vector3.ClampMagnitude(_smoothedVelocity * _throwVelocityMultiplier, _maxThrowSpeed);
        }
    }
}
