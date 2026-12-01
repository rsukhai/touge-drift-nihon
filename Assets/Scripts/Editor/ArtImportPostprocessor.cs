using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TougeDrift.EditorTools
{
    /// <summary>Applies the pixel-art import settings by path: Point filter, PPU 16, no compression, car sheets sliced 8x4 of 32x32 (frame k = row k/8 from the top).</summary>
    public class ArtImportPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() { return 5; }

        static Dictionary<string, object> manifest;

        // cell w, cell h, columns, rows (row-major from the top)
        static int[] FxGrid(string n)
        {
            switch (n)
            {
                case "tire_smoke": return new[] { 32, 32, 8, 1 }; case "dust_puff": return new[] { 32, 32, 6, 1 }; case "sparks": return new[] { 16, 16, 6, 1 };
                case "rain": return new[] { 128, 128, 4, 2 }; case "rain_splash": return new[] { 16, 16, 4, 1 }; case "petals": return new[] { 8, 8, 4, 2 };
                case "turbo_flash": return new[] { 32, 32, 6, 1 }; case "backfire": return new[] { 24, 24, 4, 1 };
            }
            return null;
        }

        static void ApplyBorder(TextureImporter ti, string name)
        {
            try
            {
                if (manifest == null) manifest = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(Path.Combine(ProjectBootstrap.ProjectRoot, "Assets/Art/UI/ui_manifest.json")));
                var e = MiniJson.Obj(manifest, name); var ns = MiniJson.Obj(e, "nineSlice");
                if (ns != null) ti.spriteBorder = new Vector4(MiniJson.F(ns, "left"), MiniJson.F(ns, "bottom"), MiniJson.F(ns, "right"), MiniJson.F(ns, "top"));
            }
            catch (System.Exception ex) { Debug.LogWarning("UI manifest border: " + ex.Message); }
        }

        void OnPreprocessTexture()
        {
            string p = assetPath;
            if (!p.StartsWith("Assets/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite; s.spritePixelsPerUnit = 16f; s.filterMode = FilterMode.Point;
            s.mipmapEnabled = false; s.wrapMode = TextureWrapMode.Clamp; s.alphaIsTransparency = true; s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteMode = (int)SpriteImportMode.Single; s.readable = false;
            s.spriteAlignment = (int)SpriteAlignment.Center; s.spritePivot = new Vector2(0.5f, 0.5f);
            bool cars = p.StartsWith("Assets/Art/Cars/");
            if (cars)
            {
                s.spriteMode = (int)SpriteImportMode.Multiple; s.readable = !p.EndsWith("_shadow.png");
            }
            else if (p.StartsWith("Assets/Art/Tracks/") && System.IO.Path.GetFileName(p).StartsWith("chunk_"))
            {
                s.spriteAlignment = (int)SpriteAlignment.BottomLeft; s.spritePivot = Vector2.zero;
            }
            ti.SetTextureSettings(s);
            if (p.StartsWith("Assets/Art/UI/")) ApplyBorder(ti, System.IO.Path.GetFileNameWithoutExtension(p));
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.maxTextureSize = 4096;
            string fxName = System.IO.Path.GetFileNameWithoutExtension(p);
            int[] grid = p.StartsWith("Assets/Art/FX/") ? FxGrid(fxName) : null;
            if (grid != null) { s.spriteMode = (int)SpriteImportMode.Multiple; }
            ti.SetTextureSettings(s);
            if (grid != null)
            {
                int cw = grid[0], chh = grid[1], cols = grid[2], rows = grid[3];
                var fm = new SpriteMetaData[cols * rows];
                for (int k = 0; k < fm.Length; k++)
                    fm[k] = new SpriteMetaData { name = fxName + "_" + k, rect = new Rect((k % cols) * cw, (rows - 1 - k / cols) * chh, cw, chh), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) };
#pragma warning disable CS0618
                ti.spritesheet = fm;
#pragma warning restore CS0618
            }
            if (cars)
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(p);
                var metas = new SpriteMetaData[32];
                for (int k = 0; k < 32; k++)
                    metas[k] = new SpriteMetaData { name = name + "_" + k, rect = new Rect((k % 8) * 32, (3 - k / 8) * 32, 32, 32), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(0.5f, 0.5f) };
#pragma warning disable CS0618
                ti.spritesheet = metas;
#pragma warning restore CS0618
            }
        }
    }
}
