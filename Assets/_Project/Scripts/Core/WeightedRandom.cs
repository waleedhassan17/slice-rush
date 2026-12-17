using System;
using System.Collections.Generic;

namespace SliceRush.Core
{
    /// <summary>
    /// Picks one of a fixed list of things, each more or less likely than the others. It takes the random numbers from
    /// a generator you pass in, so a seeded generator gives the same picks every time. A pick allocates nothing.
    /// </summary>
    /// <typeparam name="T">What is picked.</typeparam>
    public sealed class WeightedRandom<T>
    {
        private readonly T[] _items;
        private readonly double[] _cumulative;
        private readonly double _total;
        private readonly int _lastPickable;

        /// <summary>Sets up the list. The lists are copied, so changing them later changes nothing here.</summary>
        /// <param name="items">The things to pick from. At least one.</param>
        /// <param name="weights">How likely each is, as a number above or equal to zero. An item with weight zero is never picked.</param>
        /// <exception cref="ArgumentException">The lists are empty or of different lengths, a weight is negative or not a number, or no weight is above zero.</exception>
        public WeightedRandom(IReadOnlyList<T> items, IReadOnlyList<float> weights)
        {
            if (items == null)
            {
                throw new ArgumentNullException(nameof(items));
            }

            if (weights == null)
            {
                throw new ArgumentNullException(nameof(weights));
            }

            if (items.Count == 0)
            {
                throw new ArgumentException("There is nothing to pick from.", nameof(items));
            }

            if (items.Count != weights.Count)
            {
                throw new ArgumentException($"There are {items.Count} items but {weights.Count} weights.", nameof(weights));
            }

            _items = new T[items.Count];
            _cumulative = new double[items.Count];
            _lastPickable = -1;
            double sum = 0d;
            for (int i = 0; i < items.Count; i++)
            {
                float weight = weights[i];
                if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f)
                {
                    throw new ArgumentException($"Weight {i} is {weight}. A weight must be a number that is not below zero.", nameof(weights));
                }

                _items[i] = items[i];
                sum += weight;
                _cumulative[i] = sum;
                if (weight > 0f)
                {
                    _lastPickable = i;
                }
            }

            if (_lastPickable < 0)
            {
                throw new ArgumentException("Every weight is zero, so nothing could ever be picked.", nameof(weights));
            }

            _total = sum;
        }

        /// <summary>How many items there are, including ones that can never be picked.</summary>
        public int Count => _items.Length;

        /// <summary>The sum of all the weights.</summary>
        public double TotalWeight => _total;

        /// <summary>Gets an item by its place in the list.</summary>
        public T this[int index] => _items[index];

        /// <summary>The chance of an item being picked, from 0 to 1.</summary>
        public double ProbabilityOf(int index)
        {
            double before = index > 0 ? _cumulative[index - 1] : 0d;
            return (_cumulative[index] - before) / _total;
        }

        /// <summary>Picks an item. Uses exactly one number from the generator.</summary>
        public T Pick(Random random)
        {
            return _items[PickIndex(random)];
        }

        /// <summary>Picks an item and gives its place in the list. Uses exactly one number from the generator.</summary>
        public int PickIndex(Random random)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            double roll = random.NextDouble() * _total;

            // The first item whose running total goes past the roll. An item with weight zero has the same running
            // total as the one before it, so it is never the first to go past.
            int low = 0;
            int high = _items.Length - 1;
            while (low < high)
            {
                int middle = low + ((high - low) / 2);
                if (_cumulative[middle] > roll)
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            // A roll that rounds up to the total would land past the end, so it goes to the last item that can be picked.
            return _cumulative[low] > roll ? low : _lastPickable;
        }
    }
}
