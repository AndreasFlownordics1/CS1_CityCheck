using System;
using System.Collections.Generic;
using ColossalFramework.IO;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// Sees what the game leaves out of a city when an asset is not there. The game takes it away without a word right after it has read the
    /// city, so this has to look before the game's own managers do. The game can be told about a manager but not that it is gone again, so
    /// there is only ever one of these, and it does nothing while the mod is off.
    /// </summary>
    public class MissingAssets : ISimulationManager
    {
        /// <summary>One asset that is not there, and what the city had of it.</summary>
        public class Asset
        {
            /// <summary>The name in the city, like "1234567.Corner House_Data".</summary>
            public string Name;
            /// <summary>One of the texts for a building, a road and so on.</summary>
            public string One, Many;
            public int Count;
            public readonly List<Vector3> Spots = new List<Vector3>();
            /// <summary>Cars and people come and go. The game finds others for the next trip, so nothing is lost with them.</summary>
            public bool Stays { get { return One != Text.OneCar && One != Text.OnePerson; } }
        }

        /// <summary>More places than this for the same asset would only cover the map.</summary>
        private const int MostSpots = 200;

        private static MissingAssets _one;
        private static volatile bool _on;
        private static volatile List<Asset> _found = new List<Asset>();

        /// <summary>What was left out when the city was opened, with the most important first. It is only changed while a city is loading.</summary>
        public static List<Asset> Found { get { return _found; } }

        public static void Listen(bool on)
        {
            _on = on;
            if (!on || _one != null) return;
            _one = new MissingAssets();
            SimulationManager.RegisterSimulationManager(_one);
        }

        public static void Forget() { _found = new List<Asset>(); }

        /// <summary>The city is about to be read. This is the last chance to get in front of the others.</summary>
        public void EarlyUpdateData()
        {
            Forget();
            if (!_on) return;
            ISimulationManager[] all;
            int count;
            SimulationManager.GetManagers(out all, out count);
            if (all == null) return;
            // The game goes through this list right now. All that move one place back have had their turn.
            int i = Array.IndexOf(all, this, 0, count);
            if (i <= 0) return;
            Array.Copy(all, 0, all, 1, i);
            all[0] = this;
        }

        /// <summary>The city has been read, and nothing is taken away yet.</summary>
        public void UpdateData(SimulationManager.UpdateMode mode)
        {
            if (!_on) return;
            try { _found = Look(); }
            catch (Exception e) { Debug.LogError("[CS1_CityCheck] Missing assets could not be found. " + e); }
        }

        public static List<Asset> Look()
        {
            List<Asset> all = new List<Asset>();
            Dictionary<int, Asset> of = new Dictionary<int, Asset>();

            Building[] buildings = BuildingManager.instance.m_buildings.m_buffer;
            for (int i = 1; i < buildings.Length; i++)
                if (buildings[i].m_flags != Building.Flags.None && (object)buildings[i].Info == null) Add<BuildingInfo>(all, of, buildings[i].m_infoIndex, buildings[i].m_position, Text.OneBuilding, Text.ManyBuildings);
            of.Clear();
            NetSegment[] segments = NetManager.instance.m_segments.m_buffer;
            NetNode[] nodes = NetManager.instance.m_nodes.m_buffer;
            for (int i = 1; i < segments.Length; i++)
                if (segments[i].m_flags != NetSegment.Flags.None && (object)segments[i].Info == null) Add<NetInfo>(all, of, segments[i].m_infoIndex, segments[i].m_middlePosition, Text.OneRoad, Text.ManyRoads);
            // A road is told about once, and its nodes only when they are all there was.
            Dictionary<int, Asset> alone = new Dictionary<int, Asset>();
            for (int i = 1; i < nodes.Length; i++)
                if (nodes[i].m_flags != NetNode.Flags.None && (object)nodes[i].Info == null && !of.ContainsKey(nodes[i].m_infoIndex)) Add<NetInfo>(all, alone, nodes[i].m_infoIndex, nodes[i].m_position, Text.OneNode, Text.ManyNodes);
            of.Clear();
            TransportLine[] lines = TransportManager.instance.m_lines.m_buffer;
            for (int i = 1; i < lines.Length; i++)
                if (lines[i].m_flags != TransportLine.Flags.None && (object)lines[i].Info == null) Add<TransportInfo>(all, of, lines[i].m_infoIndex, Vector3.zero, Text.OneLine, Text.ManyLines);
            of.Clear();
            // Another mod can keep them in a list of its own. Then the game has none.
            PropInstance[] props = PropManager.instance.m_props == null ? new PropInstance[0] : PropManager.instance.m_props.m_buffer;
            for (int i = 1; i < props.Length; i++)
                if (props[i].m_flags != 0 && (object)props[i].Info == null) Add<PropInfo>(all, of, props[i].m_infoIndex, props[i].Position, Text.OneProp, Text.ManyProps);
            of.Clear();
            TreeInstance[] trees = TreeManager.instance.m_trees.m_buffer;
            for (int i = 1; i < trees.Length; i++)
                if (trees[i].m_flags != 0 && (object)trees[i].Info == null) Add<TreeInfo>(all, of, trees[i].m_infoIndex, trees[i].Position, Text.OneTree, Text.ManyTrees);
            of.Clear();
            // Cars and people come and go all the time. Without their asset the game takes others, so they are told about last.
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            for (int i = 1; i < cars.Length; i++)
                if (cars[i].m_flags != 0 && (object)cars[i].Info == null) Add<VehicleInfo>(all, of, cars[i].m_infoIndex, Vector3.zero, Text.OneCar, Text.ManyCars);
            VehicleParked[] parked = VehicleManager.instance.m_parkedVehicles.m_buffer;
            for (int i = 1; i < parked.Length; i++)
                if (parked[i].m_flags != 0 && (object)parked[i].Info == null) Add<VehicleInfo>(all, of, parked[i].m_infoIndex, Vector3.zero, Text.OneCar, Text.ManyCars);
            of.Clear();
            CitizenInstance[] people = CitizenManager.instance.m_instances.m_buffer;
            for (int i = 1; i < people.Length; i++)
                if (people[i].m_flags != CitizenInstance.Flags.None && (object)people[i].Info == null) Add<CitizenInfo>(all, of, people[i].m_infoIndex, Vector3.zero, Text.OnePerson, Text.ManyPeople);
            return all;
        }

        private static void Add<T>(List<Asset> all, Dictionary<int, Asset> of, int index, Vector3 at, string one, string many) where T : PrefabInfo
        {
            Asset a;
            if (!of.TryGetValue(index, out a))
            {
                string name = index < PrefabCollection<T>.PrefabCount() ? PrefabCollection<T>.PrefabName((uint)index) : null;
                all.Add(a = of[index] = new Asset { Name = name ?? "", One = one, Many = many });
            }
            a.Count++;
            if (a.Spots.Count < MostSpots && at != Vector3.zero && RoadChecks.OnMap(at)) a.Spots.Add(at);
        }

        /// <summary>The name of an asset as its maker wrote it, without what the game puts around it.</summary>
        /// <param name="workshop">The number of the asset in the Workshop, or null when it is not from there.</param>
        public static string Tidy(string name, out string workshop)
        {
            workshop = null;
            int dot = name.IndexOf('.');
            if (dot > 0)
            {
                string before = name.Substring(0, dot);
                ulong number;
                if (ulong.TryParse(before, out number)) workshop = before;
                name = name.Substring(dot + 1);
            }
            if (name.EndsWith("_Data", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 5);
            name = name.Trim();
            return name.Length == 0 ? Text.UnknownAsset : name;
        }

        // The rest of what the game asks of a manager. Nothing is ever put into the player's city.

        private readonly ThreadProfiler _profiler = new ThreadProfiler();

        public string GetName() { return "CS1_CityCheck"; }
        public ThreadProfiler GetSimulationProfiler() { return _profiler; }
        public void SimulationStep(int subStep) { }
        public void LateUpdateData(SimulationManager.UpdateMode mode) { }
        public void GetData(FastList<IDataContainer> data) { }
    }
}
