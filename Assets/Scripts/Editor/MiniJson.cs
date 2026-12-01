using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace TougeDrift.EditorTools
{
    /// <summary>Tiny JSON reader for editor tools (JsonUtility cannot read arrays of arrays / dictionaries). Objects = Dictionary, arrays = List, numbers = double.</summary>
    public static class MiniJson
    {
        public static object Parse(string json) { int i = 0; return Value(json, ref i); }

        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++; Ws(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Ws(s, ref i); string k = Str(s, ref i); Ws(s, ref i); i++;   // ':'
                    d[k] = Value(s, ref i); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return d;
                }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++; Ws(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i)); Ws(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    i++; return l;
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Substring(i, 4) == "true") { i += 4; return true; }
            if (s.Substring(i, 5) == "false") { i += 5; return false; }
            if (s.Substring(i, 4) == "null") { i += 4; return null; }
            int st = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            var sb = new StringBuilder(); i++;
            while (s[i] != '"')
            {
                if (s[i] == '\\')
                {
                    i++;
                    switch (s[i])
                    {
                        case 'n': sb.Append('\n'); break; case 't': sb.Append('\t'); break; case 'r': sb.Append('\r'); break;
                        case 'u': sb.Append((char)int.Parse(s.Substring(i + 1, 4), NumberStyles.HexNumber)); i += 4; break;
                        default: sb.Append(s[i]); break;
                    }
                }
                else sb.Append(s[i]);
                i++;
            }
            i++; return sb.ToString();
        }

        public static Dictionary<string, object> Obj(object o, string key) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(key, out v) ? v as Dictionary<string, object> : null; }
        public static List<object> Arr(object o, string key) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(key, out v) ? v as List<object> : null; }
        public static float F(object o, string key, float def = 0f) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(key, out v) && v is double ? (float)(double)v : def; }
        public static int I(object o, string key, int def = 0) { return (int)F(o, key, def); }
        public static string S(object o, string key, string def = "") { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(key, out v) && v is string ? (string)v : def; }
        public static bool B(object o, string key, bool def = false) { var d = o as Dictionary<string, object>; object v; return d != null && d.TryGetValue(key, out v) && v is bool ? (bool)v : def; }
    }
}
