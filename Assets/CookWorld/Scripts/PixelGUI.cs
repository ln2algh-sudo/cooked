using System.Collections.Generic;
using UnityEngine;

namespace CookWorld
{
    /// <summary>
    /// Tiny immediate-mode UI kit in the Cook World deck style: pixel font,
    /// cream panels with chunky brown borders, outlined white titles.
    /// Works in every render pipeline and with both input systems (no Canvas/EventSystem needed).
    /// All coordinates are in a virtual 720-pixel-tall screen.
    /// </summary>
    public static class PixelGUI
    {
        public static Font font;

        public static readonly Color Dark = new Color32(74, 39, 22, 255);
        public static readonly Color Cream = new Color32(246, 231, 205, 255);
        public static readonly Color CreamSoft = new Color32(246, 231, 205, 235);
        public static readonly Color Gold = new Color32(255, 210, 110, 255);
        public static readonly Color Green = new Color32(76, 120, 40, 255);
        public static readonly Color Shade = new Color(0.12f, 0.06f, 0.03f, 0.6f);

        static Texture2D white;
        static readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();

        static Texture2D White
        {
            get
            {
                if (!white)
                {
                    white = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
                    white.SetPixel(0, 0, Color.white);
                    white.Apply();
                }
                return white;
            }
        }

        /// <summary>Call at the top of OnGUI. Returns the virtual screen size (height is always 720).</summary>
        public static Vector2 Begin()
        {
            float s = Screen.height / 720f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(s, s, 1f));
            return new Vector2(Screen.width / s, 720f);
        }

        public static GUIStyle Style(int size, TextAnchor anchor)
        {
            int key = size * 16 + (int)anchor;
            if (!styles.TryGetValue(key, out var st) || st == null)
            {
                st = new GUIStyle(GUI.skin.label)
                {
                    font = font,
                    fontSize = size,
                    alignment = anchor,
                    wordWrap = true,
                    richText = false,
                    clipping = TextClipping.Overflow
                };
                st.padding = new RectOffset(0, 0, 0, 0);
                styles[key] = st;
            }
            return st;
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, White);
            GUI.color = old;
        }

        /// <summary>Panel with a chunky pixel border and notched corners.</summary>
        public static void Panel(Rect r, Color fill, Color border, float bw = 6f)
        {
            Fill(new Rect(r.x + bw, r.y, r.width - bw * 2, r.height), border);
            Fill(new Rect(r.x, r.y + bw, r.width, r.height - bw * 2), border);
            Fill(new Rect(r.x + bw, r.y + bw, r.width - bw * 2, r.height - bw * 2), fill);
        }

        public static void Label(Rect r, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = true)
        {
            var st = Style(size, anchor);
            if (outline)
            {
                float o = Mathf.Max(2f, size / 12f);
                st.normal.textColor = Dark;
                GUI.Label(new Rect(r.x - o, r.y, r.width, r.height), text, st);
                GUI.Label(new Rect(r.x + o, r.y, r.width, r.height), text, st);
                GUI.Label(new Rect(r.x, r.y - o, r.width, r.height), text, st);
                GUI.Label(new Rect(r.x, r.y + o, r.width, r.height), text, st);
                GUI.Label(new Rect(r.x + o, r.y + o * 1.5f, r.width, r.height), text, st);
            }
            st.normal.textColor = color;
            GUI.Label(r, text, st);
        }

        public static bool Button(Rect r, string text, int size = 22)
        {
            bool hover = r.Contains(Event.current.mousePosition);
            Rect draw = hover ? new Rect(r.x, r.y - 3, r.width, r.height) : r;
            Fill(new Rect(draw.x + 6, draw.y + 6, draw.width, draw.height), new Color(0, 0, 0, 0.25f));
            Panel(draw, hover ? Gold : Cream, Dark, 6f);
            Label(draw, text, size, Dark, TextAnchor.MiddleCenter, false);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        public static void DrawSprite(Rect r, Sprite s, Color tint)
        {
            if (!s || !s.texture) return;
            Rect tr = s.textureRect;
            Texture2D tex = s.texture;
            float aspect = tr.width / tr.height;
            Rect d = r;
            if (r.width / r.height > aspect) { d.width = r.height * aspect; d.x = r.x + (r.width - d.width) * 0.5f; }
            else { d.height = r.width / aspect; d.y = r.y + (r.height - d.height) * 0.5f; }
            Rect uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
            var old = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(d, tex, uv);
            GUI.color = old;
        }

        public static void DrawSprite(Rect r, Sprite s) => DrawSprite(r, s, Color.white);
    }
}
