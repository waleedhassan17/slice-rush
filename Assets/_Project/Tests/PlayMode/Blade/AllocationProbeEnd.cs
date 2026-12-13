using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Stops the meter after every other script in Update and LateUpdate.</summary>
    [DefaultExecutionOrder(10000)]
    public sealed class AllocationProbeEnd : MonoBehaviour
    {
        public AllocationMeter Meter { get; set; }

        private void Update()
        {
            Meter?.Stop();
        }

        private void LateUpdate()
        {
            Meter?.Stop();
        }
    }
}
