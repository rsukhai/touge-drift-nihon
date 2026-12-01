using UnityEngine;

namespace TougeDrift.Audio
{
    /// <summary>Chiptune loop synthesised in code (square lead, triangle bass, arpeggio, noise hat): plays <see cref="ChiptuneSynth"/> through the audio filter. Key, tempo and mood per event theme.</summary>
    public class ChiptuneMusic : SynthSource
    {
        public struct Theme { public float bpm; public int root; public int[] scale; public int[] prog; public int seed; public float lead; }
        static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 }, Dorian = { 0, 2, 3, 5, 7, 9, 10 }, Major = { 0, 2, 4, 5, 7, 9, 11 };

        public static Theme ThemeFor(string id)
        {
            switch (id)
            {
                case "race_01_touge_down": return new Theme { bpm = 144, root = 57, scale = Minor, prog = new[] { 0, 5, 2, 6 }, seed = 11, lead = 0.5f };
                case "race_02_docks": return new Theme { bpm = 128, root = 50, scale = Minor, prog = new[] { 0, 3, 5, 4 }, seed = 22, lead = 0.45f };
                case "race_03_shuto": return new Theme { bpm = 156, root = 52, scale = Dorian, prog = new[] { 0, 6, 4, 3 }, seed = 33, lead = 0.5f };
                case "race_04_circuit": return new Theme { bpm = 164, root = 48, scale = Major, prog = new[] { 0, 4, 5, 3 }, seed = 44, lead = 0.5f };
                case "race_05_boss": return new Theme { bpm = 174, root = 54, scale = Minor, prog = new[] { 0, 5, 3, 4 }, seed = 55, lead = 0.55f };
                case "race_06_akeno_pass": return new Theme { bpm = 150, root = 55, scale = Dorian, prog = new[] { 0, 3, 6, 4 }, seed = 66, lead = 0.5f };
                case "race_07_resort": return new Theme { bpm = 168, root = 50, scale = Minor, prog = new[] { 0, 6, 3, 5 }, seed = 77, lead = 0.55f };
                default: return new Theme { bpm = 112, root = 57, scale = Minor, prog = new[] { 0, 5, 2, 6 }, seed = 7, lead = 0.4f };
            }
        }

        ChiptuneSynth synth; public bool playing = true;

        public void SetTheme(string id) { if (synth == null) synth = new ChiptuneSynth(id, sampleRate); else synth.SetTheme(id, sampleRate); }
        protected override void Awake() { base.Awake(); SetTheme(""); }

        protected override float NextSample()
        {
            if (!playing || synth == null) return 0f;
            return Mathf.Clamp(synth.Next() * GameAudio.Master * GameAudio.Music, -1f, 1f);
        }
    }
}
