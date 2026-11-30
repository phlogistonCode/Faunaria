// Фаунария — базовая модалка: scrim, центрированная карточка с safe area,
// appearing-анимация и единая кнопка закрытия. Все оверлеи наследуют её.
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public abstract class ModalBase
    {
        float _openedAt = -1f;
        bool _everOpen;

        public bool IsOpen { get; private set; }

        /// <summary>Момент открытия для appearing-анимаций наследников.</summary>
        protected float OpenedAt => _openedAt;

        /// <summary>Заголовок, иконка и акцент карточки.</summary>
        protected abstract string Heading { get; }
        protected virtual GlyphId HeadingIcon => GlyphId.Info;
        protected virtual Color Accent => UITokens.Mint;
        protected virtual float CardWidth => 320f;
        protected virtual float CardHeight => 340f;
        protected virtual bool BottomSheet => false;
        protected virtual bool ShowClose => true;
        protected virtual bool Dismissible => true;

        /// <summary>Вызывается GameUI, когда модалка становится активной.</summary>
        public void Open()
        {
            if (!IsOpen)
            {
                IsOpen = true;
                _openedAt = UIMotion.Now;
                _everOpen = true;
                OnOpen();
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            OnClose();
        }

        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }

        /// <summary>Содержимое карточки. Координаты — локальные (card.x + ...).</summary>
        protected abstract void DrawBody(GameController gc, Rect card, UITheme t);

        public void Draw(GameController gc)
        {
            if (!IsOpen) return;
            var t = UITheme.Root;

            // Scrim поверх всего экрана: честно изолирует модалку (pro-rules.md).
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                var area = UIAnchors.Active ? UIAnchors.LogicalFrame : new Rect(0, 0, Screen.width, Screen.height);
                GUI.color = TapaiPalette.A(TapaiPalette.Ink, 0.30f);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            var safe = Layout.SafeRect;
            float w = Mathf.Min(CardWidth, Mathf.Max(0f, safe.width - 32f));
            float h = Mathf.Min(CardHeight, Mathf.Max(0f, safe.height - 40f));
            var card = new Rect(safe.x + (safe.width - w) * 0.5f,
                BottomSheet ? safe.yMax - h : safe.y + (safe.height - h) * 0.5f, w, h);

            float appear = _everOpen ? UIMotion.Phase(_openedAt, UIMotion.DurReward) : 1f;
            float scale = FaunariaSettings.ReducedMotion ? 1f : 0.88f + 0.12f * UIMotion.EaseOut(appear);
            if (scale < 0.999f)
            {
                var pivot = card.center;
                var saved = GUI.matrix;
                GUI.matrix = saved * Matrix4x4.TRS(new Vector3(pivot.x, pivot.y, 0f), Quaternion.identity, Vector3.one)
                    * Matrix4x4.Scale(new Vector3(scale, scale, 1f))
                    * Matrix4x4.TRS(new Vector3(-pivot.x, -pivot.y, 0f), Quaternion.identity, Vector3.one);
                DrawCard(gc, card, t, appear);
                GUI.matrix = saved;
            }
            else
            {
                DrawCard(gc, card, t, appear);
            }

            // Клик по scrim закрывает, только если модалка dismissible.
            if (Dismissible && ShowClose && Event.current != null && Event.current.type == EventType.MouseDown
                && !card.Contains(Event.current.mousePosition))
            {
                Close();
                Event.current.Use();
            }
        }

        void DrawCard(GameController gc, Rect card, UITheme t, float appear)
        {
            if (Event.current != null && Event.current.type == EventType.Repaint)
            {
                GUI.color = new Color(1f, 1f, 1f, FaunariaSettings.ReducedMotion ? 1f : Mathf.Clamp01(appear * 1.6f));
                Tapai.Card(card, TapaiPalette.CardWhite, 26f, TapaiPalette.Line);
                GUI.color = Color.white;

                float pad = 20f;
                Tapai.Icon(new Rect(card.x + pad, card.y + 18f, Tokens.IconMd, Tokens.IconMd), HeadingIcon, Accent);
                Tapai.Label(new Rect(card.x + pad + 28f, card.y + 14f,
                    Mathf.Max(0f, card.width - pad * 2f - 28f - (ShowClose ? 32f : 0f)), 28f),
                    Heading, TapaiFont.Get(18, TapaiPalette.Ink));
                UIGfx.Hairline(new Rect(card.x + pad, card.y + 50f, card.width - pad * 2f, 1f), TapaiPalette.Line);
            }

            if (ShowClose)
            {
                var closeRect = new Rect(card.xMax - 48f, card.y, 48f, 48f);
                if (Event.current != null && Event.current.type == EventType.Repaint)
                    UIGfx.Glyph(new Rect(closeRect.center.x - Tokens.IconSm * 0.5f, closeRect.center.y - Tokens.IconSm * 0.5f,
                        Tokens.IconSm, Tokens.IconSm), t.TextMute, GlyphId.Close);
                if (Dismissible && GUI.Button(closeRect, GUIContent.none, GUIStyle.none))
                {
                    Close();
                    if (Event.current != null) Event.current.Use();
                }
            }

            DrawBody(gc, card, t);
        }
    }
}
