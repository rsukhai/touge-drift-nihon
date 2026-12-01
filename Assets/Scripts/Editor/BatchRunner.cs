using UnityEditor;
using UnityEngine;

namespace TougeDrift.EditorTools
{
    /// <summary>Batch entry points: -executeMethod TougeDrift.EditorTools.BatchRunner.BuildAll</summary>
    public static class BatchRunner
    {
        /// <summary>Re-imports every PNG under Assets/Art with the pixel-art settings from ArtImportPostprocessor.</summary>
        public static void ReimportArt()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art" });
            AssetDatabase.StartAssetEditing();
            try { foreach (var g in guids) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate); }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log("TougeDrift: re-imported " + guids.Length + " art textures");
        }

        /// <summary>Domain reload must stay ON (static input maps etc.); run only while the user editor is closed.</summary>
        public static void FixEditorSettings()
        {
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None;
            EditorSettings.enterPlayModeOptionsEnabled = false;
            AssetDatabase.SaveAssets();
            Debug.Log("TougeDrift: Enter Play Mode Options disabled (domain reload on)");
        }

        public static void BuildAll()
        {
            FixEditorSettings();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            ReimportArt();
            ProjectBootstrap.CreateAllBatch();
            SceneBuilder.BuildAll();
            AssetDatabase.SaveAssets();
        }
    }
}
