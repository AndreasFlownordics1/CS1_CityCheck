using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using ColossalFramework.UI;
using CS1CityCheck;
using UnityEngine;
using Input = CS1CityCheck.Input;

namespace Bench
{
    /// <summary>Points at everything in the city, looks up numbers, and removes what can be removed.</summary>
    public class InspectTest : ModTest
    {
        protected override IEnumerator Play()
        {
            MakeCity();
            City.Look(At(-40f, 40f), 300f, 55f, 0f);
            City.Tools.CurrentTool = City.Tools.GetComponent<DefaultTool>();
            yield return StartMod();
            yield return Pointing();
            yield return Everything();
            yield return Driving();
            yield return Numbers();
            yield return Stopping();
            yield return Removing();
            yield return Underground();
            yield return Redrawing();
        }

        private ToolBase Tool { get { return City.Tools.CurrentTool; } }
        private bool Points { get { return Tool is PointTool; } }
        private InstanceID Seen { get { return Mod.View.Inspected == null ? InstanceID.Empty : Mod.View.Inspected.Id; } }
        private UITextField Number { get { foreach (UITextField f in All<UITextField>(Root)) return f; return null; } }

        private static InstanceID ANode(ushort i) { return new InstanceID { NetNode = i }; }
        private static InstanceID ARoad(ushort i) { return new InstanceID { NetSegment = i }; }
        private static InstanceID AHouse(ushort i) { return new InstanceID { Building = i }; }

        /// <summary>The piece of road that begins or ends in both of these places.</summary>
        private ushort RoadAt(float x1, float z1, float x2, float z2)
        {
            ushort a = NodeAt(x1, z1), b = NodeAt(x2, z2);
            for (int i = 0; i < 8; i++) { ushort s = Nodes[a].GetSegment(i); if (s != 0 && (Segments[s].m_startNode == b || Segments[s].m_endNode == b)) return s; }
            throw new Exception("There is no road there.");
        }

        private IEnumerator Hold(params KeyCode[] keys) { Input.Keys = keys; Input.PressedAt = -1; return Frames(3); }

        /// <summary>The name the game shows beside the mouse.</summary>
        private string Beside { get { return ToolBase.cursorInfoLabel != null && ToolBase.cursorInfoLabel.isVisible ? ToolBase.cursorInfoLabel.text : ""; } }

        private string Tells
        {
            get
            {
                string all = "";
                foreach (Fact f in Facts.About(Seen) ?? new List<Fact>()) all += f.Label + ": " + f.Value + (f.Link.IsEmpty ? "" : " >") + "; ";
                return all;
            }
        }

        private IEnumerator Pointing()
        {
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.I);
            Check(IsOpen && Mod.View.Page == View.Inspect && Points, "the shortcut opens the page and starts pointing");
            Check(Large.text == Text.StopPointing && Reads(Text.NothingChosen), "and the page says what to do");
            yield return Point(At(40f, 0f));
            ushort road = RoadAt(0f, 0f, 80f, 0f);
            Check(Beside.Contains(Names.Of(ARoad(road))) && Beside.Contains("Road " + road), "the road has its name beside the mouse: " + Beside.Replace("\n", " / "));
            yield return Shoot("1 pointing");
            Vector3 was = Stage.Flying.m_targetPosition;
            yield return Click(0);
            Check(Seen.NetSegment == road, "a click on a road tells about it");
            Check(Reads("Road " + road) && Reads(Names.Of(ARoad(road))), "with its name and its number");
            Check(Stage.Flying.m_targetPosition == was, "and the camera stays where it is");
            Check(Points, "and the player can go on pointing");
            CheckTexts("a road");
            Note("A road: " + Tells);
            Check(Tells.Contains("Length: 70.0 m") && Tells.Contains("Starts in: Node " + Segments[road].m_startNode), "with its length and its ends");
            yield return PointAway();
            yield return Shoot("2 a road");

            // What there is not room for.
            int count = Facts.About(Seen).Count;
            Check(count > 9, "there is more to tell than there is room for: " + count);
            yield return Point(Label("Asset"));
            yield return Point(Label("Length"), 0.5f, 0.5f);
            for (int i = 0; i < 8; i++) yield return Wheel(-1f);
            Check(Reads("State") || Reads("Created") || Reads(Facts.About(Seen)[count - 1].Label), "the wheel goes to the last line");
            CheckTexts("the end of the list");
            yield return Shoot("3 the end of the list");
            for (int i = 0; i < 8; i++) yield return Wheel(1f);
            Check(Reads("Asset"), "and back");

            // On to what it is joined to.
            string start = Names.Of(ANode(Segments[road].m_startNode));
            yield return Click(Row(start));
            Check(Seen.NetNode == Segments[road].m_startNode, "a line with a name leads on to what it is about");
            Check(Vector3.Distance(Stage.Flying.m_targetPosition, Nodes[Segments[road].m_startNode].m_position) < 1f, "and the camera follows");
            Note("A node: " + Tells);
        }

        private IEnumerator Everything()
        {
            yield return Point(At(-120f, 2f));
            yield return Hold(KeyCode.LeftControl);
            ushort near = NodeAt(-160f, 0f), other = NodeAt(-80f, 0f);
            yield return Point(At(-150f, 2f));
            Check(Beside.Contains("Node " + near), "with Ctrl it finds the node nearby: " + Beside.Replace("\n", " / "));
            yield return Click(0);
            Check(Seen.NetNode == near, "and tells about it");
            yield return Point(At(-88f, 2f));
            yield return Click(0);
            Check(Seen.NetNode == other, "and the next one");
            yield return Hold();
            ushort house = HouseAt(-120f, 16f);
            yield return Click(At(-120f, 18f) + Vector3.up * 2f);
            Check(Seen.Building == house, "a house: " + Seen.Type + " " + Seen.Index);
            Check(Tells.Contains("Road: ") && Tells.Contains("Kind: Residential, level 1"), "with its road and its kind: " + Tells);
            CheckTexts("a house");
            yield return PointAway();
            yield return Shoot("4 a house");

            ushort car = City.Drive(Named("Sedan"), HouseAt(-280f, 16f), HouseAt(120f, -16f));
            VehicleManager.instance.m_vehicles.m_buffer[car].m_flags |= Vehicle.Flags.Spawned;
            yield return Frames(3);
            Mod.Inspect(new InstanceID { Vehicle = car }, false);
            yield return Frames(3);
            Note("A car: " + Tells);
            Check(Reads("Vehicle " + car) && Tells.Contains("Way: "), "a car");
            CheckTexts("a car");
            yield return Point(Button(Text.Refresh));
            Check(Help == Text.NoRefreshHelp, "which is not worked out again: " + Help);
            yield return Shoot("5 a car");
            VehicleManager.instance.ReleaseVehicle(car);
            yield return Wait(0.7f);
            Check(Reads(Text.Gone) && !Has(Text.Show), "it says when it is gone");
            CheckTexts("something that is gone");
            yield return Shoot("6 gone");

            // The numbers follow the city.
            ushort road = RoadAt(0f, 0f, 80f, 0f);
            Mod.Inspect(ARoad(road), false);
            yield return Frames(2);
            Segments[road].m_trafficDensity = 77;
            yield return Wait(0.7f);
            Check(Reads("77%"), "the lines are read again while they are shown");
        }

        /// <summary>From a car to who drives it, from there back to the car, and to who owns one that is parked.</summary>
        private IEnumerator Driving()
        {
            CitizenManager people = CitizenManager.instance;
            Vehicle[] cars = VehicleManager.instance.m_vehicles.m_buffer;
            ushort home = HouseAt(-280f, 16f), car = City.Drive(Named("Sedan"), home, HouseAt(120f, -16f)), person, parked;
            uint who;
            people.CreateCitizen(out who, 90, 0, ref SimulationManager.instance.m_randomizer);
            people.CreateCitizenInstance(out person, ref SimulationManager.instance.m_randomizer, Stage.People[0], who);
            people.m_citizens.m_buffer[who].m_homeBuilding = home;
            people.m_citizens.m_buffer[who].SetVehicle(who, car, 0);
            // As when they got in, which was somewhere else.
            people.m_instances.m_buffer[person].m_frame0.m_position = people.m_instances.m_buffer[person].m_frame1.m_position = people.m_instances.m_buffer[person].m_frame2.m_position = people.m_instances.m_buffer[person].m_frame3.m_position = At(300f, 300f);
            cars[car].m_flags |= Vehicle.Flags.Spawned;
            string name = people.GetCitizenName(who), sedan = Names.Of(new InstanceID { Vehicle = car });
            Mod.Inspect(new InstanceID { Vehicle = car }, false);
            yield return Frames(3);
            Check(Tells.Contains("Belongs to: " + name + " >"), "a car tells whose it is: " + Tells);
            yield return Click(Row(name));
            yield return Frames(3);
            Check(Seen.CitizenInstance == person && Reads("Person " + person) && !Reads(Text.Gone), "and leads on to them: " + Seen.Type + " " + Seen.Index);
            Check(Tells.Contains("Lives in: ") && Tells.Contains("Rides in: " + sedan + " >"), "with their home and the car: " + Tells);
            Check(Vector3.Distance(Stage.Flying.m_targetPosition, cars[car].GetLastFramePosition()) < 1f, "the camera goes to the car, and not to where they got in");
            CheckTexts("somebody in a car");
            yield return PointAway();
            yield return Shoot("5 somebody in a car");
            yield return Click(Row(sedan));
            Check(Seen.Vehicle == car, "the car can be clicked too: " + Seen.Type + " " + Seen.Index);

            people.m_citizens.m_buffer[who].SetVehicle(who, 0, 0);
            VehicleManager.instance.ReleaseVehicle(car);
            people.m_instances.m_buffer[person].m_flags |= CitizenInstance.Flags.Character;
            VehicleManager.instance.CreateParkedVehicle(out parked, ref SimulationManager.instance.m_randomizer, Named("Sedan"), At(-40f, 6f), Quaternion.identity, who);
            Mod.Inspect(new InstanceID { ParkedVehicle = parked }, false);
            yield return Frames(3);
            Check(Reads("Parked car " + parked) && Tells.Contains("Belongs to: " + name + " >"), "a parked car leads to its owner: " + Tells);
            yield return Click(Row(name));
            Check(Seen.CitizenInstance == person && !Tells.Contains("Rides in") && Vector3.Distance(Stage.Flying.m_targetPosition, At(300f, 300f)) < 1f, "who is outside, where they walk: " + Tells);
            people.ReleaseCitizenInstance(person);
            Mod.Inspect(new InstanceID { ParkedVehicle = parked }, false);
            yield return Frames(3);
            Check(Tells.Contains("Belongs to: " + name + ";"), "of somebody at home there is only a name: " + Tells);
            yield return Click(Row(name));
            Check(Seen.ParkedVehicle == parked, "which leads nowhere");
            VehicleManager.instance.ReleaseParkedVehicle(parked);
            people.ReleaseCitizen(who);
            City.Look(At(-40f, 40f), 300f, 55f, 0f);
        }

        private VehicleInfo Named(string name) { return Stage.Vehicles.Find(delegate(VehicleInfo v) { return v.name == name; }); }

        /// <summary>Presses the keys one by one, and Enter at the end.</summary>
        private IEnumerator Type(string text)
        {
            yield return Click(Number);
            Check(UIView.activeComponent == Number, "a click in the field takes the keys");
            foreach (char c in text)
            {
                UIComponent now = UIView.activeComponent;
                // As the game makes them out of what is typed.
                object key = Activator.CreateInstance(typeof(UIKeyEventParameter), Hidden, null, new object[] { now, (KeyCode)c, c, false, false, false }, null);
                typeof(UITextField).GetMethod("OnKeyPress", Hidden).Invoke(now, new object[] { key });
                yield return null;
            }
            yield return Key(KeyCode.Return);
            yield return Frames(2);
        }

        private IEnumerator Numbers()
        {
            ushort node = NodeAt(0f, 160f), road = RoadAt(0f, 80f, 0f, 160f), house = HouseAt(40f, 16f);
            uint lane = Segments[road].m_lanes;
            uint[] numbers = { node, road, lane, house };
            InstanceID[] right = { ANode(node), ARoad(road), new InstanceID { NetLane = lane }, AHouse(house) };
            string bad = "";
            for (int i = 0; i < 4; i++)
            {
                yield return Click(Button(Text.FindKinds[i]));
                yield return Type("x" + numbers[i]);
                if (Seen != right[i]) bad += " " + Text.FindKinds[i] + " " + numbers[i] + " gives " + Seen.Type + " " + Seen.Index;
                CheckTexts("a " + Text.FindKinds[i].ToLowerInvariant());
                if (i == 2) { Note("A lane: " + Tells); yield return PointAway(); yield return Shoot("7 a lane"); }
            }
            Check(Facts.About(new InstanceID { NetLane = lane }).Exists(delegate(Fact f) { return f.Label == Text.FactStops && f.Value == "Bus"; }), "a sidewalk has stops for buses");
            Check(bad == "", "every kind can be found by its number, and letters are no numbers" + bad);
            Check(Vector3.Distance(Stage.Flying.m_targetPosition, Houses[house].m_position) < 1f, "and the camera goes there");
            yield return Type("49000");
            Check(Help == string.Format(Text.NotThere, 49000) && Seen.Building == house, "a number that is not there is told about: " + Help);
            yield return Type("9999999");
            Check(Help == string.Format(Text.NotThere, 9999999), "also one that is far too large: " + Help);
            yield return Type("0");
            Check(Help == string.Format(Text.NotThere, 0) && Number.text == "0", "and none at all: " + Help);
            Mod.Inspect(ARoad(road), false);
            yield return Frames(2);
            Check(Number.text == "", "the number goes away with something else on the page: " + Number.text);
            Mod.Inspect(AHouse(house), false);
            yield return Frames(2);
            // While the player types, the shortcuts are quiet.
            yield return Click(Number);
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.C);
            Check(IsOpen, "a shortcut does nothing while the player types");
            yield return Key(KeyCode.Escape);
            Check(IsOpen && Points && UIView.activeComponent == Root, "Esc first only leaves the field: " + UIView.activeComponent);
            foreach (UIButton b in All<UIButton>(Root)) if (b.text == Text.Show) { yield return Click(b); break; }
            Check(Vector3.Distance(Stage.Flying.m_targetPosition, Houses[house].m_position) < 1f, "Show goes there again");
        }

        private IEnumerator Stopping()
        {
            Check(Points, "the player is still pointing");
            yield return Point(At(40f, 0f));
            yield return Click(1);
            Check(!Points && Tool is DefaultTool && IsOpen && Large.text == Text.Point, "a right click gives the old tool back, and the window stays");
            yield return Click(Large);
            Check(Points && Large.text == Text.StopPointing, "the button starts again");
            yield return Click(Large);
            Check(!Points, "and stops");
            yield return Shortcut(KeyCode.LeftControl, KeyCode.LeftShift, KeyCode.I);
            Check(Points, "the shortcut does too");
            yield return Frames(3);
            yield return Key(KeyCode.Escape);
            Check(!Points && IsOpen, "Esc stops pointing first");
            yield return Key(KeyCode.Escape);
            Check(!IsOpen, "and then closes the window");
            Check(Tool is DefaultTool, "the game's own tool is back");

            // In the middle of building a road.
            City.Roads.m_prefab = Street;
            City.Tools.CurrentTool = City.Roads;
            yield return Frames(3);
            yield return Click(Top);
            Check(Points, "opening the page again starts pointing");
            yield return Turn(2);
            Check(Tool == City.Roads && City.Roads.m_prefab == Street, "another page gives the road tool back");
            yield return Turn(1);
            Check(Points, "and back again");
            City.Tools.CurrentTool = City.Roads;
            yield return Frames(3);
            Check(!Points && Large.text == Text.Point && IsOpen, "the player can pick another tool, and the page notices");
            yield return Click(Large);
            yield return Click(Icon(UiKit.Close));
            Check(Tool == City.Roads, "closing the window gives the tool back too");

            // The view that the player has chosen stays.
            City.Tools.CurrentTool = City.Tools.GetComponent<DefaultTool>();
            InfoManager.instance.SetCurrentMode(InfoManager.InfoMode.Traffic, InfoManager.SubInfoMode.Default);
            yield return Frames(4);
            yield return Click(Top);
            yield return Frames(4);
            Check(Points && InfoManager.instance.NextMode == InfoManager.InfoMode.Traffic, "the view of the traffic stays while pointing: " + InfoManager.instance.NextMode);
            yield return Click(Large);
            yield return Frames(4);
            Check(!Points && InfoManager.instance.NextMode == InfoManager.InfoMode.Traffic, "and afterwards: " + InfoManager.instance.NextMode);
            InfoManager.instance.SetCurrentMode(InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
            yield return Frames(4);
        }

        private IEnumerator Removing()
        {
            // Why some things can't be removed here.
            ushort line = City.Line(Stage.Lines[0], At(-300f, 5f), At(100f, 5f), At(-300f, 5f));
            City.Finish();
            yield return Frames(4);
            ushort stop = TransportManager.instance.m_lines.m_buffer[line].m_stops, part = City.Node(Street, At(-300f, 120f)), house = HouseAt(-280f, 16f);
            Houses[house].m_netNode = part;
            Dictionary<InstanceID, string> why = new Dictionary<InstanceID, string>();
            why[ANode(NodeAt(0f, 0f))] = Text.NodeHasRoadsHelp;
            why[new InstanceID { NetLane = Segments[RoadAt(0f, 0f, 80f, 0f)].m_lanes }] = Text.LaneHelp;
            why[AHouse(house)] = Text.BulldozeHelp;
            why[ANode(stop)] = Text.LineHelp;
            why[new InstanceID { TransportLine = line }] = Text.LineHelp;
            why[ANode(part)] = Text.PartOfHelp;
            string bad = "";
            foreach (KeyValuePair<InstanceID, string> w in why)
            {
                Mod.Inspect(w.Key, false);
                yield return Frames(2);
                yield return Point(Button(Text.Remove));
                if (Help != w.Value) bad += " " + w.Key.Type + ": " + Help;
                yield return Click(Button(Text.Remove));
                if (Mod.Repairs.Now != Repairs.Step.None) { bad += " " + w.Key.Type + " can be removed"; Mod.SayNo(); }
                CheckTexts("a " + w.Key.Type);
                if (w.Key.TransportLine != 0) { Note("A line: " + Tells); yield return PointAway(); yield return Shoot("8 a line"); }
            }
            Check(bad == "", "the page tells why something can't be removed" + bad);
            Houses[house].m_netNode = 0;

            ushort road = RoadAt(160f, 0f, 240f, 0f);
            Mod.Inspect(ARoad(road), false);
            yield return Frames(2);
            string name = Names.Number(ARoad(road));
            yield return Point(Button(Text.Remove));
            Check(Help == Text.DeleteHelp, "a road can be removed: " + Help);
            yield return Click(Button(Text.Remove));
            Check(Has(Text.Cancel) && Help == Text.AskRemoveOne + " " + Text.AskCopy + " " + Text.AskNoUndo, "it asks first, and says that it can't be undone: " + Help);
            CheckTexts("the question");
            yield return PointAway();
            yield return Shoot("9 the question");
            yield return Click(Button(Text.Cancel));
            Check(Segments[road].m_flags != 0 && !Has(Text.Cancel), "no is no");
            Mod.Inspect(ARoad(road), false);
            Mod.RemoveInspected();
            yield return Frames(2);
            yield return Click(Large);
            yield return Copy(true);
            Check(Segments[road].m_flags == 0 && Help.StartsWith(string.Format(Text.Deleted, name)), "yes removes it, after the copy: " + Help);
            Check(Reads(Text.Gone), "and the page says that it is gone");
            CheckTexts("after removing");
            yield return PointAway();
            yield return Shoot("10 removed");

            // It is another one by the time the player says yes.
            road = RoadAt(80f, 0f, 160f, 0f);
            Mod.Inspect(ARoad(road), false);
            Mod.RemoveInspected();
            uint lanes = Segments[road].m_lanes;
            Segments[road].m_lanes = NetManager.instance.m_lanes.m_buffer[lanes].m_nextLane;
            Mod.SayYes();
            yield return Settled();
            Check(Segments[road].m_flags != 0 && Mod.Message == Text.NotDeleted, "a road that has taken its number is left alone: " + Mod.Message);
            Segments[road].m_lanes = lanes;
            Mod.Inspect(ANode(NodeAt(0f, 0f)), false);
            Check(Mod.Message == null, "and the message goes with the next one");

            // TM:PE has only changed its rules. It is the same road.
            City.Road(Street, At(700f, 400f), At(780f, 400f));
            City.Finish();
            road = RoadAt(700f, 400f, 780f, 400f);
            Mod.Inspect(ARoad(road), false);
            Mod.RemoveInspected();
            TrafficManagerTouches(road);
            Mod.SayYes();
            yield return Settled();
            Check(Segments[road].m_flags == 0, "a road that TM:PE has changed since the question is removed: " + Mod.Message);
        }

        /// <summary>What lies under the ground is only seen in a view of its own.</summary>
        private IEnumerator Underground()
        {
            NetInfo pipe = Net("Water Pipe");
            ushort[] pipes = City.Road(pipe, At(-200f, 60f), At(-100f, 60f));
            City.Finish();
            yield return Click(Button("Road"));
            yield return Type(pipes[0].ToString());
            yield return Frames(4);
            Check(Seen.NetSegment == pipes[0] && InfoManager.instance.NextMode == InfoManager.InfoMode.Water, "a pipe is shown in the view of the water: " + InfoManager.instance.NextMode);
            CheckTexts("a pipe");
            yield return Shoot("11 a pipe");
            yield return Type(RoadAt(0f, 0f, 80f, 0f).ToString());
            yield return Frames(4);
            Check(InfoManager.instance.NextMode == InfoManager.InfoMode.None, "and the view goes with the next road: " + InfoManager.instance.NextMode);
            yield return Type(pipes[0].ToString());
            yield return Frames(4);
            yield return Turn(0);
            yield return Frames(4);
            Check(InfoManager.instance.NextMode == InfoManager.InfoMode.None, "or with another page: " + InfoManager.instance.NextMode);
            yield return Turn(1);
        }

        private IEnumerator Redrawing()
        {
            ushort road = RoadAt(0f, 0f, 80f, 0f);
            Mod.Inspect(ARoad(road), false);
            yield return Frames(2);
            uint built = Segments[road].m_buildIndex;
            yield return Click(Button(Text.Refresh));
            Check(Help == Text.Refreshed && Segments[road].m_buildIndex == built, "Refresh works it out again and changes nothing: " + Help);
            yield return PointAway();
            Check(Help == Text.Refreshed, "and says so until the mouse points at something else: " + Help);
            yield return Point(Button(Text.Refresh));
            Check(Help == Text.RefreshHelp, "the help comes back when the mouse moves: " + Help);
            yield return Click(Button(Text.RedrawAll));
            Check(Help == Text.Redrawn, "all roads are drawn again: " + Help);
            yield return Frames(20);
            CheckTexts("after drawing again");
        }
    }
}
