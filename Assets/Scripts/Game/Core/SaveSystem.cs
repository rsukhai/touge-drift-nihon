using System;
using System.IO;
using UnityEngine;

namespace TougeDrift.Core
{
    /// <summary>JSON save file in Application.persistentDataPath.</summary>
    public class SaveSystem
    {
        public string FilePath { get; }

        public SaveSystem(string fileName = "touge_save.json")
        {
            FilePath = Path.Combine(Application.persistentDataPath, fileName);
        }

        public bool Exists => File.Exists(FilePath);

        public SaveData Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("SaveSystem: failed to load save, starting fresh. " + e.Message);
                return null;
            }
        }

        public void Save(SaveData data)
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(data, true)); }
            catch (Exception e) { Debug.LogError("SaveSystem: failed to write save. " + e.Message); }
        }

        public void Delete()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("SaveSystem: delete failed. " + e.Message); }
        }
    }
}
