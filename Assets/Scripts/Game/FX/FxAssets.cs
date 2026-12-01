using UnityEngine;

namespace TougeDrift.FX
{
    /// <summary>Particle / decal sprites from Art/FX, bundled into Resources/FX/FxAssets by the editor (FxAssetsBuilder).</summary>
    public class FxAssets : ScriptableObject
    {
        public Sprite[] smoke, dust, sparks, rain, splash, petals, backfire, turboFlash;
        public Sprite skid, brakeGlow;
        /// <summary>Art/FX/headlight_cone_sheet.png: 8x4 cells of 128 px, frame k = cone rotated like car frame k, car centre = cell centre.</summary>
        public Texture2D headlightSheet;
        [System.NonSerialized] Sprite[] headlightFrames;
        /// <summary>The 32 cone frames, cut at runtime from the sheet (the importer keeps it as one sprite).</summary>
        public Sprite[] HeadlightFrames
        {
            get
            {
                if (headlightFrames != null || headlightSheet == null || headlightSheet.width < 1024 || headlightSheet.height < 512) return headlightFrames;
                headlightFrames = new Sprite[32];
                for (int k = 0; k < 32; k++)
                    headlightFrames[k] = Sprite.Create(headlightSheet, new Rect((k % 8) * 128, headlightSheet.height - (k / 8 + 1) * 128, 128, 128), new Vector2(0.5f, 0.5f), 16f);
                return headlightFrames;
            }
        }
        static FxAssets inst;
        internal static void ResetStatics() { inst = null; }
        public static FxAssets I { get { if (inst == null) inst = Resources.Load<FxAssets>("FX/FxAssets"); return inst; } }
    }
}
