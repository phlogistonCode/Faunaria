using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public class TapScreen : ScreenBase
    {
        public override string Title => "Игра";
        public override GlyphId IconKind => GlyphId.Tap;

        Vector2 _scroll;
        bool _mixing;
        Element? _firstCharge;
        float _tapTime;
        Element _lastTap;

        protected override void DrawTapai(GameController gc)
        {
            var body = TapaiBlocks.Header(gc, "Игра", GlyphId.Flame, TapaiPalette.Coral);
            var tap = gc.Progress.Tap;
            var footer = new Rect(body.x, TapaiBlocks.NavTop - 56f, body.width, 48f);
            var view = new Rect(body.x, body.y, body.width, footer.y - body.y - 8f);
            int eggs = 0;
            foreach (int count in tap.Drops.Values) eggs += count;

            if (Tapai.Button(footer, eggs > 0 ? "На чертёж · яиц: " + eggs : "На чертёж",
                    eggs > 0 ? TapaiPalette.Teal : TapaiPalette.Track, TapaiPalette.CtaInk, 24f))
                GameUI.GoTo(1);

            var ready = new List<Element>();
            foreach (var element in tap.UnlockedElements)
                if (tap.GetScale(element) >= Balance.FullCharge) ready.Add(element);
            if (_firstCharge.HasValue && !ready.Contains(_firstCharge.Value)) _firstCharge = null;
            if (ready.Count < 2) _mixing = false;

            int columns = tap.UnlockedElements.Count == 1 ? 1 : tap.UnlockedElements.Count < 5 ? 2 : 3;
            int rows = Mathf.CeilToInt(tap.UnlockedElements.Count / (float)columns);
            float circle = columns == 1 ? Mathf.Clamp(view.height - 130f, 120f, 216f) : columns == 2 ? 92f : 80f;
            float rowHeight = circle + 56f;
            float hybridHeight = ready.Count >= 2 ? (_mixing ? 100f : 56f) : 0f;
            float contentHeight = 48f + rowHeight * rows + hybridHeight;
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, view.width - 2f, contentHeight));
            float w = view.width - 18f;
            float y = Mathf.Max(0f, (view.height - contentHeight) * 0.35f);
            Tapai.Label(new Rect(8f, y, w, 40f),
                columns == 1 ? "Наполни круг, чтобы получить яйцо" : "Нажми на полный круг, чтобы забрать яйцо",
                TapaiFont.Get(13, TapaiPalette.InkSoft, TextAnchor.MiddleCenter, true));
            y += 48f;
            for (int i = 0; i < tap.UnlockedElements.Count; i++)
            {
                float width = w / columns;
                var area = new Rect(8f + i % columns * width, y + i / columns * rowHeight, width, rowHeight);
                DrawCircle(gc, tap.UnlockedElements[i], area, circle);
            }
            y += rowHeight * rows;
            if (ready.Count >= 2)
            {
                if (_mixing)
                {
                    string hint = _firstCharge.HasValue
                        ? TapaiBlocks.ElementName(_firstCharge.Value) + ": выбери второй полный круг."
                        : "Выбери два полных круга.";
                    Tapai.Label(new Rect(8f, y, w, 40f), hint,
                        TapaiFont.Get(13, TapaiPalette.Ink, TextAnchor.MiddleCenter, true));
                    if (Tapai.Soft(new Rect(8f, y + 44f, w, 48f), "Отмена"))
                    {
                        _firstCharge = null;
                        _mixing = false;
                    }
                }
                else if (Tapai.Soft(new Rect(8f, y, w, 48f), "Смешать полные заряды"))
                    _mixing = true;
            }
            GUI.EndScrollView();
            TapaiBlocks.Nav(0, GameUI.GoTo);
        }

        void DrawCircle(GameController gc, Element element, Rect area, float size)
        {
            Color color = TapaiPalette.Element(element);
            int charge = gc.Progress.Tap.GetScale(element);
            bool full = charge >= Balance.FullCharge;
            bool selected = _firstCharge == element;
            var target = new Rect(area.center.x - size * 0.5f, area.y, size, size);
            if (Event.current.type == EventType.Repaint)
            {
                float flash = element == _lastTap && !FaunariaSettings.ReducedMotion
                    ? Mathf.Clamp01(1f - (Time.realtimeSinceStartup - _tapTime) / 0.18f) : 0f;
                UIGfx.Panel(target, Color.Lerp(TapaiPalette.ElementSoft(element), color, full ? 0.32f : flash * 0.38f),
                    size * 0.5f, selected ? TapaiPalette.Ink : color, selected ? 3f : 2f);
                var icon = new Rect(target.center.x - size * 0.23f, target.center.y - size * 0.23f, size * 0.46f, size * 0.46f);
                Tapai.Icon(icon, full ? GlyphId.Egg : UIStyles.ElementGlyph(element), UIStyles.ElementInk(element));
            }
            Tapai.Label(new Rect(area.x, target.yMax + 2f, area.width, 25f), TapaiBlocks.ElementName(element),
                TapaiFont.Get(15, TapaiPalette.Ink, TextAnchor.MiddleCenter));
            float bar = Mathf.Min(size - 8f, 128f);
            Tapai.Progress(new Rect(area.center.x - bar * 0.5f, target.yMax + 31f, bar, 6f),
                charge / (float)Balance.FullCharge, color);

            if (!Tapai.Invisible(target)) return;
            if (_mixing)
            {
                if (!full) return;
                if (selected) _firstCharge = null;
                else if (!_firstCharge.HasValue) _firstCharge = element;
                else if (gc.CombineCharges(_firstCharge.Value, element))
                {
                    _firstCharge = null;
                    _mixing = false;
                    UIFx.ShowToast("Гибридное яйцо в запасе", GlyphId.Egg, TapaiPalette.Teal, 1.8f);
                }
                return;
            }
            gc.Tap(element);
            _lastTap = element;
            _tapTime = Time.realtimeSinceStartup;
            FaunariaSettings.PlayHaptic();
        }
    }
}
