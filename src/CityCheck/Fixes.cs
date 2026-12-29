using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>What became of one thing that should be put right, or back again.</summary>
    public class Outcome
    {
        public Place Place;
        /// <summary>False when the city has changed since the check. Then nothing was done.</summary>
        public bool Done;
        /// <summary>What it is in the city now. Something that is built again gets a new number.</summary>
        public InstanceID Id;
        public uint Built;
        /// <summary>The stop of a line, when it is about one.</summary>
        public ushort Stop;
        /// <summary>Puts it back as it was. Null when that is not possible.</summary>
        public Func<Outcome> Back;
    }

    /// <summary>
    /// Puts things right, one at a time and with the game's own methods. All of it runs in the simulation. The city goes on between the check
    /// and the player's yes, so each thing is looked at once more before it is touched.
    /// </summary>
    public class Fixes
    {
        private readonly RoadChecks _roads = new RoadChecks(null);
        private readonly NetManager _net = NetManager.instance;
        private readonly NetNode[] _nodes = NetManager.instance.m_nodes.m_buffer;
        private readonly NetSegment[] _segments = NetManager.instance.m_segments.m_buffer;

        /// <summary>True for what the mod can put right by itself. The rest takes a builder.</summary>
        public static bool Can(Kind kind, Place p)
        {
            switch (kind)
            {
                case Kind.Broken: case Kind.Stuck: case Kind.Short: case Kind.Double: case Kind.Loose: return true;
                case Kind.Line: return p.Detail != Text.LineOpen;
                case Kind.Restless: return CanHold(p.Id.NetNode);
                default: return false;
            }
        }

        /// <summary>True when it can be put back.</summary>
        public static bool CanUndo(Kind kind, Place p)
        {
            return kind == Kind.Restless || kind == Kind.Short || kind == Kind.Double || kind == Kind.Loose || kind == Kind.Line && p.Stop != 0;
        }

        public Outcome Fix(Kind kind, Place p)
        {
            switch (kind)
            {
                case Kind.Restless: return Hold(p, true);
                case Kind.Broken: return p.Id.NetNode != 0 ? Mend(p) : RemoveBroken(p);
                case Kind.Line: return p.Stop != 0 ? RemoveStop(p) : RemoveLine(p);
                case Kind.Stuck: return RemoveStuck(p);
                case Kind.Short: return IsSame(p) && _roads.IsShort(p.Id.NetSegment) ? RemoveRoad(p) : Nothing(p);
                case Kind.Double: return IsSame(p) && HasTwin(p.Id.NetSegment) ? RemoveRoad(p) : Nothing(p);
                case Kind.Loose: return RemoveNode(p);
                default: return Nothing(p);
            }
        }

        private static Outcome Nothing(Place p) { return new Outcome { Place = p, Id = p.Id, Built = p.Built }; }

        private static Outcome Done(Place p, Func<Outcome> back) { return new Outcome { Place = p, Done = true, Id = p.Id, Built = p.Built, Back = back }; }

        /// <summary>True while the number still stands for what the check has found.</summary>
        private bool IsSame(Place p)
        {
            if (p.Id.NetNode != 0) return RoadChecks.IsThere(ref _nodes[p.Id.NetNode]) && _nodes[p.Id.NetNode].m_buildIndex == p.Built;
            if (p.Id.NetSegment != 0) return RoadChecks.IsThere(ref _segments[p.Id.NetSegment]) && Facts.Built(ref _segments[p.Id.NetSegment]) == p.Built;
            return false;
        }

        // Restless nodes

        /// <summary>
        /// Paths look for a road next to them and join it. Only they can do without. What stops of a line, runways and harbours join is what
        /// they are there for.
        /// </summary>
        public static bool CanHold(ushort node)
        {
            NetNode n = NetManager.instance.m_nodes.m_buffer[node];
            if (node == 0 || n.m_transportLine != 0 || (object)n.Info == null) return false;
            NetAI ai = n.Info.m_netAI;
            return ai is PedestrianPathAI || ai is PedestrianWayAI || ai is PedestrianBridgeAI || ai is PedestrianTunnelAI;
        }

        private Outcome Hold(Place p, bool still)
        {
            ushort i = p.Id.NetNode;
            bool now = (_nodes[i].m_flags & NetNode.Flags.ForbidLaneConnection) != 0;
            if (!IsSame(p) || now == still || !CanHold(i)) return Nothing(p);
            if (still) _nodes[i].m_flags |= NetNode.Flags.ForbidLaneConnection;
            else _nodes[i].m_flags &= ~NetNode.Flags.ForbidLaneConnection;
            _net.UpdateNode(i);
            Func<Outcome> back = null;
            if (still) back = delegate { return Hold(p, false); };
            return Done(p, back);
        }

        // Damaged ones

        /// <summary>Lets a node forget the roads that are not there. Without any road left it goes too.</summary>
        private Outcome Mend(Place p)
        {
            ushort i = p.Id.NetNode;
            if (!IsSame(p) || _roads.WrongNode(i) == null) return Nothing(p);
            bool usable = (object)_nodes[i].Info != null && RoadChecks.OnMap(_nodes[i].m_position);
            int left = 0;
            for (int k = 0; k < 8; k++)
            {
                ushort s = _nodes[i].GetSegment(k);
                if (s == 0) continue;
                if (s < _segments.Length && RoadChecks.IsThere(ref _segments[s]) && (_segments[s].m_startNode == i || _segments[s].m_endNode == i))
                {
                    if (usable) { left++; continue; }
                    _net.ReleaseSegment(s, true);
                }
                else _nodes[i].RemoveSegment(s);
            }
            if (left == 0) _net.ReleaseNode(i); else _net.UpdateNode(i);
            return Done(p, null);
        }

        private Outcome RemoveBroken(Place p)
        {
            ushort i = p.Id.NetSegment;
            if (!IsSame(p) || _roads.Wrong(i) == null) return Nothing(p);
            // The game believes these numbers. It must not follow them out of the city.
            if (_segments[i].m_startNode >= _nodes.Length) _segments[i].m_startNode = 0;
            if (_segments[i].m_endNode >= _nodes.Length || _segments[i].m_endNode == _segments[i].m_startNode) _segments[i].m_endNode = 0;
            if (!_roads.OwnsLanes(i)) _segments[i].m_lanes = 0;
            _net.ReleaseSegment(i, false);
            return Done(p, null);
        }

        // Roads and nodes that can be built again

        private bool HasTwin(ushort segment)
        {
            ushort n = _segments[segment].m_startNode;
            for (int k = 0; k < 8; k++)
            {
                ushort s = _nodes[n].GetSegment(k);
                if (s != 0 && s != segment && _roads.IsSame(n, segment, s)) return true;
            }
            return false;
        }

        private Outcome RemoveRoad(Place p)
        {
            Road road = new Road(p.Id.NetSegment);
            _net.ReleaseSegment(p.Id.NetSegment, false);
            return Done(p, delegate
            {
                ushort i = road.Build();
                if (i == 0) return Nothing(p);
                Outcome o = Done(p, null);
                o.Id.NetSegment = i;
                o.Built = Facts.Built(ref _segments[i]);
                return o;
            });
        }

        private Outcome RemoveNode(Place p)
        {
            ushort i = p.Id.NetNode;
            if (!IsSame(p) || !_roads.IsLoose(i)) return Nothing(p);
            End end = new End(i);
            _net.ReleaseNode(i);
            return Done(p, delegate
            {
                ushort n = end.Build();
                if (n == 0) return Nothing(p);
                Outcome o = Done(p, null);
                o.Id.NetNode = n;
                return o;
            });
        }

        /// <summary>A node as it was, to find it or to build it again.</summary>
        private class End
        {
            private readonly ushort _number;
            private readonly NetInfo _info;
            private readonly Vector3 _at;
            private readonly uint _built;
            private readonly byte _elevation;

            public End(ushort i)
            {
                NetNode n = NetManager.instance.m_nodes.m_buffer[i];
                _number = i;
                _info = n.Info;
                _at = n.m_position;
                _built = n.m_buildIndex;
                _elevation = n.m_elevation;
            }

            /// <summary>0 when it is gone.</summary>
            public ushort Find()
            {
                NetNode[] all = NetManager.instance.m_nodes.m_buffer;
                return RoadChecks.IsThere(ref all[_number]) && all[_number].m_buildIndex == _built ? _number : (ushort)0;
            }

            /// <summary>0 when the city has no room for it.</summary>
            public ushort Build()
            {
                ushort i;
                if (!NetManager.instance.CreateNode(out i, ref SimulationManager.instance.m_randomizer, _info, _at, _built)) return 0;
                NetManager.instance.m_nodes.m_buffer[i].m_elevation = _elevation;
                return i;
            }
        }

        /// <summary>A piece of road as it was.</summary>
        private class Road
        {
            private const NetSegment.Flags Kept = NetSegment.Flags.HeavyBan | NetSegment.Flags.BikeBan | NetSegment.Flags.CarBan;
            private readonly NetSegment _was;
            private readonly End _start, _end;
            private readonly string _name;

            public Road(ushort i)
            {
                _was = NetManager.instance.m_segments.m_buffer[i];
                _start = new End(_was.m_startNode);
                _end = new End(_was.m_endNode);
                InstanceID id = new InstanceID();
                id.NetSegment = i;
                if ((_was.m_flags & NetSegment.Flags.CustomName) != 0) _name = InstanceManager.instance.GetName(id);
            }

            /// <summary>0 when there is no room, or when something else is there now.</summary>
            public ushort Build()
            {
                NetManager net = NetManager.instance;
                NetNode[] nodes = net.m_nodes.m_buffer;
                ushort a = _start.Find(), b = _end.Find(), i;
                bool newStart = a == 0, newEnd = b == 0;
                if (newStart) a = _start.Build();
                if (newEnd) b = _end.Build();
                NetSegment was = _was;
                if (a == 0 || b == 0 || !net.CreateSegment(out i, ref SimulationManager.instance.m_randomizer, was.Info, was.TreeInfo, a, b, was.m_startDirection, was.m_endDirection, was.m_buildIndex, was.m_modifiedIndex, (was.m_flags & NetSegment.Flags.Invert) != 0))
                {
                    if (newStart && a != 0) net.ReleaseNode(a);
                    if (newEnd && b != 0) net.ReleaseNode(b);
                    return 0;
                }
                net.m_segments.m_buffer[i].m_flags |= was.m_flags & Kept;
                net.m_segments.m_buffer[i].m_nameSeed = was.m_nameSeed;
                if (_name != null)
                {
                    InstanceID id = new InstanceID();
                    id.NetSegment = i;
                    net.m_segments.m_buffer[i].m_flags |= NetSegment.Flags.CustomName;
                    InstanceManager.instance.SetName(id, _name);
                }
                return i;
            }
        }

        // Transport lines

        private static Outcome RemoveLine(Place p)
        {
            TransportLine[] all = TransportManager.instance.m_lines.m_buffer;
            ushort i = p.Id.TransportLine;
            if (!BuildingChecks.IsLine(ref all[i]) || all[i].m_stops != 0) return Nothing(p);
            TransportManager.instance.ReleaseLine(i);
            return Done(p, null);
        }

        private Outcome RemoveStop(Place p)
        {
            TransportLine[] all = TransportManager.instance.m_lines.m_buffer;
            ushort line = p.Id.TransportLine, stop = p.Stop;
            if (!BuildingChecks.IsLine(ref all[line]) || !RoadChecks.IsThere(ref _nodes[stop]) || _nodes[stop].m_buildIndex != p.Built || !BuildingChecks.IsLost(stop)) return Nothing(p);
            // The stops are counted again, because others can have gone before this one.
            int stops = all[line].CountStops(line), index = -1;
            for (int k = 0; k < stops; k++) if (all[line].GetStop(k) == stop) { index = k; break; }
            if (index < 0) return Nothing(p);
            bool fixedPlatform = (_nodes[stop].m_flags & NetNode.Flags.Fixed) != 0, closed = IsClosed(ref all[line]);
            ushort number = all[line].m_lineNumber, info = all[line].m_infoIndex;
            Vector3 at;
            if (!all[line].RemoveStop(line, index, out at)) return Nothing(p);
            return Done(p, delegate
            {
                // The player can have made another line since, with the same number in the game's list.
                if (!BuildingChecks.IsLine(ref all[line]) || all[line].m_lineNumber != number || all[line].m_infoIndex != info) return Nothing(p);
                if (!all[line].AddStop(line, index, at, fixedPlatform)) return Nothing(p);
                // The game puts the first stop of a closed line back as the last one. It is the same round, but it would begin somewhere else.
                if (index == 0 && IsClosed(ref all[line])) all[line].m_stops = TransportLine.GetPrevStop(all[line].m_stops);
                // It opens a line when only one stop is left.
                if (closed && !IsClosed(ref all[line]) && all[line].CountStops(line) == 2) all[line].AddStop(line, -1, _nodes[all[line].m_stops].m_position, false);
                Outcome o = Done(p, null);
                ushort now = all[line].GetStop(index);
                o.Stop = now;
                o.Built = _nodes[now].m_buildIndex;
                return o;
            });
        }

        private static bool IsClosed(ref TransportLine l) { return (l.m_flags & TransportLine.Flags.Complete) != 0; }

        // People and cars

        private static Outcome RemoveStuck(Place p)
        {
            if (p.Id.Vehicle != 0)
            {
                Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
                ushort v = p.Id.Vehicle;
                if ((cars[v].m_flags & Vehicle.Flags.Created) == 0 || Watch.Who(ref cars[v]) != p.Built) return Nothing(p);
                VehicleManager.instance.ReleaseVehicle(v);
                return Done(p, null);
            }
            CitizenInstance[] people = CitizenManager.instance.m_instances.m_buffer;
            ushort c = p.Id.CitizenInstance;
            if (c == 0 || (people[c].m_flags & CitizenInstance.Flags.Created) == 0 || people[c].m_citizen != p.Built) return Nothing(p);
            CitizenManager.instance.ReleaseCitizenInstance(c);
            return Done(p, null);
        }

        // One thing the player looks at

        /// <summary>Why it can't be taken out of the city from here, or null when it can.</summary>
        public static string WhyNot(InstanceID id)
        {
            if (!Facts.IsThere(id)) return Text.Gone;
            NetNode[] nodes = NetManager.instance.m_nodes.m_buffer;
            switch (id.Type)
            {
                case InstanceType.Vehicle: case InstanceType.ParkedVehicle: case InstanceType.CitizenInstance: return null;
                case InstanceType.NetSegment:
                    if (nodes[NetManager.instance.m_segments.m_buffer[id.NetSegment].m_startNode].m_transportLine != 0) return Text.LineHelp;
                    return NetSegment.FindOwnerBuilding(id.NetSegment, 363f) != 0 ? Text.PartOfHelp : null;
                case InstanceType.NetNode:
                    if (nodes[id.NetNode].m_transportLine != 0) return Text.LineHelp;
                    if (NetNode.FindOwnerBuilding(id.NetNode, 363f) != 0) return Text.PartOfHelp;
                    return new RoadChecks(null).IsLoose(id.NetNode) ? null : Text.NodeHasRoadsHelp;
                case InstanceType.NetLane: return Text.LaneHelp;
                case InstanceType.TransportLine: return Text.LineHelp;
                default: return Text.BulldozeHelp;
            }
        }

        /// <summary>The number together with what tells it from the next one with the same number.</summary>
        public static Place PlaceOf(InstanceID id) { return new Place { Id = id, Built = Facts.Built(id) }; }

        /// <summary>Takes one thing out of the city for good, if it is still the same one.</summary>
        public static List<Outcome> Delete(Place p)
        {
            Outcome o = Nothing(p);
            if (!Findings.IsGone(p) && WhyNot(p.Id) == null)
            {
                if (p.Id.NetSegment != 0) NetManager.instance.ReleaseSegment(p.Id.NetSegment, false);
                else if (p.Id.NetNode != 0) NetManager.instance.ReleaseNode(p.Id.NetNode);
                else if (p.Id.Vehicle != 0) VehicleManager.instance.ReleaseVehicle(p.Id.Vehicle);
                else if (p.Id.ParkedVehicle != 0) VehicleManager.instance.ReleaseParkedVehicle(p.Id.ParkedVehicle);
                else if (p.Id.CitizenInstance != 0) CitizenManager.instance.ReleaseCitizenInstance(p.Id.CitizenInstance);
                o = Done(p, null);
            }
            return new List<Outcome>(new Outcome[] { o });
        }

        /// <summary>True for what the game can work out again.</summary>
        public static bool CanRefresh(InstanceID id) { return id.NetNode != 0 || id.NetSegment != 0 || id.NetLane != 0 || id.Building != 0; }

        /// <summary>Lets the game work out one thing again, and draw it again. Nothing is changed that the player has built.</summary>
        public static void Refresh(InstanceID id)
        {
            if (!Facts.IsThere(id)) return;
            NetManager net = NetManager.instance;
            ushort road = id.NetLane != 0 ? net.m_lanes.m_buffer[id.NetLane].m_segment : id.NetSegment;
            if (road != 0)
            {
                net.UpdateSegment(road);
                net.UpdateSegmentRenderer(road, true);
            }
            else if (id.NetNode != 0)
            {
                net.UpdateNode(id.NetNode);
                net.UpdateNodeRenderer(id.NetNode, true);
            }
            else if (id.Building != 0) BuildingManager.instance.UpdateBuildingRenderer(id.Building, true);
        }

        /// <summary>Lets the game draw all roads, tracks and paths again. It does the same when a city opens.</summary>
        public static void RedrawAll()
        {
            NetManager net = NetManager.instance;
            NetNode[] nodes = net.m_nodes.m_buffer;
            NetSegment[] segments = net.m_segments.m_buffer;
            for (int i = 1; i < nodes.Length; i++) if (RoadChecks.IsThere(ref nodes[i]) && (object)nodes[i].Info != null) net.UpdateNodeRenderer((ushort)i, true);
            for (int i = 1; i < segments.Length; i++) if (RoadChecks.IsThere(ref segments[i]) && (object)segments[i].Info != null) net.UpdateSegmentRenderer((ushort)i, true);
        }

        /// <summary>Does it with several, up to the first error. The game itself has failed then, and going on could make it worse.</summary>
        /// <param name="back">True puts them back instead.</param>
        public static List<Outcome> All(Kind kind, List<Place> places, bool back)
        {
            Fixes fixes = new Fixes();
            List<Outcome> all = new List<Outcome>();
            for (int i = 0; i < places.Count; i++)
            {
                // The last one that was removed goes back first.
                Place p = places[back ? places.Count - 1 - i : i];
                try { all.Add(!back ? fixes.Fix(kind, p) : p.Back != null ? p.Back() : Nothing(p)); }
                catch (Exception e)
                {
                    Debug.LogError("[CS1_CityCheck] Putting right stopped at " + kind + " " + p.Id.Index + ". " + e);
                    all.Add(Nothing(p));
                    break;
                }
            }
            return all;
        }
    }
}
