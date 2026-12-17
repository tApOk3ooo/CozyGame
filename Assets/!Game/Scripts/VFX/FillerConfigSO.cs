using UnityEngine;

namespace CozyGame.VFX
{
    public enum FillerType
    {
        FoamPeanut = 0,
        KraftPaper = 1
    }

    [CreateAssetMenu(fileName = "FillerConfig", menuName = "CozyGame/VFX/Filler Config")]
    public sealed class FillerConfigSO : ScriptableObject
    {
        [Header("Pool & Lifetime")]
        [SerializeField] private float _pieceLifetime = 30f;
        [SerializeField] private int _prewarmPerType = 20;
        [SerializeField] private GameObject _foamPiecePrefab;
        [SerializeField] private GameObject _kraftPiecePrefab;

        [Header("Burst Counts")]
        [SerializeField] private int _bagTearVfxCount = 12;
        [SerializeField] private int _bagTearPhysicalCount = 3;
        [SerializeField] private int _extractVfxCount = 18;
        [SerializeField] private int _extractPhysicalCount = 5;
        [SerializeField] private int _spillVfxCount = 10;
        [SerializeField] private int _spillPhysicalCount = 4;

        [Header("Spill & Eject")]
        [SerializeField] private int _maxSpillsPerContainer = 3;
        [SerializeField] private float _spillCooldown = 0.6f;
        [SerializeField] private float _ejectSpeedMin = 0.8f;
        [SerializeField] private float _ejectSpeedMax = 1.7f;
        [SerializeField] private float _ejectSpread = 0.55f;
        [SerializeField] private float _ejectSpin = 10f;

        public float PieceLifetime => _pieceLifetime;
        public int PrewarmPerType => _prewarmPerType;
        public GameObject FoamPiecePrefab => _foamPiecePrefab;
        public GameObject KraftPiecePrefab => _kraftPiecePrefab;
        public int BagTearVfxCount => _bagTearVfxCount;
        public int BagTearPhysicalCount => _bagTearPhysicalCount;
        public int ExtractVfxCount => _extractVfxCount;
        public int ExtractPhysicalCount => _extractPhysicalCount;
        public int SpillVfxCount => _spillVfxCount;
        public int SpillPhysicalCount => _spillPhysicalCount;
        public int MaxSpillsPerContainer => _maxSpillsPerContainer;
        public float SpillCooldown => _spillCooldown;
        public float EjectSpeedMin => _ejectSpeedMin;
        public float EjectSpeedMax => _ejectSpeedMax;
        public float EjectSpread => _ejectSpread;
        public float EjectSpin => _ejectSpin;
    }
}
