using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.VFX
{
    public sealed class FillerPool : MonoBehaviour
    {
        [SerializeField] private FillerConfigSO _config;

        private static FillerPool _instance;

        private readonly Queue<FillerPiece> _foamQueue = new Queue<FillerPiece>();
        private readonly Queue<FillerPiece> _kraftQueue = new Queue<FillerPiece>();

        public static FillerPool Instance => _instance;
        public FillerConfigSO Config => _config;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
        }

        private void Awake()
        {
            _instance = this;
            Prewarm(_config.FoamPiecePrefab, _foamQueue, _config.PrewarmPerType);
            Prewarm(_config.KraftPiecePrefab, _kraftQueue, _config.PrewarmPerType);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }

        public void SpawnBurst(FillerType type, Vector3 origin, Vector3 ejectDirection, int count)
        {
            Queue<FillerPiece> queue = type == FillerType.FoamPeanut ? _foamQueue : _kraftQueue;
            GameObject prefab = type == FillerType.FoamPeanut ? _config.FoamPiecePrefab : _config.KraftPiecePrefab;
            Vector3 baseDir = ejectDirection.sqrMagnitude > 0.001f ? ejectDirection.normalized : Vector3.up;

            for (int i = 0; i < count; i++)
            {
                FillerPiece piece = RentPiece(queue, prefab);
                Vector3 randomOffset = Random.insideUnitSphere * 0.04f;
                Vector3 dir = (baseDir + Random.insideUnitSphere * _config.EjectSpread).normalized;
                float speed = Random.Range(_config.EjectSpeedMin, _config.EjectSpeedMax);
                Vector3 spin = Random.insideUnitSphere * _config.EjectSpin;

                piece.Launch(type, origin + randomOffset, Random.rotation, dir * speed, spin, _config.PieceLifetime);
            }
        }

        private void Prewarm(GameObject prefab, Queue<FillerPiece> queue, int count)
        {
            for (int i = 0; i < count; i++)
            {
                FillerPiece piece = CreatePiece(prefab);
                piece.gameObject.SetActive(false);
                queue.Enqueue(piece);
            }
        }

        private FillerPiece RentPiece(Queue<FillerPiece> queue, GameObject prefab)
        {
            FillerPiece piece = queue.Count > 0 ? queue.Dequeue() : CreatePiece(prefab);
            piece.gameObject.SetActive(true);
            return piece;
        }

        private FillerPiece CreatePiece(GameObject prefab)
        {
            GameObject go = Instantiate(prefab, transform);
            FillerPiece piece = go.GetComponent<FillerPiece>();
            piece.Expired += HandlePieceExpired;
            return piece;
        }

        private void HandlePieceExpired(FillerPiece piece)
        {
            piece.ResetPiece();
            piece.gameObject.SetActive(false);

            if (piece.Type == FillerType.FoamPeanut)
            {
                _foamQueue.Enqueue(piece);
            }
            else
            {
                _kraftQueue.Enqueue(piece);
            }
        }
    }
}
