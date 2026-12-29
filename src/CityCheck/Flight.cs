using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>Takes the camera to a place, and shows what is under the ground when the place is there.</summary>
    public static class Flight
    {
        private static InfoManager.InfoMode _ours = InfoManager.InfoMode.None;

        /// <param name="size">How wide the place is, in metres.</param>
        public static void To(Vector3 at, float size)
        {
            CameraController c = ToolsModifierControl.cameraController;
            if (c == null) return;
            // It would stay with what it follows.
            c.ClearTarget();
            c.m_targetPosition = at;
            c.m_targetSize = Mathf.Clamp(40f + 3f * size, 80f, 600f);
            // From too low, the place would be behind the next building.
            c.m_targetAngle.y = Mathf.Max(c.m_targetAngle.y, 45f);
        }

        public static void To(InstanceID id, Vector3 at, float size)
        {
            To(at, size);
            NetInfo info = id.NetNode != 0 ? NetManager.instance.m_nodes.m_buffer[id.NetNode].Info : id.NetSegment != 0 ? NetManager.instance.m_segments.m_buffer[id.NetSegment].Info : null;
            InfoManager.InfoMode mode = InfoManager.InfoMode.None;
            InfoManager.SubInfoMode part = InfoManager.SubInfoMode.Default;
            if ((object)info != null && (object)info.m_class != null && (info.m_class.m_layer & ItemClass.Layer.Default) == 0)
            {
                if ((info.m_class.m_layer & ItemClass.Layer.WaterPipes) != 0) info.m_netAI.GetPlacementInfoMode(out mode, out part, 0f);
                else if ((info.m_class.m_layer & ItemClass.Layer.MetroTunnels) != 0) mode = InfoManager.InfoMode.Underground;
            }
            InfoManager all = InfoManager.instance;
            // A view that the player has chosen stays, except when it hides the place.
            if (mode == InfoManager.InfoMode.None && (all.NextMode != _ours || _ours == InfoManager.InfoMode.None)) { _ours = InfoManager.InfoMode.None; return; }
            _ours = mode;
            all.SetCurrentMode(mode, part);
        }

        /// <summary>Gives the player the normal map back.</summary>
        public static void Land()
        {
            if (_ours != InfoManager.InfoMode.None && InfoManager.exists && InfoManager.instance.NextMode == _ours) InfoManager.instance.SetCurrentMode(InfoManager.InfoMode.None, InfoManager.SubInfoMode.Default);
            _ours = InfoManager.InfoMode.None;
        }
    }
}
