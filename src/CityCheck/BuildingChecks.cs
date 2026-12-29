using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>The checks of buildings and transport lines. They run in the simulation, and give up their turn often.</summary>
    public class BuildingChecks
    {
        private const int Slice = 2048;
        private const Building.Flags There = Building.Flags.Created | Building.Flags.Deleted;

        /// <summary>What the game itself says about a building that misses a connection, and how it is told here.</summary>
        private static readonly KeyValuePair<Notification.Problem1, string>[] First =
        {
            Say(Notification.Problem1.RoadNotConnected, Text.NoRoad), Say(Notification.Problem1.PathNotConnected, Text.NoPathOrRoad), Say(Notification.Problem1.PathNotConnectedCampus, Text.NoPathOrRoad),
            Say(Notification.Problem1.TrackNotConnected, Text.NoTrack), Say(Notification.Problem1.DepotNotConnected, Text.NoWayToLines), Say(Notification.Problem1.LineNotConnected, Text.NoLine),
            Say(Notification.Problem1.NoTrolleybusWires, Text.NoWires), Say(Notification.Problem1.FishingRouteIncomplete, Text.NoFishingRoute),
            Say(Notification.Problem1.ElectricityNotConnected, Text.NoPower), Say(Notification.Problem1.WaterNotConnected, Text.NoWater), Say(Notification.Problem1.HeatingNotConnected, Text.NoHeating),
            Say(Notification.Problem1.NoMainGate, Text.NoGate), Say(Notification.Problem1.NotInIndustryArea, Text.NoIndustryArea), Say(Notification.Problem1.NotInCampusArea, Text.NoCampusArea),
            Say(Notification.Problem1.WrongAreaType, Text.WrongArea), Say(Notification.Problem1.WrongCampusAreaType, Text.WrongArea), Say(Notification.Problem1.NotInAirportArea, Text.NoAirportArea),
            Say(Notification.Problem1.PathNotConnectedAirport, Text.NoConcourse), Say(Notification.Problem1.NoTerminal, Text.NoTerminal)
        };

        private static readonly KeyValuePair<Notification.Problem2, string>[] Second =
        {
            Say(Notification.Problem2.CannotBeReached, Text.WrongRoad), Say(Notification.Problem2.NotInPedestrianZone, Text.NoPedestrianArea),
            Say(Notification.Problem2.NoCargoServicePoint, Text.NoCargoPoint), Say(Notification.Problem2.NoGarbageServicePoint, Text.NoGarbagePoint),
            Say(Notification.Problem2.NoEventAccess, Text.NoEventRoad), Say(Notification.Problem2.NoRaceRoad, Text.NoRaceRoad), Say(Notification.Problem2.NoPitLane, Text.NoPitLane),
            Say(Notification.Problem2.PathNotConnectedRace, Text.NoPath), Say(Notification.Problem2.RouteNotCompleteRace, Text.NoRaceRoute),
            Say(Notification.Problem2.RouteNotCompleteEvent, Text.NoRaceRoute), Say(Notification.Problem2.RouteNotCompletePitLane, Text.NoRaceRoute)
        };

        private readonly Report _report;

        public BuildingChecks(Report report) { _report = report; }

        private static KeyValuePair<Notification.Problem1, string> Say(Notification.Problem1 p, string text) { return new KeyValuePair<Notification.Problem1, string>(p, text); }

        private static KeyValuePair<Notification.Problem2, string> Say(Notification.Problem2 p, string text) { return new KeyValuePair<Notification.Problem2, string>(p, text); }

        public static bool IsThere(ref Building b) { return (b.m_flags & There) == Building.Flags.Created; }

        /// <summary>Buildings that miss a road, a path, a pipe or whatever else the game says they need.</summary>
        public IEnumerator NoAccess()
        {
            BuildingManager manager = BuildingManager.instance;
            Building[] all = manager.m_buildings.m_buffer;
            // The game shows nothing for homes, shops and offices without a road. What it remembers can be old, so it is asked to look again.
            for (int i = 1; i < all.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (IsAlone(ref all[i])) manager.RoadCheckNeeded((ushort)i);
            }
            yield return Scan.NextTick;
            yield return Scan.NextTick;
            for (int i = 1; i < all.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (!IsThere(ref all[i])) continue;
                string wrong = IsAlone(ref all[i]) ? Text.NoRoad : Wrong(ref all[i]);
                if (wrong != null) _report.Add(Kind.NoAccess, House((ushort)i, wrong));
            }
        }

        /// <summary>A home, shop, office or factory with no road in front of it.</summary>
        private static bool IsAlone(ref Building b)
        {
            const Building.Flags done = Building.Flags.Abandoned | Building.Flags.Collapsed | Building.Flags.Hidden;
            if (!IsThere(ref b) || (b.m_flags & done) != 0 || (b.m_flags & Building.Flags.Completed) == 0 || b.m_accessSegment != 0 || b.m_parentBuilding != 0) return false;
            BuildingInfo info = b.Info;
            return (object)info != null && info.m_buildingAI is PrivateBuildingAI;
        }

        private static string Wrong(ref Building b)
        {
            Notification.ProblemStruct has = b.m_problems;
            if (has.IsNone) return null;
            foreach (KeyValuePair<Notification.Problem1, string> p in First) if ((has.m_Problems1 & p.Key) != 0) return p.Value;
            foreach (KeyValuePair<Notification.Problem2, string> p in Second) if ((has.m_Problems2 & p.Key) != 0) return p.Value;
            return null;
        }

        public static Place House(ushort i, string detail)
        {
            Building[] all = BuildingManager.instance.m_buildings.m_buffer;
            Place p = new Place { Built = all[i].m_buildIndex, Detail = detail, At = RoadChecks.OnMap(all[i].m_position) ? all[i].m_position : Vector3.zero };
            p.Size = Mathf.Max(20f, 8f * Mathf.Max((int)all[i].m_width, (int)all[i].m_length) + 12f);
            p.Id.Building = i;
            return p;
        }

        // Transport lines

        /// <summary>Lines the player has not finished, and stops that the vehicles cannot get to.</summary>
        public IEnumerator Lines()
        {
            TransportLine[] all = TransportManager.instance.m_lines.m_buffer;
            for (int i = 1; i < all.Length; i++)
            {
                if (i % 16 == 0) yield return null;
                if (!IsLine(ref all[i])) continue;
                int stops = all[i].CountStops((ushort)i);
                if (stops == 0) { _report.Add(Kind.Line, Line((ushort)i, 0, 0, Text.LineEmpty)); continue; }
                bool open = (all[i].m_flags & TransportLine.Flags.Complete) == 0;
                if (open) _report.Add(Kind.Line, Line((ushort)i, all[i].m_stops, 0, Text.LineOpen));
                for (int k = 0; k < stops; k++)
                {
                    ushort stop = all[i].GetStop(k);
                    // The game marks both ends of a line that is not finished too. That is told already.
                    if (stop == 0 || !IsLost(stop) || open && NetManager.instance.m_nodes.m_buffer[stop].CountSegments() < 2) continue;
                    _report.Add(Kind.Line, Line((ushort)i, stop, k + 1, string.Format(Text.LineStop, k + 1)));
                }
            }
        }

        /// <summary>One the player can see and change. The others belong to a building.</summary>
        public static bool IsLine(ref TransportLine l)
        {
            const TransportLine.Flags look = TransportLine.Flags.Created | TransportLine.Flags.Deleted | TransportLine.Flags.Temporary | TransportLine.Flags.Hidden;
            return (l.m_flags & look) == TransportLine.Flags.Created && l.m_building == 0 && (object)l.Info != null;
        }

        /// <summary>The game looks for a way from stop to stop all the time, and marks the ones without any.</summary>
        public static bool IsLost(ushort stop)
        {
            return (NetManager.instance.m_nodes.m_buffer[stop].m_problems.m_Problems1 & Notification.Problem1.LineNotConnected) != 0;
        }

        /// <param name="number">The number of the stop, from 1. 0 when it is about the whole line.</param>
        private static Place Line(ushort line, ushort stop, int number, string detail)
        {
            Place p = new Place { Detail = detail, Count = number };
            p.Id.TransportLine = line;
            if (stop != 0)
            {
                p.At = NetManager.instance.m_nodes.m_buffer[stop].m_position;
                if (number != 0) p.Stop = stop;
                p.Built = NetManager.instance.m_nodes.m_buffer[stop].m_buildIndex;
            }
            return p;
        }
    }
}
