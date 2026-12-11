using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DoomScroller.Progression
{
    // Tiny JSON reader for the server-owned parts of the profile that JsonUtility cannot
    // read (objects keyed by id, e.g. bossState). Returns Dictionary<string, object>,
    // List<object>, long, double, string, bool or null. Returns null on malformed input.
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return null;
            }

            try
            {
                var i = 0;
                var value = ReadValue(json, ref i);
                return value;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i]))
            {
                i++;
            }
        }

        private static object ReadValue(string s, ref int i)
        {
            Skip(s, ref i);
            switch (s[i])
            {
                case '{':
                {
                    var dict = new Dictionary<string, object>();
                    i++;
                    Skip(s, ref i);
                    if (s[i] == '}')
                    {
                        i++;
                        return dict;
                    }

                    while (true)
                    {
                        Skip(s, ref i);
                        var key = ReadString(s, ref i);
                        Skip(s, ref i);
                        if (s[i++] != ':')
                        {
                            throw new FormatException();
                        }

                        dict[key] = ReadValue(s, ref i);
                        Skip(s, ref i);
                        var c = s[i++];
                        if (c == '}')
                        {
                            return dict;
                        }

                        if (c != ',')
                        {
                            throw new FormatException();
                        }
                    }
                }
                case '[':
                {
                    var list = new List<object>();
                    i++;
                    Skip(s, ref i);
                    if (s[i] == ']')
                    {
                        i++;
                        return list;
                    }

                    while (true)
                    {
                        list.Add(ReadValue(s, ref i));
                        Skip(s, ref i);
                        var c = s[i++];
                        if (c == ']')
                        {
                            return list;
                        }

                        if (c != ',')
                        {
                            throw new FormatException();
                        }
                    }
                }
                case '"':
                    return ReadString(s, ref i);
                case 't':
                    i += 4;
                    return true;
                case 'f':
                    i += 5;
                    return false;
                case 'n':
                    i += 4;
                    return null;
                default:
                {
                    var start = i;
                    while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0)
                    {
                        i++;
                    }

                    var text = s.Substring(start, i - start);
                    if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var l))
                    {
                        return l;
                    }

                    return double.Parse(text, CultureInfo.InvariantCulture);
                }
            }
        }

        private static string ReadString(string s, ref int i)
        {
            if (s[i++] != '"')
            {
                throw new FormatException();
            }

            var sb = new StringBuilder();
            while (true)
            {
                var c = s[i++];
                if (c == '"')
                {
                    return sb.ToString();
                }

                if (c != '\\')
                {
                    sb.Append(c);
                    continue;
                }

                var e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16));
                        i += 4;
                        break;
                    default: sb.Append(e); break;
                }
            }
        }

        public static long AsLong(object o) => o is long l ? l : o is double d ? (long)d : 0;
        public static int AsInt(object o) => (int)AsLong(o);
    }
}
