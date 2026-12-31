using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Text;
using ColossalFramework.Plugins;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// The errors since the game was started, as the game writes them in its log. One that comes back is only counted. The mod is told from the
    /// names in it, because every line of an error names the code that was running.
    /// </summary>
    public static class Errors
    {
        /// <summary>Enough to tell what is wrong. A mod that fails in new ways all the time must not fill the memory.</summary>
        private const int Most = 200;
        /// <summary>Enough lines to come from the game's own code out to the mod that has called it.</summary>
        private const int MostLines = 24;

        public class Entry
        {
            public string Message, Trace;
            public int Count;
            /// <summary>The mod it comes from. Empty for the game itself, and null until somebody has asked.</summary>
            public string Mod;
            /// <summary>The asset that is not in order, or null when it is about something else.</summary>
            public LogLine.Asset Asset;
            /// <summary>Which one of them came first.</summary>
            public int Number;
        }

        private static readonly Dictionary<string, Entry> All = new Dictionary<string, Entry>();
        /// <summary>The code that was asked for in vain, and how many times.</summary>
        private static readonly Dictionary<string, int> Asked = new Dictionary<string, int>();
        private static Dictionary<string, string> _owners;
        private static bool _on;

        public static void Listen(bool on)
        {
            if (on == _on) return;
            _on = on;
            if (on) Application.logMessageReceivedThreaded += Hear;
            else Application.logMessageReceivedThreaded -= Hear;
        }

        /// <summary>Called for every line in the log, from any thread.</summary>
        public static void Hear(string message, string trace, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Assert && type != LogType.Error) return;
            message = LogLine.WithoutTime(message ?? "");
            trace = trace ?? "";
            // The game itself has texts that were never written. It tells about them each time, and nothing is wrong.
            if (message.IndexOf("[Localization", StringComparison.Ordinal) >= 0) return;
            string code = LogLine.WantedCode(message), key = message + "\n" + trace;
            lock (All)
            {
                if (code != null)
                {
                    int n;
                    if (Asked.TryGetValue(code, out n) || Asked.Count < Most) Asked[code] = n + 1;
                    return;
                }
                if (Count(key) || All.Count >= Most) return;
            }
            Entry e = new Entry { Message = message, Trace = trace, Count = 1, Asset = LogLine.AboutAsset(message) };
            // The game keeps the names of the code to itself when somebody only writes a line. Whoever it is still waits for this to end.
            if (trace.Trim().Length == 0 && !LogLine.NamesCode(message)) e.Trace = Callers();
            lock (All)
            {
                // Another thread can have been here in the meantime.
                if (Count(key) || All.Count >= Most) return;
                e.Number = All.Count;
                All[key] = e;
            }
        }

        private static bool Count(string key)
        {
            Entry e;
            if (!All.TryGetValue(key, out e)) return false;
            e.Count++;
            return true;
        }

        /// <summary>The code that is running now, without the part that only writes to the log. Like the lines of an error.</summary>
        private static string Callers()
        {
            StringBuilder t = new StringBuilder();
            try
            {
                StackFrame[] all = new StackTrace(false).GetFrames();
                int lines = 0;
                for (int i = 0; all != null && i < all.Length && lines < MostLines; i++)
                {
                    MethodBase m = all[i].GetMethod();
                    Type from = m == null ? null : m.DeclaringType;
                    if (from == null || lines == 0 && Writes(from)) continue;
                    t.Append("at ").Append(from.FullName).Append('.').Append(m.Name).Append(" ()\n");
                    lines++;
                }
            }
            // An error in here would be written in the log too, and be heard, and so on. The mod is then only not found.
            catch (Exception) { }
            return t.ToString();
        }

        /// <summary>True for this class, and for what the game and Unity use to write a line.</summary>
        private static bool Writes(Type t)
        {
            return t == typeof(Errors) || t.Name.StartsWith("CODebugBase", StringComparison.Ordinal)
                || t.Namespace == "UnityEngine" && (t.Name == "Application" || t.Name == "Debug" || t.Name == "DebugLogHandler" || t.Name == "Logger");
        }

        public static void Forget() { lock (All) { All.Clear(); Asked.Clear(); } }

        /// <summary>The code that was asked for in vain, with the one that was asked for most often first.</summary>
        public static List<KeyValuePair<string, int>> InVain()
        {
            List<KeyValuePair<string, int>> list;
            lock (All) list = new List<KeyValuePair<string, int>>(Asked);
            list.Sort(delegate(KeyValuePair<string, int> a, KeyValuePair<string, int> b) { return a.Value != b.Value ? b.Value.CompareTo(a.Value) : string.CompareOrdinal(a.Key, b.Key); });
            return list;
        }

        /// <summary>How many times something has failed. It is asked for often, so it makes nothing new.</summary>
        public static int Total { get { lock (All) { int n = 0; foreach (Entry e in All.Values) n += e.Count; return n; } } }

        /// <summary>A list of its own, with the ones that came back most often first. Assets come last, because they seldom do more harm than to themselves.</summary>
        public static List<Entry> Sorted()
        {
            List<Entry> list;
            lock (All) list = new List<Entry>(All.Values);
            foreach (Entry e in list) if (e.Mod == null) e.Mod = e.Asset != null ? "" : Owner(e.Message + "\n" + e.Trace);
            list.Sort(delegate(Entry a, Entry b)
            {
                if ((a.Asset == null) != (b.Asset == null)) return a.Asset == null ? -1 : 1;
                return a.Count != b.Count ? b.Count.CompareTo(a.Count) : a.Number.CompareTo(b.Number);
            });
            return list;
        }

        /// <summary>The mod whose code comes first in the lines of an error, or nothing.</summary>
        public static string Owner(string lines)
        {
            if (_owners == null) _owners = FindOwners();
            return Owner(lines, _owners);
        }

        /// <param name="owners">The mod of each piece of code, by its full name.</param>
        public static string Owner(string lines, Dictionary<string, string> owners)
        {
            foreach (string raw in lines.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("at ", StringComparison.Ordinal)) line = line.Substring(3);
                // A line is like Namespace.Class.Method (Int32 a), Namespace.Class:Method(Int32) or Namespace.Class+Inside.Method ().
                int end = line.IndexOfAny(new char[] { '(', ' ', '<', '`' });
                string name = (end < 0 ? line : line.Substring(0, end)).Replace(':', '.').Replace('+', '.');
                while (name.Length > 0)
                {
                    string mod;
                    if (owners.TryGetValue(name, out mod)) return mod;
                    int dot = name.LastIndexOf('.');
                    name = dot < 0 ? "" : name.Substring(0, dot);
                }
            }
            return "";
        }

        private static Dictionary<string, string> FindOwners()
        {
            Dictionary<string, string> all = new Dictionary<string, string>();
            try
            {
                foreach (PluginManager.PluginInfo p in PluginManager.instance.GetPluginsInfo())
                {
                    if (!p.isEnabled) continue;
                    string name = NameOf(p);
                    foreach (Assembly a in p.GetAssemblies())
                    {
                        Type[] types;
                        try { types = a.GetTypes(); }
                        catch (ReflectionTypeLoadException e) { types = e.Types; }
                        foreach (Type t in types) if (t != null && t.FullName != null) all[t.FullName.Replace('+', '.')] = name;
                    }
                }
            }
            // An error without the name of its mod is still worth telling about.
            catch (Exception e) { Mod.Log("Not all mods could be looked at. " + e); }
            return all;
        }

        public static string NameOf(PluginManager.PluginInfo p)
        {
            try
            {
                ICities.IUserMod[] mods = p.GetInstances<ICities.IUserMod>();
                if (mods.Length > 0 && !string.IsNullOrEmpty(mods[0].Name)) return mods[0].Name;
            }
            catch (Exception e) { Mod.Log("A mod could not tell its name. " + e.Message); }
            return p.name;
        }
    }
}
