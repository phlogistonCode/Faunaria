using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        EggGame _campaignBeforePractice;
        bool _debugAssemblyPicker;
        int _practiceSeries;
        bool PracticingAssembly => _campaignBeforePractice != null;

        static int PracticeSeriesCount => EggAlbum.TutorialSeries.Length + EggAlbum.Series.Length + 1;

        static AlbumSeries PracticeSeries(int index)
        {
            if (index < EggAlbum.TutorialSeries.Length) return EggAlbum.TutorialSeries[index];
            return EggAlbum.GetSeries(index - EggAlbum.TutorialSeries.Length);
        }

        void DrawAssemblyPicker()
        {
            Plate(new Rect(16, 35, 448, 830), Cream, 28);
            Label(new Rect(36, 53, 280, 45), "Проверка сборки", 28, Ink, align: TextAnchor.MiddleLeft);
            if (Button(new Rect(321, 57, 120, 38), "Назад", false, 17)) { _debugAssemblyPicker = false; return; }
            Label(new Rect(36, 110, 404, 34), "Выбери игрушку для пробной сборки", 18, Muted);
            if (Button(new Rect(38, 161, 45, 46), "‹", false, 25))
                _practiceSeries = (_practiceSeries + PracticeSeriesCount - 1) % PracticeSeriesCount;
            if (Button(new Rect(397, 161, 45, 46), "›", false, 25))
                _practiceSeries = (_practiceSeries + 1) % PracticeSeriesCount;
            var series = PracticeSeries(_practiceSeries);
            Panel(new Rect(92, 161, 296, 46), Paper, 15);
            Label(new Rect(98, 163, 284, 42), series.Name, 21, Ink);
            for (int slot = 0; slot < series.Toys.Length; slot++)
            {
                int toy = series.Toys[slot];
                var row = new Rect(38, 228 + slot * 51, 404, 45);
                Panel(row, Paper, 12);
                InspectionArt(new Rect(row.x + 8, row.y + 4, 38, 37), toy);
                Label(new Rect(row.x + 54, row.y, 239, row.height), EggGame.ToyNames[toy], 19, Ink, align: TextAnchor.MiddleLeft);
                if (Button(new Rect(row.xMax - 99, row.y + 6, 91, 33), "Собрать", true, 15))
                {
                    BeginAssemblyPractice(toy);
                    return;
                }
            }
        }

        void BeginAssemblyPractice(int toy)
        {
            if (_dirty) Save();
            CloseToyViewer();
            CancelWorkbenchGesture();
            _campaignBeforePractice = _game;
            _game = new EggGame(new EggProgress
            {
                CampaignVersion = 2, EconomyVersion = 1, AlbumVersion = 2, EggChainMigrated = true,
                AssemblyRecipeVersion = ToyAssembly.RecipeVersion,
                PreferToyModels = true, ToyViewConfigured = true,
                PendingToy = toy, PendingEggType = EggAlbum.ForToy(EggAlbum.Toys[toy]).EggType,
                PendingNew = true, PendingUnwrapStage = UnwrapStage.Assembly,
                Found = { toy }
            });
            BeginWorkbench();
        }

        void EndAssemblyPractice()
        {
            CancelWorkbenchGesture();
            CloseToyViewer();
            _game = _campaignBeforePractice;
            _campaignBeforePractice = null;
            BeginWorkbench();
        }

        void DrawAssemblyPractice()
        {
            if (_game.Unwrapping == UnwrapStage.Assembly) DrawWorkbench();
            else if (Now - _workbenchFinishedAt < CapsuleRevealDuration) DrawWorkbench(finished: true);
            else DrawToyViewer(P.PendingToy, true);
            if (Button(new Rect(154, 851, 172, 35), "Выйти · F9", false, 16)) EndAssemblyPractice();
        }
    }
}
