using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>What the player is looking at. It stays when the window is closed, or built again for another screen.</summary>
    public class View
    {
        public const int Check = 0, Inspect = 1, Limits = 2, Settings = 3;

        public int Page;
        /// <summary>The kind whose list is shown, or null for all of them.</summary>
        public Kind? Open;
        /// <summary>The one in that list that the player has chosen, or null.</summary>
        public Place Chosen;
        /// <summary>Which of its places, for something that was in many.</summary>
        public int Spot;
        /// <summary>What the page about one thing tells about, or null.</summary>
        public Place Inspected;
        /// <summary>What a number is looked up as. The place in Text.FindKinds.</summary>
        public int Find;
    }

    /// <summary>What the large button at the bottom does right now.</summary>
    public class Main
    {
        public string Text, Help;
        public Action Click;
        public bool Enabled = true;
        /// <summary>The button beside it while there is a question. Null when there is none.</summary>
        public string OtherText, OtherHelp;
        public Action Other;
    }

    /// <summary>One page of the window.</summary>
    public abstract class Page
    {
        protected readonly Panel Window;
        protected readonly Controller Controller;
        protected readonly UiKit Kit;
        public readonly UIPanel Root;

        protected Page(Panel window, Controller controller, UiKit kit, UIPanel root) { Window = window; Controller = controller; Kit = kit; Root = root; }

        protected View View { get { return Controller.View; } }

        /// <summary>Shows everything again after a change.</summary>
        public abstract void Refresh();
        /// <summary>Every frame while the page is shown.</summary>
        public virtual void Tick() { }
        /// <summary>The line at the bottom while the mouse points at nothing.</summary>
        public abstract string Help { get; }
        public abstract Main Main { get; }

        /// <summary>The same question before anything goes, whichever page it is asked from. Null while there is nothing to ask or wait for.</summary>
        protected Main Asking
        {
            get
            {
                Repairs r = Controller.Repairs;
                switch (r.Now)
                {
                    case Repairs.Step.Asking: return new Main { Text = r.Kind == Kind.Restless && !r.IsDelete ? Text.Hold : Text.Remove, Help = r.Message, Click = Controller.SayYes, OtherText = Text.Cancel, OtherHelp = r.Message, Other = Controller.SayNo };
                    case Repairs.Step.Copying: return new Main { Text = Text.Copying, Help = Text.Copying, Enabled = false };
                    case Repairs.Step.Working: return new Main { Text = Text.Working, Help = Text.Working, Enabled = false };
                    default: return null;
                }
            }
        }

        protected Main Report { get { return new Main { Text = Text.Report, Help = Text.ReportHelp, Click = Controller.SaveReport }; } }
    }
}
