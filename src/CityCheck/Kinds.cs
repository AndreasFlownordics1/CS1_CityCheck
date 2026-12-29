namespace CS1CityCheck
{
    /// <summary>What can be wrong in a city, in the order of the window: what the player loses first, and what only looks odd last.</summary>
    public enum Kind { Missing, Error, Restless, Broken, CutOff, Apart, NoAccess, Line, Route, Stuck, Short, Double, Loose }

    public static class Kinds
    {
        public const int Count = 13;

        /// <summary>The city loses something, or the game gets slow or unstable.</summary>
        public static bool IsGrave(Kind k) { return k <= Kind.Broken; }

        /// <summary>Can only be seen while the city runs.</summary>
        public static bool NeedsTraffic(Kind k) { return k == Kind.Route || k == Kind.Stuck; }

        /// <summary>Known all the time, and not only after a check.</summary>
        public static bool IsAlwaysKnown(Kind k) { return k == Kind.Missing || k == Kind.Error; }

        public static int Bit(Kind k) { return 1 << (int)k; }
    }
}
