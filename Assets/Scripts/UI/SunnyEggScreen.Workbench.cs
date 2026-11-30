using System.IO;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float CapsuleAssemblyHandoff = .34f;
        const float PartsArrivalDuration = .29f;
        static readonly Rect WorkbenchViewport = new Rect(0, 0, W, H);
        static readonly Rect WorkbenchModel = new Rect(115, 251, 250, 285);
        static readonly Rect[] WorkbenchBins =
        {
            Rect.zero, new Rect(51, 561, 172, 124), new Rect(257, 561, 172, 124)
        };
        static readonly Rect WorkbenchSlip = new Rect(51, 710, 154, 80);
        static readonly Rect PartsPile = new Rect(72, 551, 336, 134);

        [System.Serializable]
        sealed class WorkbenchLayout
        {
            public float aspect = 1;
            public WorkbenchPiece[] parts = null;
        }

        [System.Serializable]
        sealed class WorkbenchPiece
        {
            public Vector4 bounds = default;
            public Vector4 uv = default;
        }

        WorkbenchLayout _workbenchLayout;
        Texture2D _workbenchParts;
        int _workbenchToy = -1, _workbenchControl;
        int _workbenchHeld;
        float _workbenchEnteredAt = -10, _workbenchFinishedAt = -10, _workbenchClickAt = -10;
        float _workbenchMotion, _workbenchAngle, _workbenchPressedAt;
        bool _instructionsOpen, _workbench3D;
        readonly Rect[] _partSeats = new Rect[3];
        readonly ToyPartPose[] _partPoses = new ToyPartPose[3];
        Vector2 _workbenchPointer, _workbenchPress;

        bool GuidedAssembly(int toy) => !P.TutorialDismissed && !P.PendingUltra &&
            toy == _game.CampaignToys(0)[0];

        Vector2 LoosePartCenter(int toy, int part)
        {
            if (GuidedAssembly(toy)) return WorkbenchBins[part].center + Vector2.up * 9;
            if (ToyAssembly.IsWireBug(toy)) return part == 1 ? new Vector2(304, 607) : new Vector2(174, 610);
            int order = (toy & 1) == 0 ? part : 3 - part;
            return order == 1 ? new Vector2(174, 610 + toy % 3 * 5) : new Vector2(304, 626 - toy % 3 * 5);
        }

        static float LoosePartAngle(int toy, int part) => part == 1 ? -16 - toy % 3 * 7 : 15 + toy % 4 * 5;

        void BeginWorkbench()
        {
            _instructionsOpen = false;
            NewSpatialOpening();
            CancelBaseSetup();
            _workbenchEnteredAt = Now;
            _workbenchFinishedAt = _workbenchClickAt = -10;
        }

        void CancelWorkbenchGesture()
        {
            ResetSpatialInput();
            CancelBaseSetup();
            if (_workbenchControl != 0) _releasePointer = true;
            _workbenchControl = 0;
            _workbenchHeld = 0;
            _workbenchMotion = 0;
        }

        void LoadWorkbenchParts(int toy)
        {
            if (_workbenchToy == toy) return;
            _workbenchToy = toy;
            string key = "Assembly/Parts/" + EggAlbum.Toys[toy].ModelKey;
            _workbenchParts = Art(key);
            var layout = Resources.Load<TextAsset>("Sunny/" + key);
            string data = layout != null ? layout.text : null;
            if (data == null)
            {
                string file = Path.Combine(Application.streamingAssetsPath, "Sunny", key + ".json");
                if (File.Exists(file)) data = File.ReadAllText(file);
            }
            _workbenchLayout = data == null ? null : JsonUtility.FromJson<WorkbenchLayout>(data);
        }

        void DrawWorkbench(bool finished = false)
        {
            int toy = P.PendingToy;
            LoadWorkbenchParts(toy);
            bool ultra = P.PendingUltra;
            bool wireBug = ToyAssembly.IsWireBug(toy);
            bool redesigned = ToyAssembly.TryMechanism(toy, out var mechanism);
            bool needsBase = !finished && !wireBug && !redesigned && !GuidedAssembly(toy) && !P.PendingAssemblyBase && P.PendingUnwrapProgress == 0;
            int count = ToyAssembly.StepsFor(toy, ultra);
            int index = finished ? count : P.PendingUnwrapProgress;
            var step = finished ? default : ToyAssembly.StepFor(toy, ultra, index);
            Rect model = FitWorkbenchRect(WorkbenchModel, _workbenchLayout?.aspect ?? .75f);
            _workbench3D = false;
            float elapsed = Now - _workbenchEnteredAt - CapsuleAssemblyHandoff;
            if (!finished && (redesigned || wireBug))
            {
                _toyPreview ??= new ToyPreviewStage();
                var item = EggAlbum.Toys[toy];
                if (_toyPreview.PrepareSpatialAssembly(item.ModelKey, ToyAssembly.SpatialProfile(item)))
                {
                    if (wireBug && _toyPreview.PrepareWireBugMechanism())
                        DrawWireWorkbench(toy, ultra, index, step, elapsed >= PartsArrivalDuration);
                    else if (BespokeAssembly.For(item.ModelKey) is { } design)
                        DrawBespokeWorkbench(toy, index, design, elapsed >= PartsArrivalDuration);
                    else if (redesigned)
                        DrawCatalogWorkbench(toy, ultra, index, step, mechanism, elapsed >= PartsArrivalDuration);
                    else if (needsBase) DrawBaseSetup(toy, ultra, count, model, true, elapsed >= PartsArrivalDuration);
                    else DrawSpatialWorkbench(toy, ultra, index, count, step, elapsed >= PartsArrivalDuration);
                    return;
                }
            }
            if (P.PreferToyModels)
            {
                _toyPreview ??= new ToyPreviewStage();
                _workbench3D = BespokeAssembly.For(EggAlbum.Toys[toy].ModelKey) == null && _toyPreview.LayOutWorkbench(EggAlbum.Toys[toy].ModelKey,
                    WorkbenchViewport, WorkbenchModel, _partSeats);
                if (_workbench3D) model = WorkbenchModel;
            }
            if (needsBase)
            {
                DrawBaseSetup(toy, ultra, count, model, false, elapsed >= PartsArrivalDuration);
                return;
            }
            float arrival = Mathf.SmoothStep(0, 1, elapsed / PartsArrivalDuration);

            DrawWorkbenchSurface(finished, index, count, ultra);
            if (!finished && !_instructionsOpen && elapsed >= PartsArrivalDuration)
                HandleWorkbench(toy, ultra, index, step, model);
            if (!finished && _game.Unwrapping == UnwrapStage.Reward) return;

            if (finished)
            {
                float reveal = Mathf.Clamp01((Now - _workbenchFinishedAt) / CapsuleRevealDuration);
                float scale = Mathf.Lerp(.92f, 1.11f, Mathf.SmoothStep(0, 1, reveal));
                Vector2 center = model.center - new Vector2(0, 13 * Mathf.Sin(reveal * Mathf.PI));
                DrawToyShadow(new Rect(center.x - 82, model.yMax + 2, 164, 22), new Vector2(.5f, .77f));
                if (_workbench3D && Event.current.type == EventType.Repaint)
                {
                    for (int part = 0; part < _partSeats.Length; part++)
                    {
                        Rect seat = _partSeats[part];
                        Vector2 size = seat.size * scale;
                        Vector2 at = center + (seat.center - model.center) * scale;
                        _partPoses[part] = new ToyPartPose(new Rect(at - size / 2, size));
                    }
                    DrawWorkbenchModel();
                }
                else InspectionArt(new Rect(center - model.size * scale / 2, model.size * scale), toy);
                if (Event.current.type == EventType.Repaint && reveal > .16f) Sparkles(center, reveal);
                return;
            }

            if (Event.current.type == EventType.Repaint)
            {
                DrawWorkbenchPieces(toy, ultra, index, step, model, arrival);
                DrawWorkbenchSlip(MoveWorkbenchRect(WorkbenchSlip, new Vector2(240, 440), arrival), ultra, true);
            }

            if (arrival >= 1 && GUI.Button(WorkbenchSlip, GUIContent.none, GUIStyle.none))
            {
                CancelWorkbenchGesture();
                _instructionsOpen = !_instructionsOpen;
            }
            if (_instructionsOpen) DrawWorkbenchInstructions(toy, ultra, index, count);
        }

        void DrawWorkbenchSurface(bool finished, int index, int count, bool ultra, bool spatial = false, bool preparing = false)
        {
            Fill(new Rect(0, 0, W, H), Hex("A76D44"));
            if (Art("Assembly/workbench") != null)
                Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            else
                Panel(new Rect(31, 170, 418, 516), Hex("537365"), 23);
            var heading = new Rect(30, 29, 420, 72);
            Plate(heading, Cream, 25);
            Label(heading, finished ? "Игрушка собрана" : "Сборочный стол", 34, Ink);
            if (finished) return;

            bool guided = GuidedAssembly(P.PendingToy);
            var meter = spatial && guided ? new Rect(48, 112, 263, 45) : new Rect(101, 112, 278, 45);
            Plate(meter, ultra ? Hex("F0DFC5") : Cream, 21);
            Label(Inset(meter, 4), preparing ? "Подготовка деталей" : $"Шаг {index + 1} из {count}", 22, Ink);
            if (ultra) DrawUltraMark(new Rect(meter.x + 18, 125, 18, 18));
            if (guided)
            {
                for (int part = 1; part <= 2; part++)
                    Panel(WorkbenchBins[part], new Color(.07f, .17f, .15f, .38f), 17, Hex("9C9F79"));
            }
            else if (!WorkbenchPartState(P.PendingToy, ultra, index, 1).Fitted || !WorkbenchPartState(P.PendingToy, ultra, index, 2).Fitted)
            {
                Panel(PartsPile, new Color(.14f, .15f, .09f, .47f), 25, Hex("8F9271"));
                Outline(Inset(PartsPile, 6), new Color(.79f, .74f, .56f, .40f), 20, 1);
            }
            if (Now - _workbenchClickAt < .27f && Event.current.type == EventType.Repaint)
            {
                float elapsed = (Now - _workbenchClickAt) / .27f;
                var area = new Rect(173, 514 - elapsed * 15, 134, 35);
                Panel(area, Hex("F1E3BD"), 15);
                Label(area, "✓  На месте", 16, Ink);
            }
        }

        void DrawWorkbenchPieces(int toy, bool ultra, int index, AssemblyStep step, Rect model, float arrival)
        {
            Rect root = WorkbenchTarget(model, 0);
            DrawToyShadow(new Rect(model.x + 18, model.yMax - 4, model.width - 36, 18), new Vector2(.5f, .73f));
            DrawSeatedPiece(0, MoveWorkbenchRect(root, new Vector2(240, 400), arrival), step, model);

            for (int part = 1; part <= 2; part++)
            {
                var state = WorkbenchPartState(toy, ultra, index, part);
                if (state.Fitted)
                {
                    DrawSeatedPiece(part, WorkbenchTarget(model, part), step, model);
                    continue;
                }
                Rect stock = WorkbenchLoose(toy, part, model);
                bool active = step.Part == part;
                float fold = !state.Unfolded && WillUnfold(toy, ultra, part) ? 1 : 0;
                if (active && step.Motion == AssemblyMotion.Unfold)
                    fold *= 1 - Mathf.Clamp01(_workbenchMotion / 45);
                if (!_workbench3D) stock.width *= Mathf.Lerp(1, .49f, fold);
                bool held = step.Motion == AssemblyMotion.Insert && _workbenchControl != 0 && _workbenchHeld == part;
                if (held)
                    stock.center += _workbenchPointer - _workbenchPress;
                else
                    stock = MoveWorkbenchRect(stock, new Vector2(240, 404), arrival);
                if (_workbench3D && !held && arrival > .94f)
                    DrawToyShadow(new Rect(stock.x + stock.width * .12f, stock.yMax - 5, stock.width * .76f, 13),
                        new Vector2(.50f, .74f));
                var matrix = GUI.matrix;
                if (!_workbench3D && !GuidedAssembly(toy) && !held)
                    GUIUtility.RotateAroundPivot(LoosePartAngle(toy, part), stock.center);
                PaintWorkbenchPart(part, stock, fold: 62 * fold, held: held);
                GUI.matrix = matrix;
                if (GuidedAssembly(toy) && active && _workbenchControl == 0 && arrival >= 1)
                    Panel(new Rect(WorkbenchBins[part].center.x - 10, WorkbenchBins[part].yMax - 9, 20, 4), Hex("F8DEAE"), 2);
            }
            if (_workbench3D) DrawWorkbenchModel();

            if (arrival < 1 || _instructionsOpen) return;
            DrawWorkbenchControl(step, model);
            var hint = new Rect(216, 710, 220, 91);
            Plate(hint, Cream, 17);
            string message = !GuidedAssembly(toy) && step.Motion is AssemblyMotion.Insert or AssemblyMotion.Unfold
                ? "Сверь детали со схемой" : WorkbenchHint(step.Motion);
            Label(Inset(hint, 10), message, 20, Ink, true);
        }

        void DrawSeatedPiece(int part, Rect bounds, AssemblyStep step, Rect model)
        {
            if (_workbenchControl == 0 || step.Part != part)
            {
                PaintWorkbenchPart(part, bounds);
                return;
            }
            if (step.Motion == AssemblyMotion.Press) bounds.y += 4;
            float turn = step.Motion == AssemblyMotion.Turn ? -14 * (1 - _workbenchMotion / 120) : 0;
            if (_workbench3D)
            {
                PaintWorkbenchPart(part, bounds, turn);
                return;
            }
            var matrix = GUI.matrix;
            if (turn != 0)
            {
                Vector2 pivot = WorkbenchJoint(part, model);
                GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.AngleAxis(turn, Vector3.forward),
                    Vector3.one) * Matrix4x4.Translate(-pivot);
            }
            PaintWorkbenchPart(part, bounds);
            GUI.matrix = matrix;
        }

        void PaintWorkbenchPart(int part, Rect bounds, float turn = 0, float fold = 0, bool held = false)
        {
            if (_workbench3D) _partPoses[part] = new ToyPartPose(bounds, turn, fold, held);
            else DrawWorkbenchPiece(part, bounds);
        }

        void DrawWorkbenchModel()
        {
            Texture view = _toyPreview.RenderWorkbench(_partSeats, _partPoses);
            if (view != null)
                GUI.DrawTexture(WorkbenchViewport, view, ScaleMode.StretchToFill, true);
            else
                for (int part = 0; part < _partPoses.Length; part++) DrawWorkbenchPiece(part, _partPoses[part].View);
        }

        void DrawWorkbenchControl(AssemblyStep step, Rect model)
        {
            Vector2 center = WorkbenchJoint(step.Part, model);
            if (step.Motion == AssemblyMotion.Insert)
            {
                bool over = _workbenchControl != 0 && _workbenchHeld == step.Part && WorkbenchDropZone(model, step.Part).Contains(_workbenchPointer);
                if (over || GuidedAssembly(P.PendingToy))
                    DrawWorkbenchRing(center, 20, over ? Hex("7FE2B1") : Cream, over ? 1 : .68f);
            }
            else if (step.Motion == AssemblyMotion.Turn)
            {
                Panel(new Rect(center.x - 37, center.y - 37, 74, 74), Cream, 37);
                Panel(new Rect(center.x - 32, center.y - 32, 64, 64), Ink, 32);
                DrawWorkbenchRing(center, 38, Hex("FFD086"), Mathf.Max(.30f, _workbenchMotion / 82));
                Vector2 mark = center + WorkbenchArc(-90 + _workbenchMotion) * 24;
                Panel(new Rect(mark.x - 4, mark.y - 4, 8, 8), Hex("FFD086"), 4);
                Label(new Rect(center.x - 21, center.y - 21, 42, 42), "↻", 32, Cream);
            }
            else if (step.Motion is AssemblyMotion.Press or AssemblyMotion.Start)
            {
                float y = center.y + (_workbenchControl != 0 ? 4 : 0);
                Panel(new Rect(center.x - 29, center.y - 23, 58, 53), Hex("50352B"), 16);
                Panel(new Rect(center.x - 27, y - 25, 54, 50), Coral, 16, Cream);
                Label(new Rect(center.x - 25, y - 23, 50, 46), "↓", 29, Cream);
            }
            else if (step.Motion == AssemblyMotion.Slide)
            {
                Panel(new Rect(center.x - 42,center.y - 11,87,22),Ink,10);
                Vector2 slide = center + new Vector2(Mathf.Clamp(_workbenchMotion,0,43),0);
                Dot(slide,Hex("FFD086"),23);
                DrawBenchArrow(center + new Vector2(6,-25),center + new Vector2(46,-25),Cream);
            }
            else if (step.Motion == AssemblyMotion.Paint)
                DrawWorkbenchRing(center,45,Hex("A6D8FF"),Mathf.Max(.23f,_workbenchMotion/80));
            else if (step.Motion == AssemblyMotion.Decal)
            {
                DrawWorkbenchRing(center,24,Cream,.88f);
                Dot(_workbenchControl != 0 ? _workbenchPointer : ToyPreviewStage.StickerOnMat,Hex("FFD086"),35);
            }
            else if (GuidedAssembly(P.PendingToy))
            {
                Rect bin = WorkbenchBins[step.Part];
                Vector2 arrow = new Vector2(bin.xMax - 31, bin.center.y + 4);
                DrawBenchArrow(arrow - new Vector2(33, 0), arrow, Cream);
            }
        }

        void HandleWorkbench(int toy, bool ultra, int index, AssemblyStep step, Rect model)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var evt = Event.current;
            Vector2 pointer = evt.mousePosition;
            Vector2 joint = WorkbenchJoint(step.Part, model);
            bool atJoint = (pointer - joint).sqrMagnitude <= 53 * 53;
            if (evt.type == EventType.MouseDown && evt.button == 0 && GUIUtility.hotControl == 0)
            {
                int picked = 0;
                if (step.Motion is AssemblyMotion.Insert or AssemblyMotion.Unfold)
                {
                    for (int part = 2; part >= 1; part--)
                    {
                        if ((GuidedAssembly(toy) && part != step.Part) || WorkbenchPartState(toy, ultra, index, part).Fitted) continue;
                        var area = GuidedAssembly(toy) ? WorkbenchBins[part] : Inset(WorkbenchLoose(toy, part, model), -14);
                        if (area.Contains(pointer)) { picked = part; break; }
                    }
                }
                bool canGrab = step.Motion switch
                {
                    AssemblyMotion.Insert or AssemblyMotion.Unfold => picked > 0,
                    AssemblyMotion.Decal => (pointer - ToyPreviewStage.StickerOnMat).sqrMagnitude <= 45 * 45,
                    _ => atJoint
                };
                if (!canGrab) return;
                _workbenchHeld = picked;
                _workbenchControl = GUIUtility.hotControl = control;
                _workbenchPress = _workbenchPointer = pointer;
                _workbenchMotion = 0;
                _workbenchPressedAt = Now;
                _workbenchAngle = BenchAngle(pointer - joint);
                evt.Use();
                return;
            }
            if (_workbenchControl != control || GUIUtility.hotControl != control ||
                (evt.type != EventType.MouseDrag && (evt.type != EventType.MouseUp || evt.button != 0))) return;

            bool released = evt.type == EventType.MouseUp;
            Vector2 delta = pointer - _workbenchPointer;
            _workbenchPointer = pointer;
            if (step.Motion == AssemblyMotion.Slide) _workbenchMotion = Mathf.Max(0,pointer.x - _workbenchPress.x);
            if (step.Motion == AssemblyMotion.Paint && atJoint) _workbenchMotion += Mathf.Min(delta.magnitude,24);
            if (step.Motion == AssemblyMotion.Start) _workbenchMotion = Now - _workbenchPressedAt;
            if (step.Motion == AssemblyMotion.Unfold)
                _workbenchMotion = Mathf.Max(0, pointer.x - _workbenchPress.x);
            if (step.Motion == AssemblyMotion.Turn && (pointer - joint).sqrMagnitude >= 10 * 10)
            {
                float angle = BenchAngle(pointer - joint);
                _workbenchMotion = Mathf.Clamp(_workbenchMotion + Mathf.DeltaAngle(_workbenchAngle, angle), 0, 120);
                _workbenchAngle = angle;
            }
            if (released)
            {
                bool done = (_workbenchHeld == 0 || _workbenchHeld == step.Part) &&
                    GestureFinished(step.Motion, WorkbenchDropZone(model, step.Part).Contains(pointer),
                    atJoint, (pointer - _workbenchPress).sqrMagnitude, _workbenchMotion);
                GUIUtility.hotControl = 0;
                _workbenchControl = 0;
                _workbenchHeld = 0;
                _workbenchMotion = 0;
                if (done && _game.AssemblePart(step.Motion))
                {
                    _workbenchClickAt = Now;
                    UnwrapChanged(UnwrapStage.Assembly);
                }
            }
            evt.Use();
        }

        static bool GestureFinished(AssemblyMotion motion, bool overSocket, bool overJoint, float drift, float motionAmount)
        {
            switch (motion)
            {
                case AssemblyMotion.Insert: return overSocket && drift > 14 * 14;
                case AssemblyMotion.Unfold: return motionAmount >= 45;
                case AssemblyMotion.Turn: return motionAmount >= 82;
                case AssemblyMotion.Press: return overJoint && drift < 27 * 27;
                case AssemblyMotion.Slide: return motionAmount >= 39;
                case AssemblyMotion.Paint: return motionAmount >= 78;
                case AssemblyMotion.Start: return overJoint && motionAmount >= .60f;
                case AssemblyMotion.Decal: return overJoint && drift > 40 * 40;
                default: return false;
            }
        }

        static float BenchAngle(Vector2 offset) => Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;

        static bool WillUnfold(int toy, bool ultra, int part)
        {
            int count = ToyAssembly.StepsFor(toy, ultra);
            for (int i = 0; i < count; i++)
            {
                var step = ToyAssembly.StepFor(toy, ultra, i);
                if (step.Part == part && step.Motion == AssemblyMotion.Unfold) return true;
            }
            return false;
        }

        static (bool Fitted, bool Unfolded) WorkbenchPartState(int toy, bool ultra, int index, int part)
        {
            bool fitted = false, unfolded = false;
            for (int i = 0; i < index; i++)
            {
                var step = ToyAssembly.StepFor(toy, ultra, i);
                if (step.Part != part) continue;
                fitted |= step.Motion == AssemblyMotion.Insert;
                unfolded |= step.Motion == AssemblyMotion.Unfold;
            }
            return (fitted, unfolded);
        }

        Rect WorkbenchTarget(Rect model, int part)
        {
            if (_workbench3D) return _partSeats[part];
            if (_workbenchLayout?.parts?.Length == 3)
                return ActorRect(model, Normalized(_workbenchLayout.parts[part].bounds));
            return new Rect(model.x, model.y + model.height * part / 3, model.width, model.height / 3);
        }

        Rect WorkbenchLoose(int toy, int part, Rect model)
        {
            Rect target = WorkbenchTarget(model, part);
            var bin = GuidedAssembly(toy) ? WorkbenchBins[part] : new Rect(LoosePartCenter(toy, part) - new Vector2(73, 50), new Vector2(146, 100));
            return FitWorkbenchRect(Inset(bin, 12), target.width / Mathf.Max(1, target.height));
        }

        Vector2 WorkbenchJoint(int part, Rect model)
        {
            Rect target = WorkbenchTarget(model, part);
            Vector2 body = WorkbenchTarget(model, 0).center;
            return Vector2.Lerp(target.center, body, .25f);
        }

        Rect WorkbenchDropZone(Rect model, int part)
        {
            Rect target = WorkbenchTarget(model, part);
            return new Rect(target.center - new Vector2(47, 40) - target.size * .14f,
                new Vector2(94, 80) + target.size * .28f);
        }

        void DrawWorkbenchPiece(int part, Rect bounds)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_workbenchParts != null && _workbenchLayout?.parts != null && part < _workbenchLayout.parts.Length)
                GUI.DrawTextureWithTexCoords(bounds, _workbenchParts, Normalized(_workbenchLayout.parts[part].uv), true);
            else
                Panel(bounds, Hex(part == 0 ? "CF9974" : "E5B88F"), 14, Cream);
        }

        static Rect FitWorkbenchRect(Rect bounds, float aspect)
        {
            float width = Mathf.Min(bounds.width, bounds.height * aspect);
            Vector2 size = new Vector2(width, width / aspect);
            return new Rect(bounds.center - size / 2, size);
        }

        static Rect MoveWorkbenchRect(Rect bounds, Vector2 from, float amount)
        {
            bounds.center = Vector2.Lerp(from, bounds.center, amount);
            return bounds;
        }

        static Vector2 WorkbenchArc(float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        }

        static string WorkbenchHint(AssemblyMotion motion)
        {
            switch (motion)
            {
                case AssemblyMotion.Insert: return "Вставь подсвеченную деталь в паз";
                case AssemblyMotion.Turn: return "Возьми кольцо и поверни по стрелке";
                case AssemblyMotion.Unfold: return "Потяни деталь вправо, чтобы развернуть";
                case AssemblyMotion.Slide: return "Сдвинь задвижку вправо";
                case AssemblyMotion.Paint: return "Проведи по кругу, чтобы покрасить";
                case AssemblyMotion.Start: return "Удерживай кнопку до запуска";
                case AssemblyMotion.Decal: return "Перетащи наклейку в круг";
                default: return "Нажми, чтобы защёлкнуть соединение";
            }
        }
    }
}

