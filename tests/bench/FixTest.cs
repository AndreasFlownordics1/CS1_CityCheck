using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework;
using CS1CityCheck;
using UnityEngine;

namespace Bench
{
    /// <summary>Puts faults right and back again, one and all of them, and looks at what became of them and of everything around them.</summary>
    public class FixTest : ModTest
    {
        protected override IEnumerator Play()
        {
            MakeCity();
            yield return StartMod();
            Mod.ToggleWindow();
            // Only the cars need it, and it takes most of the time.
            Mod.Change(delegate(CS1CityCheck.Settings s) { s.Traffic = false; });
            yield return Double();
            yield return Short();
            yield return Loose();
            yield return Restless();
            yield return Lines();
            yield return Broken();
            yield return Stuck();
            yield return Errors();
        }

        // What the city holds

        /// <summary>A piece of road as a player knows it, without its number.</summary>
        private string Road(ushort i)
        {
            NetSegment s = Segments[i];
            InstanceID id = new InstanceID { NetSegment = i };
            // Of two in the same place the game shows the name on the one with the highest number, and what comes back gets any number.
            return (s.m_flags & ~(NetSegment.Flags.NameVisible1 | NetSegment.Flags.NameVisible2)) + " " + s.Info.name + " " + Nodes[s.m_startNode].m_position + " " + Nodes[s.m_endNode].m_position + " " + s.m_startDirection.ToString("F4") + " " + s.m_endDirection.ToString("F4")
                + " built " + s.m_buildIndex + " " + s.m_modifiedIndex + " seed " + s.m_nameSeed + " called " + NetManager.instance.GetSegmentName(i) + " " + InstanceManager.instance.GetName(id) + " long " + s.m_averageLength.ToString("F3");
        }

        /// <summary>Every road, node and stop in the city, in an order of its own.</summary>
        private List<string> Everything
        {
            get
            {
                List<string> all = new List<string>();
                for (int i = 1; i < Segments.Length; i++) if (Segments[i].m_flags != 0 && Nodes[Segments[i].m_startNode].m_transportLine == 0) all.Add(Road((ushort)i));
                for (int i = 1; i < Nodes.Length; i++)
                {
                    NetNode n = Nodes[i];
                    if (n.m_flags != 0 && n.m_transportLine == 0) all.Add(n.m_flags + " " + n.Info.name + " " + n.m_position + " built " + n.m_buildIndex + " roads " + n.CountSegments() + " up " + n.m_elevation);
                }
                for (int i = 1; i < 256; i++) if (TransportManager.instance.m_lines.m_buffer[i].m_flags != 0) all.Add(Line((ushort)i));
                all.Sort();
                return all;
            }
        }

        private static string Line(ushort i)
        {
            TransportLine l = TransportManager.instance.m_lines.m_buffer[i];
            string s = "line " + i + " " + (l.m_flags & TransportLine.Flags.Complete);
            for (int k = 0; k < l.CountStops(i); k++) s += " " + Nodes[l.GetStop(k)].m_position;
            return s;
        }

        /// <summary>What is new in the city and what is gone.</summary>
        private string Since(List<string> before)
        {
            List<string> now = Everything, gone = new List<string>();
            foreach (string s in before) if (!now.Remove(s)) gone.Add(s);
            string all = "";
            foreach (string s in gone) all += "\n    gone: " + s;
            foreach (string s in now) all += "\n    new: " + s;
            return all;
        }

        private List<Place> Open(Kind k)
        {
            Mod.OpenKind(k);
            return Mod.Findings[k];
        }

        private void Says(string what) { Check(Mod.Message == what, "the mod says \"" + what + "\", and not \"" + Mod.Message + "\""); }

        /// <summary>Clicks the button of one place and waits.</summary>
        private IEnumerator Act(Place p)
        {
            Check(Mod.CanAct(p), "there is a button for " + Told(p));
            Mod.Act(p);
            Check(Mod.Repairs.Now != Repairs.Step.Asking, "one thing that can be undone is done without a question");
            yield return Settled();
        }

        private IEnumerator Answer(bool yes)
        {
            Check(Mod.Repairs.Now == Repairs.Step.Asking, "the mod asks first");
            if (yes) Mod.SayYes(); else Mod.SayNo();
            yield return Settled();
        }

        // The kinds

        private IEnumerator Double()
        {
            // Three in the same place as another, each with something of its own.
            ushort[] first = new ushort[3], extra = new ushort[3];
            NetInfo[] kinds = { Street, Net("Oneway Road"), Net("Pedestrian Pavement") };
            for (int i = 0; i < 3; i++)
            {
                first[i] = City.Road(kinds[i], At(400f, 200f - 60f * i), At(480f, 200f - 60f * i))[0];
                extra[i] = City.Road(kinds[i], At(400f, 200f - 60f * i), At(480f, 200f - 60f * i))[0];
            }
            // The other way round.
            Segments[extra[1]].m_flags |= NetSegment.Flags.Invert;
            Segments[extra[0]].m_flags |= NetSegment.Flags.HeavyBan | NetSegment.Flags.CustomName;
            InstanceManager.instance.SetName(new InstanceID { NetSegment = extra[0] }, "Long Lane");
            City.Finish();
            yield return CheckCity();
            List<Place> found = Open(Kind.Double);
            Check(found.Count == 3, "three double roads are found, and not " + found.Count);
            Place lane = found.Find(delegate(Place p) { return p.Id.NetSegment == extra[0]; });
            Check(lane != null && Names.Of(lane) == "Long Lane", "the extra one is the one that was built last");
            List<string> before = Everything;

            // The first change of the city: a copy that fails, one that works, and then the change.
            Mod.Act(lane);
            yield return Copy(false);
            Says(Text.CopyFailed);
            Check(Mod.IsTrouble && !lane.Fixed && Since(before) == "", "without a copy nothing is changed" + Since(before));
            Mod.Act(lane);
            Check(!Mod.CanAct(found[1]) && Mod.ToFix(Kind.Double).Count == 0, "nothing else can be changed meanwhile");
            Mod.CheckCity();
            Check(!Mod.IsChecking, "the city cannot be checked meanwhile");
            yield return Copy(true);
            Check(CopyName.StartsWith("Bench (before City Check 20"), "the copy has a name that tells what it is, and not " + CopyName);
            Says(string.Format(Text.DoneRemoved, 1) + " " + string.Format(Text.Copied, CopyName));
            Check(lane.Fixed && Segments[extra[0]].m_flags == 0 && Segments[first[0]].m_flags != 0 && Everything.Count == before.Count - 1, "only the extra road is gone" + Since(before));
            Check(Segments[first[0]].m_averageLength > 79f && Nodes[Segments[first[0]].m_startNode].CountSegments() == 1, "the other one fills its place again");
            Check(Names.Of(lane) == "Long Lane", "the list still tells what it was called, and not " + Names.Of(lane));
            Check(Mod.Findings.Left(Kind.Double) == 2, "two are left");

            yield return Act(lane);
            Says(string.Format(Text.DoneUndone, 1));
            City.Finish();
            Check(!lane.Fixed && Since(before) == "", "the road comes back as it was" + Since(before));
            Check(Mod.Findings.Left(Kind.Double) == 3 && Road(lane.Id.NetSegment).Contains("Long Lane"), "with its name");

            Mod.FixAll(Kind.Double);
            Says(string.Format(Text.AskRemove, 3) + " " + Text.AskUndo);
            yield return Answer(false);
            Check(Since(before) == "" && Mod.Message == null, "no means no" + Since(before));
            Mod.FixAll(Kind.Double);
            yield return Answer(true);
            Says(string.Format(Text.DoneRemoved, 3));
            Check(BenchSave.Name == null, "one copy is enough");
            Check(Everything.Count == before.Count - 3 && Mod.Findings.Left(Kind.Double) == 0 && Mod.ToFix(Kind.Double).Count == 0, "all three are gone" + Since(before));
            Mod.UndoAll(Kind.Double);
            yield return Settled();
            Says(string.Format(Text.DoneUndone, 3));
            City.Finish();
            Check(Since(before) == "", "all three come back as they were" + Since(before));

            // TM:PE counts up the number that a road was built with, whenever its arrows, lanes or rules change. It is still the same road.
            foreach (Place p in found) TrafficManagerTouches(p.Id.NetSegment);
            before = Everything;
            Check(found.TrueForAll(delegate(Place p) { return !Findings.IsGone(p) && Mod.CanAct(p); }), "roads that TM:PE has changed are still in the list, with a button");
            Mod.FixAll(Kind.Double);
            yield return Answer(true);
            Says(string.Format(Text.DoneRemoved, 3));
            Check(Everything.Count == before.Count - 3, "and they are removed" + Since(before));
            Mod.UndoAll(Kind.Double);
            yield return Settled();
            City.Finish();
            Check(Since(before) == "", "and come back as they were" + Since(before));
            // What has come back is a new road for the game. The list has to know that one too.
            foreach (Place p in found) TrafficManagerTouches(p.Id.NetSegment);
            Check(found.TrueForAll(delegate(Place p) { return !Findings.IsGone(p) && Mod.CanAct(p); }), "also after they have come back");

            // The player builds on while the list is open.
            Place one = found[0], two = found[1], three = found[2];
            NetManager.instance.ReleaseSegment(ushort.Parse(one.Detail.Substring(one.Detail.LastIndexOf(' ') + 1)), true);
            ushort same = two.Id.NetSegment;
            two.Built++;
            City.Finish();
            before = Everything;
            Mod.FixAll(Kind.Double);
            yield return Answer(true);
            Says(string.Format(Text.DoneRemoved, 1) + " " + string.Format(Text.DoneSome, 1));
            Check(!one.Fixed && Segments[one.Id.NetSegment].m_flags != 0, "a road that is the only one by now stays");
            Check(!two.Fixed && Segments[same].m_flags != 0, "a new road with the number of an old one stays");
            Check(three.Fixed && Segments[three.Id.NetSegment].m_flags == 0, "the third is still removed");
            City.Finish();
            yield return CheckCity();
            Finds("one is left after that", "Double road " + same + ": ?");
            Mod.FixAll(Kind.Double);
            yield return Answer(true);
        }

        private IEnumerator Short()
        {
            // One at the end of a street and one between two of them.
            City.Road(Street, At(400f, -100f), At(480f, -100f));
            ushort end = City.Node(Street, At(480.06f, -100f));
            ushort first = City.Segment(Street, NodeAt(480f, -100f), end, Vector3.right, Vector3.left);
            City.Road(Street, At(400f, -160f), At(440f, -160f));
            City.Road(Street, At(440.08f, -160f), At(480f, -160f));
            ushort second = City.Segment(Street, NodeAt(440f, -160f), NodeAt(440.08f, -160f), Vector3.right, Vector3.left);
            City.Finish();
            yield return CheckCity();
            Finds("both short roads are found", "Short road " + first + ": " + string.Format(Text.ShortBy, Text.Number(0.06f, 2)), "Short road " + second + ": " + string.Format(Text.ShortBy, Text.Number(0.08f, 2)));
            Open(Kind.Short);
            List<string> before = Everything;
            Place p = Mod.Findings[Kind.Short].Find(delegate(Place o) { return o.Id.NetSegment == first; });
            yield return Act(p);
            Check(Segments[first].m_flags == 0 && Nodes[end].m_flags == 0 && Nodes[NodeAt(480f, -100f)].CountSegments() == 1, "the piece is gone, and the node that nothing else needs");
            yield return Act(p);
            City.Finish();
            Check(Since(before) == "", "both come back as they were" + Since(before));
            Mod.FixAll(Kind.Short);
            yield return Answer(true);
            City.Finish();
            yield return CheckCity();
            // Without the piece between them the two streets end in front of each other.
            Finds("no short road is left", "Apart node ?");
            NetManager.instance.ReleaseSegment(City.Road(Street, At(400f, -160f), At(440f, -160f))[0], false);
            foreach (float x in new float[] { 440f, 480f }) { ushort n = City.NodeAt(Street, At(x, -160f)); if (n != 0) for (int k = 0; k < 8; k++) if (Nodes[n].GetSegment(k) != 0) NetManager.instance.ReleaseSegment(Nodes[n].GetSegment(k), false); }
            City.Finish();
        }

        private IEnumerator Loose()
        {
            for (int i = 0; i < 3; i++) Nodes[City.Node(i == 1 ? Net("Water Pipe") : Street, At(560f, 40f * i))].m_elevation = (byte)(12 * i);
            City.Finish();
            yield return CheckCity();
            List<Place> found = Open(Kind.Loose);
            Check(found.Count == 3, "three loose nodes are found, and not " + found.Count);
            List<string> before = Everything;
            yield return Act(found[1]);
            Check(Everything.Count == before.Count - 1, "one node is gone" + Since(before));
            Mod.UndoAll(Kind.Loose);
            yield return Settled();
            Check(Since(before) == "", "the node comes back as it was" + Since(before));
            // The player uses one of them. A node that comes back has another number.
            ushort used = NodeAt(560f, 80f);
            City.Segment(Street, used, City.Node(Street, At(640f, 80f)), Vector3.right, Vector3.left);
            City.Finish();
            Mod.FixAll(Kind.Loose);
            yield return Answer(true);
            Says(string.Format(Text.DoneRemoved, 2) + " " + string.Format(Text.DoneSome, 1));
            Check(Nodes[used].CountSegments() == 1 && Mod.IsTrouble, "a node with a road by now stays");
            yield return CheckCity();
            Finds("no loose node is left");
        }

        /// <summary>The same end of a path as in the test of the check.</summary>
        private IEnumerator Restless()
        {
            NetInfo path = Net("Pedestrian Pavement");
            City.Road(Street, At(791f, -60f) + Vector3.up * 3f, At(791f, 60f) + Vector3.up * 3f);
            City.Road(Street, At(810.4f, -60f) + Vector3.up * 0.5f, At(810.4f, 60f) + Vector3.up * 0.5f);
            City.Road(path, At(800f, 0f), At(800f, -120f));
            ushort end = City.NodeAt(path, At(800f, 0f));
            City.Finish();
            yield return CheckCity();
            Finds("the restless node is found", "Restless node " + end + ": ?");
            Place p = Open(Kind.Restless)[0];
            yield return Act(p);
            Says(string.Format(Text.DoneHeld, 1));
            City.Finish();
            City.Finish();
            Check(!NetManager.instance.m_nodesUpdated && Nodes[end].m_lane == 0 && Mathf.Abs(Nodes[end].m_position.y - 60f) < 0.1f, "the node has come to rest on the ground, at " + Nodes[end].m_position);
            yield return CheckCity();
            Finds("nothing is restless any more");
            // The list is new, but the old place can still be put back from it.
            Check(Mod.Findings[Kind.Restless].Count == 0, "the new list is empty");
            Fixes.All(Kind.Restless, new List<Place>(new Place[] { p }), true);
            City.Finish();
            Check(NetManager.instance.m_nodesUpdated && (Nodes[end].m_flags & NetNode.Flags.ForbidLaneConnection) == 0, "it is as restless as before when that is undone");
            yield return CheckCity();
            Open(Kind.Restless);
            Mod.FixAll(Kind.Restless);
            Says(Text.AskHoldOne + " " + Text.AskUndo);
            yield return Answer(true);
            City.Finish();
        }

        private IEnumerator Lines()
        {
            City.Road(Street, At(-240f, -200f), At(-160f, -200f));
            TransportInfo bus = Stage.Lines[0];
            Vector3 west = At(-300f, 5f), island = At(-200f, -205f), turn = At(180f, 5f), back = At(100f, -5f);
            City.Road(Net("Oneway Road"), At(80f, 0f), At(80f, 80f), At(160f, 80f), At(160f, 0f));
            Vector3 block = At(120f, 75f), corner = At(120f, 5f), side = At(85f, 40f);
            ushort empty = City.Line(bus), open = City.Line(bus, west, turn), two = City.Line(bus, west, island, west), round = City.Line(bus, island, block, corner, side, island);
            City.Finish();
            yield return Wait(0.3f);
            City.Finish();
            yield return CheckCity();
            List<Place> found = Open(Kind.Line);
            string told = "";
            foreach (Place p in found) told += "\n    " + Told(p);
            Note("Lines:" + told);
            Check(!Mod.CanAct(found.Find(delegate(Place p) { return p.Id.TransportLine == open; })), "a line that is not finished has no button");
            foreach (ushort line in new ushort[] { two, round })
                for (int k = 0; k < 2; k++)
                {
                    ushort l = line;
                    int number = k + 1;
                    Place p = found.Find(delegate(Place o) { return o.Id.TransportLine == l && o.Count == number; });
                    if (p == null) { Check(false, "stop " + number + " of line " + line + " is found"); continue; }
                    string before = Line(line);
                    yield return Act(p);
                    string without = Line(line);
                    yield return Act(p);
                    Check(without != before && Line(line) == before, "the stop comes back in its place\n    before:  " + before + "\n    without: " + without + "\n    after:   " + Line(line));
                    Check(Nodes[p.Stop].m_transportLine == line, "the place knows its new stop");
                }
            City.Finish();
            yield return Wait(0.3f);
            City.Finish();
            Place gone = found.Find(delegate(Place p) { return p.Id.TransportLine == empty; });
            Mod.Act(gone);
            Says(Text.AskRemoveOne + " " + Text.AskNoUndo);
            yield return Answer(true);
            Check(TransportManager.instance.m_lines.m_buffer[empty].m_flags == 0 && gone.Fixed && !Mod.CanAct(gone), "an empty line is removed for good");
            for (ushort i = 1; i < 256; i++) TransportManager.instance.ReleaseLine(i);
            City.Finish();
            yield return CheckCity();
            Finds("nothing is wrong with the lines");
        }

        private IEnumerator Broken()
        {
            ushort[] r = new ushort[7];
            for (int i = 0; i < r.Length; i++) r[i] = City.Road(Street, At(-600f + 100f * i, -600f), At(-600f + 100f * i, -560f), At(-600f + 100f * i, -520f))[1];
            City.Finish();
            FastList<PrefabCollection<NetInfo>.PrefabData> known = (FastList<PrefabCollection<NetInfo>.PrefabData>)typeof(PrefabCollection<NetInfo>).GetField("m_simulationPrefabs", Hidden).GetValue(null);
            ushort nobody = (ushort)known.m_size;
            known.Add(new PrefabCollection<NetInfo>.PrefabData { m_name = "Gone", m_refcount = 1 });
            Segments[r[0]].m_infoIndex = nobody;
            Segments[r[1]].m_endNode = Segments[r[1]].m_startNode;
            Nodes[Segments[r[2]].m_endNode].m_flags = NetNode.Flags.None;
            Segments[r[3]].m_lanes = Segments[r[4]].m_lanes;
            Nodes[Segments[r[5]].m_endNode].m_position.x = float.NaN;
            ushort free = 1;
            while (Segments[free].m_flags != 0) free++;
            ushort holds = Segments[r[6]].m_endNode;
            Nodes[holds].m_segment7 = free;
            string fine = Road(r[4]);
            yield return CheckCity();
            List<Place> found = Open(Kind.Broken);
            string told = "";
            foreach (Place p in found) told += "\n    " + Told(p);
            Note("Damaged:" + told);
            Mod.FixAll(Kind.Broken);
            Says(string.Format(Text.AskRemove, found.Count) + " " + Text.AskNoUndo);
            yield return Answer(true);
            Note(Mod.Message);
            City.Finish();
            yield return CheckCity();
            Finds("nothing is damaged any more");
            Check(Road(r[4]) == fine && new RoadChecks(null).OwnsLanes(r[4]), "the road next to them has kept its lanes");
            Check(Segments[r[6]].m_flags != 0 && Nodes[holds].m_segment7 == 0, "a good road stays when its node lets go of a missing one");
            for (int i = 0; i < r.Length; i++) Check(City.NodeAt(Street, At(-600f + 100f * i, -600f)) != 0, "the good part of road " + i + " is still there");
        }

        private IEnumerator Stuck()
        {
            Mod.Change(delegate(CS1CityCheck.Settings s) { s.CopyFirst = false; s.Traffic = true; });
            VehicleInfo sedan = Stage.Vehicles.Find(delegate(VehicleInfo v) { return v.name == "Lorry"; });
            ushort from = HouseAt(-280f, 16f), to = HouseAt(40f, 16f), car = City.Drive(sedan, from, to);
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            cars[car].m_flags |= Vehicle.Flags.Spawned;
            int steps = 0;
            City.Always = delegate
            {
                if (steps++ % 32 < 16) cars[car].m_flags |= Vehicle.Flags.WaitingPath; else cars[car].m_flags &= ~Vehicle.Flags.WaitingPath;
            };
            yield return CheckCity();
            City.Always = null;
            Finds("a car that is stuck is found", "Stuck car " + car + ": ?");
            yield return Act(Open(Kind.Stuck)[0]);
            Check(cars[car].m_flags == 0 && !Mod.CanAct(Mod.Findings[Kind.Stuck][0]), "it is gone, and cannot come back");
            // Those that only a builder can put right.
            City.House(Home, At(400f, 400f), 0f);
            City.Finish();
            yield return CheckCity();
            List<Place> homes = Open(Kind.NoAccess);
            Check(homes.Count == 1 && !Mod.CanAct(homes[0]) && Mod.ToFix(Kind.NoAccess).Count == 0, "a house without a road has no button");
        }

        /// <summary>The game can fail in the middle of a list.</summary>
        private IEnumerator Errors()
        {
            Mod.Change(delegate(CS1CityCheck.Settings s) { s.Traffic = false; });
            for (int i = 0; i < 3; i++) City.Node(Street, At(700f, 40f * i));
            City.Finish();
            yield return CheckCity();
            List<Place> found = Open(Kind.Loose);
            Mod.FixAll(Kind.Loose);
            yield return Answer(true);
            Check(Mod.Findings.Left(Kind.Loose) == 0 && BenchSave.Name == null, "nothing is saved when the player does not want a copy");
            // They go back in the opposite order, so the first one that goes back is the last.
            found[1].Back = delegate { throw new Exception("On purpose."); };
            Expect("[CS1_CityCheck] Putting right stopped at Loose");
            Mod.UndoAll(Kind.Loose);
            yield return Settled();
            Says(string.Format(Text.DoneUndone, 1) + " " + string.Format(Text.DoneSome, 2));
            Check(!found[2].Fixed && found[1].Fixed && found[0].Fixed, "an error stops the rest, and what is done is known");
            Check(Mod.Problem == null, "the mod goes on");
        }
    }
}
