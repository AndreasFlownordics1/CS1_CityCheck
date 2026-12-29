using ColossalFramework.Globalization;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// What the player calls the things in the city. The names come from the game and are looked up in its interface thread, only for what can
    /// be seen.
    /// </summary>
    public static class Names
    {
        public static string Of(Place p) { return p.Name ?? p.Label ?? Of(p.Id); }

        public static string Of(InstanceID id)
        {
            string name = null;
            switch (id.Type)
            {
                case InstanceType.Building: name = BuildingManager.instance.GetBuildingName(id.Building, InstanceID.Empty); break;
                case InstanceType.NetSegment: name = Street(id.NetSegment); break;
                case InstanceType.NetNode: return Node(id.NetNode);
                case InstanceType.NetLane: return string.Format(Text.LaneNumber, id.NetLane);
                case InstanceType.TransportLine: name = TransportManager.instance.GetLineName(id.TransportLine); break;
                case InstanceType.Vehicle: name = VehicleManager.instance.GetVehicleName(id.Vehicle); break;
                case InstanceType.ParkedVehicle: name = VehicleManager.instance.GetParkedVehicleName(id.ParkedVehicle); break;
                case InstanceType.CitizenInstance: name = CitizenManager.instance.GetInstanceName(id.CitizenInstance); break;
                case InstanceType.Citizen: name = CitizenManager.instance.GetCitizenName(id.Citizen); break;
                case InstanceType.Prop: name = Title(PropManager.instance.m_props.m_buffer[id.Prop].Info); break;
                case InstanceType.Tree: name = Title(TreeManager.instance.m_trees.m_buffer[id.Tree].Info); break;
            }
            return string.IsNullOrEmpty(name) ? string.Format(Text.Nameless, id.Index) : name;
        }

        /// <summary>The second line about something: what is wrong, or else what it is.</summary>
        public static string Detail(Place p)
        {
            if (p.Detail != null) return p.Detail;
            if (p.Id.NetNode != 0) return Title(NetManager.instance.m_nodes.m_buffer[p.Id.NetNode].Info);
            if (p.Id.NetSegment != 0) return Title(NetManager.instance.m_segments.m_buffer[p.Id.NetSegment].Info);
            return "";
        }

        /// <summary>The name without a number, for a headline with the number below it.</summary>
        public static string Alone(InstanceID id)
        {
            if (id.NetNode != 0) return Through(id.NetNode) ?? Title(NetManager.instance.m_nodes.m_buffer[id.NetNode].Info);
            return id.NetLane != 0 ? Street(NetManager.instance.m_lanes.m_buffer[id.NetLane].m_segment) : Of(id);
        }

        /// <summary>What it is and which number it has, like "Road 12345".</summary>
        public static string Number(InstanceID id)
        {
            string what = Text.Nameless;
            switch (id.Type)
            {
                case InstanceType.NetNode: what = Text.NodeNumber; break;
                case InstanceType.NetSegment: what = Text.RoadNumber; break;
                case InstanceType.NetLane: what = Text.LaneNumber; break;
                case InstanceType.Building: what = Text.BuildingNumber; break;
                case InstanceType.TransportLine: what = Text.LineNumber; break;
                case InstanceType.Vehicle: what = Text.VehicleNumber; break;
                case InstanceType.ParkedVehicle: what = Text.ParkedNumber; break;
                case InstanceType.CitizenInstance: what = Text.PersonNumber; break;
                case InstanceType.Prop: what = Text.PropNumber; break;
                case InstanceType.Tree: what = Text.TreeNumber; break;
            }
            return string.Format(what, id.Index);
        }

        /// <summary>Both, one below the other.</summary>
        public static string Full(InstanceID id) { return Alone(id) + "\n" + Number(id); }

        private static string Node(ushort i)
        {
            string street = Through(i);
            return street == null ? string.Format(Text.NodeNumber, i) : string.Format(Text.NodeOn, i, street);
        }

        /// <summary>A node has no name, but the road through it often has. Null when it has none either.</summary>
        private static string Through(ushort i)
        {
            for (int k = 0; k < 8; k++)
            {
                ushort s = NetManager.instance.m_nodes.m_buffer[i].GetSegment(k);
                if (s == 0 || s >= NetManager.MAX_SEGMENT_COUNT) continue;
                string street = NetManager.instance.GetSegmentName(s);
                if (!string.IsNullOrEmpty(street)) return street;
            }
            return null;
        }

        private static string Street(ushort i)
        {
            string name = NetManager.instance.GetSegmentName(i);
            return string.IsNullOrEmpty(name) ? Title(NetManager.instance.m_segments.m_buffer[i].Info) : name;
        }

        /// <summary>The name of an asset as the game shows it, or as its maker has written it.</summary>
        public static string Title(PrefabInfo info)
        {
            if (info == null) return Text.UnknownAsset;
            string name = info.gameObject.name, title = info.GetUncheckedLocalizedTitle();
            // For what has no name in the player's language, the game only splits the technical one.
            if (!string.IsNullOrEmpty(title) && title.Replace(" ", "") != name.Replace(" ", "")) return title;
            string workshop;
            return MissingAssets.Tidy(name, out workshop);
        }
    }
}
