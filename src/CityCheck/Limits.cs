using System;
using System.Collections.Generic;

namespace CS1CityCheck
{
    /// <summary>
    /// How much of everything the game has room for, and how much the city uses. The limits are where the game itself says no, which for
    /// some is a little before the last one. The last one of them is the memory of the computer.
    /// </summary>
    public class Limits
    {
        /// <summary>From here on the player should think about it.</summary>
        private const float Close = 0.9f;

        public readonly Func<int> Count;
        private readonly int _most, _size;
        private readonly Func<uint> _room;

        /// <param name="most">Where the game says no.</param>
        /// <param name="size">How long the game's own list of them is.</param>
        /// <param name="room">How long the list is now, or 0 when another mod has taken it away and uses its own.</param>
        private Limits(int most, int size, Func<uint> room, Func<int> count) { _most = most; _size = size; _room = room; Count = count; }

        // This one has to come first, because the next is made from it.
        private static readonly Limits[] OfGame =
        {
            new Limits(32256, 32768, delegate { return NetManager.instance.m_nodes.m_size; }, delegate { return NetManager.instance.m_nodeCount; }),
            new Limits(36352, 36864, delegate { return NetManager.instance.m_segments.m_size; }, delegate { return NetManager.instance.m_segmentCount; }),
            new Limits(258048, 262144, delegate { return NetManager.instance.m_lanes.m_size; }, delegate { return NetManager.instance.m_laneCount; }),
            new Limits(48640, 49152, delegate { return BuildingManager.instance.m_buildings.m_size; }, delegate { return BuildingManager.instance.m_buildingCount; }),
            new Limits(48640, 49152, delegate { return ZoneManager.instance.m_blocks.m_size; }, delegate { return ZoneManager.instance.m_blockCount; }),
            new Limits(16383, 16384, delegate { return VehicleManager.instance.m_vehicles.m_size; }, delegate { return VehicleManager.instance.m_vehicleCount; }),
            new Limits(32767, 32768, delegate { return VehicleManager.instance.m_parkedVehicles.m_size; }, delegate { return VehicleManager.instance.m_parkedCount; }),
            new Limits(65535, 65536, delegate { return CitizenManager.instance.m_instances.m_size; }, delegate { return CitizenManager.instance.m_instanceCount; }),
            new Limits(1048575, 1048576, delegate { return CitizenManager.instance.m_citizens.m_size; }, delegate { return CitizenManager.instance.m_citizenCount; }),
            new Limits(524287, 524288, delegate { return CitizenManager.instance.m_units.m_size; }, delegate { return CitizenManager.instance.m_unitCount; }),
            new Limits(262143, 262144, delegate { return PathManager.instance.m_pathUnits.m_size; }, delegate { return PathManager.instance.m_pathUnitCount; }),
            new Limits(262139, 262144, delegate { return TreeManager.instance.m_trees.m_size; }, delegate { return TreeManager.instance.m_treeCount; }),
            new Limits(65531, 65536, delegate { return PropManager.instance.m_props == null ? 0 : PropManager.instance.m_props.m_size; }, delegate { return PropManager.instance.m_propCount; }),
            new Limits(251, 256, delegate { return TransportManager.instance.m_lines.m_size; }, delegate { return TransportManager.instance.m_lineCount; }),
            new Limits(127, 128, delegate { return DistrictManager.instance.m_districts.m_size; }, delegate { return DistrictManager.instance.m_districtCount; }),
            new Limits(127, 128, delegate { return DistrictManager.instance.m_parks.m_size; }, delegate { return DistrictManager.instance.m_parkCount; })
        };

        /// <summary>In the order of the names in Text. The memory is only among them where it is known.</summary>
        public static readonly Limits[] All = MakeAll();

        private static Limits[] MakeAll()
        {
            List<Limits> all = new List<Limits>(OfGame);
            if (Memory.Look().IsKnown) all.Add(new OfComputer());
            return all.ToArray();
        }

        /// <summary>Some mods make the game's lists longer, and then there is room for that many more. 0 when nobody knows how much there is.</summary>
        public virtual int Most { get { int now = (int)_room(); return now == 0 ? 0 : _most + Math.Max(0, now - _size); } }

        /// <summary>From 0 to 1.</summary>
        public float Share { get { int most = Most; return most == 0 ? 0f : Math.Max(0f, Math.Min(1f, Count() / (float)most)); } }

        public virtual bool IsClose { get { return Share >= Close; } }

        /// <summary>Like "1,234 of 32,256".</summary>
        public virtual string Tell(int count) { int most = Most; return most == 0 ? Text.Large(count) : string.Format(Text.LimitOf, Text.Large(count), Text.Large(most)); }

        /// <summary>The memory, in tenths of a gigabyte. Windows makes more of it when most is used, so only what is left tells when it is close.</summary>
        private class OfComputer : Limits
        {
            public OfComputer() : base(0, 0, null, delegate { Memory m = Memory.Look(); return Tenths(m.All - m.Left); }) { }

            private static int Tenths(float giga) { return (int)Math.Round(giga * 10f); }

            public override int Most { get { return Tenths(Memory.Look().All); } }

            public override bool IsClose { get { return Memory.Look().IsShort; } }

            public override string Tell(int count) { return string.Format(Text.LimitOfMemory, Text.Number(count / 10f, 1), Text.Number(Most / 10f, 1)); }
        }

        /// <summary>The number of the one the city is closest to, or null when there is room enough of everything.</summary>
        public static int? Closest
        {
            get
            {
                int? found = null;
                for (int i = 0; i < All.Length; i++) if (All[i].IsClose && (found == null || All[i].Share > All[found.Value].Share)) found = i;
                return found;
            }
        }
    }
}
