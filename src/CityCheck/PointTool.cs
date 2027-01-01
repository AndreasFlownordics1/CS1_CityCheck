using System;
using ColossalFramework.Math;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// The one tool the mod adds to the game. While it is in use the game puts its own tools away, so a click on the map only asks what is
    /// there. What the mouse points at is found in the simulation, in the same way as for the game's own tools.
    /// </summary>
    public class PointTool : ToolBase
    {
        /// <summary>Called for a click on something.</summary>
        public Action<InstanceID> Picked;
        /// <summary>Called for a right click.</summary>
        public Action Stopped;

        private readonly object _lock = new object();
        private Ray _ray;
        private float _length;
        private bool _aims, _nodes;
        /// <summary>False when another mod keeps the props in a list of its own, where a number does not lead to one.</summary>
        private bool _hasProps;
        private InstanceID _over, _named;
        private string _name;

        protected override void Awake()
        {
            base.Awake();
            // Unity turns a new tool on at once, and that would put away the one the player is using.
            enabled = false;
            _hasProps = PropManager.instance.m_props != null;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            _over = _named = InstanceID.Empty;
        }

        protected override void OnToolGUI(Event e)
        {
            if (e.type != EventType.MouseDown || m_toolController.IsInsideUI) return;
            if (e.button == 1) Stopped();
            else if (e.button == 0 && !_over.IsEmpty) Picked(_over);
        }

        /// <summary>The name of what the mouse points at, in the place where the game shows prices.</summary>
        protected override void OnToolUpdate()
        {
            InstanceID over = _over;
            Vector3 at;
            float size;
            if (m_toolController.IsInsideUI || !Cursor.visible || !Facts.Where(over, out at, out size)) { ShowToolInfo(false, null, Vector3.zero); return; }
            if (over != _named) { _named = over; _name = Names.Full(over); }
            ShowToolInfo(true, _name, at);
        }

        protected override void OnToolLateUpdate()
        {
            Camera camera = Camera.main;
            lock (_lock)
            {
                _aims = !m_toolController.IsInsideUI && Cursor.visible;
                _ray = camera.ScreenPointToRay(Input.mousePosition);
                _length = camera.farClipPlane;
                _nodes = Shortcuts.Ctrl;
            }
            // Like the game's tools that have no information view of their own.
            OverrideInfoMode = false;
        }

        public override void SimulationStep()
        {
            Ray ray;
            float length;
            bool aims, nodes;
            lock (_lock) { ray = _ray; length = _length; aims = _aims; nodes = _nodes; }
            _over = aims ? Find(ray, length, nodes) : InstanceID.Empty;
        }

        /// <param name="nodes">True finds only nodes: the one that is hit, or else the nearest one of the road.</param>
        private InstanceID Find(Ray ray, float length, bool nodes)
        {
            InfoManager.InfoMode mode = InfoManager.instance.CurrentMode;
            bool under = mode == InfoManager.InfoMode.Transport || mode == InfoManager.InfoMode.Traffic || mode == InfoManager.InfoMode.EscapeRoutes || mode == InfoManager.InfoMode.Tours || mode == InfoManager.InfoMode.Underground;
            RaycastInput input = new RaycastInput(ray, length);
            input.m_netService = input.m_buildingService = input.m_propService = input.m_treeService = new RaycastService(ItemClass.Service.None, ItemClass.SubService.None, Layers(mode));
            input.m_ignoreSegmentFlags = NetSegment.Flags.None;
            // What lies under the ground is hidden behind it.
            input.m_ignoreTerrain = mode == InfoManager.InfoMode.Underground;
            if (nodes) input.m_ignoreNodeFlags = NetNode.Flags.None;
            else
            {
                input.m_ignoreBuildingFlags = Building.Flags.None;
                if (_hasProps) input.m_ignorePropFlags = PropInstance.Flags.None;
                input.m_ignoreTreeFlags = TreeInstance.Flags.None;
                input.m_ignoreVehicleFlags = under ? 0 : Vehicle.Flags.Underground;
                input.m_ignoreParkedVehicleFlags = VehicleParked.Flags.Parking;
                input.m_ignoreCitizenFlags = under ? CitizenInstance.Flags.None : CitizenInstance.Flags.Underground;
            }
            InstanceID found = new InstanceID();
            RaycastOutput hit;
            if (!RayCast(input, out hit)) return found;
            if (hit.m_citizenInstance != 0) found.CitizenInstance = hit.m_citizenInstance;
            else if (hit.m_vehicle != 0)
            {
                // The wagons of a train belong together.
                ushort first = VehicleManager.instance.m_vehicles.m_buffer[hit.m_vehicle].GetFirstVehicle(hit.m_vehicle);
                found.Vehicle = first != 0 ? first : hit.m_vehicle;
            }
            else if (hit.m_parkedVehicle != 0) found.ParkedVehicle = hit.m_parkedVehicle;
            else if (hit.m_treeInstance != 0) found.Tree = hit.m_treeInstance;
            else if (hit.m_propInstance != 0) found.Prop = hit.m_propInstance;
            else if (hit.m_building != 0) found.Building = hit.m_building;
            else if (nodes)
            {
                ushort n = hit.m_netNode != 0 ? hit.m_netNode : hit.m_netSegment != 0 ? Nearest(hit.m_netSegment, hit.m_hitPos) : (ushort)0;
                if (n != 0) found.NetNode = n;
            }
            else if (hit.m_netSegment != 0) found.NetSegment = hit.m_netSegment;
            return found;
        }

        private static ushort Nearest(ushort segment, Vector3 at)
        {
            NetManager net = NetManager.instance;
            ushort a = net.m_segments.m_buffer[segment].m_startNode, b = net.m_segments.m_buffer[segment].m_endNode;
            return (net.m_nodes.m_buffer[a].m_position - at).sqrMagnitude <= (net.m_nodes.m_buffer[b].m_position - at).sqrMagnitude ? a : b;
        }

        /// <summary>What can be seen in each of the game's views can also be pointed at.</summary>
        private static ItemClass.Layer Layers(InfoManager.InfoMode mode)
        {
            switch (mode)
            {
                case InfoManager.InfoMode.Water: case InfoManager.InfoMode.Heating: return ItemClass.Layer.Default | ItemClass.Layer.WaterPipes;
                case InfoManager.InfoMode.Transport: return ItemClass.Layer.Default | ItemClass.Layer.MetroTunnels | ItemClass.Layer.BlimpPaths | ItemClass.Layer.HelicopterPaths | ItemClass.Layer.FerryPaths;
                case InfoManager.InfoMode.Traffic: case InfoManager.InfoMode.TrafficRoutes: case InfoManager.InfoMode.Tours: return ItemClass.Layer.Default | ItemClass.Layer.MetroTunnels;
                case InfoManager.InfoMode.Underground: return InfoManager.instance.CurrentSubMode == InfoManager.SubInfoMode.Default ? ItemClass.Layer.MetroTunnels : ItemClass.Layer.WaterPipes;
                case InfoManager.InfoMode.Fishing: return ItemClass.Layer.Default | ItemClass.Layer.FishingPaths;
                default: return ItemClass.Layer.Default;
            }
        }

        public override void RenderOverlay(RenderManager.CameraInfo camera)
        {
            InstanceID over = _over;
            // It can have left the city since the last step.
            if (m_toolController.IsInsideUI || !Cursor.visible || !Facts.IsThere(over)) return;
            Color color = GetToolColor(false, false);
            switch (over.Type)
            {
                case InstanceType.NetSegment: Overlay.Road(camera, color, over.NetSegment); break;
                case InstanceType.Building: BuildingTool.RenderOverlay(camera, ref BuildingManager.instance.m_buildings.m_buffer[over.Building], color, color); break;
                case InstanceType.Vehicle: VehicleManager.instance.m_vehicles.m_buffer[over.Vehicle].RenderOverlay(camera, over.Vehicle, color); break;
                case InstanceType.ParkedVehicle: VehicleManager.instance.m_parkedVehicles.m_buffer[over.ParkedVehicle].RenderOverlay(camera, over.ParkedVehicle, color); break;
                case InstanceType.CitizenInstance: CitizenManager.instance.m_instances.m_buffer[over.CitizenInstance].RenderOverlay(camera, over.CitizenInstance, color); break;
                case InstanceType.Prop:
                    PropInstance p = PropManager.instance.m_props.m_buffer[over.Prop];
                    if ((object)p.Info != null) PropTool.RenderOverlay(camera, p.Info, p.Position, Scale(over.Prop, p.Info.m_minScale, p.Info.m_maxScale), p.Angle, color);
                    break;
                case InstanceType.Tree:
                    TreeInstance t = TreeManager.instance.m_trees.m_buffer[over.Tree];
                    if ((object)t.Info != null) TreeTool.RenderOverlay(camera, t.Info, t.Position, Scale(over.Tree, t.Info.m_minScale, t.Info.m_maxScale), color);
                    break;
                default:
                    Vector3 at;
                    float size;
                    if (Facts.Where(over, out at, out size)) Overlay.Circle(camera, color, at, size);
                    break;
            }
        }

        /// <summary>The game makes no two of them the same size, and counts it out from their number each time.</summary>
        private static float Scale(uint number, float min, float max)
        {
            Randomizer dice = new Randomizer(number);
            return min + dice.Int32(10000u) * (max - min) * 0.0001f;
        }
    }
}
