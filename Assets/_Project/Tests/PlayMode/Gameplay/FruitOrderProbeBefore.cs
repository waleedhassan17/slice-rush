using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Reads a fruit's position in Update before the fruit's own Update (-40) has run.</summary>
    [DefaultExecutionOrder(-45)]
    public sealed class FruitOrderProbeBefore : MonoBehaviour
    {
        public Fruit Target { get; set; }

        public float SeenX { get; private set; }

        private void Update()
        {
            if (Target != null)
            {
                SeenX = Target.Position.x;
            }
        }
    }
}
