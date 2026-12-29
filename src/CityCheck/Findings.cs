using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>Everything that is known to be wrong in this city: what the last check found, and what the mod sees all the time.</summary>
    public class Findings
    {
        private static readonly List<Place> None = new List<Place>();
        /// <summary>An error that came back this often is not over.</summary>
        private const int Often = 10;

        private readonly List<Place> _missing = new List<Place>();
        private List<Place> _errors = new List<Place>();
        private int _errorCount;
        private bool _often;

        /// <summary>Null before the first check.</summary>
        public Report Report { get; private set; }

        public Findings()
        {
            foreach (MissingAssets.Asset a in MissingAssets.Found) _missing.Add(About(a));
        }

        private static Place About(MissingAssets.Asset a)
        {
            string workshop, name = MissingAssets.Tidy(a.Name, out workshop), many = Text.Many(a.Count, a.One, a.Many);
            Place p = new Place { Name = name, Count = a.Count, Detail = workshop == null ? many : string.Format(Text.FromWorkshop, many, workshop), Spots = a.Spots, Size = 40f, Full = a.Name };
            if (a.Spots.Count > 0) p.At = a.Spots[0];
            return p;
        }

        public List<Place> this[Kind k]
        {
            get { return k == Kind.Missing ? _missing : k == Kind.Error ? _errors : Report == null ? None : Report[k]; }
        }

        /// <summary>How many are still wrong.</summary>
        public int Left(Kind k) { return Report.Left(this[k]); }

        /// <summary>False for what has not been looked for, or could not be.</summary>
        public bool IsKnown(Kind k) { return Kinds.IsAlwaysKnown(k) || Report != null && Report.Has(k); }

        /// <summary>True when the check itself went wrong.</summary>
        public bool HasFailed(Kind k) { return Report != null && (Report.Failed & Kinds.Bit(k)) != 0; }

        /// <summary>One error is soon forgotten. One that comes back all the time is not.</summary>
        public bool IsGrave(Kind k) { return k == Kind.Error ? _often : Kinds.IsGrave(k); }

        /// <summary>How many kinds of problems there are.</summary>
        public int Problems(Settings s)
        {
            int n = 0;
            for (int i = 0; i < Kinds.Count; i++) if (s.Checks((Kind)i) && Left((Kind)i) > 0) n++;
            return n;
        }

        public void Take(Report r) { Report = r; }

        /// <summary>True when it has left the city since the check. Its number can stand for something else by now.</summary>
        public static bool IsGone(Place p)
        {
            if (p.Id.IsEmpty) return false;
            if (p.Stop != 0)
            {
                NetNode[] nodes = NetManager.instance.m_nodes.m_buffer;
                return !RoadChecks.IsThere(ref nodes[p.Stop]) || nodes[p.Stop].m_buildIndex != p.Built;
            }
            if (!Facts.IsThere(p.Id)) return true;
            return p.Id.TransportLine == 0 && Facts.Built(p.Id) != p.Built;
        }

        /// <summary>True when there are new errors.</summary>
        public bool LookForErrors()
        {
            int now = Errors.Total;
            if (now == _errorCount) return false;
            _errorCount = now;
            _errors = new List<Place>();
            _often = false;
            foreach (Errors.Entry e in Errors.Sorted())
            {
                Place p = new Place { Count = e.Count, Full = (e.Message.Trim() + "\n" + e.Trace.Trim()).Trim() };
                if (e.Asset != null) About(p, e.Asset); else About(p, e);
                _errors.Add(p);
                _often |= e.Asset == null && e.Count >= Often;
            }
            return true;
        }

        private static void About(Place p, Errors.Entry e)
        {
            string times = Text.Many(e.Count, Text.OneTime, Text.ManyTimes);
            p.Name = LogLine.Short(e.Message);
            if (p.Name.Length == 0) p.Name = Text.UnknownError;
            p.Detail = e.Mod.Length == 0 ? string.Format(Text.FromGame, times) : string.Format(Text.FromMod, times, e.Mod);
        }

        /// <summary>The game writes for those who make assets. This tells what it means for the one who plays with them.</summary>
        private static void About(Place p, LogLine.Asset a)
        {
            string workshop, nobody;
            p.Name = MissingAssets.Tidy(a.Name, out workshop);
            if (a.Reason == "Duplicate prefab name") { p.Detail = Text.AssetTwice; p.Help = Text.AssetTwiceHelp; }
            // LOD is the simple model that the game uses from far away.
            else if (a.Reason.StartsWith("LOD ", StringComparison.Ordinal)) { p.Detail = Text.AssetFar; p.Help = Text.AssetFarHelp; }
            else if (a.Reason == "NetInfo missing") { p.Detail = Text.AssetNeedsRoad; p.Help = Text.AssetNeedsRoadHelp; }
            else if (a.Needs != null) { p.Detail = string.Format(Text.AssetNeeds, MissingAssets.Tidy(a.Needs, out nobody)); p.Help = Text.AssetNeedsHelp; }
            else if (a.LeftOut) { p.Detail = string.Format(Text.AssetOut, a.Reason); p.Help = Text.AssetOutHelp; }
            else p.Detail = a.Reason;
            if (workshop != null) p.Detail = string.Format(Text.FromWorkshop, p.Detail, workshop);
        }
    }
}
