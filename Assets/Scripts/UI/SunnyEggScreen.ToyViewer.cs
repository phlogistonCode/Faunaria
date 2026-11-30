using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect ToyViewport = new Rect(38, 174, 404, 385);
        ToyPreviewStage _toyPreview;
        float _viewerYaw = 28, _viewerPitch = 14;
        float _rewardRevealAt = -10;
        int _viewerDrag;
        bool _viewerShowingModel;

        void ResetToyViewer()
        {
            if (_viewerDrag != 0) _releasePointer = true;
            _viewerDrag = 0;
            _viewerYaw = 28;
            _viewerPitch = 14;
            _viewerShowingModel = false;
        }

        void CloseToyViewer()
        {
            ResetToyViewer();
            _toyPreview?.Dispose();
            _toyPreview = null;
        }

        void DrawToyViewer(int toy, bool reward)
        {
            var item = EggAlbum.Toys[toy];
            var series = EggAlbum.ForToy(item);
            bool variant = reward ? P.PendingUltra : _game.HasUltra(toy);
            string rarity = variant ? "Ультраредкая копия" : item.Rare ? "Редкая игрушка" : "Обычная игрушка";
            Plate(new Rect(16, 66, 448, 770), Cream, 30);
            Label(new Rect(35, 84, 410, 54), item.Name, 32, Ink);
            Label(new Rect(36, 138, 408, 29), $"{series.Name} · {rarity}", 18, RarityInk(toy));
            HandleToyViewport();
            DrawToyViewport(toy);
            if (variant) DrawUltraMark(new Rect(393, 189, 33, 33));
            if (_viewerShowingModel || P.PreferToyModels)
            {
                var mode = new Rect(49, 516, 177, 30);
                Panel(mode, Cream, 12);
                Label(mode, _viewerShowingModel ? "Потяни, чтобы повернуть" : "2D · модель ещё не готова", 13, Ink);
            }

            var story = new Rect(40, 569, 400, 65);
            Label(Inset(story, 4), AlbumStories.Description(toy), 20, Ink, true);
            var detail = new Rect(40, 641, 400, 98);
            Panel(detail, Hex("F1E0C7"), 21);
            int repeats = _game.RepeatCount(toy);
            string note = $"Найдено повторов · {repeats}\nДоступно к обмену · {_game.TradableRepeats(toy)}";
            if (reward && P.PendingSeries) note = $"Серия собрана!\n{_game.SeriesMilestone(item.Series)}";
            if (reward && P.PendingSticker)
            {
                Label(new Rect(54, 647, 372, 55), note, 17, Ink, true);
                Panel(new Rect(90, 705, 300, 25), Hex("F9D995"), 12);
                Label(new Rect(92, 704, 296, 27), "В капсуле был пакетик со стикером", 15, Ink);
            }
            else Label(new Rect(54, 651, 372, 77), note, 19, Ink, true);
            string button = reward ? PracticingAssembly ? "К списку игрушек" : "В коллекцию" : "Назад к коллекции";
            if (!Button(new Rect(57, 756, 366, 56), button, reward, 24)) return;
            CloseToyViewer();
            if (reward) FinishReward(toy);
            else _inspection = -1;
        }

        void DrawToyViewport(int toy)
        {
            if (Event.current.type != EventType.Repaint) return;
            var item = EggAlbum.Toys[toy];
            var series = EggAlbum.ForToy(item);
            GUI.BeginGroup(ToyViewport);
            var view = new Rect(Vector2.zero, ToyViewport.size);
            Fill(view, Hex("F4E5CC"));
            Color color = GUI.color;
            GUI.color *= new Color(1, 1, 1, .55f);
            string backdrop = series.Art == "bakery" || item.IsTutorialToy
                ? IllustrationAsset(item.Series) + "-empty" : "Album/" + series.Art + "-story";
            Image(view, backdrop, ScaleMode.ScaleAndCrop);
            GUI.color = color;
            Fill(view, new Color(.14f, .12f, .18f, .24f));

            Texture model = null;
            if (P.PreferToyModels)
            {
                _toyPreview ??= new ToyPreviewStage();
                model = _toyPreview.Render(item.ModelKey, _viewerYaw, _viewerPitch, 1);
            }
            _viewerShowingModel = model != null;
            if (_viewerShowingModel)
            {
                GUI.DrawTexture(view, model, ScaleMode.ScaleToFit, true);
            }
            else
            {
                const float size = 313;
                Vector2 center = view.center;
                center.y -= 11 + Mathf.Sin(Now * 1.7f) * 2.4f;
                DrawToyShadow(new Rect(center.x - 101, view.height - 65, 202, 23), new Vector2(.5f, .76f));
                InspectionArt(new Rect(center.x - size / 2, center.y - size / 2, size, size), toy);
            }
            GUI.EndGroup();
        }

        void HandleToyViewport()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            if (_viewerShowingModel && input.type == EventType.MouseDown &&
                input.button == 0 && GUIUtility.hotControl == 0 && ToyViewport.Contains(input.mousePosition))
            {
                _viewerDrag = GUIUtility.hotControl = control;
                input.Use();
            }
            else if (_viewerDrag == control && GUIUtility.hotControl == control && input.type == EventType.MouseDrag)
            {
                _viewerYaw -= input.delta.x * .55f;
                _viewerPitch = Mathf.Clamp(_viewerPitch + input.delta.y * .55f, -60, 60);
                input.Use();
            }
            else if (_viewerDrag == control && GUIUtility.hotControl == control && input.type == EventType.MouseUp && input.button == 0)
            {
                _viewerDrag = GUIUtility.hotControl = 0;
                input.Use();
            }
        }

        void FinishReward(int toy)
        {
            if (PracticingAssembly) { EndAssemblyPractice(); return; }
            bool opensBranches = !P.LegacyCampaign && P.PendingSeries && EggGame.SeriesOf(toy) == 1 && _game.WorkshopUnlocked;
            _game.FinishOpening();
            if (_basket.Tier != _game.BasketTier) UpdateBasketTier();
            Save();
            GoTo(2);
            int series = EggGame.SeriesOf(toy);
            ShowAlbumSeries(series == EggAlbum.ArchivedDeepIndex ? 1 : series);
            if (_game.AlbumInsertSeries >= 0) BeginAlbumInsert();
            if (opensBranches) Toast("В мастерской появилась новая оснастка");
        }
    }
}
