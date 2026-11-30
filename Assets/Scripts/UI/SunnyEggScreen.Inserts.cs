using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Color InsertPaper = Hex("F7E7BD");
        static readonly Color InsertEdge = Hex("C89C60");

        void DrawWorkbenchSlip(Rect bounds, bool ultra, bool titled)
        {
            Panel(new Rect(bounds.x + 2, bounds.y + 4, bounds.width, bounds.height), new Color(.18f, .10f, .06f, .45f), 7);
            Panel(bounds, InsertPaper, 6, InsertEdge);
            Panel(new Rect(bounds.x + bounds.width * .51f, bounds.y + 4, 2, bounds.height - 8), Hex("E0C698"), 1);
            Panel(new Rect(bounds.x + 7, bounds.y + 5, bounds.width - 14, 2), Hex("FFF0CD"), 1);
            if (titled)
            {
                Label(new Rect(bounds.x + 6, bounds.y + 6, bounds.width - 12, bounds.height - 24),
                    _instructionsOpen ? "Свернуть" : "Инструкция", 19, Ink);
                for (int i = 0; i < 3; i++)
                    Panel(new Rect(bounds.x + 22 + i * 36, bounds.yMax - 24, 16, 3), ultra ? Hex("9E6AAB") : InsertEdge, 1.5f);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    Panel(new Rect(bounds.x + 5, bounds.y + 7 + i * bounds.height * .18f,
                        bounds.width * (i == 2 ? .38f : .59f), 1.5f), InsertEdge, 1);
            }
        }

        void DrawWorkbenchInstructions(int toy, bool ultra, int current, int count, bool preparing = false)
        {
            Fill(new Rect(0, 161, W, 539), new Color(.13f, .10f, .04f, .44f));
            var sheet = new Rect(43, 176, 394, 515);
            Plate(sheet, InsertPaper, 15);
            Label(new Rect(61, 190, 358, 38), "Схема сборки", 25, Ink);
            Outline(new Rect(58, 229, 364, 381), Hex("C6A374"), 12, 1);
            int top = preparing ? 301 : 240;
            if (preparing)
            {
                var baseStep = new Rect(68, 240, 344, 53);
                Panel(baseStep, Hex("E1E7BD"), 11, Hex("A9B583"));
                DrawWorkbenchDiagram(toy, ultra, 0, new Rect(83, 245, 76, 43));
                Label(new Rect(167, 246, 225, 40), "Перенеси основу из кучки на коврик", 16, Ink, true, TextAnchor.MiddleLeft);
            }
            float spacing = Mathf.Min(104, (610f - top) / count);
            for (int i = 0; i < count; i++)
            {
                var step = ToyAssembly.StepFor(toy, ultra, i);
                float y = top + i * spacing;
                var line = new Rect(68, y, 344, spacing - 7);
                bool active = !preparing && i == current;
                Panel(line, active ? Hex("E1E7BD") : Hex("F8EDCE"), 11, active ? Hex("A9B583") : InsertEdge);
                Label(new Rect(73, y + 8, 23, spacing - 21), i < current ? "✓" : (i + 1).ToString(), 19, Ink);
                var sample = new Rect(101, y + 6, 44, spacing - 18);
                if (step.Part == 0) Label(sample, WorkbenchGestureSymbol(step.Motion), 25, Ink);
                else DrawWorkbenchPiece(step.Part, WorkbenchInstructionPiece(step.Part, sample));
                Label(new Rect(146, y + 5, 19, spacing - 16), "→", 17, Ink);
                DrawWorkbenchDiagram(toy, ultra, i + 1, new Rect(169, y + 5, 65, spacing - 17));
                Label(new Rect(245, y + 5, 156, (spacing - 10) / 2), WorkbenchInstructionPart(toy, step), 17, Ink, align: TextAnchor.MiddleLeft);
                Label(new Rect(245, y + (spacing - 4) / 2, 156, (spacing - 10) / 2),
                    step.Motion == AssemblyMotion.Turn && _spatialToy == toy ? "Совмести две метки" : WorkbenchInstruction(toy, step.Motion),
                    15, Ink, align: TextAnchor.MiddleLeft);
            }
            if (Button(new Rect(151, 624, 178, 44), "К сборке", true, 19)) _instructionsOpen = false;
        }

        static string WorkbenchGestureSymbol(AssemblyMotion motion) => motion switch
        {
            AssemblyMotion.Paint => "✦",
            AssemblyMotion.Decal => "◆",
            AssemblyMotion.Slide => "↔",
            AssemblyMotion.Start => "▶",
            AssemblyMotion.RouteWire => "↝",
            _ => "↓"
        };

        void DrawWorkbenchDiagram(int toy, bool ultra, int builtSteps, Rect area)
        {
            if ((_workbenchLayout?.parts?.Length ?? 0) < 3) { InspectionArt(area, toy); return; }
            Rect model = FitWorkbenchRect(area, _workbenchLayout.aspect);
            for (int part = 0; part < _workbenchLayout.parts.Length; part++)
            {
                if (part > 0 && !WorkbenchPartState(toy, ultra, builtSteps, part).Fitted) continue;
                DrawWorkbenchPiece(part, ActorRect(model, Normalized(_workbenchLayout.parts[part].bounds)));
            }
        }

        static string WorkbenchInstructionPart(int toy, AssemblyStep step)
        {
            if (step.Part != 0) return ToyAssembly.PartName(toy, step.Part);
            return (EggAlbum.Toys[toy].ModelKey, step.Motion) switch
            {
                ("lanterns-01", AssemblyMotion.Start) => "Выключатель фонаря",
                ("lanterns-02", AssemblyMotion.Slide) => "Задвижка катушки",
                ("lanterns-02", AssemblyMotion.RouteWire) => "Медный провод",
                ("lanterns-03", AssemblyMotion.Press) => "Защёлка тележки",
                ("riverpost-01", AssemblyMotion.Slide) => "Задвижка шлюза",
                ("riverpost-02", AssemblyMotion.Decal) => "Борт лодки",
                ("riverpost-03", AssemblyMotion.Start) => "Пуск крыльев",
                ("riverpost-04", AssemblyMotion.Paint) => "Сигнальная линза",
                ("riverpost-05", AssemblyMotion.Decal) => "Значок почтальона",
                _ => ToyAssembly.PartName(toy, step.Part)
            };
        }

        static string WorkbenchInstruction(int toy, AssemblyMotion motion)
        {
            switch (motion)
            {
                case AssemblyMotion.Insert: return "Вставь в паз";
                case AssemblyMotion.Turn: return "Поверни по часовой ↻";
                case AssemblyMotion.Unfold: return "Разверни вправо →";
                case AssemblyMotion.Slide: return EggAlbum.Toys[toy].ModelKey == "riverpost-01" ? "Подними вверх ↑" : "Сдвинь вправо →";
                case AssemblyMotion.Paint: return "Покрась отмеченную часть";
                case AssemblyMotion.Start: return "Удерживай кнопку запуска";
                case AssemblyMotion.Decal: return "Приклей наклейку";
                case AssemblyMotion.RouteWire: return "Подключи к корпусу";
                case AssemblyMotion.WindKey: return "Оборот по часовой";
                default: return "Нажми на кнопку ↓";
            }
        }

        Rect WorkbenchInstructionPiece(int part, Rect bounds)
        {
            if (_workbenchLayout?.parts == null || part >= _workbenchLayout.parts.Length) return Inset(bounds, 9);
            Vector4 piece = _workbenchLayout.parts[part].bounds;
            return FitWorkbenchRect(bounds, _workbenchLayout.aspect * piece.z / Mathf.Max(.001f, piece.w));
        }

        void DrawCapsuleContents(int toy, Vector2 center, float size)
        {
            LoadWorkbenchParts(toy);
            if (_workbenchParts == null || (_workbenchLayout?.parts?.Length ?? 0) < 3)
            {
                InspectionArt(new Rect(center - Vector2.one * size * .44f, Vector2.one * size * .88f), toy);
                return;
            }

            var paper = new Rect(center.x - size * .38f, center.y - size * .45f, size * .43f, size * .46f);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(-16, paper.center);
            Panel(new Rect(paper.x + 2, paper.y + 4, paper.width, paper.height), new Color(.24f, .12f, .05f, .27f), 4);
            Panel(paper, Hex("FFF0C8"), 4, InsertEdge);
            Outline(Inset(paper, 4), Hex("D8BB85"), 3, 1);
            DrawWorkbenchDiagram(toy, P.PendingUltra, ToyAssembly.StepsFor(toy, P.PendingUltra), Inset(paper, 9));
            GUI.matrix = matrix;

            int count = _workbenchLayout.parts.Length;
            for (int part = count - 1; part >= 0; part--)
            {
                Vector2 at = center + (part == 0 ? new Vector2(.03f,.16f) : part == 1 ? new Vector2(-.29f,.12f) : new Vector2(.29f,-.08f)) * size;
                float span = size * (part == 0 ? .64f : .51f);
                if (part > 0 && count > 3)
                {
                    float angle = (part - 1) * Mathf.PI * 2 / (count - 1);
                    at = center + new Vector2(Mathf.Cos(angle) * .28f, .09f + Mathf.Sin(angle) * .22f) * size;
                    span = size * .32f;
                }
                var area = new Rect(at.x - span / 2, at.y - span / 2, span, span);
                Rect piece = WorkbenchInstructionPiece(part, area);
                GUIUtility.RotateAroundPivot(part == 0 ? -8 : part == 1 ? -20 : 23, at);
                DrawToyShadow(new Rect(piece.x + piece.width * .12f, piece.yMax - 4, piece.width * .76f, 9), new Vector2(.5f, .73f));
                DrawWorkbenchPiece(part, piece);
                GUI.matrix = matrix;
            }
            if (_game.FirstSeriesFind)
            {
                var rolled = new Rect(center.x + size * .06f, center.y - size * .40f, size * .45f, size * .10f);
                GUIUtility.RotateAroundPivot(19, rolled.center);
                Panel(rolled, InsertPaper, 7, InsertEdge);
                Panel(new Rect(rolled.x + 3, rolled.y + 2, rolled.width - 7, 3), Hex("FFF5D9"), 1.5f);
                Panel(new Rect(rolled.center.x - 4, rolled.y - 1, 8, rolled.height + 2), Coral, 2);
                GUI.matrix = matrix;
            }
        }
    }
}

