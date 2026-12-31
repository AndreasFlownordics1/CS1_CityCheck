using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// The part of a window that moves it. The game's own one moves a window in units of the game's interface, and when it is let go it moves
    /// everything in the window to them too. On most screens they are not whole pixels, and then neither lines nor text are sharp.
    /// </summary>
    public class Grip : UIDragHandle
    {
        public Action Dropped;
        private Vector3 _mouse, _from;

        protected override void OnMouseDown(UIMouseEventParameter p)
        {
            base.OnMouseDown(p);
            _mouse = Input.mousePosition;
            _from = target.transform.position;
        }

        protected override void OnMouseMove(UIMouseEventParameter p)
        {
            p.Use();
            if ((p.buttons & UIMouseButton.Left) == 0) return;
            // The mouse is always on a whole pixel, so the window stays on them.
            Camera camera = GetUIView().uiCamera;
            target.transform.position = _from + camera.ScreenToWorldPoint(Input.mousePosition) - camera.ScreenToWorldPoint(_mouse);
        }

        protected override void OnMouseUp(UIMouseEventParameter p) { p.Use(); Dropped(); }
    }

    /// <summary>The window: a headline, four pages, and at the bottom a line of help and the one button that matters most right now.</summary>
    public class Panel
    {
        public const string RootName = "CS1_CityCheck_Window";
        public const float Width = 400, Height = 568, Pad = 20, Inner = Width - 2 * Pad, Top = 102, Foot = Height - 94;
        /// <summary>How high a page is.</summary>
        public const float Room = Foot - Top;
        private const float ButtonTop = 48, ButtonHigh = 30, HelpSize = 12, HelpHigh = 34;

        private readonly Controller _controller;
        private readonly UiKit _kit;
        private readonly UIPanel _root;
        private readonly Page[] _pages = new Page[Text.Pages.Length];
        private readonly UIButton[] _tabs = new UIButton[Text.Pages.Length];
        private readonly UISlicedSprite[] _underlines = new UISlicedSprite[Text.Pages.Length];
        private UISlicedSprite _close;
        private UILabel _help;
        private UIButton _main, _other;
        private Main _now;
        private Func<string> _pointed;
        private string _message, _stopped;
        private bool _fresh;

        public Panel(Controller controller)
        {
            _controller = controller;
            _kit = new UiKit(1f);
            _root = _kit.Root<UIPanel>(RootName, Width, Height);
            // Half a window is of no use, and nobody would know of it and take it away.
            try { Build(); }
            catch (Exception) { Destroy(); throw; }
        }

        private void Build()
        {
            _root.isVisible = false;
            _root.canFocus = true;
            _root.eventMouseWheel += delegate(UIComponent c, UIMouseEventParameter e) { e.Use(); };
            _root.eventKeyDown += OnKey;
            const float around = UiKit.ShadowSize;
            _kit.Shape(_root, UiKit.Shadow, new Color(0f, 0f, 0f, 0.66f), -around, 8 - around, Width + 2 * around, Height + 2 * around);
            _kit.Shape(_root, UiKit.Sheet, UiKit.Ground, 0, 0, Width, Height);

            BuildHeader();
            BuildTabs();
            BuildFooter();
            _pages[View.Check] = new CheckPage(this, _controller, _kit, MakePage());
            _pages[View.Inspect] = new InspectPage(this, _controller, _kit, MakePage());
            _pages[View.Limits] = new LimitsPage(this, _controller, _kit, MakePage());
            _pages[View.Settings] = new SettingsPage(this, _controller, _kit, MakePage());
            Refresh();
        }

        public bool IsOpen { get { return _root.isVisible; } }

        /// <summary>True when the player has chosen another resolution. Everything in the window is drawn for one size.</summary>
        public bool Outdated { get { return _kit.Outdated; } }

        public void Destroy()
        {
            // Unity removes it at the end of the frame, and a new window can be there before that.
            if (_root != null) { _root.isVisible = false; UnityEngine.Object.Destroy(_root.gameObject); }
            _kit.Destroy();
        }

        public void Show(bool open)
        {
            _root.isVisible = open;
            if (!open) return;
            Place(false);
            Refresh();
            _root.BringToFront();
            _root.Focus();
        }

        /// <summary>Takes the keys, so that Esc comes here and not to the game.</summary>
        public void Focus() { _root.Focus(); }

        /// <summary>Every frame while the window is open.</summary>
        public void Tick()
        {
            if (!_root.isVisible) return;
            UiKit.Settle(_root);
            _pages[_controller.View.Page].Tick();
        }

        public void Refresh()
        {
            int page = _controller.View.Page;
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i].Root.isVisible = _underlines[i].isVisible = i == page;
                UiKit.ShowIcon(_tabs[i], "");
                UiKit.Ink(_tabs[i], i == page ? UiKit.Light : UiKit.Soft);
            }
            _close.isVisible = page != View.Limits && Limits.Closest != null;
            _pages[page].Refresh();
            RefreshFooter();
        }

        /// <summary>The large button, and the line of help above it.</summary>
        public void RefreshFooter()
        {
            _now = _pages[_controller.View.Page].Main;
            bool two = _now.OtherText != null;
            const float half = (Inner - 8) / 2;
            _other.isVisible = two;
            if (two) _other.text = _now.OtherText;
            _kit.PutFramed(_main, two ? half + 8 : 0, ButtonTop, two ? half : Inner, ButtonHigh);
            _main.text = _now.Text;
            _main.isEnabled = _now.Enabled;
            ShowHelp();
        }

        // Building

        private void BuildHeader()
        {
            UIPanel header = _kit.Area(_root, 0, 0, Width, 50);
            Grip drag = UiKit.Add<Grip>(header);
            drag.target = _root;
            // The game would measure the window in the wrong pixels, so the edges of the screen are checked when it is let go.
            drag.constrainToScreen = false;
            _kit.Put(drag, 0, 0, Width, 50);
            drag.Dropped = delegate
            {
                Settings s = _controller.Settings;
                s.HasPosition = true;
                s.WindowX = _root.relativePosition.x;
                s.WindowY = _root.relativePosition.y;
                Place(true);
                _controller.SaveSoon();
            };
            _kit.Label(header, Text.Title, 16, true, UiKit.Light, Pad, 13, 240, 24, UIHorizontalAlignment.Left);
            Explain(_kit.IconButton(header, UiKit.Close, Width - Pad - 21, 13, _controller.ToggleWindow), delegate { return Text.CloseHelp; });
        }

        private void BuildTabs()
        {
            UIPanel tabs = _kit.Area(_root, Pad, 50, Inner, 38);
            _kit.Rule(tabs, 0, 36, Inner);
            float left = 0;
            for (int i = 0; i < _tabs.Length; i++)
            {
                int page = i;
                float wide = _kit.Measure(Text.Pages[i], 14, false);
                _tabs[i] = _kit.Button(tabs, Text.Pages[i], 14, left - 10, 2, wide + 20, 32, delegate { _controller.ShowPage(page); });
                _underlines[i] = _kit.Shape(tabs, UiKit.Bar, UiKit.Accent, left, 35, wide, 2);
                if (i == View.Limits) _close = _kit.Shape(tabs, UiKit.Dot, UiKit.Accent, left + wide + 3, 10, 5, 5);
                left += wide + 28;
            }
        }

        private UIPanel MakePage() { return _kit.Area(_root, Pad, Top, Inner, Room); }

        private void BuildFooter()
        {
            UIPanel footer = _kit.Area(_root, Pad, Foot, Inner, Height - Foot);
            _kit.Rule(footer, 0, 0, Inner);
            _help = _kit.Label(footer, "", HelpSize, false, UiKit.Soft, 0, 10, Inner, HelpHigh, UIHorizontalAlignment.Left);
            _other = _kit.Framed(footer, "", 13, 0, ButtonTop, (Inner - 8) / 2, ButtonHigh, delegate { if (_now.Other != null) _now.Other(); });
            _main = _kit.Framed(footer, "", 13, 0, ButtonTop, Inner, ButtonHigh, delegate { if (_now.Click != null) _now.Click(); });
            Explain(_other, delegate { return _now.OtherHelp; });
            Explain(_main, delegate { return _now.Help; });
        }

        // Help at the bottom

        /// <param name="text">What the mouse points at, or null.</param>
        public void Explain(UIComponent c, Func<string> text)
        {
            // A part inside another one gets the event first and uses it up, so its own help wins.
            c.eventMouseEnter += delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); _pointed = text; _fresh = false; ShowHelp(); };
            c.eventMouseLeave += delegate(UIComponent x, UIMouseEventParameter e) { e.Use(); _pointed = null; ShowHelp(); };
        }

        /// <summary>Something new to tell is shown until the mouse points at something else. A question stays until it is answered.</summary>
        public void ShowHelp()
        {
            string message = _controller.Message, problem = _controller.Problem, stopped = _controller.Stopped;
            if (message != _message) { _message = message; _fresh = message != null; }
            // Most often it is the button under the mouse that has just failed.
            if (stopped != _stopped) { _stopped = stopped; _fresh |= stopped != null; }
            string pointed = _pointed == null || _fresh || _controller.Repairs.Now == Repairs.Step.Asking ? null : _pointed();
            _help.text = _kit.FitBox(pointed ?? message ?? problem ?? _pages[_controller.View.Page].Help, HelpSize, Inner, HelpHigh);
            _help.textColor = pointed != null ? UiKit.Soft : message != null ? (_controller.IsTrouble ? UiKit.Accent : UiKit.Light) : problem != null ? UiKit.Accent : UiKit.Soft;
        }

        // The place on the screen

        /// <summary>At the top right, or where the player has moved it. Always inside the screen.</summary>
        private void Place(bool moved)
        {
            Settings s = _controller.Settings;
            Vector2 screen = UIView.GetAView().GetScreenResolution(), at = moved || s.HasPosition ? new Vector2(s.WindowX, s.WindowY) : new Vector2(screen.x - Width - 20, 64);
            _kit.Move(_root, at, screen);
        }

        private void OnKey(UIComponent c, UIKeyEventParameter e)
        {
            if (e.keycode != KeyCode.Escape || !_root.isVisible) return;
            e.Use();
            // From the field for a number it first only comes back here.
            if (e.source is UITextField) Focus(); else _controller.Escape();
        }
    }
}
