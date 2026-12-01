using System.IO;
using UnityEditor;
using UnityEngine;
using TougeDrift.UI;

namespace TougeDrift.EditorTools
{
    /// <summary>Collects Art/UI into Resources/UI/UIAssets.asset (fonts + named sprites).</summary>
    public static class UIAssetsBuilder
    {
        [MenuItem("TougeDrift/Build UI Assets")]
        public static void Build()
        {
            ProjectBootstrap.EnsureFolder("Assets/Resources/UI");
            string path = "Assets/Resources/UI/UIAssets.asset";
            var a = AssetDatabase.LoadAssetAtPath<UIAssets>(path);
            if (a == null) { a = ScriptableObject.CreateInstance<UIAssets>(); AssetDatabase.CreateAsset(a, path); }
            a.font8 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/font_8.png");
            a.font16 = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/font_16.png");
            a.font8Json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/UI/font_8.json");
            a.font16Json = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Art/UI/font_16.json");
            a.sprites.Clear();
            foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { "Assets/Art/UI" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>(p);
                if (sp != null) a.sprites.Add(new UIAssets.Named { name = Path.GetFileNameWithoutExtension(p), sprite = sp });
            }
            EditorUtility.SetDirty(a);
            Debug.Log("UIAssets: " + a.sprites.Count + " sprites, fonts " + (a.font8 != null) + "/" + (a.font16 != null));
        }
    }
}
