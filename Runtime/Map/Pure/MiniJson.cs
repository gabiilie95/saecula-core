// A small JSON reader and writer with no engine and no library: objects become Dictionary<string, object>, arrays List<object>,
// numbers double, plus string, bool and null. Used by the shared map so the same code runs in Unity and in the plain-dotnet test suite.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saecula.Core.Map
{
    public static class MiniJson
    {
        public static object Parse(string text)
        {
            int i = 0;
            object v = Value(text, ref i);
            Skip(text, ref i);
            if (i != text.Length) throw new FormatException("MiniJson: text after the value at " + i);
            return v;
        }

        static void Skip(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("MiniJson: unexpected end");
            char c = s[i];
            if (c == '{') return Obj(s, ref i);
            if (c == '[') return Arr(s, ref i);
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (start == i) throw new FormatException("MiniJson: bad character '" + c + "' at " + i);
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static Dictionary<string, object> Obj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; Skip(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                string k = Str(s, ref i);
                Skip(s, ref i);
                if (s[i] != ':') throw new FormatException("MiniJson: ':' expected at " + i);
                i++;
                d[k] = Value(s, ref i);
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == '}') { i++; return d; }
                throw new FormatException("MiniJson: ',' or '}' expected at " + i);
            }
        }

        static List<object> Arr(string s, ref int i)
        {
            var l = new List<object>();
            i++; Skip(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i] == ']') { i++; return l; }
                throw new FormatException("MiniJson: ',' or ']' expected at " + i);
            }
        }

        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("MiniJson: '\"' expected at " + i);
            i++;
            var b = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { b.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': b.Append('\n'); break;
                    case 't': b.Append('\t'); break;
                    case 'r': b.Append('\r'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u': b.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture)); i += 4; break;
                    default: b.Append(e); break;
                }
            }
            i++;
            return b.ToString();
        }

        /// <summary>Compact JSON. sortKeys: objects' keys in ordinal order, so two trees compare as text.</summary>
        public static string Write(object v, bool sortKeys = false)
        {
            var b = new StringBuilder();
            WriteTo(b, v, sortKeys);
            return b.ToString();
        }

        static void WriteTo(StringBuilder b, object v, bool sortKeys)
        {
            switch (v)
            {
                case null: b.Append("null"); return;
                case bool t: b.Append(t ? "true" : "false"); return;
                case string s:
                    b.Append('"');
                    foreach (char c in s)
                    {
                        if (c == '"' || c == '\\') b.Append('\\').Append(c);
                        else if (c == '\n') b.Append("\\n");
                        else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                        else b.Append(c);
                    }
                    b.Append('"'); return;
                case double d: b.Append(d.ToString("R", CultureInfo.InvariantCulture)); return;
                case int n: b.Append(n.ToString(CultureInfo.InvariantCulture)); return;
                case float f: b.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); return;
                case Dictionary<string, object> o:
                {
                    b.Append('{'); bool first = true;
                    var keys = new List<string>(o.Keys);
                    if (sortKeys) keys.Sort(StringComparer.Ordinal);
                    foreach (var k in keys) { if (!first) b.Append(','); first = false; WriteTo(b, k, sortKeys); b.Append(':'); WriteTo(b, o[k], sortKeys); }
                    b.Append('}'); return;
                }
                case System.Collections.IEnumerable list:
                {
                    b.Append('['); bool first = true;
                    foreach (var x in list) { if (!first) b.Append(','); first = false; WriteTo(b, x, sortKeys); }
                    b.Append(']'); return;
                }
            }
            throw new ArgumentException("MiniJson: cannot write " + v.GetType());
        }

        // Reading helpers for the map's loader.
        public static double Num(Dictionary<string, object> o, string k, double fallback = 0) => o != null && o.TryGetValue(k, out var v) && v is double d ? d : fallback;
        public static string Text(Dictionary<string, object> o, string k, string fallback = null) => o != null && o.TryGetValue(k, out var v) && v is string s ? s : fallback;
        public static bool Flag(Dictionary<string, object> o, string k) => o != null && o.TryGetValue(k, out var v) && v is bool b && b;
        public static List<object> List(Dictionary<string, object> o, string k) => o != null && o.TryGetValue(k, out var v) && v is List<object> l ? l : new List<object>();
        public static Dictionary<string, object> Obj(Dictionary<string, object> o, string k) => o != null && o.TryGetValue(k, out var v) ? v as Dictionary<string, object> : null;
        public static double[] Nums(Dictionary<string, object> o, string k)
        {
            var l = List(o, k);
            var r = new double[l.Count];
            for (int i = 0; i < l.Count; i++) r[i] = l[i] is double d ? d : 0;
            return r;
        }
    }
}
