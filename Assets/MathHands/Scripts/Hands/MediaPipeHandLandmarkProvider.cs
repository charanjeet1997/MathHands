using System.Diagnostics;

namespace MathHands
{
    /// <summary>
    /// Receives aggregated finger counts from <c>GestureBridge</c> and hands them to
    /// <see cref="HandCountService"/>.
    ///
    /// MediaPipe delivers results on a background thread in LIVE_STREAM mode, so writes
    /// are locked and the reader only ever sees a whole snapshot.
    ///
    /// Results also stop arriving entirely when tracking drops, rather than arriving with
    /// zero hands, so a snapshot older than <see cref="_stalenessSeconds"/> is treated as
    /// "no hands" instead of being reported as a stale live count.
    /// </summary>
    public class MediaPipeHandLandmarkProvider : IHandLandmarkProvider
    {
        private readonly object _lock = new object();
        private readonly double _stalenessSeconds;

        private int _total;
        private int _hands;
        private long _stamp = -1;

        public MediaPipeHandLandmarkProvider(float stalenessSeconds = 0.4f)
        {
            _stalenessSeconds = stalenessSeconds;
        }

        /// <summary>Called from the MediaPipe result thread, once per frame of results.</summary>
        public void Submit(int total, int handsTracked)
        {
            lock (_lock)
            {
                _total = total;
                _hands = handsTracked;
                _stamp = Stopwatch.GetTimestamp();
            }
        }

        public bool TryGetRawCount(out int total, out int handsTracked)
        {
            total = 0;
            handsTracked = 0;

            lock (_lock)
            {
                if (_stamp < 0)
                {
                    return false;
                }

                double age = (Stopwatch.GetTimestamp() - _stamp) / (double)Stopwatch.Frequency;
                if (age > _stalenessSeconds || _hands <= 0)
                {
                    return false;
                }

                // A tracked hand showing no fingers is the answer 0, not an absence of hands.
                total = _total;
                handsTracked = _hands;
                return true;
            }
        }
    }
}
