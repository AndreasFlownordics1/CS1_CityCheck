using System.Collections.Generic;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// The rings on the map around what was found. Only the nearest ones are drawn, because every ring costs a little in each frame. The one
    /// the player has chosen stands out, together with the roads that belong to it.
    /// </summary>
    public class Marks
    {
        public const int Most = 60;
        /// <summary>A ring never gets smaller than this on the screen, so it can be seen from high above.</summary>
        private const float Smallest = 22f;

        private readonly List<Place> _near = new List<Place>();
        private readonly List<float> _far = new List<float>();
        private Place _chosen;
        private Vector3 _at;

        /// <summary>How many rings there are now, besides the chosen one.</summary>
        public int Count { get { return _near.Count; } }

        /// <param name="chosen">The one that stands out, or null.</param>
        /// <param name="at">Where on the map the chosen one is. It can be in several places.</param>
        public void Choose(Place chosen, Vector3 at) { _chosen = chosen; _at = at; }

        public void Clear() { _near.Clear(); _far.Clear(); }

        /// <summary>Takes one more list into account. The places nearest to the camera win.</summary>
        public void Add(List<Place> places, Vector3 camera)
        {
            foreach (Place p in places)
            {
                if (p.Fixed || !p.HasSpot) continue;
                float d = (p.At - camera).sqrMagnitude;
                int n = _near.Count;
                if (n == Most && d >= _far[n - 1]) continue;
                int i = _far.BinarySearch(d);
                if (i < 0) i = ~i;
                _far.Insert(i, d);
                _near.Insert(i, p);
                if (n == Most) { _far.RemoveAt(n); _near.RemoveAt(n); }
            }
        }

        public void Draw(RenderManager.CameraInfo camera)
        {
            Color light = UiKit.Light, strong = UiKit.Accent;
            light.a = 0.8f;
            foreach (Place p in _near) if (p != _chosen && !p.Fixed) Ring(camera, light, p.At, p.Size);
            if (_chosen == null) return;
            if (_chosen.Roads != null && !_chosen.Fixed)
            {
                Color road = strong;
                road.a = 0.45f;
                foreach (ushort s in _chosen.Roads) Overlay.Road(camera, road, s);
            }
            if (_at == Vector3.zero) return;
            Ring(camera, strong, _at, _chosen.Size);
            Ring(camera, strong, _at, _chosen.Size * 1.25f + Overlay.Metres(camera, _at, 6f));
        }

        private static void Ring(RenderManager.CameraInfo camera, Color color, Vector3 at, float size) { Overlay.Circle(camera, color, at, Mathf.Max(size, Overlay.Metres(camera, at, Smallest))); }
    }
}
