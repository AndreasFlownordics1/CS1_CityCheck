using UnityEngine;
using ColossalFramework.UI;

namespace CS1CityCheck
{
    /// <summary>The shortcuts the player can choose between, and whether they are pressed.</summary>
    public static class Shortcuts
    {
        public const string Off = Settings.NoKey;
        public static string[] Open { get { return Settings.OpenKeys; } }
        public static string[] Point { get { return Settings.PointKeys; } }

        /// <summary>True while the player types a name or answers a question.</summary>
        public static bool Typing { get { return UIView.HasInputFocus() || UIView.HasModalInput(); } }

        public static bool Pressed(string name)
        {
            switch (name)
            {
                case "Ctrl+Shift+C": return Input.GetKeyDown(KeyCode.C) && Ctrl && Shift;
                case "Ctrl+Shift+E": return Input.GetKeyDown(KeyCode.E) && Ctrl && Shift;
                case "Alt+C": return Input.GetKeyDown(KeyCode.C) && Alt && !Ctrl;
                case "Ctrl+0": return Input.GetKeyDown(KeyCode.Alpha0) && Ctrl && !Shift && !Alt;
                case "F2": return Input.GetKeyDown(KeyCode.F2);
                case "Ctrl+Shift+I": return Input.GetKeyDown(KeyCode.I) && Ctrl && Shift;
                case "Ctrl+Shift+P": return Input.GetKeyDown(KeyCode.P) && Ctrl && Shift;
                case "Alt+I": return Input.GetKeyDown(KeyCode.I) && Alt && !Ctrl;
                case "Ctrl+D": return Input.GetKeyDown(KeyCode.D) && Ctrl && !Shift && !Alt;
                case "F3": return Input.GetKeyDown(KeyCode.F3);
                default: return false;
            }
        }

        public static bool Ctrl { get { return Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl); } }
        private static bool Shift { get { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); } }
        private static bool Alt { get { return Input.GetKey(KeyCode.LeftAlt); } }
    }
}
