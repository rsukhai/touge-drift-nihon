using UnityEngine;

namespace TougeDrift.Audio
{
    /// <summary>
    /// The chiptune loop itself (square lead, triangle bass, arpeggio, noise hat, kick) as plain sample math, no AudioSource:
    /// <see cref="ChiptuneMusic"/> plays it in the game, the demo recorder renders it straight into a WAV file (nothing is played).
    /// Output is the raw mix (about -1..1 before the volume settings).
    /// </summary>
    public class ChiptuneSynth
    {
        ChiptuneMusic.Theme th; readonly int[] melody = new int[64]; readonly bool[] gate = new bool[64];
        double leadPh, bassPh, arpPh, kickPh, stepLen, stepPos; int step = -1, sampleRate = 44100;
        float env, noiseLp, hatEnv, kick, fLead, fBass, fArp; uint seed = 12345;

        public ChiptuneSynth(string themeId, int rate) { SetTheme(themeId, rate); }

        public void SetTheme(string id, int rate)
        {
            sampleRate = rate > 0 ? rate : 44100; th = ChiptuneMusic.ThemeFor(id); Compose();
            stepLen = 60.0 / th.bpm / 4.0 * sampleRate; step = -1; stepPos = stepLen;
        }

        void Compose()
        {
            var r = new System.Random(th.seed); int pos = 3;
            for (int i = 0; i < 64; i++)
            {
                if (i % 16 == 0) pos = 3 + r.Next(3);
                gate[i] = (i % 4 == 0) || r.NextDouble() < 0.45;
                pos = Mathf.Clamp(pos + r.Next(-2, 3), 0, 9); melody[i] = pos;
            }
        }

        static float Hz(int midi) { return 440f * Mathf.Pow(2f, (midi - 69) / 12f); }
        int Note(int degree, int octave) { int len = th.scale.Length; int o = Mathf.FloorToInt(degree / (float)len); return th.root + th.scale[((degree % len) + len) % len] + 12 * (o + octave); }
        float Noise() { seed = seed * 1664525u + 1013904223u; return ((seed >> 8) & 0xFFFF) / 32768f - 1f; }

        public float Next()
        {
            stepPos += 1;
            if (stepPos >= stepLen)
            {
                stepPos -= stepLen; step = (step + 1) % 64;
                int bar = step / 16, chord = th.prog[bar % th.prog.Length], inBar = step % 16;
                fBass = Hz(Note(chord, -2)); fArp = Hz(Note(chord + (inBar % 4) * 2, 0));
                if (gate[step]) { fLead = Hz(Note(chord + melody[step] - 3, 1)); env = 1f; } else env *= 0.5f;
                if (inBar % 4 == 0) kick = 1f; if (inBar % 2 == 1) hatEnv = 1f; if (inBar % 8 == 4) hatEnv = 1.4f;
            }
            double dt = 1.0 / sampleRate;
            leadPh += fLead * dt; bassPh += fBass * dt; arpPh += fArp * dt; kickPh += (40 + 120 * kick) * dt;
            leadPh %= 1; bassPh %= 1; arpPh %= 1; kickPh %= 1;
            env *= 0.99985f; hatEnv *= 0.9985f; kick *= 0.9992f;
            float lead = (leadPh < 0.25 ? 1f : -1f) * env * th.lead * 0.22f;
            float bass = (Mathf.Abs((float)bassPh * 4f - 2f) - 1f) * 0.28f;
            float arp = (arpPh < 0.5 ? 1f : -1f) * 0.07f * (0.5f + 0.5f * Mathf.Sin(step * 0.8f));
            noiseLp += (Noise() - noiseLp) * 0.7f; float hh = (Noise() - noiseLp * 0.3f) * hatEnv * 0.05f;
            float kk = Mathf.Sin((float)kickPh * 6.2832f) * kick * 0.3f;
            return lead + bass + arp + hh + kk;
        }
    }
}
