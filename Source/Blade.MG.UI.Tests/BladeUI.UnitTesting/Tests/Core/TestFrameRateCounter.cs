using Blade.MG.UI.Common;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace BladeUI.UnitTesting.Tests.Core
{
    [TestClass]
    public class TestFrameRateCounter
    {
        private readonly FrameRateCounter counter = new FrameRateCounter();
        private double time = 100;

        private void Run(double framesPerSecond, double seconds)
        {
            for (int i = 0; i < Math.Ceiling(framesPerSecond * seconds); i++)
            {
                time += 1 / framesPerSecond;
                counter.Tick(TimeSpan.FromSeconds(time));
            }
        }

        [TestMethod]
        [DataRow(0.7)] // Frames of more than a second
        [DataRow(3.0)]
        [DataRow(60.0)]
        [DataRow(5000.0)] // Frames of less than a millisecond
        public void ShowsTheNewRate_WithinTwoPeriods(double framesPerSecond)
        {
            Run(60, 5);
            Assert.AreEqual(60, counter.Rate, 0.1);

            Run(framesPerSecond, Math.Max(1.1, 2 / framesPerSecond));
            Assert.AreEqual(framesPerSecond, counter.Rate, framesPerSecond * 0.01);
        }

        [TestMethod]
        public void ShowsARate_AfterTheFirstTwoFrames()
        {
            counter.Tick(TimeSpan.FromSeconds(time));
            Run(4, 0.25);

            Assert.AreEqual(4, counter.Rate, 0.01);
        }

        [TestMethod]
        public void Reset_IgnoresTheTimeInBetween()
        {
            Run(60, 5);
            counter.Reset();
            time += 30;
            counter.Tick(TimeSpan.FromSeconds(time));
            Run(60, 1);

            Assert.AreEqual(60, counter.Rate, 0.1);
        }
    }
}
