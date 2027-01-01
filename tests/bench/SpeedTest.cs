using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using ColossalFramework.UI;
using CS1CityCheck;
using UnityEngine;

namespace Bench
{
    /// <summary>
    /// A city nearly as large as the game allows, to see what the mod costs there, and what the same searches cost in the mod it replaces when
    /// that is on this computer. After that the city runs in a thread of its own, as in the game, while the mod is used.
    /// </summary>
    public class SpeedTest : ModTest
    {
        private const int Side = 130, Loose = 1500;
        private const float Block = 70f;
        private readonly Stopwatch _clock = new Stopwatch();
        private volatile bool _runs;
        private volatile int _steps;

        protected override IEnumerator Play()
        {
            City.StepsAlone = false;
            Build();
            yield return null;
            double own = Alone(new CS1CityCheck.Settings());
            Look();
            yield return Together();
            double old = Old();
            Check(old == 0 || own < old, "the check is quicker than the old mod: " + own.ToString("0") + " and " + old.ToString("0") + " ms");
            yield return null;
        }

        /// <summary>In milliseconds.</summary>
        private double Time(Action what)
        {
            _clock.Reset();
            _clock.Start();
            what();
            return _clock.Elapsed.TotalMilliseconds;
        }

        private void Build()
        {
            const float start = -(Side - 1) * Block / 2f;
            Note("The city is built in " + Time(delegate
            {
                ushort[] nodes = new ushort[Side * Side];
                for (int i = 0; i < nodes.Length; i++) nodes[i] = City.Node(Street, At(start + i % Side * Block, start + i / Side * Block));
                for (int i = 0; i < nodes.Length; i++)
                {
                    float x = start + (i % Side + 0.5f) * Block, z = start + i / Side * Block;
                    if (i / Side + 1 < Side) City.Segment(Street, nodes[i], nodes[i + Side], Vector3.forward, Vector3.back);
                    if (i % Side + 1 == Side) continue;
                    City.Segment(Street, nodes[i], nodes[i + 1], Vector3.right, Vector3.left);
                    City.House(Home, At(x, z + 16f), 180f);
                    City.House(Home, At(x, z - 16f), 0f);
                }
                Nodes[nodes[0]].m_flags |= NetNode.Flags.Outside;
                for (int i = 0; i < Loose; i++) City.Node(Street, At(start + 35f + i % 100 * Block, start + 35f + i / 100 * Block));
            }).ToString("0") + " ms.");
            Note("Its first steps take " + Time(delegate { for (int i = 0; i < 4; i++) City.Step(); }).ToString("0") + " ms.");
            NetManager net = NetManager.instance;
            Note(net.m_nodeCount + " nodes, " + net.m_segmentCount + " pieces of road and " + BuildingManager.instance.m_buildingCount + " buildings.");
        }

        /// <summary>One check without the rest of the game, turn by turn.</summary>
        private double Alone(CS1CityCheck.Settings settings)
        {
            Scan s = new Scan(settings);
            FieldInfo work = typeof(Scan).GetField("_work", Hidden);
            Dictionary<string, double> each = new Dictionary<string, double>();
            double longest = 0, follow = 0;
            string slow = "";
            int turns = 0;
            for (; turns < 5000 && !s.Finished; turns++)
            {
                double t = Time(s.Tick);
                object now = work.GetValue(s);
                string kind = now == null ? "nothing" : now.GetType().GetField("Kind").GetValue(now).ToString();
                double sum;
                each.TryGetValue(kind, out sum);
                each[kind] = sum + t;
                if (t > longest) { longest = t; slow = kind; }
                follow = Math.Max(follow, Time(s.Frame));
            }
            string all = "";
            foreach (KeyValuePair<string, double> e in each) all += " " + e.Key + " " + e.Value.ToString("0.0");
            Note("One check: " + s.Report.Milliseconds.ToString("0") + " ms of work in " + turns + " turns. The longest is " + longest.ToString("0.0") + " ms, in " + slow + ". Following takes at most " + follow.ToString("0.00") + " ms.");
            Note("In milliseconds:" + all);
            Check(s.Finished && s.Report.Failed == 0 && s.Report[Kind.Loose].Count == Loose, "the check is done, and finds the loose nodes: " + s.Report[Kind.Loose].Count);
            // One step of the city takes 17 ms at 60 frames in a second.
            Check(longest < 15, "the city hardly notices the longest turn");
            return s.Report.Milliseconds;
        }

        private void Look()
        {
            Note("Missing assets are looked for in " + Time(delegate { MissingAssets.Look(); }).ToString("0") + " ms.");
            Note("Everything is redrawn in " + Time(Fixes.RedrawAll).ToString("0") + " ms.");
        }

        // The city in a thread of its own

        /// <summary>In the game the city has its own thread. What only the main thread may touch fails there, and the two can get in each other's way.</summary>
        private IEnumerator Together()
        {
            VehicleInfo lorry = Stage.Vehicles.Find(delegate(VehicleInfo v) { return v.name == "Lorry"; });
            List<ushort> houses = new List<ushort>();
            for (int i = 1; i < Houses.Length; i += 100) if (Houses[i].m_flags != 0) houses.Add((ushort)i);
            for (int i = 0; i < 200; i++) City.Drive(lorry, houses[i], houses[(i * 7 + 90) % houses.Count]);
            City.Traffic = true;
            // The game has made all its parts before the city runs. Here the first who asks makes them, and that has to be the main thread.
            UnlockManager.Ensure();
            ElectricityManager.Ensure();
            Thread city = new Thread(delegate() { while (_runs) { City.Step(); _steps++; Thread.Sleep(2); } });
            city.IsBackground = true;
            _runs = true;
            city.Start();
            yield return StartMod();
            yield return Click(Top);
            int before = _steps;
            yield return Wait(1f);
            Note("The city takes " + (_steps - before) + " steps in a second.");

            yield return Click(Large);
            Check(Mod.IsChecking, "the check starts");
            before = _steps;
            float began = UnityEngine.Time.realtimeSinceStartup;
            while (Mod.IsChecking && UnityEngine.Time.realtimeSinceStartup < began + 40f) yield return null;
            Note("The check is over in " + (UnityEngine.Time.realtimeSinceStartup - began).ToString("0.0") + " s and " + (_steps - before) + " steps, with " + Mod.Findings.Report.Milliseconds.ToString("0") + " ms of work.");
            yield return Frames(3);
            string wrong = "";
            for (int i = 0; i < Kinds.Count; i++) if (Mod.Findings.HasFailed((Kind)i) || (Kind)i != Kind.Loose && Mod.Findings.Left((Kind)i) != 0) wrong += " " + (Kind)i + " " + Mod.Findings.Left((Kind)i);
            Check(wrong == "" && Mod.Findings.Left(Kind.Loose) == Loose, "it finds the same as alone:" + wrong + ", " + Mod.Findings.Left(Kind.Loose));

            Note("The list opens in " + Time(delegate { Mod.OpenKind(Kind.Loose); }).ToString("0.0") + " ms.");
            yield return Frames(3);
            yield return Point(Label(CS1CityCheck.Text.Kinds[(int)Kind.Loose]));
            Costs("with " + Loose + " places in the list");
            yield return All(true);
            yield return All(false);
            yield return Things();

            // The mod is turned off in the middle of a check.
            Mod.CheckCity();
            yield return Frames(5);
            yield return StopMod();
            yield return Wait(0.2f);
            _runs = false;
            city.Join();
            City.Traffic = false;
        }

        /// <summary>Removes everything in the list, or puts it back.</summary>
        private IEnumerator All(bool fix)
        {
            if (fix) Mod.FixAll(Kind.Loose); else Mod.UndoAll(Kind.Loose);
            yield return Frames(2);
            if (Mod.Repairs.Now == Repairs.Step.Asking) { yield return Click(Large); yield return Copy(true); }
            float began = UnityEngine.Time.realtimeSinceStartup;
            while (Mod.Repairs.Busy && UnityEngine.Time.realtimeSinceStartup < began + 10f) yield return null;
            yield return Frames(2);
            Note((fix ? "All of them are removed" : "They are back") + " in " + ((UnityEngine.Time.realtimeSinceStartup - began) * 1000f).ToString("0") + " ms: " + Mod.Message);
            Check(!Mod.IsTrouble && Mod.Findings.Left(Kind.Loose) == (fix ? 0 : Loose), "all of them");
        }

        /// <summary>Looks at a lot of things while they move, and takes some of them away.</summary>
        private IEnumerator Things()
        {
            yield return Turn(1);
            City.Look(At(0f, 0f), 420f, 50f, 0f);
            for (int i = 0; i < 12; i++) yield return Point(At(-60f + 10f * i, 3f * i));
            // Between two crossings.
            yield return Click(At(0f, Block / 2f));
            Check(Mod.View.Inspected != null && (Mod.View.Inspected.Id.NetSegment != 0 || Mod.View.Inspected.Id.NetNode != 0), "something is chosen on the map");
            Costs("with a road on the page");
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            for (int i = 1; i < cars.Length; i++)
                if ((cars[i].m_flags & Vehicle.Flags.Created) != 0) { Mod.Inspect(new InstanceID { Vehicle = (ushort)i }, true); yield return Wait(0.6f); break; }
            Check(Reads("Way") || Reads("Speed"), "a car that drives");
            Costs("with a car on the page");
            int roads = NetManager.instance.m_segmentCount;
            for (ushort i = 5000, gone = 0; gone < 4; i++)
            {
                if (Segments[i].m_flags == 0) continue;
                gone++;
                Mod.Inspect(new InstanceID { NetSegment = i }, false);
                Mod.RefreshInspected();
                yield return Frames(3);
                Mod.RemoveInspected();
                yield return Frames(3);
                Check(Mod.Repairs.Now == Repairs.Step.Asking, "it asks first");
                Mod.SayYes();
                yield return Settled();
                yield return Wait(0.2f);
            }
            Check(NetManager.instance.m_segmentCount == roads - 4, "four roads are gone: " + (NetManager.instance.m_segmentCount - roads));
            yield return Turn(3);
            Mod.RedrawAll();
            yield return Wait(0.5f);
            for (int page = 0; page < 4; page++) yield return Turn(page);
        }

        /// <summary>What the mod takes in a frame while the city runs.</summary>
        private void Costs(string when)
        {
            Action update = (Action)Delegate.CreateDelegate(typeof(Action), Mod, "Update"), late = (Action)Delegate.CreateDelegate(typeof(Action), Mod, "LateUpdate");
            List<double> all = new List<double>();
            // It looks at the city four times in a second.
            for (double until = UnityEngine.Time.realtimeSinceStartup + 1.3; UnityEngine.Time.realtimeSinceStartup < until;) all.Add(Time(delegate { update(); late(); }));
            all.Sort();
            all.Reverse();
            Note("The longest frames of the mod, " + when + ": " + all[0].ToString("0.00") + ", " + all[1].ToString("0.00") + ", " + all[2].ToString("0.00") + ", " + all[3].ToString("0.00") + " ms.");
            Check(all[1] < 3, "the mod is quick enough " + when);
        }

        // The old mod

        /// <summary>
        /// The searches of Broken Nodes Detector that look at everything at once. The game runs each of them in a single step, so the city stands
        /// still meanwhile. The two others follow the city, for 5 and 12.5 seconds.
        /// </summary>
        private double Old()
        {
            if (!File.Exists(Setup[3])) { Note("The old mod is not here."); return 0; }
            Assembly mod = Assembly.Load(File.ReadAllBytes(Setup[3]));
            double all = Search(mod, "GhostNodesTool.GhostNodes", "ProcessInternal") + Search(mod, "ShortSegmentsTool.ShortSegments", "ProcessInternal")
                + Search(mod, "DisconnectedBuildingsTool.DisconnectedBuildings", "CheckRoadAccess", "CollectDisconnectedBuildings") + Search(mod, "DisconnectedPublicTransportStopsTool.DisconnectedPublicTransportStops", "ProcessInternal");
            Note("Together " + all.ToString("0") + " ms.");
            return all;
        }

        private double Search(Assembly mod, string type, params string[] steps)
        {
            Type t = mod.GetType("BrokenNodeDetector.UI.Tools." + type, true);
            object search = Activator.CreateInstance(t);
            double all = 0;
            foreach (string step in steps)
            {
                IEnumerator work = (IEnumerator)t.GetMethod(step, Hidden | BindingFlags.Public).Invoke(search, null);
                all += Time(delegate { while (work.MoveNext()) { } });
            }
            Note("The old mod, " + t.Name + ": " + all.ToString("0") + " ms.");
            return all;
        }
    }
}
