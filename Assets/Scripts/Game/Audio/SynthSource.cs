using UnityEngine;

namespace TougeDrift.Audio
{
    /// <summary>Base for code-synthesised audio: a looping silent clip drives OnAudioFilterRead, subclasses write samples.</summary>
    [RequireComponent(typeof(AudioSource))]
    public abstract class SynthSource : MonoBehaviour
    {
        protected int sampleRate = 44100;
        protected AudioSource src;

        protected virtual void Awake()
        {
            src = GetComponent<AudioSource>(); src.playOnAwake = false; src.loop = true; src.spatialBlend = 0f;
            silent = GameAudio.Silent; if (silent) { src.mute = true; return; }   // test runs (Unity audio disabled): never query or play audio
            sampleRate = AudioSettings.outputSampleRate; if (sampleRate <= 0) sampleRate = 44100;
            var clip = AudioClip.Create("silence", 2048, 1, sampleRate, false); clip.SetData(new float[2048], 0); src.clip = clip;
        }
        bool silent;

        protected virtual void OnEnable() { if (src != null && !src.isPlaying && !silent) src.Play(); }

        void OnAudioFilterRead(float[] data, int channels)
        {
            if (silent) { System.Array.Clear(data, 0, data.Length); return; }   // test runs: write silence, never synthesise
            int frames = data.Length / channels;
            for (int i = 0; i < frames; i++)
            {
                float v = NextSample();
                for (int c = 0; c < channels; c++) data[i * channels + c] = v;
            }
        }

        protected abstract float NextSample();
        static uint seed = 12345;
        protected static float Noise() { seed = seed * 1664525u + 1013904223u; return ((seed >> 8) & 0xFFFF) / 32768f - 1f; }
    }
}
