using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Audio
{
    public sealed class AudioManager : MonoBehaviour
    {
        [SerializeField] private SoundLibrarySO _library;
        [SerializeField, Min(4)] private int _initialPoolSize = 16;

        [Header("Background Music")]
        [SerializeField] private AudioClip _backgroundMusic;
        [SerializeField, Range(0f, 1f)] private float _musicVolume = 0.25f;
        [SerializeField] private bool _playMusicOnStart = true;

        private static AudioManager _instance;

        private readonly Queue<AudioSource> _availableSources = new Queue<AudioSource>();
        private readonly List<AudioSource> _activeSources = new List<AudioSource>();
        private AudioSource _musicSource;

        public static AudioManager Instance => _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        private void Awake()
        {
            _instance = this;
            InitializeMusicSource();
            PrewarmPool(_initialPoolSize);
        }

        private void Start()
        {
            if (_playMusicOnStart && _backgroundMusic != null)
            {
                PlayMusic(_backgroundMusic);
            }
        }

        private void Update()
        {
            for (int i = _activeSources.Count - 1; i >= 0; i--)
            {
                AudioSource source = _activeSources[i];
                if (!source.isPlaying)
                {
                    source.clip = null;
                    source.gameObject.SetActive(false);
                    _activeSources.RemoveAt(i);
                    _availableSources.Enqueue(source);
                }
            }
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (clip == null)
            {
                return;
            }

            _musicSource.clip = clip;
            _musicSource.volume = _musicVolume;
            _musicSource.Play();
        }

        public void StopMusic()
        {
            _musicSource.Stop();
        }

        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            _musicSource.volume = _musicVolume;
        }

        public void PlayAtPoint(SoundId id, Vector3 position, float volumeScale = 1f)
        {
            if (!_library.TryGetEntry(id, out SoundEntry entry))
            {
                return;
            }

            AudioClip[] clips = entry.Clips;
            if (clips == null || clips.Length == 0)
            {
                return;
            }

            AudioClip clip = clips[Random.Range(0, clips.Length)];
            if (clip == null)
            {
                return;
            }

            AudioSource source = RentSource();
            source.transform.position = position;
            source.clip = clip;
            source.volume = Mathf.Clamp01(entry.Volume * volumeScale);
            source.pitch = Random.Range(entry.PitchMin, entry.PitchMax);
            source.spatialBlend = entry.SpatialBlend;
            source.minDistance = entry.MinDistance;
            source.maxDistance = entry.MaxDistance;
            source.Play();

            _activeSources.Add(source);
        }

        private void InitializeMusicSource()
        {
            GameObject go = new GameObject("MusicSource");
            go.transform.SetParent(transform, false);

            _musicSource = go.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = _musicVolume;
        }

        private void PrewarmPool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                AudioSource source = CreateSource();
                source.gameObject.SetActive(false);
                _availableSources.Enqueue(source);
            }
        }

        private AudioSource RentSource()
        {
            AudioSource source = _availableSources.Count > 0
                ? _availableSources.Dequeue()
                : CreateSource();

            source.gameObject.SetActive(true);
            return source;
        }

        private AudioSource CreateSource()
        {
            GameObject go = new GameObject("PooledAudioSource");
            go.transform.SetParent(transform, false);

            AudioSource source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            return source;
        }
    }
}
