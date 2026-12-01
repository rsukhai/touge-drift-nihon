using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using TougeDrift.FX;

namespace TougeDrift.EditorTools
{
    /// <summary>Collects the sliced Art/FX sheets into Resources/FX/FxAssets.asset.</summary>
    public static class FxAssetsBuilder
    {
        static Sprite[] Sheet(string name) { return AssetDatabase.LoadAllAssetsAtPath("Assets/Art/FX/" + name + ".png").OfType<Sprite>().OrderBy(s => int.Parse(s.name.Substring(s.name.LastIndexOf('_') + 1))).ToArray(); }

        [MenuItem("TougeDrift/Build FX Assets")]
        public static void Build()
        {
            ProjectBootstrap.EnsureFolder("Assets/Resources/FX");
            string path = "Assets/Resources/FX/FxAssets.asset";
            var a = AssetDatabase.LoadAssetAtPath<FxAssets>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<FxAssets>(); AssetDatabase.CreateAsset(a, path); }
            a.smoke = Sheet("tire_smoke"); a.dust = Sheet("dust_puff"); a.sparks = Sheet("sparks"); a.rain = Sheet("rain"); a.splash = Sheet("rain_splash"); a.petals = Sheet("petals");
            a.skid = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/FX/skid_tile.png");
            a.backfire = Sheet("backfire"); a.turboFlash = Sheet("turbo_flash");
            a.brakeGlow = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/FX/brake_glow.png").OfType<Sprite>().FirstOrDefault();
            a.headlightSheet = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/FX/headlight_cone_sheet.png");
            EditorUtility.SetDirty(a);
            Debug.Log("FxAssets: smoke " + a.smoke.Length + " dust " + a.dust.Length + " sparks " + a.sparks.Length + " rain " + a.rain.Length + " skid " + (a.skid != null) + " backfire " + a.backfire.Length + " turbo " + a.turboFlash.Length + " brake " + (a.brakeGlow != null));
        }
    }
}
