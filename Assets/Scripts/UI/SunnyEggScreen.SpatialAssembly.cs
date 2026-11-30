using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float InsertionDuration = .26f;
        static readonly Rect SpatialInteraction = new Rect(26, 163, 428, 520);
        static readonly Rect SpatialFocus = new Rect(335, 111, 107, 46);
        static readonly Rect SpatialRotateToggle = new Rect(333, 709, 100, 75);
        readonly SpatialPartPose[] _spatialPoses = new SpatialPartPose[3];

        enum BenchGesture { None, Orbit, Move, Rotate, Unfold, Lock, Press, Slide, Paint, Start, Decal, RouteWire, WindKey, Operate }
        BenchGesture _spatialGesture;
        int _spatialToy = -1, _spatialStep = -1, _spatialHeld, _spatialControl, _spatialButton;
        Quaternion _spatialOrbit, _spatialHandRotation;
        Vector2 _spatialPointer, _spatialPress, _spatialGrabOffset, _spatialHeldAt;
        float _spatialMotion, _spatialSnapAt = -10;
        bool _spatialRotateMode;
        Vector3 _spatialSnapStart;
        Quaternion _spatialSnapRotation;
        SpatialSocketFit _spatialFit;
        SpatialTaskGuide _spatialTask;
        Quaternion _spatialFocusFrom, _spatialFocusTo;
        float _spatialFocusAt = -10, _mechanismAt = -10, _mechanismHeldAt;
        Vector2 _spatialDragPivot, _taskPointer;
        const float StartHoldDuration = .65f, StartDisplayDuration = .58f;

        void ResetSpatialInput()
        {
            if (_spatialControl != 0) _releasePointer = true;
            _spatialControl = 0;
            _spatialGesture = BenchGesture.None;
        }

        void NewSpatialOpening()
        {
            ResetSpatialInput();
            _spatialToy = -1;
            _wireRunAt = -10;
            _wireDegrees = 0;
        }

        void StartSpatialWorkbench(int toy)
        {
            if (_spatialToy == toy) return;
            _spatialToy = toy;
            _spatialStep = -1;
            AssemblyStep first = ToyAssembly.StepFor(toy, P.PendingUltra, 0);
            bool underside = first.Part != 0 && _toyPreview.SocketFacesDown(first.Part);
            _spatialOrbit = Quaternion.Euler(underside ? 18 : -17, -19, 8);
            _spatialHeld = 0;
            _spatialRotateMode = false;
            _spatialSnapAt = -10;
        }

        void DrawSpatialWorkbench(int toy, bool ultra, int index, int count, AssemblyStep step, bool ready)
        {
            StartSpatialWorkbench(toy);
            bool guided = GuidedAssembly(toy);
            if (index != _spatialStep)
            {
                _spatialStep = index;
                _spatialMotion = step.Motion == AssemblyMotion.Turn ? ToyPreviewStage.InitialLockAngle : 0;
                _spatialHeld = 0;
                _spatialRotateMode = false;
                _spatialSnapAt = _mechanismAt = -10;
                if (guided) FocusSpatialStep(toy, step);
            }
            UpdateSpatialFocus();
            if (_spatialGesture == BenchGesture.Start && _mechanismAt < 0)
            {
                if (!OnTask(_spatialPointer, 38)) _mechanismHeldAt = Now;
                _spatialMotion = Mathf.Clamp01((Now - _mechanismHeldAt) / StartHoldDuration);
                if (_spatialMotion >= 1)
                {
                    _mechanismAt = Now;
                    ResetSpatialInput();
                }
            }
            if (_mechanismAt >= 0 && Now - _mechanismAt >= StartDisplayDuration)
            {
                _mechanismAt = -10;
                FinishSpatialStep(AssemblyMotion.Start);
                return;
            }

            DrawWorkbenchSurface(false, index, count, ultra, spatial: true);
            PoseSpatialWorkbench(toy, ultra, index, step);
            if (ready && !_instructionsOpen && _spatialSnapAt < 0 && _mechanismAt < 0)
                HandleSpatialInput(toy, ultra, index, step);
            if (_game.Unwrapping != UnwrapStage.Assembly) return;

            if (AdvanceSpatialSnap(step)) return;

            if (Event.current.type == EventType.Repaint)
            {
                DrawToyShadow(new Rect(116, 516, 248, 24), new Vector2(.5f,.66f));
                for (int part = 1; part <= 2; part++)
                {
                    if (_spatialPoses[part].Seated || _spatialHeld == part) continue;
                    Vector2 center = LoosePartCenter(toy, part);
                    if (guided && step.Part == part && _spatialHeld == 0 && ready && !_instructionsOpen)
                        Outline(Inset(WorkbenchBins[part], 4), Hex("FFE0A2"), 14, 2);
                    DrawToyShadow(new Rect(center.x - 50, center.y + 36, 100, 14), new Vector2(.5f,.68f));
                }
                Texture view = _toyPreview.RenderSpatialAssembly();
                if (view != null) GUI.DrawTexture(WorkbenchViewport, view, ScaleMode.StretchToFill, true);
                if (!_instructionsOpen && ready) DrawSpatialMarkers(toy, step, guided);
                DrawWorkbenchSlip(WorkbenchSlip, ultra, true);
            }

            if (!ready) return;
            if (GUI.Button(WorkbenchSlip, GUIContent.none, GUIStyle.none))
            {
                ResetSpatialInput();
                _instructionsOpen = !_instructionsOpen;
            }
            if (_instructionsOpen)
            {
                DrawWorkbenchInstructions(toy, ultra, index, count);
                return;
            }
            DrawSpatialHint(step, guided);
            if (guided && step.Motion != AssemblyMotion.Unfold && _spatialSnapAt < 0 && _mechanismAt < 0 &&
                Button(SpatialFocus, step.Part > 0 ? "К пазу" : "К детали", false, 16))
                FocusSpatialStep(toy, step);
            if (_spatialHeld > 0 && _spatialSnapAt < 0 &&
                Button(SpatialRotateToggle, _spatialRotateMode ? "Двигать" : "Повернуть", _spatialRotateMode, 16))
                _spatialRotateMode = !_spatialRotateMode;
        }

        void PoseSpatialWorkbench(int toy, bool ultra, int index, AssemblyStep step)
        {
            bool guided = GuidedAssembly(toy);
            for (int part = 0; part < _spatialPoses.Length; part++)
            {
                var state = WorkbenchPartState(toy, ultra, index, part);
                bool seated = part == 0 || state.Fitted;
                if (seated)
                {
                    float twist = step.Part == part && step.Motion == AssemblyMotion.Turn && !ToyPreviewStage.LockAligned(_spatialMotion)
                        ? _spatialMotion : 0;
                    float lift = step.Part == part && step.Motion == AssemblyMotion.Press && _spatialGesture == BenchGesture.Press
                        ? -.039f : 0;
                    _spatialPoses[part] = new SpatialPartPose(true, default, default, twist: twist, lift: lift);
                    continue;
                }
                Quaternion orientation = LooseSpatialRotation(toy, part);
                if (!state.Unfolded && WillUnfold(toy, ultra, part))
                {
                    float fold = step.Part == part && step.Motion == AssemblyMotion.Unfold ? 61 - _spatialMotion : 61;
                    orientation = Quaternion.AngleAxis(fold, Vector3.up) * orientation;
                }
                bool held = _spatialHeld == part;
                _spatialPoses[part] = new SpatialPartPose(false, held ? _spatialHeldAt : LoosePartCenter(toy, part),
                    held ? _spatialHandRotation : orientation, held);
            }
            _spatialFit = _toyPreview.PoseSpatialAssembly(_spatialOrbit, _spatialPoses, step.Part, _spatialHeld,
                step.Motion == AssemblyMotion.Insert && _spatialSnapAt < 0, guided);
            if (step.Motion == AssemblyMotion.Insert && _spatialHeld == 0)
                _spatialFit = _toyPreview.SocketGuide(step.Part);
            if (ToyAssembly.IsWireBug(toy) && _toyPreview.PrepareWireBugMechanism())
            {
                _toyPreview.PoseWireBug(index, _spatialGesture == BenchGesture.RouteWire, _spatialPointer,
                    _wireDegrees * _wireCrankSign, WireRunProgress);
                return;
            }
            if (ToyAssembly.TryMechanism(toy, out _)) return;
            bool stickerApplied = false;
            for (int i = 0; i < index; i++)
                stickerApplied |= ToyAssembly.StepFor(toy, ultra, i).Motion == AssemblyMotion.Decal;
            _spatialTask = _toyPreview.PoseSpatialTask(ToyAssembly.SpatialProfile(EggAlbum.Toys[toy]), step.Motion, Mathf.Clamp01(_spatialMotion),
                _spatialGesture is BenchGesture.Start or BenchGesture.Press or BenchGesture.Decal,
                _taskPointer, _mechanismAt < 0 ? -1 : Now - _mechanismAt, stickerApplied);
        }

        void UpdateSpatialFocus()
        {
            if (_spatialFocusAt < 0) return;
            float time = Mathf.Clamp01((Now - _spatialFocusAt) / .32f);
            _spatialOrbit = Quaternion.Slerp(_spatialFocusFrom, _spatialFocusTo, Mathf.SmoothStep(0, 1, time));
            if (time >= 1) _spatialFocusAt = -10;
        }

        bool AdvanceSpatialSnap(AssemblyStep step)
        {
            if (_spatialSnapAt < 0) return false;
            float fraction = Mathf.Clamp01((Now - _spatialSnapAt) / InsertionDuration);
            _toyPreview.SlideIntoSocket(step.Part, _spatialSnapStart, _spatialSnapRotation, fraction);
            if (fraction < 1) return false;
            if (ToyAssembly.IsWireBug(P.PendingToy) || ToyAssembly.TryMechanism(P.PendingToy, out _)) PlayWireSound("seat");
            FinishSpatialStep(step.Motion);
            return true;
        }

        Quaternion LooseSpatialRotation(int toy, int part)
        {
            var orientation = ToyPreviewStage.InspectPartRotation(part);
            return GuidedAssembly(toy) ? orientation : ToyPreviewStage.RollSpatial(orientation, LoosePartAngle(toy, part));
        }

        void HandleSpatialInput(int toy, bool ultra, int index, AssemblyStep step)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            Vector2 pointer = input.mousePosition;
            if (input.type == EventType.ScrollWheel && _spatialHeld > 0 && SpatialInteraction.Contains(pointer))
            {
                _spatialHandRotation = ToyPreviewStage.RollSpatial(_spatialHandRotation, input.delta.y * 14);
                PoseSpatialWorkbench(toy, ultra, index, step);
                input.Use();
                return;
            }
            if (input.type == EventType.KeyDown && input.keyCode == KeyCode.R && _spatialHeld > 0)
            {
                _spatialRotateMode = !_spatialRotateMode;
                input.Use();
                return;
            }

            if (input.type == EventType.MouseDown && SpatialInteraction.Contains(pointer) &&
                GUIUtility.hotControl == 0 && (input.button == 0 || input.button == 1))
            {
                var gesture = PickSpatialGesture(toy, step, pointer, input.button);
                if (gesture == BenchGesture.None) return;
                _spatialControl = GUIUtility.hotControl = control;
                _spatialPress = _spatialPointer = pointer;
                _spatialButton = input.button;
                _spatialGesture = gesture;
                _spatialFocusAt = -10;
                _spatialDragPivot = gesture == BenchGesture.Rotate ? _spatialHeldAt : _toyPreview.SpatialPartCenter(0);
                _taskPointer = pointer;
                if (gesture == BenchGesture.Start) _mechanismHeldAt = Now;
                input.Use();
                return;
            }

            if (_spatialControl != control || GUIUtility.hotControl != control ||
                (input.type != EventType.MouseDrag && (input.type != EventType.MouseUp || input.button != _spatialButton)))
                return;
            bool released = input.type == EventType.MouseUp;
            ApplySpatialDrag(step, pointer);
            PoseSpatialWorkbench(toy, ultra, index, step);

            if (released)
            {
                BenchGesture finished = _spatialGesture;
                GUIUtility.hotControl = 0;
                _spatialControl = 0;
                _spatialGesture = BenchGesture.None;
                if (step.Motion == AssemblyMotion.Insert && _spatialFit.Ready &&
                    (finished == BenchGesture.Move || finished == BenchGesture.Rotate || finished == BenchGesture.Orbit))
                {
                    _toyPreview.PartWorldPose(step.Part, out _spatialSnapStart, out _spatialSnapRotation);
                    _spatialSnapAt = Now;
                }
                else if (SpatialGestureCompleted(finished, pointer))
                    FinishSpatialStep(step.Motion);
                else if (finished == BenchGesture.Move && !GuidedAssembly(toy) && PartsPile.Contains(pointer) &&
                    (pointer - _spatialPress).sqrMagnitude > 16 * 16)
                {
                    _spatialHeld = 0;
                    _spatialRotateMode = false;
                }
                else if (finished == BenchGesture.Start)
                    _spatialMotion = 0;
            }
            input.Use();
        }

        BenchGesture PickSpatialGesture(int toy, AssemblyStep step, Vector2 pointer, int button)
        {
            if (button == 1)
                return _spatialHeld > 0 ? BenchGesture.Rotate : BenchGesture.Orbit;

            bool overPart = _toyPreview.HitSpatialPart(step.Part, pointer);
            switch (step.Motion)
            {
                case AssemblyMotion.Insert:
                    if (_spatialHeld > 0 && _toyPreview.HitSpatialPart(_spatialHeld, pointer))
                    {
                        _spatialGrabOffset = _spatialHeldAt - pointer;
                        return _spatialRotateMode ? BenchGesture.Rotate : BenchGesture.Move;
                    }
                    for (int part = 2; part >= 1; part--)
                    {
                        bool guided = GuidedAssembly(toy);
                        if (_spatialPoses[part].Seated || _spatialHeld == part || guided && part != step.Part) continue;
                        bool overStock = guided ? WorkbenchBins[part].Contains(pointer) :
                            (pointer - LoosePartCenter(toy, part)).sqrMagnitude <= 42 * 42;
                        if (!_toyPreview.HitSpatialPart(part, pointer) && !overStock) continue;
                        _spatialHeld = part;
                        _spatialHeldAt = _toyPreview.SpatialPartCenter(part);
                        _spatialHandRotation = LooseSpatialRotation(toy, part);
                        _spatialGrabOffset = _spatialHeldAt - pointer;
                        _spatialRotateMode = false;
                        return BenchGesture.Move;
                    }
                    break;
                case AssemblyMotion.Unfold:
                    if (overPart || WorkbenchBins[step.Part].Contains(pointer)) return BenchGesture.Unfold;
                    break;
                case AssemblyMotion.Turn:
                    if (overPart) return BenchGesture.Lock;
                    break;
                case AssemblyMotion.Press:
                    if (OnTask(pointer, 29)) return BenchGesture.Press;
                    break;
                case AssemblyMotion.Slide:
                    if (OnTask(pointer, 31)) return BenchGesture.Slide;
                    break;
                case AssemblyMotion.Paint:
                    if (OnTask(pointer, 63)) return BenchGesture.Paint;
                    break;
                case AssemblyMotion.Start:
                    if (OnTask(pointer, 29)) return BenchGesture.Start;
                    break;
                case AssemblyMotion.Decal:
                    if (Vector2.Distance(pointer, ToyPreviewStage.StickerOnMat) < 50) return BenchGesture.Decal;
                    break;
            }
            return BenchGesture.Orbit;
        }

        void ApplySpatialDrag(AssemblyStep step, Vector2 pointer)
        {
            Vector2 delta = pointer - _spatialPointer;
            if (delta.sqrMagnitude < .01f) return;
            switch (_spatialGesture)
            {
                case BenchGesture.Orbit:
                    _spatialOrbit = ToyPreviewStage.DragSpatial(_spatialOrbit, _spatialPointer, pointer, _spatialDragPivot, 146);
                    break;
                case BenchGesture.Move:
                    _spatialHeldAt = new Vector2(Mathf.Clamp(pointer.x + _spatialGrabOffset.x, 42, 438),
                        Mathf.Clamp(pointer.y + _spatialGrabOffset.y, 182, 673));
                    break;
                case BenchGesture.Rotate:
                    _spatialHandRotation = ToyPreviewStage.DragSpatial(_spatialHandRotation, _spatialPointer, pointer, _spatialDragPivot, 70);
                    break;
                case BenchGesture.Unfold:
                    _spatialMotion = Mathf.Clamp(_spatialMotion + delta.x * 1.13f, 0, 61);
                    break;
                case BenchGesture.Lock:
                    _toyPreview.SocketMarks(step.Part, _spatialMotion, out Vector2 pivot, out _, out _, out float sign);
                    Vector2 from = _spatialPointer - pivot, to = pointer - pivot;
                    float arc = Mathf.DeltaAngle(BenchAngle(from), BenchAngle(to));
                    float turn = from.sqrMagnitude >= 19 * 19 && to.sqrMagnitude >= 19 * 19
                        ? arc * sign : delta.x * .9f * sign;
                    _spatialMotion = Mathf.DeltaAngle(0, _spatialMotion + turn);
                    break;
                case BenchGesture.Slide:
                    _spatialMotion = Mathf.Clamp01(_spatialMotion + Vector2.Dot(delta, _spatialTask.Direction) / 38);
                    break;
                case BenchGesture.Paint:
                    if (OnTask(pointer, 66))
                        _spatialMotion = Mathf.Clamp01(_spatialMotion + Mathf.Min(24, delta.magnitude) / 137);
                    _taskPointer = pointer;
                    break;
                case BenchGesture.Decal:
                    _taskPointer = pointer;
                    break;
                case BenchGesture.Start:
                    if (!OnTask(pointer, 38)) _mechanismHeldAt = Now;
                    break;
            }
            _spatialPointer = pointer;
        }

        bool OnTask(Vector2 pointer, float radius) =>
            _spatialTask.Visible && (pointer - _spatialTask.Target).sqrMagnitude <= radius * radius;

        bool SpatialGestureCompleted(BenchGesture gesture, Vector2 pointer)
        {
            switch (gesture)
            {
                case BenchGesture.Lock: return ToyPreviewStage.LockAligned(_spatialMotion);
                case BenchGesture.Unfold: return _spatialMotion >= 60;
                case BenchGesture.Slide:
                case BenchGesture.Paint: return _spatialMotion >= .98f;
                case BenchGesture.Decal: return OnTask(pointer,43);
                case BenchGesture.Press:
                    return OnTask(pointer,30) && (pointer - _spatialPress).sqrMagnitude < 24 * 24;
                default: return false;
            }
        }

        void FocusSpatialStep(int toy, AssemblyStep step)
        {
            if (step.Motion == AssemblyMotion.Unfold) return;
            _spatialFocusFrom = _spatialOrbit;
            _spatialFocusTo = step.Part > 0 ? _toyPreview.FaceSocket(_spatialOrbit, step.Part)
                : _toyPreview.FaceFinish(_spatialOrbit, ToyAssembly.SpatialProfile(EggAlbum.Toys[toy]));
            _spatialFocusAt = Now;
        }

        void DrawSpatialMarkers(int toy, AssemblyStep step, bool guided)
        {
            if (_spatialSnapAt >= 0 || _mechanismAt >= 0) return;
            Color guide = Hex("FFE0A2");
            if (step.Motion == AssemblyMotion.Insert && _spatialFit.Visible)
            {
                if (!guided && !_spatialFit.Ready) return;
                Vector2 at = _spatialFit.Screen;
                DrawWorkbenchRing(at, 21, _spatialFit.Ready ? Hex("81FFBC") : guide, 1);
                if (_spatialFit.Ready || _spatialHeld > 0) return;
                var name = new Rect(Mathf.Clamp(at.x - 97, 37, 250), at.y - 65, 194, 36);
                Panel(name, Hex("493C2C"), 12);
                Label(Inset(name,5), "Паз · " + ToyAssembly.PartName(toy, step.Part), 16, Cream);
                float leaderX = Mathf.Clamp(at.x, name.xMin + 13, name.xMax - 13);
                DrawGuideStroke(new Vector2(leaderX, name.yMax), at - new Vector2(0, 23), guide, 2);
            }
            else if (step.Motion == AssemblyMotion.Turn)
            {
                _toyPreview.SocketMarks(step.Part, _spatialMotion, out Vector2 pivot, out Vector2 fixedMark, out Vector2 movingMark, out _);
                Color tick = ToyPreviewStage.LockAligned(_spatialMotion) ? Hex("86FFC1") : Hex("8AD9F1");
                DrawWorkbenchRing(pivot, ToyPreviewStage.SocketMarkRadius, new Color(1,.88f,.66f,.67f), 1);
                Dot(fixedMark, guide, 16);
                DrawGuideDisc(movingMark, 10, tick);
            }
            else if (_spatialTask.Visible && step.Part == 0 && (guided || _spatialGesture != BenchGesture.None))
            {
                float radius = step.Motion == AssemblyMotion.Paint ? 42 : 19;
                float fraction = step.Motion is AssemblyMotion.Paint or AssemblyMotion.Start or AssemblyMotion.Slide
                    ? Mathf.Max(.20f,_spatialMotion) : .84f;
                DrawWorkbenchRing(_spatialTask.Target, radius, guide, fraction);
                if (step.Motion == AssemblyMotion.Slide && _spatialMotion < .95f)
                    DrawBenchArrow(_spatialTask.Target + _spatialTask.Direction * 22,_spatialTask.Target + _spatialTask.Direction * 54,guide);
                if (_spatialGesture == BenchGesture.Paint)
                    Dot(_taskPointer,Hex("92C6EA"),11);
            }
        }

        void Dot(Vector2 point, Color color, float size)
        {
            DrawGuideDisc(point, size + 2, Hex("59452F"));
            DrawGuideDisc(point, size, color);
        }

        void FinishSpatialStep(AssemblyMotion motion)
        {
            if (!_game.AssemblePart(motion)) return;
            _workbenchClickAt = Now;
            _spatialSnapAt = -10;
            _spatialHeld = 0;
            ResetSpatialInput();
            UnwrapChanged(UnwrapStage.Assembly);
        }

        void DrawSpatialHint(AssemblyStep step, bool guided)
        {
            var hint = new Rect(218, 710, _spatialHeld > 0 ? 105 : 213, 78);
            Plate(hint, Cream, 15);
            string message;
            switch (step.Motion)
            {
                case AssemblyMotion.Insert:
                    message = _spatialSnapAt >= 0 || _spatialFit.Ready ? "Отпусти деталь"
                        : !guided ? _spatialHeld == 0 ? "Сверь детали со схемой" : "Найди паз"
                        : _spatialHeld == 0 ? "Возьми деталь и подведи к подсвеченному пазу"
                        : _spatialRotateMode ? "Тяни для поворота"
                        : !_spatialFit.Visible ? "Нажми «К пазу»"
                        : "Поднеси деталь к кругу";
                    break;
                case AssemblyMotion.Turn:
                    message = "Поверни вставленную деталь. Совмести синюю и золотую метки.";
                    break;
                case AssemblyMotion.Press:
                    message = "Нажми красную кнопку на модели";
                    break;
                case AssemblyMotion.Slide:
                    message = "Сдвинь золотую задвижку";
                    break;
                case AssemblyMotion.Paint:
                    message = "Проведи несколько раз по линзе";
                    break;
                case AssemblyMotion.Start:
                    message = _mechanismAt >= 0 ? "Механизм запущен" : "Удерживай кнопку до запуска";
                    break;
                case AssemblyMotion.Decal:
                    message = "Перетащи наклейку с коврика на отмеченное место";
                    break;
                default:
                    message = "Потяни сложенную деталь вправо";
                    break;
            }
            Label(Inset(hint, 7), message, _spatialHeld > 0 ? 16 : 19, Ink, true);
            if (_spatialHeld > 0 && _spatialSnapAt < 0)
            {
                var tips = new Rect(48, 798, 384, 51);
                Panel(tips, Hex("584230"), 15);
                Label(Inset(tips, 6), "ПКМ — поворот детали · колёсико — вокруг оси\nПотяни основание или коврик, чтобы повернуть", 14, Cream, true);
            }
        }
    }
}

