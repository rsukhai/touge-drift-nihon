using System;
using System.Collections.Generic;
using UnityEngine;

namespace TougeDrift.UI
{
    /// <summary>Pixel UI resources (Art/UI): fonts, 9-slice sprites, portraits, backgrounds. Built by the editor (UIAssetsBuilder) into Resources/UI/UIAssets.</summary>
    public class UIAssets : ScriptableObject
    {
        [Serializable] public class Named { public string name; public Sprite sprite; }
        public Texture2D font8, font16;
        public TextAsset font8Json, font16Json;
        public List<Named> sprites = new List<Named>();

        static UIAssets inst;
        Dictionary<string, Sprite> map;

        internal static void ResetStatics() { inst = null; }
        public static UIAssets I { get { if (inst == null) inst = Resources.Load<UIAssets>("UI/UIAssets"); return inst; } }

        public static Sprite Sprite(string name)
        {
            var a = I; if (a == null) return null;
            if (a.map == null) { a.map = new Dictionary<string, Sprite>(); foreach (var n in a.sprites) if (n.sprite != null) a.map[n.name] = n.sprite; }
            Sprite s; return a.map.TryGetValue(name, out s) ? s : null;
        }
    }
}
