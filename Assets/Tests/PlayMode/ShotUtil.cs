using System.IO;
using UnityEngine;

namespace TougeDrift.Tests
{
    /// <summary>Renders the main camera (and all overlay canvases) into a PNG. Needs a graphics device (run without -nographics).</summary>
    public static class ShotUtil
    {
        public static string Dir { get { string d = System.Environment.GetEnvironmentVariable("SHOT_DIR"); if (string.IsNullOrEmpty(d)) d = Path.Combine(Application.dataPath, "../Shots"); Directory.CreateDirectory(d); return d; } }

        public static string Capture(string name, int w = 960, int h = 540)
        {
            var cam = Camera.main; if (cam == null) { Debug.LogWarning("ShotUtil: no main camera"); return null; }
            var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var modes = new RenderMode[canvases.Length]; var cams = new Camera[canvases.Length];
            for (int i = 0; i < canvases.Length; i++) { modes[i] = canvases[i].renderMode; cams[i] = canvases[i].worldCamera; if (modes[i] == RenderMode.ScreenSpaceOverlay) { canvases[i].renderMode = RenderMode.ScreenSpaceCamera; canvases[i].worldCamera = cam; canvases[i].planeDistance = 1f; canvases[i].sortingOrder += 1000; } }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            var prev = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
            for (int i = 0; i < canvases.Length; i++) if (canvases[i] != null) { canvases[i].renderMode = modes[i]; canvases[i].worldCamera = cams[i]; if (modes[i] == RenderMode.ScreenSpaceOverlay) canvases[i].sortingOrder -= 1000; }
            string path = Path.Combine(Dir, name + ".png"); File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(rt); Object.Destroy(tex);
            return path;
        }
    }
}
