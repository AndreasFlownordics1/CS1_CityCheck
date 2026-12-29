using System;
using System.IO;
using System.Xml.Serialization;

namespace CS1CityCheck
{
    /// <summary>Everything the player can choose. A new object has the recommended choices.</summary>
    public class Settings
    {
        public const int CurrentVersion = 1;
        /// <summary>The shortcuts to choose between, with the recommended one first. The game uses none of them. Ctrl+0 and Ctrl+D are the ones of the old mods.</summary>
        public static readonly string[] OpenKeys = { "Ctrl+Shift+C", "Ctrl+Shift+E", "Alt+C", "Ctrl+0", "F2", NoKey }, PointKeys = { "Ctrl+Shift+I", "Ctrl+Shift+P", "Alt+I", "Ctrl+D", "F3", NoKey };
        public const string NoKey = "None";

        public int Version = CurrentVersion;

        /// <summary>The checks that are turned off, with one bit for each.</summary>
        public int Off = 0;
        /// <summary>Lets the city run for some seconds in a check, to see which routes fail and who is stuck.</summary>
        public bool Traffic = true;
        /// <summary>Marks what was found on the map while the window is open.</summary>
        public bool Marks = true;
        /// <summary>Saves the city under another name before something in it is changed.</summary>
        public bool CopyFirst = true;
        /// <summary>Opens the window when the game has left something out of the city.</summary>
        public bool WarnMissing = true;
        public bool ShowButton = true;

        public string OpenKey = OpenKeys[0];
        public string PointKey = PointKeys[0];
        public bool HasPosition;
        public float WindowX, WindowY;
        public bool HasButtonPosition;
        public float ButtonX, ButtonY;

        public bool Checks(Kind k) { return (Off & Kinds.Bit(k)) == 0; }

        public void SetCheck(Kind k, bool on) { Off = on ? Off & ~Kinds.Bit(k) : Off | Kinds.Bit(k); }

        /// <summary>True when there is nothing to go back to. Shortcuts and places on the screen do not count.</summary>
        public bool IsRecommended
        {
            get
            {
                Settings fresh = new Settings();
                return Off == fresh.Off && Traffic == fresh.Traffic && Marks == fresh.Marks && CopyFirst == fresh.CopyFirst && WarnMissing == fresh.WarnMissing && ShowButton == fresh.ShowButton;
            }
        }

        /// <summary>Back to the recommended choices. Shortcuts and places on the screen stay.</summary>
        public void Reset()
        {
            Settings fresh = new Settings();
            Off = fresh.Off; Traffic = fresh.Traffic; Marks = fresh.Marks; CopyFirst = fresh.CopyFirst; WarnMissing = fresh.WarnMissing; ShowButton = fresh.ShowButton;
        }

        /// <summary>Puts every choice back in range. A hand-edited or damaged file must not break anything.</summary>
        public void Repair()
        {
            Off &= (1 << Kinds.Count) - 1;
            if (Array.IndexOf(OpenKeys, OpenKey) < 0) OpenKey = OpenKeys[0];
            if (Array.IndexOf(PointKeys, PointKey) < 0) PointKey = PointKeys[0];
            if (!Finite(WindowX) || !Finite(WindowY)) { HasPosition = false; WindowX = WindowY = 0; }
            if (!Finite(ButtonX) || !Finite(ButtonY)) { HasButtonPosition = false; ButtonX = ButtonY = 0; }
            Version = CurrentVersion;
        }

        private static bool Finite(float v) { return !float.IsNaN(v) && !float.IsInfinity(v); }

        /// <summary>Reads the file. A damaged file is kept as .bad and the recommended choices are used.</summary>
        public static Settings Load(string path, Action<string> log)
        {
            // A crash between the two steps in Save leaves only the finished new file.
            if (!File.Exists(path) && File.Exists(path + ".new")) File.Move(path + ".new", path);
            if (!File.Exists(path)) return new Settings();
            try
            {
                using (StreamReader r = new StreamReader(path))
                {
                    Settings s = (Settings)new XmlSerializer(typeof(Settings)).Deserialize(r);
                    s.Repair();
                    return s;
                }
            }
            catch (Exception e)
            {
                log("Settings could not be read, using the recommended ones. " + e);
                try { File.Copy(path, path + ".bad", true); } catch (IOException x) { log(x.ToString()); }
                return new Settings();
            }
        }

        /// <summary>Writes a new file first and then swaps it in, so a crash cannot leave half a file.</summary>
        public void Save(string path)
        {
            string temp = path + ".new";
            using (StreamWriter w = new StreamWriter(temp)) new XmlSerializer(typeof(Settings)).Serialize(w, this);
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }
    }
}
