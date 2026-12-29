using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>The page about one thing: point at it on the map or write its number, and read all there is to tell about it.</summary>
    public class InspectPage : Page
    {
        private const float FindHigh = 28, FindWide = 240, ActTop = 94, ListTop = 132, LineHigh = 22, ValueLeft = 96, RedrawTop = 338, Every = 0.5f;
        private const int Lines = 9;

        /// <summary>One line on the page. A long value takes several.</summary>
        private class Row { public string Label, Value; public InstanceID Link; }

        private class Line
        {
            public Row Row;
            public UILabel Label, Value;
            public UIButton Button;
            public UISlicedSprite Arrow;
        }

        private readonly UIButton[] _kinds = new UIButton[Text.FindKinds.Length];
        private readonly UITextField _number;
        private readonly UILabel _name, _what, _hint;
        private readonly UIPanel _acts, _area;
        private readonly UIButton _refresh, _remove;
        private readonly Line[] _lines = new Line[Lines];
        private readonly List<Row> _rows = new List<Row>();
        private readonly Scroller _list;
        private Place _shown;
        private string _whyNot;
        private float _next;

        public InspectPage(Panel window, Controller controller, UiKit kit, UIPanel root) : base(window, controller, kit, root)
        {
            Kit.Shape(root, UiKit.Thin, UiKit.Line, 0, 0, FindWide, FindHigh);
            float words = 0, left = 2;
            foreach (string kind in Text.FindKinds) words += Kit.Measure(kind, 13, false);
            float around = (FindWide - 4 - words) / _kinds.Length;
            for (int i = 0; i < _kinds.Length; i++)
            {
                int mine = i;
                float wide = Kit.Measure(Text.FindKinds[i], 13, false) + around;
                _kinds[i] = Kit.Button(root, Text.FindKinds[i], 13, left, 2, wide, FindHigh - 4, delegate { View.Find = mine; Refresh(); });
                Window.Explain(_kinds[i], delegate { return Text.FindHelp; });
                left += wide;
            }
            _number = Kit.Field(root, Text.FindNumber, 13, FindWide + 8, 0, Panel.Inner - FindWide - 8, FindHigh, Find);
            Window.Explain(_number, delegate { return Text.FindHelp; });
            Kit.Rule(root, 0, FindHigh + 9, Panel.Inner);

            _hint = Kit.Label(root, "", 13.5f, false, UiKit.Soft, 0, 48, Panel.Inner, 60, UIHorizontalAlignment.Left);
            _name = Kit.Label(root, "", 15, true, UiKit.Light, 0, 46, Panel.Inner, 22, UIHorizontalAlignment.Left);
            _what = Kit.Label(root, "", 12.5f, false, UiKit.Soft, 0, 67, Panel.Inner, 18, UIHorizontalAlignment.Left);
            _acts = Kit.Area(root, 0, ActTop, Panel.Inner, 26);
            const float each = (Panel.Inner - 16) / 3;
            Window.Explain(Kit.Framed(_acts, Text.Show, 13, 0, 0, each, 26, Controller.ShowInspected), delegate { return Text.ShowHelp; });
            _refresh = Kit.Framed(_acts, Text.Refresh, 13, each + 8, 0, each, 26, delegate { if (CanRefresh) Controller.RefreshInspected(); });
            Window.Explain(_refresh, delegate { return CanRefresh ? Text.RefreshHelp : Text.NoRefreshHelp; });
            _remove = Kit.Framed(_acts, Text.Remove, 13, 2 * each + 16, 0, each, 26, delegate { if (_whyNot == null) Controller.RemoveInspected(); });
            Window.Explain(_remove, delegate { return _whyNot ?? Text.DeleteHelp; });

            _area = Kit.Area(root, 0, ListTop, Panel.Inner, Lines * LineHigh);
            for (int i = 0; i < Lines; i++) _lines[i] = MakeLine(i * LineHigh);
            _list = new Scroller(Kit, _area, Panel.Inner, LineHigh, Lines, 3, ShowRows);
            float redraw = Kit.Measure(Text.RedrawAll, 13, false) + 20;
            Window.Explain(Kit.Button(root, Text.RedrawAll, 13, -10, RedrawTop, redraw, 24, Controller.RedrawAll), delegate { return Text.RedrawAllHelp; });
        }

        private Line MakeLine(float y)
        {
            Line l = new Line();
            l.Label = Kit.Label(_area, "", 12.5f, false, UiKit.Soft, 0, y, ValueLeft - 4, LineHigh, UIHorizontalAlignment.Left);
            l.Button = Kit.Button(_area, "", 12, ValueLeft - 8, y, Panel.Inner - ValueLeft + 8, LineHigh, delegate { if (l.Row != null && !l.Row.Link.IsEmpty) Controller.Inspect(l.Row.Link, true); });
            l.Value = Kit.Label(l.Button, "", 12.5f, false, UiKit.Light, 8, 0, Panel.Inner - ValueLeft, LineHigh, UIHorizontalAlignment.Left);
            l.Arrow = Kit.Shape(l.Button, UiKit.Next, UiKit.Faint, Panel.Inner - ValueLeft + 8 - 20, (LineHigh - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            return l;
        }

        private Place Inspected { get { return View.Inspected; } }

        private bool CanRefresh { get { return Inspected != null && Fixes.CanRefresh(Inspected.Id); } }

        private void Find(string text)
        {
            int number;
            if (int.TryParse(text, out number)) Controller.Find(View.Find, number);
        }

        public override void Refresh()
        {
            for (int i = 0; i < _kinds.Length; i++) UiKit.Choose(_kinds[i], View.Find == i);
            Place p = Inspected;
            bool any = p != null, there = any && !Findings.IsGone(p);
            _name.isVisible = _what.isVisible = any;
            _acts.isVisible = _area.isVisible = there;
            _hint.isVisible = !there;
            if (!there) { _hint.text = any ? Text.Gone : Text.NothingChosen; Kit.Put(_hint, 0, any ? ActTop : 48, Panel.Inner, 60); }
            if (any)
            {
                if (there) p.Label = Names.Alone(p.Id);
                _name.text = Kit.Fit(p.Label ?? Text.UnknownAsset, 15, true, Panel.Inner);
                _what.text = Names.Number(p.Id);
            }
            if (!there) { _shown = p; return; }
            // A number that was written for something else would only confuse.
            if (p != _shown && _number.text.Length > 0 && _number.text != p.Id.Index.ToString()) _number.text = "";
            _whyNot = Fixes.WhyNot(p.Id);
            Dim(_refresh, !CanRefresh);
            Dim(_remove, _whyNot != null);
            Read(p != _shown);
            _shown = p;
        }

        /// <summary>A button that can't be used now can still be pointed at, to see why.</summary>
        private static void Dim(UIButton b, bool dim)
        {
            UiKit.Ink(b, dim ? UiKit.Faint : UiKit.Light);
            if (dim) b.hoveredTextColor = b.pressedTextColor = UiKit.Faint;
        }

        /// <summary>Asks the city again, because cars move and roads change while the page is open.</summary>
        /// <param name="top">True when it is about something else than before.</param>
        private void Read(bool top)
        {
            _next = Time.realtimeSinceStartup + Every;
            _rows.Clear();
            foreach (Fact f in Facts.About(Inspected.Id) ?? new List<Fact>())
            {
                if (!f.Link.IsEmpty) { _rows.Add(new Row { Label = f.Label, Value = f.Value, Link = f.Link }); continue; }
                string label = f.Label;
                foreach (string line in Kit.Break(f.Value, 12.5f, Panel.Inner - ValueLeft)) { _rows.Add(new Row { Label = label, Value = line }); label = ""; }
            }
            _list.Show(_rows.Count, Lines, top);
        }

        private void ShowRows()
        {
            for (int i = 0; i < Lines; i++)
            {
                Line l = _lines[i];
                int at = _list.First + i;
                Row r = l.Row = at < _rows.Count ? _rows[at] : null;
                l.Label.isVisible = l.Button.isVisible = r != null;
                if (r == null) continue;
                bool leads = !r.Link.IsEmpty;
                l.Label.text = Kit.Fit(r.Label, 12.5f, false, ValueLeft - 8);
                l.Value.text = Kit.Fit(r.Value, 12.5f, false, Panel.Inner - ValueLeft - (leads ? 16 : 0));
                l.Arrow.isVisible = leads;
                l.Button.hoveredBgSprite = l.Button.pressedBgSprite = leads ? UiKit.Box : "";
            }
        }

        public override void Tick()
        {
            _list.Tick();
            if (Inspected == null || Time.realtimeSinceStartup < _next) return;
            _next = Time.realtimeSinceStartup + Every;
            if (!Findings.IsGone(Inspected)) Read(false);
            else if (_area.isVisible) Window.Refresh();
        }

        public override string Help { get { return Controller.IsPointing || Inspected == null || Findings.IsGone(Inspected) ? Text.PointHelp : Text.InspectHelp; } }

        public override Main Main
        {
            get
            {
                Main asking = Asking;
                if (asking != null) return asking;
                return Controller.IsPointing ? new Main { Text = Text.StopPointing, Help = Text.StopHelp, Click = Controller.StopPointing } : new Main { Text = Text.Point, Help = Text.PointHelp, Click = Controller.StartPointing };
            }
        }
    }
}
