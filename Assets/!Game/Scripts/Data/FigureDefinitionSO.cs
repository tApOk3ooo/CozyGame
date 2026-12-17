using UnityEngine;

namespace CozyGame.Data
{
    [CreateAssetMenu(fileName = "FigureDefinition", menuName = "CozyGame/Data/Figure Definition")]
    public sealed class FigureDefinitionSO : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0.01f)] private float _spawnWeight = 1f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public GameObject Prefab => _prefab;
        public float SpawnWeight => _spawnWeight;
    }
}
