using System;
using System.Collections;
using System.Collections.Generic;
using ColossalFramework.UI;
using CS1CityCheck;
using UnityEngine;

namespace Bench
{
    /// <summary>For all the tests of the mod: builds the city they need, and reads the mod's window as a player would.</summary>
    public abstract class ModTest : BenchTest
    {
        // The city

        private static T Named<T>(List<T> all, string name) where T : PrefabInfo
        {
            T p = all.Find(delegate(T o) { return o.name == name; });
            if (p == null) throw new Exception("There is no " + typeof(T).Name + " called " + name + ".");
            return p;
        }

        protected NetInfo Net(string name) { return Named(Stage.Nets, name); }
        protected BuildingInfo House(string name) { return Named(Stage.Buildings, name); }

        /// <summary>16 m wide, with cars in both directions.</summary>
        protected NetInfo Street { get { return Net("Basic Road"); } }
        /// <summary>16 m wide and as deep. Next to a street it stands 16 m from the middle of it.</summary>
        protected BuildingInfo Home { get { return House("L1 2x2 Detached01"); } }

        protected static Vector3 At(float x, float z) { return City.Land(x, z); }
        protected static NetNode[] Nodes { get { return NetManager.instance.m_nodes.m_buffer; } }
        protected static NetSegment[] Segments { get { return NetManager.instance.m_segments.m_buffer; } }
        protected static Building[] Houses { get { return BuildingManager.instance.m_buildings.m_buffer; } }

        /// <summary>The same as PublishSegmentChanges in ExtSegmentManager of TM:PE 11.</summary>
        protected static void TrafficManagerTouches(ushort road)
        {
            Segments[road].m_modifiedIndex = SimulationManager.instance.m_currentBuildIndex++;
            Segments[road].m_buildIndex++;
        }

        protected ushort NodeAt(float x, float z)
        {
            ushort node = City.NodeAt(Street, At(x, z));
            if (node == 0) throw new Exception("There is no node at " + x + ", " + z + ".");
            return node;
        }

        protected ushort HouseAt(float x, float z)
        {
            for (int i = 1; i < Houses.Length; i++) if (Houses[i].m_flags != 0 && Vector3.Distance(Houses[i].m_position, At(x, z)) < 0.01f) return (ushort)i;
            throw new Exception("There is no house at " + x + ", " + z + ".");
        }

        /// <summary>
        /// A street from west to east with a node every 80 m, that leaves the map in the west. Another goes north from the middle of it.
        /// There are homes on both sides.
        /// </summary>
        protected void MakeCity()
        {
            City.Road(Street, At(-400f, 0f), At(-320f, 0f), At(-240f, 0f), At(-160f, 0f), At(-80f, 0f), At(0f, 0f), At(80f, 0f), At(160f, 0f), At(240f, 0f));
            City.Road(Street, At(0f, 0f), At(0f, 80f), At(0f, 160f));
            Nodes[NodeAt(-400f, 0f)].m_flags |= NetNode.Flags.Outside;
            for (int i = 0; i < 6; i++) City.House(Home, At(-280f + 80f * i, i % 2 == 0 ? 16f : -16f), i % 2 == 0 ? 180f : 0f);
            City.Finish();
        }

        // The window

        protected UIPanel Root { get { return UIView.Find<UIPanel>(Panel.RootName); } }
        protected UIButton Top { get { return UIView.Find<UIButton>(OpenButton.RootName); } }
        protected bool IsOpen { get { return Root != null && Root.isVisible; } }
        protected IEnumerator Turn(int page) { return Click(Button(Text.Pages[page])); }

        protected UILabel Label(string text) { foreach (UILabel l in All<UILabel>(Root)) if (l.text == text) return l; throw new Exception("The window does not say: " + text); }
        protected bool Reads(string text) { foreach (UILabel l in All<UILabel>(Root)) if (l.text == text) return true; return false; }
        protected UIButton Button(string text) { foreach (UIButton b in All<UIButton>(Root)) if (b.text == text) return b; throw new Exception("The window has no button called " + text); }
        protected bool Has(string text) { foreach (UIButton b in All<UIButton>(Root)) if (b.text == text) return true; return false; }

        /// <summary>A line, a row or a switch is one wide button with the text on it.</summary>
        protected UIButton Row(string name) { foreach (UILabel l in All<UILabel>(Root)) if (l.text == name && l.parent is UIButton) return (UIButton)l.parent; throw new Exception("There is no line called " + name); }

        protected UIButton Icon(string icon) { foreach (UIButton b in All<UIButton>(Root)) if (b.normalFgSprite == icon) return b; throw new Exception("There is no " + icon); }

        /// <summary>The large button at the bottom. With a question there are two, and this is the right one.</summary>
        protected UIButton Large
        {
            get
            {
                UIButton best = null;
                foreach (UIButton b in All<UIButton>(Root)) if (Place(b).yMin > Place(Root).yMin + Panel.Foot + 40f && (best == null || Place(b).xMin > Place(best).xMin)) best = b;
                return best;
            }
        }

        /// <summary>What the line at the bottom says. It is the only text there.</summary>
        protected string Help { get { foreach (UILabel l in All<UILabel>(Root)) if (Bottom(l)) return l.text; return null; } }

        /// <summary>True for the line of help, which stands right under the page.</summary>
        protected bool Bottom(UILabel l) { float down = Place(l).yMin - Place(Root).yMin - Panel.Foot; return down > 5f && down < 20f; }

        /// <summary>The game cuts off text that is too wide or too tall.</summary>
        protected void CheckTexts(string when)
        {
            string cut = "";
            Rect all = Place(Root);
            foreach (UILabel l in All<UILabel>(Root)) if (!Fits(l, l.text)) cut += " | " + l.text;
            foreach (UIButton b in All<UIButton>(Root)) if (!Fits(b, b.text)) cut += " | " + b.text;
            foreach (UIComponent c in All<UIComponent>(Root))
            {
                Rect r = Place(c);
                bool shadow = c is UISlicedSprite && ((UISlicedSprite)c).spriteName == UiKit.Shadow;
                if (!shadow && (r.xMin < all.xMin - 0.6f || r.xMax > all.xMax + 0.6f || r.yMin < all.yMin - 0.6f || r.yMax > all.yMax + 0.6f)) cut += " | " + c.GetType().Name + " at " + r;
            }
            Check(cut == "", when + " has room for everything in it" + cut);
        }

        /// <summary>Every part of something stands on whole pixels of the screen, so its lines and text are sharp.</summary>
        protected void CheckSharp(string what, UIComponent root)
        {
            string blurred = "";
            int count = 0;
            foreach (UIComponent c in root.GetComponentsInChildren<UIComponent>())
            {
                if (c.size.x * c.size.y == 0f) continue;
                Vector3[] corners = c.GetCorners();
                Vector3 a = Stage.Camera.WorldToScreenPoint(corners[0]), b = Stage.Camera.WorldToScreenPoint(corners[2]);
                if (Whole(a) && Whole(b) || ++count > 3) continue;
                blurred += " | " + c.GetType().Name + " from " + a.x + ", " + a.y + " to " + b.x + ", " + b.y;
            }
            Check(count == 0, what + " is sharp" + (count > 0 ? ", but " + count + " parts are not" + blurred : ""));
        }

        private static bool Whole(Vector3 v) { return Mathf.Abs(v.x - Mathf.Round(v.x)) < 0.03f && Mathf.Abs(v.y - Mathf.Round(v.y)) < 0.03f; }

        // The check

        /// <summary>Checks the whole city and waits until it is done, with many steps of the city in every picture.</summary>
        protected IEnumerator CheckCity()
        {
            Mod.CheckCity();
            Check(Mod.IsChecking, "the check starts");
            City.StepsEach = 8;
            for (float until = Time.realtimeSinceStartup + 30f; Mod.IsChecking;)
            {
                if (Time.realtimeSinceStartup > until) throw new Exception("The check did not end.");
                yield return null;
            }
            City.StepsEach = 1;
            yield return Frames(2);
        }

        // Changing the city

        /// <summary>Waits for the game to save a copy of the city, and ends it. The name of the copy is what the mod asked for.</summary>
        protected IEnumerator Copy(bool works)
        {
            for (int i = 0; i < 10 && BenchSave.Name == null; i++) yield return null;
            Check(BenchSave.Name != null && Mod.Repairs.Now == Repairs.Step.Copying, "a copy of the city is saved first");
            if (BenchSave.Name == null) yield break;
            yield return Frames(5);
            Check(Mod.Repairs.Now == Repairs.Step.Copying, "the mod waits for the copy");
            CopyName = BenchSave.Name;
            BenchSave.Name = null;
            string file = System.IO.Path.Combine(ColossalFramework.IO.DataLocation.saveLocation, ColossalFramework.IO.PathEscaper.Escape(CopyName) + ".crp");
            if (works)
            {
                System.IO.Directory.CreateDirectory(ColossalFramework.IO.DataLocation.saveLocation);
                System.IO.File.WriteAllText(file, "a city");
            }
            typeof(SavePanel).GetField("m_IsSaving", Hidden).SetValue(null, false);
            yield return Settled();
        }

        protected string CopyName;

        /// <summary>Waits until the mod is done with what it does to the city.</summary>
        protected IEnumerator Settled()
        {
            for (int i = 0; i < 60 && Mod.Repairs.Busy; i++) yield return null;
            Check(!Mod.Repairs.Busy, "the mod is done");
            yield return Frames(2);
        }

        /// <summary>What was found at one place, as the player reads it.</summary>
        protected static string Told(Place p)
        {
            InstanceID i = p.Id;
            string what = i.NetSegment != 0 ? "road " + i.NetSegment : i.NetNode != 0 ? "node " + i.NetNode : i.Building != 0 ? "house " + i.Building : i.TransportLine != 0 ? "line " + i.TransportLine : i.Vehicle != 0 ? "car " + i.Vehicle : i.CitizenInstance != 0 ? "person " + i.CitizenInstance : "nothing";
            return what + ": " + Names.Detail(p);
        }

        /// <summary>Everything the last check found, with one line for each place.</summary>
        protected List<string> Found
        {
            get
            {
                List<string> all = new List<string>();
                for (int i = 0; i < Kinds.Count; i++)
                {
                    if (Mod.Findings.HasFailed((Kind)i)) all.Add((Kind)i + " failed");
                    foreach (Place p in Mod.Findings[(Kind)i]) all.Add((Kind)i + " " + Told(p));
                }
                return all;
            }
        }

        /// <summary>The last check found exactly this, in any order. A question mark at the end stands for anything.</summary>
        protected void Finds(string when, params string[] wanted)
        {
            List<string> more = Found, less = new List<string>();
            foreach (string w in wanted)
            {
                string start = w.EndsWith("?") ? w.Substring(0, w.Length - 1) : null;
                int i = more.FindIndex(delegate(string m) { return start == null ? m == w : m.StartsWith(start); });
                if (i < 0) less.Add(w); else more.RemoveAt(i);
            }
            string bad = "";
            foreach (string s in less) bad += "\n    not found: " + s;
            foreach (string s in more) bad += "\n    found too: " + s;
            Check(bad == "", when + bad);
        }
    }
}
