using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ColossalFramework.UI;
using CS1CityCheck;
using UnityEngine;

namespace Bench
{
    /// <summary>What the mod sees by itself, and what it does when something goes wrong: in the game, in another mod or in the mod itself.</summary>
    public class TroubleTest : ModTest
    {
        protected override IEnumerator Play()
        {
            MakeCity();
            yield return Settings();
            yield return Library();
            yield return Missing();
            yield return Failing();
            yield return Reading();
            yield return Filling();
            yield return Pausing();
            yield return Parts();
            yield return Checks();
            yield return Odd();
            yield return Turning();
        }

        private static SimulationManager Clock { get { return SimulationManager.instance; } }

        // The settings

        private IEnumerator Settings()
        {
            File.WriteAllText(Controller.FilePath, "<this is not");
            yield return StartMod();
            Check(Now.IsRecommended && Now.OpenKey == "Ctrl+Shift+C", "a broken file gives the recommended settings");
            yield return StopMod();
            File.WriteAllText(Controller.FilePath, "<?xml version=\"1.0\"?><Settings><OpenKey>Ctrl+Alt+Delete</OpenKey><HasPosition>true</HasPosition><WindowX>NaN</WindowX><WindowY>5</WindowY><Off>4</Off><SomethingNew>7</SomethingNew></Settings>");
            yield return StartMod();
            Check(Now.OpenKey == "Ctrl+Shift+C" && !Now.HasPosition && !Now.Checks(Kind.Restless) && Now.Checks(Kind.Broken), "what makes no sense is put right, and the rest is kept: " + Now.OpenKey + " " + Now.HasPosition);
            // Somebody else holds on to the file.
            using (FileStream held = new FileStream(Controller.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                yield return Change(delegate(CS1CityCheck.Settings s) { s.Marks = false; });
                yield return Wait(1.2f);
                Check(!Now.Marks && Mod.Problem == null, "the choice works even if it can't be saved");
            }
            yield return Change(delegate(CS1CityCheck.Settings s) { s.Reset(); });
            yield return StopMod();
            Check(CS1CityCheck.Settings.Load(Controller.FilePath, delegate(string s) { Note(s); }).IsRecommended, "and the next one is saved when the city closes");
        }

        // Extended Managers Library

        /// <summary>With this library, which Prop Anarchy needs, the props are in a list of its own, and the game has none.</summary>
        private IEnumerator Library()
        {
            PropManager game = PropManager.instance;
            Array16<PropInstance> own = game.m_props;
            ushort[] grid = game.m_propGrid;
            ulong[] updated = game.m_updatedProps;
            int count = game.m_propCount;
            game.m_props = null;
            game.m_propGrid = null;
            game.m_updatedProps = null;
            game.m_propCount = 70000;
            LookForMissing();
            Check(Lost == "", "without the game's list of props there is nothing to see in it:" + Lost);

            City.Tools.CurrentTool = City.Tools.GetComponent<DefaultTool>();
            yield return StartMod();
            yield return Click(Top);
            Check(IsOpen && Mod.Problem == null && Warned == null, "the button opens the window: " + Mod.Problem);
            yield return Click(Large);
            Check(Mod.IsChecking, "and the city can be checked");
            Mod.CancelCheck();
            Shown = null;
            Mod.SaveReport();
            string report = Shown == null ? "" : File.ReadAllText(Shown).Replace("\r\n", "\n");
            Check(report.Contains("\n  Props: 70,000\n"), "the report can be saved: " + Help);
            yield return Turn(View.Limits);
            Check(Reads("70,000") && Mod.Problem == null, "the page tells how many props there are, and not how many there is room for");
            yield return Point(Label(CS1CityCheck.Text.LimitNames[12]));
            Check(Help == CS1CityCheck.Text.LimitElsewhere, "and the line tells why: " + Help);
            yield return PointAway();
            yield return Shoot("0 with the library");
            // The game would look for a prop under the mouse in the list that is not there.
            yield return Turn(View.Inspect);
            yield return Click(At(40f, 0f));
            Check(City.Tools.CurrentTool is PointTool && Mod.View.Inspected != null && Mod.View.Inspected.Id.NetSegment != 0, "and a road can still be pointed at");
            yield return StopMod();
            game.m_props = own;
            game.m_propGrid = grid;
            game.m_updatedProps = updated;
            game.m_propCount = count;
        }

        /// <summary>What the mod does when a city has been read, without the rest of the game.</summary>
        private static void LookForMissing()
        {
            ((MissingAssets)typeof(MissingAssets).GetField("_one", Hidden).GetValue(null)).UpdateData(SimulationManager.UpdateMode.LoadGame);
        }

        // Missing assets

        /// <summary>An asset that the city knows by name, and the game no longer has.</summary>
        private static ushort Lose<T>(string name) where T : PrefabInfo
        {
            FastList<PrefabCollection<T>.PrefabData> known = (FastList<PrefabCollection<T>.PrefabData>)typeof(PrefabCollection<T>).GetField("m_simulationPrefabs", Hidden).GetValue(null);
            known.Add(new PrefabCollection<T>.PrefabData { m_name = name, m_refcount = 1 });
            return (ushort)(known.m_size - 1);
        }

        private static string Lost
        {
            get
            {
                string all = "";
                foreach (MissingAssets.Asset a in MissingAssets.Found) all += "\n    " + a.Name + ": " + CS1CityCheck.Text.Many(a.Count, a.One, a.Many) + ", " + a.Spots.Count + " places";
                return all;
            }
        }

        private IEnumerator Missing()
        {
            ushort[] roads = City.Road(Street, At(-400f, -300f), At(-320f, -300f), At(-240f, -300f));
            ushort[] houses = { City.House(Home, At(300f, 300f), 0f), City.House(Home, At(400f, 300f), 0f), City.House(Home, At(400f, -300f), 0f) };
            ushort alone = City.Node(Street, At(300f, -300f)), car = City.Drive(Stage.Vehicles[0], HouseAt(-280f, 16f), HouseAt(120f, -16f));
            City.Finish();
            City.StepsAlone = false;
            ushort road = Lose<NetInfo>("1234567890.Old Road_Data"), house = Lose<BuildingInfo>("777.Corner House with a very long name that nobody can read in one line_Data"), other = Lose<BuildingInfo>("Lost Shop"), path = Lose<NetInfo>("Lost Path"), lorry = Lose<VehicleInfo>("Old Lorry");
            ushort[] ends = { NodeAt(-400f, -300f), NodeAt(-320f, -300f), NodeAt(-240f, -300f) };
            foreach (ushort s in roads) Segments[s].m_infoIndex = road;
            foreach (ushort n in ends) Nodes[n].m_infoIndex = road;
            Houses[houses[0]].m_infoIndex = Houses[houses[1]].m_infoIndex = house;
            Houses[houses[2]].m_infoIndex = other;
            Nodes[alone].m_infoIndex = path;
            VehicleManager.instance.m_vehicles.m_buffer[car].m_infoIndex = lorry;
            // The parts of the game with props and trees sleep here, so these are only seen.
            PropInstance[] props = PropManager.instance.m_props.m_buffer;
            TreeInstance[] trees = TreeManager.instance.m_trees.m_buffer;
            props[9].m_flags = trees[9].m_flags = 1;
            props[9].Position = At(50f, 50f);
            trees[9].Position = At(-50f, 50f);
            props[9].m_infoIndex = Lose<PropInfo>("55.Bench_Data");
            trees[9].m_infoIndex = Lose<TreeInfo>("56.Oak_Data");

            SimulationManager.Managers_EarlyUpdateData();
            SimulationManager.Managers_UpdateData(SimulationManager.UpdateMode.LoadGame, 0f, 1f);
            props[9].m_flags = trees[9].m_flags = 0;
            Check(Lost == "\n    777.Corner House with a very long name that nobody can read in one line_Data: 2 buildings, 2 places\n    Lost Shop: 1 building, 1 places\n    1234567890.Old Road_Data: 2 pieces of road, 2 places\n    Lost Path: 1 node, 1 places\n    55.Bench_Data: 1 prop, 1 places\n    56.Oak_Data: 1 tree, 1 places\n    Old Lorry: 1 vehicle, 0 places", "it sees everything that is missing:" + Lost);
            Check(Segments[roads[0]].m_flags == 0 && Houses[houses[0]].m_flags == 0 && Nodes[alone].m_flags == 0, "and the game has taken it away in the same moment");
            City.StepsAlone = true;
            City.Finish();
            City.Finish();

            yield return StartMod();
            Check(IsOpen && Mod.View.Open == Kind.Missing, "the window opens by itself with the list");
            Check(Reads("Corner House with a very long name that nobody...") || Label("2 buildings, Workshop 777") != null, "with the names tidied up");
            Check(Reads("Old Road") && Reads("2 pieces of road, Workshop 1234567890") && Reads("Lost Shop") && Reads("Old Lorry"), "all of them");
            CheckTexts("missing assets");
            yield return PointAway();
            yield return Shoot("1 missing assets");
            yield return Click(Row("Old Road"));
            Vector3 first = Stage.Flying.m_targetPosition;
            Check(Vector3.Distance(first, At(-360f, -300f)) < 8f || Vector3.Distance(first, At(-280f, -300f)) < 8f, "a click shows where one of them was: " + first);
            Check(Help == string.Format(CS1CityCheck.Text.MorePlaces, 1, 2), "and tells that there are more: " + Help);
            yield return Click(Row("Old Road"));
            Check(Vector3.Distance(Stage.Flying.m_targetPosition, first) > 70f, "another click goes to the next place");
            yield return Click(Row("Old Lorry"));
            Check(Help == CS1CityCheck.Text.NoPlaceHelp, "a car was nowhere: " + Help);
            Check(!Has(CS1CityCheck.Text.Remove) && Large.text == CS1CityCheck.Text.Report, "there is nothing to remove");
            yield return StopMod();

            // The player doesn't want the window, but the button still tells.
            CS1CityCheck.Settings quiet = CS1CityCheck.Settings.Load(Controller.FilePath, delegate(string s) { Note(s); });
            quiet.WarnMissing = false;
            quiet.Save(Controller.FilePath);
            yield return StartMod();
            Check(!IsOpen && Top.tooltip == CS1CityCheck.Text.NewsMissing, "without the warning there is only a dot on the button: " + Top.tooltip);
            yield return Shoot("2 news");
            yield return Click(Top);
            Check(IsOpen && Top.tooltip != CS1CityCheck.Text.NewsMissing && Reads("7"), "which goes away when the window is opened");
            yield return StopMod();
            quiet.WarnMissing = true;
            quiet.SetCheck(Kind.Missing, false);
            quiet.Save(Controller.FilePath);
            yield return StartMod();
            Check(!IsOpen && Mod.News == null, "a player who doesn't look for them hears nothing");
            yield return StopMod();
            quiet.Reset();
            quiet.Save(Controller.FilePath);
            // Cars come and go, so nothing is lost with them.
            MissingAssets.Found.RemoveAll(delegate(MissingAssets.Asset a) { return a.Stays; });
            yield return StartMod();
            Check(!IsOpen && Mod.News == null && Mod.Findings.Left(Kind.Missing) == 1, "nobody is warned about a car");
            yield return StopMod();
            SimulationManager.Managers_EarlyUpdateData();
            Check(MissingAssets.Found.Count == 0, "the next city starts from nothing");
        }

        // Errors

        private void Fail(string message, int times) { Expect(message, times); for (int i = 0; i < times; i++) Debug.LogError(message); }

        private IEnumerator Failing()
        {
            Errors.Forget();
            // The game would know which mod the code of the test belongs to.
            typeof(Errors).GetField("_owners", Hidden).SetValue(null, new Dictionary<string, string> { { "Bench.TroubleTest", "Some Mod" } });
            yield return StartMod();
            Fail("Something went wrong\nwith more to tell", 1);
            yield return Wait(0.4f);
            Check(Mod.News == null && Mod.Findings.Left(Kind.Error) == 1, "one error is only counted");
            Fail("It fails and fails and has a long story to tell about how it came to be so, which nobody has room for", 12);
            yield return Wait(0.4f);
            Check(Mod.News == CS1CityCheck.Text.NewsErrors, "one that comes back is news: " + Mod.News);
            yield return Click(Top);
            Check(Mod.News == null && Reads("2"), "until the window is open");
            yield return Shoot("3 errors on the page");
            yield return Click(Row(CS1CityCheck.Text.Kinds[(int)Kind.Error]));
            Check(Reads("12 times, from Some Mod") && Reads("Once, from Some Mod") && Reads("Something went wrong"), "the worst comes first, with the mod it comes from");
            CheckTexts("errors");
            yield return Click(Row("Something went wrong"));
            Check(Mod.View.Chosen != null && Mod.View.Chosen.Name == "Something went wrong", "one of them can be chosen");
            Fail("Another one", 1);
            yield return Wait(0.4f);
            Check(Mod.View.Chosen != null && Mod.View.Chosen.Name == "Something went wrong" && Reads("Another one"), "and stays chosen while others come");
            yield return PointAway();
            yield return Shoot("4 errors");
            Check(Large.text == CS1CityCheck.Text.Report, "the large button saves the report");
            Shown = null;
            yield return Click(Large);
            Check(Shown == ReportFile.FilePath && File.Exists(Shown) && Help == string.Format(CS1CityCheck.Text.ReportDone, "CS1_CityCheck_Report.txt"), "the report is saved and shown: " + Help);
            string report = File.ReadAllText(ReportFile.FilePath);
            Check(report.Contains("City: Bench") && report.Contains("with more to tell") && report.Contains("12 times, from Some Mod") && report.Contains("Damaged roads: Not checked yet") && report.Contains("  Nodes: "), "with everything in it");
            foreach (string line in report.Split('\n')) if (line.Length > 0 && !line.StartsWith("      ")) Note("| " + line.Trim('\r'));
            Shown = null;
            using (FileStream held = new FileStream(ReportFile.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                Expect("[CS1_CityCheck] The report could not be saved.");
                yield return Click(Large);
                Check(Came && Shown == null && Help == CS1CityCheck.Text.ReportFailed && Mod.Problem == null, "a report that can't be saved is told about: " + Help);
            }
            yield return StopMod();
            Errors.Forget();

            // One of the mods it replaces.
            yield return StartMod();
            OldMods old = new OldMods();
            old.Notice("NetworkDetective");
            typeof(Controller).GetField("_old", Hidden).SetValue(Mod, old);
            yield return Click(Top);
            yield return PointAway();
            Check(Help == string.Format(CS1CityCheck.Text.OldMod, "Network Detective"), "an old mod that is on is told about: " + Help);
            yield return Shoot("5 an old mod");
            yield return StopMod();
        }

        /// <summary>What the game writes for those who make mods and assets, read as a player would like to have it told.</summary>
        private IEnumerator Reading()
        {
            Errors.Forget();
            yield return StartMod();
            // With Skyve every line begins with how old the game is.
            for (int i = 0; i < 12; i++) Fail("400," + (700 + i) + "ms | It comes back", 1);
            yield return Wait(0.4f);
            Check(Mod.Findings.Left(Kind.Error) == 1 && Mod.Findings[Kind.Error][0].Count == 12 && Mod.News == CS1CityCheck.Text.NewsErrors, "the same error is one error, whatever the time is: " + Mod.Findings.Left(Kind.Error) + " " + Mod.News);
            yield return StopMod();

            Errors.Forget();
            yield return StartMod();
            Fail("400,740ms | Assembly resolution failure. No assembly named 'NodeMarkup, Version=1.8.0.0, Culture=neutral, PublicKeyToken=null' was found.", 12);
            Fail("Assembly resolution failure. No assembly named 'RaceGroupPanel' was found.", 1);
            yield return Wait(0.4f);
            Check(Mod.Findings.Left(Kind.Error) == 0 && Mod.News == null, "code that was asked for in vain is no error: " + Mod.Findings.Left(Kind.Error) + " " + Mod.News);
            Fail("424,399ms | Custom Assets: 3046674091.Light rail depot A_Data: NetInfo missing\n  at A.B ()  [Core]", 1);
            Fail("406,865ms | Custom Assets: 2820846758.jp_re113_Data: Duplicate prefab name  [Core]", 1);
            Fail("3706458532.Shateki dragon_Data: LOD has too many vertices  [Core]", 12);
            Fail("12.Old House_Data: Referenced prop is not loaded (34.Bench_Data)  [Core]", 1);
            Fail("Custom Assets: 13.Old Shop_Data: No mesh  [Core]", 1);
            yield return Wait(0.4f);
            Check(Mod.Findings.Left(Kind.Error) == 5 && Mod.News == null, "an asset that is not in order is found, and is no news: " + Mod.Findings.Left(Kind.Error) + " " + Mod.News);
            // In the game most errors come without a word about the code.
            StackTraceLogType lines = Application.GetStackTraceLogType(LogType.Error);
            Application.SetStackTraceLogType(LogType.Error, StackTraceLogType.None);
            Fail("Nobody tells where this comes from", 1);
            Application.SetStackTraceLogType(LogType.Error, lines);
            yield return Click(Top);
            yield return Click(Row(CS1CityCheck.Text.Kinds[(int)Kind.Error]));
            List<Place> all = Mod.Findings[Kind.Error];
            string order = "";
            foreach (Place p in all) order += "\n    " + p.Name + ": " + p.Detail;
            Check(order == "\n    Nobody tells where this comes from: Once, from Some Mod\n    Shateki dragon: Broken model for far away, Workshop 3706458532\n    Light rail depot A: Needs a road that isn't there, Workshop 3046674091"
                + "\n    jp_re113: There are two with this name, Workshop 2820846758\n    Old House: Needs Bench, Workshop 12\n    Old Shop: Left out: No mesh, Workshop 13", "all of it is told in plain words, with the assets last, and the mod is found:" + order);
            Note("The lines of the one that nobody tells about:\n" + all[0].Full);
            foreach (Place p in all) Check(Reads(p.Name) && Reads(p.Detail), "there is room for " + p.Name + ": " + p.Detail);
            string[] helps = { "Nobody tells where this comes from", CS1CityCheck.Text.AssetFarHelp, CS1CityCheck.Text.AssetNeedsRoadHelp, CS1CityCheck.Text.AssetTwiceHelp, CS1CityCheck.Text.AssetNeedsHelp, CS1CityCheck.Text.AssetOutHelp };
            for (int i = 0; i < helps.Length; i++)
            {
                yield return Point(Row(all[i].Name));
                Check(Help == helps[i], "the line at the bottom tells what it means: " + Help);
            }
            CheckTexts("errors in assets");
            yield return Shoot("6 assets that are not in order");
            Shown = null;
            yield return Click(Large);
            string report = File.ReadAllText(ReportFile.FilePath);
            Check(Shown != null && report.Contains("13 times a mod or an asset has asked for code that isn't loaded") && report.Contains("      NodeMarkup: 12 times\r\n      RaceGroupPanel: once"), "the report tells which code was asked for in vain");
            Check(report.Contains("  jp_re113: There are two with this name, Workshop 2820846758\r\n      " + CS1CityCheck.Text.AssetTwiceHelp + "\r\n      Custom Assets: 2820846758.jp_re113_Data: Duplicate prefab name"), "and has both the plain words and those of the game");
            foreach (string line in report.Split('\n')) if (line.Length > 0) Note("| " + line.Trim('\r'));
            yield return StopMod();
            Errors.Forget();
        }

        // Memory

        private static Memory _memory;

        /// <summary>As if ten seconds went by for the one who looks at the memory.</summary>
        private IEnumerator Later() { typeof(Controller).GetField("_shortLooks", Hidden).SetValue(Mod, 39); return Wait(0.6f); }

        /// <summary>The computer runs out of memory. The game would stop, so the player has to hear of it before that.</summary>
        private IEnumerator Filling()
        {
            Memory real = Stage.RealMemory();
            Check(real.IsKnown && real.Left > 0f && real.Left < real.All && real.Game > 0.1f && real.Game < real.All, "this computer has " + real.Left + " of " + real.All + " GB left, and Unity has " + real.Game);
            Note("This computer has " + real.Left + " of " + real.All + " GB left, and Unity has " + real.Game + ".");
            Func<Memory> before = Memory.Look;
            Memory.Look = delegate { return _memory; };
            string told = string.Format(CS1CityCheck.Text.MemoryShort, "0.9");
            _memory = new Memory { All = 127.8f, Left = 30f, Game = 90.8f };
            yield return StartMod();
            yield return PointAway();
            _memory.Left = 0.9f;
            yield return Wait(0.6f);
            Check(!IsOpen && Mod.News == null && Mod.Problem == null, "nobody is told about a short moment, like when the game saves a city");
            yield return Later();
            Check(IsOpen && Mod.View.Page == View.Limits && Help == told, "the window opens by itself in time: " + Help);
            Check(Reads("126.9 of 127.8 GB") && Limits.Closest == Limits.All.Length - 1, "and shows how much there is");
            CheckTexts("almost no memory");
            yield return PointAway();
            yield return Shoot("7 almost no memory");
            yield return Point(Label(CS1CityCheck.Text.LimitNames[16]));
            Check(Help == string.Format(CS1CityCheck.Text.LimitHelp[16], "90.8"), "the line tells how much of it the game has: " + Help);
            yield return Turn(View.Check);
            Mod.ToggleWindow();
            yield return Later();
            Check(!IsOpen && Mod.News == null, "once is enough");
            _memory.Left = 3f;
            yield return Wait(0.4f);
            _memory.Left = 0.9f;
            yield return Later();
            Check(!IsOpen && Mod.News == null, "also when there was a little more for a while");
            _memory.Left = 30f;
            yield return Wait(0.4f);
            Check(Mod.Problem == null, "it is forgotten when there is plenty again");
            _memory.Left = 0.9f;
            yield return Later();
            Check(!IsOpen && Top.tooltip == CS1CityCheck.Text.NewsMemory, "the window does not jump up again and again, and the button tells it instead: " + Top.tooltip);
            _memory.Left = 30f;
            yield return Wait(0.4f);
            float again = (float)typeof(Controller).GetField("_warnAgain", Hidden).GetValue(Mod) - Time.realtimeSinceStartup;
            Check(again > 840f && again < 900f, "it waits a quarter of an hour: " + again);
            typeof(Controller).GetField("_warnAgain", Hidden).SetValue(Mod, 0f);
            _memory.Left = 0.9f;
            yield return Later();
            Check(IsOpen && Mod.View.Page == View.Limits, "then it opens again");
            _memory.Left = 30f;
            yield return Wait(0.4f);

            // With the window open it is told there, on every page.
            yield return Turn(View.Check);
            yield return PointAway();
            _memory.Left = 0.9f;
            yield return Later();
            Check(Mod.View.Page == View.Check && Help == told, "somebody who looks at another page can go on with that: " + Help);
            _memory.Left = 30f;
            yield return Wait(0.4f);
            Check(Help != told, "and the line goes away with the danger: " + Help);

            // The player doesn't want the window, but the button still tells.
            yield return Change(delegate(CS1CityCheck.Settings s) { s.WarnMissing = false; });
            Mod.ToggleWindow();
            _memory.Left = 0.9f;
            yield return Later();
            Check(!IsOpen && Top.tooltip == CS1CityCheck.Text.NewsMemory, "without the warning there is only a dot on the button: " + Top.tooltip);
            yield return Click(Top);
            Check(IsOpen && Mod.View.Page == View.Limits && Mod.News == null, "which leads to the page with the memory");
            Mod.ToggleWindow();
            _memory.Left = 30f;
            yield return Wait(0.4f);
            _memory.Left = 0.9f;
            yield return Later();
            _memory.Left = 30f;
            yield return Wait(0.4f);
            Check(!IsOpen && Mod.News == null, "news that is no longer true goes away: " + Mod.News);
            yield return Change(delegate(CS1CityCheck.Settings s) { s.Reset(); });
            yield return StopMod();

            // A computer that does not tell. The page is then as it was before.
            Memory.Look = delegate { return new Memory(); };
            yield return StartMod();
            yield return Later();
            Check(!IsOpen && Mod.Problem == null, "nobody is warned when nobody can tell");
            yield return StopMod();
            Memory.Look = before;
        }

        // Pausing

        /// <summary>Starts a check and waits until all that is left is to follow the city.</summary>
        private IEnumerator Watch() { Mod.CheckCity(); return Watching(); }

        private IEnumerator Watching()
        {
            for (int i = 0; i < 200 && Mod.Scan != null && !Mod.Scan.Watching; i++) yield return null;
            yield return Frames(3);
        }

        private IEnumerator End()
        {
            City.StepsEach = 8;
            for (float until = Time.realtimeSinceStartup + 20f; Mod.IsChecking && Time.realtimeSinceStartup < until;) yield return null;
            City.StepsEach = 1;
            Check(!Mod.IsChecking, "the check ends");
            yield return Frames(3);
        }

        private IEnumerator Pausing()
        {
            yield return StartMod();
            yield return Click(Top);
            Clock.SelectedSimulationSpeed = 1;
            Clock.SimulationPaused = true;
            yield return Frames(3);
            yield return Watch();
            Check(!Clock.SimulationPaused, "a paused city runs while it is watched");
            yield return Click(Large);
            Check(Clock.SimulationPaused && !Mod.IsChecking, "Cancel pauses it again");
            yield return Watch();
            Clock.SelectedSimulationSpeed = 3;
            yield return Frames(3);
            yield return Click(Large);
            Check(!Clock.SimulationPaused && Clock.SelectedSimulationSpeed == 3, "a player who has chosen a speed meanwhile keeps it");
            Clock.SelectedSimulationSpeed = 1;
            Clock.SimulationPaused = true;
            yield return Watch();
            yield return End();
            Check(Clock.SimulationPaused && Mod.Findings.Report != null && Mod.State == CS1CityCheck.Text.StateFine, "after the check it is paused again: " + Mod.State);

            // Without the traffic the city can stay as it is.
            yield return Change(delegate(CS1CityCheck.Settings s) { s.Traffic = false; });
            uint frame = Clock.m_currentFrameIndex;
            yield return Watch();
            Check(Clock.SimulationPaused && Reads(Mod.State) && Mod.State.StartsWith("Watching the nodes"), "the nodes can be watched in a paused city: " + Mod.State);
            yield return End();
            Check(Clock.SimulationPaused && Clock.m_currentFrameIndex == frame && Mod.State == CS1CityCheck.Text.StateSome || Mod.State == CS1CityCheck.Text.StateFine, "and nothing in it moves: " + Mod.State);
            Check(!Mod.Findings.IsKnown(Kind.Route) && !Mod.Findings.HasFailed(Kind.Route), "trips are not known then");
            CheckTexts("without traffic");
            yield return PointAway();
            yield return Shoot("6 without traffic");
            yield return Change(delegate(CS1CityCheck.Settings s) { s.Reset(); });
            Clock.SimulationPaused = false;

            // The window can be closed, and tells when it is done.
            City.Node(Street, At(300f, 300f));
            yield return Watch();
            yield return Click(Top);
            yield return End();
            Check(!IsOpen && Mod.News == string.Format(CS1CityCheck.Text.NewsDone, CS1CityCheck.Text.StateOne), "with the window closed, the button tells what was found: " + Mod.News);
            yield return StopMod();
        }

        // Parts of the mod that fail

        private Action _mend;

        private void Break(string tick, int part)
        {
            FieldInfo f = typeof(Controller).GetField(tick, Hidden);
            Controller mod = Mod;
            object good = f.GetValue(mod);
            _mend = delegate { f.SetValue(mod, good); };
            ExpectStop(part);
            f.SetValue(mod, (Action)delegate { throw new InvalidOperationException("the test broke it"); });
        }

        private void ExpectStop(int part) { Expect("[CS1_CityCheck] " + CS1CityCheck.Text.Parts[part] + " stopped."); }

        private string Stopped(int part) { return string.Format(CS1CityCheck.Text.Broken, CS1CityCheck.Text.Parts[part]); }

        private IEnumerator Parts()
        {
            // The check, in the middle of one.
            yield return StartMod();
            yield return Click(Top);
            Clock.SimulationPaused = true;
            yield return Click(Large);
            yield return Watching();
            Break("_tickCheck", 0);
            yield return Frames(3);
            Check(Came && !Mod.IsChecking && Clock.SimulationPaused, "the check stops, and the city is paused again");
            Check(Help == Stopped(0) && Large.text == CS1CityCheck.Text.Check, "which is told at once, also with the mouse on the button: " + Help);
            Clock.SimulationPaused = false;
            CheckTexts("a part that has stopped");
            yield return Shoot("7 a part has stopped");
            yield return PointAway();
            Check(Help == Stopped(0), "and it stays: " + Help);
            yield return Point(Large);
            Check(Help == CS1CityCheck.Text.CheckRunsHelp, "the button can still tell what it does: " + Help);
            ExpectStop(0);
            yield return Click(Large);
            Check(Came && !Mod.IsChecking && Help == Stopped(0), "a click tries again, and the same trouble is told again: " + Help);
            _mend();
            yield return Click(Large);
            Check(Mod.IsChecking && Mod.Problem == null, "and when the trouble is over, a click starts the check");
            Mod.CancelCheck();
            yield return Turn(1);
            Check(IsOpen && City.Tools.CurrentTool is PointTool, "the rest still works");
            yield return StopMod();

            // Putting right, in the middle of a question.
            yield return StartMod();
            yield return Click(Top);
            Mod.Inspect(new InstanceID { NetSegment = SomeRoad }, false);
            Mod.RemoveInspected();
            yield return Frames(2);
            Check(Mod.Repairs.Now == Repairs.Step.Asking, "there is a question");
            Break("_tickRepairs", 1);
            yield return Frames(3);
            Check(Came && Mod.Repairs.Now == Repairs.Step.None && Mod.Problem == Stopped(1) && !Has(CS1CityCheck.Text.Cancel), "the question is gone");
            Mod.RemoveInspected();
            yield return Frames(3);
            Check(Mod.Repairs.Now == Repairs.Step.None, "and nothing more can be removed");
            yield return StopMod();

            // The marks on the map.
            yield return StartMod();
            yield return Click(Top);
            Break("_tickMarks", 2);
            yield return Frames(3);
            Check(Came && Mod.Problem == Stopped(2) && IsOpen, "the marks stop alone");
            _mend();
            Mod.Inspect(new InstanceID { NetSegment = SomeRoad }, true);
            yield return Frames(3);
            Check(Mod.Problem == null, "and come back when there is something to show on the map: " + Mod.Problem);
            yield return StopMod();

            // Pointing.
            yield return StartMod();
            City.Tools.CurrentTool = City.Tools.GetComponent<DefaultTool>();
            yield return Click(Top);
            yield return Turn(1);
            Check(City.Tools.CurrentTool is PointTool, "the player is pointing");
            Break("_tickPointer", 3);
            yield return Frames(3);
            Check(Came && City.Tools.CurrentTool is DefaultTool && City.Tools.GetComponent<PointTool>() == null && IsOpen, "the game's own tool comes back");
            ExpectStop(3);
            yield return Click(Large);
            Check(Came && City.Tools.CurrentTool is DefaultTool && IsOpen && Help == Stopped(3), "and does so with every click, which is told: " + Help);
            _mend();
            yield return Click(Large);
            Check(City.Tools.CurrentTool is PointTool && Mod.Problem == null, "until the trouble is over");
            yield return StopMod();

            // The window.
            yield return StartMod();
            yield return Click(Top);
            Warned = null;
            Break("_tickPanel", 4);
            yield return Frames(3);
            Check(Came && Windows == 0 && Top.tooltip == Stopped(4), "without the window, the button tells about it: " + Top.tooltip);
            Check(Warned == CS1CityCheck.Text.WindowStopped, "and the game's own box: " + Warned);
            Warned = null;
            ExpectStop(4);
            yield return Click(Top);
            yield return Frames(2);
            Check(Came && Windows == 0 && Warned == CS1CityCheck.Text.WindowStopped, "a click tries again, and is answered again: " + Warned);
            _mend();
            yield return Click(Top);
            Check(IsOpen && Mod.Problem == null && Mod.News == null && Top.tooltip != Stopped(4), "and opens the window when the trouble is over: " + Top.tooltip);
            yield return StopMod();

            // A window that can't even be made, as when another mod has taken away one of the game's lists. This time with the game's real box.
            Action<string> before = Controller.Warn;
            Controller.Warn = Stage.RealWarn;
            Limits one = Limits.All[3];
            Limits.All[3] = null;
            yield return StartMod();
            ExpectStop(4);
            yield return Click(Top);
            // Unity takes something away at the end of a frame.
            yield return Frames(2);
            Check(Came && Windows == 0, "a window that can't be made leaves nothing behind: " + Windows);
            UIComponent box = UIView.library.Get("ExceptionPanel");
            Check(box.isVisible && UIView.GetModalComponent() == box && box.Find<UILabel>("Caption").text == CS1CityCheck.Text.Title && box.Find<UILabel>("Message").text == CS1CityCheck.Text.WindowStopped, "the game's box tells about it: " + box.Find<UILabel>("Message").text);
            yield return Shoot("8 the game's own box");
            yield return Click(box.Find<UIButton>("Ok"));
            Check(!box.isVisible && !UIView.HasModalInput(), "and can be closed");
            Limits.All[3] = one;
            yield return Click(Top);
            Check(IsOpen && Windows == 1 && Mod.Problem == null, "the window is made with the next click if it can be: " + Windows);
            yield return StopMod();
            Controller.Warn = before;

            // The button.
            yield return StartMod();
            Break("_tickButton", 5);
            yield return Frames(3);
            Check(Came && Top == null, "the button is gone");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            yield return PointAway();
            Check(IsOpen && Help == Stopped(5), "the shortcut still opens the window: " + Help);
            yield return StopMod();
        }

        /// <summary>How many windows there are, also hidden ones and half ones.</summary>
        private int Windows { get { int n = 0; foreach (UIComponent c in Stage.View.GetComponentsInChildren<UIComponent>(true)) if (c.name == Panel.RootName) n++; return n; } }

        private static ushort SomeRoad { get { for (int i = 1; i < Segments.Length; i++) if (Segments[i].m_flags != 0) return (ushort)i; return 0; } }

        // Checks that fail

        private static int Bits(int all) { int n = 0; for (; all != 0; all &= all - 1) n++; return n; }

        /// <summary>One check alone, without the rest of the game.</summary>
        private Report Alone(CS1CityCheck.Settings settings)
        {
            Scan s = new Scan(settings);
            for (int i = 0; i < 5000 && !s.Finished; i++) { s.Tick(); s.Frame(); }
            Check(s.Finished, "a check always ends");
            return s.Report;
        }

        private IEnumerator Checks()
        {
            City.StepsAlone = false;
            yield return Frames(3);
            CS1CityCheck.Settings all = new CS1CityCheck.Settings();
            Report fine = Alone(all);
            Check(fine.Failed == 0 && Bits(fine.Looked) == 11, "all eleven checks are done: " + Bits(fine.Looked));
            // Something the checks read is not there. Those that need it fail, and the others go on.
            Array16<Building> houses = BuildingManager.instance.m_buildings;
            Expect("[CS1_CityCheck] The check for ", 4);
            BuildingManager.instance.m_buildings = null;
            Report r = Alone(all);
            BuildingManager.instance.m_buildings = houses;
            Check(Came && Failed(r) == "CutOff NoAccess Route Loose " && r.Has(Kind.Broken) && r.Has(Kind.Line) && r.Has(Kind.Stuck), "a check that fails is told about, and the others go on: " + Failed(r));
            Array16<Vehicle> cars = VehicleManager.instance.m_vehicles;
            Expect("[CS1_CityCheck] The city could not be followed.");
            VehicleManager.instance.m_vehicles = null;
            r = Alone(all);
            VehicleManager.instance.m_vehicles = cars;
            Check(Came && Failed(r) == "Restless Route Stuck " && r.Has(Kind.Broken), "the same goes for what follows the city: " + Failed(r));
            City.StepsAlone = true;
        }

        /// <summary>A mod that the game itself can't tell about.</summary>
        private IEnumerator Odd()
        {
            IDictionary mods = (IDictionary)typeof(ColossalFramework.Plugins.PluginManager).GetField("m_Plugins", Hidden).GetValue(ColossalFramework.Plugins.PluginManager.instance);
            FieldInfo owners = typeof(Errors).GetField("_owners", Hidden);
            object before = owners.GetValue(null);
            Errors.Forget();
            mods.Add("odd", null);
            owners.SetValue(null, null);
            yield return StartMod();
            Fail("Nobody knows whose this is", 1);
            yield return Wait(0.4f);
            Check(Mod.Problem == null && Mod.Findings.Left(Kind.Error) == 1, "an odd mod does no harm: " + Mod.Problem);
            yield return Click(Top);
            yield return Click(Large);
            Check(Mod.IsChecking, "and the city can still be checked");
            Mod.CancelCheck();
            yield return StopMod();
            mods.Remove("odd");
            owners.SetValue(null, before);
            Errors.Forget();
        }

        private static string Failed(Report r) { string s = ""; for (int i = 0; i < Kinds.Count; i++) if ((r.Failed & Kinds.Bit((Kind)i)) != 0) s += (Kind)i + " "; return s; }

        // On and off

        private IEnumerator Turning()
        {
            yield return Open(ICities.LoadMode.LoadMap);
            Check(Mod == null && Top == null, "there is nothing in the editor for maps");
            yield return StartMod();
            City.Tools.CurrentTool = City.Tools.GetComponent<DefaultTool>();
            yield return Click(Top);
            yield return Turn(1);
            yield return Watch();
            yield return Turn(false);
            Check(Mod == null && Root == null && Top == null && City.Tools.CurrentTool is DefaultTool && City.Tools.GetComponent<PointTool>() == null, "turning the mod off in the middle of everything leaves nothing behind");
            Errors.Forget();
            Fail("Nobody hears this", 1);
            Check(Errors.Total == 0, "and it no longer listens");
            yield return Turn(true);
            Fail("But this is heard", 1);
            Check(Errors.Total == 1, "until it is on again");
            yield return StartMod();
            yield return StartMod();
            int windows = 0;
            foreach (UIComponent c in Stage.View.GetComponentsInChildren<UIComponent>(true)) if (c.name == OpenButton.RootName) windows++;
            Check(windows == 1, "opening a city twice gives one button: " + windows);

            // The player hides everything to take a picture.
            yield return Click(Top);
            NotificationManager.instance.NotificationsVisible = false;
            City.Node(Street, At(300f, 200f));
            Mod.CheckCity();
            yield return End();
            yield return Wait(0.4f);
            int before = ToolManager.instance.m_drawCallData.m_overlayCalls;
            yield return Shoot("8 no rings with the free camera");
            int hidden = ToolManager.instance.m_drawCallData.m_overlayCalls - before;
            NotificationManager.instance.NotificationsVisible = true;
            before = ToolManager.instance.m_drawCallData.m_overlayCalls;
            yield return Shoot("9 rings");
            Check(hidden == 0 && ToolManager.instance.m_drawCallData.m_overlayCalls > before, "the rings are hidden together with the game's icons: " + hidden);
        }
    }
}
