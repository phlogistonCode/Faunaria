// Фаунария — UI-движок дизайн-системы: тёплые токены, время/анимации,
// обратная связь (ripple/burst/toast/shake), настройки и ежедневная награда.
// Не меняет игровую логику: только читает PlayerPrefs и рисует поверх экранов.
using System;
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    /// <summary>Compatibility tokens for overlays and feedback; colours follow Tapai.</summary>
    public static class UITokens
    {
        public static readonly Color Cream = TapaiPalette.Page;
        public static readonly Color CreamDeep = TapaiPalette.PageDeep;
        public static readonly Color Sand = TapaiPalette.Track;
        public static readonly Color Ink = TapaiPalette.Ink;
        public static readonly Color InkDim = TapaiPalette.InkSoft;
        public static readonly Color InkMute = TapaiPalette.InkMute;
        public static readonly Color Gold = TapaiPalette.Gold;
        public static readonly Color GoldSoft = TapaiPalette.GoldSoft;
        public static readonly Color GoldInk = TapaiPalette.CtaInk;
        public static readonly Color Mint = TapaiPalette.Teal;
        public static readonly Color MintSoft = TapaiPalette.TealLight;
        public static readonly Color Coral = TapaiPalette.Coral;
        public static readonly Color Leaf = TapaiPalette.Hex("#12745D");
        public static readonly Color Clay = TapaiPalette.Hex("#AE3936");
        public static readonly Color Line = TapaiPalette.Line;

        /// <summary>Минимальная тач-зона: 48dp Android / 44pt iOS.</summary>
        public const float Hit = 48f;
        public const float HitMin = 44f;
        public const float Gap = 8f;
        public const float RadiusCard = 26f;
        public const float RadiusInner = 18f;
        public const float RadiusPill = 999f;

        public static Color Fade(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }

    /// <summary>Общие длительности и easing. Reduced Motion обнуляет всё движение.</summary>
    public static class UIMotion
    {
        public const float DurTap = 0.14f;
        public const float DurRipple = 0.32f;
        public const float DurFloat = 0.70f;
        public const float DurMerge = 0.26f;
        public const float DurReward = 0.42f;
        public const float DurBirth = 0.52f;
        public const float DurError = 0.18f;
        public const float DurToast = 0.35f;
        public const float DurConfetti = 0.90f;

        public static float Now => Time.realtimeSinceStartup;

        public static float EaseOut(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t);
        }

        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.70158f;
            float p = t - 1f;
            return 1f + (c + 1f) * p * p * p + c * p * p;
        }

        /// <summary>Прогресс 0..1 анимации, стартовавшей в at; 0 если выключена.</summary>
        public static float Phase(float at, float duration)
        {
            if (FaunariaSettings.ReducedMotion) return at <= 0f ? 0f : 1f;
            if (duration <= 0f) return 1f;
            return Mathf.Clamp01((Now - at) / duration);
        }

        public static float ScaleFor(float at, float duration)
        {
            if (FaunariaSettings.ReducedMotion) return 1f;
            return EaseOutBack(Phase(at, duration));
        }
    }

    /// <summary>Настройки игрока: отдельный PlayerPrefs-ключ, не трогает игровой сейв.</summary>
    public static class FaunariaSettings
    {
        const string Key = "faunaria_settings";

        [Serializable]
        class Data
        {
            public bool sound = true;
            public bool haptics = true;
            public bool reducedMotion = false;
            public bool phonePreview = false;
            public bool onboardingDone = false;
            public bool richIcons = true;
        }

        static Data _data;
        static Data State
        {
            get
            {
                if (_data == null)
                {
                    _data = new Data();
                    try
                    {
                        if (PlayerPrefs.HasKey(Key))
                        {
                            var loaded = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key));
                            if (loaded != null) _data = loaded;
                        }
                    }
                    catch { /* битые настройки — значения по умолчанию */ }
                }
                return _data;
            }
        }

        static void Persist()
        {
            try
            {
                PlayerPrefs.SetString(Key, JsonUtility.ToJson(State));
                PlayerPrefs.Save();
            }
            catch (System.Exception) { /* реестр недоступен — настройки живут в RAM */ }
        }

        public static bool Sound { get => State.sound; set { State.sound = value; Persist(); } }
        public static bool Haptics { get => State.haptics; set { State.haptics = value; Persist(); } }
        public static bool ReducedMotion { get => State.reducedMotion; set { State.reducedMotion = value; Persist(); } }
        public static bool PhonePreview { get => State.phonePreview; set { State.phonePreview = value; Persist(); } }
        public static bool OnboardingDone { get => State.onboardingDone; set { State.onboardingDone = value; Persist(); } }

        /// <summary>Объёмные rich-иконки вместо контурных (Assets/Art/Icons).</summary>
        public static bool RichIcons
        {
            get => State.richIcons;
            set
            {
                if (State.richIcons == value) return;
                State.richIcons = value;
                Persist();
                UIIconLoader.ClearCache();
            }
        }

        public static void PlayHaptic()
        {
            if (!Haptics) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }

    /// <summary>Слой обратной связи: тосты, ripple, burst, конфетти, shake, «+N».</summary>
    public static class UIFx
    {
        sealed class Ripple
        {
            public Vector2 Center;
            public float At;
            public Color Color;
        }
        sealed class FloatText
        {
            public Vector2 At;
            public float Start;
            public string Text;
            public Color Color;
        }
        sealed class Burst
        {
            public Vector2 Center;
            public float At;
            public Color Color;
        }
        sealed class Toast
        {
            public string Text;
            public GlyphId Icon;
            public Color Accent;
            public float Start;
            public float Life;
        }

        static readonly List<Ripple> _ripples = new List<Ripple>();
        static readonly List<FloatText> _floats = new List<FloatText>();
        static readonly List<Burst> _bursts = new List<Burst>();
        static readonly List<Toast> _toasts = new List<Toast>();
        static float _confettiAt = -10f;
        static Color _confettiColor = UITokens.Gold;
        static float _shakeAt = -10f;
        static float _shakeAmount;

        public static void TapFeedback(Vector2 center, Color color, string gain = "+1")
        {
            _ripples.Add(new Ripple { Center = center, At = UIMotion.Now, Color = color });
            _floats.Add(new FloatText { At = center, Start = UIMotion.Now, Text = gain, Color = color });
            FaunariaSettings.PlayHaptic();
        }

        public static void MergeFeedback(Vector2 center, Color color)
        {
            _bursts.Add(new Burst { Center = center, At = UIMotion.Now, Color = color });
            _floats.Add(new FloatText { At = center, Start = UIMotion.Now, Text = "+1 тир", Color = UITokens.Leaf });
            FaunariaSettings.PlayHaptic();
        }

        public static void RewardFeedback(Color color)
        {
            _confettiAt = UIMotion.Now;
            _confettiColor = color;
            FaunariaSettings.PlayHaptic();
        }

        public static void ErrorFeedback()
        {
            _shakeAt = UIMotion.Now;
            _shakeAmount = 4f;
        }

        public static void ShowToast(string text, GlyphId icon = GlyphId.Info, Color? accent = null, float life = 2.4f)
        {
            _toasts.Add(new Toast
            {
                Text = text, Icon = icon, Accent = accent ?? UITokens.Mint,
                Start = UIMotion.Now, Life = life,
            });
            if (_toasts.Count > 3) _toasts.RemoveAt(0);
        }

        /// <summary>Смещение по X для ошибки (применять к rect через new Rect(...)).</summary>
        public static float ShakeOffset
        {
            get
            {
                if (FaunariaSettings.ReducedMotion) return 0f;
                float p = UIMotion.Phase(_shakeAt, UIMotion.DurError);
                if (p >= 1f) return 0f;
                return Mathf.Sin(p * Mathf.PI * 6f) * _shakeAmount * (1f - p);
            }
        }

        public static bool Shaking => !FaunariaSettings.ReducedMotion && UIMotion.Phase(_shakeAt, UIMotion.DurError) < 1f;

        /// <summary>Рисуется последним поверх всех экранов и модалок (кроме scrim).</summary>
        public static void DrawFeedback()
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            var t = UITheme.Root;
            float now = UIMotion.Now;

            // Ripple: кольцо от точки тапа.
            for (int i = _ripples.Count - 1; i >= 0; i--)
            {
                var r = _ripples[i];
                float p = UIMotion.Phase(r.At, UIMotion.DurRipple);
                if (p >= 1f) { _ripples.RemoveAt(i); continue; }
                float radius = UIMotion.EaseOut(p) * 60f;
                var rect = new Rect(r.Center.x - radius, r.Center.y - radius, radius * 2f, radius * 2f);
                GUI.color = UITokens.Fade(r.Color, (1f - p) * 0.35f);
                GUI.DrawTexture(rect, UIGfx.Halo(), ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
            }

            // Burst: 8 лучей + halo вокруг результата мержа.
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                var b = _bursts[i];
                float p = UIMotion.Phase(b.At, UIMotion.DurMerge);
                if (p >= 1f) { _bursts.RemoveAt(i); continue; }
                float e = UIMotion.EaseOut(p);
                var halo = new Rect(b.Center.x - 44f * e, b.Center.y - 44f * e, 88f * e, 88f * e);
                GUI.color = UITokens.Fade(b.Color, (1f - p) * 0.45f);
                GUI.DrawTexture(halo, UIGfx.Halo(), ScaleMode.StretchToFill, true);
                GUI.color = Color.white;
                for (int k = 0; k < 8; k++)
                {
                    float a = k * Mathf.PI * 0.25f;
                    float d = 18f + e * 38f;
                    var dot = new Rect(b.Center.x + Mathf.Cos(a) * d - 3f, b.Center.y + Mathf.Sin(a) * d - 3f, 6f, 6f);
                    UIGfx.Panel(dot, UITokens.Fade(b.Color, 1f - p), 3f);
                }
            }

            // Конфетти: 12 частиц, детерминированные углы (без Random в Repaint).
            float cp = UIMotion.Phase(_confettiAt, UIMotion.DurConfetti);
            if (cp > 0f && cp < 1f && !FaunariaSettings.ReducedMotion)
            {
                var safe = Layout.SafeRect;
                for (int k = 0; k < 12; k++)
                {
                    float seed = k * 0.6180339887f;
                    float x = safe.x + 20f + (seed - (int)seed) * Mathf.Max(1f, safe.width - 40f);
                    float y = safe.y + 90f + UIMotion.EaseOut(cp) * (safe.height * 0.42f) + (k % 3) * 24f;
                    var dot = new Rect(x, y, 7f, 11f);
                    UIGfx.Panel(dot, UITokens.Fade(k % 2 == 0 ? _confettiColor : UITokens.Coral, (1f - cp) * 0.9f), 3f);
                }
            }

            // Всплывающие «+1» / «+1 тир».
            for (int i = _floats.Count - 1; i >= 0; i--)
            {
                var f = _floats[i];
                float p = UIMotion.Phase(f.Start, UIMotion.DurFloat);
                if (p >= 1f) { _floats.RemoveAt(i); continue; }
                float dy = FaunariaSettings.ReducedMotion ? 0f : -UIMotion.EaseOut(p) * 44f;
                var rect = new Rect(f.At.x - 42f, f.At.y - 40f + dy, 84f, 26f);
                GUI.color = UITokens.Fade(f.Color, 1f - p * p);
                UIGfx.Label(rect, f.Text, UIStyles.MiniBold, f.Color, TextAnchor.MiddleCenter);
                GUI.color = Color.white;
            }

            // Тосты: снизу над навигацией, не перекрывают CTA.
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var toast = _toasts[i];
                float age = now - toast.Start;
                if (age > toast.Life) { _toasts.RemoveAt(i); continue; }
                float fadeIn = Mathf.Clamp01(age / UIMotion.DurToast);
                float fadeOut = Mathf.Clamp01((toast.Life - age) / 0.4f);
                float a = FaunariaSettings.ReducedMotion ? 1f : Mathf.Min(fadeIn, fadeOut);
                float w = Mathf.Min(360f, Mathf.Max(0f, Layout.SafeRect.width - 40f));
                float stackY = Layout.SafeRect.yMax - Layout.NavReserve - 66f - i * 62f;
                var rect = new Rect(Layout.SafeRect.x + (Layout.SafeRect.width - w) * 0.5f, stackY, w, 56f);
                GUI.color = new Color(1f, 1f, 1f, a);
                UIGfx.Glass(rect, UITokens.Cream, rect.height * 0.5f, UITokens.Fade(toast.Accent, 0.45f), t.Back);
                UIGfx.Glyph(new Rect(rect.x + 16f, rect.center.y - Tokens.IconSm * 0.5f, Tokens.IconSm, Tokens.IconSm), toast.Accent, toast.Icon);
                UIGfx.Label(new Rect(rect.x + 44f, rect.y, rect.width - 58f, rect.height), toast.Text, UIStyles.MiniLabel, t.Text, TextAnchor.MiddleLeft);
                GUI.color = Color.white;
            }
        }

        /// <summary>Расширить визуально маленькую иконку до тач-зоны ≥44.</summary>
        public static Rect HitRect(Rect visual, float min = UITokens.HitMin)
        {
            if (visual.width >= min && visual.height >= min) return visual;
            float w = Mathf.Max(visual.width, min), h = Mathf.Max(visual.height, min);
            return new Rect(visual.center.x - w * 0.5f, visual.center.y - h * 0.5f, w, h);
        }

        /// <summary>Честный cooldown-индикатор: дуга + текст, без «успей за N».</summary>
        public static void CooldownRing(Rect rect, float progress01, Color color, string caption)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            UIGfx.Panel(rect, UITokens.Sand, rect.height * 0.5f, UITokens.Line, 1f);
            float p = Mathf.Clamp01(progress01);
            int segments = 28;
            float r = rect.width * 0.42f;
            var c = rect.center;
            for (int i = 0; i < segments; i++)
            {
                if (i / (float)segments > p) break;
                float a = -i / (float)segments * Mathf.PI * 2f + Mathf.PI * 0.5f;
                var dot = new Rect(c.x + Mathf.Cos(a) * r - 2f, c.y - Mathf.Sin(a) * r - 2f, 4f, 4f);
                UIGfx.Panel(dot, color, 2f);
            }
            UIGfx.Glyph(new Rect(c.x - Tokens.IconSm * 0.5f, c.y - Tokens.IconSm * 0.5f, Tokens.IconSm, Tokens.IconSm), color, GlyphId.Clock);
            UIGfx.Label(new Rect(rect.x, rect.yMax + 4f, rect.width, 18f), caption, UIStyles.MicroLabel, UITheme.Root.TextMute, TextAnchor.MiddleCenter);
        }
    }

    /// <summary>9:16-превью на десктопе: GUI.matrix масштабирует и координаты мыши.</summary>
    public static class UIAnchors
    {
        public const float DesignWidth = 360f;
        public const float DesignHeight = 640f;

        static Matrix4x4 _saved;
        static bool _active;
        static Vector2 _origin;
        static float _scale = 1f;

        public static bool Active => _active;
        public static float Scale => _scale;
        public static Vector2 Origin => _origin;

        /// <summary>Рамка «телефона» в координатах IMGUI. Вне превью — весь экран.</summary>
        public static Rect Frame => _active
            ? new Rect(_origin.x, _origin.y, DesignWidth * _scale, DesignHeight * _scale)
            : new Rect(0f, 0f, Screen.width, Screen.height);

        /// <summary>Логическая (дизайн-) рамка: SafeRect в превью = 360×640.</summary>
        public static Rect LogicalFrame => _active
            ? new Rect(0f, 0f, DesignWidth, DesignHeight)
            : new Rect(0f, 0f, Screen.width, Screen.height);

        public static void Begin()
        {
            _active = true;
            _scale = Mathf.Min(Screen.height * 0.94f / DesignHeight, Screen.width * 0.94f / DesignWidth);
            _origin = new Vector2(
                Mathf.Round((Screen.width - DesignWidth * _scale) * 0.5f),
                Mathf.Round((Screen.height - DesignHeight * _scale) * 0.5f));

            // Фон «стола» за рамкой телефона (рисуется до матрицы).
            var savedColor = GUI.color;
            GUI.color = new Color(0.91f, 0.89f, 0.86f, 1f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = savedColor;

            _saved = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(_origin.x, _origin.y, 0f), Quaternion.identity, new Vector3(_scale, _scale, 1f));
        }

        /// <summary>Fit the existing portrait layout into a short safe area without overlapping controls.</summary>
        public static void BeginCompact(Rect safe)
        {
            _active = true;
            _scale = Mathf.Max(0.001f, Mathf.Min(safe.width / DesignWidth, safe.height / DesignHeight));
            _origin = new Vector2(safe.x + (safe.width - DesignWidth * _scale) * 0.5f,
                safe.y + (safe.height - DesignHeight * _scale) * 0.5f);
            var savedColor = GUI.color;
            GUI.color = TapaiPalette.Page;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = savedColor;
            _saved = GUI.matrix;
            GUI.matrix = _saved * Matrix4x4.TRS(new Vector3(_origin.x, _origin.y, 0f),
                Quaternion.identity, new Vector3(_scale, _scale, 1f));
        }

        public static void End()
        {
            GUI.matrix = _saved;
            _active = false;
        }
    }
}
