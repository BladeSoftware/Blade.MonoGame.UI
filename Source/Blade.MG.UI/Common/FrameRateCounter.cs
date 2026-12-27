using System.Diagnostics;

namespace Blade.MG.UI.Common
{
    /// <summary>
    /// Measures how many frames there are per second, by counting them over a short period.
    /// Shows the rate of the last half second, however fast or slow the frames are.
    /// </summary>
    public class FrameRateCounter
    {
        /// <summary>How often the rate is updated. A frame that takes longer than this updates it straight away</summary>
        public static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.5);

        private TimeSpan start;
        private int frames = -1; // -1 = waiting for the first frame
        private bool hasRate;

        /// <summary>Frames per second</summary>
        public float Rate { get; private set; }

        /// <summary>Count a frame. Returns the current rate</summary>
        public float Tick() => Tick(Stopwatch.GetElapsedTime(0));

        /// <summary>Count a frame at the given time. Returns the current rate</summary>
        public float Tick(TimeSpan time)
        {
            if (frames < 0)
            {
                start = time;
                frames = 0;
                return Rate;
            }

            frames++;

            TimeSpan elapsed = time - start;
            if (elapsed >= UpdateInterval)
            {
                Rate = (float)(frames / elapsed.TotalSeconds);
                hasRate = true;
                start = time;
                frames = 0;
            }
            else if (!hasRate && elapsed > TimeSpan.Zero)
            {
                // Don't wait for the first period to end before showing something
                Rate = (float)(frames / elapsed.TotalSeconds);
            }

            return Rate;
        }

        /// <summary>Start again, e.g. after a time in which the frames weren't counted</summary>
        public void Reset()
        {
            frames = -1;
            hasRate = false;
        }
    }
}
