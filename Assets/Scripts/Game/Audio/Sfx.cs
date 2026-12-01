using UnityEngine;

namespace TougeDrift.Audio
{
    /// <summary>One-shot effects generated in code: countdown beeps, checkpoint, impact, finish jingle.</summary>
    public static class Sfx
    {
        static AudioSource src;
        static AudioClip beep, go, cp, hit, win, lose, pop, hiss, tape;

        static AudioClip Tone(string name, float[] freqs, float[] lens, float vol = 0.5f, bool square = true, float decay = 6f)
        {
            int sr = AudioSettings.outputSampleRate; float total = 0; foreach (var l in lens) total += l;
            var data = new float[(int)(total * sr)]; int pos = 0;
            for (int n = 0; n < freqs.Length; n++)
            {
                int cnt = (int)(lens[n] * sr);
                for (int i = 0; i < cnt && pos < data.Length; i++, pos++)
                {
                    float t = i / (float)sr, ph = freqs[n] * t % 1f, w = freqs[n] <= 0 ? 0 : (square ? (ph < 0.5f ? 1f : -1f) : Mathf.Sin(ph * 6.2832f));
                    data[pos] = w * vol * Mathf.Exp(-decay * t / lens[n]);
                }
            }
            var c = AudioClip.Create(name, data.Length, 1, sr, false); c.SetData(data, 0); return c;
        }

        static AudioClip Burst(string name, float len, float vol, float lowPass = 0.4f, float decay = 9f)
        {
            int sr = AudioSettings.outputSampleRate; var d = new float[(int)(len * sr)]; var rnd = new System.Random(3); float lp = 0;
            for (int i = 0; i < d.Length; i++) { lp += ((float)rnd.NextDouble() * 2 - 1 - lp) * lowPass; d[i] = lp * vol * Mathf.Exp(-decay * i / d.Length); }
            var c = AudioClip.Create(name, d.Length, 1, sr, false); c.SetData(d, 0); return c;
        }

        internal static void ResetStatics() { src = null; beep = go = cp = hit = win = lose = pop = hiss = tape = null; }

        static void Init()
        {
            if (src != null || GameAudio.Silent) return;   // test runs: no audio objects at all
            var go = new GameObject("Sfx"); Object.DontDestroyOnLoad(go); src = go.AddComponent<AudioSource>(); src.spatialBlend = 0f;
            beep = Tone("beep", new[] { 440f }, new[] { 0.15f });
            Sfx.go = Tone("go", new[] { 880f }, new[] { 0.35f }); cp = Tone("cp", new[] { 660f, 990f }, new[] { 0.07f, 0.12f }, 0.4f);
            hit = Burst("hit", 0.25f, 0.9f);
            tape = Tone("tape", new[] { 659f, 988f, 1319f }, new[] { 0.07f, 0.07f, 0.22f }, 0.4f, false, 3f);
            pop = Burst("pop", 0.07f, 1f, 0.25f, 5f); hiss = Burst("hiss", 0.35f, 0.35f, 0.9f, 4f);
            win = Tone("win", new[] { 523f, 659f, 784f, 1047f }, new[] { 0.12f, 0.12f, 0.12f, 0.4f }, 0.45f, true, 3f);
            lose = Tone("lose", new[] { 392f, 330f, 262f }, new[] { 0.18f, 0.18f, 0.5f }, 0.45f, true, 3f);
        }

        static void Play(AudioClip c, float vol = 1f, float pitch = 1f) { if (GameAudio.Silent) return; Init(); src.pitch = pitch; src.PlayOneShot(c, vol * GameAudio.Master * GameAudio.Sfx); }
        public static void Countdown(int v) { Init(); if (v > 0) Play(beep); else Play(go); }
        public static void Checkpoint() { Init(); Play(cp); }
        public static void Impact(float kmh) { Init(); Play(hit, Mathf.Clamp01(kmh / 60f), Random.Range(0.8f, 1.2f)); }
        public static void Finish(bool won) { Init(); Play(won ? win : lose); }
        /// <summary>Exhaust backfire pop (tuned exhaust), louder with the part tier.</summary>
        public static void Backfire(float strength) { Init(); Play(pop, Mathf.Clamp01(0.35f + 0.5f * strength), Random.Range(0.7f, 1.1f)); }
        /// <summary>A found cassette: three soft rising notes.</summary>
        public static void Cassette() { Init(); Play(tape); }
        /// <summary>Turbo blow-off valve hiss on lift-off.</summary>
        public static void BlowOff(float strength) { Init(); Play(hiss, Mathf.Clamp01(0.3f + 0.4f * strength), Random.Range(1.3f, 1.6f)); }
    }
}
