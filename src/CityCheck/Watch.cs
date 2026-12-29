using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// Follows the city for some seconds, to see what cannot be seen at a glance: which nodes never come to rest, which trips find no way, and
    /// who looks for a way again and again. The simulation calls it right before its own work, and it only reads.
    /// </summary>
    public class Watch
    {
        /// <summary>A node that is rebuilt this many times, and in one of ten steps of the city, does not come to rest by itself.</summary>
        public const int LeastMarks = 12, OneOf = 10;
        /// <summary>A few trips fail in every healthy city. This many to or from the same building do not.</summary>
        public const int LeastTrips = 3;
        /// <summary>How many new ways somebody has to look for without getting anywhere.</summary>
        public const int LeastSearches = 3;
        private const float Still = 10f;
        private const int CarsEach = 1024, PeopleEach = 4096, MostTrips = 5000;

        private struct Trip
        {
            public ushort From, To;
            /// <summary>True for those who only pass through, from one edge of the map to another. The game sends them to make it look lively.</summary>
            public bool Through;
        }

        /// <summary>Somebody who looks for a way.</summary>
        private class Seeker { public Vector3 At; public int Searches; public uint Who; public bool Now; }

        private readonly ushort[] _marks = new ushort[NetManager.MAX_NODE_COUNT];
        private readonly Dictionary<int, Seeker> _cars = new Dictionary<int, Seeker>(), _people = new Dictionary<int, Seeker>();
        private readonly List<Trip> _trips = new List<Trip>();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly bool _traffic;

        public int Ticks, Frames;
        /// <summary>When the city took its first step, in seconds.</summary>
        public float Began;

        public Watch(bool traffic) { _traffic = traffic; }

        public float Seconds { get { return (float)_clock.Elapsed.TotalSeconds; } }

        /// <summary>Before each step of the game, also while it is paused. What the last step has marked for rebuilding is still marked.</summary>
        public void Tick()
        {
            Ticks++;
            NetManager net = NetManager.instance;
            if (!net.m_nodesUpdated) return;
            ulong[] all = net.m_updatedNodes;
            for (int i = 0; i < all.Length; i++)
            {
                ulong m = all[i];
                for (int n = i << 6; m != 0; n++, m >>= 1) if ((m & 1) != 0 && _marks[n] < ushort.MaxValue) _marks[n]++;
            }
        }

        /// <summary>Before each of the game's frames. The game looks at one in 16 of the cars and people each time, and these are the same ones.</summary>
        public void Frame()
        {
            if (Frames++ == 0) Began = Seconds;
            if (!_traffic) return;
            int turn = (int)((SimulationManager.instance.m_currentFrameIndex + 1) & 15);
            PathUnit[] paths = PathManager.instance.m_pathUnits.m_buffer;
            Citizen[] citizens = CitizenManager.instance.m_citizens.m_buffer;
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            for (int i = turn * CarsEach; i < (turn + 1) * CarsEach; i++)
            {
                if ((cars[i].m_flags & Vehicle.Flags.Created) == 0 || cars[i].m_leadingVehicle != 0) continue;
                bool looks = (cars[i].m_flags & Vehicle.Flags.WaitingPath) != 0;
                if (looks && Failed(paths, cars[i].m_path))
                {
                    // The target of a bus or a train is a stop, and lines are checked by themselves.
                    if (cars[i].m_transportLine == 0) Add(cars[i].m_sourceBuilding, cars[i].m_targetBuilding, (cars[i].m_flags & Vehicle.Flags.DummyTraffic) != 0);
                }
                else Follow(_cars, i, looks && (cars[i].m_flags & Vehicle.Flags.Spawned) != 0, Who(ref cars[i]), cars[i].GetLastFramePosition());
            }
            CitizenInstance[] people = CitizenManager.instance.m_instances.m_buffer;
            for (int i = turn * PeopleEach; i < (turn + 1) * PeopleEach; i++)
            {
                CitizenInstance.Flags f = people[i].m_flags;
                if ((f & CitizenInstance.Flags.Created) == 0) continue;
                bool looks = (f & CitizenInstance.Flags.WaitingPath) != 0;
                if (looks && Failed(paths, people[i].m_path)) Add(people[i].m_sourceBuilding, (f & CitizenInstance.Flags.TargetIsNode) != 0 ? (ushort)0 : people[i].m_targetBuilding, (citizens[people[i].m_citizen].m_flags & Citizen.Flags.DummyTraffic) != 0);
                // Those who fail go home or give up. Somebody who is stuck finds a way, cannot use it, and looks again.
                else Follow(_people, i, looks && (f & CitizenInstance.Flags.Character) != 0, people[i].m_citizen, people[i].GetLastFramePosition());
            }
        }

        private static bool Failed(PathUnit[] paths, uint path) { return path != 0 && path < paths.Length && (paths[path].m_pathFindFlags & PathUnit.FLAG_FAILED) != 0; }

        private void Add(ushort from, ushort to, bool through)
        {
            if (_trips.Count < MostTrips && (from != 0 || to != 0)) _trips.Add(new Trip { From = from, To = to, Through = through });
        }

        /// <summary>The game uses the numbers of cars again, so this tells one from the next.</summary>
        public static uint Who(ref Vehicle v) { return (uint)(v.m_sourceBuilding << 16 | v.m_infoIndex); }

        private static void Follow(Dictionary<int, Seeker> all, int i, bool looks, uint who, Vector3 at)
        {
            Seeker s;
            bool known = all.TryGetValue(i, out s);
            if (known && (s.Who != who || (s.At - at).sqrMagnitude > Still * Still)) { all.Remove(i); known = false; }
            if (!known)
            {
                if (looks) all[i] = new Seeker { At = at, Searches = 1, Who = who, Now = true };
                return;
            }
            if (looks && !s.Now) s.Searches++;
            s.Now = looks;
        }

        // What it all adds up to

        public IEnumerator Restless(Report report, RoadChecks roads)
        {
            yield return null;
            NetNode[] nodes = NetManager.instance.m_nodes.m_buffer;
            float seconds = Mathf.Max(1f, Seconds);
            List<Place> found = new List<Place>();
            for (int n = 1; n < _marks.Length; n++)
            {
                if (_marks[n] < LeastMarks || _marks[n] * OneOf < Ticks || !RoadChecks.IsThere(ref nodes[n])) continue;
                Place p = roads.Node((ushort)n, string.Format(Text.RestlessBy, Text.Number(_marks[n] / seconds, 0)));
                p.Count = _marks[n];
                found.Add(p);
            }
            found.Sort(delegate(Place x, Place y) { return y.Count.CompareTo(x.Count); });
            foreach (Place p in found) report.Add(Kind.Restless, p);
        }

        /// <summary>
        /// Every trip has two ends, and only one of them is to blame. The building that most of the trips have in common is, and its trips are
        /// then not held against any other.
        /// </summary>
        public IEnumerator Routes(Report report)
        {
            Building[] buildings = BuildingManager.instance.m_buildings.m_buffer;
            List<Trip> left = new List<Trip>(_trips);
            while (left.Count > 0)
            {
                yield return null;
                Dictionary<ushort, int> count = new Dictionary<ushort, int>();
                foreach (Trip t in left)
                {
                    if (t.From != 0) Raise(count, t.From);
                    if (t.To != 0 && t.To != t.From) Raise(count, t.To);
                }
                ushort most = 0;
                int trips = 0;
                foreach (KeyValuePair<ushort, int> c in count)
                {
                    // The game remembers for some minutes where nobody could get to. Then one more is enough.
                    bool known = c.Key < buildings.Length && (buildings[c.Key].m_flags & Building.Flags.RoadAccessFailed) != 0;
                    if ((c.Value >= LeastTrips || known) && (c.Value > trips || c.Value == trips && c.Key < most)) { most = c.Key; trips = c.Value; }
                }
                if (most == 0) break;
                int through = left.RemoveAll(delegate(Trip t) { return t.Through && (t.From == most || t.To == most); });
                left.RemoveAll(delegate(Trip t) { return t.From == most || t.To == most; });
                if (most >= buildings.Length || !BuildingChecks.IsThere(ref buildings[most])) continue;
                Place p = BuildingChecks.House(most, Text.Many(trips, Text.OneTrip, Text.ManyTrips));
                p.Count = trips;
                string way = WayOut(buildings[most].Info);
                if (way != null)
                {
                    p.Detail = way + ", " + p.Detail;
                    p.Help = through == trips ? Text.ThroughHelp : Text.WayOutHelp;
                }
                report.Add(Kind.Route, p);
            }
        }

        /// <summary>
        /// What leads out of the city there, or null for a building in it. The game has a building without a look at every edge of the map where
        /// something comes in, and calls it by the name of a city far away, so the name alone tells the player nothing.
        /// </summary>
        private static string WayOut(BuildingInfo info)
        {
            if ((object)info == null || !(info.m_buildingAI is OutsideConnectionAI)) return null;
            if (info.m_class.m_service == ItemClass.Service.Road) return Text.WayOutRoad;
            switch (info.m_class.m_subService)
            {
                case ItemClass.SubService.PublicTransportTrain: return Text.WayOutRail;
                case ItemClass.SubService.PublicTransportShip: return Text.WayOutShip;
                case ItemClass.SubService.PublicTransportPlane: return Text.WayOutPlane;
                default: return Text.WayOut;
            }
        }

        private static void Raise(Dictionary<ushort, int> count, ushort key)
        {
            int n;
            count.TryGetValue(key, out n);
            count[key] = n + 1;
        }

        public IEnumerator Stuck(Report report)
        {
            yield return null;
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            foreach (KeyValuePair<int, Seeker> c in _cars)
            {
                if (c.Value.Searches < LeastSearches || (cars[c.Key].m_flags & Vehicle.Flags.Created) == 0 || Who(ref cars[c.Key]) != c.Value.Who) continue;
                Place p = Waiting(c.Value);
                p.Id.Vehicle = (ushort)c.Key;
                report.Add(Kind.Stuck, p);
            }
            CitizenInstance[] people = CitizenManager.instance.m_instances.m_buffer;
            foreach (KeyValuePair<int, Seeker> c in _people)
            {
                if (c.Value.Searches < LeastSearches || (people[c.Key].m_flags & CitizenInstance.Flags.Created) == 0 || people[c.Key].m_citizen != c.Value.Who) continue;
                Place p = Waiting(c.Value);
                p.Id.CitizenInstance = (ushort)c.Key;
                report.Add(Kind.Stuck, p);
            }
        }

        private static Place Waiting(Seeker s) { return new Place { Built = s.Who, At = s.At, Size = 12f, Count = s.Searches, Detail = string.Format(Text.StuckBy, s.Searches) }; }
    }
}
