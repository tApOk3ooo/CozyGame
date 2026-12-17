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

        [Header("Click vs Drag (Containers) & Double Click")]
        [SerializeField] private float _holdThresholdSeconds = 0.35f;
        [SerializeField] private float _dragPixelThreshold = 32f;
        [SerializeField] private float _doubleClickSeconds = 0.32f;

        [Header("Highlight")]
        [SerializeField] private Color _highlightColor = new Color(1f, 0.93f, 0.55f, 1f);
        [SerializeField, Range(0f, 1f)] private float _highlightStrength = 0.35f;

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
        public float DoubleClickSeconds => _doubleClickSeconds;
        public Color HighlightColor => _highlightColor;
        public float HighlightStrength => _highlightStrength;
        public LayerMask GrabbableLayerMask => _grabbableLayerMask;
        public LayerMask SurfaceLayerMask => _surfaceLayerMask;
    }
}
