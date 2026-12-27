using System.Collections.Generic;
using UnityEngine;

namespace BorderlandHarvest
{
    /// <summary>
    /// Erza Anti-Slop HD-2D RPG Atelier UI Kit ('atelier-borderland', WCAG AA >= 4.5:1).
    /// Procedural pixel-beveled RPG window frames, tactile hover/active button states, stat pills & zero package deps.
    /// </summary>
    public static class PlaceholderUIStyle
    {
        public const float RefWidth = 1920f;
        public const float RefHeight = 1080f;

        // Erza WCAG AA Brand Tokens (atelier-borderland)
        public static readonly Color ColOuterInk    = Hex("#0C090F", 1.00f);
        public static readonly Color ColCanvas      = Hex("#19141E", 0.96f);
        public static readonly Color ColPanel       = Hex("#231C29", 0.97f);
        public static readonly Color ColElevated    = Hex("#32283A", 1.00f);
        public static readonly Color ColHoverTint   = Hex("#443650", 1.00f);
        public static readonly Color ColBronzeTrim  = Hex("#9D7B4D", 1.00f);
        public static readonly Color ColBorder      = Hex("#53445E", 1.00f);
        public static readonly Color ColText        = Hex("#F6EFE0", 1.00f);
        public static readonly Color ColSubText     = Hex("#C9BEA6", 1.00f);
        public static readonly Color ColEmber       = Hex("#DF8C35", 1.00f);
        public static readonly Color ColGold        = Hex("#F2C438", 1.00f);
        public static readonly Color ColTrust       = Hex("#4DA366", 1.00f);
        public static readonly Color ColWater       = Hex("#3FA9EA", 1.00f);
        public static readonly Color ColDanger      = Hex("#D04B4B", 1.00f);
        public static readonly Color ColMood        = Hex("#DB7A58", 1.00f);
        public static readonly Color ColArcane      = Hex("#9E62D6", 1.00f);
        public static readonly Color ColDim         = new Color(0.04f, 0.03f, 0.06f, 0.80f);

        private static Texture2D _whiteTex;
        private static Texture2D _btnNormalTex;
        private static Texture2D _btnHoverTex;
        private static Texture2D _btnActiveTex;
        private static Texture2D _vignetteTex;

        private static GUIStyle _labelStyle;
        private static GUIStyle _boldStyle;
        private static GUIStyle _btnStyle;

        private static readonly List<Rect> _blockingRects = new List<Rect>(24);
        private static bool _fullScreenModalOpen;

        public static void ResetHitRects()
        {
            _blockingRects.Clear();
            _fullScreenModalOpen = false;
        }

        public static void RegisterBlockingRect(Rect virtualRect)
        {
            _blockingRects.Add(virtualRect);
        }

        public static void SetFullScreenModalOpen(bool open)
        {
            if (open) _fullScreenModalOpen = true;
        }

        public static Vector2 GetVirtualMousePosition()
        {
            Vector3 m = InputCompat.GetMousePosition();
            float w = Mathf.Max(1f, Screen.width);
            float h = Mathf.Max(1f, Screen.height);
            return new Vector2((m.x / w) * RefWidth, ((h - m.y) / h) * RefHeight);
        }

        public static bool IsPointerOverUI()
        {
            if (_fullScreenModalOpen) return true;
            Vector2 p = GetVirtualMousePosition();
            for (int i = 0; i < _blockingRects.Count; i++)
            {
                if (_blockingRects[i].Contains(p)) return true;
            }
            return false;
        }

        public static Matrix4x4 BeginScaled1080p()
        {
            EnsureInit();
            Matrix4x4 prev = GUI.matrix;
            float sx = Screen.width / RefWidth;
            float sy = Screen.height / RefHeight;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(sx, sy, 1f));
            return prev;
        }

        public static void EndScaled1080p(Matrix4x4 prev)
        {
            GUI.matrix = prev;
        }

        private static void EnsureInit()
        {
            if (_whiteTex == null)
            {
                _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _whiteTex.SetPixel(0, 0, Color.white);
                _whiteTex.Apply();
                _whiteTex.hideFlags = HideFlags.HideAndDontSave;
            }

            if (_btnNormalTex == null)
            {
                _btnNormalTex = MakeBevelButtonTex(1.00f, 1.18f, 0.72f);
                _btnHoverTex  = MakeBevelButtonTex(1.16f, 1.32f, 0.85f);
                _btnActiveTex = MakeBevelButtonTex(0.84f, 0.72f, 1.05f);
            }
            if (_vignetteTex == null)
            {
                _vignetteTex = MakeVignetteTex(64, 36);
            }

            if (_labelStyle == null)
            {
                _labelStyle = new GUIStyle(GUI.skin.label)
                {
                    wordWrap = true,
                    richText = false,
                    fontSize = 15,
                    alignment = TextAnchor.UpperLeft
                };
                _labelStyle.normal.textColor = ColText;
            }

            if (_boldStyle == null)
            {
                _boldStyle = new GUIStyle(_labelStyle)
                {
                    fontStyle = FontStyle.Bold,
                    fontSize = 16
                };
            }

            if (_btnStyle == null)
            {
                _btnStyle = new GUIStyle(GUI.skin.button)
                {
                    wordWrap = true,
                    fontStyle = FontStyle.Bold,
                    fontSize = 15,
                    alignment = TextAnchor.MiddleCenter,
                    border = new RectOffset(3, 3, 3, 3),
                    padding = new RectOffset(10, 10, 4, 4)
                };
                _btnStyle.normal.background = _btnNormalTex;
                _btnStyle.hover.background = _btnHoverTex;
                _btnStyle.active.background = _btnActiveTex;
                _btnStyle.focused.background = _btnHoverTex;
            }
        }

        private static Texture2D MakeBevelButtonTex(float bodyV, float topV, float botV)
        {
            const int s = 12;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color outer = new Color(0.10f, 0.08f, 0.12f, 1f);
            Color body = new Color(Mathf.Clamp01(bodyV), Mathf.Clamp01(bodyV), Mathf.Clamp01(bodyV), 1f);
            Color hi = new Color(Mathf.Clamp01(topV), Mathf.Clamp01(topV), Mathf.Clamp01(topV), 1f);
            Color lo = new Color(Mathf.Clamp01(botV), Mathf.Clamp01(botV), Mathf.Clamp01(botV), 1f);

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    if (x == 0 || y == 0 || x == s - 1 || y == s - 1)
                        tex.SetPixel(x, y, outer);
                    else if (y == s - 2 || x == 1)
                        tex.SetPixel(x, y, hi);
                    else if (y == 1 || x == s - 2)
                        tex.SetPixel(x, y, lo);
                    else
                        tex.SetPixel(x, y, body);
                }
            }
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        private static Texture2D MakeVignetteTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)(w - 1)) * 2f - 1f;
                    // Radial vignette + stronger top/bottom tilt-shift diorama framing (matching image_798327 & 798344!)
                    float r = Mathf.Sqrt(nx * nx * 0.72f + ny * ny * 1.15f);
                    float alpha = Mathf.Clamp01((r - 0.62f) / 0.65f);
                    alpha = alpha * alpha * 0.62f;
                    tex.SetPixel(x, y, new Color(0.06f, 0.05f, 0.04f, alpha));
                }
            }
            tex.Apply();
            tex.hideFlags = HideFlags.HideAndDontSave;
            return tex;
        }

        /// <summary>
        /// Draws a lightweight Octopath-style cinematic diorama vignette behind the HUD (zero Post-Processing package risk).
        /// </summary>
        public static void DrawDioramaVignette()
        {
            EnsureInit();
            if (_vignetteTex != null)
            {
                Color prev = GUI.color;
                GUI.color = Color.white;
                GUI.DrawTexture(new Rect(0f, 0f, RefWidth, RefHeight), _vignetteTex, ScaleMode.StretchToFill, true);
                GUI.color = prev;
            }
        }

        public static void DrawSpriteIcon(Rect r, Sprite sprite, Color? tint = null)
        {
            if (sprite == null || sprite.texture == null) return;
            Color prev = GUI.color;
            GUI.color = tint ?? Color.white;
            GUI.DrawTexture(r, sprite.texture, ScaleMode.ScaleToFit, true);
            GUI.color = prev;
        }

        public static void DrawEmoticonBadge(Rect r, EmotionType emotion)
        {
            var lib = GameManager.Instance != null ? GameManager.Instance.emoticonLibrary : null;
            Sprite spr = lib != null ? lib.GetSprite(emotion) : null;
            if (spr == null) return;
            DrawSpriteIcon(r, spr);
        }

        public static void DrawSolidRect(Rect r, Color col)
        {
            EnsureInit();
            Color prev = GUI.color;
            GUI.color = col;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }

        /// <summary>
        /// Draws an Octopath/Atelier-style framed pixel RPG window with outer ink, bronze bevel trim & corner rivets.
        /// </summary>
        public static void DrawRpgWindow(Rect r, Color bg, Color trimCol, bool drawRivets = true)
        {
            // Subtle drop shadow
            DrawSolidRect(new Rect(r.x + 4f, r.y + 5f, r.width, r.height), new Color(0f, 0f, 0f, 0.42f));
            // Outer dark ink frame
            DrawSolidRect(r, ColOuterInk);
            // Warm bronze/gold trim
            DrawSolidRect(new Rect(r.x + 2f, r.y + 2f, r.width - 4f, r.height - 4f), trimCol);
            // Inner dark hairline
            DrawSolidRect(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), ColOuterInk);
            // Interior fill
            DrawSolidRect(new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f), bg);

            if (drawRivets && r.width >= 64f && r.height >= 48f)
            {
                const float rv = 4f;
                DrawSolidRect(new Rect(r.x + 8f, r.y + 8f, rv, rv), trimCol);
                DrawSolidRect(new Rect(r.xMax - 12f, r.y + 8f, rv, rv), trimCol);
                DrawSolidRect(new Rect(r.x + 8f, r.yMax - 12f, rv, rv), trimCol);
                DrawSolidRect(new Rect(r.xMax - 12f, r.yMax - 12f, rv, rv), trimCol);
            }
        }

        public static void DrawPanel(Rect r, Color bg, Color border, float borderSize = 2f)
        {
            DrawSolidRect(r, border);
            Rect inner = new Rect(r.x + borderSize, r.y + borderSize, r.width - borderSize * 2f, r.height - borderSize * 2f);
            DrawSolidRect(inner, bg);
        }

        public static void DrawPill(Rect r, string text, Color bgCol, Color textCol, Color borderCol, int fontSize = 14)
        {
            DrawPanel(r, bgCol, borderCol, 1f);
            DrawText(r, text, fontSize, textCol, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        public static void DrawDivider(float x, float y, float width, Color col)
        {
            DrawSolidRect(new Rect(x, y, width, 2f), col);
        }

        public static void DrawText(Rect r, string text, int fontSize, Color col, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.UpperLeft)
        {
            EnsureInit();
            GUIStyle st = style == FontStyle.Bold ? _boldStyle : _labelStyle;
            int prevSize = st.fontSize;
            FontStyle prevFontStyle = st.fontStyle;
            TextAnchor prevAlign = st.alignment;
            Color prevCol = GUI.contentColor;

            st.fontSize = fontSize;
            st.fontStyle = style;
            st.alignment = align;
            GUI.contentColor = col;
            GUI.Label(r, text ?? string.Empty, st);

            st.fontSize = prevSize;
            st.fontStyle = prevFontStyle;
            st.alignment = prevAlign;
            GUI.contentColor = prevCol;
        }

        public static void DrawShadowedText(Rect r, string text, int fontSize, Color col, FontStyle style = FontStyle.Bold, TextAnchor align = TextAnchor.UpperLeft)
        {
            DrawText(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, fontSize, new Color(0f, 0f, 0f, 0.72f), style, align);
            DrawText(r, text, fontSize, col, style, align);
        }

        public static void DrawBar(Rect r, float ratio, Color fillCol, Color bgCol, string overlayLabel = null, int fontSize = 12)
        {
            DrawPanel(r, bgCol, ColOuterInk, 1f);
            float clamped = Mathf.Clamp01(ratio);
            if (clamped > 0.001f)
            {
                Rect fill = new Rect(r.x + 1f, r.y + 1f, (r.width - 2f) * clamped, r.height - 2f);
                DrawSolidRect(fill, fillCol);
                // Top pixel gloss stripe
                DrawSolidRect(new Rect(fill.x, fill.y, fill.width, Mathf.Min(3f, fill.height * 0.35f)), new Color(1f, 1f, 1f, 0.22f));
            }
            if (!string.IsNullOrEmpty(overlayLabel))
            {
                DrawShadowedText(r, overlayLabel, fontSize, ColText, FontStyle.Bold, TextAnchor.MiddleCenter);
            }
        }

        public static bool DrawButton(Rect r, string label, Color bgCol, Color textCol, bool interactable = true, int fontSize = 15, TextAnchor align = TextAnchor.MiddleCenter)
        {
            EnsureInit();
            bool prevEnabled = GUI.enabled;
            Color prevBg = GUI.backgroundColor;
            Color prevContent = GUI.contentColor;
            int prevSize = _btnStyle.fontSize;
            TextAnchor prevAlign = _btnStyle.alignment;

            GUI.enabled = prevEnabled && interactable;
            GUI.backgroundColor = interactable ? bgCol : new Color(0.20f, 0.17f, 0.23f, 0.75f);
            GUI.contentColor = interactable ? textCol : new Color(0.58f, 0.55f, 0.62f, 0.85f);
            _btnStyle.fontSize = fontSize;
            _btnStyle.alignment = align;

            bool clicked = GUI.Button(r, label ?? string.Empty, _btnStyle);

            _btnStyle.fontSize = prevSize;
            _btnStyle.alignment = prevAlign;
            GUI.backgroundColor = prevBg;
            GUI.contentColor = prevContent;
            GUI.enabled = prevEnabled;
            return clicked;
        }

        public static void DrawPortrait(Rect r, Sprite sprite, Color? trimOverride = null)
        {
            DrawRpgWindow(r, ColElevated, trimOverride ?? ColBronzeTrim, false);
            if (sprite != null && sprite.texture != null)
            {
                Rect inner = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - 12f);
                GUI.DrawTexture(inner, sprite.texture, ScaleMode.ScaleToFit, true);
            }
        }

        private static Color Hex(string hex, float alpha)
        {
            ColorUtility.TryParseHtmlString(hex, out Color c);
            c.a = alpha;
            return c;
        }
    }
}
