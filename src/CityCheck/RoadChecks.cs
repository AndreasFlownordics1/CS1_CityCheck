using System.Collections;
using System.Collections.Generic;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// The checks of roads, paths, tracks, pipes and power lines. They run in the simulation, change nothing, and give up their turn often,
    /// so the city goes on while they work.
    /// </summary>
    public class RoadChecks
    {
        /// <summary>A piece of road below this length, in metres, makes cars stop or turn around.</summary>
        public const float Shortest = 0.1f;
        /// <summary>The most air there can be between two road surfaces that look joined, in metres.</summary>
        public const float Gap = 3f;
        /// <summary>The map ends 8640 m from its middle. The roads out of it end a little later.</summary>
        private const float Edge = 10000f;
        private const int Slice = 1024, Cells = 270;
        private const int Forward = 1, Backward = 2, Known = 4;
        private const NetNode.Flags NodeThere = NetNode.Flags.Created | NetNode.Flags.Deleted;
        private const NetSegment.Flags SegmentThere = NetSegment.Flags.Created | NetSegment.Flags.Deleted;

        private readonly Report _report;
        private readonly NetManager _net = NetManager.instance;
        private readonly NetNode[] _nodes;
        private readonly NetSegment[] _segments;
        private readonly byte[] _ways = new byte[65536];

        public RoadChecks(Report report)
        {
            _report = report;
            _nodes = _net.m_nodes.m_buffer;
            _segments = _net.m_segments.m_buffer;
        }

        public static bool IsThere(ref NetNode n) { return (n.m_flags & NodeThere) == NetNode.Flags.Created; }

        public static bool IsThere(ref NetSegment s) { return (s.m_flags & SegmentThere) == NetSegment.Flags.Created; }

        // What holds the network together

        /// <summary>Nodes, segments and lanes point to each other. Here a pointer leads to something that is gone, or that belongs to something else.</summary>
        public IEnumerator Broken()
        {
            for (int i = 1; i < _segments.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (!IsThere(ref _segments[i])) continue;
                string wrong = Wrong(i);
                if (wrong != null) _report.Add(Kind.Broken, Piece((ushort)i, wrong));
            }
            for (int i = 1; i < _nodes.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (!IsThere(ref _nodes[i])) continue;
                string wrong = WrongNode(i);
                if (wrong != null) _report.Add(Kind.Broken, Node((ushort)i, wrong));
            }
        }

        /// <summary>What is wrong with this piece of road, or null.</summary>
        public string Wrong(int i)
        {
            if ((object)_segments[i].Info == null) return Text.BrokenAsset;
            ushort a = _segments[i].m_startNode, b = _segments[i].m_endNode;
            if (a == b) return Text.BrokenLoop;
            if (!IsNode(a) || !IsNode(b) || !Knows(a, i) || !Knows(b, i)) return Text.BrokenEnds;
            return OwnsLanes(i) ? null : Text.BrokenLanes;
        }

        /// <summary>True when all its lanes are its own, and the last one is the end.</summary>
        public bool OwnsLanes(int i)
        {
            NetLane[] lanes = _net.m_lanes.m_buffer;
            int guard = 0;
            for (uint lane = _segments[i].m_lanes; lane != 0; lane = lanes[lane].m_nextLane)
                if (lane >= lanes.Length || lanes[lane].m_segment != i || ++guard > 1000) return false;
            return true;
        }

        /// <summary>A damaged city can hold any number, also one that is too large.</summary>
        private bool IsNode(ushort i) { return i != 0 && i < _nodes.Length && IsThere(ref _nodes[i]); }

        private bool Knows(ushort node, int segment)
        {
            for (int k = 0; k < 8; k++) if (_nodes[node].GetSegment(k) == segment) return true;
            return false;
        }

        /// <summary>What is wrong with this node, or null.</summary>
        public string WrongNode(int i)
        {
            if ((object)_nodes[i].Info == null) return Text.BrokenAsset;
            if (!OnMap(_nodes[i].m_position)) return Text.BrokenPlace;
            for (int k = 0; k < 8; k++)
            {
                ushort s = _nodes[i].GetSegment(k);
                if (s != 0 && (s >= _segments.Length || !IsThere(ref _segments[s]) || (_segments[s].m_startNode != i && _segments[s].m_endNode != i))) return Text.BrokenRoad;
            }
            return null;
        }

        /// <summary>False too for the numbers that are no numbers. All comparisons with them fail.</summary>
        public static bool OnMap(Vector3 p) { return Mathf.Abs(p.x) < Edge && Mathf.Abs(p.z) < Edge && Mathf.Abs(p.y) < Edge; }

        // What is left over

        /// <summary>Nodes without any road, path or pipe. They are left behind when something else goes wrong.</summary>
        public IEnumerator Loose()
        {
            bool[] owned = new bool[_nodes.Length];
            Building[] buildings = BuildingManager.instance.m_buildings.m_buffer;
            for (int i = 1; i < buildings.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (buildings[i].m_flags == Building.Flags.None) continue;
                // Some assets have a single node on purpose. It stays with its building.
                ushort n = buildings[i].m_netNode;
                for (int guard = 0; n != 0 && n < owned.Length && !owned[n] && guard < owned.Length; guard++) { owned[n] = true; n = _nodes[n].m_nextBuildingNode; }
            }
            yield return null;
            for (int i = 1; i < _nodes.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (IsLoose(i) && !owned[i]) _report.Add(Kind.Loose, Node((ushort)i, null));
            }
        }

        /// <summary>True for a node that stands alone and that nobody has asked to stay.</summary>
        public bool IsLoose(int i)
        {
            const NetNode.Flags meant = NetNode.Flags.Untouchable | NetNode.Flags.Temporary | NetNode.Flags.Outside;
            return IsThere(ref _nodes[i]) && (_nodes[i].m_flags & meant) == 0 && _nodes[i].m_transportLine == 0 && Segments(i) == 0;
        }

        private int Segments(int node)
        {
            int n = 0;
            for (int k = 0; k < 8; k++) if (_nodes[node].GetSegment(k) != 0) n++;
            return n;
        }

        /// <summary>Pieces so short that nobody can drive or walk on them.</summary>
        public IEnumerator Short()
        {
            for (int i = 1; i < _segments.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                if (IsShort(i)) _report.Add(Kind.Short, Piece((ushort)i, string.Format(Text.ShortBy, Text.Number(_segments[i].m_averageLength, 2))));
            }
        }

        public bool IsShort(int i)
        {
            if (!IsThere(ref _segments[i]) || (_segments[i].m_flags & NetSegment.Flags.Untouchable) != 0 || _segments[i].m_lanes == 0) return false;
            NetInfo info = _segments[i].Info;
            if ((object)info == null || info.m_lanes == null || info.m_lanes.Length == 0 || !IsBuilt(info)) return false;
            // Written this way round it is also true for a length that is no number.
            return !(_segments[i].m_averageLength >= Shortest);
        }

        /// <summary>What the player builds, and not the hidden lines of buses, ships and planes.</summary>
        private static bool IsBuilt(NetInfo info)
        {
            NetAI ai = info.m_netAI;
            return ai is RoadBaseAI || ai is TrainTrackBaseAI || ai is MetroTrackBaseAI || ai is PedestrianPathAI || ai is PedestrianWayAI || ai is PedestrianBridgeAI || ai is PedestrianTunnelAI;
        }

        /// <summary>Two pieces of road in exactly the same place.</summary>
        public IEnumerator Double()
        {
            for (int n = 1; n < _nodes.Length; n++)
            {
                if (n % Slice == 0) yield return null;
                if (!IsThere(ref _nodes[n])) continue;
                for (int i = 0; i < 8; i++)
                    for (int k = i + 1; k < 8; k++)
                    {
                        ushort a = _nodes[n].GetSegment(i), b = _nodes[n].GetSegment(k);
                        // Both ends see the pair. The one with the lowest number tells about it.
                        if (a == 0 || b == 0 || a == b || !IsSame(n, a, b) || _segments[a].GetOtherNode((ushort)n) < n) continue;
                        ushort extra = _segments[a].m_buildIndex > _segments[b].m_buildIndex ? a : b;
                        _report.Add(Kind.Double, Piece(extra, string.Format(Text.DoubleOf, extra == a ? b : a)));
                    }
            }
        }

        /// <summary>True when both pieces join the same two nodes in the same curve, and are for the same kind of traffic.</summary>
        public bool IsSame(int node, ushort a, ushort b)
        {
            if (!IsThere(ref _segments[a]) || !IsThere(ref _segments[b])) return false;
            const NetSegment.Flags meant = NetSegment.Flags.Untouchable;
            if (((_segments[a].m_flags | _segments[b].m_flags) & meant) != 0) return false;
            ushort n = (ushort)node, other = _segments[a].GetOtherNode(n);
            if (other == 0 || other == n || _segments[b].GetOtherNode(n) != other) return false;
            NetInfo one = _segments[a].Info, two = _segments[b].Info;
            if ((object)one == null || (object)two == null || !IsBuilt(one) || !IsBuilt(two) || one.m_netAI.GetType() != two.m_netAI.GetType()) return false;
            return Along(_segments[a].GetDirection(n), _segments[b].GetDirection(n)) && Along(_segments[a].GetDirection(other), _segments[b].GetDirection(other));
        }

        /// <summary>Less than one degree apart.</summary>
        private static bool Along(Vector3 a, Vector3 b) { return Vector3.Dot(a.normalized, b.normalized) > 0.99985f; }

        // Where cars can go

        /// <summary>The ways cars can drive on a kind of road, seen from its start. 0 for what is no road for cars.</summary>
        private int Ways(NetInfo info, int index)
        {
            if (_ways[index] != 0) return _ways[index] & ~Known;
            int ways = 0;
            if (info.m_netAI is RoadBaseAI && info.m_lanes != null)
                foreach (NetInfo.Lane l in info.m_lanes)
                {
                    if ((l.m_laneType & (NetInfo.LaneType.Vehicle | NetInfo.LaneType.TransportVehicle)) == 0 || (l.m_vehicleType & VehicleInfo.VehicleType.Car) == 0) continue;
                    if ((l.vehicleCategory & VehicleInfo.VehicleCategory.RoadTransport) == 0) continue;
                    if ((l.m_finalDirection & NetInfo.Direction.Forward) != 0) ways |= Forward;
                    if ((l.m_finalDirection & NetInfo.Direction.Backward) != 0) ways |= Backward;
                }
            _ways[index] = (byte)(ways | Known);
            return ways;
        }

        /// <summary>The ways cars can drive on this piece, from its start node to its end node and back. 0 for none.</summary>
        private int Ways(int segment)
        {
            if (!IsThere(ref _segments[segment]) || (_segments[segment].m_flags & NetSegment.Flags.Collapsed) != 0) return 0;
            NetInfo info = _segments[segment].Info;
            if ((object)info == null) return 0;
            int ways = Ways(info, _segments[segment].m_infoIndex);
            if ((_segments[segment].m_flags & NetSegment.Flags.Invert) != 0) ways = (ways & Forward) << 1 | (ways & Backward) >> 1;
            return ways;
        }

        /// <summary>
        /// Buildings on roads that no car from outside the map can get to, or that no car can get away from. Turns are not looked at, so what is
        /// found here is true for every car.
        /// </summary>
        public IEnumerator CutOff()
        {
            int[] built = new int[_segments.Length];
            Building[] buildings = BuildingManager.instance.m_buildings.m_buffer;
            for (int i = 1; i < buildings.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                ushort road = buildings[i].m_accessSegment;
                if ((buildings[i].m_flags & (Building.Flags.Created | Building.Flags.Deleted)) == Building.Flags.Created && buildings[i].m_parentBuilding == 0 && road < built.Length) built[road]++;
            }
            yield return null;

            Reach reach = new Reach(_nodes.Length, 2 * _net.m_segmentCount + 16);
            List<int> home = new List<int>();
            byte[] ways = new byte[_segments.Length];
            for (int i = 1; i < _segments.Length; i++)
            {
                if (i % Slice == 0) yield return null;
                int w = Ways(i);
                ushort a = _segments[i].m_startNode, b = _segments[i].m_endNode;
                if (w == 0 || a >= _nodes.Length || b >= _nodes.Length) continue;
                ways[i] = (byte)w;
                if ((w & Forward) != 0) reach.Link(a, b);
                if ((w & Backward) != 0) reach.Link(b, a);
                if ((_nodes[a].m_flags & NetNode.Flags.Outside) != 0) home.Add(a);
                if ((_nodes[b].m_flags & NetNode.Flags.Outside) != 0) home.Add(b);
            }
            yield return null;
            // A city without a road out of the map has a middle of its own.
            if (home.Count == 0) { home = reach.Largest(); yield return null; }
            reach.Solve(home);
            yield return null;

            // 1 is a road with a way in but none out, 2 one with a way out but none in, and 3 one with neither.
            byte[] bad = new byte[_segments.Length];
            for (int i = 1; i < _segments.Length; i++)
            {
                if (ways[i] == 0) continue;
                ushort a = _segments[i].m_startNode, b = _segments[i].m_endNode;
                bool f = (ways[i] & Forward) != 0, r = (ways[i] & Backward) != 0;
                bool enter = f && reach.In[a] || r && reach.In[b], leave = f && reach.Out[b] || r && reach.Out[a];
                bad[i] = (byte)((enter ? 0 : 2) | (leave ? 0 : 1));
            }
            yield return null;

            Groups areas = new Groups(_segments.Length);
            for (int n = 1; n < _nodes.Length; n++)
            {
                if (n % Slice == 0) yield return null;
                if (!IsThere(ref _nodes[n])) continue;
                for (int i = 0; i < 8; i++)
                    for (int k = i + 1; k < 8; k++)
                    {
                        ushort a = _nodes[n].GetSegment(i), b = _nodes[n].GetSegment(k);
                        if (a != 0 && b != 0 && bad[a] != 0 && bad[a] == bad[b]) areas.Join(a, b);
                    }
            }
            yield return null;

            Dictionary<int, List<int>> all = new Dictionary<int, List<int>>();
            for (int i = 1; i < _segments.Length; i++)
            {
                if (bad[i] == 0) continue;
                List<int> area;
                int of = areas.Of(i);
                if (!all.TryGetValue(of, out area)) all[of] = area = new List<int>();
                area.Add(i);
            }
            List<Place> found = new List<Place>();
            foreach (List<int> area in all.Values)
            {
                int most = area[0], sum = 0;
                foreach (int i in area) { sum += built[i]; if (built[i] > built[most]) most = i; }
                if (sum == 0) continue;
                string how = bad[most] == 1 ? Text.NoWayOut : bad[most] == 2 ? Text.NoWayIn : Text.NoWayAtAll;
                Place p = Piece((ushort)most, string.Format(how, Text.Many(sum, Text.OneBuilding, Text.ManyBuildings)));
                p.Count = sum;
                p.Roads = area.ConvertAll<ushort>(delegate(int i) { return (ushort)i; }).ToArray();
                found.Add(p);
            }
            found.Sort(delegate(Place x, Place y) { return y.Count.CompareTo(x.Count); });
            foreach (Place p in found) _report.Add(Kind.CutOff, p);
        }

        /// <summary>Roads that end right in front of another road, and look joined to it without being so.</summary>
        public IEnumerator Apart()
        {
            Dictionary<int, bool> told = new Dictionary<int, bool>();
            const NetNode.Flags meant = NetNode.Flags.Untouchable | NetNode.Flags.Temporary | NetNode.Flags.Outside;
            for (int n = 1; n < _nodes.Length; n++)
            {
                if (n % (Slice / 4) == 0) yield return null;
                if (!IsThere(ref _nodes[n]) || (_nodes[n].m_flags & meant) != 0 || Segments(n) != 1) continue;
                ushort own = Only(n);
                if (Ways(own) == 0) continue;
                float gap;
                ushort other = Nearest(n, own, out gap);
                if (other == 0) continue;
                // Two roads can end in front of each other. That is one mistake and not two.
                ushort end = EndNear(other, _nodes[n].m_position);
                if (end != 0 && told.ContainsKey(end)) continue;
                told[n] = true;
                Place p = Node((ushort)n, string.Format(Text.ApartBy, other));
                p.Size = 2f * _segments[own].Info.m_halfWidth + 12f;
                p.Roads = new ushort[] { own, other };
                _report.Add(Kind.Apart, p);
            }
        }

        private ushort Only(int node)
        {
            for (int k = 0; k < 8; k++) { ushort s = _nodes[node].GetSegment(k); if (s != 0) return s; }
            return 0;
        }

        /// <summary>The end of a road that is right here, or 0.</summary>
        private ushort EndNear(ushort segment, Vector3 at)
        {
            Vector3 p = _segments[segment].GetClosestPosition(at);
            foreach (ushort e in new ushort[] { _segments[segment].m_startNode, _segments[segment].m_endNode })
                if (Segments(e) == 1 && VectorUtils.LengthSqrXZ(_nodes[e].m_position - p) < 4f) return e;
            return 0;
        }

        /// <summary>The road that this one ends in front of, or 0.</summary>
        private ushort Nearest(int node, ushort own, out float gap)
        {
            Vector3 at = _nodes[node].m_position, ahead = -_segments[own].GetDirection((ushort)node);
            NetInfo info = _segments[own].Info;
            ushort best = 0;
            gap = Gap;
            float far = info.m_halfWidth + Gap + 32f;
            int left = Cell(at.x - far - 64f), right = Cell(at.x + far + 64f), low = Cell(at.z - far - 64f), high = Cell(at.z + far + 64f);
            for (int z = low; z <= high; z++)
                for (int x = left; x <= right; x++)
                {
                    ushort s = _net.m_segmentGrid[z * Cells + x];
                    for (int guard = 0; s != 0 && guard < _segments.Length; guard++, s = _segments[s].m_nextGridSegment)
                    {
                        if (s == own || _segments[s].m_bounds.SqrDistance(at) > far * far || Ways(s) == 0) continue;
                        if ((_segments[s].m_flags & NetSegment.Flags.Untouchable) != 0 || _segments[s].GetSharedNode(own) != 0) continue;
                        NetInfo other = _segments[s].Info;
                        if (other.m_netAI.IsUnderground() != info.m_netAI.IsUnderground()) continue;
                        Vector3 to = _segments[s].GetClosestPosition(at) - at;
                        if (Mathf.Abs(to.y) > Gap) continue;
                        to.y = 0f;
                        float d = to.magnitude;
                        // A road that only runs past the end of another one is meant to.
                        if (d > 1f && Vector3.Dot(to / d, ahead) < 0.5f) continue;
                        float air = d - info.m_halfWidth - other.m_halfWidth;
                        if (air < gap) { gap = air; best = s; }
                    }
                }
            return best;
        }

        private static int Cell(float metres) { return Mathf.Clamp((int)(metres / 64f + Cells / 2f), 0, Cells - 1); }

        // Places

        public Place Node(ushort i, string detail)
        {
            Place p = new Place { Built = _nodes[i].m_buildIndex, Detail = detail, At = OnMap(_nodes[i].m_position) ? _nodes[i].m_position : Vector3.zero };
            p.Id.NetNode = i;
            return p;
        }

        public Place Piece(ushort i, string detail)
        {
            Vector3 middle = _segments[i].m_middlePosition;
            if (!OnMap(middle)) middle = Vector3.zero;
            Place p = new Place { Built = Facts.Built(ref _segments[i]), Detail = detail, At = middle };
            p.Id.NetSegment = i;
            NetInfo info = _segments[i].Info;
            if ((object)info != null) p.Size = Mathf.Max(p.Size, 2f * info.m_halfWidth + 8f);
            return p;
        }
    }
}
