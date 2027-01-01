using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using ColossalFramework.UI;
using CS1CityCheck;
using ICities;
using UnityEngine;
using Input = CS1CityCheck.Input;

namespace Bench
{
    /// <summary>Uses the window the way a player would.</summary>
    public class WindowTest : ModTest
    {
        protected override IEnumerator Play()
        {
            MakeCity();
            City.StepsAlone = false;
            yield return StartMod();
            yield return OpenAndClose();
            yield return Pages();
            CheckHelps();
            yield return Fullness();
            yield return Lists();
            yield return Questions();
            yield return States();
            yield return Choices();
            yield return Options();
            yield return Move();
            yield return Resize();
            Speed();
        }

        private IEnumerator OpenAndClose()
        {
            Check(!IsOpen && Top.isVisible, "the window starts closed, with a button at the top");
            yield return Shoot("0 closed");
            yield return Click(Top);
            Check(IsOpen, "the button opens it");
            yield return Click(Top);
            Check(!IsOpen, "and closes it");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            Check(IsOpen, "the shortcut opens it");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            Check(!IsOpen, "and closes it");
            yield return Shortcut(KeyCode.C);
            Check(!IsOpen, "C alone does nothing");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            yield return Key(KeyCode.Escape);
            Check(!IsOpen, "Esc closes it");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            yield return Click(Icon(UiKit.Close));
            Check(!IsOpen, "the cross closes it");
            yield return Click(Top);
        }

        private IEnumerator Pages()
        {
            string[] only = { Text.StateNew, Text.NothingChosen, Text.LimitNames[0], Text.LookFor };
            for (int i = 0; i < 4; i++)
            {
                yield return Turn(i);
                string others = "";
                for (int k = 0; k < 4; k++) if (Reads(only[k]) != (k == i)) others += " " + only[k];
                Check(others == "", "one page at a time: " + Text.Pages[i] + others);
                CheckTexts("the page " + Text.Pages[i]);
                yield return PointAway();
                yield return Shoot("1 " + Text.Pages[i]);
            }
            yield return Click(Top);
            yield return Click(Top);
            Check(Reads(Text.LookFor), "it opens on the page the player saw last");
            yield return Turn(0);
            string bad = "";
            for (int i = 0; i < Kinds.Count; i++) if (!Reads(Text.Kinds[i])) bad += " " + Text.Kinds[i];
            Check(bad == "", "every kind has a line" + bad);
            yield return Point(Row(Text.Kinds[3]));
            Check(Help == Text.KindsHelp[3], "pointing at a line tells what it is: " + Help);
            yield return Click(Row(Text.Kinds[3]));
            Check(Mod.View.Open == null, "a line without anything behind it does not open");
            yield return Point(Large);
            Check(Help == Text.CheckRunsHelp, "the large button tells that the city will run: " + Help);
        }

        /// <summary>Tries everything that can be said at the bottom.</summary>
        private void CheckHelps()
        {
            UILabel help = null;
            foreach (UILabel l in All<UILabel>(Root)) if (Bottom(l)) help = l;
            List<string> texts = new List<string>();
            foreach (FieldInfo f in typeof(Text).GetFields())
                if (f.Name.EndsWith("Help") && f.FieldType == typeof(string) && !f.Name.StartsWith("Options")) texts.Add(string.Format((string)f.GetRawConstantValue(), f.Name == "LimitsCloseHelp" ? "transport lines" : "Ctrl+Shift+C"));
            foreach (string limit in Text.LimitHelp) texts.Add(string.Format(limit, "127.8"));
            texts.Add(Text.LimitElsewhere);
            texts.Add(string.Format(Text.MemoryShort, "0.9"));
            texts.AddRange(Text.KindsHelp);
            foreach (string part in Text.Parts) texts.Add(string.Format(Text.Broken, part));
            OldMods all = new OldMods();
            foreach (string old in new string[] { "BrokenNodeDetector", "NetworkDetective", "POAIDBOX" }) all.Notice(old);
            texts.Add(string.Format(Text.OldMods, all.Names));
            texts.Add(string.Format(Text.OldMod, "Procedural Objects AidBox"));
            texts.AddRange(new string[] { Text.TurnedOff, Text.DoneNothing + " " + Text.CopiedToo, Text.NotDeleted + " " + Text.CopiedToo, Text.NotPossible, Text.TooSlow, Text.Back, Text.Previous, Text.Next, Text.AlreadyRecommended, Text.CopyFailed, Text.DoneNothing, Text.NotDeleted, Text.Refreshed, Text.Redrawn, Text.ReportFailed,
                string.Format(Text.ReportDone, "CS1_CityCheck_Report.txt"), string.Format(Text.NotThere, 1234567), string.Format(Text.MorePlaces, 12, 1234), string.Format(Text.Deleted, "Road 12345"),
                string.Format(Text.DoneRemoved, "12,345") + " " + string.Format(Text.DoneSome, "1,234"), string.Format(Text.DoneHeld, "1") + " " + string.Format(Text.Copied, Repairs.NameOfCopy("New Copenhagen", DateTime.Now)) });
            foreach (string ask in new string[] { string.Format(Text.AskRemove, "12,345"), string.Format(Text.AskHold, "12,345"), Text.AskRemoveOne, Text.AskHoldOne, Text.RemoveHelp, Text.HoldHelp })
                foreach (string undo in new string[] { Text.AskUndo, Text.AskNoUndo }) texts.Add(ask + " " + Text.AskCopy + " " + undo);
            string cut = "";
            foreach (string t in texts) if (!Fits(help, t)) cut += "\n    " + t;
            Check(texts.Count > 95 && cut == "", "every one of " + texts.Count + " texts fits at the bottom" + cut);
        }

        /// <summary>A city that is close to a limit, and one where a mod has raised it.</summary>
        private IEnumerator Fullness()
        {
            CitizenManager people = CitizenManager.instance;
            Array32<CitizenUnit> own = people.m_units;
            int units = people.m_unitCount;
            yield return Turn(View.Limits);
            Check(Limits.Closest == null && Help == Text.LimitsPageHelp, "there is room enough at first: " + Help);
            Check(Reads(Text.Large(NetManager.instance.m_nodeCount) + " of 32,256"), "the numbers are those of the city");
            people.m_unitCount = 500000;
            yield return Turn(View.Limits);
            yield return Wait(0.7f);
            yield return PointAway();
            Check(Reads("500,000 of 524,287") && Help == string.Format(Text.LimitsCloseHelp, "homes and jobs"), "it tells what the city is close to: " + Help);
            CheckTexts("close to a limit");
            yield return Shoot("1 close to a limit");
            yield return Turn(View.Check);
            Check(Dots == 1, "a dot on the tab tells it from the other pages: " + Dots);
            // This is what More CitizenUnits does.
            people.m_units = new Array32<CitizenUnit>(1048576);
            people.m_unitCount = 500001;
            yield return Turn(View.Limits);
            yield return PointAway();
            Check(Reads("500,001 of 1,048,575") && Limits.Closest == null && Help == Text.LimitsPageHelp, "a mod that makes room for more counts: " + Help);
            yield return Turn(View.Check);
            Check(Dots == 0, "and then there is no dot");
            people.m_units = own;
            people.m_unitCount = units;
        }

        /// <summary>The dots among the names of the pages.</summary>
        private int Dots
        {
            get
            {
                int n = 0;
                UIComponent tabs = Button(Text.Pages[View.Limits]).parent;
                foreach (UISlicedSprite s in All<UISlicedSprite>(Root)) if (s.parent == tabs && s.spriteName == UiKit.Dot && s.isVisible) n++;
                return n;
            }
        }

        // The lists

        /// <summary>A report with something of every kind that a check can find. The roads and houses are those of the city.</summary>
        private Report Full(int loose)
        {
            Report r = new Report { Looked = (1 << Kinds.Count) - 1, Frames = 768, Milliseconds = 12f };
            RoadChecks roads = new RoadChecks(r);
            List<ushort> pieces = new List<ushort>(), nodes = new List<ushort>(), homes = new List<ushort>();
            for (int i = 1; i < Segments.Length; i++) if (Segments[i].m_flags != 0) pieces.Add((ushort)i);
            for (int i = 1; i < Nodes.Length; i++) if (Nodes[i].m_flags != 0) nodes.Add((ushort)i);
            for (int i = 1; i < Houses.Length; i++) if (Houses[i].m_flags != 0) homes.Add((ushort)i);
            r.Add(Kind.Restless, roads.Node(nodes[0], string.Format(Text.RestlessBy, 60)));
            r.Add(Kind.Broken, roads.Piece(pieces[0], Text.BrokenLanes));
            r.Add(Kind.Broken, roads.Node(nodes[1], Text.BrokenRoad));
            r.Add(Kind.CutOff, roads.Piece(pieces[1], string.Format(Text.NoWayAtAll, string.Format(Text.ManyBuildings, "1,234"))));
            r.Add(Kind.Apart, roads.Node(nodes[2], string.Format(Text.ApartBy, 12345)));
            foreach (ushort h in homes) r.Add(Kind.NoAccess, new Place { Id = new InstanceID { Building = h }, Built = Facts.Built(new InstanceID { Building = h }), At = Houses[h].m_position, Detail = Text.NoRoad });
            ushort line = City.Line(Stage.Lines[0], At(-300f, 5f), At(100f, 5f));
            r.Add(Kind.Line, new Place { Id = new InstanceID { TransportLine = line }, At = At(-300f, 5f), Detail = Text.LineOpen });
            r.Add(Kind.Route, new Place { Id = new InstanceID { Building = homes[0] }, Built = Facts.Built(new InstanceID { Building = homes[0] }), At = Houses[homes[0]].m_position, Detail = string.Format(Text.ManyTrips, 12) });
            r.Add(Kind.Stuck, new Place { Id = new InstanceID { Vehicle = 77 }, At = At(0f, 0f), Detail = string.Format(Text.StuckBy, 9) });
            foreach (ushort p in pieces) r.Add(Kind.Short, roads.Piece(p, string.Format(Text.ShortBy, "0.05")));
            r.Add(Kind.Double, roads.Piece(pieces[2], string.Format(Text.DoubleOf, 12345)));
            for (int i = 0; i < loose; i++) r.Add(Kind.Loose, roads.Node(nodes[i % nodes.Count], null));
            return r;
        }

        private IEnumerator Take(Report r)
        {
            Mod.Findings.Take(r);
            Mod.OpenKind(null);
            Mod.View.Chosen = null;
            return Frames(3);
        }

        private IEnumerator Lists()
        {
            yield return Take(Full(12345));
            CheckTexts("the overview with everything wrong");
            Check(Reads(string.Format(Text.StateMany, 11)) && Reads("12,345"), "the overview counts them");
            // What there is to look at comes first, and the worst of it on top.
            Check(Place(Row(Text.Kinds[2])).yMin < Place(Row(Text.Kinds[12])).yMin && Place(Row(Text.Kinds[12])).yMin < Place(Row(Text.Kinds[0])).yMin, "what is wrong is above what is fine");
            yield return PointAway();
            yield return Shoot("2 everything wrong");
            string bad = "";
            foreach (Kind k in new Kind[] { Kind.Restless, Kind.Broken, Kind.CutOff, Kind.Apart, Kind.NoAccess, Kind.Line, Kind.Route, Kind.Stuck, Kind.Short, Kind.Double, Kind.Loose })
            {
                yield return Click(Row(Text.Kinds[(int)k]));
                if (Mod.View.Open != k || !Reads(Text.KindsMore[(int)k])) bad += " " + k;
                CheckTexts("the list of " + k);
                if (k == Kind.Short || k == Kind.NoAccess) { yield return PointAway(); yield return Shoot("3 " + k); }
                yield return Click(Icon(UiKit.Back));
                if (Mod.View.Open != null) bad += " back from " + k;
            }
            Check(bad == "", "each line opens its own list, and the arrow goes back" + bad);

            // One of them on the map.
            yield return Click(Row(Text.Kinds[(int)Kind.NoAccess]));
            List<Place> homes = Mod.Findings[Kind.NoAccess];
            yield return Click(Row(Names.Of(homes[1])));
            Check(Mod.View.Chosen == homes[1] && Vector3.Distance(Stage.Flying.m_targetPosition, homes[1].At) < 1f, "a click on one moves the camera to it: " + Stage.Flying.m_targetPosition);
            Check(Reads(string.Format(Text.Position, 2, homes.Count)), "and tells which one it is");
            CheckTexts("one chosen");
            yield return Click(Icon(UiKit.Next));
            Check(Mod.View.Chosen == homes[2], "the arrow goes to the next");
            yield return Click(Icon(UiKit.Before));
            yield return Click(Icon(UiKit.Before));
            yield return Click(Icon(UiKit.Before));
            Check(Mod.View.Chosen == homes[homes.Count - 1], "and backwards from the first to the last");
            yield return PointAway();
            yield return Shoot("4 one chosen");
            yield return Click(Button(Text.Pages[0]));
            Check(Mod.View.Open == null, "a click on the page's own name goes back too");

            // A long list.
            yield return Click(Row(Text.Kinds[(int)Kind.Loose]));
            List<Place> loose = Mod.Findings[Kind.Loose];
            Check(Button(string.Format(Text.RemoveAll, "12,345")) == Large, "the large button removes all of them");
            yield return Point(Row(Names.Of(loose[0])));
            yield return Wheel(-1f);
            Check(Rows(loose)[0] == 2, "the wheel moves two rows: " + Rows(loose)[0]);
            yield return Wheel(1f);
            yield return Wheel(1f);
            Check(Rows(loose)[0] == 0, "and stops at the top");
            UISlicedSprite thumb = null;
            foreach (UISlicedSprite s in All<UISlicedSprite>(Root)) if (s.spriteName == UiKit.Slim && Place(s).height < 60f) thumb = s;
            yield return Point(thumb);
            yield return Press(true);
            Input.mousePosition += Vector3.down * 2000f;
            yield return Frames(2);
            yield return Press(false);
            List<int> seen = Rows(loose);
            Check(seen[seen.Count - 1] == loose.Count - 1, "the bar drags to the end: " + seen[seen.Count - 1]);
            yield return PointAway();
            yield return Shoot("5 the end of a long list");
            Mod.Choose(loose[6000]);
            yield return Frames(2);
            Check(Rows(loose).Contains(6000), "the chosen one is always in sight");
            CheckTexts("the middle of a long list");
            // Both rows can be read while the button stands beside them.
            UIButton act = Button(Text.Remove);
            Rect row = Place((UIComponent)act.parent), inside = Place(act);
            Check(row.Contains(inside.min) && row.Contains(inside.max), "the button is inside its row");
            yield return PointAway();
            yield return Shoot("6 one of many");
            Mod.OpenKind(null);
        }

        /// <summary>Which places are in sight, from the top. Two places can have the same name here, so the numbers come from the window's own list.</summary>
        private List<int> Rows(List<Place> places)
        {
            object panel = typeof(Controller).GetField("_panel", Hidden).GetValue(Mod);
            object page = ((Array)typeof(Panel).GetField("_pages", Hidden).GetValue(panel)).GetValue(0);
            Scroller list = (Scroller)typeof(CheckPage).GetField("_list", Hidden).GetValue(page);
            List<int> all = new List<int>();
            for (int i = 0; i < list.Rows && list.First + i < places.Count; i++) all.Add(list.First + i);
            return all;
        }

        private IEnumerator Questions()
        {
            City.StepsAlone = true;
            yield return Click(Row(Text.Kinds[(int)Kind.Short]));
            string all = string.Format(Text.RemoveAll, Mod.Findings[Kind.Short].Count);
            yield return Click(Button(all));
            Check(Has(Text.Cancel) && Large.text == Text.Remove && Help == string.Format(Text.AskRemove, Mod.Findings[Kind.Short].Count) + " " + Text.AskCopy + " " + Text.AskUndo, "a question with two answers: " + Help);
            CheckTexts("a question");
            yield return Point(Icon(UiKit.Back));
            Check(Help.StartsWith("Remove "), "the question stays while the mouse moves");
            yield return PointAway();
            yield return Shoot("7 a question");
            yield return Key(KeyCode.Escape);
            Check(IsOpen && Has(all), "Esc is no, and the window stays");
            yield return Click(Button(all));
            yield return Click(Button(Text.Cancel));
            Check(Has(all) && Mod.Message == null, "Cancel is no");
            yield return Click(Button(all));
            yield return Click(Large);
            Check(Large.text == Text.Copying && !Large.isEnabled && Mod.Repairs.Now == Repairs.Step.Copying, "yes saves a copy first");
            CheckTexts("while a copy is saved");
            yield return Shoot("8 saving a copy");
            yield return Copy(true);
            Check(Help.Contains("removed") || Help.Contains(Text.DoneNothing), "and then tells what was done: " + Help);
            CheckTexts("after the change");
            yield return PointAway();
            yield return Shoot("9 done");
            City.StepsAlone = false;
            // These are the city's own roads, and none of them is short. The mod looks again before it touches anything.
            Check(Help == Text.DoneNothing + " " + Text.CopiedToo, "nothing is removed that is not short: " + Help);
            yield return Turn(1);
            Check(Mod.Message == null, "another page has nothing more to tell about it");
            yield return Turn(0);
        }

        /// <summary>The headline in all its forms, and what the lines say when a check has not gone well.</summary>
        private IEnumerator States()
        {
            City.StepsAlone = true;
            Mod.OpenKind(null);
            SimulationManager.instance.SimulationPaused = false;
            yield return Frames(3);
            yield return Click(Large);
            for (int i = 0; i < 100 && !Mod.Scan.Watching; i++) yield return null;
            yield return Frames(3);
            string first = Mod.State;
            Check(first.StartsWith("Watching the traffic") && Reads(first) && Large.text == Text.Cancel, "the check tells what it does: " + first);
            CheckTexts("while it checks");
            yield return PointAway();
            yield return Shoot("10 watching");
            SimulationManager.instance.SimulationPaused = true;
            yield return Frames(3);
            Check(Reads(Text.StatePaused), "and that it waits for the city: " + Mod.State);
            CheckTexts("while the city is paused");
            yield return Click(Large);
            Check(!Mod.IsChecking && Reads(string.Format(Text.StateMany, 11)), "Cancel keeps what the last check found: " + Mod.State);
            SimulationManager.instance.SimulationPaused = false;
            City.StepsAlone = false;

            // The longest of them all.
            foreach (string state in new string[] { string.Format(Text.StateWatching, 15), string.Format(Text.StateNodes, 15), Text.StateLooking, Text.StatePaused, Text.StateFine, string.Format(Text.StateMany, 13), Text.StateFixed })
            {
                UILabel l = Label(Mod.State);
                Check(Fits(l, state), "there is room for the headline \"" + state + "\"");
            }
            Report r = new Report { Looked = (1 << Kinds.Count) - 1, Failed = 1 << (int)Kind.Broken | 1 << (int)Kind.Route | 1 << (int)Kind.Stuck, Frames = 100 };
            yield return Take(r);
            Check(Reads(Text.StateSome) && Reads(Text.Failed), "a check that fails is not fine: " + Mod.State);
            yield return Point(Row(Text.Kinds[(int)Kind.Route]));
            Check(Help == Text.TooSlow, "a city that stood still: " + Help);
            yield return Point(Row(Text.Kinds[(int)Kind.Broken]));
            Check(Help == Text.NotPossible, "a check that failed: " + Help);
            CheckTexts("checks that failed");
            yield return PointAway();
            yield return Shoot("11 not everything");
            yield return Take(new Report { Looked = (1 << Kinds.Count) - 1, Frames = 768 });
            Check(Reads(Text.StateFine), "nothing is wrong: " + Mod.State);
            yield return Shoot("12 nothing wrong");
            Report one = new Report { Looked = (1 << Kinds.Count) - 1, Frames = 768 };
            one.Add(Kind.Loose, new RoadChecks(one).Node(NodeAt(0f, 0f), null));
            one[Kind.Loose][0].Fixed = true;
            yield return Take(one);
            Check(Reads(Text.StateFixed) && Reads(Text.AllFixed), "all of it is done: " + Mod.State);
        }

        // Settings

        private IEnumerator Choices()
        {
            yield return Turn(3);
            string bad = "";
            Check(Now.IsRecommended && !Large.isEnabled, "the recommended settings are in use");
            Func<bool>[] get = { delegate { return Now.WarnMissing; }, delegate { return Now.CopyFirst; }, delegate { return Now.Traffic; }, delegate { return Now.Marks; }, delegate { return Now.ShowButton; } };
            string[] names = { Text.WarnMissing, Text.CopyFirst, Text.Traffic, Text.Marks, Text.ShowButton };
            for (int i = 0; i < 5; i++)
            {
                yield return Click(Row(names[i]));
                if (get[i]()) bad += " " + names[i];
                for (int k = 0; k < 5; k++) if (k != i && !get[k]()) bad += " " + names[i] + " changes " + names[k];
                if (i < 4) yield return Click(Row(names[i]));
            }
            Check(bad == "", "each switch changes its own setting" + bad);
            Check(!Top.isVisible && Large.isEnabled, "the button at the top is gone");
            yield return Click(Row(Text.ShowButton));
            Check(Top.isVisible && Now.IsRecommended, "and back");
            for (int i = 0; i < Kinds.Count; i++)
            {
                yield return Click(Row(Text.Kinds[i]));
                for (int k = 0; k < Kinds.Count; k++) if (Now.Checks((Kind)k) != (k != i)) bad += " " + (Kind)i + " changes " + (Kind)k;
                yield return Click(Row(Text.Kinds[i]));
            }
            Check(bad == "", "each box changes its own kind" + bad);
            CheckTexts("the settings");
            foreach (int off in new int[] { 1, 5, 9 }) yield return Click(Row(Text.Kinds[off]));
            yield return Click(Row(Text.Traffic));
            yield return PointAway();
            yield return Shoot("13 settings");
            yield return Wait(1.2f);
            CS1CityCheck.Settings saved = CS1CityCheck.Settings.Load(Controller.FilePath, delegate(string s) { Note(s); });
            Check(!saved.Traffic && !saved.Checks((Kind)1) && !saved.Checks((Kind)5) && !saved.Checks((Kind)9) && saved.Checks((Kind)2), "the choices are saved");
            yield return Take(Full(3));
            yield return Turn(0);
            Check(Reads(Text.Off), "a kind that is off says so");
            Check(Mod.Findings[Kind.Apart].Count == 1 && !Reads("Gaps between roads 1"), "what it has found before is not shown");
            yield return Click(Row(Text.Kinds[5]));
            Check(Mod.View.Open == null, "and does not open");
            yield return Point(Row(Text.Kinds[5]));
            Check(Help == Text.TurnedOff, "the help tells why: " + Help);
            CheckTexts("some kinds off");
            yield return PointAway();
            yield return Shoot("14 some off");
            yield return Turn(3);
            yield return Click(Large);
            Check(Now.IsRecommended && !Large.isEnabled && Now.Checks((Kind)5), "the large button starts over");
        }

        /// <summary>Stands in for the page the game makes for a mod in its options.</summary>
        private class Helper : UIHelperBase
        {
            public readonly List<string> Names = new List<string>();
            public readonly List<string[]> Choices = new List<string[]>();
            public readonly List<int> Chosen = new List<int>();
            public readonly List<OnDropdownSelectionChanged> Pick = new List<OnDropdownSelectionChanged>();
            public readonly Dictionary<string, OnButtonClicked> Press = new Dictionary<string, OnButtonClicked>();

            public UIHelperBase AddGroup(string text) { return this; }
            public object AddButton(string text, OnButtonClicked click) { Press[text] = click; return null; }
            public object AddSpace(int height) { return null; }
            public object AddCheckbox(string text, bool on, OnCheckChanged change) { return null; }
            public object AddSlider(string text, float min, float max, float step, float value, OnValueChanged change) { return null; }
            public object AddTextfield(string text, string value, OnTextChanged change, OnTextSubmitted submit) { return null; }

            public object AddDropdown(string text, string[] options, int chosen, OnDropdownSelectionChanged change)
            {
                Names.Add(text);
                Choices.Add(options);
                Chosen.Add(chosen);
                Pick.Add(change);
                return null;
            }
        }

        private IEnumerator Options()
        {
            Helper page = new Helper();
            OptionsPage.Build(page);
            string all = "";
            for (int i = 0; i < page.Names.Count; i++) all += page.Names[i] + " " + page.Choices[i][page.Chosen[i]] + ", ";
            Check(all == "Open the window Ctrl+Shift+C, Point at the map Ctrl+Shift+I, ", "the two shortcuts: " + all);
            Check(page.Press.Count == 1, "there is nothing about Procedural Objects without its files");
            int alt = Array.IndexOf(page.Choices[0], "Alt+C"), off = Array.IndexOf(page.Choices[0], Shortcuts.Off);
            page.Pick[0](alt);
            yield return Frames(2);
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            Check(IsOpen, "the old shortcut is free again");
            yield return Shortcut(KeyCode.LeftAlt, KeyCode.C);
            Check(!IsOpen, "and the new one works");
            page.Pick[0](off);
            yield return Frames(2);
            yield return Shortcut(KeyCode.LeftAlt, KeyCode.C);
            Check(!IsOpen && Top.isVisible, "none means none, and the button stays");
            Check(Top.tooltip == Text.OpenTipNoKey, "without a key in its tooltip");
            Mod.Change(delegate(CS1CityCheck.Settings s) { s.ShowButton = false; });
            Check(Top.isVisible, "it stays even when it is turned off, because it is the only way in");
            yield return Click(Top);
            yield return Turn(3);
            yield return Point(Row(Text.ShowButton));
            Check(Help == Text.ShowButtonNoKeyHelp, "and the settings tell why: " + Help);
            page.Pick[0](0);
            page.Press[Text.OptionsResetAll]();
            yield return Frames(2);
            Check(Now.IsRecommended && Now.OpenKey == "Ctrl+Shift+C", "the button starts over");
            Check(Top.tooltip == string.Format(Text.OpenTip, "Ctrl+Shift+C"), "with the key in the tooltip again");

            // The files of the old mod, when they are there.
            string file = Path.Combine(Path.GetDirectoryName(Controller.FilePath), "ProceduralObjectsSettings.cgs");
            File.WriteAllText(file, "old");
            page = new Helper();
            OptionsPage.Build(page);
            Check(page.Press.ContainsKey(Text.OptionsObjectsReset), "there is a button for the settings of Procedural Objects");
            page.Press[Text.OptionsObjectsReset]();
            string[] kept = Directory.GetFiles(Path.GetDirectoryName(file), "ProceduralObjectsSettings.cgs*");
            Check(!File.Exists(file) && kept.Length == 1 && File.ReadAllText(kept[0]) == "old", "the file is put aside and not lost");
        }

        // The place on the screen

        private IEnumerator Move()
        {
            yield return Turn(0);
            Vector2 screen = Stage.View.GetScreenResolution();
            Rect was = Place(Root);
            Check(Mathf.Abs(was.xMax - (screen.x - 20f)) < 1f && Mathf.Abs(was.yMin - 64f) < 1f, "the window starts at the top right: " + was);
            float unit = Stage.Camera.pixelHeight / 1080f;
            UIDragHandle header = Root.GetComponentInChildren<UIDragHandle>();
            CheckSharp("a new window", Root);
            CheckSharp("the button that opens it", UIView.Find(OpenButton.RootName));
            yield return Drag(header, new Vector2(-600f, 200f) * unit);
            Rect now = Place(Root);
            Check(Mathf.Abs(now.xMin - was.xMin + 600f) < 2f && Mathf.Abs(now.yMin - was.yMin - 200f) < 2f, "it can be dragged: " + now);
            CheckSharp("a window that has been dragged", Root);
            yield return Point(header);
            yield return Press(true);
            // A real mouse moves in whole pixels.
            Vector3 way = new Vector3(Mathf.Round(-41f * unit), Mathf.Round(23f * unit));
            Input.mousePosition += way;
            yield return Frames(2);
            CheckSharp("a window on its way", Root);
            Input.mousePosition -= way;
            yield return Frames(2);
            yield return Press(false);
            Check(Mathf.Abs(Place(Root).xMin - now.xMin) < 1.5f && Mathf.Abs(Place(Root).yMin - now.yMin) < 1.5f, "and back to where it was: " + Place(Root) + " and " + now);
            yield return Drag(header, new Vector2(3000f, 3000f) * unit);
            now = Place(Root);
            Check(now.xMax <= screen.x + 1f && now.yMax <= screen.y + 1f, "but not off the screen: " + now);
            yield return Drag(header, new Vector2(-500f, -300f) * unit);
            now = Place(Root);
            yield return Drag(Top, new Vector2(-200f, 60f) * unit);
            Rect top = Place(Top);
            Check(IsOpen, "dragging the button at the top is no click");
            yield return Click(Top);
            Check(!IsOpen, "a click still is");
            yield return StopMod();
            Check(Root == null && Top == null, "nothing is left when the city closes");
            yield return StartMod();
            yield return Click(Top);
            Check(Vector2.Distance(Place(Root).min, now.min) < 0.9f && Vector2.Distance(Place(Top).min, top.min) < 0.9f, "both are where they were left: " + Place(Root) + " and " + Place(Top) + ", and not " + now + " and " + top);
            Mod.Change(delegate(CS1CityCheck.Settings s) { s.HasPosition = s.HasButtonPosition = false; });
            yield return Click(Top);
            yield return Click(Top);
        }

        private IEnumerator Drag(UIComponent c, Vector2 by)
        {
            yield return Point(c, 0.3f, 0.5f);
            yield return Press(true);
            Vector3 from = Input.mousePosition;
            // The mouse stops at the edges of the screen.
            for (int i = 1; i <= 4; i++)
            {
                Input.mousePosition = new Vector3(Mathf.Clamp(from.x + by.x * i / 4f, 0, Stage.Camera.pixelWidth - 1), Mathf.Clamp(from.y - by.y * i / 4f, 0, Stage.Camera.pixelHeight - 1));
                yield return Frames(1);
            }
            yield return Press(false);
        }

        private IEnumerator Resize()
        {
            yield return Take(Full(20));
            yield return Click(Row(Text.Kinds[(int)Kind.Loose]));
            int wide = Stage.Camera.pixelWidth, high = Stage.Camera.pixelHeight;
            Aim(Stage.Camera, 2560, 1440);
            yield return Frames(4);
            Check(IsOpen && Mod.View.Open == Kind.Loose, "another resolution keeps the window and its list open");
            CheckTexts("the window at 2560x1440");
            Rect r = Place(Root);
            Check(Mathf.Abs(r.width - Panel.Width) < 1f && Mathf.Abs(r.height - Panel.Height) < 1f, "with the same size: " + r);
            CheckSharp("the window at 2560x1440", Root);
            CheckSharp("its button at 2560x1440", Top);
            // The game can run in a window of any size. Here only the width changes the last time.
            foreach (int across in new int[] { 1920, 2561 })
            {
                Aim(Stage.Camera, across, 1009);
                yield return Frames(4);
                CheckSharp("the window at " + across + "x1009", Root);
                CheckSharp("its button at " + across + "x1009", Top);
            }
            Aim(Stage.Camera, wide, high);
            yield return Frames(4);
            CheckSharp("the window back on the first screen", Root);
            CheckSharp("its button back on the first screen", Top);
            Mod.OpenKind(null);
            yield return Frames(2);
        }

        /// <summary>What the mod costs in a frame.</summary>
        private void Speed()
        {
            Action update = (Action)Delegate.CreateDelegate(typeof(Action), Mod, "Update"), late = (Action)Delegate.CreateDelegate(typeof(Action), Mod, "LateUpdate");
            string all = "";
            double most = 0;
            foreach (int page in new int[] { -1, 0, 1, 2, 3 })
            {
                if (page < 0) Mod.ToggleWindow(); else { if (!IsOpen) Mod.ToggleWindow(); Mod.ShowPage(page); }
                if (page == 1) { Mod.StopPointing(); Mod.Inspect(new InstanceID { Building = HouseAt(-280f, 16f) }, false); }
                update();
                late();
                Stopwatch clock = Stopwatch.StartNew();
                for (int i = 0; i < 2000; i++) { update(); late(); }
                double each = clock.Elapsed.TotalMilliseconds / 2;
                all += (page < 0 ? "closed" : Text.Pages[page]) + " " + each.ToString("0.0") + ", ";
                most = Math.Max(most, each);
            }
            Note("Microseconds in each frame: " + all);
            Check(most < 100, "the window costs too much");
        }
    }
}
