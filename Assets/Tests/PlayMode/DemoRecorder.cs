#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor.Media;
using TougeDrift.UI;

namespace TougeDrift.Tests
{
    /// <summary>
    /// Records the demo video: renders Camera.main (overlay canvases switched to camera space for good) into a 1920x1080
    /// texture at a fixed 30 fps game clock (Time.captureFramerate) and feeds an H.264 MP4 (UnityEditor.Media.MediaEncoder).
    /// No audio track, and nothing is ever played: Unity's audio is disabled for these runs. Captions, title cards and fades
    /// are its own canvas in the game's pixel font, rebuilt for every new main camera (a camera-space canvas moved to another
    /// camera stops drawing).
    /// </summary>
    public class DemoRecorder : System.IDisposable
    {
        public const int W = 1920, H = 1080, Fps = 30;
        public int Frames { get; private set; }
        public Canvas Overlay { get; private set; }
        public readonly string Dir;
        /// <summary>The game's music rendered for the video (written next to the MP4 on Dispose; nothing is played).</summary>
        public readonly string WavPath;
        public const int AudioRate = 44100;
        public static float MusicGain = 0.8f;
        readonly List<KeyValuePair<int, string>> music = new List<KeyValuePair<int, string>>();

        readonly RenderTexture rt; readonly Texture2D tex; MediaEncoder enc;
        readonly HashSet<Canvas> converted = new HashSet<Canvas>();
        Camera overlayCam;
        Image capBar, card, fade; PixelText cap1, cap2, title, sub;
        string c1, c2, big, small; float fadeA, capY = 236f;

        public DemoRecorder(string mp4Path)
        {
            Dir = Path.GetDirectoryName(mp4Path); Directory.CreateDirectory(Dir);
            if (File.Exists(mp4Path)) File.Delete(mp4Path);
            WavPath = Path.ChangeExtension(mp4Path, ".wav"); if (File.Exists(WavPath)) File.Delete(WavPath);
            rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point }; rt.Create();
            tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var black = new Color32[W * H]; for (int i = 0; i < black.Length; i++) black[i] = new Color32(0, 0, 0, 255);
            tex.SetPixels32(black); tex.Apply(false);
            var va = new VideoTrackAttributes { frameRate = new MediaRational(Fps), width = W, height = H, includeAlpha = false, bitRateMode = UnityEditor.VideoBitrateMode.High };
            enc = new MediaEncoder(mp4Path, va);
            Time.captureFramerate = Fps;
        }

        void BuildOverlay()
        {
            if (Overlay != null) Object.Destroy(Overlay.gameObject);
            Overlay = UIFactory.CreateCanvas("DemoOverlay", 500);
            card = UIFactory.Box(Overlay.transform, new Color32(0x14, 0x10, 0x24, 0xFF), "card"); UIFactory.Stretch(card.rectTransform);
            title = UIFactory.At(UIFactory.Label(Overlay.transform, "", 2, TextAnchor.UpperCenter, UIFactory.Gold, true), 0, 92, 480, 40);
            sub = UIFactory.At(UIFactory.Label(Overlay.transform, "", 1, TextAnchor.UpperCenter, UIFactory.White), 0, 142, 480, 60);
            capBar = UIFactory.Box(Overlay.transform, new Color(0.06f, 0.05f, 0.12f, 0.82f), "capbar"); UIFactory.At(capBar.rectTransform, 132, 236, 206, 26);
            cap1 = UIFactory.At(UIFactory.Label(capBar.transform, "", 1, TextAnchor.UpperCenter, UIFactory.Gold), 0, 4, 206, 10);
            cap2 = UIFactory.At(UIFactory.Label(capBar.transform, "", 1, TextAnchor.UpperCenter, UIFactory.White), 0, 15, 206, 10);
            fade = UIFactory.Box(Overlay.transform, Color.black, "fade"); UIFactory.Stretch(fade.rectTransform); fade.raycastTarget = false;
            Apply();
        }

        void Apply()
        {
            if (Overlay == null) return;
            capBar.gameObject.SetActive(!string.IsNullOrEmpty(c1)); cap1.Text = c1 ?? ""; cap2.Text = c2 ?? "";
            UIFactory.At(capBar.rectTransform, 132, capY, 206, 26);
            bool on = !string.IsNullOrEmpty(big);
            card.gameObject.SetActive(on); title.gameObject.SetActive(on); sub.gameObject.SetActive(on); title.Text = big ?? ""; sub.Text = small ?? "";
            fade.color = new Color(0f, 0f, 0f, fadeA); fade.gameObject.SetActive(fadeA > 0.001f);
        }

        /// <summary>Two-line caption box at the bottom centre (between the HUD's info and speed corners) or at another height (y in 480x270 canvas px); null hides it.</summary>
        public void Caption(string line1, string line2 = null, float y = 236f) { c1 = line1; c2 = line2; capY = y; Apply(); }

        /// <summary>Full-screen title card; null hides it.</summary>
        public void Card(string bigText, string smallText = null) { big = bigText; small = smallText; Apply(); }

        public void SetFade(float a) { fadeA = Mathf.Clamp01(a); Apply(); }

        /// <summary>Points the frame at the main camera: video texture, own overlay (rebuilt on a new camera), overlay canvases to camera space. True when the overlay was rebuilt this frame.</summary>
        bool Prepare(Camera cam)
        {
            if (cam.targetTexture != rt) cam.targetTexture = rt;
            bool rebuilt = false;
            if (cam != overlayCam || Overlay == null) { BuildOverlay(); overlayCam = cam; rebuilt = true; }
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!c.isRootCanvas || c.renderMode != RenderMode.ScreenSpaceOverlay || !converted.Add(c)) continue;
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; c.sortingOrder += 1000;
            }
            return rebuilt;
        }

        /// <summary>Renders and encodes one frame (a frame that had to rebuild the overlay repeats the previous picture).</summary>
        public void Frame()
        {
            var cam = Camera.main;
            if (cam != null && !Prepare(cam))
            {
                cam.Render();
                RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply(false); RenderTexture.active = null;
            }
            enc.AddFrame(tex); Frames++;
        }

        /// <summary>Records `seconds` of game time.</summary>
        public IEnumerator Hold(float seconds, System.Action<float> each = null)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps));
            for (int i = 0; i < n; i++) { if (each != null) each(i / (float)Fps); yield return null; Frame(); }
        }

        public IEnumerator FadeOut(float seconds = 0.4f) { int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps)); for (int i = 1; i <= n; i++) { SetFade(i / (float)n); yield return null; Frame(); } }
        public IEnumerator FadeIn(float seconds = 0.4f) { int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Fps)); for (int i = n - 1; i >= 0; i--) { SetFade(i / (float)n); yield return null; Frame(); } }

        /// <summary>Lets `seconds` of game time pass without recording (the main camera keeps the video texture so its zoom stays right).</summary>
        public IEnumerator Skip(float seconds, System.Func<bool> until = null)
        {
            float t0 = Time.time;
            while (Time.time - t0 < seconds && (until == null || !until()))
            {
                var cam = Camera.main; if (cam != null) Prepare(cam);
                yield return null;
            }
        }

        /// <summary>From the next recorded frame on, the soundtrack is this event's theme ("" = the menu theme). The same theme again keeps playing.</summary>
        public void Music(string themeId)
        {
            themeId = themeId ?? "";
            if (music.Count > 0 && music[music.Count - 1].Value == themeId) return;
            music.Add(new KeyValuePair<int, string>(Frames, themeId));
        }

        /// <summary>
        /// Renders the soundtrack offline with the game's own synth (<see cref="TougeDrift.Audio.ChiptuneSynth"/>): one piece per theme change,
        /// 0.3 s fades at the changes (they fall on the video's fades to black), 1 s in at the start, 2.5 s out at the end; 16-bit stereo WAV.
        /// </summary>
        void RenderMusic()
        {
            long total = (long)Frames * AudioRate / Fps; if (total <= 0 || music.Count == 0) return;
            var mix = new float[total];
            for (int i = 0; i < music.Count; i++)
            {
                long a = (long)music[i].Key * AudioRate / Fps, b = i + 1 < music.Count ? (long)music[i + 1].Key * AudioRate / Fps : total;
                if (b <= a) continue;
                var synth = new TougeDrift.Audio.ChiptuneSynth(music[i].Value, AudioRate);
                float fin = (i == 0 ? 1f : 0.3f) * AudioRate, fout = (i + 1 < music.Count ? 0.3f : 2.5f) * AudioRate;
                for (long n = a; n < b; n++)
                {
                    float g = Mathf.Min(1f, Mathf.Min((n - a) / fin, (b - n) / fout));
                    mix[n] = Mathf.Clamp(synth.Next() * MusicGain * g, -1f, 1f);
                }
            }
            using (var w = new BinaryWriter(File.Create(WavPath)))
            {
                int dataBytes = (int)(total * 2 * 2);
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + dataBytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                w.Write(System.Text.Encoding.ASCII.GetBytes("fmt ")); w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(AudioRate); w.Write(AudioRate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(dataBytes);
                for (long n = 0; n < total; n++) { short v = (short)Mathf.RoundToInt(mix[n] * 32767f); w.Write(v); w.Write(v); }
            }
            var sb = new System.Text.StringBuilder();
            foreach (var m in music) sb.AppendLine((m.Key / (float)Fps).ToString("0.00") + "s " + (m.Value.Length > 0 ? m.Value : "menu"));
            File.WriteAllText(Path.ChangeExtension(WavPath, ".music.txt"), sb.ToString());
        }

        /// <summary>PNG of the last recorded frame (to check the video without a player).</summary>
        public void Snapshot(string name) { File.WriteAllBytes(Path.Combine(Dir, name + ".png"), tex.EncodeToPNG()); }

        /// <summary>Destroys every root canvas but the demo overlay.</summary>
        public void ClearCanvases()
        {
            foreach (var c in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) if (c != null && c.isRootCanvas && c != Overlay) Object.Destroy(c.gameObject);
        }

        public void Dispose()
        {
            Time.captureFramerate = 0;
            if (enc != null) { enc.Dispose(); enc = null; }
            RenderMusic();
            var cam = Camera.main; if (cam != null && cam.targetTexture == rt) cam.targetTexture = null;
            if (Overlay != null) Object.Destroy(Overlay.gameObject);
            rt.Release(); Object.Destroy(rt); Object.Destroy(tex);
        }
    }
}
#endif
