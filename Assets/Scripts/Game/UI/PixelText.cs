using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TougeDrift.UI
{
    /// <summary>Bitmap-font text (Nihon-8 / Nihon-16 atlas from Art/UI). Uppercase glyph set: lowercase is folded. Integer pixel scale, optional 1 px drop shadow.</summary>
    public class PixelText : MaskableGraphic
    {
        [System.Serializable] class GlyphJson { public string ch; public int index, advance; }
        [System.Serializable] class FontJson { public string chars; public int cellWidth, cellHeight, columns, lineHeight; public GlyphJson[] glyphs; }

        public enum Face { Small, Tall }
        [SerializeField] string text = "";
        public Face face = Face.Small;
        public int scale = 1;
        public TextAnchor anchor = TextAnchor.UpperLeft;
        public bool shadow = true, wrap = true;
        public Color shadowColor = new Color32(0x14, 0x12, 0x24, 255);

        static readonly Dictionary<Face, Parsed> cache = new Dictionary<Face, Parsed>();
        class Parsed { public FontJson j; public Texture2D tex; public Dictionary<char, GlyphJson> map = new Dictionary<char, GlyphJson>(); }

        protected PixelText() { useLegacyMeshGeneration = false; }

        public string Text { get { return text; } set { if (text != value) { text = value; SetVerticesDirty(); } } }
        public override Texture mainTexture { get { var p = Get(face); return p != null ? (Texture)p.tex : base.mainTexture; } }

        static Parsed Get(Face f)
        {
            Parsed p; if (cache.TryGetValue(f, out p) && p.tex != null) return p;
            var a = UIAssets.I; if (a == null) return null;
            var tex = f == Face.Small ? a.font8 : a.font16; var json = f == Face.Small ? a.font8Json : a.font16Json;
            if (tex == null || json == null) return null;
            p = new Parsed { tex = tex, j = JsonUtility.FromJson<FontJson>(json.text) };
            foreach (var g in p.j.glyphs) if (!string.IsNullOrEmpty(g.ch)) p.map[g.ch[0]] = g;
            cache[f] = p; return p;
        }

        internal static void ResetStatics() { cache.Clear(); }
        public static bool Ready(Face f) { return Get(f) != null; }
        public int DebugQuadCount { get; private set; }

        public float MeasureWidth(string s) { var p = Get(face); if (p == null) return 0f; float w = 0; foreach (char c in s) w += Adv(p, c) * scale; return w; }
        static int Adv(Parsed p, char c) { GlyphJson g; return p.map.TryGetValue(Fold(p, c), out g) ? g.advance : 4; }
        static char Fold(Parsed p, char c)
        {
            if (p.map.ContainsKey(c)) return c;
            string u = char.ToUpperInvariant(c).ToString(); if (p.map.ContainsKey(u[0])) return u[0];
            char s = Substitute(c); return s != c && p.map.ContainsKey(s) ? s : '?';
        }

        /// <summary>Typographic characters the pixel fonts have no glyph for, drawn as their plain look-alikes (« » — … ’).</summary>
        public static char Substitute(char c)
        {
            switch (c)
            {
                case '«': case '»': case '“': case '”': case '„': return '"';
                case '—': case '–': case '−': return '-';
                case '’': case '‘': case 'ʼ': return '\'';
                case '…': return '.';
                case ' ': return ' ';
                default: return c;
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var p = Get(face); if (p == null || string.IsNullOrEmpty(text)) return;
            float cw = p.j.cellWidth, ch = p.j.cellHeight, lh = p.j.lineHeight * scale, maxW = wrap ? rectTransform.rect.width : float.MaxValue;
            var lines = Layout(p, maxW);
            float totalH = lines.Count * lh; Rect r = rectTransform.rect;
            float y0 = anchor <= TextAnchor.UpperRight ? r.yMax : anchor <= TextAnchor.MiddleRight ? r.center.y + totalH * 0.5f : r.yMin + totalH;
            for (int li = 0; li < lines.Count; li++)
            {
                string line = lines[li]; float w = 0; foreach (char c in line) w += Adv(p, c) * scale;
                int col = (int)anchor % 3;
                float x = col == 0 ? r.xMin : col == 1 ? r.center.x - w * 0.5f : r.xMax - w;
                x = Mathf.Round(x); float y = Mathf.Round(y0 - li * lh);
                for (int pass = shadow ? 0 : 1; pass < 2; pass++)
                {
                    float px = x + (pass == 0 ? scale : 0), py = y - (pass == 0 ? scale : 0); Color32 col32 = pass == 0 ? shadowColor * new Color(1, 1, 1, color.a) : color;
                    foreach (char c in line)
                    {
                        GlyphJson g; p.map.TryGetValue(Fold(p, c), out g);
                        if (g != null && c != ' ') Quad(vh, px, py - ch * scale, cw * scale, ch * scale, g.index, p, col32);
                        px += (g != null ? g.advance : 4) * scale;
                    }
                }
            }
        }

        List<string> Layout(Parsed p, float maxW)
        {
            var res = new List<string>();
            foreach (var para in text.Split('\n'))
            {
                if (!wrap) { res.Add(para); continue; }
                string cur = ""; float curW = 0;
                foreach (var word in para.Split(' '))
                {
                    float ww = 0; foreach (char c in word + " ") ww += Adv(p, c) * scale;
                    if (curW + ww - Adv(p, ' ') * scale > maxW && cur.Length > 0) { res.Add(cur.TrimEnd()); cur = ""; curW = 0; }
                    cur += word + " "; curW += ww;
                }
                res.Add(cur.TrimEnd());
            }
            return res;
        }

        void Quad(VertexHelper vh, float x, float y, float w, float h, int index, Parsed p, Color32 c)
        {
            int cols = p.j.columns, cx = index % cols, cy = index / cols;
            float tw = p.tex.width, th = p.tex.height;
            float u0 = cx * p.j.cellWidth / tw, u1 = (cx + 1) * p.j.cellWidth / tw, v1 = 1f - cy * p.j.cellHeight / th, v0 = 1f - (cy + 1) * p.j.cellHeight / th;
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(x, y), c, new Vector2(u0, v0)); vh.AddVert(new Vector3(x, y + h), c, new Vector2(u0, v1));
            vh.AddVert(new Vector3(x + w, y + h), c, new Vector2(u1, v1)); vh.AddVert(new Vector3(x + w, y), c, new Vector2(u1, v0));
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i + 2, i + 3, i); DebugQuadCount++;
        }
    }
}
