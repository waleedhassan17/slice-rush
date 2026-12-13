using Unity.Profiling;

namespace SliceRush.Tests.PlayMode
{
    /// <summary>Counts garbage-collected allocations between Start and Stop on the current thread.</summary>
    public sealed class AllocationMeter
    {
        private const ProfilerRecorderOptions Options =
            ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.CollectOnlyOnCurrentThread;

        private ProfilerRecorder _recorder;

        public long Allocations { get; private set; }

        public int Measurements { get; private set; }

        public void Start()
        {
            _recorder = new ProfilerRecorder("GC.Alloc", 1, Options);
            _recorder.Start();
        }

        public void Stop()
        {
            _recorder.Stop();
            Allocations += _recorder.Count > 0 ? _recorder.GetSample(0).Count : 0;
            Measurements++;
            _recorder.Dispose();
        }
    }
}
