using System.Reflection;
using ICities;
using UnityEngine;

[assembly: AssemblyTitle("CS1_CityCheck")]
[assembly: AssemblyVersion("1.1.2." + CS1CityCheck.Mod.Copy)]

namespace CS1CityCheck
{
    public class Mod : IUserMod
    {
        /// <summary>
        /// The end of the version. The game takes two files with the same name and version for one, and then only the copy from the Workshop is
        /// there, also when that one is turned off. So the copy that install.ps1 puts in Addons\Mods has a version of its own.
        /// </summary>
#if WORKSHOP
        internal const string Copy = "0";
#else
        internal const string Copy = "1";
#endif

        public string Name { get { return Text.Name; } }
        public string Description { get { return Text.Description; } }

        /// <summary>From here on it sees what fails, and what is missing in the next city. It also keeps the game open with thousands of assets.</summary>
        public void OnEnabled()
        {
            Errors.Listen(true);
            MissingAssets.Listen(true);
            ManyAssets.Listen(true);
        }

        /// <summary>The game calls this when the mod is turned off or its file is replaced, also while a city is open.</summary>
        public void OnDisabled()
        {
            Controller.Stop();
            Errors.Listen(false);
            MissingAssets.Listen(false);
            ManyAssets.Listen(false);
        }

        public void OnSettingsUI(UIHelperBase helper) { OptionsPage.Build(helper); }

        public static void Log(string message) { Debug.Log("[CS1_CityCheck] " + message); }
    }

    public class Loading : LoadingExtensionBase
    {
        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);
            ManyAssets.Report();
            Controller.Stop();
            bool city = mode == LoadMode.NewGame || mode == LoadMode.LoadGame || mode == LoadMode.NewGameFromScenario || mode == LoadMode.LoadScenario;
            if (city) Controller.Begin();
        }

        public override void OnLevelUnloading() { Controller.Stop(); base.OnLevelUnloading(); }

        public override void OnReleased() { Controller.Stop(); base.OnReleased(); }
    }

    /// <summary>The game calls this in its simulation. The first one also while it is paused.</summary>
    public class Ticks : ThreadingExtensionBase
    {
        public override void OnBeforeSimulationTick()
        {
            Scan s = Now;
            if (s != null) s.Tick();
        }

        public override void OnBeforeSimulationFrame()
        {
            Scan s = Now;
            if (s != null) s.Frame();
        }

        private static Scan Now { get { Controller c = Controller.Current; return ReferenceEquals(c, null) ? null : c.Scan; } }
    }
}
