using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect BasePlacement = new Rect(122, 267, 236, 221);
        static readonly Vector2 PiledBaseCenter = new Vector2(240, 570);
        int _setupPart = -1, _setupControl;
        Vector2 _setupPointer, _setupOffset;

        void CancelBaseSetup()
        {
            if (_setupControl != 0) _releasePointer = true;
            _setupControl = 0;
            _setupPart = -1;
        }

        Vector2 SetupPartCenter(int toy, int part) => part == 0 ? PiledBaseCenter : LoosePartCenter(toy, part);

        Vector2 SetupCenterAt(int toy, int part) => _setupPart == part
            ? _setupPointer + _setupOffset : SetupPartCenter(toy, part);

        void DrawBaseSetup(int toy, bool ultra, int count, Rect model, bool spatial, bool ready)
        {
            DrawWorkbenchSurface(false, 0, count, ultra, spatial, preparing: true);
            Panel(BasePlacement, new Color(.13f, .19f, .13f, .29f), 25);
            if (spatial)
            {
                StartSpatialWorkbench(toy);
                for (int part = 0; part < _spatialPoses.Length; part++)
                {
                    Quaternion rotation = part == 0 ? Quaternion.Euler(-13, 27, -8) : LooseSpatialRotation(toy, part);
                    _spatialPoses[part] = new SpatialPartPose(false, SetupCenterAt(toy, part), rotation, _setupPart == part);
                }
                _toyPreview.PoseSpatialAssembly(_spatialOrbit, _spatialPoses, 0, -1, false, false);
            }

            if (ready && !_instructionsOpen && HandleBaseSetup(toy, model, spatial)) return;

            if (Event.current.type == EventType.Repaint)
            {
                bool onMat = _setupPart == 0 && BasePlacement.Contains(_setupPointer);
                Outline(Inset(BasePlacement, 3), onMat ? Hex("8CE7AB") : new Color(.77f,.73f,.48f,.44f), 22, onMat ? 3 : 1.25f);
                for (int part = 0; part < 3; part++)
                {
                    if (_setupPart == part) continue;
                    Vector2 at = SetupPartCenter(toy, part);
                    DrawToyShadow(new Rect(at.x - 40, at.y + 25, 80, 11), new Vector2(.5f, .65f));
                }

                if (spatial)
                {
                    Texture view = _toyPreview.RenderSpatialAssembly();
                    if (view != null) GUI.DrawTexture(WorkbenchViewport, view, ScaleMode.StretchToFill, true);
                }
                else
                {
                    for (int part = 0; part < 3; part++)
                        if (_setupPart != part) DrawSetupSprite(part, SetupSpriteRect(toy, part, model));
                    if (_setupPart >= 0) DrawSetupSprite(_setupPart, SetupSpriteRect(toy, _setupPart, model));
                }
                DrawWorkbenchSlip(WorkbenchSlip, ultra, true);
            }

            if (ready && GUI.Button(WorkbenchSlip, GUIContent.none, GUIStyle.none))
            {
                CancelBaseSetup();
                _instructionsOpen = !_instructionsOpen;
            }
            if (_instructionsOpen) DrawWorkbenchInstructions(toy, ultra, 0, count, preparing: true);
            else
            {
                var hint = new Rect(216, 710, 220, 80);
                Plate(hint, Cream, 15);
                Label(Inset(hint, 8), "Начни со схемы. Перенеси основу на коврик.", 18, Ink, true);
            }
        }

        Rect SetupSpriteRect(int toy, int part, Rect model)
        {
            Vector2 at = SetupCenterAt(toy, part);
            Rect bounds = WorkbenchTarget(model, part);
            return FitWorkbenchRect(new Rect(at - new Vector2(70, 39), new Vector2(140, 78)),
                bounds.width / Mathf.Max(1, bounds.height));
        }

        void DrawSetupSprite(int part, Rect bounds)
        {
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(part == 1 ? -17 : part == 2 ? 18 : -9, bounds.center);
            DrawWorkbenchPiece(part, bounds);
            GUI.matrix = matrix;
        }

        bool HandleBaseSetup(int toy, Rect model, bool spatial)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            var input = Event.current;
            Vector2 pointer = input.mousePosition;
            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0 &&
                Inset(PartsPile, -18).Contains(pointer))
            {
                float nearest = float.PositiveInfinity;
                for (int part = 0; part < 3; part++)
                {
                    Vector2 at = SetupPartCenter(toy, part);
                    float distance = (pointer - at).sqrMagnitude;
                    bool hit = spatial ? _toyPreview.HitSpatialPart(part, pointer) : Inset(SetupSpriteRect(toy, part, model), -11).Contains(pointer);
                    if ((!hit && distance > 33 * 33) || distance >= nearest) continue;
                    _setupPart = part;
                    nearest = distance;
                }
                if (_setupPart < 0) return false;
                _setupControl = GUIUtility.hotControl = control;
                _setupPointer = pointer;
                _setupOffset = SetupPartCenter(toy, _setupPart) - pointer;
                input.Use();
            }
            else if (_setupControl == control && GUIUtility.hotControl == control)
            {
                if (input.type == EventType.MouseDrag)
                {
                    _setupPointer = pointer;
                    input.Use();
                }
                else if (input.type == EventType.MouseUp && input.button == 0)
                {
                    bool fitted = _setupPart == 0 && BasePlacement.Contains(pointer) && _game.PrepareAssemblyBase();
                    _setupPart = -1;
                    _setupControl = GUIUtility.hotControl = 0;
                    input.Use();
                    if (fitted)
                    {
                        _workbenchClickAt = Now;
                        Save();
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
