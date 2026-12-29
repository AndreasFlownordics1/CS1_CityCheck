using System;
using System.IO;
using ColossalFramework.IO;
using ColossalFramework.UI;
using ICities;

namespace CS1CityCheck
{
    /// <summary>The page in the game's own options. It works both in the main menu and in a city.</summary>
    public static class OptionsPage
    {
        public static void Build(UIHelperBase helper)
        {
            Settings now = Controller.Current != null ? Controller.Current.Settings : Settings.Load(Controller.FilePath, Mod.Log);
            UIHelperBase keys = helper.AddGroup(Text.OptionsKeys);
            keys.AddDropdown(Text.OptionsOpen, Shortcuts.Open, Math.Max(0, Array.IndexOf(Shortcuts.Open, now.OpenKey)), delegate(int i) { Edit(delegate(Settings s) { s.OpenKey = Shortcuts.Open[i]; }); });
            keys.AddDropdown(Text.OptionsPoint, Shortcuts.Point, Math.Max(0, Array.IndexOf(Shortcuts.Point, now.PointKey)), delegate(int i) { Edit(delegate(Settings s) { s.PointKey = Shortcuts.Point[i]; }); });
            UIHelperBase reset = helper.AddGroup(Text.OptionsReset);
            reset.AddButton(Text.OptionsResetAll, delegate { Edit(delegate(Settings s) { s.Reset(); }); });
            if (!ObjectSettings.Any) return;
            UIButton aside = null;
            aside = helper.AddGroup(Text.OptionsObjects).AddButton(Text.OptionsObjectsReset, delegate
            {
                string said = Text.OptionsObjectsDone;
                try { ObjectSettings.PutAside(); }
                catch (Exception e) { UnityEngine.Debug.LogError("[CS1_CityCheck] " + e); said = Text.OptionsObjectsFailed; }
                if (aside == null) return;
                aside.text = said;
                aside.isEnabled = false;
            }) as UIButton;
            if (aside != null) aside.tooltip = Text.OptionsObjectsHelp;
        }

        private static void Edit(Action<Settings> change)
        {
            if (Controller.Current != null) { Controller.Current.Change(change); return; }
            Settings s = Settings.Load(Controller.FilePath, Mod.Log);
            change(s);
            try { s.Save(Controller.FilePath); }
            catch (Exception e) { Mod.Log("Settings could not be saved. " + e); }
        }
    }

    /// <summary>
    /// The settings of Procedural Objects can be damaged, and then that mod no longer starts. Without them it makes new ones. The old files are
    /// only given another name, so nothing is lost.
    /// </summary>
    public static class ObjectSettings
    {
        private static readonly string[] Files = { "ProceduralObjectsSettings.cgs", "ProceduralObjects_KeyBindings.cfg" };

        private static string PathOf(string file) { return Path.Combine(DataLocation.localApplicationData, file); }

        public static bool Any { get { return Array.Exists(Files, delegate(string f) { return File.Exists(PathOf(f)); }); } }

        public static void PutAside()
        {
            string when = DateTime.Now.ToString("yyyyMMddHHmmss");
            foreach (string f in Files) if (File.Exists(PathOf(f))) File.Move(PathOf(f), PathOf(f) + "." + when + ".old");
        }
    }
}
