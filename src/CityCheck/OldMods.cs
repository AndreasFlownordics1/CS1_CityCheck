using System;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.Plugins;

namespace CS1CityCheck
{
    /// <summary>The mods this one replaces. They can be on at the same time without harm, but the player only needs one of them.</summary>
    public class OldMods
    {
        private readonly List<string> _names = new List<string>();

        public static OldMods Find()
        {
            OldMods found = new OldMods();
            try
            {
                foreach (PluginManager.PluginInfo p in PluginManager.instance.GetPluginsInfo())
                {
                    if (!p.isEnabled) continue;
                    foreach (Assembly a in p.GetAssemblies()) found.Notice(a.GetName().Name);
                }
            }
            // This is only for a piece of advice, so nothing else should stop because of it.
            catch (Exception e) { Mod.Log("Not all mods could be looked at. " + e); }
            return found;
        }

        public void Notice(string assembly)
        {
            string name = null;
            switch (assembly)
            {
                case "BrokenNodeDetector": name = "Broken Nodes Detector"; break;
                case "NetworkDetective": name = "Network Detective"; break;
                case "POAIDBOX": name = "PO AidBox"; break;
            }
            if (name != null && !_names.Contains(name)) _names.Add(name);
        }

        /// <summary>The names in one line, or null.</summary>
        public string Names { get { return _names.Count == 0 ? null : string.Join(", ", _names.ToArray()); } }
    }
}
