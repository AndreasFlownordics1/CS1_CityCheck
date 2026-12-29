using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

namespace CS1CityCheck
{
    /// <summary>
    /// One check of the whole city. It works in the simulation, where nothing else can change the city meanwhile, and only for a few
    /// milliseconds at a time. A check that fails is told about, and the others go on.
    /// </summary>
    public class Scan
    {
        /// <summary>What a check gives back when it has to wait for the game to do something.</summary>
        public static readonly object NextTick = new object();
        /// <summary>The most time in one step of the city, in milliseconds.</summary>
        private const float Turn = 4f;
        /// <summary>How long traffic is followed, in the city's frames, and the longest it may take when the city is slow, in seconds.</summary>
        public const int EnoughFrames = 768, LeastFrames = 200;
        public const float Longest = 20f, Never = 45f;
        /// <summary>How long nodes are followed when traffic is not.</summary>
        private const int EnoughTicks = 120;

        private class Work
        {
            public Kind Kind;
            public Func<IEnumerator> Start;
        }

        public readonly Report Report = new Report();
        /// <summary>True when the city has to run for this check.</summary>
        public readonly bool Traffic;
        private readonly Queue<Work> _first = new Queue<Work>(), _last = new Queue<Work>();
        private readonly Watch _watch;
        private readonly bool _watches;
        private readonly int _works;
        private readonly Stopwatch _clock = new Stopwatch();
        private Work _work;
        private IEnumerator _now;
        private int _done;
        private volatile bool _finished, _stopped, _watching;
        /// <summary>For the simulation only. The others are told when everything in the report is written.</summary>
        private bool _ended, _blind;
        private volatile float _progress;

        public Scan(Settings s)
        {
            RoadChecks roads = new RoadChecks(Report);
            BuildingChecks buildings = new BuildingChecks(Report);
            Traffic = s.Traffic && (s.Checks(Kind.Route) || s.Checks(Kind.Stuck));
            _watch = new Watch(Traffic);
            _watches = Traffic || s.Checks(Kind.Restless);
            Plan(s, _first, Kind.Broken, roads.Broken);
            Plan(s, _first, Kind.Loose, roads.Loose);
            Plan(s, _first, Kind.Short, roads.Short);
            Plan(s, _first, Kind.Double, roads.Double);
            Plan(s, _first, Kind.Apart, roads.Apart);
            Plan(s, _first, Kind.CutOff, roads.CutOff);
            Plan(s, _first, Kind.NoAccess, buildings.NoAccess);
            Plan(s, _first, Kind.Line, buildings.Lines);
            Plan(s, _last, Kind.Restless, delegate { return _watch.Restless(Report, roads); });
            if (Traffic)
            {
                Plan(s, _last, Kind.Route, delegate { return _watch.Routes(Report); });
                Plan(s, _last, Kind.Stuck, delegate { return _watch.Stuck(Report); });
            }
            _works = _first.Count + _last.Count;
        }

        private static void Plan(Settings s, Queue<Work> into, Kind kind, Func<IEnumerator> start) { if (s.Checks(kind)) into.Enqueue(new Work { Kind = kind, Start = start }); }

        public bool Finished { get { return _finished; } }
        /// <summary>True when all that is left is to follow the city.</summary>
        public bool Watching { get { return _watching; } }
        /// <summary>From 0 to 1.</summary>
        public float Progress { get { return _progress; } }

        /// <summary>Ends it at the next chance. What was found is thrown away.</summary>
        public void Stop() { _stopped = true; }

        /// <summary>About how long the city still has to be followed, in seconds.</summary>
        public int SecondsLeft
        {
            get
            {
                float seen = Seen, since = _watch.Seconds - _watch.Began;
                // At first there is nothing to count from.
                return Math.Max(1, (int)Math.Ceiling((1f - seen) * (seen < 0.1f ? (Traffic ? 13f : 2f) : since / seen)));
            }
        }

        /// <summary>Before each step of the game, also while it is paused.</summary>
        public void Tick()
        {
            if (_finished) return;
            if (_stopped) { _finished = true; return; }
            if (_watches) Follow(_watch.Tick);
            _clock.Start();
            double until = _clock.Elapsed.TotalMilliseconds + Turn;
            do { if (!Go()) break; } while (_clock.Elapsed.TotalMilliseconds < until);
            _clock.Stop();
            Report.Milliseconds = (float)_clock.Elapsed.TotalMilliseconds;
            Report.Frames = _watch.Frames;
            float looked = _works == 0 ? 1f : (float)_done / _works;
            _progress = _watches ? 0.15f * looked + 0.85f * Seen : looked;
            _finished = _ended;
        }

        /// <summary>Before each of the game's own frames.</summary>
        public void Frame() { if (!_finished && !_stopped && _watches && _last.Count > 0) Follow(_watch.Frame); }

        /// <summary>An error in what follows the city ends only the checks that need it.</summary>
        private void Follow(Action what)
        {
            if (_blind) return;
            try { what(); }
            catch (Exception e)
            {
                _blind = true;
                UnityEngine.Debug.LogError("[CS1_CityCheck] The city could not be followed. " + e);
                foreach (Work w in _last) { Report.Looked |= Kinds.Bit(w.Kind); Report.Failed |= Kinds.Bit(w.Kind); _done++; }
                _last.Clear();
            }
        }

        /// <summary>How much of the time for following the city has passed.</summary>
        private float Seen
        {
            get
            {
                if (!_watches || _blind) return 1f;
                if (!Traffic) return Math.Min(1f, _watch.Ticks / (float)EnoughTicks);
                float seconds = _watch.Seconds;
                if (seconds > Never) return 1f;
                return Math.Min(1f, Math.Max(_watch.Frames / (float)EnoughFrames, _watch.Frames < LeastFrames ? 0f : seconds / Longest));
            }
        }

        /// <summary>A small piece of the work. False when there is nothing more to do in this step.</summary>
        private bool Go()
        {
            if (_now == null)
            {
                Queue<Work> from = _first.Count > 0 ? _first : _last;
                if (from == _last && Seen < 1f) { _watching = true; return false; }
                if (from.Count == 0) { _ended = true; return false; }
                _work = from.Dequeue();
                Report.Looked |= Kinds.Bit(_work.Kind);
                if (Kinds.NeedsTraffic(_work.Kind) && _watch.Frames < LeastFrames) { Report.Failed |= Kinds.Bit(_work.Kind); _done++; return true; }
                _now = _work.Start();
            }
            try
            {
                if (_now.MoveNext()) return !ReferenceEquals(_now.Current, NextTick);
            }
            catch (Exception e)
            {
                Report.Failed |= Kinds.Bit(_work.Kind);
                UnityEngine.Debug.LogError("[CS1_CityCheck] The check for " + _work.Kind + " failed. " + e);
            }
            _now = null;
            _done++;
            return true;
        }
    }
}
