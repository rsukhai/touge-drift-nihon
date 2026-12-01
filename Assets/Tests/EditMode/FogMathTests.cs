using System;
using NUnit.Framework;
using TougeDrift.Core;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Dawn fog: clear circle around the player, opaque far away, smooth noise, dither steps.</summary>
    public class FogMathTests
    {
        [Test]
        public void NoiseIsSmoothAndInRange()
        {
            for (int i = 0; i < 200; i++)
            {
                float x = i * 0.37f, y = i * 0.61f, n = FogMath.Noise(x, y);
                Assert.That(n, Is.InRange(0f, 1f));
                Assert.AreEqual(n, FogMath.Noise(x, y), 0f, "deterministic");
                Assert.Less(Math.Abs(FogMath.Noise(x + 0.01f, y) - n), 0.05f, "continuous");
            }
        }

        [Test]
        public void ClearAroundThePlayerThickAway()
        {
            Assert.AreEqual(0f, FogMath.Alpha(3f, 2f, 0f, 0f, 5f, 0.8f), "inside the clear circle");
            float far = FogMath.Alpha(40f, 0f, 0f, 0f, 5f, 0.8f);
            Assert.That(far, Is.InRange(0.8f * 0.55f - 1e-4f, 0.8f + 1e-4f), "beyond 26 m: 55-100% of the density");
            float mid = FogMath.Alpha(16f, 0f, 0f, 0f, 5f, 0.8f);
            Assert.That(mid, Is.GreaterThan(0f).And.LessThan(far + 0.2f), "fades in between");
            Assert.AreEqual(0f, FogMath.Alpha(40f, 0f, 0f, 0f, 5f, 0f), "no fog");
        }

        [Test]
        public void DitherUsesTheFogStepsAndKeepsTheAverage()
        {
            Assert.AreEqual(0f, FogMath.Dither(0f, 1, 2)); Assert.AreEqual(0.9f, FogMath.Dither(1f, 3, 3), 1e-5f);
            float sum = 0f;
            for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++)
            {
                float d = FogMath.Dither(0.45f, x, y); sum += d;   // 0.45 x 4 steps = 1.8: between step 1 (0.3) and step 2 (0.55), 80% the upper
                Assert.IsTrue(Math.Abs(d - 0.3f) < 1e-5f || Math.Abs(d - 0.55f) < 1e-5f, "dithers between the 0.3 and 0.55 steps: " + d);
            }
            Assert.AreEqual(0.3f * 0.2f + 0.55f * 0.8f, sum / 16f, 0.02f, "80/20 mix of the two steps");
        }
    }
}
