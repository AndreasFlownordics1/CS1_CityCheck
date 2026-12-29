using System;
using System.Collections.Generic;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>The first page: what is wrong in the city, one line for each kind of problem, and behind each line the list of them.</summary>
    public class CheckPage : Page
    {
        // All kinds
        private const float RuleTop = 29, LinesTop = 38, LineHigh = 25;
        // One kind
        private const float MoreTop = 30, MoreSize = 12.5f, PositionSize = 13, ItemHigh = 36, ActWide = 84, NameLeft = 10;
        private const int MostItems = 9, Notch = 2;

        private class Line
        {
            public Kind Kind;
            public UIButton Button;
            public UISlicedSprite Dot, Fine, Arrow;
            public UILabel Name, Count;
        }

        private class Item
        {
            public Place Place;
            public UIButton Button, Act;
            public UILabel Name, Detail;
            public UISlicedSprite Done;
        }

        private readonly UIPanel _all, _one, _area;
        private readonly Line[] _lines = new Line[Kinds.Count];
        private readonly Item[] _items = new Item[MostItems];
        private readonly Scroller _list;
        private UILabel _state, _title, _more, _position;
        private UIButton _report, _before, _next;
        private UISlicedSprite _progress, _rule;
        private Kind? _shown;

        public CheckPage(Panel window, Controller controller, UiKit kit, UIPanel root) : base(window, controller, kit, root)
        {
            _all = Kit.Area(root, 0, 0, Panel.Inner, Panel.Room);
            _one = Kit.Area(root, 0, 0, Panel.Inner, Panel.Room);
            BuildAll();
            BuildOne();
            _area = Kit.Area(_one, 0, 0, Panel.Inner, MostItems * ItemHigh);
            for (int i = 0; i < MostItems; i++) _items[i] = MakeItem(i * ItemHigh);
            _list = new Scroller(Kit, _area, Panel.Inner, ItemHigh, MostItems, Notch, ShowItems);
        }

        private Findings Found { get { return Controller.Findings; } }

        /// <summary>What is in the list that is open.</summary>
        private List<Place> Places { get { return Found[View.Open.Value]; } }

        // All kinds

        private void BuildAll()
        {
            float wide = Kit.Measure(Text.Report, 13, false) + 20;
            _state = Kit.Label(_all, "", 15, true, UiKit.Light, 0, 0, Panel.Inner - wide, 22, UIHorizontalAlignment.Left);
            _report = Kit.Button(_all, Text.Report, 13, Panel.Inner - wide + 10, -1, wide, 24, Controller.SaveReport);
            Window.Explain(_report, delegate { return Text.ReportHelp; });
            Kit.Rule(_all, 0, RuleTop, Panel.Inner);
            _progress = Kit.Shape(_all, UiKit.Bar, UiKit.Accent, 0, RuleTop - 0.5f, 1, 2);
            for (int i = 0; i < _lines.Length; i++) _lines[i] = MakeLine(LinesTop + i * LineHigh);
        }

        private Line MakeLine(float y)
        {
            Line l = new Line();
            // Its background reaches out to both sides, so the names stay in line with everything else.
            l.Button = Kit.Button(_all, "", 12, -8, y, Panel.Inner + 16, LineHigh, delegate { if (Opens(l.Kind)) Controller.OpenKind(l.Kind); });
            l.Dot = Kit.Shape(l.Button, UiKit.Dot, UiKit.Accent, 10, (LineHigh - 7) / 2, 7, 7);
            l.Fine = Kit.Shape(l.Button, UiKit.Check, UiKit.Faint, 1.5f, (LineHigh - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            l.Name = Kit.Label(l.Button, "", 14, false, UiKit.Light, 30, 0, 200, LineHigh, UIHorizontalAlignment.Left);
            l.Count = Kit.Label(l.Button, "", 13.5f, false, UiKit.Light, Panel.Inner + 16 - 128, 0, 100, LineHigh, UIHorizontalAlignment.Right);
            l.Arrow = Kit.Shape(l.Button, UiKit.Next, UiKit.Faint, Panel.Inner + 16 - 26, (LineHigh - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            Window.Explain(l.Button, delegate { return About(l.Kind); });
            return l;
        }

        private bool Opens(Kind k) { return Controller.Settings.Checks(k) && Found[k].Count > 0; }

        private string About(Kind k)
        {
            if (!Controller.Settings.Checks(k)) return Text.TurnedOff;
            if (!Found.HasFailed(k)) return Text.KindsHelp[(int)k];
            return Kinds.NeedsTraffic(k) && Found.Report.Frames < Scan.LeastFrames ? Text.TooSlow : Text.NotPossible;
        }

        /// <summary>What there is to look at comes first, and what is turned off last.</summary>
        private int Rank(Kind k)
        {
            if (!Controller.Settings.Checks(k)) return 4;
            if (Found.Left(k) > 0) return 0;
            return Found.HasFailed(k) ? 1 : Found[k].Count > 0 ? 2 : 3;
        }

        private void ShowAll()
        {
            _report.isVisible = !Controller.IsChecking && (Found.Report != null || Found.Problems(Controller.Settings) > 0);
            List<Kind> order = new List<Kind>();
            for (int rank = 0; rank <= 4; rank++) for (int i = 0; i < Kinds.Count; i++) if (Rank((Kind)i) == rank) order.Add((Kind)i);
            for (int i = 0; i < _lines.Length; i++) Fill(_lines[i], order[i]);
            ShowState();
        }

        private void Fill(Line l, Kind k)
        {
            l.Kind = k;
            int rank = Rank(k), left = Found.Left(k);
            bool opens = Opens(k), known = Found.IsKnown(k);
            l.Name.text = Text.Kinds[(int)k];
            l.Name.textColor = rank == 0 ? UiKit.Light : rank == 4 ? UiKit.Faint : UiKit.Soft;
            l.Count.text = rank == 4 ? Text.Off : rank == 1 ? Text.Failed : rank == 2 ? Text.AllFixed : rank == 0 ? Text.Large(left) : "";
            l.Count.textColor = rank == 0 ? UiKit.Light : rank == 4 ? UiKit.Faint : UiKit.Soft;
            l.Dot.isVisible = rank < 2;
            UiKit.Paint(l.Dot, rank == 0 && Found.IsGrave(k) ? UiKit.Accent : UiKit.Soft);
            l.Fine.isVisible = known && (rank == 2 || rank == 3);
            l.Arrow.isVisible = opens;
            // A line without a list is only there to be read.
            l.Button.hoveredBgSprite = l.Button.pressedBgSprite = opens ? UiKit.Box : "";
        }

        private void ShowState()
        {
            _state.text = Controller.State;
            bool runs = Controller.IsChecking;
            _progress.isVisible = runs;
            if (runs) Kit.Put(_progress, 0, RuleTop - 0.5f, Mathf.Max(1f, Panel.Inner * Controller.Progress), 2);
        }

        // One kind

        private void BuildOne()
        {
            Window.Explain(Kit.IconButton(_one, UiKit.Back, -6, 0, delegate { Controller.OpenKind(null); }), delegate { return Text.Back; });
            _title = Kit.Label(_one, "", 15, true, UiKit.Light, 24, 0, 230, 24, UIHorizontalAlignment.Left);
            _before = Kit.IconButton(_one, UiKit.Before, 0, 0, delegate { Step(-1); });
            _position = Kit.Label(_one, "", PositionSize, false, UiKit.Soft, 0, 0, 64, 24, UIHorizontalAlignment.Center);
            _next = Kit.IconButton(_one, UiKit.Next, Panel.Inner - 17, 0, delegate { Step(1); });
            Window.Explain(_before, delegate { return Text.Previous; });
            Window.Explain(_next, delegate { return Text.Next; });
            _more = Kit.Label(_one, "", MoreSize, false, UiKit.Soft, 0, MoreTop, Panel.Inner, 80, UIHorizontalAlignment.Left);
            _rule = Kit.Rule(_one, 0, 100, Panel.Inner);
        }

        private Item MakeItem(float y)
        {
            Item t = new Item();
            t.Button = Kit.Button(_area, "", 12, 0, y, Panel.Inner, ItemHigh - 2, delegate { Controller.Choose(t.Place); });
            t.Name = Kit.Label(t.Button, "", 13.5f, false, UiKit.Light, NameLeft, 1, Panel.Inner - 2 * NameLeft, 18, UIHorizontalAlignment.Left);
            t.Detail = Kit.Label(t.Button, "", 12, false, UiKit.Soft, NameLeft, 17, Panel.Inner - 2 * NameLeft, 16, UIHorizontalAlignment.Left);
            t.Done = Kit.Shape(t.Button, UiKit.Check, UiKit.Faint, Panel.Inner - NameLeft - 18, (ItemHigh - 2 - UiKit.IconSize) / 2, UiKit.IconSize, UiKit.IconSize);
            t.Act = Kit.Framed(t.Button, "", 12.5f, Panel.Inner - ActWide - 6, 5, ActWide, 24, delegate { Controller.Act(t.Place); });
            UiKit.Fill(t.Act);
            Window.Explain(t.Button, delegate { return About(t.Place); });
            Window.Explain(t.Act, delegate { return AboutAct(t.Place); });
            return t;
        }

        private void ShowOne(Kind k)
        {
            _title.text = Text.Kinds[(int)k];
            _more.text = Text.KindsMore[(int)k];
            float top = MoreTop + Kit.MeasureHigh(_more.text, MoreSize, Panel.Inner) + 8;
            Kit.Put(_rule, 0, top, Panel.Inner, 1);
            _rule.height = Mathf.Max(1f, Mathf.Round(Kit.Scale * 0.6f));
            top += 8;
            Kit.Put(_area, 0, top, Panel.Inner, Panel.Room - top);
            bool other = _shown != k;
            _shown = k;
            List<Place> places = Places;
            _list.Show(places.Count, Mathf.Min(MostItems, Mathf.FloorToInt((Panel.Room - top + 2) / ItemHigh)), other);
            int at = View.Chosen == null ? -1 : places.IndexOf(View.Chosen);
            if (at >= 0) _list.See(at);
            string count = Text.Large(places.Count);
            // Room for the last one, so the arrows stay where they are while the player goes through the list.
            float wide = Mathf.Max(64, Kit.Measure(string.Format(Text.Position, count, count), PositionSize, false) + 10);
            Kit.PutText(_position, Panel.Inner - 14 - wide, 0, wide, 24);
            Kit.Put(_before, Panel.Inner - 35 - wide, 0, UiKit.IconSize, UiKit.IconSize);
            _position.text = at < 0 ? count : string.Format(Text.Position, Text.Large(at + 1), count);
            _before.isVisible = _next.isVisible = places.Count > 1;
        }

        private void ShowItems()
        {
            List<Place> places = Places;
            for (int i = 0; i < _items.Length; i++)
            {
                int at = _list.First + i;
                Fill(_items[i], i < _list.Rows && at < places.Count ? places[at] : null);
            }
        }

        private void Fill(Item t, Place p)
        {
            t.Place = p;
            t.Button.isVisible = p != null;
            if (p == null) return;
            bool chosen = p == View.Chosen, gone = Findings.IsGone(p), acts = chosen && Controller.CanAct(p);
            UiKit.Choose(t.Button, chosen);
            t.Act.isVisible = acts;
            if (acts) t.Act.text = p.Fixed ? Text.Undo : View.Open == Kind.Restless ? Text.Hold : Text.Remove;
            t.Done.isVisible = p.Fixed && !acts;
            float wide = Panel.Inner - 2 * NameLeft - (acts ? ActWide : p.Fixed ? 20 : 0);
            t.Name.text = Kit.Fit(Label(p, gone), 13.5f, false, wide);
            t.Detail.text = Kit.Fit(Detail(p, gone), 12, false, wide);
            t.Name.textColor = p.Fixed || gone ? UiKit.Soft : UiKit.Light;
            t.Detail.textColor = p.Fixed || gone ? UiKit.Faint : UiKit.Soft;
        }

        /// <summary>The name is kept, because it is gone together with the thing.</summary>
        private static string Label(Place p, bool gone)
        {
            if (p.Label == null && !gone && !p.Fixed) p.Label = Names.Of(p);
            return p.Label ?? string.Format(Text.Nameless, p.Id.Index);
        }

        private string Detail(Place p, bool gone)
        {
            if (p.Fixed) return View.Open == Kind.Restless ? Text.Held : Text.Removed;
            return gone ? Text.Gone : Names.Detail(p);
        }

        private string About(Place p)
        {
            if (p == null) return Help;
            if (p.Help != null) return p.Help;
            if (View.Open == Kind.Error) return Names.Of(p);
            if (p == View.Chosen && p.Spots != null && p.Spots.Count > 1) return string.Format(Text.MorePlaces, View.Spot + 1, p.Spots.Count);
            return p.HasSpot ? Text.ListHelp : Text.NoPlaceHelp;
        }

        private string AboutAct(Place p)
        {
            if (p == null) return Help;
            if (p.Fixed) return Text.UndoHelp;
            return Controller.Repairs.About(View.Open == Kind.Restless ? Text.HoldHelp : Text.RemoveHelp, Fixes.CanUndo(View.Open.Value, p));
        }

        private void Step(int by)
        {
            List<Place> places = Places;
            if (places.Count == 0) return;
            int at = View.Chosen == null ? -1 : places.IndexOf(View.Chosen);
            Controller.Choose(places[at < 0 ? (by > 0 ? 0 : places.Count - 1) : (at + by + places.Count) % places.Count]);
        }

        // For the window

        public override void Refresh()
        {
            if (View.Open != null && !Opens(View.Open.Value)) { View.Open = null; View.Chosen = null; }
            _all.isVisible = View.Open == null;
            _one.isVisible = View.Open != null;
            if (View.Open == null) { _shown = null; ShowAll(); }
            else ShowOne(View.Open.Value);
        }

        public override void Tick()
        {
            if (View.Open != null) _list.Tick();
            else if (Controller.IsChecking) ShowState();
        }

        public override string Help
        {
            get
            {
                if (View.Open != null) return View.Open == Kind.Error ? Text.ErrorsHelp : Text.ListHelp;
                if (Found.Problems(Controller.Settings) > 0) return Text.CheckPageHelp;
                return CheckHelp;
            }
        }

        private string CheckHelp { get { return Controller.Settings.Traffic ? Text.CheckRunsHelp : Text.CheckHelp; } }

        public override Main Main
        {
            get
            {
                if (Controller.IsChecking) return new Main { Text = Text.Cancel, Help = Text.CancelHelp, Click = Controller.CancelCheck };
                Main asking = Asking;
                if (asking != null) return asking;
                if (View.Open == Kind.Missing || View.Open == Kind.Error) return Report;
                if (View.Open != null)
                {
                    Kind k = View.Open.Value;
                    List<Place> todo = Controller.ToFix(k), done = Controller.ToUndo(k);
                    if (todo.Count > 0)
                    {
                        bool hold = k == Kind.Restless;
                        // With only one of them it is the same as the button beside it.
                        if (todo.Count == 1) return new Main { Text = hold ? Text.Hold : Text.Remove, Help = AboutAct(todo[0]), Click = delegate { Controller.Act(todo[0]); } };
                        return new Main { Text = string.Format(hold ? Text.HoldAll : Text.RemoveAll, Text.Large(todo.Count)), Help = hold ? Text.HoldAllHelp : Text.RemoveAllHelp, Click = delegate { Controller.FixAll(k); } };
                    }
                    if (done.Count == 1) return new Main { Text = Text.Undo, Help = Text.UndoHelp, Click = delegate { Controller.Act(done[0]); } };
                    if (done.Count > 1) return new Main { Text = string.Format(Text.UndoAll, Text.Large(done.Count)), Help = Text.UndoAllHelp, Click = delegate { Controller.UndoAll(k); } };
                }
                return new Main { Text = Found.Report == null ? Text.Check : Text.CheckAgain, Help = CheckHelp, Click = Controller.CheckCity };
            }
        }
    }
}
