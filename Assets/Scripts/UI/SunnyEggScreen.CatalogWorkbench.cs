using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        float _catalogFraction, _catalogDemonstrateAt, _catalogPumpPosition;
        const float RareLockPoint = .57f, RareLockTolerance = .09f;
        Vector2 _catalogTangent;
        Quaternion _catalogFrom;

        void DrawCatalogWorkbench(int toy, bool ultra, int index, AssemblyStep step, ToyMechanism mechanism, bool ready)
        {
            StartSpatialWorkbench(toy);
            bool guided = GuidedAssembly(toy);
            bool inserting = step.Motion == AssemblyMotion.Insert;
            bool calibrating = step.Motion == AssemblyMotion.Calibrate;
            if (index != _spatialStep)
            {
                _spatialStep = index;
                _spatialMotion = 0;
                _catalogFraction = _catalogPumpPosition = calibrating ? 1 : 0;
                _spatialFocusAt = _catalogDemonstrateAt = -10;
                if (guided && inserting) FocusSpatialStep(toy, step);
                if (!inserting)
                {
                    _spatialFocusFrom = _spatialOrbit;
                    _spatialFocusTo = Quaternion.Euler(-13, -25, 0);
                    _spatialFocusAt = Now;
                }
            }
            UpdateSpatialFocus();
            float demo = _catalogDemonstrateAt < 0 ? -1 : Now - _catalogDemonstrateAt;
            if (demo >= 1.52f)
            {
                FinishSpatialStep(step.Motion);
                return;
            }
            if (demo >= 0)
                _spatialOrbit = Quaternion.Slerp(_catalogFrom, Quaternion.Euler(-9, -19, 0),
                    Mathf.SmoothStep(0, 1, demo / .42f));

            Fill(new Rect(0, 0, W, H), Hex("A76D44"));
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            var title = new Rect(30, 24, 420, 57);
            Plate(title, Cream, 23);
            Label(title, EggAlbum.Toys[toy].Name, 28, Ink, true);
            if (inserting)
                Panel(PartsPile, new Color(.075f, .12f, .08f, .41f), 22, new Color(.77f, .68f, .48f, .49f));
            DrawCatalogScroll(toy, ultra, index, mechanism);

            PoseSpatialWorkbench(toy, ultra, index, step);
            if (!inserting)
                _toyPreview.PoseCatalogMechanism(mechanism, _catalogFraction,
                    Mathf.InverseLerp(.42f, 1.48f, demo), calibrating ? _catalogFraction : _catalogPumpPosition);
            if (ready && _spatialSnapAt < 0 && demo < 0)
            {
                if (inserting) HandleSpatialInput(toy, ultra, index, step);
                else HandleCatalogAction(mechanism, calibrating);
            }
            if (_game.Unwrapping != UnwrapStage.Assembly || AdvanceSpatialSnap(step)) return;

            if (Event.current.type == EventType.Repaint)
            {
                DrawToyShadow(new Rect(116, 508, 248, 21), new Vector2(.5f, .66f));
                if (guided && inserting && _spatialHeld == 0)
                    Outline(Inset(WorkbenchBins[step.Part], 4), Hex("FFE0A2"), 14, 2);
                var texture = _toyPreview.RenderSpatialAssembly();
                if (texture != null) GUI.DrawTexture(WorkbenchViewport, texture, ScaleMode.StretchToFill, true);
                if (inserting && ready) DrawSpatialMarkers(toy, step, guided);
                if (guided && !inserting && demo < 0 && _spatialGesture != BenchGesture.Operate)
                    DrawWorkbenchRing(_toyPreview.SpatialPartCenter(mechanism.Part), 24, Hex("FFE0A2"), .85f);
            }
            if (!ready) return;
            var hint = new Rect(38, 716, _spatialHeld > 0 ? 282 : 404, 67);
            Plate(hint, Cream, 17);
            string message = demo >= 0 ? mechanism.Result : calibrating ? "Отведи деталь назад до зелёной риски и отпусти" : inserting
                ? guided ? "Возьми деталь с подсветкой и поднеси к пазу" : "Детали и порядок показаны на инструкции"
                : mechanism.Instruction;
            Label(Inset(hint, 8), message, 18, Ink, true);
            if (inserting && guided && Button(new Rect(45, 800, 106, 43), "К пазу", false, 16))
                FocusSpatialStep(toy, step);
            if (inserting && _spatialHeld > 0 && _spatialSnapAt < 0 &&
                Button(SpatialRotateToggle, _spatialRotateMode ? "Двигать" : "Повернуть", _spatialRotateMode, 16))
                _spatialRotateMode = !_spatialRotateMode;
            if (!inserting && demo < 0)
            {
                Panel(new Rect(143, 795, 194, 7), Hex("766F54"), 3);
                if (_catalogFraction > .005f) Panel(new Rect(143, 795, 194 * _catalogFraction, 7), Hex("EBC994"), 3);
                if (calibrating)
                {
                    float lockSize = RareLockTolerance * 194;
                    var marker = new Rect(143 + 194 * RareLockPoint - lockSize, 790, lockSize * 2, 17);
                    Panel(marker, new Color(.40f, .68f, .45f, .94f), 4);
                    if (CatalogLockReady) DrawGuideDisc(new Vector2(143 + 194 * _catalogFraction, 798), 17, Hex("BCF5B8"));
                }
            }
        }

        void DrawCatalogScroll(int toy, bool ultra, int index, ToyMechanism mechanism)
        {
            const float width = 422, height = 131;
            float eased = Mathf.SmoothStep(0, 1, (Now - _workbenchEnteredAt - CapsuleAssemblyHandoff) / .47f);
            var paper = new Rect(29, 96, Mathf.Lerp(16, width, eased), height);
            Panel(new Rect(paper.x + 3, paper.y + 6, paper.width, height), new Color(.18f, .10f, .03f, .38f), 13);
            GUI.BeginGroup(paper);
            Panel(new Rect(4, 2, width - 8, height - 4), Hex("F6E5BC"), 8, Hex("D0A46F"));
            Label(new Rect(19, 5, width - 38, 21), mechanism.Body, 15, Hex("76532D"), align: TextAnchor.MiddleLeft);
            Fill(new Rect(18, 28, width - 36, 1), Hex("D2AE78"));
            int stages = ToyAssembly.StepsFor(toy, ultra);
            float span = (width - 28) / stages;
            for (int slot = 0; slot < stages; slot++)
            {
                bool fit = slot < 2;
                int piece = ToyAssembly.StepFor(toy, ultra, slot).Part;
                var cell = new Rect(14 + slot * span, 34, span - 3, 87);
                if (slot == index) Panel(cell, Hex("E0E6C1"), 7, Hex("B2BD93"));
                if (slot > 0) Fill(new Rect(cell.x - 2, 40, 1, 73), Hex("DDC293"));
                Label(new Rect(cell.x + 3, cell.y + 3, 17, 18), slot < index ? "✓" : (slot + 1).ToString(), 13, Hex("6B572E"));
                float artWidth = (cell.width - 32) * .5f;
                DrawWorkbenchPiece(piece, WorkbenchInstructionPiece(piece, new Rect(cell.x + 18, cell.y + 4, artWidth - 6, 40)));
                Label(new Rect(cell.center.x - 4, cell.y + 7, 19, 33), fit ? "›" : slot == 3 ? "↤" : mechanism.Symbol, 21, Hex("96703C"));
                DrawWorkbenchDiagram(toy, ultra, slot + 1, new Rect(cell.xMax - artWidth - 3, cell.y + 3, artWidth, 44));
                string caption = fit ? mechanism.PartName(piece) : slot == 3 ? "Верни к риске" : mechanism.Instruction;
                Label(new Rect(cell.x + 2, cell.y + 48, cell.width - 4, 35), caption, 13, Ink, true);
            }
            GUI.EndGroup();
            DrawPaperRoll(paper.x + 2, paper.y - 2, height + 4);
            DrawPaperRoll(paper.xMax - 11, paper.y - 2, height + 4);
        }

        bool CatalogLockReady => Mathf.Abs(_catalogFraction - RareLockPoint) <= RareLockTolerance;

        void HandleCatalogAction(ToyMechanism mechanism, bool calibrating)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            Vector2 pointer = input.mousePosition;
            if (input.type == EventType.MouseDown && SpatialInteraction.Contains(pointer) &&
                GUIUtility.hotControl == 0 && input.button is 0 or 1)
            {
                bool grip = _toyPreview.HitSpatialPart(mechanism.Part, pointer);
                _spatialGesture = grip && input.button == 0 ? BenchGesture.Operate : BenchGesture.Orbit;
                _spatialControl = GUIUtility.hotControl = control;
                _spatialFocusAt = -10;
                _spatialButton = input.button;
                _spatialPress = _spatialPointer = pointer;
                _spatialDragPivot = _toyPreview.SpatialPartCenter(0);
                _catalogTangent = _toyPreview.CatalogTravelVector(mechanism, pointer);
                if (_spatialGesture == BenchGesture.Operate && !calibrating && mechanism.Operation == ToyOperation.Press)
                    _catalogFraction = .45f;
                input.Use();
                return;
            }
            bool release = input.type == EventType.MouseUp && input.button == _spatialButton;
            if (_spatialControl != control || GUIUtility.hotControl != control ||
                (!release && input.type != EventType.MouseDrag)) return;

            if (_spatialGesture == BenchGesture.Orbit)
                _spatialOrbit = ToyPreviewStage.DragSpatial(_spatialOrbit, _spatialPointer, pointer, _spatialDragPivot, 180);
            else
            {
                float progress = _toyPreview.CatalogDrag(mechanism, _spatialPointer, pointer, _catalogTangent);
                if (!calibrating && mechanism.Operation == ToyOperation.Pump)
                {
                    float next = Mathf.Clamp01(_catalogPumpPosition + progress * 1.27f);
                    _catalogFraction = Mathf.Min(1, _catalogFraction + Mathf.Abs(next - _catalogPumpPosition) / 2);
                    _catalogPumpPosition = next;
                }
                else
                {
                    _catalogFraction = Mathf.Clamp01(_catalogFraction + progress);
                }
            }
            _spatialPointer = pointer;
            if (release)
            {
                bool operating = _spatialGesture == BenchGesture.Operate;
                bool pressed = operating && mechanism.Operation == ToyOperation.Press &&
                    (pointer - _spatialPress).sqrMagnitude < 32 * 32;
                bool done = calibrating ? CatalogLockReady : _catalogFraction >= .96f || pressed;
                if (operating && done)
                {
                    _catalogFraction = calibrating ? RareLockPoint : 1;
                    _catalogFrom = _spatialOrbit;
                    _catalogDemonstrateAt = Now;
                    PlayWireSound("seat");
                }
                else if (operating && !calibrating && mechanism.Operation == ToyOperation.Press) _catalogFraction = 0;
                ResetSpatialInput();
            }
            input.Use();
        }
    }
}
