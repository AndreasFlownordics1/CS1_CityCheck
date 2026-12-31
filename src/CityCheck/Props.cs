using System;
using System.Reflection;

namespace CS1CityCheck
{
    /// <summary>
    /// The props of the city. Extended Managers Library, which Prop Anarchy needs, makes room for more of them in a list of its own. The game
    /// then has no list at all, and whoever reads it without looking fails.
    /// </summary>
    public static class Props
    {
        /// <summary>How long the game's own list is.</summary>
        private const uint Usual = 65536;

        private static bool _looked;
        private static FieldInfo _theirs;

        /// <summary>True when the game has them. Only then does a number lead to one of them.</summary>
        public static bool InGame { get { return PropManager.instance.m_props != null; } }

        /// <summary>How long the list is now.</summary>
        public static uint Room
        {
            get
            {
                if (InGame) return PropManager.instance.m_props.m_size;
                Array theirs = Theirs;
                return theirs == null ? Usual : (uint)theirs.Length;
            }
        }

        /// <summary>All of them. Those of the library are copied one by one, so this is only for the moment when a city opens.</summary>
        public static PropInstance[] All
        {
            get
            {
                if (InGame) return PropManager.instance.m_props.m_buffer;
                try
                {
                    Array theirs = Theirs;
                    if (theirs == null) return new PropInstance[0];
                    // Each one in the library begins with one like the game's.
                    FieldInfo own = theirs.GetType().GetElementType().GetField("propInstance");
                    PropInstance[] all = new PropInstance[theirs.Length];
                    for (int i = 0; i < all.Length; i++) all[i] = (PropInstance)own.GetValue(theirs.GetValue(i));
                    return all;
                }
                catch (Exception e)
                {
                    // What else is missing in the city is still worth knowing.
                    Mod.Log("The props of Extended Managers Library could not be read. " + e);
                    return new PropInstance[0];
                }
            }
        }

        /// <summary>The list of the library, or null when there is none.</summary>
        private static Array Theirs
        {
            get
            {
                if (!_looked) { _theirs = Find(); _looked = true; }
                object list = _theirs == null ? null : _theirs.GetValue(null);
                return list == null ? null : (Array)list.GetType().GetField("m_buffer").GetValue(list);
            }
        }

        private static FieldInfo Find()
        {
            FieldInfo found = null;
            foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = null;
                // Some mods make code while the game runs, and not all of that can be asked.
                try { t = a.GetType("EManagersLib.EPropManager"); }
                catch (Exception) { }
                if (t != null) found = t.GetField("m_props", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) ?? found;
            }
            Mod.Log(found == null ? "The game has no list of props, and no other one was found." : "The props are in the list of Extended Managers Library.");
            return found;
        }
    }
}
