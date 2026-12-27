// 仅供离线测试。正式插件只引用游戏自带的 UnityEngine。
using System;
using System.Collections.Generic;
using Drawing = System.Drawing;

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static readonly Vector2 zero = new Vector2(0, 0);
        public static readonly Vector2 one = new Vector2(1, 1);
    }

    public struct Rect
    {
        public float x, y, width, height;
        public Rect(float x, float y, float width, float height)
        {
            this.x = x; this.y = y; this.width = width; this.height = height;
        }
        public bool Contains(Vector2 p) { return x <= p.x && p.x < x + width && y <= p.y && p.y < y + height; }
    }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f)
        {
            this.r = r; this.g = g; this.b = b; this.a = a;
        }
        public static readonly Color white = new Color(1, 1, 1, 1);
    }

    // 只记录遮罩创建、启用和父子关系，方便测试开关窗口与释放点击保护。
    public class GameObject : Object
    {
        private readonly Dictionary<Type, object> components = new Dictionary<Type, object>();
        public bool activeSelf = true;
        public readonly Transform transform;
        public GameObject(string name, params Type[] types)
        {
            foreach (Type t in types) components[t] = Activator.CreateInstance(t);
            transform = GetComponent<RectTransform>() ?? new RectTransform();
        }
        public T GetComponent<T>() where T : class
        {
            object value;
            return components.TryGetValue(typeof(T), out value) ? (T)value : null;
        }
        public void SetActive(bool value) { activeSelf = value; }
    }
    public class Transform : Object
    {
        public Transform parent;
        public void SetParent(Transform p, bool keepPosition) { parent = p; }
    }
    public class RectTransform : Transform { public Vector2 anchorMin, anchorMax, offsetMin, offsetMax; }
    public enum RenderMode { ScreenSpaceOverlay }
    public class Canvas : Object { public RenderMode renderMode; public int sortingOrder; }

    public enum EventType { Layout, Repaint, MouseDown, MouseDrag, MouseUp, ScrollWheel, Used, MouseMove, KeyDown, KeyUp }
    public class Event
    {
        public static Event current = new Event();
        public EventType type;
        public Vector2 mousePosition;
        public int button;
        public void Use() { type = EventType.Used; }
    }

    public enum TextAnchor { MiddleLeft, MiddleCenter, MiddleRight }
    public enum FontStyle { Normal, Bold }
    public class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string[] names, int size) { return new Font(); }
    }
    public class Texture2D : Object
    {
        public static readonly Texture2D whiteTexture = new Texture2D();
    }
    public class RectOffset
    {
        public int left, right, top, bottom;
        public RectOffset(int left, int right, int top, int bottom)
        {
            this.left = left; this.right = right; this.top = top; this.bottom = bottom;
        }
    }
    public class GUIStyleState { public Color textColor = Color.white; }
    public class GUIStyle
    {
        public GUIStyleState normal = new GUIStyleState();
        public TextAnchor alignment;
        public Font font;
        public int fontSize = 16;
        public FontStyle fontStyle;
        public RectOffset padding = new RectOffset(0, 0, 0, 0);
        public bool wordWrap, richText;
        public GUIStyle() {}
        public GUIStyle(GUIStyle source)
        {
            normal.textColor = source.normal.textColor;
            alignment = source.alignment;
            font = source.font; fontSize = source.fontSize; fontStyle = source.fontStyle;
            padding = source.padding; wordWrap = source.wordWrap; richText = source.richText;
        }
    }
    public class GUISkin { public readonly GUIStyle label = new GUIStyle(); }

    public static class GUI
    {
        public static int depth;
        public static Color color = Color.white;
        public static readonly GUISkin skin = new GUISkin();
        private static Drawing.Bitmap bitmap;
        private static Drawing.Graphics graphics;

        // 预览使用窗口的实际绘制坐标。屏幕尺寸与鼠标事件使用相同的像素坐标系。
        public static void BeginPreview(int width, int height)
        {
            if (bitmap != null) throw new InvalidOperationException("End the previous preview first");
            Screen.width = width; Screen.height = height;
            bitmap = new Drawing.Bitmap(width, height);
            graphics = Drawing.Graphics.FromImage(bitmap);
            graphics.PageUnit = Drawing.GraphicsUnit.Pixel;
            graphics.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            graphics.Clear(Drawing.Color.FromArgb(37, 42, 49));
            Event.current = new Event { type = EventType.Repaint, mousePosition = new Vector2(-1, -1) };
        }

        public static void EndPreview(string fileName)
        {
            if (bitmap == null) throw new InvalidOperationException("No preview in progress");
            try
            {
                graphics.Dispose();
                bitmap.Save(fileName, Drawing.Imaging.ImageFormat.Png);
            }
            finally
            {
                bitmap.Dispose();
                bitmap = null;
                graphics = null;
            }
        }

        private static int Byte(float channel) { return Math.Max(0, Math.Min(255, (int)Math.Round(channel * 255))); }
        private static Drawing.Color Tint(Color value)
        {
            return Drawing.Color.FromArgb(Byte(color.a * value.a), Byte(color.r * value.r),
                Byte(color.g * value.g), Byte(color.b * value.b));
        }
        public static void DrawTexture(Rect rect, Texture2D texture)
        {
            if (graphics == null || rect.width <= 0 || rect.height <= 0) return;
            using (var brush = new Drawing.SolidBrush(Tint(Color.white)))
                graphics.FillRectangle(brush, rect.x, rect.y, rect.width, rect.height);
        }

        // 与游戏使用同一中文字体系列，按像素字号、对齐方式和可用空间近似排版。
        public static void Label(Rect rect, string text, GUIStyle style)
        {
            if (graphics == null || String.IsNullOrEmpty(text)) return;
            var pad = style.padding;
            var area = new Drawing.RectangleF(rect.x + pad.left, rect.y + pad.top,
                rect.width - pad.left - pad.right, rect.height - pad.top - pad.bottom);
            if (area.Width <= 0 || area.Height <= 0) return;
            var weight = style.fontStyle == FontStyle.Bold ? Drawing.FontStyle.Bold : Drawing.FontStyle.Regular;
            using (var font = new Drawing.Font("Microsoft YaHei UI", Math.Max(1, style.fontSize), weight, Drawing.GraphicsUnit.Pixel))
            using (var brush = new Drawing.SolidBrush(Tint(style.normal.textColor)))
            using (var format = new Drawing.StringFormat())
            {
                format.Alignment = style.alignment == TextAnchor.MiddleCenter ? Drawing.StringAlignment.Center :
                    style.alignment == TextAnchor.MiddleRight ? Drawing.StringAlignment.Far : Drawing.StringAlignment.Near;
                format.LineAlignment = Drawing.StringAlignment.Center;
                if (!style.wordWrap) format.FormatFlags |= Drawing.StringFormatFlags.NoWrap;
                graphics.DrawString(text, font, brush, area, format);
            }
        }
    }
}
namespace UnityEngine.UI
{
    public class GraphicRaycaster : UnityEngine.Object {}
    public class Image : UnityEngine.Object { public bool raycastTarget; public UnityEngine.Color color; }
}
