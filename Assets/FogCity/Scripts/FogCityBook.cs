using UnityEngine;

namespace FogCity
{
    /// <summary>Paper atlas that hides the scene swap between connected districts.</summary>
    internal sealed class FogCityBook
    {
        private const float PageWidth = 334f;
        private const float PageHeight = 436f;
        private static readonly Rect LeftPage = new(.001f, 0f, .498f, 1f);
        private static readonly Rect RightPage = new(.501f, 0f, .498f, 1f);
        private static readonly Rect WholeImage = new(0f, 0f, 1f, 1f);
        private static readonly Color Backdrop = new(.058f, .081f, .098f);
        private static readonly Color Binding = new(.13f, .19f, .23f);
        private static readonly Color Pasteboard = new(.32f, .39f, .41f);
        private static readonly Color PaperCore = new(.72f, .73f, .67f);
        private static readonly Color CutEdge = new(.92f, .91f, .84f);
        private static readonly Color PaperLight = new(.95f, .96f, .94f);

        private readonly Texture2D cover = Resources.Load<Texture2D>("FogCity/BookCover");
        private readonly Texture2D streets = Resources.Load<Texture2D>("FogCity/BookStreets");
        private readonly Texture2D chapel = Resources.Load<Texture2D>("FogCity/BookChapel");

        internal void Draw(Rect fullScreen, float progress, bool reducedMotion, bool chapelTarget)
        {
            if (Event.current.type != EventType.Repaint)
                return;

            Matrix4x4 originalMatrix = GUI.matrix;
            Color originalColor = GUI.color;
            Texture2D spread = chapelTarget ? chapel : streets;
            float p = Mathf.Clamp01(progress);

            if (reducedMotion)
            {
                float visibility = Ease(p, 0f, .20f) * (1f - Ease(p, .83f, 1f));
                Fill(fullScreen, Backdrop, visibility);
                DrawBook(fullScreen, originalMatrix, spread, 1f, 0f, visibility);
            }
            else
            {
                if (p < .80f)
                {
                    float open = Ease(p, .055f, .40f);
                    float zoom = Ease(p, .40f, .745f);
                    Fill(fullScreen, Backdrop, Ease(p, 0f, .12f));
                    DrawBook(fullScreen, originalMatrix, spread, open, zoom, Ease(p, 0f, .11f));
                }

                // A continuous paper-white bloom covers the actual map swap and then lifts.
                Fill(fullScreen, PaperLight, Ease(p, .64f, .745f) * (1f - Ease(p, .81f, 1f)));
            }

            GUI.matrix = originalMatrix;
            GUI.color = originalColor;
        }

        private void DrawBook(Rect fullScreen, Matrix4x4 root, Texture2D spread, float open,
            float zoom, float opacity)
        {
            float viewScale = Mathf.Min(fullScreen.width / 1050f, fullScreen.height / 578f);
            float cameraScale = viewScale * Mathf.Lerp(1f, 6.35f, zoom);
            Vector2 center = fullScreen.center;
            float tilt = Mathf.Lerp(-8f, -1.3f, open) * (1f - zoom);
            Vector3 screenCenter = new(center.x, center.y - 10f * viewScale, 0f);
            Matrix4x4 camera = root * Matrix4x4.TRS(screenCenter, Quaternion.Euler(0f, 0f, tilt),
                new Vector3(cameraScale, cameraScale, 1f));
            float spine = -PageWidth * (.5f * (1f - open) + .55f * zoom);
            Matrix4x4 book = camera * Matrix4x4.Translate(new Vector3(spine, -PageHeight * .49f - 5f * zoom, 0f));

            GUI.matrix = book;
            float hinge = Mathf.Cos(open * Mathf.PI);
            float lift = Mathf.Sin(open * Mathf.PI) * 43f;
            float leftWidth = Mathf.Max(0f, -hinge) * PageWidth;
            DrawShadow(leftWidth, opacity);

            // Both book blocks have cut edges; the hinge sits between the leaves.
            DrawBlock(book, 0f, PageWidth, 2f, 8f, opacity);
            DrawLeaf(book, spread, RightPage, 0f, 1f, PageWidth, 7f, Color.white, opacity);
            DrawGutter(book, false, opacity);

            if (leftWidth > 1f)
            {
                DrawBlock(book, -leftWidth, leftWidth, -lift, lift - 6f, opacity);
                Color inkLight = Color.Lerp(new Color(.61f, .68f, .69f), Color.white, -hinge);
                DrawLeaf(book, spread, LeftPage, -leftWidth, -lift, leftWidth, lift - 6f, inkLight, opacity);
                DrawGutter(book, true, opacity * Mathf.Clamp01(leftWidth / 20f));
            }
            else if (hinge > .003f)
            {
                float coverWidth = hinge * (PageWidth + 7f);
                DrawBlock(book, -1f, coverWidth + 1f, -5f, -lift + 8f, opacity);
                Color coverLight = Color.Lerp(new Color(.48f, .56f, .60f), Color.white, hinge);
                DrawLeaf(book, cover, WholeImage, -1f, -5f, coverWidth + 1f, -lift + 7f, coverLight, opacity);
            }

            GUI.matrix = root;
        }

        private static void DrawShadow(float leftWidth, float opacity)
        {
            for (int i = 4; i >= 1; i--)
            {
                float blur = 7f * i;
                Fill(new Rect(-leftWidth - blur * .6f + 12f, 14f - blur * .6f,
                    leftWidth + PageWidth + blur * 1.3f, PageHeight + blur * 1.3f),
                    Color.black, opacity * .14f);
            }
        }

        private static void DrawBlock(Matrix4x4 book, float left, float width, float top, float shear,
            float opacity)
        {
            GUI.matrix = book * Panel(left, top, width, shear);
            Fill(new Rect(-6f, -6f, PageWidth + 12f, PageHeight + 17f), Binding, opacity);
            Fill(new Rect(-2f, 0f, PageWidth + 4f, PageHeight + 7f), Pasteboard, opacity);
            Fill(new Rect(0f, 8f, PageWidth, PageHeight - 1f), PaperCore, opacity);
            Fill(new Rect(0f, PageHeight + 1f, PageWidth, 1f), CutEdge, opacity);
            Fill(new Rect(0f, PageHeight + 4f, PageWidth, 1f), CutEdge, opacity * .62f);
        }

        private static void DrawLeaf(Matrix4x4 book, Texture2D art, Rect uv, float left, float top,
            float width, float shear, Color light, float opacity)
        {
            GUI.matrix = book * Panel(left, top, width, shear);
            Rect bounds = new(0f, 0f, PageWidth, PageHeight);

            if (art != null)
            {
                GUI.color = new Color(light.r, light.g, light.b, opacity);
                GUI.DrawTextureWithTexCoords(bounds, art, uv, true);
            }
            else
            {
                Fill(bounds, PaperCore * light, opacity);
            }

            Fill(new Rect(0f, 0f, PageWidth, 1.3f), CutEdge, opacity * .60f);
        }

        private static void DrawGutter(Matrix4x4 book, bool left, float opacity)
        {
            GUI.matrix = book;
            for (int i = 0; i < 6; i++)
            {
                float offset = left ? -2f * i - 2f : 2f * i;
                Fill(new Rect(offset, 1f, 2f, PageHeight), Binding, opacity * (.38f - .052f * i));
            }
            Fill(new Rect(-.55f, 1f, 1.1f, PageHeight + 4f), Binding, opacity * .92f);
        }

        private static Matrix4x4 Panel(float x, float y, float width, float shear)
        {
            Matrix4x4 panel = Matrix4x4.identity;
            panel.m00 = width / PageWidth;
            panel.m10 = shear / PageWidth;
            panel.m03 = x;
            panel.m13 = y;
            return panel;
        }

        private static void Fill(Rect area, Color color, float opacity)
        {
            if (opacity <= 0f)
                return;

            GUI.color = new Color(color.r, color.g, color.b, opacity);
            GUI.DrawTexture(area, Texture2D.whiteTexture);
        }

        private static float Ease(float value, float start, float end)
        {
            float t = Mathf.InverseLerp(start, end, value);
            return t * t * (3f - 2f * t);
        }
    }
}
