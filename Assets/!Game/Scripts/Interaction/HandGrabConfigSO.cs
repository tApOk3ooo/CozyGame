using UnityEngine;

namespace CozyGame.Interaction
{
    [CreateAssetMenu(fileName = "HandGrabConfig", menuName = "CozyGame/Interaction/Hand Grab Config")]
    public sealed class HandGrabConfigSO : ScriptableObject
    {
        [Header("Reach & Hover")]
        [SerializeField] private float _maxReachDistance = 3.5f;
        [SerializeField] private float _defaultHoverHeight = 0.25f;
        [SerializeField] private float _minLiftOffset = 0.05f;
        [SerializeField] private float _maxLiftOffset = 1.2f;
        [SerializeField] private float _scrollLiftStep = 0.1f;

        [Header("Click vs Drag (Containers)")]
        [SerializeField] private float _holdThresholdSeconds = 0.18f;
        [SerializeField] private float _dragPixelThreshold = 8f;

        [Header("Layers")]
        [SerializeField] private LayerMask _grabbableLayerMask;
        [SerializeField] private LayerMask _surfaceLayerMask;

        public float MaxReachDistance => _maxReachDistance;
        public float DefaultHoverHeight => _defaultHoverHeight;
        public float MinLiftOffset => _minLiftOffset;
        public float MaxLiftOffset => _maxLiftOffset;
        public float ScrollLiftStep => _scrollLiftStep;
        public float HoldThresholdSeconds => _holdThresholdSeconds;
        public float DragPixelThreshold => _dragPixelThreshold;
        public LayerMask GrabbableLayerMask => _grabbableLayerMask;
        public LayerMask SurfaceLayerMask => _surfaceLayerMask;
    }
}
