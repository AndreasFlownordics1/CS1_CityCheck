using UnityEngine;

namespace CS1CityCheck
{
    /// <summary>
    /// Lets the mod draw on the map, whatever tool the player uses. The game can be told about something that draws, but not that it is gone
    /// again, so there is only ever one of these, and it does nothing while the mod is off.
    /// </summary>
    public class Overlay : IRenderableManager
    {
        // The height the game draws its own lines between.
        private const float Lowest = -1f, Highest = 1280f;

        private static bool _made;

        public static void Make()
        {
            if (_made) return;
            _made = true;
            RenderManager.RegisterRenderableManager(new Overlay());
        }

        public void EndOverlay(RenderManager.CameraInfo camera)
        {
            Controller c = Controller.Current;
            if (c != null) c.Draw(camera);
        }

        /// <param name="width">In metres.</param>
        public static void Circle(RenderManager.CameraInfo camera, Color color, Vector3 center, float width)
        {
            ToolManager.instance.m_drawCallData.m_overlayCalls++;
            RenderManager.instance.OverlayEffect.DrawCircle(camera, color, center, width, Lowest, Highest, false, true);
        }

        /// <summary>A colour over a whole piece of road.</summary>
        public static void Road(RenderManager.CameraInfo camera, Color color, ushort segment)
        {
            NetSegment[] all = NetManager.instance.m_segments.m_buffer;
            if (segment < all.Length && RoadChecks.IsThere(ref all[segment])) NetTool.RenderOverlay(camera, ref all[segment], color, color);
        }

        /// <summary>How wide something has to be on the map to look this wide on the screen, in units.</summary>
        public static float Metres(RenderManager.CameraInfo camera, Vector3 at, float units)
        {
            Camera c = camera.m_camera;
            return units * UiKit.ScreenScale * Vector3.Distance(camera.m_position, at) * 2f * Mathf.Tan(c.fieldOfView * 0.5f * Mathf.Deg2Rad) / c.pixelHeight;
        }

        // The rest of what the game asks of everything that draws.

        public string GetName() { return "CS1_CityCheck"; }
        public DrawCallData GetDrawCallData() { return new DrawCallData(); }
        public void BeginRendering(RenderManager.CameraInfo camera) { }
        public void EndRendering(RenderManager.CameraInfo camera) { }
        public void BeginOverlay(RenderManager.CameraInfo camera) { }
        public void UndergroundOverlay(RenderManager.CameraInfo camera) { }
        public void CheckReferences() { }
        public void InitRenderData() { }
        public bool CalculateGroupData(int groupX, int groupZ, int layer, ref int vertexCount, ref int triangleCount, ref int objectCount, ref RenderGroup.VertexArrays vertexArrays) { return false; }
        public void PopulateGroupData(int groupX, int groupZ, int layer, ref int vertexIndex, ref int triangleIndex, Vector3 groupPosition, RenderGroup.MeshData data, ref Vector3 min, ref Vector3 max, ref float maxRenderDistance, ref float maxInstanceDistance, ref bool requireSurfaceMaps) { }
    }
}
