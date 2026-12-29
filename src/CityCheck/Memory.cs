using System;
using System.Runtime.InteropServices;

namespace CS1CityCheck
{
    /// <summary>
    /// The memory of the whole computer, in gigabytes. Windows gives out what there is, and some more that it keeps on the disk. A game with
    /// thousands of assets can take nearly all of it, and when a program asks for more than there is, it closes. No Unity types.
    /// </summary>
    public struct Memory
    {
        /// <summary>With less than this left, saving the city can already be too much. A small computer always has less left, so there it is a share.</summary>
        private const float Least = 2f, LeastShare = 0.05f;
        private const float Giga = 1 << 30;

        /// <summary>All there is to give out. 0 when nobody can tell.</summary>
        public float All;
        /// <summary>What nobody has yet.</summary>
        public float Left;
        /// <summary>What the game itself has. 0 when nobody can tell.</summary>
        public float Game;

        /// <summary>Asks the computer. The tests put something else here.</summary>
        public static Func<Memory> Look = Ask;
        private static bool _silent;

        public bool IsKnown { get { return All > 0f; } }

        public bool IsShort { get { return IsKnown && Left < Math.Min(Least, All * LeastShare); } }

        /// <summary>Well above the border, so a warning does not come and go.</summary>
        public bool IsPlenty { get { return !IsKnown || Left > 2f * Math.Min(Least, All * LeastShare); } }

        private static Memory Ask()
        {
            Memory m = new Memory();
            if (_silent) return m;
            try
            {
                Status s = new Status();
                s.Size = (uint)Marshal.SizeOf(typeof(Status));
                if (!GlobalMemoryStatusEx(ref s)) return m;
                m.All = s.All / Giga;
                m.Left = s.Left / Giga;
                Counters c = new Counters();
                c.Size = (uint)Marshal.SizeOf(typeof(Counters));
                if (K32GetProcessMemoryInfo(GetCurrentProcess(), ref c, c.Size)) m.Game = c.Given.ToUInt64() / Giga;
            }
            // The game also runs on computers without Windows.
            catch (Exception) { _silent = true; }
            return m;
        }

        // In the order of Windows

        [StructLayout(LayoutKind.Sequential)]
        private struct Status
        {
            public uint Size, Load;
            public ulong Chips, ChipsLeft, All, Left, Space, SpaceLeft, Extended;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Counters
        {
            public uint Size, Faults;
            public UIntPtr MostInChips, InChips, MostPaged, Paged, MostNotPaged, NotPaged, Given, MostGiven;
        }

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref Status s);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool K32GetProcessMemoryInfo(IntPtr process, ref Counters c, uint size);
    }
}
