using UnityEngine;

namespace TougeDrift.Tracks
{
    /// <summary>Runtime bundle for one baked track: geometry + meta JSON and the chunk sprites. Built by TrackPackBuilder into Resources/TrackPacks.</summary>
    public class TrackPackSO : ScriptableObject
    {
        public string trackId;
        public TextAsset geometry, meta;
        public Sprite[] chunkSprites;
        public Vector2Int[] chunkCoords;
        public Sprite[] overSprites;           // props_high + overhead layers (drawn above the cars)
        public Vector2Int[] overCoords;
        public Sprite coneSprite, fujiBackdrop;
        [System.Serializable] public class NamedSprite { public string name; public Sprite sprite; }
        public NamedSprite[] animSprites = new NamedSprite[0];   // frames of animated neon / lantern props, keyed by meta path (Props/xxx_f0.png)
        public static TrackPackSO Load(string id) { return Resources.Load<TrackPackSO>("TrackPacks/" + id); }
    }
}
