// Фаунария — экран синтеза (UI, референсный стиль).
// Поле мержа с drag-and-drop, «таблетки» капель и стеклянная карточка рождения Чаммика.
using System.Collections.Generic;
using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public class MergeScreen : ScreenBase
    {
        public override string Title => "Чертёж";
        public override int IconKind => 1;

        bool _birthWindow;
        string _birthSpeciesId;

        // Drag-and-drop состояние.
        bool _dragging;
        int _dragFromX = -1, _dragFromY = -1;
        MergeNode _dragNode;
        int _hoverX = -1, _hoverY = -1;

        Rect _gridRect;
        float _cellSize = 70f;
        float _cellGap = 6f;

        static readonly Dictionary<Element, string> ElementNames = new Dictionary<Element, string>
        {
            { Element.Flame, "Пламя" }, { Element.Spring, "Вода" }, { Element.Wind, "Ветер" },
            { Element.Stone, "Камень" }, { Element.Spark, "Молния" },
        };

        protected override UITheme Theme => UITheme.Merge;

        protected override string Subtitle
        {
            get
            {
                var gc = GameController.Instance;
                var merge = gc != null ? gc.Progress.Merge : null;
                return merge != null ? "Мерж · " + merge.Width + "?" + merge.Height : "Мерж";
            }
        }

        protected override string Hint => "Соединяйте одинаковые капли: 1 + 1 = 2";

        float InnerWidth => Layout.ColumnWidth - 36f;

        protected override void DrawContent(GameController gc)
        {
            var merge = gc.Progress.Merge;
            var t = Theme;

            if (gc.PendingBirthSpeciesId != null && !_birthWindow)
            {
                _birthWindow = true;
                _birthSpeciesId = gc.PendingBirthSpeciesId;
            }
            if (_birthWindow) { DrawBirthWindow(gc); return; }

            Card(t, () =>
            {
                SectionLabel("Капли", t);
                GUILayout.Space(Tokens.Space1);
                DrawDropInventory(gc);
            });

            GUILayout.Space(Tokens.Space4);

            Card(t, () =>
            {
                var headerRect = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true), GUILayout.Height(26f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(headerRect, Spaced("Поле"), UIStyles.Section, t.Neon, TextAnchor.MiddleLeft);
                    UIStyles.ChipLabel(new Rect(headerRect.xMax - 110f, headerRect.y + 1f, 110f, 24f), "МЕРЖЕЙ  " + merge.TotalMerges, t.Neon, Tokens.FontMicro);
                }

                GUILayout.Space(Tokens.Space2);
                DrawGrid(gc);
                DrawDragGhost();
            });

            GUILayout.Space(Tokens.Space3);
            HintPill(t, "Лестница тиров: 2 капли → Чаммик 3 → яйцо 4 → … → Легендарный 11", t.Accent);
        }

        // ===== Инвентарь: авто-выкладка по клику =====

        void DrawDropInventory(GameController gc)
        {
            var drops = gc.Progress.Tap.Drops;
            var t = Theme;
            if (drops.Count == 0)
            {
                GUILayout.Label("Нет капель — вернитесь к тапу!", UIStyles.Caption);
                return;
            }

            float available = InnerWidth;
            GUILayout.BeginHorizontal();
            float rowWidth = 0f;
            foreach (var kv in new List<KeyValuePair<DropKey, int>>(drops))
            {
                string title = DropTitle(kv.Key);
                string count = "?" + kv.Value;
                float w = 30f + UIStyles.ChipWidth(title + "   " + count);
                if (rowWidth + w > available && rowWidth > 0f)
                {
                    GUILayout.EndHorizontal();
                    GUILayout.Space(Tokens.Space1);
                    GUILayout.BeginHorizontal();
                    rowWidth = 0f;
                }

                Color dropColor = UIStyles.ResourceColor(kv.Key);
                Color dropInk = UIStyles.ResourceInk(kv.Key);
                var rect = GUILayoutUtility.GetRect(w, 40f, GUILayout.Width(w), GUILayout.Height(40f));
                bool hover = Event.current != null && rect.Contains(Event.current.mousePosition);

                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Panel(rect, new Color(dropColor.r, dropColor.g, dropColor.b, hover ? 0.30f : 0.20f), rect.height * 0.5f,
                        new Color(dropColor.r, dropColor.g, dropColor.b, hover ? 0.80f : 0.58f), 1.5f);
                    UIGfx.Glyph(new Rect(rect.x + 13f, rect.center.y - 7f, 14f, 14f), dropInk, kv.Key.IsHybrid ? 2 : 0);
                    UIGfx.Label(new Rect(rect.x + 33f, rect.y, rect.width - 40f, rect.height),
                        "<b>" + title + "</b>  <color=#" + ColorUtility.ToHtmlStringRGB(dropInk) + ">" + count + "</color>", UIStyles.Caption, dropInk, TextAnchor.MiddleLeft);
                }

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    AutoPlaceDrop(gc, kv.Key);

                rowWidth += w + 8f;
                GUILayout.Space(8f);
            }
            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();
        }

        static string DropTitle(DropKey key) => key.IsHybrid
            ? ElementNames[key.Hybrid.First] + "+" + ElementNames[key.Hybrid.Second]
            : ElementNames[key.Element];

        void AutoPlaceDrop(GameController gc, DropKey resource)
        {
            var merge = gc.Progress.Merge;
            for (int y = 0; y < merge.Height; y++)
            {
                for (int x = 0; x < merge.Width; x++)
                {
                    if (merge.Cell(x, y) == null)
                    {
                        gc.PlaceDrop(resource, x, y);
                        return;
                    }
                }
            }
        }

        // ===== Поле мержа с drag-and-drop =====

        void DrawGrid(GameController gc)
        {
            var merge = gc.Progress.Merge;
            var t = Theme;
            if (merge.Width <= 0 || merge.Height <= 0) return;

            float availableWidth = InnerWidth;
            _cellGap = Mathf.Min(10f, availableWidth / (merge.Width * 5f));
            _cellSize = Mathf.Min(92f, (availableWidth - (merge.Width - 1) * _cellGap) / merge.Width);

            float gridW = merge.Width * _cellSize + (merge.Width - 1) * _cellGap;
            float gridH = merge.Height * _cellSize + (merge.Height - 1) * _cellGap;
            _gridRect = GUILayoutUtility.GetRect(gridW, gridH, GUILayout.Width(gridW), GUILayout.Height(gridH));

            HandleMouseEvents(gc);

            if (Event.current != null && Event.current.type == EventType.Repaint) DrawCells(gc);
        }

        void DrawCells(GameController gc)
        {
            var merge = gc.Progress.Merge;
            var t = Theme;
            for (int y = 0; y < merge.Height; y++)
            {
                for (int x = 0; x < merge.Width; x++)
                {
                    var node = merge.Cell(x, y);
                    Rect cellRect = CellRect(x, y);
                    bool isDragSource = _dragging && _dragFromX == x && _dragFromY == y;
                    bool isHover = _hoverX == x && _hoverY == y;

                    Color fill, stroke;
                    Color tierText = t.Text;
                    if (isDragSource)
                    {
                        fill = t.Sunken;
                        stroke = t.Stroke;
                        tierText = t.Text;
                    }
                    else if (isHover && _dragging)
                    {
                        bool ok = CanDropOn(gc, x, y);
                        Color c = ok ? t.Success : t.Danger;
                        fill = new Color(c.r, c.g, c.b, 0.22f);
                        stroke = c;
                        tierText = t.Text;
                    }
                    else if (node == null)
                    {
                        fill = new Color(t.Sunken.r, t.Sunken.g, t.Sunken.b, 0.55f);
                        stroke = t.Stroke;
                    }
                    else
                    {
                        fill = UIStyles.TierFill(node.Resource, node.Tier);
                        // Рамка остаётся насыщенным оттенком стихии, а не «грязным» усреднением с текстом.
                        stroke = Color.Lerp(fill, UIStyles.ResourceColor(node.Resource), 0.55f);
                        tierText = UIStyles.TierText(fill);
                    }

                    float radius = Mathf.Clamp(cellRect.width * 0.30f, 16f, 26f);
                    UIGfx.Panel(cellRect, fill, radius, stroke, 1f);

                    if (node != null && !isDragSource)
                    {
                        float glyph = Mathf.Clamp(cellRect.width * 0.26f, 14f, 22f);
                        UIGfx.Glyph(new Rect(cellRect.center.x - glyph * 0.5f, cellRect.y + cellRect.height * 0.22f, glyph, glyph),
                            tierText, node.IsChammik ? 1 : (node.Resource.IsHybrid ? 2 : 0));
                        UIGfx.Label(new Rect(cellRect.x, cellRect.y + cellRect.height * 0.48f, cellRect.width, cellRect.height * 0.30f),
                            NodeLabel(node), UIStyles.MicroLabel, tierText, TextAnchor.MiddleCenter);
                    }
                }
            }
        }

        Rect CellRect(int x, int y)
        {
            return new Rect(
                _gridRect.x + x * (_cellSize + _cellGap),
                _gridRect.y + y * (_cellSize + _cellGap),
                _cellSize, _cellSize);
        }

        bool CellAtPoint(Vector2 guiPoint, out int cx, out int cy)
        {
            cx = cy = -1;
            if (!_gridRect.Contains(guiPoint)) return false;
            float relX = guiPoint.x - _gridRect.x;
            float relY = guiPoint.y - _gridRect.y;
            cx = (int)(relX / (_cellSize + _cellGap));
            cy = (int)(relY / (_cellSize + _cellGap));
            var merge = GameController.Instance != null ? GameController.Instance.Progress.Merge : null;
            if (merge == null) return false;
            return cx >= 0 && cx < merge.Width && cy >= 0 && cy < merge.Height;
        }

        void HandleMouseEvents(GameController gc)
        {
            var merge = gc.Progress.Merge;
            var e = Event.current;
            if (e == null) return;

            Vector2 mouse = e.mousePosition;

            switch (e.type)
            {
                case EventType.MouseDown:
                    if (e.button == 0 && CellAtPoint(mouse, out int mx, out int my))
                    {
                        var node = merge.Cell(mx, my);
                        if (node != null)
                        {
                            _dragging = true;
                            _dragFromX = mx; _dragFromY = my;
                            _dragNode = node.Clone();
                            _hoverX = mx; _hoverY = my;
                            e.Use();
                        }
                    }
                    break;

                case EventType.MouseDrag:
                    if (_dragging)
                    {
                        if (CellAtPoint(mouse, out int hx, out int hy)) { _hoverX = hx; _hoverY = hy; }
                        else { _hoverX = _hoverY = -1; }
                        e.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (_dragging && e.button == 0)
                    {
                        if (CellAtPoint(mouse, out int tx, out int ty)) TryDrop(gc, tx, ty);
                        _dragging = false;
                        _dragNode = null;
                        _hoverX = _hoverY = -1;
                        e.Use();
                    }
                    break;
            }
        }

        /// <summary>Пустая клетка или совместимая пара по лестнице тиров 1–11.</summary>
        bool CanDropOn(GameController gc, int x, int y)
        {
            var merge = gc.Progress.Merge;
            if (!_dragging) return false;
            if (x == _dragFromX && y == _dragFromY) return false;
            var target = merge.Cell(x, y);
            if (target == null) return true;
            return target.Resource.Equals(_dragNode.Resource)
                ? BirthLogic.CanMerge(_dragNode, target)
                : BirthLogic.CanMix(_dragNode, target);
        }

        void TryDrop(GameController gc, int x, int y)
        {
            if (!CanDropOn(gc, x, y)) return;

            var merge = gc.Progress.Merge;
            var target = merge.Cell(x, y);
            var source = merge.Cell(_dragFromX, _dragFromY);
            if (source == null) return;

            if (target == null)
            {
                merge.SetCell(x, y, source);
                merge.SetCell(_dragFromX, _dragFromY, null);
                gc.Save();
                return;
            }

            gc.Merge(_dragFromX, _dragFromY, x, y);
        }

        void DrawDragGhost()
        {
            if (!_dragging || _dragNode == null) return;
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint) return;

            Vector2 mouse = e.mousePosition;
            var ghost = new Rect(mouse.x - _cellSize * 0.4f, mouse.y - _cellSize * 0.4f, _cellSize * 0.8f, _cellSize * 0.8f);
            Color fill = UIStyles.TierFill(_dragNode.Resource, _dragNode.Tier);
            Color ink = UIStyles.TierText(fill);
            var saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            UIGfx.Panel(ghost, fill, Mathf.Clamp(ghost.width * 0.30f, 14f, 24f), ink, 1.5f);
            UIGfx.Label(ghost, NodeLabel(_dragNode), UIStyles.MicroLabel, ink, TextAnchor.MiddleCenter);
            GUI.color = saved;
        }

        static string NodeLabel(MergeNode n)
        {
            if (n == null) return "";
            if (n.IsChammik) return "ТИР " + n.Tier + (n.Tier >= MergeRules.MaxTier ? " · ПРЕДЕЛ" : "");
            if (n.IsEgg) return "ЯЙЦО " + n.Tier;
            return "КАПЛЯ " + n.Tier;
        }

        // ===== Рождение Чаммика =====

        void DrawBirthWindow(GameController gc)
        {
            var species = ChammikCatalog.ById(_birthSpeciesId);
            if (species == null || gc.PendingBirthSpeciesId != _birthSpeciesId)
            {
                _birthWindow = false;
                gc.CancelBirth();
                return;
            }

            Color rarity = UIStyles.GetRarityColor(species.Rarity);
            var t = Theme;

            Card(t, () =>
            {
                var head = GUILayoutUtility.GetRect(0f, 96f, GUILayout.ExpandWidth(true), GUILayout.Height(96f));
                if (Event.current != null && Event.current.type == EventType.Repaint)
                {
                    UIGfx.Label(new Rect(head.x, head.y, head.width, 20f), Spaced("Новый вид"), UIStyles.Section, t.Neon);
                    UIGfx.Label(new Rect(head.x, head.y + 24f, head.width, 36f), species.Name, UIStyles.Title, t.Text);
                    UIStyles.ChipLabel(new Rect(head.x, head.y + 66f, 120f, 26f), RarityName(species.Rarity).ToUpperInvariant(), rarity, Tokens.FontMicro);
                    UIGfx.Glyph(new Rect(head.xMax - 64f, head.y + 12f, 56f, 56f), rarity, 1);
                }

                Hairline(t);
                GUILayout.Space(Tokens.Space2);
                GUILayout.Label(species.Description, UIStyles.Body);
                GUILayout.Space(Tokens.Space1);
                GUILayout.Label("<i>" + species.Mystery + "</i>", UIStyles.Caption);

                GUILayout.Space(Tokens.Space3);
                var a = GUILayoutUtility.GetRect(0f, 54f, GUILayout.ExpandWidth(true), GUILayout.Height(54f));
                if (UIStyles.PrimaryButton(a, "В коллекцию  ·  вечный бафф", t)) { gc.ResolveBirth(ChammikFate.Collect); _birthWindow = false; }
                GUILayout.Space(Tokens.Space2);
                var b = GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true), GUILayout.Height(44f));
                if (UIStyles.SoftButton(b, "Оставить на поле для мержа", t)) { gc.ResolveBirth(ChammikFate.Continue); _birthWindow = false; }
            }, tint: Color.Lerp(t.Card, rarity, 0.08f));
        }

        static string RarityName(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return "Обычный";
                case Rarity.Uncommon: return "Необычный";
                case Rarity.Rare: return "Редкий";
                case Rarity.Epic: return "Эпический";
                case Rarity.Legendary: return "Легендарный";
                default: return r.ToString();
            }
        }
    }
}
