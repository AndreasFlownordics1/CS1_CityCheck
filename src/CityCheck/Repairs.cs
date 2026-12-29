using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using ColossalFramework.IO;
using ColossalFramework.Packaging;
using ColossalFramework.UI;

namespace CS1CityCheck
{
    /// <summary>
    /// The way from the player's click to a changed city: ask when it is about more than one, save a copy of the city the first time, change it
    /// in the simulation, and tell what became of it. Nothing is changed without the copy, unless the player has turned it off.
    /// </summary>
    public class Repairs
    {
        public enum Step { None, Asking, Copying, Working }

        public Step Now { get; private set; }
        /// <summary>The question while it asks, and after that what was done. Null when there is nothing to tell.</summary>
        public string Message { get; private set; }
        /// <summary>True when the last thing did not go as the player wanted.</summary>
        public bool Trouble { get; private set; }
        /// <summary>True when it is about one thing the player looks at, and not about what the check has found.</summary>
        public bool IsDelete { get { return _delete; } }
        public Kind Kind { get { return _kind; } }

        private readonly Func<bool> _wantsCopy;
        private Kind _kind;
        private List<Place> _places;
        private bool _back, _delete, _copied, _saving;
        private string _copyName;
        private volatile List<Outcome> _done;
        private volatile bool _failed;

        /// <param name="wantsCopy">Whether the player wants a copy of the city before it is changed.</param>
        public Repairs(Func<bool> wantsCopy) { _wantsCopy = wantsCopy; }

        public bool Busy { get { return Now == Step.Copying || Now == Step.Working; } }

        /// <summary>True when a copy will be saved before the next change.</summary>
        public bool NeedsCopy { get { return !_copied && _wantsCopy(); } }

        /// <summary>Asks first.</summary>
        public void Ask(Kind kind, List<Place> places)
        {
            if (Busy || places.Count == 0) return;
            bool hold = kind == Kind.Restless, one = places.Count == 1;
            Take(kind, places, false, false);
            Ask(one ? (hold ? Text.AskHoldOne : Text.AskRemoveOne) : string.Format(hold ? Text.AskHold : Text.AskRemove, Text.Large(places.Count)),
                places.TrueForAll(delegate(Place p) { return Fixes.CanUndo(kind, p); }));
        }

        /// <summary>Asks before one thing the player looks at is taken out of the city.</summary>
        public void AskDelete(InstanceID id)
        {
            if (Busy) return;
            Take(Kind.Missing, One(Fixes.PlaceOf(id)), false, true);
            Ask(Text.AskRemoveOne, false);
        }

        private void Ask(string question, bool canUndo)
        {
            Message = About(question, canUndo);
            Trouble = false;
            Now = Step.Asking;
        }

        /// <summary>What the player should know before saying yes, after a few words about what it does.</summary>
        public string About(string what, bool canUndo) { return what + " " + (NeedsCopy ? Text.AskCopy + " " : "") + (canUndo ? Text.AskUndo : Text.AskNoUndo); }

        private void Take(Kind kind, List<Place> places, bool back, bool delete)
        {
            _kind = kind;
            _places = places;
            _back = back;
            _delete = delete;
        }

        private static List<Place> One(Place p) { return new List<Place>(new Place[] { p }); }

        public void No() { if (Now == Step.Asking) { Now = Step.None; Message = null; } }

        public void Yes() { if (Now == Step.Asking) Begin(); }

        /// <summary>Without a question, for one thing that the player has pointed at.</summary>
        public void Fix(Kind kind, Place place)
        {
            if (Busy) return;
            Take(kind, One(place), false, false);
            Begin();
        }

        public void Undo(Kind kind, List<Place> places)
        {
            if (Busy || places.Count == 0) return;
            Take(kind, places, true, false);
            Begin();
        }

        /// <summary>A new check has other places, so there is nothing more to tell about the old ones.</summary>
        public void Forget() { if (!Busy) { Now = Step.None; Message = null; Trouble = false; } }

        private void Begin()
        {
            Trouble = false;
            Message = null;
            // Afterwards the city can no longer tell what they were called.
            foreach (Place p in _places) if (p.Label == null && p.Name == null && !Findings.IsGone(p)) p.Label = _delete ? Names.Number(p.Id) : Names.Of(p);
            if (!_back && NeedsCopy) { Now = Step.Copying; _saving = false; Message = Text.CopyingHelp; }
            else Change();
        }

        private void Change()
        {
            Now = Step.Working;
            Message = null;
            _done = null;
            _failed = false;
            Kind kind = _kind;
            List<Place> places = _places;
            bool back = _back, delete = _delete;
            SimulationManager.instance.AddAction(delegate
            {
                try { _done = delete ? Fixes.Delete(places[0]) : Fixes.All(kind, places, back); }
                catch (Exception e) { UnityEngine.Debug.LogError("[CS1_CityCheck] " + e); _failed = true; }
            });
        }

        /// <summary>Every frame. True when something has changed.</summary>
        public bool Tick()
        {
            if (Now == Step.Copying) return Copy();
            if (Now != Step.Working) return false;
            if (_failed) { Now = Step.None; Message = Text.DoneNothing; Trouble = true; return true; }
            List<Outcome> done = _done;
            if (done == null) return false;
            _done = null;
            int changed = 0;
            foreach (Outcome o in done)
            {
                if (!o.Done) continue;
                changed++;
                // Something that is built again has a new number, and the marks on the map go by that.
                if (o.Place.Roads != null && o.Id.NetSegment != 0) o.Place.Roads = Array.ConvertAll<ushort, ushort>(o.Place.Roads, delegate(ushort s) { return s == o.Place.Id.NetSegment ? o.Id.NetSegment : s; });
                o.Place.Id = o.Id;
                o.Place.Built = o.Built;
                if (o.Stop != 0) o.Place.Stop = o.Stop;
                o.Place.Back = o.Back;
                o.Place.Fixed = !_back;
            }
            int left = _places.Count - changed;
            Trouble = left > 0;
            if (_delete) Message = changed == 0 ? Text.NotDeleted : string.Format(Text.Deleted, _places[0].Label);
            else Message = changed == 0 ? Text.DoneNothing : string.Format(_back ? Text.DoneUndone : _kind == Kind.Restless ? Text.DoneHeld : Text.DoneRemoved, Text.Large(changed));
            if (changed > 0 && left > 0) Message += " " + string.Format(Text.DoneSome, Text.Large(left));
            else if (_copyName != null) Message += " " + (changed == 0 ? Text.CopiedToo : string.Format(Text.Copied, _copyName));
            _copyName = null;
            Now = Step.None;
            return true;
        }

        /// <summary>Lets the game save the city under another name, in the same way as its own automatic saves.</summary>
        private bool Copy()
        {
            // The game may be saving already.
            if (SavePanel.isSaving) return false;
            if (!_saving)
            {
                _copyName = NameOfCopy(SimulationManager.instance.m_metaData.m_CityName, DateTime.Now);
                SavePanel panel = UIView.library.Get<SavePanel>("SavePanel");
                _saving = panel != null && panel.SaveGame(_copyName);
                if (_saving) return false;
            }
            else if (File.Exists(PathOf(_copyName)))
            {
                _copied = true;
                Mod.Log("Saved a copy of the city as " + _copyName + ".");
                Change();
                return true;
            }
            // The game tells about its own trouble with the file. Without a copy the city stays as it is.
            Now = Step.None;
            Message = Text.CopyFailed;
            Trouble = true;
            _copyName = null;
            return true;
        }

        public static string NameOfCopy(string city, DateTime now)
        {
            if (city == null || city.Trim().Length == 0) city = Text.UnnamedCity;
            return string.Format(Text.CopyName, city.Trim(), now.ToString("yyyy-MM-dd HH.mm.ss", CultureInfo.InvariantCulture));
        }

        private static string PathOf(string name) { return Path.Combine(DataLocation.saveLocation, PathUtils.AddExtension(PathEscaper.Escape(name), PackageManager.packageExtension)); }
    }
}
