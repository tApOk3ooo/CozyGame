using UnityEngine;

namespace CozyGame.Interaction
{
    [CreateAssetMenu(fileName = "InspectConfig", menuName = "CozyGame/Interaction/Inspect Config")]
    public sealed class InspectConfigSO : ScriptableObject
    {
        [SerializeField] private float _distanceFromCamera = 0.55f;
        [SerializeField] private float _verticalOffset = -0.02f;
        [SerializeField] private Vector3 _tiltEuler = new Vector3(12f, -18f, 0f);
        [SerializeField] private float _enterDuration = 0.35f;
        [SerializeField] private float _exitDuration = 0.3f;

        [Header("Inspect Rotation")]
        [SerializeField] private float _inspectRotateSensitivity = 0.35f;
        [SerializeField] private float _exitClickMaxSeconds = 0.25f;
        [SerializeField] private float _exitClickMaxPixels = 12f;

        public float DistanceFromCamera => _distanceFromCamera;
        public float VerticalOffset => _verticalOffset;
        public Vector3 TiltEuler => _tiltEuler;
        public float EnterDuration => _enterDuration;
        public float ExitDuration => _exitDuration;
        public float InspectRotateSensitivity => _inspectRotateSensitivity;
        public float ExitClickMaxSeconds => _exitClickMaxSeconds;
        public float ExitClickMaxPixels => _exitClickMaxPixels;
    }
}
