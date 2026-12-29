using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>One line about something in the city.</summary>
    public class Fact
    {
        public string Label, Value;
        /// <summary>What a click goes to. Empty for a line that is only to be read.</summary>
        public InstanceID Link;
    }

    /// <summary>
    /// All there is to tell about a road, a node, a building and so on. It is read in the interface thread, like the game's own windows do, and
    /// changes nothing.
    /// </summary>
    public class Facts
    {
        private readonly List<Fact> _all = new List<Fact>();

        /// <summary>Null when it is not in the city, or no longer.</summary>
        public static List<Fact> About(InstanceID id)
        {
            if (!IsThere(id)) return null;
            Facts f = new Facts();
            switch (id.Type)
            {
                case InstanceType.NetNode: f.Node(id.NetNode); break;
                case InstanceType.NetSegment: f.Road(id.NetSegment); break;
                case InstanceType.NetLane: f.Lane(id.NetLane); break;
                case InstanceType.Building: f.House(id.Building); break;
                case InstanceType.TransportLine: f.Line(id.TransportLine); break;
                case InstanceType.Vehicle: f.Car(id.Vehicle); break;
                case InstanceType.ParkedVehicle: f.Parked(id.ParkedVehicle); break;
                case InstanceType.CitizenInstance: f.Person(id.CitizenInstance); break;
                case InstanceType.Prop: f.Prop(id.Prop); break;
                case InstanceType.Tree: f.Tree(id.Tree); break;
            }
            return f._all;
        }

        public static bool IsThere(InstanceID id)
        {
            switch (id.Type)
            {
                case InstanceType.NetNode: return id.NetNode < NetManager.MAX_NODE_COUNT && RoadChecks.IsThere(ref NetManager.instance.m_nodes.m_buffer[id.NetNode]);
                case InstanceType.NetSegment: return id.NetSegment < NetManager.MAX_SEGMENT_COUNT && RoadChecks.IsThere(ref NetManager.instance.m_segments.m_buffer[id.NetSegment]);
                case InstanceType.NetLane:
                    if (id.NetLane >= NetManager.MAX_LANE_COUNT) return false;
                    ushort s = NetManager.instance.m_lanes.m_buffer[id.NetLane].m_segment;
                    return NetManager.instance.m_lanes.m_buffer[id.NetLane].m_flags != 0 && s != 0 && s < NetManager.MAX_SEGMENT_COUNT && RoadChecks.IsThere(ref NetManager.instance.m_segments.m_buffer[s]);
                case InstanceType.Building: return id.Building < BuildingManager.MAX_BUILDING_COUNT && BuildingChecks.IsThere(ref BuildingManager.instance.m_buildings.m_buffer[id.Building]);
                case InstanceType.TransportLine: return (TransportManager.instance.m_lines.m_buffer[id.TransportLine].m_flags & TransportLine.Flags.Created) != 0;
                case InstanceType.Vehicle: return (VehicleManager.instance.m_vehicles.m_buffer[id.Vehicle].m_flags & Vehicle.Flags.Created) != 0;
                case InstanceType.ParkedVehicle: return VehicleManager.instance.m_parkedVehicles.m_buffer[id.ParkedVehicle].m_flags != 0;
                case InstanceType.CitizenInstance: return (CitizenManager.instance.m_instances.m_buffer[id.CitizenInstance].m_flags & CitizenInstance.Flags.Created) != 0;
                case InstanceType.Prop: return PropManager.instance.m_props.m_buffer[id.Prop].m_flags != 0;
                case InstanceType.Tree: return TreeManager.instance.m_trees.m_buffer[id.Tree].m_flags != 0;
                default: return false;
            }
        }

        /// <summary>The game uses its numbers again. Together with the number, this tells one thing from the next.</summary>
        public static uint Built(InstanceID id)
        {
            switch (id.Type)
            {
                case InstanceType.NetNode: return NetManager.instance.m_nodes.m_buffer[id.NetNode].m_buildIndex;
                case InstanceType.NetSegment: return Built(ref NetManager.instance.m_segments.m_buffer[id.NetSegment]);
                case InstanceType.Building: return BuildingManager.instance.m_buildings.m_buffer[id.Building].m_buildIndex;
                case InstanceType.Vehicle: return Watch.Who(ref VehicleManager.instance.m_vehicles.m_buffer[id.Vehicle]);
                case InstanceType.ParkedVehicle: return VehicleManager.instance.m_parkedVehicles.m_buffer[id.ParkedVehicle].m_ownerCitizen;
                case InstanceType.CitizenInstance: return CitizenManager.instance.m_instances.m_buffer[id.CitizenInstance].m_citizen;
                default: return 0;
            }
        }

        /// <summary>
        /// For a road it is the number of its first lane. The number it was built with cannot be used, because TM:PE counts it up when the player
        /// changes arrows, lanes or rules. Only a damaged road has no lanes.
        /// </summary>
        public static uint Built(ref NetSegment s) { return s.m_lanes != 0 ? s.m_lanes : s.m_buildIndex; }

        /// <summary>Where it is, and how wide a ring around it should be.</summary>
        public static bool Where(InstanceID id, out Vector3 at, out float size)
        {
            at = Vector3.zero;
            size = 16f;
            if (!IsThere(id)) return false;
            NetManager net = NetManager.instance;
            switch (id.Type)
            {
                case InstanceType.NetNode: at = net.m_nodes.m_buffer[id.NetNode].m_position; break;
                case InstanceType.NetSegment: at = net.m_segments.m_buffer[id.NetSegment].m_middlePosition; size = Wide(id.NetSegment); break;
                case InstanceType.NetLane: at = net.m_lanes.m_buffer[id.NetLane].CalculatePosition(0.5f); size = 8f; break;
                case InstanceType.Building:
                    Building b = BuildingManager.instance.m_buildings.m_buffer[id.Building];
                    at = b.m_position;
                    size = Mathf.Max(20f, 8f * Mathf.Max((int)b.m_width, (int)b.m_length) + 12f);
                    break;
                case InstanceType.TransportLine:
                    ushort stop = TransportManager.instance.m_lines.m_buffer[id.TransportLine].m_stops;
                    if (stop == 0) return false;
                    at = net.m_nodes.m_buffer[stop].m_position;
                    break;
                case InstanceType.Vehicle: at = VehicleManager.instance.m_vehicles.m_buffer[id.Vehicle].GetLastFramePosition(); size = 12f; break;
                case InstanceType.ParkedVehicle: at = VehicleManager.instance.m_parkedVehicles.m_buffer[id.ParkedVehicle].m_position; size = 10f; break;
                case InstanceType.CitizenInstance: at = Spot(id.CitizenInstance); size = Ride(id.CitizenInstance) != 0 ? 12f : 6f; break;
                case InstanceType.Prop: at = PropManager.instance.m_props.m_buffer[id.Prop].Position; size = 8f; break;
                case InstanceType.Tree: at = TreeManager.instance.m_trees.m_buffer[id.Tree].Position; size = 10f; break;
                default: return false;
            }
            return RoadChecks.OnMap(at);
        }

        private static float Wide(ushort segment)
        {
            NetInfo info = NetManager.instance.m_segments.m_buffer[segment].Info;
            return (object)info == null ? 16f : Mathf.Max(16f, 2f * info.m_halfWidth + 8f);
        }

        /// <summary>The car or bus that somebody sits in. 0 for those who are outside.</summary>
        private static ushort Ride(ushort person)
        {
            CitizenInstance c = CitizenManager.instance.m_instances.m_buffer[person];
            return (c.m_flags & CitizenInstance.Flags.Character) != 0 || c.m_citizen == 0 ? (ushort)0 : CitizenManager.instance.m_citizens.m_buffer[c.m_citizen].m_vehicle;
        }

        /// <summary>Of somebody who rides, the game only remembers where they got in. They are where the car is.</summary>
        private static Vector3 Spot(ushort person)
        {
            ushort ride = Ride(person);
            return ride != 0 ? VehicleManager.instance.m_vehicles.m_buffer[ride].GetLastFramePosition() : CitizenManager.instance.m_instances.m_buffer[person].GetLastFramePosition();
        }

        // Lines

        private void Say(string label, string value) { _all.Add(new Fact { Label = label, Value = value }); }

        private void Go(string label, InstanceID to)
        {
            if (to.IsEmpty) return;
            string name = Names.Of(to);
            if (to.Citizen != 0)
            {
                // The game says who owns a car by their number as a citizen. Only while they are on their way somewhere is there more to tell.
                ushort outside = CitizenManager.instance.m_citizens.m_buffer[to.Citizen].m_instance;
                to = new InstanceID();
                if (outside != 0) to.CitizenInstance = outside;
            }
            _all.Add(new Fact { Label = label, Value = name, Link = to });
        }

        private static InstanceID ToNode(ushort i) { InstanceID id = new InstanceID(); if (i != 0) id.NetNode = i; return id; }
        private static InstanceID ToRoad(ushort i) { InstanceID id = new InstanceID(); if (i != 0) id.NetSegment = i; return id; }
        private static InstanceID ToHouse(ushort i) { InstanceID id = new InstanceID(); if (i != 0) id.Building = i; return id; }
        private static InstanceID ToLine(ushort i) { InstanceID id = new InstanceID(); if (i != 0) id.TransportLine = i; return id; }
        /// <summary>The wagons of a train belong to the first one.</summary>
        private static InstanceID ToCar(ushort i) { InstanceID id = new InstanceID(); if (i != 0) id.Vehicle = VehicleManager.instance.m_vehicles.m_buffer[i].GetFirstVehicle(i); return id; }

        private void At(Vector3 p) { Say(Text.FactPlace, string.Format(CultureInfo.InvariantCulture, Text.FactPlaceIs, p.x, p.z, p.y)); }

        /// <summary>The game's own words for the state of something. They are long, and the list breaks them over several lines.</summary>
        private void State(object flags)
        {
            string s = flags.ToString();
            if (s != "None" && s != "0") Say(Text.FactState, s);
        }

        private void Trouble(Notification.ProblemStruct p)
        {
            if (p.IsNone) return;
            string s = p.m_Problems1 == Notification.Problem1.None ? "" : p.m_Problems1.ToString();
            if (p.m_Problems2 != Notification.Problem2.None) s += (s.Length > 0 ? ", " : "") + p.m_Problems2;
            Say(Text.FactProblem, s);
        }

        // Roads

        private void Node(ushort i)
        {
            NetNode n = NetManager.instance.m_nodes.m_buffer[i];
            Say(Text.FactAsset, Names.Title(n.Info));
            for (int k = 0; k < 8; k++) if (n.GetSegment(k) != 0) Go(string.Format(Text.RoadNumber, n.GetSegment(k)), ToRoad(n.GetSegment(k)));
            if (n.m_lane != 0) Go(Text.FactJoined, ToRoad(NetManager.instance.m_lanes.m_buffer[n.m_lane].m_segment));
            Go(Text.FactLine, ToLine(n.m_transportLine));
            if ((n.m_flags & NetNode.Flags.Untouchable) != 0) Go(Text.FactPartOf, ToHouse(NetNode.FindOwnerBuilding(i, 363f)));
            At(n.m_position);
            Trouble(n.m_problems);
            State(n.m_flags);
        }

        private void Road(ushort i)
        {
            NetSegment s = NetManager.instance.m_segments.m_buffer[i];
            Say(Text.FactAsset, Names.Title(s.Info));
            Say(Text.FactLength, string.Format(Text.FactMetres, Text.Number(s.m_averageLength, 1)));
            if ((object)s.Info != null && s.Info.m_hasForwardVehicleLanes | s.Info.m_hasBackwardVehicleLanes) Say(Text.FactTraffic, string.Format(Text.FactPercent, s.m_trafficDensity));
            Go(Text.FactStart, ToNode(s.m_startNode));
            Go(Text.FactEnd, ToNode(s.m_endNode));
            if ((s.m_flags & NetSegment.Flags.Untouchable) != 0) Go(Text.FactPartOf, ToHouse(NetSegment.FindOwnerBuilding(i, 363f)));
            uint lane = s.m_lanes;
            for (int k = 0; lane != 0 && lane < NetManager.MAX_LANE_COUNT && k < 100; k++)
            {
                InstanceID id = new InstanceID();
                id.NetLane = lane;
                _all.Add(new Fact { Label = string.Format(Text.LaneNumber, k + 1), Value = About((object)s.Info != null && s.Info.m_lanes != null && k < s.Info.m_lanes.Length ? s.Info.m_lanes[k] : null, (s.m_flags & NetSegment.Flags.Invert) != 0), Link = id });
                lane = NetManager.instance.m_lanes.m_buffer[lane].m_nextLane;
            }
            At(s.m_middlePosition);
            Trouble(s.m_problems);
            State(s.m_flags);
        }

        /// <summary>Like "Car, forward, 50 km/h".</summary>
        private static string About(NetInfo.Lane l, bool turned)
        {
            if (l == null) return Text.UnknownAsset;
            if ((l.m_laneType & (NetInfo.LaneType.Pedestrian | NetInfo.LaneType.Parking)) != 0) return Words(l.m_laneType.ToString());
            string s = Words(l.m_vehicleType != VehicleInfo.VehicleType.None ? l.m_vehicleType.ToString() : l.m_laneType.ToString());
            bool on = (l.m_finalDirection & NetInfo.Direction.Forward) != 0, back = (l.m_finalDirection & NetInfo.Direction.Backward) != 0;
            if (turned) { bool was = on; on = back; back = was; }
            if (on || back) s += ", " + (on && back ? Text.LaneBoth : on ? Text.LaneForward : Text.LaneBack);
            // The game counts speed in steps of 50 km/h.
            if ((l.m_laneType & (NetInfo.LaneType.Vehicle | NetInfo.LaneType.TransportVehicle | NetInfo.LaneType.CargoVehicle)) != 0) s += ", " + string.Format(Text.LaneSpeed, Text.Number(l.m_speedLimit * 50f, 0));
            return s;
        }

        /// <summary>What can stop there. The game calls a bus a car.</summary>
        private static string Stops(VehicleInfo.VehicleType kinds)
        {
            string[] all = kinds.ToString().Split(new string[] { ", " }, StringSplitOptions.None);
            for (int i = 0; i < all.Length; i++) if (all[i] == "Car") all[i] = "Bus";
            return Words(string.Join(", ", all));
        }

        /// <summary>"TransportVehicle" as "Transport vehicle".</summary>
        public static string Words(string name)
        {
            string s = "";
            for (int i = 0; i < name.Length; i++)
            {
                bool first = i == 0 || name[i - 1] == ' ';
                if (char.IsUpper(name[i]) && !first && !char.IsUpper(name[i - 1])) s += " " + char.ToLowerInvariant(name[i]);
                else s += i > 0 && first ? char.ToLowerInvariant(name[i]) : name[i];
            }
            return s;
        }

        private void Lane(uint i)
        {
            NetLane l = NetManager.instance.m_lanes.m_buffer[i];
            NetSegment s = NetManager.instance.m_segments.m_buffer[l.m_segment];
            Go(Text.FactOnRoad, ToRoad(l.m_segment));
            int number = 0;
            uint lane = s.m_lanes;
            while (lane != 0 && lane != i && number < 100) { lane = NetManager.instance.m_lanes.m_buffer[lane].m_nextLane; number++; }
            NetInfo.Lane info = (object)s.Info != null && s.Info.m_lanes != null && lane == i && number < s.Info.m_lanes.Length ? s.Info.m_lanes[number] : null;
            if (info != null)
            {
                Say(Text.FactLane, string.Format(Text.LimitOf, number + 1, s.Info.m_lanes.Length));
                Say(Text.FactUse, About(info, (s.m_flags & NetSegment.Flags.Invert) != 0));
                Say(Text.FactWidth, string.Format(Text.FactMetres, Text.Number(info.m_width, 1)));
                if (info.m_stopType != VehicleInfo.VehicleType.None) Say(Text.FactStops, Stops(info.m_stopType));
            }
            Say(Text.FactLength, string.Format(Text.FactMetres, Text.Number(l.m_length, 1)));
            ushort node = l.m_nodes;
            for (int guard = 0; node != 0 && node < NetManager.MAX_NODE_COUNT && guard < 50; guard++)
            {
                Go(Text.FactJoined, ToNode(node));
                node = NetManager.instance.m_nodes.m_buffer[node].m_nextLaneNode;
            }
            State((NetLane.Flags)l.m_flags);
        }

        // Buildings and lines

        private void House(ushort i)
        {
            Building b = BuildingManager.instance.m_buildings.m_buffer[i];
            Say(Text.FactAsset, Names.Title(b.Info));
            if ((object)b.Info != null && (object)b.Info.m_class != null) Say(Text.FactUse, Words(b.Info.m_class.m_service.ToString()) + (b.Info.m_buildingAI is PrivateBuildingAI ? ", " + string.Format(Text.FactLevel, b.m_level + 1) : ""));
            Say(Text.FactSize, string.Format(Text.FactCells, b.m_width, b.m_length));
            Go(Text.FactRoad, ToRoad(b.m_accessSegment));
            Go(Text.FactPartOf, ToHouse(b.m_parentBuilding));
            ushort part = b.m_subBuilding;
            for (int guard = 0; part != 0 && guard < 50; guard++) { Go(Text.FactPart, ToHouse(part)); part = BuildingManager.instance.m_buildings.m_buffer[part].m_subBuilding; }
            At(b.m_position);
            Trouble(b.m_problems);
            State(b.m_flags);
        }

        private void Line(ushort i)
        {
            TransportLine l = TransportManager.instance.m_lines.m_buffer[i];
            if ((object)l.Info != null) Say(Text.FactUse, Words(l.Info.m_transportType.ToString()));
            int stops = l.CountStops(i);
            Say(Text.FactStops, Text.Large(stops));
            Say(Text.FactVehicles, Text.Large(l.CountVehicles(i)));
            if (stops > 0) Say(Text.FactLength, string.Format(Text.FactMetres, Text.Large(Mathf.RoundToInt(l.m_totalLength))));
            for (int k = 0; k < stops && k < 100; k++)
            {
                ushort stop = l.GetStop(k);
                if (stop != 0) _all.Add(new Fact { Label = string.Format(Text.StopNumber, k + 1), Value = string.Format(Text.NodeNumber, stop), Link = ToNode(stop) });
            }
            State(l.m_flags);
        }

        // What moves, and what only stands there

        private static string Way(bool waits, uint path)
        {
            if (path == 0) return Text.WayNone;
            byte f = PathManager.instance.m_pathUnits.m_buffer[path].m_pathFindFlags;
            return (f & PathUnit.FLAG_FAILED) != 0 ? Text.WayFailed : (f & PathUnit.FLAG_READY) != 0 && !waits ? Text.WayFound : Text.WayLooking;
        }

        private void Car(ushort i)
        {
            Vehicle v = VehicleManager.instance.m_vehicles.m_buffer[i];
            Say(Text.FactAsset, Names.Title(v.Info));
            if ((object)v.Info != null)
            {
                Go(Text.FactOwner, v.Info.m_vehicleAI.GetOwnerID(i, ref v));
                Go(Text.FactTarget, v.Info.m_vehicleAI.GetTargetID(i, ref v));
            }
            Go(Text.FactLine, ToLine(v.m_transportLine));
            Say(Text.FactWay, Way((v.m_flags & Vehicle.Flags.WaitingPath) != 0, v.m_path));
            // The game counts metres for each 16th of a step.
            Say(Text.FactSpeed, string.Format(Text.LaneSpeed, Text.Number(v.GetLastFrameVelocity().magnitude * 3.75f, 0)));
            At(v.GetLastFramePosition());
            State(v.m_flags);
        }

        private void Parked(ushort i)
        {
            VehicleParked v = VehicleManager.instance.m_parkedVehicles.m_buffer[i];
            Say(Text.FactAsset, Names.Title(v.Info));
            InstanceID owner = new InstanceID();
            if (v.m_ownerCitizen != 0) owner.Citizen = v.m_ownerCitizen;
            Go(Text.FactOwner, owner);
            At(v.m_position);
            State((VehicleParked.Flags)v.m_flags);
        }

        private void Person(ushort i)
        {
            CitizenInstance c = CitizenManager.instance.m_instances.m_buffer[i];
            Say(Text.FactAsset, Names.Title(c.Info));
            if (c.m_citizen != 0)
            {
                Citizen who = CitizenManager.instance.m_citizens.m_buffer[c.m_citizen];
                Go(Text.FactHome, ToHouse(who.m_homeBuilding));
                Go(Text.FactWork, ToHouse(who.m_workBuilding));
            }
            Go(Text.FactRide, ToCar(Ride(i)));
            Go(Text.FactFrom, ToHouse(c.m_sourceBuilding));
            if ((object)c.Info != null) Go(Text.FactTarget, c.Info.m_citizenAI.GetTargetID(i, ref c));
            Say(Text.FactWay, Way((c.m_flags & CitizenInstance.Flags.WaitingPath) != 0, c.m_path));
            At(Spot(i));
            State(c.m_flags);
        }

        private void Prop(ushort i)
        {
            PropInstance p = PropManager.instance.m_props.m_buffer[i];
            Say(Text.FactAsset, Names.Title(p.Info));
            At(p.Position);
            State((PropInstance.Flags)p.m_flags);
        }

        private void Tree(uint i)
        {
            TreeInstance t = TreeManager.instance.m_trees.m_buffer[i];
            Say(Text.FactAsset, Names.Title(t.Info));
            At(t.Position);
            State((TreeInstance.Flags)t.m_flags);
        }
    }
}
