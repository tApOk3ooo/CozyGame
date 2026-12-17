using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Audio
{
    public enum SoundId
    {
        BoxOpen = 0,
        BoxDrop = 1,
        BoxSlide = 2,
        BagTear = 3,
        BagDrop = 4,
        BagRub = 5,
        StyrofoamPour = 6,
        PaperPour = 7,
        PlasticFigureSlide = 8,
        PlasticFigureDrop = 9,
        PlasticFigureHit = 10,
        MetalFigureSlide = 11,
        MetalFigureDrop = 12,
        MetalFigureHit = 13,
        Footstep = 14
    }

    [Serializable]
    public sealed class SoundEntry
    {
        [SerializeField] private SoundId _id;
        [SerializeField] private AudioClip[] _clips;
        [SerializeField, Range(0f, 1f)] private float _volume = 0.85f;
        [SerializeField, Range(0.5f, 1.5f)] private float _pitchMin = 0.94f;
        [SerializeField, Range(0.5f, 1.5f)] private float _pitchMax = 1.06f;
        [SerializeField, Range(0f, 1f)] private float _spatialBlend = 1f;
        [SerializeField, Min(0.1f)] private float _minDistance = 0.5f;
        [SerializeField, Min(1f)] private float _maxDistance = 12f;

        public SoundId Id => _id;
        public AudioClip[] Clips => _clips;
        public float Volume => _volume;
        public float PitchMin => _pitchMin;
        public float PitchMax => _pitchMax;
        public float SpatialBlend => _spatialBlend;
        public float MinDistance => _minDistance;
        public float MaxDistance => _maxDistance;
    }

    [CreateAssetMenu(fileName = "SoundLibrary", menuName = "CozyGame/Audio/Sound Library")]
    public sealed class SoundLibrarySO : ScriptableObject
    {
        [SerializeField] private SoundEntry[] _entries;

        private Dictionary<SoundId, SoundEntry> _lookup;

        private void OnEnable()
        {
            BuildLookup();
        }

        public bool TryGetEntry(SoundId id, out SoundEntry entry)
        {
            if (_lookup == null)
            {
                BuildLookup();
            }

            return _lookup.TryGetValue(id, out entry);
        }

        private void BuildLookup()
        {
            _lookup = new Dictionary<SoundId, SoundEntry>();

            if (_entries == null)
            {
                return;
            }

            for (int i = 0; i < _entries.Length; i++)
            {
                SoundEntry current = _entries[i];
                if (current != null)
                {
                    _lookup[current.Id] = current;
                }
            }
        }
    }
}
