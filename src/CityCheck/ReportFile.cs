using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ColossalFramework.IO;
using ColossalFramework.Plugins;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>Everything that was found, as a text that can be read outside the game and sent to somebody who can help.</summary>
    public static class ReportFile
    {
        public static string FilePath { get { return Path.Combine(DataLocation.localApplicationData, "CS1_CityCheck_Report.txt"); } }

        public static void Write(Findings found, Settings settings)
        {
            File.WriteAllText(FilePath, Compose(found, settings), Encoding.UTF8);
        }

        private static string Compose(Findings found, Settings settings)
        {
            StringBuilder t = new StringBuilder();
            string city = SimulationManager.instance.m_metaData.m_CityName;
            Line(t, "City Check " + typeof(ReportFile).Assembly.GetName().Version.ToString(3) + ", " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            Line(t, "City: " + (string.IsNullOrEmpty(city) ? CS1CityCheck.Text.UnnamedCity : city));
            Line(t, "Game: " + BuildConfig.applicationVersionFull);
            if (found.Report != null) Line(t, string.Format(CultureInfo.InvariantCulture, "The check worked for {0:0} ms and watched {1} of the game's frames.", found.Report.Milliseconds, found.Report.Frames));
            for (int i = 0; i < Kinds.Count; i++)
            {
                Kind k = (Kind)i;
                List<Place> places = found[k];
                Line(t, "");
                Line(t, CS1CityCheck.Text.Kinds[i] + ": " + (!settings.Checks(k) ? CS1CityCheck.Text.Off : found.HasFailed(k) ? CS1CityCheck.Text.Failed : !found.IsKnown(k) ? CS1CityCheck.Text.NotLooked : CS1CityCheck.Text.Large(places.Count)));
                foreach (Place p in places) About(t, k, p);
                if (k == Kind.Error) InVain(t);
            }
            Line(t, "");
            Line(t, "Limits");
            for (int i = 0; i < Limits.All.Length; i++) Line(t, "  " + CS1CityCheck.Text.LimitNames[i] + ": " + Limits.All[i].Tell(Limits.All[i].Count()));
            Memory m = Memory.Look();
            if (m.Game > 0f) Line(t, "      " + CS1CityCheck.Text.Number(m.Game, 1) + " GB of it to the game itself, and " + CS1CityCheck.Text.Number(m.Left, 1) + " GB is left");
            Line(t, "");
            Line(t, "Mods that are on");
            foreach (PluginManager.PluginInfo p in PluginManager.instance.GetPluginsInfo()) if (p.isEnabled) Line(t, "  " + Errors.NameOf(p));
            return t.ToString();
        }

        private static void About(StringBuilder t, Kind k, Place p)
        {
            string line = "  " + Names.Of(p);
            // The name of a node has its number already.
            if (p.Id.Index != 0 && p.Id.NetNode == 0) line += " (" + p.Id.Type + " " + p.Id.Index + ")";
            line += ": " + (p.Fixed ? (k == Kind.Restless ? CS1CityCheck.Text.Held : CS1CityCheck.Text.Removed) : Findings.IsGone(p) ? CS1CityCheck.Text.Gone : Names.Detail(p));
            if (p.HasSpot) line += string.Format(CultureInfo.InvariantCulture, " at {0:0}, {1:0}", p.At.x, p.At.z);
            Line(t, line);
            if (p.Help != null) Line(t, "      " + p.Help);
            if (p.Full != null) foreach (string part in p.Full.Split('\n')) Line(t, "      " + part.TrimEnd());
        }

        /// <summary>It is in the log as an error, so whoever reads both can see that it was not forgotten.</summary>
        private static void InVain(StringBuilder t)
        {
            List<KeyValuePair<string, int>> all = Errors.InVain();
            if (all.Count == 0) return;
            int times = 0;
            foreach (KeyValuePair<string, int> one in all) times += one.Value;
            Line(t, "  Not counted, because it is normal: " + CS1CityCheck.Text.Many(times, "once", "{0} times") + " a mod or an asset has asked for code that isn't loaded, mostly to see which mods are on.");
            foreach (KeyValuePair<string, int> one in all) Line(t, "      " + one.Key + ": " + CS1CityCheck.Text.Many(one.Value, "once", "{0} times"));
        }

        private static void Line(StringBuilder t, string line) { t.Append(line).Append("\r\n"); }
    }
}
