using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CS1CityCheck;
using UnityEngine;

namespace Bench
{
    /// <summary>Builds a city with faults of every kind in it, with the game's own code, and compares with what the check finds.</summary>
    public class CheckTest : ModTest
    {
        private const string Say = "{0} {1}: {2}";
        private readonly List<string> _wanted = new List<string>();
        private ushort _restless, _gate, _home;

        private void Want(Kind k, string what, string detail) { _wanted.Add(string.Format(Say, k, what, detail)); }

        protected override IEnumerator Play()
        {
            MakeCity();
            Fine();
            yield return StartMod();
            Mod.ToggleWindow();
            yield return CheckCity();
            Finds("a healthy city has nothing wrong");
            yield return Shoot("1 healthy");

            Roads();
            City.Finish();
            yield return CheckCity();
            Finds("every fault of the roads and houses is found", _wanted.ToArray());
            City.Look(At(0f, 0f), 1500f, 60f, 0f);
            yield return Shoot("2 roads");

            Lines();
            City.Finish();
            yield return Wait(0.3f);
            yield return CheckCity();
            Finds("every fault of the lines is found", _wanted.ToArray());

            Restless();
            City.Finish();
            yield return CheckCity();
            Want(Kind.Restless, "node " + _restless, "?");
            Finds("a path that cannot make up its mind is found", _wanted.ToArray());

            Cars();
            yield return CheckCity();
            City.Traffic = false;
            City.Always = null;
            Finds("trips that fail and cars that are stuck are found", _wanted.ToArray());
            yield return Shoot("3 all");
            yield return Gates();

            _wanted.RemoveAll(delegate(string w) { return w.StartsWith("Route") || w.StartsWith("Stuck"); });
            Damage();
            yield return CheckCity();
            Finds("damaged roads are found, and do not stop the other checks", _wanted.ToArray());
        }

        /// <summary>What looks a little like a fault, and is none.</summary>
        private void Fine()
        {
            NetInfo oneway = Net("Oneway Road"), pipe = Net("Water Pipe"), path = Net("Pedestrian Pavement");
            // Around a block in one direction.
            City.Road(oneway, At(80f, 0f), At(80f, 80f), At(160f, 80f), At(160f, 0f));
            City.House(Home, At(96f, 40f), 270f);
            // The end of a road is round. This one is 4 m from another, and these two are 4 m from each other.
            City.Road(Street, At(-240f, 20f), At(-240f, 100f));
            City.Road(Street, At(-160f, 0f), At(-160f, -60f), At(-130f, -60f));
            City.Road(Street, At(-80f, 0f), At(-80f, -60f), At(-110f, -60f));
            // Pipes, paths and a bridge across the street.
            City.Road(pipe, At(-300f, 60f), At(-300f, -60f), At(-200f, -60f));
            City.Road(path, At(40f, -8f), At(40f, -60f), At(100f, -60f));
            Vector3 up = Vector3.up * 12f;
            City.Road(Net("Basic Road Elevated"), At(-40f, 40f) + up, At(-40f, 0f) + up, At(-40f, -40f) + up);
            City.Finish();
        }

        private void Roads()
        {
            // Nobody can get from the island to the rest of the city, and nobody can leave the end of a street with one direction.
            ushort[] island = City.Road(Street, At(-240f, -200f), At(-160f, -200f), At(-80f, -200f));
            City.House(Home, At(-200f, -184f), 180f);
            City.House(Home, At(-190f, -216f), 0f);
            City.House(Home, At(-120f, -184f), 180f);
            Want(Kind.CutOff, "road " + island[0], string.Format(Text.NoWayAtAll, Text.Many(3, Text.OneBuilding, Text.ManyBuildings)));
            ushort[] end = City.Road(Net("Oneway Road"), At(160f, 0f), At(160f, -80f), At(160f, -160f));
            City.House(Home, At(176f, -120f), 270f);
            Want(Kind.CutOff, "road " + end[1], string.Format(Text.NoWayOut, Text.OneBuilding));
            // This one stops 2 m from the street.
            ushort[] street = City.Road(Street, At(320f, 0f), At(400f, 0f)), stop = City.Road(Street, At(360f, 18f), At(360f, 98f));
            Want(Kind.Apart, "node " + NodeAt(360f, 18f), string.Format(Text.ApartBy, street[0]));
            // Three that nobody can see.
            ushort a = City.Node(Street, At(320f, 160f)), b = City.Node(Street, At(320.05f, 160f));
            Want(Kind.Short, "road " + City.Segment(Street, a, b, Vector3.right, Vector3.left), string.Format(Text.ShortBy, Text.Number(0.05f, 2)));
            ushort first = City.Road(Street, At(400f, 160f), At(480f, 160f))[0];
            Want(Kind.Double, "road " + City.Road(Street, At(400f, 160f), At(480f, 160f))[0], string.Format(Text.DoubleOf, first));
            Want(Kind.Loose, "node " + City.Node(Street, At(560f, 160f)), "Two-Lane Road");
            // No road at all.
            Want(Kind.NoAccess, "house " + City.House(Home, At(400f, 400f), 0f), Text.NoRoad);
            Want(Kind.NoAccess, "house " + City.House(House("Fire House"), At(480f, 400f), 0f), Text.NoRoad);
        }

        private void Lines()
        {
            TransportInfo bus = Stage.Lines[0];
            Vector3 west = At(-300f, 5f), east = At(100f, 5f), block = At(120f, 75f);
            City.Line(bus, block, At(120f, 5f), block);
            Want(Kind.Line, "line " + City.Line(bus), Text.LineEmpty);
            Want(Kind.Line, "line " + City.Line(bus, west, east), Text.LineOpen);
            ushort lost = City.Line(bus, west, At(-200f, -205f), west);
            Want(Kind.Line, "line " + lost, string.Format(Text.LineStop, 1));
            Want(Kind.Line, "line " + lost, string.Format(Text.LineStop, 2));
        }

        /// <summary>
        /// The end of a path between two roads above the land. From the ground the right one is nearest and lifts it a little, from there
        /// the left one is nearest and lifts it more, and then the land pulls it down again. In the game it flickers for ever.
        /// </summary>
        private void Restless()
        {
            NetInfo path = Net("Pedestrian Pavement");
            City.Road(Street, At(591f, -60f) + Vector3.up * 3f, At(591f, 60f) + Vector3.up * 3f);
            City.Road(Street, At(610.4f, -60f) + Vector3.up * 0.5f, At(610.4f, 60f) + Vector3.up * 0.5f);
            City.Road(path, At(600f, 0f), At(600f, -120f));
            _restless = City.NodeAt(path, At(600f, 0f));
        }

        /// <summary>
        /// While the check follows the city, four trucks and somebody on foot look for a way to the island, and the game finds none. A fifth
        /// truck gets where it wants, but its way ends time after time, and somebody else does not get on either.
        /// </summary>
        private void Cars()
        {
            ushort railway = WayOut(ItemClass.Service.PublicTransport, ItemClass.SubService.PublicTransportTrain);
            _gate = HouseAt(-120f, -184f);
            _home = Houses[_gate].m_infoIndex;
            VehicleInfo lorry = Stage.Vehicles.Find(delegate(VehicleInfo v) { return v.name == "Lorry"; });
            ushort lost = HouseAt(-200f, -184f);
            ushort[] from = { HouseAt(-280f, 16f), HouseAt(-120f, 16f), HouseAt(40f, 16f) };
            Vector3 here = At(0f, 12f);
            ushort walker = Person(from[0], lost, here), waiter = Person(from[1], from[2], here);
            uint none;
            PathManager.instance.m_pathUnits.CreateItem(out none, ref SimulationManager.instance.m_randomizer);
            PathManager.instance.m_pathUnits.m_buffer[none].m_pathFindFlags = PathUnit.FLAG_FAILED;
            People[walker].m_path = none;
            City.Traffic = true;
            ushort truck = City.Drive(lorry, from[0], from[2]);
            Vector3 stop = Vector3.zero;
            int steps = 0;
            City.Always = delegate
            {
                Scan s = Mod.Scan;
                if (s == null || !s.Watching) return;
                int step = steps++;
                if (step % 20 == 0 && step < 80) City.Drive(lorry, from[step / 20 % 3], lost);
                // Three more only want to cross the map. When they have given up, the house they looked for turns out to be the way out of it.
                if (step % 20 == 10 && step < 60) AllCars[City.Drive(lorry, from[step / 20], _gate)].m_flags |= Vehicle.Flags.DummyTraffic;
                if (step == 130) Houses[_gate].m_infoIndex = railway;
                // The game looks at everybody once in 16 steps.
                Look(walker, step < 16);
                Look(waiter, step % 32 < 16 && step < 160);
                if ((AllCars[truck].m_flags & Vehicle.Flags.Spawned) == 0) return;
                if (stop == Vector3.zero) stop = AllCars[truck].GetLastFramePosition();
                AllCars[truck].m_frame0.m_position = AllCars[truck].m_frame1.m_position = AllCars[truck].m_frame2.m_position = AllCars[truck].m_frame3.m_position = stop;
                if (step % 40 != 0 || step < 100 || step > 230) return;
                // What the game does when the way of a car has come to an end.
                PathManager.instance.ReleasePath(AllCars[truck].m_path);
                AllCars[truck].m_path = 0;
                object[] car = { truck, AllCars[truck] };
                typeof(VehicleAI).GetMethod("StartPathFind", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(ushort), typeof(Vehicle).MakeByRefType() }, null).Invoke(lorry.m_vehicleAI, car);
                AllCars[truck] = (Vehicle)car[1];
            };
            Want(Kind.Route, "house " + lost, string.Format(Text.ManyTrips, 5));
            Want(Kind.Route, "house " + _gate, Text.WayOutRail + ", " + string.Format(Text.ManyTrips, 3));
            Want(Kind.Stuck, "person " + waiter, string.Format(Text.StuckBy, 5));
            Want(Kind.Stuck, "car " + truck, string.Format(Text.StuckBy, 3));
        }

        /// <summary>What the game puts at the edge of the map, where something comes in. It has no look of its own.</summary>
        private ushort WayOut(ItemClass.Service service, ItemClass.SubService sub)
        {
            BuildingInfo way = Instantiate(Home, Home.transform.parent);
            way.name = service + " " + sub;
            way.m_class = ScriptableObject.CreateInstance<ItemClass>();
            way.m_class.m_service = service;
            way.m_class.m_subService = sub;
            way.m_buildingAI = way.gameObject.AddComponent<OutsideConnectionAI>();
            way.m_buildingAI.m_info = way;
            FastList<PrefabCollection<BuildingInfo>.PrefabData> known = (FastList<PrefabCollection<BuildingInfo>.PrefabData>)typeof(PrefabCollection<BuildingInfo>).GetField("m_simulationPrefabs", Hidden).GetValue(null);
            known.Add(new PrefabCollection<BuildingInfo>.PrefabData { m_name = way.name, m_prefab = way, m_refcount = 1 });
            return (ushort)(known.m_size - 1);
        }

        /// <summary>The ways out of the city have the names of other cities, so the list has to tell what they are.</summary>
        private IEnumerator Gates()
        {
            Mod.OpenKind(Kind.Route);
            yield return Point(Row(Text.WayOutRail + ", " + string.Format(Text.ManyTrips, 3)));
            Check(Help == Text.ThroughHelp, "traffic that only crosses the map is told from that of the city: " + Help);
            CheckTexts("trips that fail");
            yield return Shoot("4 trips");
            yield return Point(Row(string.Format(Text.ManyTrips, 5)));
            Check(Help == Text.ListHelp, "and a house in the city is told about as before: " + Help);
            Mod.OpenKind(null);
            Gate(ItemClass.Service.Road, ItemClass.SubService.None, Text.WayOutRoad);
            Gate(ItemClass.Service.PublicTransport, ItemClass.SubService.PublicTransportShip, Text.WayOutShip);
            Gate(ItemClass.Service.PublicTransport, ItemClass.SubService.PublicTransportPlane, Text.WayOutPlane);
            Gate(ItemClass.Service.PublicTransport, ItemClass.SubService.PublicTransportBus, Text.WayOut);
            Houses[_gate].m_infoIndex = _home;
            Check(Houses[_gate].Info == Home, "the house is a home again");
        }

        /// <summary>Three trips to a way out of this kind, and one of them belongs to the city.</summary>
        private void Gate(ItemClass.Service service, ItemClass.SubService sub, string name)
        {
            Houses[_gate].m_infoIndex = WayOut(service, sub);
            Watch w = new Watch(true);
            for (int i = 0; i < 3; i++) typeof(Watch).GetMethod("Add", Hidden).Invoke(w, new object[] { (ushort)0, _gate, i > 0 });
            Report found = new Report();
            for (IEnumerator all = w.Routes(found); all.MoveNext();) { }
            Check(found[Kind.Route].Count == 1 && found[Kind.Route][0].Detail == name + ", " + string.Format(Text.ManyTrips, 3) && found[Kind.Route][0].Help == Text.WayOutHelp, "a " + name + " is told about: " + found[Kind.Route][0].Detail + " " + found[Kind.Route][0].Help);
        }

        private static CitizenInstance[] People { get { return CitizenManager.instance.m_instances.m_buffer; } }
        private static Vehicle[] AllCars { get { return VehicleManager.instance.m_vehicles.m_buffer; } }

        private ushort Person(ushort from, ushort to, Vector3 at)
        {
            uint who;
            ushort person;
            CitizenManager all = CitizenManager.instance;
            all.CreateCitizen(out who, 30, 0, ref SimulationManager.instance.m_randomizer);
            if (!all.CreateCitizenInstance(out person, ref SimulationManager.instance.m_randomizer, Stage.People[0], who)) throw new Exception("Nobody came.");
            People[person].m_sourceBuilding = from;
            People[person].m_targetBuilding = to;
            People[person].m_frame0.m_position = People[person].m_frame1.m_position = People[person].m_frame2.m_position = People[person].m_frame3.m_position = at;
            People[person].m_flags |= CitizenInstance.Flags.Character;
            return person;
        }

        private static void Look(ushort person, bool looks)
        {
            if (looks) People[person].m_flags |= CitizenInstance.Flags.WaitingPath;
            else People[person].m_flags &= ~CitizenInstance.Flags.WaitingPath;
        }

        /// <summary>What a damaged city can hold. Every one of them has a road of its own.</summary>
        private void Damage()
        {
            ushort[] r = new ushort[9];
            for (int i = 0; i < r.Length; i++) r[i] = City.Road(Street, At(-600f + 100f * i, -600f), At(-600f + 100f * i, -520f))[0];
            City.Finish();
            // The number of an asset that the game could not find.
            FastList<PrefabCollection<NetInfo>.PrefabData> known = (FastList<PrefabCollection<NetInfo>.PrefabData>)typeof(PrefabCollection<NetInfo>).GetField("m_simulationPrefabs", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            ushort nobody = (ushort)known.m_size;
            known.Add(new PrefabCollection<NetInfo>.PrefabData { m_name = "Gone", m_refcount = 1 });
            Segments[r[0]].m_infoIndex = nobody;
            Want(Kind.Broken, "road " + r[0], Text.BrokenAsset);
            ushort end = Segments[r[1]].m_endNode;
            Segments[r[1]].m_endNode = Segments[r[1]].m_startNode;
            Want(Kind.Broken, "road " + r[1], Text.BrokenLoop);
            Want(Kind.Broken, "node " + end, Text.BrokenRoad);
            Nodes[Segments[r[2]].m_endNode].m_flags = NetNode.Flags.None;
            Want(Kind.Broken, "road " + r[2], Text.BrokenEnds);
            Segments[r[3]].m_lanes = Segments[r[4]].m_lanes;
            Want(Kind.Broken, "road " + r[3], Text.BrokenLanes);
            end = Segments[r[5]].m_endNode;
            Nodes[end].m_infoIndex = nobody;
            Want(Kind.Broken, "node " + end, Text.BrokenAsset);
            end = Segments[r[6]].m_endNode;
            Nodes[end].m_position.x = float.NaN;
            Want(Kind.Broken, "node " + end, Text.BrokenPlace);
            end = Segments[r[7]].m_endNode;
            ushort free = 1;
            while (Segments[free].m_flags != 0) free++;
            Nodes[end].m_segment7 = free;
            Want(Kind.Broken, "node " + end, Text.BrokenRoad);
        }
    }
}
