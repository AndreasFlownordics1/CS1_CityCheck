using System;
using System.Collections.Generic;
using System.IO;
using ColossalFramework.IO;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// Owns everything the mod does in one loaded city, and is the only one that starts anything. A part that fails gives the game its own back
    /// and stays off until the player asks for it again, and the others go on.
    /// </summary>
    public class Controller : MonoBehaviour
    {
        /// <summary>In the order of Text.Parts.</summary>
        private const int Checking = 0, Fixing = 1, Marking = 2, Inspecting = 3, Window = 4, Button = 5;
        private const float SaveAfter = 1f, LookEvery = 0.25f;
        /// <summary>This many looks in a row, which is about ten seconds. Opening or saving a city takes a lot of memory for a moment.</summary>
        private const int ShortLooks = 40;
        /// <summary>In seconds. When the memory comes and goes, the window opens by itself no more often than this. In between there is the dot on the button.</summary>
        private const float WarnEvery = 900f;

        public static Controller Current { get; private set; }
        public static string FilePath { get { return Path.Combine(DataLocation.localApplicationData, "CS1_CityCheck.xml"); } }
        /// <summary>Shows the player where a file is.</summary>
        public static Action<string> ShowFile = ColossalFramework.Utils.OpenInFileBrowser;
        /// <summary>Tells the player something in the game's own box, for when there is no window to tell it in.</summary>
        public static Action<string> Warn = delegate(string message) { UIView.library.ShowModal<ExceptionPanel>("ExceptionPanel").SetMessage(Text.Title, message, false); };

        public readonly View View = new View();
        public Settings Settings { get; private set; }
        public Findings Findings { get; private set; }
        public Repairs Repairs { get; private set; }

        /// <summary>The parts that have stopped after an error, and the one to tell about, or -1.</summary>
        private readonly bool[] _broken = new bool[Text.Parts.Length];
        private int _told = -1;
        private readonly Marks _marks = new Marks();
        private OldMods _old = new OldMods();
        private Panel _panel;
        private OpenButton _button;
        private Pointer _pointer;
        private volatile Scan _scan;
        private Action _tickCheck, _tickRepairs, _tickPointer, _tickMarks, _tickPanel, _tickButton, _look, _draw;
        private RenderManager.CameraInfo _camera;
        /// <summary>What the mod wants the player to know while the window is closed.</summary>
        private string _news, _message;
        private bool _closed, _unsaved, _warn, _pointed;
        /// <summary>True while the computer has almost no memory left.</summary>
        private bool _short;
        private int _shortLooks;
        private float _warnAgain;
        /// <summary>True when the decision about a paused city has been made for this check, and when the mod has let it run.</summary>
        private bool _decided, _runs;
        private int _speed;
        private float _saveAt, _lookAt;

        public static void Begin()
        {
            Controller c = new GameObject("CS1_CityCheck").AddComponent<Controller>();
            c.Open();
            Current = c;
        }

        public static void Stop()
        {
            if (Current == null) return;
            Controller c = Current;
            Current = null;
            c.Close();
            Destroy(c.gameObject);
        }

        private void Open()
        {
            float since = Time.realtimeSinceStartup;
            Settings = Settings.Load(FilePath, Mod.Log);
            Findings = new Findings();
            Repairs = new Repairs(WantsCopy);
            _old = OldMods.Find();
            Try(Marking, Overlay.Make);
            Try(Button, delegate { _button = new OpenButton(this); });
            _tickCheck = TickCheck;
            _tickRepairs = delegate { if (Repairs.Tick()) Show(); };
            _tickPointer = TickPointer;
            _tickMarks = ChooseMark;
            _tickPanel = TickPanel;
            _tickButton = TickButton;
            _look = Look;
            _draw = delegate { _marks.Draw(_camera); };
            if (MissingAssets.Found.Exists(delegate(MissingAssets.Asset a) { return a.Stays; }) && Settings.Checks(Kind.Missing))
            {
                // The game is still busy with its own windows, so ours waits for the first frame.
                _warn = Settings.WarnMissing;
                if (!_warn) Tell(Text.NewsMissing);
            }
            Mod.Log("Version " + typeof(Mod).Assembly.GetName().Version + " is ready in " + Mathf.RoundToInt((Time.realtimeSinceStartup - since) * 1000f) + " ms. " + MissingAssets.Found.Count + " assets are missing. " + (OldProblem ?? "None of the mods it replaces are on.")
                + (PropManager.instance.m_props == null ? " Another mod keeps the props, so missing ones can't be found." : ""));
        }

        private bool WantsCopy() { return Settings.CopyFirst; }

        private void Close()
        {
            _closed = true;
            _scan = null;
            if (_unsaved) Save();
            for (int part = 0; part < _broken.Length; part++) if (!_broken[part]) GiveBack(part);
        }

        // Every frame

        private void Update()
        {
            if (_closed) return;
            if (!Shortcuts.Typing)
            {
                if (Shortcuts.Pressed(Settings.OpenKey)) ToggleWindow();
                else if (Shortcuts.Pressed(Settings.PointKey)) TogglePointing();
            }
            Try(Checking, _tickCheck);
            Try(Fixing, _tickRepairs);
            if (_pointer != null) Try(Inspecting, _tickPointer);
            Try(Marking, _tickMarks);
            if (Time.realtimeSinceStartup >= _lookAt) { _lookAt = Time.realtimeSinceStartup + LookEvery; Try(Marking, _look); }
        }

        private void LateUpdate()
        {
            if (_closed) return;
            if (_warn)
            {
                _warn = false;
                Tell(null);
                if (_short) View.Page = View.Limits; else { View.Page = View.Check; View.Open = Kind.Missing; }
                OpenWindow();
            }
            if (_panel != null) Try(Window, _tickPanel);
            Try(Button, _tickButton);
            if (_unsaved && Time.realtimeSinceStartup > _saveAt) Save();
        }

        /// <summary>Everything in the window and the button is drawn for one size of the screen.</summary>
        private void TickPanel()
        {
            if (_panel.Outdated)
            {
                bool open = _panel.IsOpen;
                _panel.Destroy();
                _panel = new Panel(this);
                if (open) _panel.Show(true);
            }
            _panel.Tick();
        }

        private void TickButton()
        {
            if (_button.Outdated) { _button.Destroy(); _button = new OpenButton(this); }
            _button.Tick();
        }

        /// <summary>What does not have to be new in every frame.</summary>
        private void Look()
        {
            LookAtMemory();
            bool often = Findings.IsGrave(Kind.Error);
            Place chosen = View.Open == Kind.Error ? View.Chosen : null;
            if (Findings.LookForErrors())
            {
                // The list is new, but the player is still reading the same one.
                if (chosen != null) View.Chosen = Findings[Kind.Error].Find(delegate(Place p) { return p.Full == chosen.Full; });
                if (!often && Findings.IsGrave(Kind.Error) && Settings.Checks(Kind.Error)) Tell(Text.NewsErrors);
                if (View.Page == View.Check) Refresh();
            }
            _marks.Clear();
            if (!IsOpen || View.Page != View.Check || !Settings.Marks || ToolsModifierControl.cameraController == null) return;
            Vector3 middle = ToolsModifierControl.cameraController.m_currentPosition;
            for (int i = 0; i < Kinds.Count; i++)
            {
                Kind k = (Kind)i;
                if (Settings.Checks(k) && (View.Open == null || View.Open == k)) _marks.Add(Findings[k], middle);
            }
        }

        /// <summary>The game stops when there is no more memory, and then everything since the last save is lost. So the player hears of it in time.</summary>
        private void LookAtMemory()
        {
            Memory m = Memory.Look();
            _shortLooks = m.IsShort ? _shortLooks + 1 : 0;
            if (_short ? !m.IsPlenty : _shortLooks < ShortLooks) return;
            _short = !_short;
            // Somebody who has the window open can read it there.
            if (_short && !IsOpen)
            {
                if (Settings.WarnMissing && Time.realtimeSinceStartup >= _warnAgain) { _warn = true; _warnAgain = Time.realtimeSinceStartup + WarnEvery; }
                else Tell(Text.NewsMemory);
            }
            else if (_news == Text.NewsMemory) Tell(null);
            Refresh();
        }

        /// <summary>The ring around the one the player looks at goes along with it, because cars and people move.</summary>
        private void ChooseMark()
        {
            if (!IsOpen) return;
            Place p = View.Page == View.Check ? View.Chosen : View.Page == View.Inspect ? View.Inspected : null;
            if (p != null && !p.Fixed && !Findings.IsGone(p)) _marks.Choose(p, Where(p));
            else _marks.Choose(null, Vector3.zero);
        }

        /// <summary>Where it is now. Zero for what is nowhere on the map.</summary>
        private Vector3 Where(Place p)
        {
            Vector3 at;
            float size;
            if (p.Spots != null && p.Spots.Count > 0) return p.Spots[Mathf.Clamp(View.Spot, 0, p.Spots.Count - 1)];
            // The check has remembered the place of everything it has found. Only what moves has to be asked for.
            if ((!p.HasSpot || p.Id.Vehicle != 0 || p.Id.CitizenInstance != 0) && Facts.Where(p.Id, out at, out size)) { p.Size = size; return at; }
            return p.At;
        }

        /// <summary>The game draws its lines on the map now.</summary>
        public void Draw(RenderManager.CameraInfo camera)
        {
            // With the free camera the game puts its own icons away too.
            if (_closed || !IsOpen || !NotificationManager.instance.NotificationsVisible) return;
            _camera = camera;
            Try(Marking, _draw);
        }

        // The window

        private bool IsOpen { get { return _panel != null && _panel.IsOpen; } }

        public void ToggleWindow() { if (IsOpen) CloseWindow(); else OpenWindow(); }

        private void OpenWindow()
        {
            // The button has told that there is something to see, so the window opens where that is.
            if (_news != null)
            {
                View.Page = _news == Text.NewsMemory ? View.Limits : View.Check;
                View.Open = null;
                View.Chosen = null;
            }
            TryAgain(Window, delegate
            {
                if (_panel == null) _panel = new Panel(this);
                _panel.Show(true);
            });
            Tell(null);
            _lookAt = 0f;
            if (View.Page == View.Inspect) StartPointing();
        }

        private void CloseWindow()
        {
            Quiet();
            StopPointing();
            Flight.Land();
            Try(Window, delegate { _panel.Show(false); });
        }

        /// <summary>Esc takes back one thing at a time.</summary>
        public void Escape()
        {
            if (Repairs.Now == Repairs.Step.Asking) SayNo();
            else if (IsPointing) StopPointing();
            else CloseWindow();
        }

        public void ShowPage(int page)
        {
            if (page == View.Page)
            {
                // Back to the overview, like on the web.
                if (page == View.Check && View.Open != null) OpenKind(null);
                return;
            }
            Quiet();
            Flight.Land();
            View.Page = page;
            if (page == View.Inspect) StartPointing(); else StopPointing();
            Show();
        }

        /// <param name="k">Null for the overview.</param>
        public void OpenKind(Kind? k)
        {
            Quiet();
            Flight.Land();
            View.Open = k;
            View.Chosen = null;
            Show();
        }

        /// <summary>Shows everything again, and the rings on the map too.</summary>
        private void Show() { _lookAt = 0f; Refresh(); }

        private void Refresh() { if (IsOpen) Try(Window, _panel.Refresh); }

        /// <summary>What the player should read now, or null.</summary>
        public string Message { get { return Repairs.Message ?? _message; } }

        /// <summary>True when that is bad news.</summary>
        public bool IsTrouble { get { return Repairs.Message != null && Repairs.Trouble; } }

        private void Say(string message) { Repairs.Forget(); _message = message; Show(); }

        /// <summary>The player goes on to something else, so there is nothing more to tell, and nobody waits for an answer.</summary>
        private void Quiet() { Repairs.Forget(); _message = null; }

        /// <summary>What the player should know all the time, or null when all is well.</summary>
        public string Problem
        {
            get { return Stopped ?? (_short ? string.Format(Text.MemoryShort, Text.Number(Memory.Look().Left, 1)) : OldProblem); }
        }

        /// <summary>The newest part that has stopped after an error, or null.</summary>
        public string Stopped { get { return _told < 0 ? null : Told(_told); } }

        private static string Told(int part) { return string.Format(Text.Broken, Text.Parts[part]); }

        private string OldProblem
        {
            get
            {
                string names = _old.Names;
                return names == null ? null : string.Format(names.IndexOf(',') < 0 ? Text.OldMod : Text.OldMods, names);
            }
        }

        /// <summary>For the button at the top, or null when there is none.</summary>
        public string News { get { return _broken[Window] ? Told(Window) : _news; } }

        private void Tell(string news)
        {
            if (news == _news || news != null && IsOpen) return;
            _news = news;
            if (_button != null) Try(Button, _button.Refresh);
        }

        // Settings

        /// <summary>Changes a setting and uses it at once.</summary>
        public void Change(Action<Settings> change)
        {
            change(Settings);
            Settings.Repair();
            SaveSoon();
            if (_button != null) Try(Button, _button.Refresh);
            Show();
        }

        /// <summary>For the places on the screen, which change nothing else.</summary>
        public void SaveSoon()
        {
            _unsaved = true;
            _saveAt = Time.realtimeSinceStartup + SaveAfter;
        }

        private void Save()
        {
            _unsaved = false;
            try { Settings.Save(FilePath); }
            catch (Exception e) { Mod.Log("Settings could not be saved. " + e); }
        }

        // The check

        /// <summary>Used by the simulation, which runs beside everything else here. Null while there is nothing to do.</summary>
        public Scan Scan { get { return _scan; } }

        public bool IsChecking { get { return _scan != null; } }

        /// <summary>From 0 to 1.</summary>
        public float Progress { get { Scan s = _scan; return s == null ? 0f : s.Progress; } }

        public void CheckCity()
        {
            if (IsChecking || Repairs.Busy) return;
            Quiet();
            _decided = _runs = false;
            TryAgain(Checking, delegate
            {
                _scan = new Scan(Settings);
                // Without this nobody could tell from a log whether a click came this far.
                Mod.Log("The check begins.");
            });
            Show();
        }

        public void CancelCheck()
        {
            Scan s = _scan;
            if (s == null) return;
            s.Stop();
            End();
            Mod.Log("The check was cancelled.");
            Show();
        }

        private void TickCheck()
        {
            Scan s = _scan;
            if (s == null) return;
            SimulationManager city = SimulationManager.instance;
            if (s.Watching && !_decided)
            {
                // A paused city shows no traffic, so it runs for as long as it takes.
                _decided = true;
                _runs = s.Traffic && city.SimulationPaused;
                _speed = city.SelectedSimulationSpeed;
                if (_runs) city.SimulationPaused = false;
            }
            // From here on the player decides.
            else if (_runs && (city.SimulationPaused || city.SelectedSimulationSpeed != _speed)) _runs = false;
            if (!s.Finished) return;
            End();
            Findings.Take(s.Report);
            View.Chosen = null;
            Mod.Log("Checked the city in " + Mathf.RoundToInt(s.Report.Milliseconds) + " ms, and followed it for " + s.Report.Frames + " frames. " + State + ".");
            if (Findings.Problems(Settings) > 0) Tell(string.Format(Text.NewsDone, State));
            Show();
        }

        /// <summary>The city is paused again if it was so before.</summary>
        private void End()
        {
            _scan = null;
            if (_runs) SimulationManager.instance.SimulationPaused = true;
            _runs = false;
        }

        /// <summary>The headline of the first page.</summary>
        public string State
        {
            get
            {
                Scan s = _scan;
                if (s != null)
                {
                    if (!s.Watching) return Text.StateLooking;
                    if (s.Traffic && (SimulationManager.instance.SimulationPaused || SimulationManager.instance.ForcedSimulationPaused)) return Text.StatePaused;
                    return string.Format(s.Traffic ? Text.StateWatching : Text.StateNodes, s.SecondsLeft);
                }
                int n = Findings.Problems(Settings);
                if (n > 0) return n == 1 ? Text.StateOne : string.Format(Text.StateMany, n);
                if (Findings.Report == null) return Text.StateNew;
                bool done = false;
                for (int i = 0; i < Kinds.Count; i++)
                {
                    if (!Settings.Checks((Kind)i)) continue;
                    // Without having looked at it, nobody can say that it is fine.
                    if (!Findings.IsKnown((Kind)i)) return Text.StateSome;
                    done |= Findings[(Kind)i].Count > 0;
                }
                return done ? Text.StateFixed : Text.StateFine;
            }
        }

        public void SaveReport()
        {
            try
            {
                ReportFile.Write(Findings, Settings);
                Say(string.Format(Text.ReportDone, Path.GetFileName(ReportFile.FilePath)));
                ShowFile(ReportFile.FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[CS1_CityCheck] The report could not be saved. " + e);
                Say(Text.ReportFailed);
            }
        }

        // What was found

        /// <summary>Shows it on the map. Another click on something that was in many places goes to the next one.</summary>
        public void Choose(Place p)
        {
            if (p == null) return;
            if (p != View.Chosen) { View.Chosen = p; View.Spot = 0; }
            else if (p.Spots != null && p.Spots.Count > 1) View.Spot = (View.Spot + 1) % p.Spots.Count;
            Quiet();
            Fly(p);
            Show();
        }

        private void Fly(Place p)
        {
            if (Findings.IsGone(p) && !p.HasSpot) return;
            Vector3 at = Where(p);
            if (at != Vector3.zero) TryAgain(Marking, delegate { Flight.To(p.Id, at, p.Size); });
        }

        private bool CanChange { get { return !IsChecking && !Repairs.Busy && !_broken[Fixing]; } }

        /// <summary>True when there is a button for it.</summary>
        public bool CanAct(Place p) { return CanChange && View.Open != null && (p.Fixed ? p.Back != null : CanFix(View.Open.Value, p)); }

        private static bool CanFix(Kind k, Place p) { return !p.Fixed && !Findings.IsGone(p) && Fixes.Can(k, p); }

        /// <summary>Puts one thing right or back again. It only asks first when that can't be undone.</summary>
        public void Act(Place p)
        {
            if (p == null || !CanAct(p)) return;
            Kind k = View.Open.Value;
            List<Place> one = new List<Place>(new Place[] { p });
            _message = null;
            Try(Fixing, delegate
            {
                if (p.Fixed) Repairs.Undo(k, one);
                // Somebody who is stuck is no loss. The city sends another one.
                else if (k == Kind.Stuck || Fixes.CanUndo(k, p)) Repairs.Fix(k, p);
                else Repairs.Ask(k, one);
            });
            Show();
        }

        /// <summary>What can be put right in a list.</summary>
        public List<Place> ToFix(Kind k) { return CanChange ? Findings[k].FindAll(delegate(Place p) { return CanFix(k, p); }) : new List<Place>(); }

        /// <summary>What can be put back in a list.</summary>
        public List<Place> ToUndo(Kind k) { return CanChange ? Findings[k].FindAll(delegate(Place p) { return p.Fixed && p.Back != null; }) : new List<Place>(); }

        /// <summary>Asks first.</summary>
        public void FixAll(Kind k)
        {
            _message = null;
            Try(Fixing, delegate { Repairs.Ask(k, ToFix(k)); });
            Show();
        }

        public void UndoAll(Kind k)
        {
            _message = null;
            Try(Fixing, delegate { Repairs.Undo(k, ToUndo(k)); });
            Show();
        }

        public void SayYes() { Try(Fixing, Repairs.Yes); Show(); }

        public void SayNo() { Repairs.No(); Show(); }

        // One thing the player looks at

        public bool IsPointing { get { return _pointer != null && _pointer.On; } }

        /// <summary>The shortcut. It opens the window too, because that is where the answer comes.</summary>
        private void TogglePointing()
        {
            if (IsPointing) { StopPointing(); Show(); return; }
            if (!IsOpen) { View.Page = View.Inspect; OpenWindow(); }
            else if (View.Page != View.Inspect) ShowPage(View.Inspect);
            else StartPointing();
        }

        public void StartPointing()
        {
            TryAgain(Inspecting, delegate
            {
                if (_pointer == null) _pointer = new Pointer(delegate(InstanceID id) { Inspect(id, false); }, StopPointing, delegate(Action what) { Try(Inspecting, what); });
                _pointer.Open();
            });
            Refresh();
        }

        public void StopPointing()
        {
            if (!IsPointing) return;
            Try(Inspecting, _pointer.Close);
            Refresh();
        }

        private void TickPointer()
        {
            bool on = _pointer.On;
            // The game can put any tool away, also this one.
            if (on != _pointed) { _pointed = on; Refresh(); }
            if (!on) return;
            if (!IsOpen) { _pointer.Close(); return; }
            // Without the keys, Esc would close the game's toolbar.
            if (_pointer.KeysAreFree) _panel.Focus();
        }

        /// <param name="fly">False when the player has just clicked on it, and sees it already.</param>
        public void Inspect(InstanceID id, bool fly)
        {
            Quiet();
            Place p = Fixes.PlaceOf(id);
            if (id.NetSegment != 0) p.Roads = new ushort[] { id.NetSegment };
            View.Inspected = p;
            for (int i = 0; i < Text.FindKinds.Length; i++) if (id.Type == Findable[i]) View.Find = i;
            if (fly) Fly(p);
            Show();
        }

        /// <summary>In the order of Text.FindKinds.</summary>
        private static readonly InstanceType[] Findable = { InstanceType.NetNode, InstanceType.NetSegment, InstanceType.NetLane, InstanceType.Building };

        public void Find(int kind, int number)
        {
            InstanceID id = new InstanceID { Type = Findable[kind], Index = (uint)number };
            if (number > 0 && Facts.IsThere(id)) Inspect(id, true);
            else Say(string.Format(Text.NotThere, number));
            // Enter lets go of the keys, and Esc should still close the window.
            Try(Window, _panel.Focus);
        }

        public void ShowInspected() { if (View.Inspected != null) Fly(View.Inspected); }

        public void RefreshInspected()
        {
            if (View.Inspected == null) return;
            InstanceID id = View.Inspected.Id;
            Simulate(delegate { Fixes.Refresh(id); });
            Say(Text.Refreshed);
        }

        public void RemoveInspected()
        {
            if (View.Inspected == null || !CanChange) return;
            _message = null;
            Try(Fixing, delegate { Repairs.AskDelete(View.Inspected.Id); });
            Show();
        }

        public void RedrawAll()
        {
            Mod.Log("All roads are drawn again.");
            Simulate(Fixes.RedrawAll);
            Say(Text.Redrawn);
        }

        /// <summary>The city can only be changed in the simulation. An error there would stop it, so it ends here.</summary>
        private static void Simulate(Action what)
        {
            SimulationManager.instance.AddAction(delegate
            {
                try { what(); }
                catch (Exception e) { Debug.LogError("[CS1_CityCheck] " + e); }
            });
        }

        // When something fails

        /// <summary>An error would come back in every frame, so the first one turns the part off.</summary>
        private void Try(int part, Action what)
        {
            if (_broken[part]) return;
            try { what(); }
            catch (Exception e)
            {
                _broken[part] = true;
                _told = part;
                Debug.LogError("[CS1_CityCheck] " + Text.Parts[part] + " stopped. " + e);
                GiveBack(part);
                ShowBroken(part);
                if (part != Window) return;
                try { Warn(Text.WindowStopped); }
                catch (Exception x) { Debug.LogError("[CS1_CityCheck] " + x); }
            }
        }

        /// <summary>For what the player clicks on. A click that does nothing at all is worse than the same error once more.</summary>
        private void TryAgain(int part, Action what)
        {
            if (_broken[part])
            {
                _broken[part] = false;
                _told = Array.LastIndexOf(_broken, true);
                ShowBroken(part);
            }
            Try(part, what);
        }

        /// <summary>The window tells about the other parts, and the button about the window.</summary>
        private void ShowBroken(int part)
        {
            if (part != Window) Refresh();
            else if (_button != null) Try(Button, _button.Refresh);
        }

        private void GiveBack(int part)
        {
            try
            {
                if (part == Checking && _scan != null) { _scan.Stop(); End(); }
                // Nobody would end what it had begun.
                if (part == Fixing) Repairs = new Repairs(WantsCopy);
                if (part == Marking) { _marks.Clear(); _marks.Choose(null, Vector3.zero); Flight.Land(); }
                if (part == Inspecting && _pointer != null) { Pointer p = _pointer; _pointer = null; p.Destroy(); }
                if (part == Window && _panel != null) { Panel p = _panel; _panel = null; p.Destroy(); }
                if (part == Button && _button != null) { OpenButton b = _button; _button = null; b.Destroy(); }
            }
            catch (Exception e) { Debug.LogError("[CS1_CityCheck] " + e); }
        }
    }
}
