using UnityEngine;
using UnityEngine.UIElements;

namespace StoryMaker
{
    /// <summary>Conversions between the mouse, the 3D view and the interface.</summary>
    public static class Panel
    {
        public static VisualElement root;

        static Vector2 Flip(Vector2 screen) => new Vector2(screen.x, Screen.height - screen.y);
        public static Vector2 FromScreen(Vector2 screen) => RuntimePanelUtils.ScreenToPanel(root.panel, Flip(screen));
        public static Vector2 FromWorld(Vector3 world, Camera cam) => RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, world, cam);

        /// <summary>Is the mouse over a button or panel rather than the 3D view?</summary>
        public static bool Covers(Vector2 screen) => root?.panel != null && root.panel.Pick(FromScreen(screen)) != null;

        /// <summary>Part of the screen (0-1, from the bottom left) that an element covers.</summary>
        public static Rect Viewport(VisualElement e)
        {
            var all = root.worldBound; var b = e.worldBound;
            if (all.width < 1f || all.height < 1f || float.IsNaN(b.width)) return new Rect(0, 0, 0, 0);
            return new Rect((b.x - all.x) / all.width, 1f - (b.yMax - all.y) / all.height, b.width / all.width, b.height / all.height);
        }

        public static void StopTyping() { (root?.panel?.focusController?.focusedElement as VisualElement)?.Blur(); }
    }
}
