// SPDX-License-Identifier: GPL-3.0-or-later
// SPDX-FileCopyrightText: 2026 Wouter Gritter

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FanControl.AsusFanBroker
{
    /// <summary>
    /// Minimal JSON reader for the service's compact, single-line responses
    /// (flat objects of scalars such as {"ok":true,"fans":3} or {"rpm":1234}).
    ///
    /// Hand-rolled so the plugin has zero runtime dependencies beyond the BCL —
    /// System.Text.Json is not available on netstandard2.0 without shipping extra
    /// assemblies. Requests are built as plain strings in <see cref="BrokerClient"/>,
    /// so only parsing is needed here.
    /// </summary>
    internal static class MiniJson
    {
        public static Dictionary<string, object> ParseObject(string s)
        {
            int i = 0;
            if (!(ParseValue(s, ref i) is Dictionary<string, object> obj))
                throw new FormatException("expected a JSON object");
            return obj;
        }

        private static object ParseValue(string s, ref int i)
        {
            SkipWs(s, ref i);
            switch (s[i])
            {
                case '{': return ParseObj(s, ref i);
                case '[': return ParseArr(s, ref i);
                case '"': return ParseString(s, ref i);
                case 't': Expect(s, ref i, "true"); return true;
                case 'f': Expect(s, ref i, "false"); return false;
                case 'n': Expect(s, ref i, "null"); return null;
                default: return ParseNumber(s, ref i);
            }
        }

        private static Dictionary<string, object> ParseObj(string s, ref int i)
        {
            var d = new Dictionary<string, object>();
            i++; // consume '{'
            SkipWs(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                SkipWs(s, ref i);
                string key = ParseString(s, ref i);
                SkipWs(s, ref i);
                if (s[i++] != ':') throw new FormatException("expected ':'");
                d[key] = ParseValue(s, ref i);
                SkipWs(s, ref i);
                char c = s[i++];
                if (c == ',') continue;
                if (c == '}') break;
                throw new FormatException("expected ',' or '}'");
            }
            return d;
        }

        private static List<object> ParseArr(string s, ref int i)
        {
            var list = new List<object>();
            i++; // consume '['
            SkipWs(s, ref i);
            if (s[i] == ']') { i++; return list; }
            while (true)
            {
                list.Add(ParseValue(s, ref i));
                SkipWs(s, ref i);
                char c = s[i++];
                if (c == ',') continue;
                if (c == ']') break;
                throw new FormatException("expected ',' or ']'");
            }
            return list;
        }

        private static string ParseString(string s, ref int i)
        {
            if (s[i++] != '"') throw new FormatException("expected string");
            var sb = new StringBuilder();
            while (true)
            {
                char c = s[i++];
                if (c == '"') break;
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        sb.Append((char)int.Parse(s.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                        i += 4;
                        break;
                    default: throw new FormatException("bad escape: \\" + e);
                }
            }
            return sb.ToString();
        }

        private static double ParseNumber(string s, ref int i)
        {
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(start, i - start), CultureInfo.InvariantCulture);
        }

        private static void Expect(string s, ref int i, string literal)
        {
            if (i + literal.Length > s.Length || s.Substring(i, literal.Length) != literal)
                throw new FormatException("expected '" + literal + "'");
            i += literal.Length;
        }

        private static void SkipWs(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }
    }
}
