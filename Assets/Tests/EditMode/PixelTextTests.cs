using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using TougeDrift.Data;
using TougeDrift.Story;
using TougeDrift.UI;

namespace TougeDrift.Tests.EditMode
{
    /// <summary>Every text the game shows can be drawn by the pixel fonts: no '?' for « » — ’ (they fall back to " - ').</summary>
    public class PixelTextTests
    {
        static HashSet<char> FontChars()
        {
            var j = JsonUtility.FromJson<FontJson>(File.ReadAllText(Path.Combine(Application.dataPath, "Art/UI/font_8.json")));
            return new HashSet<char>(j.chars);
        }
        [System.Serializable] class FontJson { public string chars; }

        static string Missing(HashSet<char> font, string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var bad = new System.Text.StringBuilder();
            foreach (char c in text)
            {
                if (c == ' ' || c == '\n' || font.Contains(c) || font.Contains(char.ToUpperInvariant(c)) || font.Contains(PixelText.Substitute(c))) continue;
                bad.Append(c);
            }
            return bad.ToString();
        }

        [Test]
        public void TypographicCharactersFallBackToPlainOnes()
        {
            Assert.AreEqual('"', PixelText.Substitute('«')); Assert.AreEqual('"', PixelText.Substitute('»'));
            Assert.AreEqual('-', PixelText.Substitute('—')); Assert.AreEqual('\'', PixelText.Substitute('’'));
            Assert.AreEqual('A', PixelText.Substitute('A'));
        }

        [Test]
        public void NamesAndStoryTextHaveGlyphs()
        {
            var font = FontChars(); var db = GameDatabase.Load(); Assert.IsNotNull(db);
            var bad = new List<string>();
            foreach (var t in db.tracks) { string m = Missing(font, t.nameUk) + Missing(font, t.displayName); if (m.Length > 0) bad.Add(t.id + ": " + m); }
            foreach (var r in db.rivals) { string m = Missing(font, r.displayName); if (m.Length > 0) bad.Add(r.id + ": " + m); }
            foreach (var c in db.cars) { string m = Missing(font, c.displayName) + Missing(font, c.nickname); if (m.Length > 0) bad.Add(c.id + ": " + m); }
            foreach (var p in db.parts) { string m = Missing(font, p.displayName); if (m.Length > 0) bad.Add(p.id + ": " + m); }
            foreach (var id in StoryData.Ids)
            {
                var s = StoryData.Get(id); string m = Missing(font, s.title);
                foreach (var l in s.lines) m += Missing(font, l.who) + Missing(font, l.text);
                if (m.Length > 0) bad.Add("story " + id + ": " + m);
            }
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }
    }
}
