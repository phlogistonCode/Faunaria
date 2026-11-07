// Фаунария — главный UI-контроллер. Плавающий скруглённый бар навигации с подсветкой активной вкладки,
// звёздный фон, тост оффлайн-жатвы и сводка сессии в стеклянной панели. Хоткеи 1-5 и Esc.
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faunaria.UI
{
    public class GameUI : MonoBehaviour
    {
        GameController _gc;
        readonly List<ScreenBase> _screens = new List<ScreenBase>();
        int _currentScreen;
        bool _showSummary;
        bool _offlineClaimed;

        /// <summary>Индекс скрытого экрана разработчика в _screens (5-й, после 4 вкладок).</summary>
        const int DebugIndex = 4;

        int _claimedDrops;
        float _claimedTime;

        void Start()
        {
            _gc = GameController.Instance;
            _screens.Add(new TapScreen());
            _screens.Add(new MergeScreen());
            _screens.Add(new CollectionScreen());
            _screens.Add(new TreeScreen());
            _screens.Add(new DebugScreen());

            if (!_offlineClaimed)
            {
                int gained = _gc.ClaimOfflineHarvest();
                if (gained > 0)
                {
                    Debug.Log("Фаунария: оффлайн-жатва +" + gained + " капель");
                    _claimedDrops = gained;
                    _claimedTime = Time.realtimeSinceStartup;
                }
                _offlineClaimed = true;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame) _showSummary = !_showSummary;

            if (_showSummary || _gc == null) return;
            var tap = _gc.Progress.Tap;
            if (kb.digit1Key.wasPressedThisFrame && tap.UnlockedElements.Count > 0) _gc.Tap(tap.UnlockedElements[0]);
            if (kb.digit2Key.wasPressedThisFrame && tap.UnlockedElements.Count > 1) _gc.Tap(tap.UnlockedElements[1]);
            if (kb.digit3Key.wasPressedThisFrame && tap.UnlockedElements.Count > 2) _gc.Tap(tap.UnlockedElements[2]);
            if (kb.digit4Key.wasPressedThisFrame && tap.UnlockedElements.Count > 3) _gc.Tap(tap.UnlockedElements[3]);
            if (kb.digit5Key.wasPressedThisFrame && tap.UnlockedElements.Count > 4) _gc.Tap(tap.UnlockedElements[4]);

            // R — Перерождение; F9 — скрытый Debug-экран (не добавляет 5-ю вкладку в обычном режиме).
            if (kb.rKey.wasPressedThisFrame) _currentScreen = 3;
            if (kb.f9Key.wasPressedThisFrame) _currentScreen = _currentScreen == DebugIndex ? 0 : DebugIndex;
            if (_currentScreen >= _screens.Count) _currentScreen = 0;
        }

        void OnGUI()
        {
            if (_gc == null || _screens.Count == 0) return;

            UIStyles.ApplySkin();
            // Modal content must not pass clicks through to the game or tabs.
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !_showSummary;
            _screens[_currentScreen].Draw(_gc);
            _screens[_currentScreen].DrawOverlay(_gc);
            DrawNav();
            DrawOfflineToast();
            GUI.enabled = wasEnabled;

            if (_showSummary) DrawSummary();
        }

        // ===== Плавающая нижняя навигация =====

        void DrawNav()
        {
            int visible = _currentScreen == DebugIndex ? _screens.Count : Mathf.Min(DebugIndex, _screens.Count);
            bool phone = Layout.IsPhone;
            float height = Layout.NavHeight;
            float navWidth = Mathf.Min(Layout.ColumnWidth, phone ? Layout.SafeRect.width - 24f : 560f);
            float x = Layout.SafeRect.x + Mathf.Round((Layout.SafeRect.width - navWidth) * 0.5f);
            float y = Layout.SafeRect.yMax - height - Layout.NavBottomGap;
            var bar = new Rect(x, y, navWidth, height);
            var t = UITheme.Root;
            bool repaint = Event.current != null && Event.current.type == EventType.Repaint;

            if (repaint)
            {
                UIGfx.Glass(bar, new Color(t.Card.r, t.Card.g, t.Card.b, 0.98f), height * 0.5f, t.Stroke, t.Back);
            }

            float inner = 7f;
            float tabWidth = (bar.width - inner * 2f) / visible;
            for (int i = 0; i < visible; i++)
            {
                var tabRect = new Rect(bar.x + inner + i * tabWidth, bar.y + inner, tabWidth - (phone ? 2f : 4f), bar.height - inner * 2f);
                bool active = i == _currentScreen;
                bool hover = !active && tabRect.Contains(Event.current != null ? Event.current.mousePosition : Vector2.zero);

                if (repaint)
                {
                    if (active)
                    {
                        UIGfx.Panel(tabRect, new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.15f), tabRect.height * 0.5f, new Color(t.Neon.r, t.Neon.g, t.Neon.b, 0.42f), 1f);
                        UIGfx.TopGlow(new Rect(tabRect.x + 2f, tabRect.y + 1f, tabRect.width - 4f, tabRect.height * 0.5f), new Color(1f, 1f, 1f, 0.07f), tabRect.height * 0.5f, tabRect.height * 0.5f);
                    }
                    else if (hover)
                    {
                        UIGfx.Panel(tabRect, new Color(1f, 1f, 1f, 0.035f), tabRect.height * 0.5f);
                    }

                    Color tint = active ? t.Text : t.TextMute;
                    string label = _screens[i].Title;
                    var labelStyle = UIStyles.NavLabel;
                    float glyph = 14f;

                    if (phone)
                    {
                        // На телефоне: иконка сверху, подпись снизу — компактно и «кнопочно».
                        UIGfx.Glyph(new Rect(tabRect.center.x - glyph * 0.5f, tabRect.y + 10f, glyph, glyph), active ? t.Neon : tint, _screens[i].IconKind);
                        UIGfx.Label(new Rect(tabRect.x, tabRect.yMax - 22f, tabRect.width, 20f), label, labelStyle, tint, TextAnchor.MiddleCenter);
                    }
                    else
                    {
                        float glyphX = tabRect.x + 14f;
                        UIGfx.Glyph(new Rect(glyphX, tabRect.center.y - glyph * 0.5f, glyph, glyph), active ? t.Neon : tint, _screens[i].IconKind);
                        UIGfx.Label(new Rect(glyphX + 24f, tabRect.y, Mathf.Max(0f, tabRect.width - 44f), tabRect.height), label, labelStyle, tint, TextAnchor.MiddleLeft);
                    }
                }

                if (GUI.Button(tabRect, GUIContent.none, GUIStyle.none))
                {
                    if (_currentScreen != i) _screens[i].ResetScrollPublic();
                    _currentScreen = i;
                }
            }
        }

        // ===== Тост оффлайн-жатвы =====

        void DrawOfflineToast()
        {
            if (_claimedDrops <= 0) return;
            float elapsed = Time.realtimeSinceStartup - _claimedTime;
            if (elapsed > 6f) { _claimedDrops = 0; return; }
            if (Event.current == null || Event.current.type != EventType.Repaint) return;

            var t = UITheme.Root;
            float a = Mathf.Clamp01(Mathf.Min(elapsed / 0.35f, (6f - elapsed) / 0.6f));
            float w = Mathf.Min(400f, Mathf.Max(0f, Layout.SafeRect.width - 40f));
            var rect = new Rect(Layout.SafeRect.x + (Layout.SafeRect.width - w) * 0.5f, Layout.TopGap + Layout.TopBarHeight + 12f, w, 56f);
            GUI.color = new Color(1f, 1f, 1f, a);
            UIGfx.Glass(rect, new Color(t.Card.r, t.Card.g, t.Card.b, 0.98f), rect.height * 0.5f, new Color(t.Success.r, t.Success.g, t.Success.b, 0.45f), t.Back);
            UIGfx.HasDropGlyph(new Rect(rect.x + 18f, rect.center.y - 9f, 18f, 18f), t.Success);
            UIGfx.Label(new Rect(rect.x + 46f, rect.y, rect.width - 60f, rect.height),
                "Пока вас не было: <b>+" + _claimedDrops + "</b> капель", UIStyles.MiniBold, t.Text, TextAnchor.MiddleLeft);
            GUI.color = Color.white;
        }

        // ===== Сводка сессии =====

        void DrawSummary()
        {
            var s = _gc.GetSessionSummary();
            float w = Mathf.Min(400f, Mathf.Max(0f, Layout.SafeRect.width - 40f));
            float h = 336f;
            var rect = new Rect(Layout.SafeRect.x + (Layout.SafeRect.width - w) * 0.5f, Layout.SafeRect.y + (Layout.SafeRect.height - h) * 0.5f, w, h);
            var t = UITheme.Root;

            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                GUI.color = new Color(0.105f, 0.135f, 0.205f, 0.30f);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                UIGfx.Glass(rect, t.Card, Tokens.RadiusCard, t.StrokeStrong, t.Back, true);
                UIGfx.Label(new Rect(rect.x + 26f, rect.y + 22f, rect.width - 52f, 22f), SpacedText("Сводка сессии"), UIStyles.Section, t.Neon);
            }

            float rowY = rect.y + 68f;
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Чаммики", s.Chammiks.ToString());
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Мержи", s.Merges.ToString());
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Капли", s.Drops.ToString());

            var closeRect = new Rect(rect.x + 24f, rect.yMax - 80f, rect.width - 48f, 52f);
            if (UIStyles.PrimaryButton(closeRect, "Продолжить", UITheme.Root)) _showSummary = false;
        }

        static string SpacedText(string text)
        {
            var sb = new System.Text.StringBuilder(text.Length * 2);
            bool first = true;
            foreach (char c in text.ToUpperInvariant())
            {
                if (!first) sb.Append('\u2009');
                sb.Append(c);
                first = false;
            }
            return sb.ToString();
        }

        void DrawStatRow(float x, ref float y, float width, string label, string value)
        {
            var t = UITheme.Root;
            var rect = new Rect(x, y, width, 48f);
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                UIGfx.Panel(rect, t.Sunken, Tokens.RadiusChip + 4f, t.Stroke, 1f);
                UIGfx.Label(new Rect(rect.x + 16f, rect.y, rect.width * 0.6f, rect.height), label, UIStyles.MiniLabel, t.TextDim, TextAnchor.MiddleLeft);
                UIGfx.Label(new Rect(rect.x, rect.y, rect.width - 16f, rect.height), value, UIStyles.MiniBold, t.Text, TextAnchor.MiddleRight);
            }
            y += 54f;
        }
    }
}
