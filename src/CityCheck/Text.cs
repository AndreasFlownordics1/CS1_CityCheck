using System.Globalization;

namespace CS1CityCheck
{
    /// <summary>All text the player can read, in one place so it can be translated later.</summary>
    public static class Text
    {
        public const string Name = "CS1_CityCheck";
        public const string Title = "City Check";
        public const string Description = "Finds what is wrong in a city, shows it on the map and puts it right when you say so. Also tells you all about a road, a node or a building, and how close the city is to the game's limits. Keeps the game open with thousands of assets. Opens with Ctrl+Shift+C.";

        // The window
        // None of them is called Check. It would look like the button that starts one, and a click on the page that is open does nothing.
        public static readonly string[] Pages = { "Overview", "Inspect", "Limits", "Settings" };
        public const string OpenTip = "Finds what is wrong in the city ({0})";
        public const string OpenTipNoKey = "Finds what is wrong in the city";
        public const string CloseHelp = "Closes the window. Esc does the same.";
        public const string Broken = "{0} has stopped after an error. The rest still works. The log of the game tells why.";
        public const string WindowStopped = "The window has stopped after an error. Try to open it again. If that does not help, the log of the game tells why, in the lines that begin with [CS1_CityCheck].";
        public static readonly string[] Parts = { "The check", "Putting things right", "The marks on the map", "Inspecting", "The window", "The button" };
        public const string OldMod = "{0} is on too. This mod does the same, so you only need one of them.";
        public const string OldMods = "{0} are on too. You only need this one.";

        // The kinds of problems, in the order of Kind
        public static readonly string[] Kinds =
        {
            "Missing assets", "Errors", "Restless nodes", "Damaged roads", "Cut off buildings", "Gaps between roads", "Missing connections",
            "Transport lines", "Trips that fail", "Stuck people and cars", "Very short roads", "Double roads", "Loose nodes"
        };
        public static readonly string[] KindsHelp =
        {
            "Things in the city that the game has no asset for. The game takes them out without a word.",
            "What has failed since the game was started, and which mod it comes from.",
            "Nodes that are built again all the time. They cost speed for as long as the city runs.",
            "Roads and nodes that have lost their hold on each other. Traffic stops there, or the game fails.",
            "Buildings on roads that no car can drive to from the outside, or away from.",
            "Roads that look joined, with a small gap between them that nobody can cross.",
            "Buildings without a road, a path, a pipe or something else they can't work without.",
            "Lines that aren't finished, and stops that the vehicles have no way to.",
            "Buildings that people and cars look for a way to or from, without finding any.",
            "People and cars that stand still and look for a new way again and again.",
            "Pieces of road shorter than 10 centimetres. Traffic can stop there.",
            "Two pieces of road in the same place. Cars see a crossing where there is none.",
            "Nodes without any road. You can't see them, but they count towards the limit of the game."
        };
        /// <summary>What it means, and what to do about it.</summary>
        public static readonly string[] KindsMore =
        {
            "The game had no asset for these, so it left them out. To get them back, don't save. Turn the assets on and open the city again. If you save over the old file, they are gone for good.",
            "Each line is one error. One that comes back again and again slows the game down. Turn off the mod it comes from, or look for a newer version of it. The whole text is in the report.",
            "The game builds these again many times a second. Most often a path ends too close to a road and can't decide whether to join it. Hold it still here, or move the end of the path.",
            "These have lost their hold on what is around them. Remove them and build them again. This can't be undone, so look at the copy of the city if something goes wrong.",
            "Each line is an area. Choose one to see its roads marked on the map. Look for a one-way road that points the wrong way, or a road that doesn't join the others.",
            "Nobody can cross the gap. Remove the last piece of road and build it again, all the way to the other one. Two roads may also end this close on purpose.",
            "The game says the same with an icon above most of them. Homes, shops, offices and factories get no icon when they lack a road, so you only see them here.",
            "Drag the stop to another place or join the road to it. A line needs at least two stops, and it has to end where it starts. An empty line is only in the way and can be removed.",
            "Their trips were given up while the city was watched. Look at the roads, paths and stops around them. After a fresh change to the roads a few trips always fail.",
            "Removing them does no harm. People go home, and the buildings send new cars. If they come back in the same place, look at the roads and paths there.",
            "Remove them, and then build the road between the pieces on each side again. Without that last step the road isn't joined.",
            "The newest of the two is listed. Look at both before you remove it, because one of them can be a kind of road you want to keep.",
            "They do no harm. If there are many, removing them makes room for more roads."
        };
        public const string NotLooked = "Not checked yet";
        public const string TurnedOff = "You have turned this one off on the page with settings.";
        public const string NotPossible = "It could not be checked. The log of the game tells why.";
        public const string TooSlow = "The city stood still, so there was nothing to see. Check again and let it run.";

        // The check
        public const string Check = "Check the city";
        public const string CheckAgain = "Check again";
        public const string Cancel = "Cancel";
        public const string CheckHelp = "Looks through the whole city and changes nothing. It takes a few seconds, and you can play on.";
        public const string CheckRunsHelp = "Looks through the whole city and changes nothing. The city runs for about 15 seconds, also if it is paused.";
        public const string CancelHelp = "Stops the check. What the last one found stays.";
        public const string StateNew = "Not checked yet";
        public const string StateLooking = "Looking at roads and buildings";
        public const string StateWatching = "Watching the traffic, {0} s left";
        public const string StateNodes = "Watching the nodes, {0} s left";
        public const string StatePaused = "Paused. Let the city run to go on";
        public const string StateFine = "Nothing is wrong";
        public const string StateOne = "1 thing to look at";
        public const string StateMany = "{0} things to look at";
        public const string StateFixed = "All of it is done";
        public const string StateSome = "Not everything is checked";
        public const string NewsMissing = "The game has left something out of this city. Click to see what.";
        public const string NewsErrors = "Something fails again and again. Click to see what.";
        public const string NewsMemory = "The computer is almost out of memory. Save the city now, and click to see more.";
        public const string MemoryShort = "Only {0} GB of memory is left, and the game stops when there is none. Save the city now.";
        public const string NewsDone = "The check is done: {0}. Click to see them.";
        public const string Report = "Save report";
        public const string ReportHelp = "Writes everything that was found in a text file and shows you where it is.";
        public const string ReportDone = "The report is saved as {0}.";
        public const string ReportFailed = "The report could not be saved. The log of the game tells why.";
        public const string Off = "Off";
        public const string Failed = "Failed";
        public const string AllFixed = "Done";
        public const string CheckPageHelp = "Click a line to see what it is about.";

        // One kind
        public const string Back = "Back to the overview";
        public const string Previous = "Shows the one before on the map";
        public const string Next = "Shows the next one on the map";
        public const string Position = "{0} of {1}";
        public const string ListHelp = "Click one to see it on the map.";
        public const string ErrorsHelp = "Point at one to read more of it. The whole text is in the report.";
        public const string NoPlaceHelp = "This one has no place on the map.";
        public const string MorePlaces = "Place {0} of {1}. Click again for the next one.";

        // The page about one thing
        public const string Point = "Point at the map";
        public const string StopPointing = "Stop pointing";
        public const string PointHelp = "Click on a road, a building, a car or anything else. Hold Ctrl for the nodes of roads.";
        public const string StopHelp = "Gives you back the tool you used before. A right click or Esc does the same.";
        public const string NothingChosen = "Click on something in the city to see all there is to tell about it.";
        public const string InspectHelp = "Click a line with a name to go on to what it is about.";
        public const string Gone = "It is no longer in the city.";
        public const string FindHelp = "Write the number of a node, a road, a lane or a building and press Enter.";
        public const string FindNumber = "Number";
        public const string NotThere = "There is no number {0} of that kind in the city.";
        public static readonly string[] FindKinds = { "Node", "Road", "Lane", "Building" };
        public const string Show = "Show";
        public const string ShowHelp = "Moves the camera to it.";
        public const string Refresh = "Refresh";
        public const string RefreshHelp = "Lets the game work it out again: how it joins the others, its lanes and how it looks.";
        public const string NoRefreshHelp = "The game works this one out all the time by itself.";
        public const string Refreshed = "The game works it out again now.";
        public const string RedrawAll = "Redraw all roads";
        public const string RedrawAllHelp = "Draws all roads, tracks and paths again. Use it when some of them look wrong or are missing.";
        public const string Redrawn = "All roads are drawn again now.";
        public const string DeleteHelp = "Takes it out of the city. It asks you first, because it can't be undone.";
        public const string Deleted = "{0} is removed.";
        public const string NotDeleted = "It could not be removed. The city has changed in the meantime.";
        public const string PartOfHelp = "It belongs to a building, so it can only be removed together with that.";
        public const string NodeHasRoadsHelp = "Remove the roads that meet here instead. The node goes with the last one.";
        public const string BulldozeHelp = "Use the bulldozer of the game for this one.";
        public const string LaneHelp = "A lane can only be removed together with its road.";
        public const string LineHelp = "It belongs to a transport line. Change the line in the game itself.";
        public const string FactAsset = "Asset";
        public const string FactPlace = "Place";
        public const string FactPlaceIs = "{0:0}, {1:0}, {2:0} m high";
        public const string FactState = "State";
        public const string FactProblem = "Problems";
        public const string FactJoined = "Joined to";
        public const string FactLine = "Line";
        public const string FactPartOf = "Part of";
        public const string FactPart = "Has part";
        public const string FactLength = "Length";
        public const string FactMetres = "{0} m";
        public const string FactPercent = "{0}%";
        public const string FactTraffic = "Traffic";
        public const string FactStart = "Starts in";
        public const string FactEnd = "Ends in";
        public const string FactOnRoad = "On";
        public const string FactLane = "Lane";
        public const string FactUse = "Kind";
        public const string FactWidth = "Width";
        public const string FactStops = "Stops";
        public const string FactVehicles = "Vehicles";
        public const string FactSize = "Size";
        public const string FactCells = "{0} by {1} cells";
        public const string FactLevel = "level {0}";
        public const string FactRoad = "Road";
        public const string FactOwner = "Belongs to";
        public const string FactTarget = "On its way to";
        public const string FactFrom = "Comes from";
        public const string FactHome = "Lives in";
        public const string FactWork = "Works in";
        public const string FactRide = "Rides in";
        public const string FactWay = "Way";
        public const string FactSpeed = "Speed";
        public const string LaneForward = "forward";
        public const string LaneBack = "back";
        public const string LaneBoth = "both ways";
        public const string LaneSpeed = "{0} km/h";
        public const string StopNumber = "Stop {0}";
        public const string WayNone = "None";
        public const string WayLooking = "Looking for one";
        public const string WayFound = "Found";
        public const string WayFailed = "There is none";

        // The page with limits
        public static readonly string[] LimitNames =
        {
            "Nodes", "Road pieces", "Lanes", "Buildings", "Zoned blocks", "Vehicles", "Parked cars", "People outside",
            "Citizens", "Homes and jobs", "Routes", "Trees", "Props", "Transport lines", "Districts", "Parks and areas", "Memory"
        };
        public static readonly string[] LimitHelp =
        {
            "The ends and corners of roads, tracks, paths, pipes and power lines. When it is full, you can't build more of them.",
            "All pieces of roads, tracks, paths, pipes and power lines. When it is full, you can't build more of them.",
            "Every lane and sidewalk of all roads, tracks and paths. When it is full, you can't build more of them.",
            "All buildings, and also the parts that large ones are made of. When it is full, nothing new is built.",
            "The squares along the roads where you can zone. When it is full, new roads have no squares.",
            "All that drives, sails and flies right now. When it is full, no new ones set out.",
            "When it is full, people leave their car at home.",
            "Everybody you can see outside, and animals. When it is full, some people move without being seen.",
            "Everybody who lives in the city or visits it. When it is full, nobody new moves in.",
            "Groups of up to five people who live, work, learn or travel in the same place.",
            "The pieces of the ways that everybody is on. When it is full, nobody finds a new way.",
            "The trees you have planted and those of the map.",
            "The props you have placed and those of the map. The ones in buildings and along roads don't count.",
            "All lines, and also those the game uses for tours and evacuation.",
            "The districts you have painted.",
            "Parks, industry, campus, airport and pedestrian areas.",
            "All programs together. The game has {0} GB of it. When it is full, the game stops. Fewer assets make room."
        };
        public const string LimitOf = "{0} of {1}";
        public const string LimitOfMemory = "{0} of {1} GB";
        public const string LimitElsewhere = "Another mod, like Extended Managers Library, keeps the props. Here you only see how many there are.";
        public const string LimitsPageHelp = "The game has room for this much and no more. Point at a line to see what it means.";
        public const string LimitsCloseHelp = "The city is close to the limit for {0}.";

        // The page with settings
        public const string Traffic = "Watch the traffic";
        public const string TrafficHelp = "Lets the city run for about 15 seconds in each check, to find trips that fail and who is stuck.";
        public const string Marks = "Marks on the map";
        public const string MarksHelp = "Puts a ring around all that was found while the page Overview is open. The one you choose always has one.";
        public const string CopyFirst = "Save a copy first";
        public const string CopyFirstHelp = "Saves the city under another name before the first change. The file you play on stays as it is.";
        public const string WarnMissing = "Important warnings";
        public const string WarnMissingHelp = "Opens this window when the game has left something out of a city, or when the memory is almost full.";
        public const string ShowButton = "Button at the top";
        public const string ShowButtonHelp = "Shows the button that opens this window. You can drag it to another place. {0} opens the window too.";
        public const string ShowButtonNoKeyHelp = "The button stays as long as there is no shortcut. You can choose one in the options of the game.";
        public const string LookFor = "Look for";
        public const string SettingsHelp = "Every choice works at once.";
        public const string Reset = "Use recommended settings";
        public const string ResetHelp = "Goes back to the recommended settings. Shortcuts and the places of the window and the button stay.";
        public const string AlreadyRecommended = "These are the recommended settings.";

        // The game's own options
        public const string OptionsKeys = "Shortcuts";
        public const string OptionsOpen = "Open the window";
        public const string OptionsPoint = "Point at the map";
        public const string OptionsReset = "Settings";
        public const string OptionsResetAll = "Use recommended settings";
        public const string OptionsObjects = "The original Procedural Objects";
        public const string OptionsObjectsReset = "Put its settings aside";
        public const string OptionsObjectsHelp = "Use this if the original Procedural Objects fails when the game starts.\nIt gets new settings the next time. The old ones are kept\nbeside them, and the objects in your cities stay.\nCS1_ProceduralObjects does not need it.";
        public const string OptionsObjectsDone = "Done. Start the game again.";
        public const string OptionsObjectsFailed = "It failed. See the game's log.";

        // Putting right
        public const string Remove = "Remove";
        public const string Hold = "Hold still";
        public const string Undo = "Undo";
        public const string Removed = "Removed";
        public const string Held = "Held still";
        public const string RemoveAll = "Remove all {0}";
        public const string HoldAll = "Hold all {0} still";
        public const string UndoAll = "Undo all {0}";
        public const string RemoveHelp = "Removes this one.";
        public const string HoldHelp = "Keeps this path off the road next to it.";
        public const string RemoveAllHelp = "Removes all of them. It asks you first.";
        public const string HoldAllHelp = "Keeps all of these paths off the roads next to them. It asks you first.";
        public const string UndoHelp = "Puts it back as it was.";
        public const string UndoAllHelp = "Puts all of them back as they were.";
        public const string AskRemove = "Remove {0}?";
        public const string AskRemoveOne = "Remove this one?";
        public const string AskHold = "Hold {0} still?";
        public const string AskHoldOne = "Hold this one still?";
        public const string AskCopy = "A copy of the city is saved first.";
        public const string AskUndo = "You can undo it until you check again.";
        public const string AskNoUndo = "It can't be undone.";
        public const string Copying = "Saving a copy of the city first";
        public const string CopyingHelp = "The game saves the whole city, so it can take a moment.";
        public const string Copied = "The copy is called {0}.";
        public const string CopiedToo = "There is a copy of it all the same.";
        public const string CopyFailed = "The copy could not be saved, so nothing was changed.";
        public const string Working = "Working";
        public const string DoneRemoved = "{0} removed.";
        public const string DoneHeld = "{0} held still.";
        public const string DoneUndone = "{0} put back.";
        public const string DoneNothing = "Nothing was changed. The city has changed since the check.";
        public const string DoneSome = "{0} could not be changed, because the city has changed since the check.";
        public const string CopyName = "{0} (before City Check {1})";
        public const string UnnamedCity = "City";

        // What is wrong with one of them
        public const string BrokenAsset = "Its asset is missing";
        public const string BrokenLoop = "Starts and ends in the same node";
        public const string BrokenEnds = "Has lost one of its ends";
        public const string BrokenLanes = "Its lanes belong to another road";
        public const string BrokenPlace = "Outside the map";
        public const string BrokenRoad = "Holds on to a road that isn't there";
        public const string ShortBy = "{0} m long";
        public const string DoubleOf = "In the same place as number {0}";
        public const string RestlessBy = "Built again {0} times a second";
        public const string NoWayOut = "{0} no car can leave";
        public const string NoWayIn = "{0} no car can reach";
        public const string NoWayAtAll = "{0} without any way in or out";
        public const string ApartBy = "Ends right in front of number {0}";
        public const string StuckBy = "Has looked for a way {0} times";
        public const string OneTrip = "1 trip failed";
        public const string ManyTrips = "{0} trips failed";
        public const string WayOutRoad = "Road out of the city";
        public const string WayOutRail = "Railway out of the city";
        public const string WayOutShip = "Sea route out of the city";
        public const string WayOutPlane = "Air route out of the city";
        public const string WayOut = "Way out of the city";
        public const string WayOutHelp = "Traffic comes in and goes out here, at the edge of the map. Follow the way from here to see where it stops.";
        public const string ThroughHelp = "These trips only cross the map, from one edge to another. The city loses nothing when they can't.";
        public const string AssetTwice = "There are two with this name";
        public const string AssetTwiceHelp = "The game had already loaded an asset with this name, so it left this one out. It does no harm.";
        public const string AssetFar = "Broken model for far away";
        public const string AssetFarHelp = "When you zoom out, it can disappear or slow the game down a little. Only its author can put that right.";
        public const string AssetNeedsRoad = "Needs a road that isn't there";
        public const string AssetNeedsRoadHelp = "The game left it out, because that road isn't loaded. Its page on the Workshop tells what it needs.";
        public const string AssetNeeds = "Needs {0}";
        public const string AssetNeedsHelp = "That asset isn't loaded, so a part of this one can be missing. Its page on the Workshop tells what it needs.";
        public const string AssetOut = "Left out: {0}";
        public const string AssetOutHelp = "The game could not use it, so it isn't in the menus or the city. Only its author can put that right.";

        public const string NoRoad = "No road";
        public const string NoPathOrRoad = "No path or road";
        public const string NoTrack = "No track";
        public const string NoWayToLines = "No way to its lines";
        public const string NoLine = "No transport line";
        public const string NoWires = "No trolleybus wires";
        public const string NoFishingRoute = "Fishing route not finished";
        public const string NoPower = "No power line";
        public const string NoWater = "No water pipe";
        public const string NoHeating = "No heating pipe";
        public const string NoGate = "No main gate";
        public const string NoIndustryArea = "Outside an industry area";
        public const string NoCampusArea = "Outside a campus area";
        public const string WrongArea = "In the wrong kind of area";
        public const string NoAirportArea = "Outside an airport area";
        public const string NoConcourse = "No concourse";
        public const string NoTerminal = "No terminal in the area";
        public const string WrongRoad = "Its vehicles can't use this road";
        public const string NoPedestrianArea = "Outside a pedestrian area";
        public const string NoCargoPoint = "No cargo service point";
        public const string NoGarbagePoint = "No garbage service point";
        public const string NoEventRoad = "No road during events";
        public const string NoRaceRoad = "No race road";
        public const string NoPitLane = "No pit lane";
        public const string NoPath = "No path";
        public const string NoRaceRoute = "Race road not joined";
        public const string LineEmpty = "No stops";
        public const string LineOpen = "Not finished";
        public const string LineStop = "Stop {0} isn't connected";

        // How many of what
        public const string OneBuilding = "1 building";
        public const string ManyBuildings = "{0} buildings";
        public const string OneRoad = "1 piece of road";
        public const string ManyRoads = "{0} pieces of road";
        public const string OneNode = "1 node";
        public const string ManyNodes = "{0} nodes";
        public const string OneLine = "1 transport line";
        public const string ManyLines = "{0} transport lines";
        public const string OneProp = "1 prop";
        public const string ManyProps = "{0} props";
        public const string OneTree = "1 tree";
        public const string ManyTrees = "{0} trees";
        public const string OneCar = "1 vehicle";
        public const string ManyCars = "{0} vehicles";
        public const string OnePerson = "1 person";
        public const string ManyPeople = "{0} people";
        public const string OneTime = "Once";
        public const string ManyTimes = "{0} times";
        public const string FromWorkshop = "{0}, Workshop {1}";
        public const string FromMod = "{0}, from {1}";
        public const string FromGame = "{0}, from the game";
        public const string UnknownAsset = "Unknown asset";
        public const string UnknownError = "Error without a message";
        public const string NodeNumber = "Node {0}";
        public const string NodeOn = "Node {0} on {1}";
        public const string RoadNumber = "Road {0}";
        public const string LaneNumber = "Lane {0}";
        public const string BuildingNumber = "Building {0}";
        public const string LineNumber = "Transport line {0}";
        public const string VehicleNumber = "Vehicle {0}";
        public const string ParkedNumber = "Parked car {0}";
        public const string PersonNumber = "Person {0}";
        public const string PropNumber = "Prop {0}";
        public const string TreeNumber = "Tree {0}";
        public const string Nameless = "Number {0}";

        /// <summary>A number with a point, in every language of the computer.</summary>
        public static string Number(float v, int decimals) { return v.ToString("F" + decimals, CultureInfo.InvariantCulture); }

        /// <summary>A large number that is easy to read, like 12,345.</summary>
        public static string Large(int v) { return v.ToString("N0", CultureInfo.InvariantCulture); }

        public static string Many(int count, string one, string many) { return count == 1 ? one : string.Format(many, Large(count)); }
    }
}
