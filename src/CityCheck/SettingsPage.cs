using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>The last page: what to look for, and how the mod behaves.</summary>
    public class SettingsPage : Page
    {
        private const float SwitchHigh = 27, HeadTop = 5 * SwitchHigh + 18, BoxesTop = HeadTop + 26, BoxHigh = 26, BoxSize = 16;
        private const int Left = 7;

        private readonly List<Action<Settings>> _refresh = new List<Action<Settings>>();

        public SettingsPage(Panel window, Controller controller, UiKit kit, UIPanel root) : base(window, controller, kit, root)
        {
            Switch(0, Text.WarnMissing, delegate { return Text.WarnMissingHelp; }, delegate(Settings s) { return s.WarnMissing; }, delegate(Settings s, bool on) { s.WarnMissing = on; });
            Switch(1, Text.CopyFirst, delegate { return Text.CopyFirstHelp; }, delegate(Settings s) { return s.CopyFirst; }, delegate(Settings s, bool on) { s.CopyFirst = on; });
            Switch(2, Text.Traffic, delegate { return Text.TrafficHelp; }, delegate(Settings s) { return s.Traffic; }, delegate(Settings s, bool on) { s.Traffic = on; });
            Switch(3, Text.Marks, delegate { return Text.MarksHelp; }, delegate(Settings s) { return s.Marks; }, delegate(Settings s, bool on) { s.Marks = on; });
            Switch(4, Text.ShowButton, ButtonHelp, delegate(Settings s) { return s.ShowButton || s.OpenKey == Shortcuts.Off; }, delegate(Settings s, bool on) { s.ShowButton = on; });
            Kit.Rule(root, 0, 5 * SwitchHigh + 6, Panel.Inner);
            Kit.Label(root, Text.LookFor, 15, true, UiKit.Light, 0, HeadTop, 200, 20, UIHorizontalAlignment.Left);
            for (int i = 0; i < Kinds.Count; i++) Box((Kind)i, i < Left ? 0 : Panel.Inner / 2 + 4, BoxesTop + i % Left * BoxHigh);
        }

        private string ButtonHelp()
        {
            string key = Controller.Settings.OpenKey;
            return key == Shortcuts.Off ? Text.ShowButtonNoKeyHelp : string.Format(Text.ShowButtonHelp, key);
        }

        private void Switch(int row, string title, Func<string> help, Func<Settings, bool> get, Action<Settings, bool> set)
        {
            const float tall = 24, knob = 12;
            // The whole line can be clicked.
            UIButton b = Kit.Button(Root, "", 12, 0, row * SwitchHigh, Panel.Inner, tall, delegate { Controller.Change(delegate(Settings s) { set(s, !get(s)); }); });
            UiKit.ShowIcon(b, "");
            Kit.Label(b, title, 14, false, UiKit.Light, 0, 0, Panel.Inner - UiKit.PillWidth - 10, tall, UIHorizontalAlignment.Left);
            const float left = Panel.Inner - UiKit.PillWidth, top = (tall - UiKit.PillHeight) / 2, inset = (UiKit.PillHeight - knob) / 2;
            UISlicedSprite pill = Kit.Shape(b, UiKit.Pill, UiKit.Chosen, left, top, UiKit.PillWidth, UiKit.PillHeight);
            UISlicedSprite dot = Kit.Shape(b, UiKit.Dot, UiKit.Soft, left + inset, top + inset, knob, knob);
            _refresh.Add(delegate(Settings s)
            {
                bool on = get(s);
                UiKit.Paint(pill, on ? UiKit.Accent : UiKit.Chosen);
                UiKit.Paint(dot, on ? UiKit.Ground : UiKit.Soft);
                Kit.Put(dot, on ? Panel.Inner - inset - knob : left + inset, top + inset, knob, knob);
            });
            Window.Explain(b, help);
        }

        private void Box(Kind k, float x, float y)
        {
            const float wide = Panel.Inner / 2 - 4, top = (BoxHigh - BoxSize) / 2, icon = (BoxSize - UiKit.IconSize) / 2;
            UIButton b = Kit.Button(Root, "", 12, x, y, wide, BoxHigh, delegate { Controller.Change(delegate(Settings s) { s.SetCheck(k, !s.Checks(k)); }); });
            UiKit.ShowIcon(b, "");
            UISlicedSprite box = Kit.Shape(b, UiKit.Thin, UiKit.Line, 0, top, BoxSize, BoxSize);
            UISlicedSprite check = Kit.Shape(b, UiKit.Check, UiKit.Ground, icon, top + icon, UiKit.IconSize, UiKit.IconSize);
            UILabel name = Kit.Label(b, Text.Kinds[(int)k], 13, false, UiKit.Light, BoxSize + 9, 0, wide - BoxSize - 9, BoxHigh, UIHorizontalAlignment.Left);
            bool over = false;
            Action<Settings> show = delegate(Settings s)
            {
                bool on = s.Checks(k);
                box.spriteName = on ? UiKit.Box : UiKit.Thin;
                UiKit.Paint(box, on ? UiKit.Accent : over ? UiKit.Soft : UiKit.Line);
                check.isVisible = on;
                name.textColor = on || over ? UiKit.Light : UiKit.Soft;
            };
            _refresh.Add(show);
            b.eventMouseEnter += delegate { over = true; show(Controller.Settings); };
            b.eventMouseLeave += delegate { over = false; show(Controller.Settings); };
            Window.Explain(b, delegate { return Text.KindsHelp[(int)k]; });
        }

        public override void Refresh() { foreach (Action<Settings> show in _refresh) show(Controller.Settings); }

        public override string Help { get { return Text.SettingsHelp; } }

        public override Main Main
        {
            get
            {
                bool already = Controller.Settings.IsRecommended;
                return new Main { Text = Text.Reset, Help = already ? Text.AlreadyRecommended : Text.ResetHelp, Enabled = !already, Click = delegate { Controller.Change(delegate(Settings s) { s.Reset(); }); } };
            }
        }
    }
}
