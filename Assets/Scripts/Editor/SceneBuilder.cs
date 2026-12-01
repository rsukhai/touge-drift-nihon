using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TougeDrift.Race;
using TougeDrift.UI;

namespace TougeDrift.EditorTools
{
    /// <summary>Creates the four scenes (MainMenu, Garage, Race, Settings) and registers them in Build Settings.</summary>
    public static class SceneBuilder
    {
        const string Dir = "Assets/Scenes";

        [MenuItem("TougeDrift/Build Scenes")]
        public static void BuildAll()
        {
            ProjectBootstrap.EnsureFolder(Dir);
            var list = new List<EditorBuildSettingsScene>();
            list.Add(Make("MainMenu", go => go.AddComponent<MainMenuUI>()));
            list.Add(Make("Garage", go => go.AddComponent<GarageUI>()));
            list.Add(Make("Race", go => go.AddComponent<RaceSession>()));
            list.Add(Make("Settings", go => go.AddComponent<SettingsScreen>()));
            EditorBuildSettings.scenes = list.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("TougeDrift: scenes built: " + list.Count);
        }

        static EditorBuildSettingsScene Make(string name, System.Action<GameObject> setup)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 8.4375f; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(0x14, 0x12, 0x24, 255); camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<AudioListener>();
            var root = new GameObject(name + "Root"); setup(root);
            string path = Dir + "/" + name + ".unity";
            EditorSceneManager.SaveScene(scene, path);
            return new EditorBuildSettingsScene(path, true);
        }
    }
}
