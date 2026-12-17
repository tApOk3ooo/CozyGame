using System.Collections.Generic;
using UnityEngine;

namespace CozyGame.Data
{
    [CreateAssetMenu(fileName = "FigurePool", menuName = "CozyGame/Data/Figure Pool")]
    public sealed class FigurePoolSO : ScriptableObject
    {
        [SerializeField] private List<FigureDefinitionSO> _figures = new List<FigureDefinitionSO>();

        public IReadOnlyList<FigureDefinitionSO> Figures => _figures;

        public FigureDefinitionSO PickRandomFigure()
        {
            if (_figures.Count == 0)
            {
                return null;
            }

            float totalWeight = 0f;
            for (int i = 0; i < _figures.Count; i++)
            {
                totalWeight += _figures[i].SpawnWeight;
            }

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            for (int i = 0; i < _figures.Count; i++)
            {
                cumulative += _figures[i].SpawnWeight;
                if (roll <= cumulative)
                {
                    return _figures[i];
                }
            }

            return _figures[_figures.Count - 1];
        }
    }
}
