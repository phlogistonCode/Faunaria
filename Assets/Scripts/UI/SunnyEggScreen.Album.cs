using Faunaria.Core;
using UnityEngine;
using System.IO;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect AlbumList = new Rect(0, 100, W, 711);
        const float AlbumSeriesHeight = 491;
        const float IllustrationSize = 428;
        const float IllustrationX = 26;
        const float IllustrationInsetY = 45;
        const float AlbumDragThreshold = 9;
        const float AlbumUnrollDuration = 1.12f;

        [System.Serializable]
        sealed class IllustrationLayout { public Vector4[] actors = null; }

        readonly IllustrationLayout[] _illustrations = new IllustrationLayout[EggAlbum.Series.Length];
        readonly bool[] _checkedIllustrations = new bool[EggAlbum.Series.Length];
        float _albumScroll, _albumScrollAtPress;
        Vector2 _albumPress;
        int _albumControl, _albumPressedToy = -1, _debugSeries;
        bool _albumDragged;
        float _albumUnroll;

        bool AlbumInsertAnimating => _screen == 2 && !Opening && _game.AlbumInsertSeries >= 0;
        float MaxAlbumScroll => Mathf.Max(0, AlbumSeriesHeight * AlbumPages() - AlbumList.height);

        int AlbumPages()
        {
            int count = 0;
            for (int series = 0; series < EggAlbum.Series.Length; series++)
                if (_game.SeriesCount(series) > 0) count++;
            return count;
        }

        int AlbumSlot(int series)
        {
            int index = 0;
            for (int i = 0; i < series; i++)
                if (_game.SeriesCount(i) > 0) index++;
            return index;
        }

        void BeginAlbumInsert()
        {
            _showStickerBook = false;
            _albumUnroll = 0;
            if (_game.AlbumInsertSeries >= 0) ShowAlbumSeries(_game.AlbumInsertSeries);
        }

        void UpdateAlbumInsert()
        {
            if (!AlbumInsertAnimating || _inspection >= 0) return;
            _albumUnroll += Time.unscaledDeltaTime;
            if (_albumUnroll < AlbumUnrollDuration) return;
            P.PendingAlbumInsert = 0;
            Save();
        }

        string IllustrationAsset(int series) => "Album/Illustrated/" + _game.CampaignSeries(series).Art;
        static Rect AlbumSceneRect(int slot, float scroll) =>
            new Rect(IllustrationX, slot * AlbumSeriesHeight + IllustrationInsetY - scroll, IllustrationSize, IllustrationSize);

        IllustrationLayout Illustration(int series)
        {
            if (_checkedIllustrations[series]) return _illustrations[series];
            _checkedIllustrations[series] = true;
            string key = "Sunny/" + IllustrationAsset(series) + "-layout";
            var layout = Resources.Load<TextAsset>(key);
            string json = layout != null ? layout.text : null;
            if (json == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, key + ".json");
                if (File.Exists(path)) json = File.ReadAllText(path);
            }
            if (json != null)
            {
                var parsed = JsonUtility.FromJson<IllustrationLayout>(json);
                if (parsed?.actors?.Length == _game.CampaignSeries(series).Toys.Length) _illustrations[series] = parsed;
            }
            return _illustrations[series];
        }

        void ShowAlbumSeries(int series)
        {
            _albumScroll = Mathf.Clamp(AlbumSlot(series) * AlbumSeriesHeight, 0, MaxAlbumScroll);
        }

        void CancelAlbumGesture()
        {
            if (_albumControl != 0) _releasePointer = true;
            _albumControl = 0;
            _albumPressedToy = -1;
        }

        void Collection()
        {
            _albumScroll = Mathf.Clamp(_albumScroll, 0, MaxAlbumScroll);
            if (!AlbumInsertAnimating) HandleAlbumInput();
            bool drawHighlights = Event.current.type == EventType.Repaint && GUI.enabled && !AlbumInsertAnimating;
            int hovered = drawHighlights && _albumControl == 0 && !Application.isMobilePlatform
                ? AlbumToyAt(Event.current.mousePosition, allowNear: false) : -1;
            GUI.BeginGroup(AlbumList);
            int slot = 0;
            for (int series = 0; series < EggAlbum.Series.Length; series++)
            {
                if (_game.SeriesCount(series) == 0) continue;
                int card = slot++;
                float y = card * AlbumSeriesHeight - _albumScroll;
                if (y >= AlbumList.height || y + AlbumSeriesHeight <= 0) continue;
                Plate(new Rect(14, y + 1, 452, 480), Cream, 23);
                Label(new Rect(28, y + 5, 332, 37), _game.CampaignSeries(series).Name, 26, Ink, align: TextAnchor.MiddleLeft);
                var total = new Rect(363, y + 10, 87, 27);
                bool completed = _game.SeriesComplete(series);
                Panel(total, completed ? Hex("DAE9CA") : Hex("EAD7BA"), 13);
                Label(total, $"{_game.SeriesCount(series)}/{_game.SeriesTarget(series)}", 16, Ink);
                Rect scene = AlbumSceneRect(card, _albumScroll);
                if (AlbumInsertAnimating && series == _game.AlbumInsertSeries)
                    DrawAlbumInsert(series, scene);
                else
                {
                    DrawIllustration(series, scene);
                    if (drawHighlights) DrawAlbumHighlights(series, scene, hovered);
                }
            }
            if (slot == 0)
            {
                var empty = new Rect(46, 212, 388, 97);
                Plate(empty, Cream, 23);
                Label(Inset(empty, 12), "Открой яйцо, чтобы найти первую страницу", 22, Ink, true);
            }
            GUI.EndGroup();

            float max = MaxAlbumScroll;
            if (max <= 0) return;
            const float trackHeight = 675;
            float thumb = trackHeight * AlbumList.height / (max + AlbumList.height);
            Panel(new Rect(471, 116, 4, trackHeight), Hex("C7B5A6"), 2);
            Panel(new Rect(471, 116 + (trackHeight - thumb) * _albumScroll / max, 4, thumb), Ink, 2);
        }

        void DrawAlbumInsert(int series, Rect view)
        {
            if (Event.current.type != EventType.Repaint) return;
            float amount = Mathf.Clamp01(_albumUnroll / AlbumUnrollDuration);
            float peel = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, .87f, amount));
            float height = Mathf.Max(1, view.height * peel);
            Panel(view, InsertPaper, 5, InsertEdge);
            GUI.BeginGroup(new Rect(view.x, view.y, view.width, height));
            DrawIllustration(series, new Rect(0, 0, view.width, view.height));
            GUI.EndGroup();

            float roll = Mathf.Lerp(30, 12, peel);
            float rollY = Mathf.Min(view.y + height - roll / 2, view.yMax - roll / 2);
            Color old = GUI.color;
            GUI.color *= new Color(1, 1, 1, 1 - Mathf.InverseLerp(.86f, 1, amount));
            Panel(new Rect(view.x + 1, rollY + 7, view.width - 2, roll), new Color(.17f, .09f, .04f, .29f), 7);
            Panel(new Rect(view.x - 3, rollY, view.width + 6, roll), InsertEdge, roll / 2);
            Panel(new Rect(view.x - 2, rollY, view.width + 4, roll * .68f), InsertPaper, roll / 3);
            Panel(new Rect(view.x + 5, rollY + 4, view.width - 10, 4), Hex("FFF2CD"), 2);
            if (amount < .17f)
                Panel(new Rect(view.center.x - 9, rollY - 1, 18, roll + 2), Coral, 4);
            GUI.color = old;
        }

        void DrawIllustration(int series, Rect view)
        {
            if (Event.current.type != EventType.Repaint) return;
            var layout = Illustration(series);
            if (layout == null) return;
            string path = IllustrationAsset(series);
            bool complete = _game.SeriesTarget(series) == _game.CampaignSeries(series).Toys.Length && _game.SeriesComplete(series);
            Image(view, path + (complete ? "-complete" : "-empty"), ScaleMode.StretchToFill);
            if (complete) return;
            foreach (int toy in _game.CampaignToys(series))
            {
                if (!_game.HasToy(toy)) continue;
                int slot = EggAlbum.Toys[toy].Slot;
                Image(ActorRect(view, Normalized(layout.actors[slot])), path + "-" + (slot + 1).ToString("D2"), ScaleMode.StretchToFill);
            }
        }

        static Rect Normalized(Vector4 crop) => new Rect(crop.x, crop.y, crop.z, crop.w);

        static Rect ActorRect(Rect view, Rect normalized) =>
            new Rect(view.x + normalized.x * view.width, view.y + normalized.y * view.height,
                normalized.width * view.width, normalized.height * view.height);

        Rect AlbumToyBounds(int toy)
        {
            var item = EggAlbum.Toys[toy];
            if (item.Series == EggAlbum.ArchivedDeepIndex || _game.SeriesCount(item.Series) == 0) return new Rect();
            var layout = Illustration(item.Series);
            if (layout == null) return new Rect();
            Rect scene = AlbumSceneRect(AlbumSlot(item.Series), _albumScroll);
            scene.position += AlbumList.position;
            return ActorRect(scene, Normalized(layout.actors[item.Slot]));
        }

        int AlbumToyAt(Vector2 pointer, bool allowNear = true)
        {
            if (!AlbumList.Contains(pointer)) return -1;
            float y = pointer.y - AlbumList.y + _albumScroll;
            int slot = Mathf.FloorToInt(y / AlbumSeriesHeight);
            int card = 0;
            for (int series = 0; series < EggAlbum.Series.Length; series++)
            {
                if (_game.SeriesCount(series) == 0) continue;
                if (card++ != slot) continue;
                Rect scene = AlbumSceneRect(slot, _albumScroll);
                scene.position += AlbumList.position;
                int toy = FindAlbumActor(series, scene, pointer, 0);
                return toy >= 0 || !allowNear ? toy : FindAlbumActor(series, scene, pointer, 1);
            }
            return -1;
        }

        void HandleAlbumInput()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (!GUI.enabled) return;
            var evt = Event.current;
            Vector2 pointer = evt.mousePosition;
            if (evt.type == EventType.ScrollWheel && AlbumList.Contains(pointer))
            {
                _albumScroll = Mathf.Clamp(_albumScroll + evt.delta.y * 34, 0, MaxAlbumScroll);
                evt.Use();
            }
            else if (evt.type == EventType.MouseDown && evt.button == 0 && GUIUtility.hotControl == 0 && AlbumList.Contains(pointer))
            {
                _albumControl = GUIUtility.hotControl = control;
                _albumPressedToy = AlbumToyAt(pointer);
                _albumPress = pointer;
                _albumScrollAtPress = _albumScroll;
                _albumDragged = false;
                evt.Use();
            }
            else if (_albumControl == control && GUIUtility.hotControl == control && evt.type == EventType.MouseDrag)
            {
                if (Mathf.Abs(pointer.y - _albumPress.y) >= AlbumDragThreshold) _albumDragged = true;
                if (_albumDragged)
                    _albumScroll = Mathf.Clamp(_albumScrollAtPress + _albumPress.y - pointer.y, 0, MaxAlbumScroll);
                evt.Use();
            }
            else if (_albumControl == control && GUIUtility.hotControl == control && evt.type == EventType.MouseUp && evt.button == 0)
            {
                int toy = _albumPressedToy;
                _albumControl = GUIUtility.hotControl = 0;
                _albumPressedToy = -1;
                if (!_albumDragged && toy >= 0 && AlbumToyAt(pointer) == toy) InspectToy(toy);
                evt.Use();
            }
        }
    }
}
