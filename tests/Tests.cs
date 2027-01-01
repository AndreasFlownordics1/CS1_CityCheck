using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using CS1CityCheck;

/// <summary>Checks the parts that need no game.</summary>
static class Tests
{
    static int checks, failed;

    static void Check(bool ok, string what)
    {
        checks++;
        if (ok) return;
        failed++;
        Console.WriteLine("FAILED  " + what);
    }

    static void Same(object a, object b, string what) { Check(Equals(a, b), what + ": " + a + " instead of " + b); }

    static int Main()
    {
        AllKinds();
        Choices();
        Files();
        Ways();
        Groupings();
        LargeCity();
        Writing();
        Lines();
        Assets();
        Room();
        Console.WriteLine(failed == 0 ? checks + " checks passed" : failed + " of " + checks + " checks failed");
        return failed == 0 ? 0 : 1;
    }

    /// <summary>What Skyve puts in front of every line, and what only looks like it.</summary>
    static void Lines()
    {
        const string text = "Custom Assets: 1886114743.Pin Oak Fall 3_Data: Duplicate prefab name";
        // What stands between the digits is up to the language of the computer.
        foreach (string time in new string[] { "7", "740", "400,740", "400.740", "400 740", "400\u00A0740", "400\u202F740", "400'740", "1,903,667", "3,628,800,000" })
            Same(LogLine.WithoutTime(time + "ms | " + text), text, "without the time " + time);
        foreach (string line in new string[] { text, "", "ms | ", "ms | x", ",5ms | x", "5,ms | x", "It took 12ms | x", "5 a 3ms | x", "400,740ms", "400,740ms x", "12345678901234567890ms | x" })
            Same(LogLine.WithoutTime(line), line, "left as it is");
        Same(LogLine.WithoutTime("5ms | 6ms | x"), "6ms | x", "only the first one is the time");

        const string wanted = "Assembly resolution failure. No assembly named '";
        Same(LogLine.WantedCode(wanted + "NodeMarkup, Version=1.8.0.0, Culture=neutral, PublicKeyToken=null' was found."), "NodeMarkup", "the code somebody asked for");
        Same(LogLine.WantedCode(wanted + "RaceGroupPanel' was found."), "RaceGroupPanel", "code without a version");
        Same(LogLine.WantedCode(wanted + "RaceGroupPanel"), "RaceGroupPanel", "a line that ends too early");
        Same(LogLine.WantedCode(text), null, "a line about something else");
        Same(LogLine.WantedCode("Failed. " + wanted + "A' was found."), null, "somebody else who tells about it");

        Same(LogLine.Short("  Something failed  [Core]\n  at A.B ()"), "Something failed", "the first line without the part of the game");
        Same(LogLine.Short("NullReferenceException: Object reference not set\r\nat A.B ()"), "NullReferenceException: Object reference not set", "the first line");
        Same(LogLine.Short("  [Core]"), "[Core]", "nothing but the part of the game");
        Same(LogLine.Short(" \n "), "", "nothing at all");
        Check(LogLine.NamesCode("Failed\n  at A.B ()  [Core]") && !LogLine.NamesCode("Failed\nat") && !LogLine.NamesCode("at home"), "which messages tell what was running");
    }

    /// <summary>The real lines from a game with 19,055 assets.</summary>
    static void Assets()
    {
        About("Custom Assets: 3046674091.JPLR\u30E9\u30A4\u30C8_Data: NetInfo missing\n  at BuildingInfo.InitializePrefab () [0x00000] in <filename unknown>:0   [Core]", "3046674091.JPLR\u30E9\u30A4\u30C8", "NetInfo missing", null, true);
        About("Custom Assets: 1495768943.(JR container)19D stack B_Data: Duplicate prefab name\n  at A.B ()  [Core]", "1495768943.(JR container)19D stack B", "Duplicate prefab name", null, true);
        About("3196914303.\u6D74\u69FD/Bathtub_Data: LOD aci null\n  at A.B ()  [Core]", "3196914303.\u6D74\u69FD/Bathtub", "LOD aci null", null, false);
        About("3706458532.Shateki dragon_Data: LOD has too many vertices  [Core]", "3706458532.Shateki dragon", "LOD has too many vertices", null, false);
        About("12.Old House_Data: Referenced prop is not loaded (34.Bench (old)_Data)\n  at A.B ()  [Core]", "12.Old House", "Referenced prop is not loaded (34.Bench (old)_Data)", "34.Bench (old)_Data", false);
        About("Mine.Shop_Data: Referenced tree is not loaded (Oak)", "Mine.Shop", "Referenced tree is not loaded (Oak)", "Oak", false);
        foreach (string line in new string[] { "", "NullReferenceException: Object reference not set", "[Some Mod] 12.House_Data: failed", "_Data: x", "Custom Assets: _Data: x", "Saved in Cities_Data/Mods", "Something\n12.House_Data: failed" })
            Check(LogLine.AboutAsset(line) == null, "not about an asset: " + line);
    }

    static void About(string line, string name, string reason, string needs, bool leftOut)
    {
        LogLine.Asset a = LogLine.AboutAsset(line);
        Check(a != null, "it is about an asset: " + line);
        if (a == null) return;
        Same(a.Name, name, "the name of the asset");
        Same(a.Reason, reason, "what is wrong with " + name);
        Same(a.Needs, needs, "what it needs");
        Same(a.LeftOut, leftOut, name + " is left out");
    }

    static void Room()
    {
        // The evening the game stopped, and computers of other sizes.
        Check(Left(127.8f, 0.9f).IsShort && !Left(127.8f, 0.9f).IsPlenty, "0.9 of 127.8 GB is short");
        Check(!Left(127.8f, 2.1f).IsShort && !Left(127.8f, 2.1f).IsPlenty, "a warning stays while there is only a little more");
        Check(!Left(127.8f, 4.1f).IsShort && Left(127.8f, 4.1f).IsPlenty, "4.1 GB is enough");
        Check(!Left(12f, 1f).IsShort && Left(12f, 0.5f).IsShort && Left(12f, 1.3f).IsPlenty, "a small computer always has less left");
        Check(!new Memory().IsKnown && !new Memory().IsShort && new Memory().IsPlenty, "no warning when nobody can tell");
        Memory m = Memory.Look();
        Check(m.IsKnown && m.All > 1f && m.Left > 0f && m.Left < m.All && m.Game > 0.001f && m.Game < 1f, "this computer has " + m.Left + " of " + m.All + " GB left, and this program uses " + m.Game);
        Stopwatch w = Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++) Memory.Look();
        Check(w.Elapsed.TotalMilliseconds < 50, "asking a thousand times takes " + w.Elapsed.TotalMilliseconds + " ms");
    }

    static Memory Left(float all, float left) { return new Memory { All = all, Left = left }; }

    static void AllKinds()
    {
        Same(Enum.GetValues(typeof(Kind)).Length, Kinds.Count, "number of kinds");
        Same(Text.Kinds.Length, Kinds.Count, "names of kinds");
        Same(Text.KindsHelp.Length, Kinds.Count, "help for kinds");
        Same(Text.KindsMore.Length, Kinds.Count, "advice for kinds");
        Same(Text.LimitHelp.Length, Text.LimitNames.Length, "help for limits");
        int all = 0;
        foreach (Kind k in Enum.GetValues(typeof(Kind))) { Same(all & Kinds.Bit(k), 0, "bit of " + k); all |= Kinds.Bit(k); }
        Same(all, (1 << Kinds.Count) - 1, "all bits");
        Check(Kinds.IsGrave(Kind.Missing) && Kinds.IsGrave(Kind.Broken) && !Kinds.IsGrave(Kind.CutOff) && !Kinds.IsGrave(Kind.Loose), "what is grave");
        Check(Kinds.NeedsTraffic(Kind.Route) && Kinds.NeedsTraffic(Kind.Stuck) && !Kinds.NeedsTraffic(Kind.Restless), "what needs traffic");
        Check(Kinds.IsAlwaysKnown(Kind.Missing) && Kinds.IsAlwaysKnown(Kind.Error) && !Kinds.IsAlwaysKnown(Kind.Restless), "what is always known");
        foreach (FieldInfo f in typeof(Text).GetFields())
        {
            object v = f.GetValue(null);
            string[] lines = v as string[] ?? new string[] { (string)v };
            foreach (string s in lines)
            {
                Check(!string.IsNullOrEmpty(s) && s.Trim() == s.TrimEnd() && !s.Contains("  "), "text " + f.Name);
                Check(s.IndexOf('\u2014') < 0 && s.IndexOf('\u2019') < 0, "plain signs in " + f.Name);
            }
        }
    }

    static void Choices()
    {
        Settings s = new Settings();
        foreach (Kind k in Enum.GetValues(typeof(Kind))) Check(s.Checks(k), k + " is on");
        s.SetCheck(Kind.Route, false);
        Check(!s.Checks(Kind.Route) && s.Checks(Kind.Stuck) && s.Checks(Kind.Line), "one check off");
        s.SetCheck(Kind.Route, false);
        Check(!s.Checks(Kind.Route), "off twice is still off");
        Check(!s.IsRecommended, "not recommended with a check off");
        s.SetCheck(Kind.Route, true);
        Same(s.Off, 0, "on again");
        Check(s.IsRecommended, "recommended again");
        s.Traffic = false; s.Marks = false; s.CopyFirst = false; s.WarnMissing = false; s.ShowButton = false; s.Off = 5; s.OpenKey = "F2"; s.HasPosition = true; s.WindowX = 12;
        Check(!s.IsRecommended, "not recommended");
        s.Reset();
        Check(s.IsRecommended && s.Traffic && s.Marks && s.CopyFirst && s.WarnMissing && s.ShowButton && s.Off == 0, "recommended after reset");
        Check(s.OpenKey == "F2" && s.HasPosition && s.WindowX == 12, "shortcut and place stay");
        s.Off = -1; s.OpenKey = null; s.PointKey = "Ctrl+Alt+Delete"; s.WindowX = float.NaN; s.ButtonY = float.PositiveInfinity; s.HasButtonPosition = true;
        s.Repair();
        Same(s.Off, (1 << Kinds.Count) - 1, "only real checks can be off");
        Check(s.OpenKey == "Ctrl+Shift+C" && s.PointKey == "Ctrl+Shift+I", "shortcuts are back");
        Check(!s.HasPosition && s.WindowX == 0 && !s.HasButtonPosition && s.ButtonY == 0, "places are back");
        // Each choice counts.
        foreach (string name in new string[] { "Traffic", "Marks", "CopyFirst", "WarnMissing", "ShowButton" })
        {
            Settings one = new Settings();
            typeof(Settings).GetField(name).SetValue(one, false);
            Check(!one.IsRecommended, name + " counts");
        }
    }

    static void Files()
    {
        string dir = Path.Combine(Path.GetTempPath(), "CS1_CityCheck_Tests_" + Process.GetCurrentProcess().Id), path = Path.Combine(dir, "s.xml");
        Directory.CreateDirectory(dir);
        List<string> log = new List<string>();
        try
        {
            Check(Settings.Load(path, log.Add).IsRecommended && log.Count == 0, "no file");
            Settings s = new Settings { Off = 6, Traffic = false, OpenKey = "Alt+C", HasPosition = true, WindowX = 12.5f, WindowY = 80 };
            CultureInfo was = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = new CultureInfo("da-DK");
            s.Save(path);
            s.Save(path);
            Settings r = Settings.Load(path, log.Add);
            Thread.CurrentThread.CurrentCulture = was;
            Check(r.Off == 6 && !r.Traffic && r.Marks && r.OpenKey == "Alt+C" && r.HasPosition && r.WindowX == 12.5f && r.WindowY == 80 && log.Count == 0, "saved and read");
            Check(!File.Exists(path + ".new"), "nothing left behind");
            File.Move(path, path + ".new");
            Same(Settings.Load(path, log.Add).Off, 6, "a crash between the two steps");
            File.WriteAllText(path, "<Settings><Off>");
            Check(Settings.Load(path, log.Add).IsRecommended && log.Count == 1 && File.Exists(path + ".bad"), "damaged file");
            File.WriteAllText(path, "<Settings><Off>9999999</Off><Marks>false</Marks><Unknown>1</Unknown></Settings>");
            r = Settings.Load(path, log.Add);
            Check(r.Off < 1 << Kinds.Count && !r.Marks && r.CopyFirst, "edited by hand");
        }
        finally { Directory.Delete(dir, true); }
    }

    /// <summary>Compares with the slow way: try every link again until nothing new comes.</summary>
    static void Ways()
    {
        Random dice = new Random(1);
        for (int round = 0; round < 3000; round++)
        {
            int nodes = 1 + dice.Next(12), links = dice.Next(2 * nodes + 1);
            // The room for links is only a guess.
            Reach r = new Reach(nodes, dice.Next(links + 1));
            bool[,] can = new bool[nodes, nodes];
            for (int i = 0; i < nodes; i++) can[i, i] = true;
            for (int i = 0; i < links; i++) { int a = dice.Next(nodes), b = dice.Next(nodes); r.Link(a, b); can[a, b] = true; }
            for (int k = 0; k < nodes; k++) for (int i = 0; i < nodes; i++) for (int j = 0; j < nodes; j++) can[i, j] |= can[i, k] && can[k, j];
            List<int> home = new List<int>();
            for (int i = 0; i < nodes; i++) if (dice.Next(4) == 0) home.Add(i);
            if (home.Count > 0) home.Add(home[0]);
            r.Solve(home);
            bool same = true;
            for (int i = 0; i < nodes; i++)
            {
                bool enter = false, leave = false;
                foreach (int h in home) { enter |= can[h, i]; leave |= can[i, h]; }
                same &= r.In[i] == enter && r.Out[i] == leave;
            }
            Check(same, "ways in round " + round);

            List<int> best = r.Largest();
            int most = 0;
            for (int i = 0; i < nodes; i++)
            {
                int n = 0;
                for (int j = 0; j < nodes; j++) if (can[i, j] && can[j, i]) n++;
                most = Math.Max(most, n);
            }
            bool all = best.Count == most;
            foreach (int a in best) foreach (int b in best) all &= can[a, b];
            Check(all && new HashSet<int>(best).Count == best.Count, "largest group in round " + round);
        }
    }

    static void Groupings()
    {
        Random dice = new Random(2);
        for (int round = 0; round < 1000; round++)
        {
            int count = 1 + dice.Next(30);
            Groups g = new Groups(count);
            int[] slow = new int[count];
            for (int i = 0; i < count; i++) slow[i] = i;
            for (int i = dice.Next(count); i > 0; i--)
            {
                int a = dice.Next(count), b = dice.Next(count), low = Math.Min(slow[a], slow[b]), high = Math.Max(slow[a], slow[b]);
                g.Join(a, b);
                for (int k = 0; k < count; k++) if (slow[k] == high) slow[k] = low;
            }
            bool same = true;
            for (int i = 0; i < count; i++) same &= g.Of(i) == slow[i];
            Check(same, "groups in round " + round);
        }
    }

    /// <summary>As many nodes and roads as the game can have, in the shape that is hardest to walk through.</summary>
    static void LargeCity()
    {
        const int nodes = 32768;
        Stopwatch w = Stopwatch.StartNew();
        Reach r = new Reach(nodes, 16);
        for (int i = 0; i < nodes; i++) r.Link(i, (i + 1) % nodes);
        for (int i = 0; i < 4096; i++) r.Link(i * 8, i);
        Same(r.Largest().Count, nodes, "one large ring");
        r.Solve(new int[] { 5 });
        Check(r.In[4] && r.Out[6], "all the way around");
        Groups g = new Groups(36864);
        for (int i = 36863; i > 0; i--) g.Join(i, i - 1);
        Same(g.Of(36863), 0, "one large group");
        Check(w.ElapsedMilliseconds < 400, "a large city takes " + w.ElapsedMilliseconds + " ms");
    }

    static void Writing()
    {
        CultureInfo was = Thread.CurrentThread.CurrentCulture;
        Thread.CurrentThread.CurrentCulture = new CultureInfo("da-DK");
        Same(Text.Number(0.0449f, 2), "0.04", "number with a point");
        Same(Text.Number(12.6f, 0), "13", "whole number");
        Same(Text.Large(1234567), "1,234,567", "large number");
        Same(Text.Many(1, Text.OneBuilding, Text.ManyBuildings), "1 building", "one building");
        Same(Text.Many(0, Text.OneBuilding, Text.ManyBuildings), "0 buildings", "no buildings");
        Same(Text.Many(1200, Text.OneBuilding, Text.ManyBuildings), "1,200 buildings", "many buildings");
        Same(Text.Many(1, Text.OneTime, Text.ManyTimes), "Once", "once");
        Same(Text.Many(41, Text.OneTime, Text.ManyTimes), "41 times", "often");
        Thread.CurrentThread.CurrentCulture = was;
    }
}
