using System;
using ColossalFramework.UI;
using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>Puts the tool for pointing in the player's hand, and gives back the one they used before when they are done.</summary>
    public class Pointer
    {
        private readonly ToolController _tools;
        private readonly PointTool _tool;
        private readonly UIComponent _bar;
        private ToolBase _before;
        /// <summary>What the player was painting on districts. That tool forgets it when it is put away, and then its clicks do nothing.</summary>
        private DistrictPolicies.Policies _painting;

        /// <param name="safely">Runs what a click starts, so that an error never reaches the game.</param>
        public Pointer(Action<InstanceID> picked, Action stopped, Action<Action> safely)
        {
            _tools = ToolsModifierControl.toolController;
            _bar = UIView.Find("TSBar");
            if (_tools == null || _bar == null) throw new InvalidOperationException("The game's tools were not found.");
            _tool = _tools.gameObject.AddComponent<PointTool>();
            _tool.Picked = delegate(InstanceID id) { safely(delegate { picked(id); }); };
            _tool.Stopped = delegate { safely(stopped); };
        }

        /// <summary>The game can put the tool away at any time, and it can also bring it back after its bulldozer.</summary>
        public bool On { get { return _tool != null && _tools.CurrentTool == _tool; } }

        /// <summary>With the free camera there is no window to tell anything in.</summary>
        public bool CanOpen { get { return !(_tools.CurrentTool is CameraTool); } }

        public void Open()
        {
            if (On || !CanOpen) return;
            _before = _tools.CurrentTool;
            DistrictTool districts = _before as DistrictTool;
            if (districts != null) _painting = districts.m_specialization;
            // What the game does when the player picks one of its own tools.
            WorldInfoPanel.HideAllWorldInfoPanels();
            GameAreaInfoPanel.Hide();
            // While a building is being moved there is a panel with a button to stop that, and it only works with the game's tool in use. The
            // game shows the panel again when its tool is back.
            UIComponent moving = UIView.Find("MovingPanel");
            if (moving != null) moving.Hide();
            Use(_tool);
        }

        /// <summary>Goes back to what the player was doing.</summary>
        public void Close()
        {
            if (!On) return;
            Use(_before != null ? _before : ToolsModifierControl.GetTool<DefaultTool>());
            DistrictTool districts = _before as DistrictTool;
            if (districts != null) districts.m_specialization = _painting;
        }

        /// <summary>True when the keys belong to nobody, or only to a button that was clicked on the toolbar. Esc would then close the toolbar.</summary>
        public bool KeysAreFree
        {
            get
            {
                UIComponent now = UIView.activeComponent;
                return now == null || now is UIButton && now.transform.IsChildOf(_bar.transform);
            }
        }

        /// <summary>The game turns off its information view with every change of tool. Here the player should keep it.</summary>
        private void Use(ToolBase tool)
        {
            InfoManager info = InfoManager.instance;
            InfoManager.InfoMode mode = info.NextMode;
            InfoManager.SubInfoMode sub = info.NextSubMode;
            _tools.CurrentTool = tool;
            info.SetCurrentMode(mode, sub);
        }

        public void Destroy()
        {
            Close();
            UnityEngine.Object.Destroy(_tool);
        }
    }
}
