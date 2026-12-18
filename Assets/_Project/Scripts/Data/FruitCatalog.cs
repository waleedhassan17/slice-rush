using System.Collections.Generic;
using SliceRush.Core;
using UnityEngine;

namespace SliceRush.Data
{
    /// <summary>
    /// The list of every kind of fruit the game can launch. It checks itself: ids must be unique, every mesh and
    /// material must be assigned, and every weight must be above zero. Problems show as warnings when the asset
    /// changes, and the inspector has a Validate button that lists them.
    /// </summary>
    [CreateAssetMenu(fileName = "FruitCatalog", menuName = "Slice Rush/Fruit Catalog")]
    public sealed class FruitCatalog : ScriptableObject
    {
        [SerializeField] private List<FruitData> _fruits = new List<FruitData>();

        /// <summary>Every kind of fruit, in the order they were added.</summary>
        public IReadOnlyList<FruitData> Fruits => _fruits;

        /// <summary>How many kinds there are.</summary>
        public int Count => _fruits.Count;

        /// <summary>Finds a kind of fruit by its id. Returns null if there is none.</summary>
        public FruitData Find(string id)
        {
            for (int i = 0; i < _fruits.Count; i++)
            {
                if (_fruits[i] != null && _fruits[i].Id == id)
                {
                    return _fruits[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Checks the catalog. Adds a line to <paramref name="problems"/> for everything wrong: an empty list, an
        /// empty entry, an id used twice, a mesh or material that is not assigned, a weight that is not above zero.
        /// </summary>
        /// <returns>True if nothing is wrong.</returns>
        public bool Validate(List<string> problems)
        {
            int before = problems.Count;
            if (_fruits.Count == 0)
            {
                problems.Add("The catalog has no fruit.");
            }

            for (int i = 0; i < _fruits.Count; i++)
            {
                FruitData fruit = _fruits[i];
                if (fruit == null)
                {
                    problems.Add($"Entry {i}: there is no fruit data here.");
                    continue;
                }

                fruit.CollectProblems(problems, $"'{fruit.name}' (entry {i})");
                if (fruit.Behaviour == FruitBehaviour.Bomb)
                {
                    problems.Add($"'{fruit.name}' (entry {i}) is a bomb. Bombs are launched by the bomb rules, not picked from the fruit catalog.");
                }

                for (int earlier = 0; earlier < i; earlier++)
                {
                    FruitData other = _fruits[earlier];
                    if (other != null && !string.IsNullOrWhiteSpace(fruit.Id) && other.Id == fruit.Id)
                    {
                        problems.Add($"Entries {earlier} and {i} both have the id '{fruit.Id}'. Ids must be unique.");
                        break;
                    }
                }
            }

            return problems.Count == before;
        }

        /// <summary>
        /// Makes the picker that chooses a fruit for each launch, by each fruit's spawn weight. The catalog must be
        /// valid. Call this once, not for each launch.
        /// </summary>
        public WeightedRandom<FruitData> CreatePicker()
        {
            var weights = new float[_fruits.Count];
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = _fruits[i].SpawnWeight;
            }

            return new WeightedRandom<FruitData>(_fruits, weights);
        }

        private void OnValidate()
        {
            var problems = new List<string>();
            if (!Validate(problems))
            {
                Debug.LogWarning($"The fruit catalog '{name}' has {problems.Count} problem(s). First: {problems[0]}", this);
            }
        }
    }
}
