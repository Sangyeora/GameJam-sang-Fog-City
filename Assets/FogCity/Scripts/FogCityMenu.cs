using UnityEngine;

namespace FogCity
{
    internal sealed class FogCityMenu : MonoBehaviour
    {
        private static readonly Color Ink = new(.10f, .13f, .14f);
        private static readonly Color Paper = new(.94f, .90f, .81f);
        private static readonly Color Muted = new(.74f, .77f, .74f);
        private static readonly Color Copper = new(.68f, .39f, .25f);
        private static readonly Color Panel = new(.13f, .18f, .18f, .98f);

        private FogCityGame game;
        private FogCityBook book;
        private Texture2D logo;
        private Font font;
        private GUIStyle title;
        private GUIStyle caption;
        private GUIStyle paragraph;
        private GUIStyle button;
        private float left;
        private float right;
        private float top;
        private float bottom;
        private Vector2 dialogueScroll;

        internal void Bind(FogCityGame owner)
        {
            game = owner;
            book = new FogCityBook();
            logo = Resources.Load<Texture2D>("FogCity/Logo");
            font = Resources.Load<Font>("FogCity/CitySans");
            if (font == null)
                font = Font.CreateDynamicFontFromOSFont(new[] { "PingFang SC", "Microsoft YaHei", "Noto Sans CJK SC", "Arial" }, 22);
        }

        private void OnGUI()
        {
            if (game == null)
                return;
            InitStyles();
            if (game.CurrentView != View.Dialogue)
                dialogueScroll = Vector2.zero;

            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 720f));
            float horizontal = (Screen.width / scale - 1280f) * .5f;
            float vertical = (Screen.height / scale - 720f) * .5f;
            left = -horizontal;
            right = 1280f + horizontal;
            top = -vertical;
            bottom = 720f + vertical;

            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(horizontal * scale, vertical * scale), Quaternion.identity,
                                       new Vector3(scale, scale, 1f));

            switch (game.CurrentView)
            {
                case View.Logo:
                    DrawLogo();
                    break;
                case View.Title:
                    DrawTitle();
                    break;
                case View.SelectRun:
                    DrawSelectRun();
                    break;
                case View.PageTurn:
                    if (!game.InGame)
                        Fill(ScreenArea, Color.black);
                    book.Draw(ScreenArea, game.TurnProgress, game.ReduceMotion, game.TurnTargetsChapel);
                    break;
                case View.Walking:
                    DrawHud();
                    break;
                case View.Dialogue:
                    DrawDialogue();
                    break;
                case View.Paused:
                    DrawPause();
                    break;
                case View.Settings:
                    DrawSettings();
                    break;
                case View.ConfirmNewRun:
                    DrawConfirmNewRun();
                    break;
            }
            GUI.matrix = previous;
        }

        private Rect ScreenArea => new(left, top, right - left, bottom - top);

        private void DrawLogo()
        {
            Fill(ScreenArea, Color.black);
            float up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .82f, game.LogoElapsed));
            float down = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.44f, 2.17f, game.LogoElapsed));
            Color previous = GUI.color;
            GUI.color = new Color(255f / 244f, 255f / 236f, 255f / 216f, up * down);
            if (logo != null)
                GUI.DrawTexture(new Rect(410f, 218f, 460f, 284f), logo, ScaleMode.ScaleToFit, true);
            else
                Label(new Rect(603f, 320f, 100f, 70f), "雾城", title, Color.white);
            GUI.color = previous;
        }

        private void DrawTitle()
        {
            Fill(ScreenArea, Color.black);
            if (Action(Row(240f), "进入游戏", true))
                game.EnterGame();
            if (Action(Row(302f), "退出", false))
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            }
            Rect locked = Row(364f);
            Fill(locked, new Color(.09f, .10f, .11f));
            Label(locked, "剧情回顾", button, new Color(.42f, .44f, .45f));
            if (Action(Row(426f), "设置", false))
                game.Settings();
        }

        private void DrawSelectRun()
        {
            Fill(ScreenArea, Color.black);
            if (Action(Row(270f), "继续探索", true))
                game.ContinueRun();
            if (Action(Row(332f), "开始新旅程", false))
                game.BeginNewRun();
            if (Action(Row(394f), "返回", false))
                game.Back();
        }

        private void DrawHud()
        {
            Fill(new Rect(left + 26f, top + 25f, 226f, 53f), Panel);
            Fill(new Rect(left + 26f, top + 25f, 4f, 53f), Copper);
            Label(new Rect(left + 44f, top + 29f, 194f, 43f), game.Place, paragraph, Paper);
            Label(new Rect(left + 30f, bottom - 61f, 465f, 32f), "WASD 移动   ·   空格 跳跃   ·   Esc 暂停", caption, Paper);
            if (game.SaveNotice > 0f)
                Label(new Rect(right - 141f, top + 29f, 116f, 31f), "已保存", caption, Paper);

            if (game.Nearby == null)
                return;

            Rect prompt = new(447f, bottom - 116f, 386f, 55f);
            Fill(prompt, Panel);
            Fill(new Rect(prompt.x + 12f, prompt.y + 10f, 38f, 35f), Copper);
            Label(new Rect(prompt.x + 24f, prompt.y + 9f, 40f, 35f), "E", paragraph, Paper);
            Label(new Rect(prompt.x + 68f, prompt.y + 4f, 307f, 47f), game.Nearby.Prompt, paragraph, Paper);
        }

        private void DrawDialogue()
        {
            Shade(.30f);
            Box(new Rect(288f, 444f, 704f, 215f));
            Label(new Rect(325f, 467f, 630f, 34f), game.Nearby.Prompt, title, Paper);
            DrawDialogueText(new Rect(325f, 511f, 630f, 77f));
            if (Action(new Rect(769f, 591f, 185f, 45f), "收起　E / Esc", true))
                game.Back();
        }

        private void DrawDialogueText(Rect area)
        {
            string message = game.Nearby.Message;
            var content = new GUIContent(message);
            if (paragraph.CalcHeight(content, area.width) <= area.height)
            {
                Label(area, message, paragraph, Paper);
                return;
            }

            float width = area.width - 22f;
            var textRect = new Rect(0f, 0f, width, paragraph.CalcHeight(content, width));
            dialogueScroll = GUI.BeginScrollView(area, dialogueScroll, textRect);
            Label(textRect, message, paragraph, Paper);
            GUI.EndScrollView();
        }

        private void DrawPause()
        {
            Shade(.45f);
            Rect panel = new(436f, 162f, 408f, 396f);
            Box(panel);
            Label(new Rect(475f, 190f, 330f, 61f), "已暂停", title, Paper);
            if (Action(new Rect(475f, 270f, 330f, 52f), "继续探索", true))
                game.Back();
            if (Action(new Rect(475f, 331f, 330f, 52f), "设置", false))
                game.Settings();
            string save = game.SaveNotice > 0f ? "已保存" : "保存进度";
            if (Action(new Rect(475f, 392f, 330f, 52f), save, false))
                game.SaveNow();
            if (Action(new Rect(475f, 453f, 330f, 52f), "返回标题", false))
                game.ReturnToTitle();
        }

        private void DrawSettings()
        {
            if (game.InGame)
                Shade(.46f);
            else
                Fill(ScreenArea, Color.black);
            Box(new Rect(341f, 117f, 598f, 486f));
            Label(new Rect(381f, 151f, 520f, 51f), "设置", title, Paper);
            Label(new Rect(381f, 234f, 146f, 42f), "总音量", paragraph, Paper);
            float volume = GUI.HorizontalSlider(new Rect(545f, 250f, 250f, 26f), game.Volume, 0f, 1f);
            if (!Mathf.Approximately(volume, game.Volume))
                game.SetVolume(volume);
            Label(new Rect(815f, 235f, 82f, 37f), Mathf.RoundToInt(volume * 100f) + "%", caption, Muted);

            Label(new Rect(381f, 294f, 146f, 42f), "画质", paragraph, Paper);
            if (Action(new Rect(545f, 290f, 159f, 45f), "轻量", game.Quality == 0))
                game.SetQuality(0);
            if (Action(new Rect(721f, 290f, 159f, 45f), "纸艺", game.Quality == 1))
                game.SetQuality(1);

            Label(new Rect(381f, 352f, 146f, 42f), "减少动态效果", paragraph, Paper);
            if (Action(new Rect(545f, 348f, 335f, 45f), game.ReduceMotion ? "已开启" : "已关闭", game.ReduceMotion))
                game.SetReducedMotion();

            string detail = game.ReduceMotion
                ? "定格纸片与雾，世界书用柔和淡入。"
                : game.Quality == 1 ? "柔和阴影、细雾与抗锯齿。" : "轻雾与简化细节。";
            Label(new Rect(381f, 404f, 499f, 31f), detail, caption, Muted);
            Fill(new Rect(381f, 447f, 499f, 1f), Copper);
            Label(new Rect(381f, 458f, 499f, 54f), "WASD 移动 · 空格 跳跃 · E 交互\nEsc 暂停 · 帕特里克的眼睛跟随鼠标", caption, Muted);
            if (Action(new Rect(381f, 524f, 208f, 44f), "返回　Esc", true))
                game.Back();
        }

        private void DrawConfirmNewRun()
        {
            Fill(ScreenArea, Color.black);
            Box(new Rect(368f, 226f, 544f, 268f));
            Label(new Rect(406f, 260f, 468f, 52f), "开始新旅程", title, Paper);
            Label(new Rect(406f, 322f, 468f, 60f), "这会覆盖当前的测试存档。", paragraph, Paper);
            if (Action(new Rect(406f, 408f, 208f, 47f), "返回", false))
                game.Back();
            if (Action(new Rect(660f, 408f, 214f, 47f), "开始新旅程", true))
                game.ConfirmNewRun();
        }

        private static Rect Row(float y) => new(472f, y, 336f, 48f);

        private void Shade(float alpha) =>
            Fill(new Rect(left, top, right - left, bottom - top), new Color(.06f, .08f, .09f, alpha));

        private static void Box(Rect area)
        {
            Fill(new Rect(area.x + 5f, area.y + 8f, area.width, area.height), new Color(.04f, .06f, .06f, .61f));
            Fill(area, Panel);
            Fill(new Rect(area.x, area.y, area.width, 4f), Copper);
        }

        private bool Action(Rect area, string label, bool primary)
        {
            bool hovered = area.Contains(Event.current.mousePosition);
            Color color = primary ? (hovered ? new Color(1f, .95f, .85f) : Paper)
                                  : (hovered ? new Color(.30f, .38f, .36f) : new Color(.21f, .28f, .27f));
            Fill(area, color);
            Fill(new Rect(area.x, area.y + area.height - 2f, area.width, 2f), primary ? Copper : Ink);
            SetTextColor(button, primary ? Ink : Paper);
            return GUI.Button(area, label, button);
        }

        private static void Fill(Rect area, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static void Label(Rect area, string text, GUIStyle style, Color color)
        {
            SetTextColor(style, color);
            GUI.Label(area, text, style);
        }

        private static void SetTextColor(GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            style.hover.textColor = color;
            style.active.textColor = color;
            style.focused.textColor = color;
        }

        private void InitStyles()
        {
            if (title != null)
                return;
            title = Style(34, false);
            caption = Style(18, true);
            paragraph = Style(23, true);
            button = Style(22, false);
            button.alignment = TextAnchor.MiddleCenter;
        }

        private GUIStyle Style(int size, bool wrap) => new()
        {
            font = font,
            fontSize = size,
            alignment = TextAnchor.MiddleLeft,
            wordWrap = wrap,
            clipping = TextClipping.Clip
        };
    }
}
