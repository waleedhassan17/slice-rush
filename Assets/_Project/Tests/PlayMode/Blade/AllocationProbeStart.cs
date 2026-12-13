using UnityEngine;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Starts the meter before every other script in Update and LateUpdate.</summary>
    [DefaultExecutionOrder(-10000)]
    public sealed class AllocationProbeStart : MonoBehaviour
    {
        public AllocationMeter Meter { get; set; }

        private void Update()
        {
            Meter?.Start();
        }

        private void LateUpdate()
        {
            Meter?.Start();
        }
    }
}
