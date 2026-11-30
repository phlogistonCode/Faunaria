using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    readonly struct SpatialTaskGuide
    {
        public readonly Vector2 Target, Direction;
        public readonly bool Visible;
        public SpatialTaskGuide(Vector2 target, Vector2 direction, bool visible)
        { Target = target; Direction = direction; Visible = visible; }
    }

    sealed partial class ToyPreviewStage
    {
        public static readonly Vector2 StickerOnMat = new Vector2(337, 611);

        readonly struct FinishSpec
        {
            public readonly Vector3 At, Face;
            public readonly bool Vertical;
            public readonly float Size;
            public readonly string PaintMesh;
            public FinishSpec(float x, float y, float z, float size, string paint = null, bool edge = false, bool vertical = false)
            {
                At = new Vector3(x,y,z);
                Face = edge ? Vector3.left : Vector3.back;
                Size = size;
                Vertical = vertical;
                PaintMesh = paint;
            }
        }

        static readonly FinishSpec[] Finishes =
        {
            new FinishSpec(.143f,-.184f,-.322f,.115f),
            new FinishSpec(0,-.038f,-.376f,.124f),
            new FinishSpec(.100f,-.146f,-.356f,.086f),
            new FinishSpec(0,-.162f,-.445f,.155f),
            new FinishSpec(0,.297f,-.474f,.29f,"Violet glass sphere"),
            new FinishSpec(-.803f,-.088f,.14f,.110f,edge:true),
            new FinishSpec(0,.395f,-.428f,.32f,"Blue dome"),
            new FinishSpec(.124f,-.252f,-.406f,.105f),
            new FinishSpec(0,-.165f,-.309f,.118f),
            new FinishSpec(.071f,.142f,-.401f,.110f),
            new FinishSpec(0,-.34f,-.34f,.115f), new FinishSpec(-.10f,-.035f,-.24f,.11f),
            new FinishSpec(-.32f,-.065f,-.27f,.105f), new FinishSpec(-.424f,.045f,-.187f,.103f,vertical:true),
            new FinishSpec(-.15f,-.066f,-.31f,.103f), new FinishSpec(0,.325f,-.456f,.10f),
            new FinishSpec(0,.42f,-.17f,.19f,"Cut turquoise prism"), new FinishSpec(0,.064f,-.262f,.102f)
        };

        Transform _taskProps, _taskActuator, _taskSticker, _taskSpark, _finishedSticker;
        Transform _taskRotor;
        Quaternion _taskRotorRest;
        Renderer _paintTarget, _taskIndicator;
        Material _taskYellow, _taskVermilion, _taskBlue;
        MaterialPropertyBlock _paintProperties;
        AssemblyMotion _taskMotion;
        Vector3 _taskAt;
        Quaternion _taskRotation;
        int _taskSlot = -1, _finishedStickerSlot = -1;

        public Quaternion FaceFinish(Quaternion orbit, int slot) => FaceDirection(orbit, Finishes[slot].Face);

        public SpatialTaskGuide PoseSpatialTask(int slot, AssemblyMotion motion, float progress, bool held,
            Vector2 pointer, float afterStart, bool stickerApplied)
        {
            UpdateFinishedSticker(_key, stickerApplied);
            if (motion is AssemblyMotion.Insert or AssemblyMotion.Turn or AssemblyMotion.Unfold)
            {
                HideSpatialTask();
                return default;
            }
            PrepareSpatialTask(slot, motion);
            var spec = Finishes[slot];
            _taskProps.gameObject.SetActive(true);
            Vector3 normal = _model.transform.TransformDirection(spec.Face);
            Vector3 target = _model.transform.TransformPoint(_taskAt);
            Vector2 screen = ProjectSpatial(target);
            Vector2 projectedTangent = ProjectSpatial(_model.transform.TransformPoint(_taskAt + TaskTravel(spec))) - screen;
            bool visible = Vector3.Dot(normal, (_spatialCamera - target).normalized) > .16f;
            switch (motion)
            {
                case AssemblyMotion.Slide:
                    _taskActuator.localPosition = Quaternion.Inverse(_taskRotation) * TaskTravel(spec) * progress;
                    if (spec.Vertical) PoseSeated(1, 0, .155f * progress);
                    screen = ProjectSpatial(_taskActuator.position);
                    break;
                case AssemblyMotion.Press:
                case AssemblyMotion.Start:
                    _taskActuator.localPosition = Vector3.back * (held ? .025f + progress * .018f : 0);
                    _taskIndicator.sharedMaterial = afterStart >= 0 ? _socketAccent : _taskVermilion;
                    if (motion == AssemblyMotion.Start) PoseStartEffect(afterStart);
                    break;
                case AssemblyMotion.Paint:
                    PosePaint(progress);
                    break;
                case AssemblyMotion.Decal:
                    PoseLooseSticker(held, pointer, screen);
                    break;
            }
            return new SpatialTaskGuide(screen, projectedTangent.normalized, visible);
        }

        void PrepareSpatialTask(int slot, AssemblyMotion motion)
        {
            if (_taskProps != null && _taskSlot == slot && _taskMotion == motion) return;
            if (_taskProps != null)
            {
                HideSpatialTask();
                Release(_taskProps.gameObject);
            }
            PrepareTaskMaterials();
            _taskSlot = slot;
            _taskMotion = motion;
            ResetTaskRotor();
            _taskActuator = _taskSticker = _taskSpark = null;
            _paintTarget = _taskIndicator = null;
            var spec = Finishes[slot];
            _taskAt = spec.At;
            _taskRotation = Quaternion.LookRotation(spec.Face, Vector3.up);
            _taskProps = Fixture(_model.transform, "Active assembly operation");
            _taskProps.SetLocalPositionAndRotation(_taskAt, _taskRotation);

            switch (motion)
            {
                case AssemblyMotion.Press:
                case AssemblyMotion.Start:
                    JointMesh(_taskProps,"Button collar",_sleeveMesh,_socketMetal,Vector3.zero,Vector3.one*spec.Size);
                    _taskActuator = Fixture(_taskProps,"Sprung button");
                    _taskIndicator = JointMesh(_taskActuator,"Enamel button",_studMesh,_taskVermilion,Vector3.forward*.019f,
                        new Vector3(spec.Size*1.35f,spec.Size*1.35f,.078f));
                    if (motion == AssemblyMotion.Start)
                    {
                        _taskSpark = Fixture(_model.transform,"Operating mechanism");
                        _taskSpark.gameObject.SetActive(false);
                        BuildStartEffect(slot);
                    }
                    break;
                case AssemblyMotion.Slide:
                    var rails = Fixture(_taskProps,"Recessed slide");
                    rails.localPosition = Quaternion.Inverse(_taskRotation) * TaskTravel(spec) / 2;
                    if (spec.Vertical) rails.localRotation = Quaternion.Euler(0,0,90);
                    JointMesh(rails,"Slider track",_jointBar,_socketBore,Vector3.zero,new Vector3(.25f,.080f,.026f));
                    JointMesh(rails,"Slide rail",_jointBar,_socketMetal,new Vector3(0,-.039f,-.012f),new Vector3(.25f,.013f,.030f));
                    _taskActuator = Fixture(_taskProps,"Moving slider");
                    JointMesh(_taskActuator,"Enamel slider",_jointBar,_taskYellow,Vector3.forward*.027f,new Vector3(.071f,.084f,.041f));
                    break;
                case AssemblyMotion.Paint:
                    foreach (var renderer in _model.GetComponentsInChildren<MeshRenderer>())
                        if (renderer.name == spec.PaintMesh) { _paintTarget = renderer; break; }
                    break;
                case AssemblyMotion.Decal:
                    _taskSticker = Fixture(_taskProps,"Sticker on backing");
                    MakeSticker(_taskSticker, spec.Size * 1.16f);
                    break;
            }
        }

        void PosePaint(float progress)
        {
            if (_paintTarget == null) return;
            _paintProperties ??= new MaterialPropertyBlock();
            Color paint = _paintTarget.sharedMaterial.GetColor("_BaseColor");
            _paintProperties.SetColor("_BaseColor", Color.Lerp(new Color(.79f,.77f,.70f),paint,progress));
            _paintTarget.SetPropertyBlock(_paintProperties);
        }

        static Vector3 TaskTravel(FinishSpec spec) => (spec.Vertical ? Vector3.up : Vector3.Cross(spec.Face, Vector3.up)) * .185f;

        void PoseLooseSticker(bool held, Vector2 pointer, Vector2 target)
        {
            Vector2 at = held ? pointer : StickerOnMat;
            float near = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(66, 35, Vector2.Distance(at, target)));
            if (!held) near = 0;
            Quaternion front = SpatialCameraRotation * Quaternion.Euler(0,180,0);
            var targetRotation = _taskProps.rotation;
            Vector3 from = SpatialAtDepth(at,_spatialDistance - _radius*.61f);
            Vector3 to = _taskProps.position + _taskProps.forward*.012f;
            _taskSticker.SetPositionAndRotation(Vector3.Lerp(from,to,near),Quaternion.Slerp(front,targetRotation,near));
            _taskSticker.localScale = Vector3.one * Mathf.Lerp(1.34f,1,near);
        }

        void BuildStartEffect(int slot)
        {
            if (slot == 15)
            {
                _taskRotor = _workbenchParts[1].Node.Find("Sail spider");
                if (_taskRotor != null) _taskRotorRest = _taskRotor.localRotation;
                return;
            }
            if (slot == 10)
            {
                _taskSpark.localPosition = new Vector3(0,.15f,-.285f);
                _taskSpark.localRotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                JointMesh(_taskSpark, "Working light", _studMesh, _taskYellow, Vector3.zero,
                    new Vector3(.31f,.38f,.022f));
                return;
            }
            if (slot is 1 or 9)
            {
                _taskSpark.localPosition = slot == 1 ? new Vector3(0,-.79f,0) : new Vector3(.72f,-.015f,.075f);
                _taskSpark.localRotation = Quaternion.FromToRotation(Vector3.forward, slot == 1 ? Vector3.down : Vector3.right);
                JointMesh(_taskSpark,"Engine plume",_studMesh,_taskVermilion,Vector3.forward*.126f,new Vector3(.40f,.40f,1.06f));
                JointMesh(_taskSpark,"Bright exhaust",_studMesh,_taskYellow,Vector3.forward*.168f,new Vector3(.245f,.245f,.72f));
            }
            else
            {
                _taskSpark.localPosition = new Vector3(-.805f,-.14f,0);
                _taskSpark.localRotation = Quaternion.LookRotation(Vector3.left,Vector3.up);
                for(int side=-1;side<=1;side+=2)
                    JointMesh(_taskSpark,"Headlight test",_studMesh,_taskYellow,new Vector3(side*.148f,0,.005f),new Vector3(.185f,.185f,.086f));
            }
        }

        void PoseStartEffect(float afterStart)
        {
            if (_taskSpark == null) return;
            _taskSpark.gameObject.SetActive(afterStart >= 0);
            if(afterStart < 0) return;
            if (_taskRotor != null)
                _taskRotor.localRotation = _taskRotorRest * Quaternion.Euler(0,0,-940 * afterStart * afterStart);
            float ignition = Mathf.Clamp01(afterStart/.18f);
            float tremor = 1 + .10f*Mathf.Sin(afterStart*44);
            _taskSpark.localScale = new Vector3(ignition,ignition,Mathf.Max(.01f,ignition*tremor));
        }

        void UpdateFinishedSticker(string key, bool show)
        {
            int slot = key switch { "mini-04" => 3, "mini-09" => 8, "riverpost-02" => 14, "riverpost-05" => 17, _ => -1 };
            if(slot < 0) return;
            if(_finishedSticker == null || _finishedStickerSlot != slot)
            {
                PrepareTaskMaterials();
                var spec = Finishes[slot];
                _finishedSticker = Fixture(_model.transform,"Applied collector sticker");
                _finishedSticker.localPosition = spec.At + spec.Face * .013f;
                _finishedSticker.localRotation = Quaternion.LookRotation(spec.Face,Vector3.up);
                _finishedStickerSlot = slot;
                MakeSticker(_finishedSticker,spec.Size);
            }
            _finishedSticker.gameObject.SetActive(show);
        }

        void MakeSticker(Transform sticker, float size)
        {
            JointMesh(sticker,"Paper backing",_studMesh,_taskYellow,Vector3.zero,new Vector3(size*2,size*2,.011f));
            JointMesh(sticker,"Blue print",_studMesh,_taskBlue,Vector3.forward*.003f,new Vector3(size*1.61f,size*1.61f,.011f));
            for(int i=0;i<4;i++)
            {
                float angle=i*Mathf.PI/2;
                var glint=JointMesh(sticker,"Printed star",_jointBar,_taskYellow,
                    new Vector3(Mathf.Sin(angle)*size*.095f,Mathf.Cos(angle)*size*.095f,.006f),
                    new Vector3(size*.098f,size*.283f,.004f));
                glint.transform.localEulerAngles = Vector3.forward * (i*90 + 45);
            }
        }

        void PrepareTaskMaterials()
        {
            if(_taskYellow != null) return;
            PrepareSpatialMaterials();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            _taskYellow = JointMaterial(shader,new Color(1,.74f,.27f),.10f);
            _taskVermilion = JointMaterial(shader,new Color(.84f,.24f,.16f),.16f);
            _taskBlue = JointMaterial(shader,new Color(.14f,.44f,.66f),.04f);
        }

        void HideSpatialTask()
        {
            if(_paintTarget != null) _paintTarget.SetPropertyBlock(null);
            if(_taskProps != null) _taskProps.gameObject.SetActive(false);
            if(_taskSpark != null) _taskSpark.gameObject.SetActive(false);
            if (_taskRotor != null) _taskRotor.localRotation = _taskRotorRest;
        }

        void ResetTaskRotor()
        {
            if (_taskRotor != null) _taskRotor.localRotation = _taskRotorRest;
            _taskRotor = null;
        }

        void ClearSpatialTask()
        {
            _taskProps = _taskSpark = _finishedSticker = null;
            _taskRotor = null;
            _paintTarget = null;
            _taskSlot = _finishedStickerSlot = -1;
        }

        void ReleaseTaskMaterials()
        {
            if(_taskYellow != null) Release(_taskYellow);
            if(_taskVermilion != null) Release(_taskVermilion);
            if(_taskBlue != null) Release(_taskBlue);
        }
    }
}

