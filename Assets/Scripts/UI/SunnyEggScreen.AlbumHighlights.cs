using System;
using System.IO;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const int AlbumHitResolution = 64;

        [Serializable]
        sealed class AlbumHighlights
        {
            public AlbumHighlight[] actors = null;
        }

        [Serializable]
        sealed class AlbumHighlight
        {
            public Vector4 bounds = default;
            public Vector4 uv = default;
            public string mask = null;
            [NonSerialized] public byte[] hit;
        }

        readonly AlbumHighlights[] _albumHighlights = new AlbumHighlights[EggAlbum.Series.Length];
        readonly bool[] _albumHighlightsLoaded = new bool[EggAlbum.Series.Length];
        bool _showAlbumToys;

        string AlbumHighlightAsset(int series) => "Album/Highlights/" + _game.CampaignSeries(series).Art;

        AlbumHighlights AlbumHighlightData(int series)
        {
            if (_albumHighlightsLoaded[series]) return _albumHighlights[series];
            _albumHighlightsLoaded[series] = true;
            string key = "Sunny/" + AlbumHighlightAsset(series) + "-layout";
            var asset = Resources.Load<TextAsset>(key);
            string json = asset != null ? asset.text : null;
            if (json == null)
            {
                string path = Path.Combine(Application.streamingAssetsPath, key + ".json");
                if (File.Exists(path)) json = File.ReadAllText(path);
            }
            if (json == null) return null;
            var data = JsonUtility.FromJson<AlbumHighlights>(json);
            if (data?.actors?.Length != _game.CampaignSeries(series).Toys.Length) return null;
            foreach (var actor in data.actors)
            {
                if (string.IsNullOrEmpty(actor?.mask)) continue;
                byte[] bits = Convert.FromBase64String(actor.mask);
                if (bits.Length == AlbumHitResolution * AlbumHitResolution / 8) actor.hit = bits;
            }
            return _albumHighlights[series] = data;
        }

        void DrawAlbumHeader()
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !AlbumInsertAnimating;
            if (Button(new Rect(24, 25, 141, 51), "Игрушки", !_showStickerBook, 19) && _showStickerBook)
            {
                CancelStickerGesture();
                _showStickerBook = false;
            }
            string stickers = P.StickerPackets.Count > 0 ? $"Стикеры · {P.StickerPackets.Count}" : "Стикеры";
            if (Button(new Rect(173, 25, 144, 51), stickers, _showStickerBook, 18) && !_showStickerBook)
            {
                CancelAlbumGesture();
                _showStickerBook = true;
            }
            GUI.enabled = enabled && !_showStickerBook && AlbumPages() > 0 && !AlbumInsertAnimating;
            if (Button(new Rect(325, 25, 130, 51),
                _showAlbumToys ? "Скрыть подсветку" : "Показать игрушки", _showAlbumToys, 16))
                _showAlbumToys = !_showAlbumToys;
            GUI.enabled = enabled;
        }

        void DrawAlbumHighlights(int series, Rect view, int hovered)
        {
            if (!_showAlbumToys && (hovered < 0 || EggGame.SeriesOf(hovered) != series)) return;
            var data = AlbumHighlightData(series);
            if (data == null) return;
            var outline = Art(AlbumHighlightAsset(series));
            if (outline == null) return;

            Color previous = GUI.color;
            GUI.BeginGroup(view);
            var scene = new Rect(0, 0, view.width, view.height);
            foreach (int toy in _game.CampaignToys(series))
            {
                if (!_game.HasToy(toy) || (!_showAlbumToys && toy != hovered)) continue;
                var actor = data.actors[EggAlbum.Toys[toy].Slot];
                if (actor == null) continue;
                GUI.color = previous * new Color(1, 1, 1, toy == hovered ? 1 : .84f);
                GUI.DrawTextureWithTexCoords(ActorRect(scene, Normalized(actor.bounds)), outline, Normalized(actor.uv), true);
            }
            GUI.EndGroup();
            GUI.color = previous;
        }

        int FindAlbumActor(int series, Rect scene, Vector2 pointer, int tolerance)
        {
            var layout = Illustration(series);
            if (layout == null || !scene.Contains(pointer)) return -1;
            var toys = _game.CampaignToys(series);
            for (int i = toys.Length - 1; i >= 0; i--)
            {
                int toy = toys[i];
                if (!_game.HasToy(toy)) continue;
                int slot = EggAlbum.Toys[toy].Slot;
                Rect bounds = ActorRect(scene, Normalized(layout.actors[slot]));
                var target = new Rect(bounds.x - 5, bounds.y - 5, bounds.width + 10, bounds.height + 10);
                if (!(tolerance == 0 ? bounds : target).Contains(pointer)) continue;
                var data = AlbumHighlightData(series);
                byte[] mask = data?.actors[slot]?.hit;
                if (mask == null ? bounds.Contains(pointer) : HitAlbumMask(mask, bounds, pointer, tolerance))
                    return toy;
            }
            return -1;
        }

        static bool HitAlbumMask(byte[] mask, Rect bounds, Vector2 pointer, int tolerance)
        {
            int column = Mathf.FloorToInt((pointer.x - bounds.x) * AlbumHitResolution / bounds.width);
            int row = Mathf.FloorToInt((pointer.y - bounds.y) * AlbumHitResolution / bounds.height);
            int y0 = Mathf.Max(0, row - tolerance), y1 = Mathf.Min(AlbumHitResolution - 1, row + tolerance);
            int x0 = Mathf.Max(0, column - tolerance), x1 = Mathf.Min(AlbumHitResolution - 1, column + tolerance);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int bit = y * AlbumHitResolution + x;
                if ((mask[bit >> 3] & (1 << (bit & 7))) != 0) return true;
            }
            return false;
        }
    }
}

