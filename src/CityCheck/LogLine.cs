using System;

namespace CS1CityCheck
{
    /// <summary>Reads what the game writes in its log. No Unity types, so it can be tried without the game.</summary>
    public static class LogLine
    {
        private const string Time = "ms | ", Wanted = "Assembly resolution failure. No assembly named '", Loading = "Custom Assets: ", NameEnd = "_Data: ", NotThere = " is not loaded (";
        /// <summary>Room for the age of a game that has run for some weeks.</summary>
        private const int LongestTime = 16;

        /// <summary>What the game says about an asset that is not in order.</summary>
        public class Asset
        {
            /// <summary>The name as the game knows it, with the number from the Workshop first.</summary>
            public string Name;
            /// <summary>In the game's own words.</summary>
            public string Reason;
            /// <summary>What it needs and does not find, or null when that is not the matter.</summary>
            public string Needs;
            /// <summary>True when the game could not use it at all.</summary>
            public bool LeftOut;
        }

        /// <summary>
        /// Skyve writes how old the game is in front of every line, like "400,740ms | ". Then the same error never looks the same twice, and nobody
        /// can count it.
        /// </summary>
        public static string WithoutTime(string line)
        {
            int end = line.IndexOf(Time, 0, Math.Min(line.Length, LongestTime + Time.Length), StringComparison.Ordinal);
            if (end < 1) return line;
            for (int i = 0; i < end; i++)
            {
                // What stands between the digits is not the same in all languages.
                if (!IsDigit(line[i]) && (i == 0 || i == end - 1 || char.IsLetter(line[i]))) return line;
            }
            return line.Substring(end + Time.Length);
        }

        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }

        /// <summary>
        /// The code somebody has asked the game for in vain, or null when the line is about something else. Mods ask to see which others are on, so
        /// nothing is wrong. When it does matter, whoever asked fails too, and that is an error of its own.
        /// </summary>
        public static string WantedCode(string line)
        {
            if (!line.StartsWith(Wanted, StringComparison.Ordinal)) return null;
            int end = line.IndexOfAny(new char[] { ',', '\'' }, Wanted.Length);
            return end < 0 ? line.Substring(Wanted.Length) : line.Substring(Wanted.Length, end - Wanted.Length);
        }

        /// <summary>The first line of an error, without the names of the code. Empty when there is none.</summary>
        public static string Short(string message)
        {
            string first = message.Trim().Split('\n')[0].Trim();
            // The game ends its own ones with the part they are from, like "  [Core]".
            int end = first.LastIndexOf("  [", StringComparison.Ordinal);
            return end > 0 && first.EndsWith("]", StringComparison.Ordinal) ? first.Substring(0, end) : first;
        }

        /// <summary>True when the message itself tells which code was running, in lines like "at Class.Method ()".</summary>
        public static bool NamesCode(string message)
        {
            foreach (string line in message.Split('\n')) if (line.TrimStart().StartsWith("at ", StringComparison.Ordinal) && line.IndexOf('(') > 0) return true;
            return false;
        }

        /// <summary>Null when the line is not about an asset. The game writes "name_Data: reason", and says first when it was still loading.</summary>
        public static Asset AboutAsset(string message)
        {
            string line = Short(message);
            int end = line.IndexOf(NameEnd, StringComparison.Ordinal), start = line.StartsWith(Loading, StringComparison.Ordinal) ? Loading.Length : 0;
            // Mods write about assets in words of their own, and begin with their name.
            if (end <= start || line[start] == '[') return null;
            Asset a = new Asset { Name = line.Substring(start, end - start), Reason = line.Substring(end + NameEnd.Length), LeftOut = start > 0 };
            int needs = a.Reason.IndexOf(NotThere, StringComparison.Ordinal), last = a.Reason.LastIndexOf(')');
            if (needs > 0 && last > needs) a.Needs = a.Reason.Substring(needs + NotThere.Length, last - needs - NotThere.Length);
            return a;
        }
    }
}
