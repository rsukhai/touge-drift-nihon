using UnityEngine;
using TougeDrift.Core;
using TougeDrift.Story;
using TougeDrift.Tracks;
using TougeDrift.Vehicle;

namespace TougeDrift.Race
{
    /// <summary>
    /// Daisuke's cassette of this event (CassetteRules / CassetteData): a small glinting pixel cassette on the outside edge of the
    /// tightest corner. Driving over it (2.4 m) saves it at once (achievement + 5 REP, even if the race is not finished) and reports the count.
    /// Not spawned when already found.
    /// </summary>
    public class CassettePickup : MonoBehaviour
    {
        public bool Taken { get; private set; }
        public Vector2 Position { get; private set; }   // world units
        public string TrackId { get; private set; }
        /// <summary>found count (1..7), Daisuke's line.</summary>
        public event System.Action<int, string> Collected;

        RaceManager race; CareerProgress career; SpriteRenderer sr; float t; static Sprite sprite;

        public static CassettePickup Create(RaceManager rm, TrackRuntime track, string trackId, CareerProgress career)
        {
            if (rm == null || track == null || track.geometry == null || career == null || CassetteData.Number(trackId) == 0) return null;
            if (career.Data.achievements.Contains(CassetteData.Key(trackId))) return null;
            var smp = track.geometry.samples; int n = smp.Length; if (n < 20) return null;
            float[] s = new float[n], tx = new float[n], ty = new float[n];
            for (int i = 0; i < n; i++) { s[i] = smp[i].s; tx[i] = smp[i].tx; ty[i] = smp[i].ty; }
            float side; int k = CassetteRules.ChooseSpot(s, tx, ty, out side);
            var p = smp[k]; float off = side * CassetteRules.EdgeShare * p.w * 0.5f;
            var go = new GameObject("Cassette_" + trackId); var c = go.AddComponent<CassettePickup>();
            c.race = rm; c.career = career; c.TrackId = trackId;
            c.Position = new Vector2(WorldScale.MetersToUnits(p.x + p.nx * off), WorldScale.MetersToUnits(p.y + p.ny * off));
            go.transform.position = c.Position; go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(p.ty, p.tx) * Mathf.Rad2Deg - 90f);
            c.sr = go.AddComponent<SpriteRenderer>(); c.sr.sprite = MakeSprite(); c.sr.sortingOrder = 9;
            return c;
        }

        /// <summary>12x8 pixel cassette: light outline, dark body, cream label with a red stripe, two reels.</summary>
        static Sprite MakeSprite()
        {
            if (sprite != null) return sprite;
            var tex = new Texture2D(12, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            Color edge = new Color32(0xF2, 0xF2, 0xEE, 255), body = new Color32(0x2B, 0x2B, 0x36, 255), label = new Color32(0xF2, 0xD6, 0xA0, 255), red = new Color32(0xC8, 0x10, 0x2E, 255), reel = new Color32(0xF2, 0xF2, 0xEE, 255);
            for (int y = 0; y < 8; y++) for (int x = 0; x < 12; x++)
            {
                Color c = (x == 0 || x == 11 || y == 0 || y == 7) ? edge : body;
                if (y >= 4 && y <= 6 && x >= 2 && x <= 9) c = y == 5 ? red : label;
                if (y == 2 && (x == 3 || x == 8)) c = reel;
                tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return sprite = UnityEngine.Sprite.Create(tex, new Rect(0, 0, 12, 8), new Vector2(0.5f, 0.5f), 16f);
        }

        void Update()
        {
            if (Taken || race == null || race.Player == null || race.Player.Car == null) return;
            t += Time.deltaTime;
            float glint = Mathf.PingPong(t * 1.6f, 1f);
            sr.color = Color.Lerp(Color.white, new Color(1f, 0.9f, 0.6f), glint);
            transform.localScale = Vector3.one * (1.4f + 0.15f * Mathf.Sin(t * 5f));
            if (race.State != RaceState.Racing) return;
            float d = (race.Player.Car.Body.position - Position).magnitude * WorldScale.MetersPerUnit;
            if (d <= CassetteRules.PickupRadiusM) Collect();
        }

        /// <summary>Saves the cassette (also used by tests).</summary>
        public void Collect()
        {
            if (Taken) return;
            Taken = true; sr.enabled = false;
            career.Data.achievements.Add(CassetteData.Key(TrackId)); career.Data.rep += CassetteRules.RepEach; career.Save();
            TougeDrift.Audio.Sfx.Cassette();
            if (Collected != null) Collected(CassetteData.Found(career.Data.achievements), CassetteData.LineFor(TrackId));
        }
    }
}
