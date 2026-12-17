using UnityEngine;

namespace CozyGame.Player
{
    [CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "CozyGame/Player/Movement Config")]
    public sealed class PlayerMovementConfigSO : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField] private float _moveSpeed = 3.2f;
        [SerializeField] private float _acceleration = 14f;
        [SerializeField] private float _deceleration = 16f;
        [SerializeField] private float _gravity = -15f;

        [Header("Camera Edge Look")]
        [SerializeField, Range(0.05f, 0.4f)] private float _edgeZone = 0.15f;
        [SerializeField] private float _maxEdgeTurnSpeed = 110f;
        [SerializeField, Min(1f)] private float _edgeSpeedPower = 2f;
        [SerializeField] private float _minPitch = -70f;
        [SerializeField] private float _maxPitch = 75f;

        public float MoveSpeed => _moveSpeed;
        public float Acceleration => _acceleration;
        public float Deceleration => _deceleration;
        public float Gravity => _gravity;
        public float EdgeZone => _edgeZone;
        public float MaxEdgeTurnSpeed => _maxEdgeTurnSpeed;
        public float EdgeSpeedPower => _edgeSpeedPower;
        public float MinPitch => _minPitch;
        public float MaxPitch => _maxPitch;
    }
}
