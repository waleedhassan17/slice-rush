using SliceRush.Gameplay;
using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Reads a fruit's position in Update after the fruit's own Update (-40) has run.</summary>
    [DefaultExecutionOrder(-35)]
    public sealed class FruitOrderProbeAfter : MonoBehaviour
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
