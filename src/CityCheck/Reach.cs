using System;
using System.Collections.Generic;

namespace CS1CityCheck
{
    /// <summary>
    /// Finds out which places in a network of one-way links can be reached from home, and which can get back there. It knows nothing about
    /// the game, so it can be tested without it.
    /// </summary>
    public class Reach
    {
        private readonly int _nodes;
        private int _links;
        private int[] _from, _to;

        /// <summary>For each node, whether home can reach it, and whether it can reach home.</summary>
        public bool[] In, Out;

        public Reach(int nodes, int links)
        {
            _nodes = nodes;
            _from = new int[links];
            _to = new int[links];
        }

        public void Link(int from, int to)
        {
            if (_links == _from.Length) { Array.Resize(ref _from, 2 * _links + 16); Array.Resize(ref _to, 2 * _links + 16); }
            _from[_links] = from;
            _to[_links++] = to;
        }

        /// <param name="home">The nodes that count as one place, like all the ways out of the map.</param>
        public void Solve(ICollection<int> home)
        {
            In = Flood(home, _from, _to);
            Out = Flood(home, _to, _from);
        }

        private bool[] Flood(ICollection<int> home, int[] from, int[] to)
        {
            int[] first, next;
            Sort(from, to, out first, out next);
            bool[] seen = new bool[_nodes];
            int[] queue = new int[_nodes];
            int tail = 0;
            foreach (int n in home) if (!seen[n]) { seen[n] = true; queue[tail++] = n; }
            for (int head = 0; head < tail; head++)
            {
                int n = queue[head];
                for (int i = first[n]; i < first[n + 1]; i++) if (!seen[next[i]]) { seen[next[i]] = true; queue[tail++] = next[i]; }
            }
            return seen;
        }

        /// <summary>Puts all links from the same node together. The ones of node n are from first[n] up to first[n + 1].</summary>
        private void Sort(int[] from, int[] to, out int[] first, out int[] next)
        {
            first = new int[_nodes + 1];
            next = new int[_links];
            for (int i = 0; i < _links; i++) first[from[i] + 1]++;
            for (int n = 0; n < _nodes; n++) first[n + 1] += first[n];
            int[] at = (int[])first.Clone();
            for (int i = 0; i < _links; i++) next[at[from[i]]++] = to[i];
        }

        /// <summary>
        /// The largest group of nodes that can all reach each other. It is home when nothing else is. (Tarjan's method, without calling itself,
        /// because a large city would need too much room for that.)
        /// </summary>
        public List<int> Largest()
        {
            int[] first, next;
            Sort(_from, _to, out first, out next);
            int[] order = new int[_nodes], low = new int[_nodes], at = new int[_nodes], path = new int[_nodes], open = new int[_nodes];
            bool[] isOpen = new bool[_nodes];
            int count = 0, opened = 0;
            List<int> best = new List<int>();
            for (int start = 0; start < _nodes; start++)
            {
                if (order[start] != 0) continue;
                int depth = 0;
                path[depth] = start;
                while (depth >= 0)
                {
                    int n = path[depth];
                    if (order[n] == 0)
                    {
                        order[n] = low[n] = ++count;
                        at[n] = first[n];
                        open[opened++] = n;
                        isOpen[n] = true;
                    }
                    bool deeper = false;
                    while (at[n] < first[n + 1])
                    {
                        int m = next[at[n]++];
                        if (order[m] == 0) { path[++depth] = m; deeper = true; break; }
                        if (isOpen[m]) low[n] = Math.Min(low[n], order[m]);
                    }
                    if (deeper) continue;
                    if (low[n] == order[n])
                    {
                        List<int> group = new List<int>();
                        int m;
                        do { m = open[--opened]; isOpen[m] = false; group.Add(m); } while (m != n);
                        if (group.Count > best.Count) best = group;
                    }
                    if (--depth >= 0) low[path[depth]] = Math.Min(low[path[depth]], low[n]);
                }
            }
            return best;
        }
    }

    /// <summary>Puts things into groups by telling, two at a time, which of them belong together.</summary>
    public class Groups
    {
        private readonly int[] _of;

        public Groups(int count)
        {
            _of = new int[count];
            for (int i = 0; i < count; i++) _of[i] = i;
        }

        /// <summary>The number that stands for the whole group.</summary>
        public int Of(int i)
        {
            while (_of[i] != i) { _of[i] = _of[_of[i]]; i = _of[i]; }
            return i;
        }

        public void Join(int a, int b)
        {
            a = Of(a);
            b = Of(b);
            if (a < b) _of[b] = a; else _of[a] = b;
        }
    }
}
