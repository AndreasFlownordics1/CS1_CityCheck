using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>The page with everything there is a limit for. The numbers follow the city.</summary>
    public class LimitsPage : Page
    {
        private const float BarLeft = 118, BarWide = 92, BarHigh = 4, Every = 0.5f;
        private static readonly float LineHigh = (Panel.Room - 6) / Limits.All.Length;

        private readonly UISlicedSprite[] _bars = new UISlicedSprite[Limits.All.Length];
        private readonly UILabel[] _numbers = new UILabel[Limits.All.Length];
        private readonly int[] _shown = new int[Limits.All.Length];
        private float _next;
        private int? _closest;

        public LimitsPage(Panel window, Controller controller, UiKit kit, UIPanel root) : base(window, controller, kit, root)
        {
            for (int i = 0; i < _bars.Length; i++)
            {
                int mine = i;
                UIPanel line = Kit.Area(root, 0, i * LineHigh, Panel.Inner, LineHigh);
                Kit.Label(line, Text.LimitNames[i], 13, false, UiKit.Light, 0, 0, BarLeft, LineHigh, UIHorizontalAlignment.Left);
                Kit.Shape(line, UiKit.Bar, UiKit.Raise, BarLeft, (LineHigh - BarHigh) / 2, BarWide, BarHigh);
                _bars[i] = Kit.Shape(line, UiKit.Bar, UiKit.Soft, BarLeft, (LineHigh - BarHigh) / 2, 1, BarHigh);
                _numbers[i] = Kit.Label(line, "", 12.5f, false, UiKit.Soft, BarLeft + BarWide, 0, Panel.Inner - BarLeft - BarWide, LineHigh, UIHorizontalAlignment.Right);
                _shown[i] = -1;
                Window.Explain(line, delegate { return Limits.All[mine].Most == 0 ? Text.LimitElsewhere : string.Format(Text.LimitHelp[mine], Text.Number(Memory.Look().Game, 1)); });
            }
        }

        public override void Refresh()
        {
            _next = Time.realtimeSinceStartup + Every;
            for (int i = 0; i < _bars.Length; i++)
            {
                Limits l = Limits.All[i];
                int count = l.Count();
                if (count == _shown[i]) continue;
                _shown[i] = count;
                bool close = l.IsClose;
                _numbers[i].text = l.Tell(count);
                _numbers[i].textColor = close ? UiKit.Accent : UiKit.Soft;
                UiKit.Paint(_bars[i], close ? UiKit.Accent : UiKit.Soft);
                _bars[i].isVisible = count > 0;
                Kit.Put(_bars[i], BarLeft, (LineHigh - BarHigh) / 2, Mathf.Max(1f, BarWide * l.Share), BarHigh);
            }
        }

        public override void Tick()
        {
            if (Time.realtimeSinceStartup < _next) return;
            Refresh();
            // The line at the bottom tells about it.
            int? closest = Limits.Closest;
            if (closest == _closest) return;
            _closest = closest;
            Window.ShowHelp();
        }

        public override string Help
        {
            get
            {
                int? i = Limits.Closest;
                return i == null ? Text.LimitsPageHelp : string.Format(Text.LimitsCloseHelp, Text.LimitNames[i.Value].ToLowerInvariant());
            }
        }

        public override Main Main { get { return Report; } }
    }
}
