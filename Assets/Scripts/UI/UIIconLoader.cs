// Фаунария — загрузчик rich-иконок из Assets/Art/Icons.
//
// Два источника, потому что проект уже имеет собранный билд:
//   1) Resources.Load<Texture2D>("Icons/<id>")  — нормальный путь для редактора
//      и будущих сборок (Unity положит PNG в resources.assets).
//   2) StreamingAssets/Icons/<id>.png           — для уже собранного
//      Builds/Faunaria.exe, у которого resources.assets заморожен.
//
// Если файл не найден или rich-иконки выключены, вызывающий код рисует
// проверенный SDF-контур (UIGfx.GlyphTexture) — игра никогда не остаётся
// без иконки. Кэш по GlyphId, сброс при переключении настройки.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Faunaria.UI
{
    public static class UIIconLoader
    {
        static readonly Dictionary<GlyphId, Texture2D> Cache = new Dictionary<GlyphId, Texture2D>();
        static readonly HashSet<GlyphId> Missing = new HashSet<GlyphId>();
        static bool _streamingChecked;
        static string _streamingDir;

        /// <summary>Имена файлов в Assets/Art/Icons/png/128 ( manifest.json ).</summary>
        static string FileNameOf(GlyphId id)
        {
            switch (id)
            {
                case GlyphId.Flame: return "flame";
                case GlyphId.Water: return "water";
                case GlyphId.Wind: return "wind";
                case GlyphId.Stone: return "stone";
                case GlyphId.Spark: return "spark";
                case GlyphId.Hybrid: return "hybrid";
                case GlyphId.Drop: return "drop";
                case GlyphId.Egg: return "egg";
                case GlyphId.Chammik: return "chammik";
                case GlyphId.Pinnacle: return "pinnacle";
                case GlyphId.Tap: return "tap";
                case GlyphId.Blueprint: return "blueprint";
                case GlyphId.Book: return "book";
                case GlyphId.Rebirth: return "rebirth";
                case GlyphId.Sliders: return "sliders";
                case GlyphId.Info: return "info";
                case GlyphId.Lock: return "lock";
                case GlyphId.Check: return "check";
                case GlyphId.Warning: return "warning";
                case GlyphId.Reset: return "reset";
                case GlyphId.Gift: return "gift";
                case GlyphId.Gear: return "gear";
                case GlyphId.Close: return "close";
                case GlyphId.ChevronRight: return "chevronRight";
                case GlyphId.Sparkle: return "sparkle";
                case GlyphId.Sound: return "sound";
                case GlyphId.Vibration: return "vibration";
                case GlyphId.Motion: return "motion";
                case GlyphId.Calendar: return "calendar";
                case GlyphId.Clock: return "clock";
                case GlyphId.Coin: return "coin";
                case GlyphId.Heart: return "heart";
                case GlyphId.ArrowRight: return "arrowRight";
                case GlyphId.Plus: return "plus";
                case GlyphId.Trophy: return "trophy";
                case GlyphId.Play: return "play";
                case GlyphId.Upgrade: return "upgrade";
                default: return null;
            }
        }

        /// <summary>Rich-иконка есть в наличии и включена настройкой?.Null → контур.</summary>
        public static Texture2D Get(GlyphId id)
        {
            if (!FaunariaSettings.RichIcons || id == GlyphId.None) return null;
            if (Cache.TryGetValue(id, out var cached) && cached != null) return cached;
            if (Missing.Contains(id)) return null;

            string name = FileNameOf(id);
            if (name == null) { Missing.Add(id); return null; }

            Texture2D tex = null;
            // 1) Нормальный Unity-путь.
            try { tex = Resources.Load<Texture2D>("Icons/" + name); }
            catch (Exception e) { Debug.LogWarning("Фаунария: Resources.Load иконки " + name + " — " + e.Message); }

            // 2) Уже собранный билд: PNG лежат рядом с exe в StreamingAssets.
            if (tex == null) tex = LoadFromStreamingAssets(name);

            if (tex == null)
            {
                Missing.Add(id);
                return null;
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            Cache[id] = tex;
            return tex;
        }

        static Texture2D LoadFromStreamingAssets(string name)
        {
            if (!_streamingChecked)
            {
                _streamingChecked = true;
                try { _streamingDir = Path.Combine(Application.streamingAssetsPath, "Icons"); }
                catch (Exception) { _streamingDir = null; }
            }
            if (string.IsNullOrEmpty(_streamingDir)) return null;
            string file = Path.Combine(_streamingDir, name + ".png");
            try
            {
                if (!File.Exists(file)) return null;
                byte[] bytes = File.ReadAllBytes(file);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                if (!tex.LoadImage(bytes))
                {
                    UnityEngine.Object.Destroy(tex);
                    return null;
                }
                tex.name = "Icon_" + name;
                return tex;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Фаунария: не удалось прочитать иконку " + file + " — " + e.Message);
                return null;
            }
        }

        /// <summary>Сбросить кэш при переключении настройки (вызывает SettingsOverlay).</summary>
        public static void ClearCache()
        {
            Cache.Clear();
            Missing.Clear();
            _streamingChecked = false;
            _streamingDir = null;
        }

        /// <summary>Сколько rich-иконок реально загружено — для диагностики.</summary>
        public static int LoadedCount => Cache.Count;
    }
}
