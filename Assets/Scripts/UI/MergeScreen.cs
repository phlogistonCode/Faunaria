using System.Collections.Generic;
using Faunaria.Core;
using Faunaria.Data;
using UnityEngine;

namespace Faunaria.UI
{
    public class MergeScreen : ScreenBase
    {
        public override string Title => "Чертёж";
        public override GlyphId IconKind => GlyphId.Blueprint;

        DropKey? _egg;
        Vector2Int? _selected;
        Vector2Int? _pressed;
        Vector2 _pressAt;
        bool _dragging;
        bool _reserveSelected;
        bool _confirmRemoval;
        int _knownCapacity;
        Rect _grid;
        float _size;
        const float CellGap = 8f;

        protected override void DrawTapai(GameController gc)
        {
            var body = TapaiBlocks.Header(gc, "Чертёж", GlyphId.Blueprint, TapaiPalette.Teal);
            var field = gc.Progress.Merge;
            if (_knownCapacity != field.UnlockedCells)
            {
                ClearSelection();
                _knownCapacity = field.UnlockedCells;
            }

            if (!_egg.HasValue || !gc.Progress.Tap.Drops.ContainsKey(_egg.Value))
            {
                _egg = null;
                foreach (var key in gc.Progress.Tap.Drops.Keys)
                {
                    _egg = key;
                    break;
                }
            }

            var selectedNode = _selected.HasValue ? field.Cell(_selected.Value.x, _selected.Value.y) : null;
            if (selectedNode == null) { _selected = null; _confirmRemoval = false; }
            float yBottom = TapaiBlocks.NavTop - 8f;
            var tool = new Rect(body.x, yBottom - 48f, body.width, 48f);
            var action = new Rect(body.x, tool.y - 56f, body.width, 48f);
            var hint = new Rect(body.x, action.y - 48f, body.width, 40f);
            var area = new Rect(body.x, body.y, body.width, Mathf.Max(0f, hint.y - body.y - 8f));
            _size = Mathf.Max(1f, Mathf.Min(88f,
                (area.width - CellGap * (field.Width - 1)) / field.Width,
                (area.height - CellGap * (field.Height - 1)) / field.Height));
            float width = _size * field.Width + CellGap * (field.Width - 1);
            float height = _size * field.Height + CellGap * (field.Height - 1);
            _grid = new Rect(area.center.x - width * 0.5f, area.center.y - height * 0.5f, width, height);

            var dragged = _dragging && _pressed.HasValue ? field.Cell(_pressed.Value.x, _pressed.Value.y) : null;
            var hover = dragged != null ? HitCell(field, Event.current.mousePosition) : null;
            for (int y = 0; y < field.Height; y++)
                for (int x = 0; x < field.Width; x++)
                    DrawCell(field, x, y, dragged ?? selectedNode, hover);
            HandleGrid(gc);

            string message = _reserveSelected ? "Выбери клетку для узла из резерва" :
                _confirmRemoval ? "Подтверди удаление узла" :
                selectedNode != null ? "Выбери пару или свободную клетку" :
                field.UnlockedCells == 4 ? "Первый Чаммик откроет пятую клетку" :
                "Соединяй пары. Готовое яйцо открывается нажатием.";
            Tapai.Label(hint, message, TapaiFont.Get(12, TapaiPalette.InkSoft, TextAnchor.MiddleCenter, true));

            if (selectedNode != null && _selected.HasValue)
            {
                float half = (action.width - CellGap) * 0.5f;
                var left = new Rect(action.x, action.y, half, action.height);
                var right = new Rect(action.x + half + CellGap, action.y, half, action.height);
                if (Tapai.Soft(left, _confirmRemoval ? "Удалить узел" : "Освободить клетку", 24f, 12))
                {
                    if (_confirmRemoval)
                    {
                        gc.RemoveNode(_selected.Value.x, _selected.Value.y);
                        ClearSelection();
                    }
                    else _confirmRemoval = true;
                }
                if (Tapai.Soft(right, "Отмена", 24f, 12)) ClearSelection();
            }
            else if (_egg.HasValue)
            {
                int count = gc.Progress.Tap.Drops.TryGetValue(_egg.Value, out int have) ? have : 0;
                if (Tapai.Button(action, "Выложить яйцо · " + count, TapaiPalette.Teal, TapaiPalette.CtaInk, 24f,
                        enabled: count > 0 && HasFreeCell(field)))
                    PlaceFirst(gc, _egg.Value);
            }
            else if (Tapai.Soft(action, "За яйцами →", 24f)) GameUI.GoTo(0);

            float reserveWidth = gc.Progress.Tap.UnlockedElements.Count > 1 ? 112f : 0f;
            var inventory = new Rect(tool.x, tool.y, tool.width - (reserveWidth > 0f ? reserveWidth + CellGap : 0f), tool.height);
            string stock = _egg.HasValue ? "Запас · " + TapaiBlocks.ResourceName(_egg.Value) : "Запас яиц";
            if (Tapai.Soft(inventory, stock, 24f, 12))
                GameUI.OpenEggInventory(_egg, egg => { _egg = egg; ClearSelection(); });
            if (reserveWidth > 0f &&
                Tapai.Button(new Rect(tool.xMax - reserveWidth, tool.y, reserveWidth, tool.height),
                    field.Reserve == null ? "Резерв" : "Резерв · " + field.Reserve.Tier,
                    _reserveSelected ? TapaiPalette.TealLight : TapaiPalette.Track, TapaiPalette.Ink, 24f, 12,
                    field.Reserve != null || selectedNode != null))
            {
                if (_selected.HasValue && selectedNode != null)
                {
                    gc.SwapReserve(_selected.Value.x, _selected.Value.y);
                    ClearSelection();
                }
                else _reserveSelected = !_reserveSelected;
            }

            TapaiBlocks.Nav(1, GameUI.GoTo);
            if (dragged != null && GUI.enabled && Event.current.type == EventType.Repaint)
                DrawDragPreview(dragged);
        }

        void DrawCell(MergeState field, int x, int y, MergeNode source, Vector2Int? hover)
        {
            if (Event.current.type != EventType.Repaint) return;
            var rect = new Rect(_grid.x + x * (_size + CellGap), _grid.y + y * (_size + CellGap), _size, _size);
            bool playable = field.IsPlayable(x, y);
            var node = field.Cell(x, y);
            var cell = new Vector2Int(x, y);
            bool selected = _dragging ? _pressed == cell : _selected == cell || _pressed == cell;
            bool match = source != null && node != null && source != node &&
                (source.Resource.Equals(node.Resource) ? BirthLogic.CanMerge(source, node) : BirthLogic.CanMix(source, node));
            Color fill = node == null ? TapaiPalette.Track : TapaiPalette.A(UIStyles.ResourceColor(node.Resource), 0.22f);
            bool canDrop = hover == cell && !selected && (node == null || match);
            bool accent = selected || canDrop;
            if (accent) fill = Color.Lerp(TapaiPalette.TealLight, fill, 0.22f);
            Tapai.Card(rect, fill, 14f, match ? TapaiPalette.Teal : TapaiPalette.Line);
            if (accent) UIGfx.Panel(rect, Color.clear, 14f, TapaiPalette.Teal, 2f);
            if (node == null && playable) return;

            float icon = Mathf.Min(_size * 0.43f, 32f);
            var art = new Rect(rect.center.x - icon * 0.5f, rect.y + _size * 0.15f, icon, icon);
            if (!playable)
            {
                Tapai.Icon(art, GlyphId.Lock, TapaiPalette.InkMute);
                return;
            }
            DrawNode(rect, node);
        }

        void DrawDragPreview(MergeNode node)
        {
            float size = Mathf.Clamp(_size, 56f, 84f);
            var pointer = Event.current.mousePosition;
            var safe = Layout.SafeRect;
            var rect = new Rect(
                Mathf.Clamp(pointer.x - size * 0.5f, safe.x, safe.xMax - size),
                Mathf.Clamp(pointer.y - size - 12f, safe.y, safe.yMax - size), size, size);
            Color fill = Color.Lerp(TapaiPalette.CardWhite, UIStyles.ResourceColor(node.Resource), 0.18f);
            UIGfx.Shadow(rect, 16f, TapaiPalette.Ink, 0.28f);
            UIGfx.Panel(rect, fill, 16f, TapaiPalette.Teal, 2f);
            DrawNode(rect, node);
        }

        static void DrawNode(Rect rect, MergeNode node)
        {
            float icon = Mathf.Min(rect.width * 0.43f, 32f);
            var art = new Rect(rect.center.x - icon * 0.5f, rect.y + rect.height * 0.15f, icon, icon);
            if (node.IsChammik && !node.NeedsHatching)
            {
                var key = node.Resource;
                TapaiArt.Draw(art, TapaiArt.Creature(key.IsHybrid ? key.Hybrid.First : key.Element));
            }
            else Tapai.Icon(art, GlyphId.Egg, UIStyles.ResourceInk(node.Resource));
            string label = node.NeedsHatching ? "Открыть · " + node.Tier : "Тир " + node.Tier;
            Tapai.Label(new Rect(rect.x, rect.y + rect.height * 0.64f, rect.width, rect.height * 0.30f), label,
                TapaiFont.Get(rect.width < 63f ? 10 : 12, TapaiPalette.Ink, TextAnchor.MiddleCenter));
        }

        void HandleGrid(GameController gc)
        {
            var evt = Event.current;
            if (!GUI.enabled || evt.type == EventType.MouseLeaveWindow || evt.type == EventType.Ignore)
            {
                _pressed = null;
                _dragging = false;
                return;
            }
            if (evt.button != 0) return;
            var cell = HitCell(gc.Progress.Merge, evt.mousePosition);
            if (evt.type == EventType.MouseDown && cell.HasValue)
            {
                _pressed = cell;
                _pressAt = evt.mousePosition;
                _dragging = false;
                evt.Use();
            }
            else if (evt.type == EventType.MouseDrag && _pressed.HasValue)
            {
                var from = _pressed.Value;
                if (!_reserveSelected && (evt.mousePosition - _pressAt).sqrMagnitude > 64f &&
                    gc.Progress.Merge.Cell(from.x, from.y) != null)
                    _dragging = true;
                evt.Use();
            }
            else if (evt.type == EventType.MouseUp && _pressed.HasValue)
            {
                var from = _pressed.Value;
                bool dragged = _dragging;
                _pressed = null;
                _dragging = false;
                if (cell.HasValue)
                {
                    if (cell.Value != from && (dragged || (evt.mousePosition - _pressAt).sqrMagnitude > 64f) && !_reserveSelected)
                        Interact(gc, from, cell.Value);
                    else if (cell.Value == from && !dragged)
                        Click(gc, from);
                }
                evt.Use();
            }
        }

        Vector2Int? HitCell(MergeState field, Vector2 point)
        {
            if (!_grid.Contains(point)) return null;
            var relative = point - _grid.position;
            float stride = _size + CellGap;
            int x = (int)(relative.x / stride);
            int y = (int)(relative.y / stride);
            return field.IsPlayable(x, y) && relative.x - x * stride <= _size && relative.y - y * stride <= _size
                ? new Vector2Int(x, y) : (Vector2Int?)null;
        }

        void Click(GameController gc, Vector2Int cell)
        {
            var node = gc.Progress.Merge.Cell(cell.x, cell.y);
            if (_reserveSelected)
            {
                gc.SwapReserve(cell.x, cell.y);
                ClearSelection();
            }
            else if (_selected.HasValue && _selected.Value != cell && Interact(gc, _selected.Value, cell))
                ClearSelection();
            else if (node != null && node.NeedsHatching)
            {
                gc.Hatch(cell.x, cell.y);
                ClearSelection();
            }
            else if (node != null)
            {
                _selected = _selected == cell ? null : cell;
                _confirmRemoval = false;
            }
            else if (_egg.HasValue) gc.PlaceDrop(_egg.Value, cell.x, cell.y);
        }

        bool Interact(GameController gc, Vector2Int from, Vector2Int to)
        {
            if (gc.Move(from.x, from.y, to.x, to.y)) { ClearSelection(); return true; }
            if (!gc.Merge(from.x, from.y, to.x, to.y)) return false;
            ClearSelection();
            FaunariaSettings.PlayHaptic();
            return true;
        }

        void ClearSelection()
        {
            _pressed = null;
            _dragging = false;
            _selected = null;
            _confirmRemoval = false;
            _reserveSelected = false;
        }

        static bool HasFreeCell(MergeState field)
        {
            for (int i = 0; i < field.UnlockedCells; i++)
                if (field.Cell(i % field.Width, i / field.Width) == null) return true;
            return false;
        }

        static void PlaceFirst(GameController gc, DropKey key)
        {
            var field = gc.Progress.Merge;
            for (int i = 0; i < field.UnlockedCells; i++)
                if (gc.PlaceDrop(key, i % field.Width, i / field.Width)) return;
        }
    }

    public sealed class EggInventoryOverlay : ModalBase
    {
        Vector2 _scroll;
        DropKey? _selected;
        System.Action<DropKey> _choose;
        int _count;

        protected override string Heading => "Запас яиц";
        protected override GlyphId HeadingIcon => GlyphId.Egg;
        protected override float CardHeight => Mathf.Clamp(92f + 56f * _count, 176f, 400f);
        protected override bool BottomSheet => true;

        public void Show(DropKey? selected, System.Action<DropKey> choose, int count)
        {
            _selected = selected;
            _choose = choose;
            _count = count;
            _scroll = Vector2.zero;
            Open();
        }

        protected override void DrawBody(GameController gc, Rect card, UITheme theme)
        {
            var view = new Rect(card.x + 16f, card.y + 64f, card.width - 32f, card.height - 80f);
            var eggs = new List<KeyValuePair<DropKey, int>>(gc.Progress.Tap.Drops);
            eggs.Sort((a, b) => string.Compare(TapaiBlocks.ResourceName(a.Key), TapaiBlocks.ResourceName(b.Key)));
            if (eggs.Count == 0)
            {
                Tapai.Label(view, "Здесь появятся яйца, полученные за тапы.",
                    TapaiFont.Get(14, TapaiPalette.InkSoft, TextAnchor.MiddleCenter, true));
                return;
            }
            _scroll = GUI.BeginScrollView(view, _scroll, new Rect(0f, 0f, view.width - 18f, 56f * eggs.Count));
            for (int i = 0; i < eggs.Count; i++)
            {
                var entry = eggs[i];
                if (!Tapai.Button(new Rect(0f, 56f * i, view.width - 18f, 48f),
                    TapaiBlocks.ResourceName(entry.Key) + " · " + entry.Value,
                    _selected.HasValue && _selected.Value.Equals(entry.Key) ? TapaiPalette.TealLight : TapaiPalette.Track, TapaiPalette.Ink, 16f, 13))
                    continue;
                _choose?.Invoke(entry.Key);
                Close();
            }
            GUI.EndScrollView();
        }
    }
}
