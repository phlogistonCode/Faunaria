using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        SpatialPartPose[] _bespokePoses;
        BespokePuzzle _bespoke;
        readonly AudioClip[] _assemblyNotes = new AudioClip[3];

        Vector2 BespokeStock(int part, int count)
        {
            if (count <= 3) return new Vector2(240 + (part - (count + 1) * .5f) * 123, 608);
            int slot = part - 1;
            return new Vector2(123 + slot % 3 * 117, 562 + slot / 3 * 86);
        }

        void DrawBespokeWorkbench(int toy, int index, BespokeAssembly design, bool ready)
        {
            bool enter = _spatialToy != toy;
            StartSpatialWorkbench(toy);
            bool guided = GuidedAssembly(toy);
            int count = design.Parts.Length;
            bool building = index < count;
            int activePart = Mathf.Min(count, index + 1);
            if (enter) _bespokePoses = new SpatialPartPose[count + 1];
            if (_spatialStep != index)
            {
                _spatialStep = index;
                _spatialFocusAt = -10;
                _bespoke = building ? null : new BespokePuzzle(design.Finale);
                if (!building)
                {
                    _spatialFocusFrom = _spatialOrbit;
                    _spatialFocusTo = Quaternion.Euler(design.Finale is BespokeFinale.Pilot or BespokeFinale.Water or BespokeFinale.Melody ? 28 : 8, -9, 0);
                    _spatialFocusAt = Now;
                }
                else if (guided) FocusSpatialStep(toy, ToyAssembly.StepFor(toy, false, index));
            }
            UpdateSpatialFocus();

            Fill(WorkbenchViewport, Hex("A76D44"));
            Image(WorkbenchViewport, "Assembly/workbench", ScaleMode.ScaleAndCrop);
            var title = new Rect(29, 24, 422, 57);
            Plate(title, Cream, 23);
            Label(title, EggAlbum.Toys[toy].Name, 28, Ink);
            if (building)
            {
                Panel(new Rect(61, count > 3 ? 510 : 540, 358, count > 3 ? 187 : 127),
                    new Color(.075f,.12f,.08f,.45f), 22, new Color(.77f,.68f,.48f,.50f));
                if (guided)
                    Outline(new Rect(BespokeStock(activePart,count) - new Vector2(50,39),new Vector2(100,78)),Hex("F8DEAE"),13,2);
            }
            DrawBespokePaper(design, toy, index);
            PoseBespokeParts(toy, activePart, count, index, guided);

            if (building && ready && _spatialSnapAt < 0) HandleBespokeParts(toy, index, count, guided);
            if (!building)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    _bespoke.Tick(Now);
                    if (_bespoke.NextNote >= 0)
                    {
                        PlayAssemblyNote(_bespoke.NextNote);
                        _bespoke.NextNote = -1;
                    }
                    if (_bespoke.TakeClick()) PlayWireSound("seat");
                }
                _toyPreview.PoseBespokeFinale(_bespoke);
                if (ready) HandleBespokeFinale();
                if (_bespoke.Complete && Now - _bespoke.CompletedAt > 1.27f)
                {
                    FinishSpatialStep(AssemblyMotion.Bespoke);
                    return;
                }
            }
            if (building && AdvanceSpatialSnap(new AssemblyStep(activePart, AssemblyMotion.Insert))) return;

            if (Event.current.type == EventType.Repaint)
            {
                DrawToyShadow(new Rect(117, 480, 246, 17), new Vector2(.5f,.65f));
                Texture texture = _toyPreview.RenderSpatialAssembly();
                if (texture != null) GUI.DrawTexture(WorkbenchViewport,texture,ScaleMode.StretchToFill,true);
                if (building && (!_spatialFit.Ready && guided && _spatialHeld == 0 || _spatialFit.Ready))
                    DrawSpatialMarkers(toy,new AssemblyStep(activePart,AssemblyMotion.Insert),guided);
            }
            var note = new Rect(37, 725, _spatialHeld > 0 ? 287 : 406, 69);
            Plate(note,Cream,17);
            string message = building ? guided ? "Поднеси деталь к подходящему креплению" : "Порядок установки показан на вкладыше" :
                _bespoke.Complete ? design.Reward : _bespoke.Status ?? design.Task;
            Label(Inset(note,8),message,18,Ink,true);
            if (building && guided && Button(new Rect(48, 806, 108, 41),"К пазу",false,16))
                FocusSpatialStep(toy,new AssemblyStep(activePart,AssemblyMotion.Insert));
            if (building && _spatialHeld > 0 && _spatialSnapAt < 0 &&
                Button(new Rect(337, 728, 105, 64),_spatialRotateMode ? "Двигать" : "Повернуть",_spatialRotateMode,16))
                _spatialRotateMode = !_spatialRotateMode;
        }

        void DrawBespokePaper(BespokeAssembly design, int toy, int index)
        {
            int count = design.Parts.Length;
            const float width=422, height=156;
            float unfold = Mathf.SmoothStep(0,1,(Now - _workbenchEnteredAt - CapsuleAssemblyHandoff) / .48f);
            var paper = new Rect(29, 93, Mathf.Lerp(18,width,unfold),height);
            Panel(new Rect(paper.x + 3,paper.y + 6,paper.width,height),new Color(.18f,.10f,.03f,.38f),13);
            GUI.BeginGroup(paper);
            Panel(new Rect(4,2,width-8,height-4),Hex("F6E5BC"),8,Hex("D0A46F"));
            Label(new Rect(19,5,382,23),"Порядок сборки",15,Hex("76532D"),align:TextAnchor.MiddleLeft);
            float cellWidth = 386f / count;
            for (int part=0;part<count;part++)
            {
                var cell = new Rect(18 + part * cellWidth,31,cellWidth-2,75);
                if(index==part) Panel(cell,Hex("E0E6C1"),8,Hex("B2BD93"));
                Label(new Rect(cell.x+1,cell.y,18,17),index>part?"✓":(part+1).ToString(),12,Hex("76532D"));
                var image = new Rect(cell.x+7,cell.y+9,cell.width-14,31);
                DrawWorkbenchPiece(part+1,WorkbenchInstructionPiece(part+1,image));
                Label(new Rect(cell.x+2,cell.y+40,cell.width-4,34),design.Parts[part],count>4?11:13,Ink,true);
            }
            Fill(new Rect(18,111,386,1),Hex("D2AE78"));
            string finish = design.Finale switch
            {
                BespokeFinale.Optics => "◐   ◑     →     ✷",
                BespokeFinale.Signal => "●     ━     ●",
                BespokeFinale.Melody => "● ○ ○      ○ ○ ●      ○ ● ○",
                BespokeFinale.Bolt => "↑     ↓     →",
                BespokeFinale.Balance => "↻   ◇   ↔",
                BespokeFinale.Pilot => "◉   ∿   ◉   ⚑",
                BespokeFinale.Water => "◕   ◔   ●",
                _ => "✷"
            };
            Label(new Rect(19,118,123,28),index>=count?"Проверка":"После сборки",14,Hex("76532D"),align:TextAnchor.MiddleLeft);
            Label(new Rect(144,116,249,30),finish,19,Ink);
            GUI.EndGroup();
            DrawPaperRoll(paper.x+2,paper.y-2,height+4);
            DrawPaperRoll(paper.xMax-11,paper.y-2,height+4);
        }

        void PoseBespokeParts(int toy, int active, int count, int index, bool guided)
        {
            _bespokePoses[0] = new SpatialPartPose(true,default,default);
            for (int i=1;i<=count;i++)
                _bespokePoses[i] = i<=index ? new SpatialPartPose(true,default,default) :
                    new SpatialPartPose(false,i==_spatialHeld?_spatialHeldAt:BespokeStock(i,count),
                        i==_spatialHeld?_spatialHandRotation:LooseSpatialRotation(toy,i),i==_spatialHeld);
            _spatialFit=_toyPreview.PoseSpatialAssembly(_spatialOrbit,_bespokePoses,active,_spatialHeld,index<count && _spatialSnapAt<0,guided);
            if(index<count && _spatialHeld==0) _spatialFit=_toyPreview.SocketGuide(active);
        }

        void HandleBespokeParts(int toy, int index, int count, bool guided)
        {
            var evt = Event.current;
            var pointer = evt.mousePosition;
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if(evt.type==EventType.ScrollWheel && _spatialHeld>0 && SpatialInteraction.Contains(pointer))
            {
                _spatialHandRotation=ToyPreviewStage.RollSpatial(_spatialHandRotation,evt.delta.y*14);
                evt.Use();
                return;
            }
            if(evt.type==EventType.MouseDown && evt.button is 0 or 1 && GUIUtility.hotControl==0 && SpatialInteraction.Contains(pointer))
            {
                _spatialGesture = evt.button==1 && _spatialHeld>0 ? BenchGesture.Rotate : BenchGesture.Orbit;
                if(evt.button == 0)
                    for(int part=count;part>index;part--)
                    {
                        if(guided && part!=index+1 || !_toyPreview.HitSpatialPart(part,pointer) &&
                            (BespokeStock(part,count)-pointer).sqrMagnitude>32*32) continue;
                        if(_spatialHeld!=part)
                        {
                            _spatialHeld=part;
                            _spatialHeldAt=_toyPreview.SpatialPartCenter(part);
                            _spatialHandRotation=LooseSpatialRotation(toy,part);
                            _spatialRotateMode=false;
                        }
                        _spatialGesture=_spatialRotateMode?BenchGesture.Rotate:BenchGesture.Move;
                        _spatialGrabOffset=_spatialHeldAt-pointer;
                        break;
                    }
                _spatialControl=GUIUtility.hotControl=control;
                _spatialPointer=_spatialPress=pointer;
                _spatialButton=evt.button;
                _spatialFocusAt=-10;
                _spatialDragPivot=_spatialGesture==BenchGesture.Rotate?_spatialHeldAt:_toyPreview.SpatialPartCenter(0);
                evt.Use();
                return;
            }
            bool up=evt.type==EventType.MouseUp && evt.button==_spatialButton;
            if(_spatialControl!=control || GUIUtility.hotControl!=control || (!up && evt.type!=EventType.MouseDrag)) return;
            var step = new AssemblyStep(index+1,AssemblyMotion.Insert);
            ApplySpatialDrag(step,pointer);
            PoseBespokeParts(toy,index+1,count,index,guided);
            if(up)
            {
                if(_spatialFit.Ready && _spatialHeld==index+1)
                {
                    _toyPreview.PartWorldPose(index+1,out _spatialSnapStart,out _spatialSnapRotation);
                    _spatialSnapAt=Now;
                }
                else if(_spatialGesture==BenchGesture.Move)
                {
                    _spatialHeld=0;
                    _spatialRotateMode=false;
                }
                ResetSpatialInput();
            }
            evt.Use();
        }

        void HandleBespokeFinale()
        {
            var evt=Event.current;
            int control=GUIUtility.GetControlID(FocusType.Passive);
            Vector2 position=evt.mousePosition;
            if(_bespoke.Complete) return;
            if(evt.type==EventType.MouseDown && evt.button==0 && GUIUtility.hotControl==0 && SpatialInteraction.Contains(position))
            {
                int action=_toyPreview.PickBespokeAction(_bespoke,position);
                if(action<0) return;
                _spatialControl=GUIUtility.hotControl=control;
                _bespoke.Start(action,Now);
                _spatialPointer=position;
                evt.Use();
                return;
            }
            if(_spatialControl!=control || GUIUtility.hotControl!=control) return;
            if(evt.type==EventType.MouseDrag)
            {
                _bespoke.Drag(position-_spatialPointer,Now);
                _spatialPointer=position;
                evt.Use();
            }
            else if(evt.type==EventType.MouseUp && evt.button==0)
            {
                _bespoke.Release(Now);
                if(_bespoke.TakeClick()) PlayWireSound("seat");
                ResetSpatialInput();
                evt.Use();
            }
        }

        void PlayAssemblyNote(int note)
        {
            if (_wireAudio == null) _wireAudio = gameObject.AddComponent<AudioSource>();
            if (_assemblyNotes[note] == null)
            {
                const int rate = 22050;
                float frequency = note == 0 ? 523.25f : note == 1 ? 659.25f : 783.99f;
                var samples = new float[(int)(rate * .32f)];
                for (int i = 0; i < samples.Length; i++)
                {
                    float time = (float)i / rate;
                    float phase = Mathf.PI * 2 * frequency * time;
                    float envelope = Mathf.Min(1, time * 410) * Mathf.Exp(-time * 14);
                    samples[i] = envelope * (Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2.76f));
                }
                var clip = AudioClip.Create("Music box note " + note, samples.Length, 1, rate, false);
                clip.SetData(samples, 0);
                _assemblyNotes[note] = clip;
            }
            _wireAudio.PlayOneShot(_assemblyNotes[note], .32f);
        }
    }
}
