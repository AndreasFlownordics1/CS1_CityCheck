using System;
using System.Collections.Generic;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>One thing that was found, with a place on the map. Nothing in it changes after the check, except that it can be put right.</summary>
    public class Place
    {
        /// <summary>What it is about. Empty when it is no longer in the city.</summary>
        public InstanceID Id;
        /// <summary>The game uses its numbers again. This tells whether the number still stands for the same thing.</summary>
        public uint Built;
        public Vector3 At;
        /// <summary>How wide the ring around it is on the map, in metres.</summary>
        public float Size = 16f;
        /// <summary>For what the city has no name for. Null when the name can be looked up.</summary>
        public string Name;
        /// <summary>The name that was looked up. It is kept, because the city forgets it together with the thing.</summary>
        public string Label;
        /// <summary>What is wrong with this one, in a few words.</summary>
        public string Detail;
        /// <summary>What that means for the player. Null when the page has said it already.</summary>
        public string Help;
        /// <summary>How many it stands for, like the buildings on roads that lead nowhere.</summary>
        public int Count;
        /// <summary>The roads that belong to it, to draw on the map. Null for none.</summary>
        public ushort[] Roads;
        /// <summary>The stop of a line, when it is about one.</summary>
        public ushort Stop;
        /// <summary>All the places of something that was in many. Null for one place or none.</summary>
        public List<Vector3> Spots;
        /// <summary>The whole text, for the report. Null when there is no more to tell.</summary>
        public string Full;
        /// <summary>True when the mod has put it right.</summary>
        public bool Fixed;
        /// <summary>Puts it back as it was. Null when nothing was done, or when that is not possible. Only for the simulation.</summary>
        public Func<Outcome> Back;

        /// <summary>False for what is nowhere on the map.</summary>
        public bool HasSpot { get { return At != Vector3.zero; } }
    }

    /// <summary>What one check has found.</summary>
    public class Report
    {
        private readonly List<Place>[] _found = new List<Place>[Kinds.Count];

        /// <summary>The kinds that were looked for, and the ones that could not be, with one bit for each.</summary>
        public int Looked, Failed;
        /// <summary>How long the city was watched, in the game's own frames.</summary>
        public int Frames;
        /// <summary>How long the check itself worked, without the time it only watched.</summary>
        public float Milliseconds;

        public Report() { for (int i = 0; i < _found.Length; i++) _found[i] = new List<Place>(); }

        public List<Place> this[Kind k] { get { return _found[(int)k]; } }

        public void Add(Kind k, Place p) { _found[(int)k].Add(p); }

        public bool Has(Kind k) { return (Looked & Kinds.Bit(k)) != 0 && (Failed & Kinds.Bit(k)) == 0; }

        /// <summary>How many are still wrong.</summary>
        public static int Left(List<Place> places)
        {
            int n = 0;
            foreach (Place p in places) if (!p.Fixed) n++;
            return n;
        }
    }
}
