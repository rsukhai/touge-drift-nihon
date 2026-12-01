using NUnit.Framework;
using TougeDrift.Audio;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>The chiptune synth as plain math (no AudioSource): audible, bounded and repeatable for every theme. Never plays anything.</summary>
    public class MusicSynthTests
    {
        static readonly string[] Themes = { "", "race_01_touge_down", "race_02_docks", "race_03_shuto", "race_04_circuit", "race_05_boss", "race_06_akeno_pass", "race_07_resort" };

        [Test]
        public void EveryThemeIsAudibleAndBounded()
        {
            foreach (var id in Themes)
            {
                var s = new ChiptuneSynth(id, 44100); double sum = 0; float peak = 0f;
                for (int i = 0; i < 44100 * 2; i++) { float v = s.Next(); sum += v * v; peak = System.Math.Max(peak, System.Math.Abs(v)); }
                double rms = System.Math.Sqrt(sum / (44100 * 2));
                Assert.Greater(rms, 0.03, id + " audible"); Assert.Less(peak, 1.2f, id + " no runaway");
            }
        }

        [Test]
        public void SameThemeSameSamples()
        {
            var a = new ChiptuneSynth("race_05_boss", 44100); var b = new ChiptuneSynth("race_05_boss", 44100);
            for (int i = 0; i < 20000; i++) Assert.AreEqual(a.Next(), b.Next(), "sample " + i);
        }
    }
}
