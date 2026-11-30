using System;
using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faunaria.UI
{
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        GameController _gc;
        readonly List<ScreenBase> _screens = new List<ScreenBase>();
        int _currentScreen;
        bool _showSummary;
        const int TapIndex = 0, DevelopmentIndex = 3, DebugIndex = 4;

        readonly OnboardingOverlay _onboarding = new OnboardingOverlay();
        readonly BirthOverlay _birth = new BirthOverlay();
        readonly SettingsOverlay _settings = new SettingsOverlay();
        readonly QuestOverlay _quests = new QuestOverlay();
        readonly RebirthOverlay _rebirth = new RebirthOverlay();
        readonly EggInventoryOverlay _eggs = new EggInventoryOverlay();
        readonly BookFiltersOverlay _filters = new BookFiltersOverlay();

        ModalBase[] _modals;

        void Awake() { Instance = this; }

        void Start()
        {
            _gc = GameController.Instance;
            _screens.Add(new TapScreen());
            _screens.Add(new MergeScreen());
            _screens.Add(new CollectionScreen());
            _screens.Add(new UpgradeScreen());
            _screens.Add(new DebugScreen());
            _modals = new ModalBase[] { _onboarding, _birth, _settings, _quests, _rebirth, _eggs, _filters };

            _gc.OnChammikBorn += OnChammikBorn;

            // QA-ключ: -tapai-screen N открывает нужный экран сразу после старта.
            // В обычном запуске аргумента нет — всегда главный экран.
            try
            {
                var args = Environment.GetCommandLineArgs();
                for (int a = 0; a + 1 < args.Length; a++)
                    if (args[a] == "-tapai-screen") { int idx; if (int.TryParse(args[a + 1], out idx)) GoTo(idx); break; }
            }
            catch (System.Exception) { /* аргументы опциональны */ }

            int gained = _gc.ClaimOfflineHarvest();
            if (gained > 0)
                UIFx.ShowToast("Офлайн-жатва: яиц Пламени +" + gained, GlyphId.Egg, UITokens.Mint, 3f);
            if (_currentScreen == TapIndex && _gc.Progress.TotalTaps == 0 && !FaunariaSettings.OnboardingDone)
                _onboarding.Open();
        }

        void OnDestroy()
        {
            if (_gc == null) return;
            _gc.OnChammikBorn -= OnChammikBorn;
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.f8Key.wasPressedThisFrame)
            {
                FaunariaSettings.PhonePreview = !FaunariaSettings.PhonePreview;
                UIFx.ShowToast(FaunariaSettings.PhonePreview ? "Превью 9:16 включено" : "Превью 9:16 выключено",
                    GlyphId.Play, UITokens.Mint);
            }

            // DebugScreen не является вкладкой: F9 должен переключать к нему
            // из любого обычного игрового экрана, а не теряться за ранним
            // выходом обработки клавиш.
            if (kb.f9Key.wasPressedThisFrame && !AnyModalOpen())
            {
                _showSummary = false;
                _currentScreen = _currentScreen == DebugIndex ? TapIndex : DebugIndex;
                return;
            }

            if (kb.escapeKey.wasPressedThisFrame)
            {
                var modal = OpenModal();
                if (modal != null) modal.Close();
                else _showSummary = !_showSummary;
                return;
            }

            if (AnyModalOpen() || _showSummary || _gc == null) return;
            if (kb.rKey.wasPressedThisFrame) GoTo(DevelopmentIndex);
            if (_currentScreen != TapIndex) return;
            var elements = _gc.Progress.Tap.UnlockedElements;
            for (int i = 0; i < elements.Count && i < 5; i++)
                if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) _gc.Tap(elements[i]);
        }

        ModalBase OpenModal()
        {
            if (_modals == null) return null;
            foreach (var modal in _modals)
                if (modal.IsOpen) return modal;
            return null;
        }

        bool AnyModalOpen() => OpenModal() != null;

        /// <summary>Перейти на экран по индексу или русскому названию (для кнопок).</summary>
        public static void GoTo(int index)
        {
            if (Instance == null) return;
            if (index < 0 || index >= Instance._screens.Count) return;
            if (Instance._currentScreen != index) Instance._screens[index].ResetScrollPublic();
            Instance._currentScreen = index;
        }

        public static void GoTo(string title)
        {
            if (Instance == null) return;
            for (int i = 0; i < Instance._screens.Count; i++)
                if (Instance._screens[i].Title == title) { GoTo(i); return; }
        }

        public static void OpenSettings() { if (Instance != null) Instance._settings.Open(); }
        public static void OpenHelp() { if (Instance != null) Instance._onboarding.Open(); }
        public static void OpenQuests() { if (Instance != null) Instance._quests.Open(); }
        public static void OpenRebirth() { if (Instance != null) Instance._rebirth.Open(); }
        public static void OpenEggInventory(DropKey? selected, Action<DropKey> choose) =>
            Instance?._eggs.Show(selected, choose, Instance._gc.Progress.Tap.Drops.Count);
        public static void OpenBookFilters(Rarity? rarity, Element? element, int status,
            Action<Rarity?, Element?, int> apply) => Instance?._filters.Show(rarity, element, status, apply);

        void OnChammikBorn(string speciesId) => _birth.Show(speciesId);

        void OnGUI()
        {
            if (_gc == null || _screens.Count == 0) return;

            bool preview = FaunariaSettings.PhonePreview;
            var safe = Layout.SafeRect;
            bool compact = !preview && safe.height < 600f;
            if (preview) UIAnchors.Begin();
            else if (compact) UIAnchors.BeginCompact(safe);

            UIStyles.ApplySkin();

            // Модальный слой блокирует клики по игре и навигации.
            bool modal = AnyModalOpen();
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && !_showSummary && !modal;
            _screens[_currentScreen].Draw(_gc);
            _screens[_currentScreen].DrawOverlay(_gc);
            GUI.enabled = wasEnabled;

            UIFx.DrawFeedback();
            if (_showSummary) DrawSummary();
            OpenModal()?.Draw(_gc);
            if (preview || compact) UIAnchors.End();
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
                var area = UIAnchors.Active ? UIAnchors.LogicalFrame : new Rect(0, 0, Screen.width, Screen.height);
                GUI.color = new Color(0.105f, 0.135f, 0.205f, 0.30f);
                GUI.DrawTexture(area, Texture2D.whiteTexture);
                GUI.color = Color.white;
                UIGfx.Glass(rect, t.Card, Tokens.RadiusCard, t.StrokeStrong, t.Back, true);
                UIGfx.Label(new Rect(rect.x + 26f, rect.y + 22f, rect.width - 52f, 22f), SpacedText("Сводка сессии"), UIStyles.Section, t.Neon);
            }

            float rowY = rect.y + 68f;
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Чаммики", s.Chammiks.ToString());
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Мержи", s.Merges.ToString());
            DrawStatRow(rect.x + 24f, ref rowY, rect.width - 48f, "Яйца", s.Drops.ToString());

            var closeRect = new Rect(rect.x + 24f, rect.yMax - 80f, rect.width - 48f, 52f);
            if (UIStyles.PrimaryButton(closeRect, "Продолжить", UITheme.Root)) _showSummary = false;
        }

        static string SpacedText(string text) => ScreenBase.SpacedPublic(text);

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
