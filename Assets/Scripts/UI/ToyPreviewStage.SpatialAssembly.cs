using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    readonly struct SpatialPartPose
    {
        public readonly bool Seated, InHand;
        public readonly Vector2 Screen;
        public readonly Quaternion Rotation;
        public readonly float Twist, Lift;

        public SpatialPartPose(bool seated, Vector2 screen, Quaternion rotation, bool inHand = false,
            float twist = 0, float lift = 0)
        {
            Seated = seated;
            Screen = screen;
            Rotation = rotation;
            InHand = inHand;
            Twist = twist;
            Lift = lift;
        }
    }

    readonly struct SpatialSocketFit
    {
        public readonly bool Visible, Near, Ready;
        public readonly Vector2 Screen;

        public SpatialSocketFit(bool visible, bool near, bool ready, Vector2 screen)
        {
            Visible = visible;
            Near = near;
            Ready = ready;
            Screen = screen;
        }
    }

    sealed partial class ToyPreviewStage
    {
        static readonly Quaternion SpatialCameraRotation = Quaternion.Euler(12, 0, 0);
        static readonly Vector2 SpatialCenter = new Vector2(240, 369);
        const float SpatialWidth = 480, SpatialHeight = 900;
        const float EntryDepth = .103f;
        float InsertionAngle => _key == ToyAssembly.WireBugModel || ToyMechanisms.TryGet(_key, out _) ? 0 : InitialLockAngle;
        const float GuideDistance = 101;
        const float SeatDistance = 53;
        public const float InitialLockAngle = -58;
        public const float SocketMarkRadius = 31;
        const float LockTolerance = 12;

        sealed class JointModel
        {
            public ToySocket Spec;
            public Transform Mouth, Pin;
            public Bounds PartBounds;
            public Vector3 PinLocal;
            public Quaternion PinLocalRotation;
            public MeshRenderer MouthRim;
            public readonly List<MeshRenderer> Silhouette = new List<MeshRenderer>();
        }

        JointModel[] _spatialJoints;
        Transform _spatialFixtures;
        Material _socketMetal, _socketBore, _socketKey, _socketAccent, _socketOutline;
        Mesh _sleeveMesh, _keyedSleeveMesh, _studMesh, _jointBar;
        Vector3 _spatialCamera, _spatialTarget;
        float _spatialDistance, _spatialFocal, _spatialFov;
        bool _spatialVisible;

        public bool PrepareSpatialAssembly(string key, int slot)
        {
            if (!LoadModel(key) || _workbenchParts == null) return false;
            if (_spatialJoints != null) return true;

            _spatialDistance = _radius * 4.72f;
            float unitsPerPixel = _radius / (key == ToyAssembly.WireBugModel ? 203f : 166f);
            _spatialFocal = _spatialDistance / unitsPerPixel;
            _spatialFov = 2 * Mathf.Atan(SpatialHeight / (2 * _spatialFocal)) * Mathf.Rad2Deg;
            _spatialTarget = Origin + SpatialCameraRotation * Vector3.up *
                ((SpatialCenter.y - SpatialHeight / 2) * unitsPerPixel);
            _spatialCamera = _spatialTarget - SpatialCameraRotation * Vector3.forward * _spatialDistance;

            PrepareSpatialMaterials();
            _spatialFixtures = Fixture(_model.transform, "Assembly joints");
            _spatialJoints = new JointModel[_workbenchParts.Length];
            _spatialJoints[0] = new JointModel { PartBounds = LocalBenchBounds(_workbenchParts[0].Node) };
            for (int i = 1; i < _spatialJoints.Length; i++)
            {
                var part = _workbenchParts[i];
                Transform marker = _model.transform.Find(BespokeAssembly.SocketName(i));
                var spec = marker == null ? ToySocketCatalog.Get(slot, i) :
                    new ToySocket(marker.localPosition, marker.localRotation * Vector3.forward,
                        marker.localScale.x, marker.localScale.y > .5f);
                var mouth = Fixture(_spatialFixtures, "Socket " + i);
                mouth.localPosition = spec.Position + spec.Outward * .014f;
                mouth.localRotation = spec.Rotation;
                mouth.localScale = Vector3.one * spec.Diameter;
                MeshRenderer rim = JointMesh(mouth, "Beveled mouth", spec.Round ? _sleeveMesh : _keyedSleeveMesh, _socketMetal, Vector3.zero, Vector3.one);
                JointMesh(mouth, "Deep bore", _studMesh, _socketBore, new Vector3(0,0,-.047f), new Vector3(.82f,.82f,.36f));
                if (!spec.Round)
                    JointMesh(mouth, "Key mark", _jointBar, _socketKey, new Vector3(0,.467f,.092f), new Vector3(.100f,.077f,.035f));

                Vector3 pinLocal = Quaternion.Inverse(part.RestRotation) * (spec.Position - part.RestPosition);
                Quaternion pinRotation = Quaternion.Inverse(part.RestRotation) * spec.Rotation;
                Bounds partBounds = LocalBenchBounds(part.Node);
                MeshRenderer[] original = part.Node.GetComponentsInChildren<MeshRenderer>();
                var pin = Fixture(part.Node, "Insertion pin");
                pin.localPosition = pinLocal;
                pin.localRotation = pinRotation;
                pin.localScale = Vector3.one * spec.Diameter;
                JointMesh(pin, "Tapered stud", _studMesh, _socketMetal, new Vector3(0,0,-.185f), Vector3.one);
                if (!spec.Round)
                    JointMesh(pin, "Matching key", _jointBar, _socketKey, new Vector3(0,.285f,-.176f), new Vector3(.087f,.157f,.246f));

                var joint = new JointModel
                {
                    Spec = spec, Mouth = mouth, MouthRim = rim, Pin = pin, PinLocal = pinLocal,
                    PinLocalRotation = pinRotation, PartBounds = partBounds
                };
                if (_socketOutline != null)
                    foreach (var renderer in original)
                    {
                        var filter = renderer.GetComponent<MeshFilter>();
                        if (filter?.sharedMesh == null) continue;
                        var shell = JointMesh(renderer.transform, "Fit silhouette", filter.sharedMesh, _socketOutline,
                            Vector3.zero, Vector3.one);
                        shell.enabled = false;
                        joint.Silhouette.Add(shell);
                    }
                _spatialJoints[i] = joint;
            }
            _spatialVisible = true;
            return true;
        }

        public SpatialSocketFit PoseSpatialAssembly(Quaternion orbit, SpatialPartPose[] poses, int activePart,
            int heldPart, bool seeking, bool guided)
        {
            _spatialVisible = true;
            _model.transform.rotation = orbit;
            _spatialFixtures.gameObject.SetActive(true);
            SpatialSocketFit fit = default;
            for (int i = 0; i < poses.Length; i++)
            {
                var pose = poses[i];
                var part = _workbenchParts[i];
                if (i > 0)
                {
                    JointModel joint = _spatialJoints[i];
                    joint.Mouth.gameObject.SetActive(!pose.Seated && poses[0].Seated);
                    joint.Pin.gameObject.SetActive(!pose.Seated);
                    joint.MouthRim.sharedMaterial = guided && seeking && i == activePart ? _socketKey :
                        CatalogJointMaterial(i, _socketMetal);
                    SetFitOutline(joint, false);
                }
                if (pose.Seated)
                {
                    PoseSeated(i, pose.Twist, pose.Lift);
                    continue;
                }

                JointModel socket = _spatialJoints[i];
                float scale = pose.InHand ? 1f : .65f;
                Vector3 center = SpatialAtDepth(pose.Screen, _spatialDistance - (pose.InHand ? _radius * .57f : 0));
                if (seeking && i == heldPart && i == activePart)
                {
                    Quaternion hand = pose.Rotation;
                    fit = FindSpatialFit(i, pose.Screen, ref hand, ref center);
                    if (fit.Ready) socket.MouthRim.sharedMaterial = _socketAccent;
                    SetFitOutline(socket, fit.Ready);
                    part.Node.localScale = part.RestScale;
                    part.Node.SetPositionAndRotation(center - hand * socket.PartBounds.center, hand);
                    continue;
                }
                part.Node.localScale = part.RestScale * scale;
                part.Node.SetPositionAndRotation(center - pose.Rotation * (socket.PartBounds.center * scale), pose.Rotation);
            }
            return fit;
        }

        public SpatialSocketFit SocketGuide(int part)
        {
            var spec = _spatialJoints[part].Spec;
            Vector3 mouth = _model.transform.TransformPoint(spec.Position);
            Vector3 axis = _model.transform.TransformDirection(spec.Outward);
            bool visible = Vector3.Dot(axis, (_spatialCamera - mouth).normalized) > .20f;
            return new SpatialSocketFit(visible, false, false, ProjectSpatial(mouth));
        }

        SpatialSocketFit FindSpatialFit(int part, Vector2 pointer, ref Quaternion rotation, ref Vector3 heldCenter)
        {
            JointModel joint = _spatialJoints[part];
            SpatialSocketFit guide = SocketGuide(part);
            float distance = Vector2.Distance(pointer, guide.Screen);
            if (!guide.Visible || distance >= GuideDistance) return guide;

            Vector3 entrance = _model.transform.TransformPoint(joint.Spec.Position) +
                _model.transform.TransformDirection(joint.Spec.Outward) * EntryDepth;
            Quaternion seated = _model.transform.rotation * Quaternion.AngleAxis(InsertionAngle, joint.Spec.Outward) *
                _workbenchParts[part].RestRotation;
            Vector3 center = entrance - seated * (joint.PinLocal - joint.PartBounds.center);
            float magnet = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(GuideDistance, SeatDistance, distance));
            rotation = Quaternion.Slerp(rotation, seated, magnet);
            heldCenter = Vector3.Lerp(heldCenter, center, magnet);
            return new SpatialSocketFit(true, true, distance <= SeatDistance, guide.Screen);
        }

        public Quaternion FaceSocket(Quaternion orbit, int part) =>
            FaceDirection(orbit, _spatialJoints[part].Spec.Outward);

        public bool SocketFacesDown(int part) => _spatialJoints[part].Spec.Outward.y < -.5f;

        public Quaternion FaceDirection(Quaternion orbit, Vector3 outward)
        {
            Vector3 front = SpatialCameraRotation * Vector3.back;
            Vector3 goal = (front + SpatialCameraRotation * Vector3.up * .24f).normalized;
            return Quaternion.FromToRotation(orbit * outward, goal) * orbit;
        }

        public void SocketMarks(int part, float twist, out Vector2 center, out Vector2 fixedMark, out Vector2 movingMark,
            out float screenSign)
        {
            var spec = _spatialJoints[part].Spec;
            Vector3 outward = _model.transform.TransformDirection(spec.Outward);
            Vector3 up = _model.transform.TransformDirection(spec.Rotation * Vector3.up);
            Vector3 anchor = _model.transform.TransformPoint(spec.Position);
            center = ProjectSpatial(anchor);
            Vector2 radial = ProjectSpatial(anchor + up * .17f) - center;
            Vector2 tangent = ProjectSpatial(anchor + Vector3.Cross(outward, up) * .17f) - center;
            if (radial.sqrMagnitude < 40) radial = Vector2.down;
            Vector2 clockwise = new Vector2(-radial.y, radial.x);
            float orientation = Vector2.Dot(clockwise, tangent);
            screenSign = Mathf.Abs(orientation) < 2
                ? (Vector3.Dot(outward, _spatialCamera - anchor) >= 0 ? 1 : -1)
                : Mathf.Sign(orientation);
            fixedMark = RingMark(center, radial, 0);
            movingMark = LockAligned(twist) ? fixedMark : RingMark(center, radial, twist * screenSign);
        }

        public static bool LockAligned(float twist) => Mathf.Abs(Mathf.DeltaAngle(0, twist)) <= LockTolerance;

        static Vector2 RingMark(Vector2 center, Vector2 radial, float turn)
        {
            Vector2 axis = radial.normalized;
            float angle = turn * Mathf.Deg2Rad;
            Vector2 rotated = axis * Mathf.Cos(angle) + new Vector2(-axis.y, axis.x) * Mathf.Sin(angle);
            return center + rotated * SocketMarkRadius;
        }

        void PoseSeated(int index, float twist, float lift)
        {
            var part = _workbenchParts[index];
            Vector3 position = part.RestPosition;
            Quaternion rotation = part.RestRotation;
            if (index > 0)
            {
                var joint = _spatialJoints[index].Spec;
                var around = Quaternion.AngleAxis(twist, joint.Outward);
                position = joint.Position + around * (position - joint.Position) + joint.Outward * lift;
                rotation = around * rotation;
            }
            else position += Vector3.up * lift;
            part.Node.SetLocalPositionAndRotation(position, rotation);
            part.Node.localScale = part.RestScale;
        }

        public void PartWorldPose(int part, out Vector3 position, out Quaternion rotation)
        {
            var node = _workbenchParts[part].Node;
            position = node.position;
            rotation = node.rotation;
        }

        public void SlideIntoSocket(int index, Vector3 start, Quaternion rotation, float fraction)
        {
            var part = _workbenchParts[index];
            var joint = _spatialJoints[index];
            Quaternion bent = Quaternion.AngleAxis(InsertionAngle, joint.Spec.Outward);
            Vector3 end = _model.transform.TransformPoint(joint.Spec.Position + bent * (part.RestPosition - joint.Spec.Position));
            Quaternion endRotation = _model.transform.rotation * bent * part.RestRotation;
            Vector3 entry = end + _model.transform.TransformDirection(joint.Spec.Outward) * EntryDepth;
            float lineUp = Mathf.SmoothStep(0, 1, fraction / .38f);
            float push = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.38f, 1, fraction));
            part.Node.SetPositionAndRotation(Vector3.Lerp(Vector3.Lerp(start, entry, lineUp), end, push),
                Quaternion.Slerp(rotation, endRotation, lineUp));
            part.Node.localScale = part.RestScale;
            joint.Mouth.gameObject.SetActive(fraction < .93f);
            joint.Pin.gameObject.SetActive(fraction < .93f);
            SetFitOutline(joint, fraction < .80f);
        }

        public Texture RenderSpatialAssembly()
        {
            _camera.orthographic = false;
            _camera.fieldOfView = _spatialFov;
            return RenderView(_spatialTarget, SpatialCameraRotation, 1, _spatialDistance, 576, 1080);
        }

        public static Quaternion DragSpatial(Quaternion rotation, Vector2 previous, Vector2 pointer, Vector2 pivot, float radius)
        {
            Vector3 first = Arcball(previous - pivot, radius);
            Vector3 next = Arcball(pointer - pivot, radius);
            Quaternion track = Quaternion.FromToRotation(first, next);
            return SpatialCameraRotation * track * Quaternion.Inverse(SpatialCameraRotation) * rotation;
        }

        static Vector3 Arcball(Vector2 position, float radius)
        {
            Vector2 p = new Vector2(position.x, -position.y) / radius;
            float square = p.sqrMagnitude;
            float z = square <= .5f ? Mathf.Sqrt(1 - square) : .5f / Mathf.Sqrt(square);
            return new Vector3(p.x, p.y, -z).normalized;
        }

        public static Quaternion RollSpatial(Quaternion rotation, float degrees) =>
            Quaternion.AngleAxis(degrees, SpatialCameraRotation * Vector3.forward) * rotation;

        public static Quaternion InspectPartRotation(int part) => part == 1
            ? Quaternion.Euler(-18, 54, -32) : Quaternion.Euler(24, -41, 26);

        public bool HitSpatialPart(int part, Vector2 pointer)
        {
            var node = _workbenchParts[part].Node;
            Ray ray = SpatialRay(pointer);
            var local = new Ray(node.InverseTransformPoint(ray.origin), node.InverseTransformDirection(ray.direction));
            Bounds bounds = _spatialJoints[part].PartBounds;
            bounds.Expand(.105f);
            return bounds.IntersectRay(local);
        }

        public Vector2 SpatialPartCenter(int part) =>
            ProjectSpatial(_workbenchParts[part].Node.TransformPoint(_spatialJoints[part].PartBounds.center));

        public Vector2 SpatialMouthCenter(int index) => ProjectSpatial(_model.transform.TransformPoint(_spatialJoints[index].Spec.Position));

        Vector3 SpatialAtDepth(Vector2 point, float distance) => _spatialCamera + SpatialCameraRotation * new Vector3(
            (point.x - SpatialWidth / 2) * distance / _spatialFocal,
            (SpatialHeight / 2 - point.y) * distance / _spatialFocal, distance);

        Vector2 ProjectSpatial(Vector3 point)
        {
            Vector3 camera = Quaternion.Inverse(SpatialCameraRotation) * (point - _spatialCamera);
            return new Vector2(SpatialWidth / 2 + camera.x * _spatialFocal / camera.z,
                SpatialHeight / 2 - camera.y * _spatialFocal / camera.z);
        }

        Ray SpatialRay(Vector2 pointer) => new Ray(_spatialCamera, SpatialAtDepth(pointer, 1) - _spatialCamera);

        static Bounds LocalBenchBounds(Transform node)
        {
            var renderers = node.GetComponentsInChildren<MeshRenderer>();
            var box = new Bounds(node.InverseTransformPoint(renderers[0].bounds.center), Vector3.zero);
            foreach (var renderer in renderers)
            {
                Bounds bounds = renderer.bounds;
                for (int x = -1; x <= 1; x += 2)
                for (int y = -1; y <= 1; y += 2)
                for (int z = -1; z <= 1; z += 2)
                    box.Encapsulate(node.InverseTransformPoint(bounds.center +
                        Vector3.Scale(bounds.extents, new Vector3(x,y,z))));
            }
            return box;
        }

        void LeaveSpatialAssembly()
        {
            if (!_spatialVisible) return;
            _spatialVisible = false;
            var play = _model.transform.Find("Play");
            if (play != null) play.gameObject.SetActive(false);
            HideSpatialTask();
            _model.transform.rotation = Quaternion.identity;
            _spatialFixtures.gameObject.SetActive(false);
            for (int i = 1; i < _spatialJoints.Length; i++)
            {
                _spatialJoints[i].Pin.gameObject.SetActive(false);
                SetFitOutline(_spatialJoints[i], false);
            }
            ResetWorkbenchParts();
        }

        void ClearSpatialRig()
        {
            _spatialJoints = null;
            _spatialFixtures = null;
            _spatialVisible = false;
        }

        void PrepareSpatialMaterials()
        {
            if (_socketMetal != null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            _socketMetal = JointMaterial(shader, new Color(.82f,.55f,.28f), .68f);
            _socketBore = JointMaterial(shader, new Color(.071f,.105f,.12f), .1f);
            _socketKey = JointMaterial(shader, new Color(.95f,.82f,.51f), .43f);
            _socketAccent = JointMaterial(shader, new Color(.22f,.89f,.61f), .28f);
            var outline = Resources.Load<Shader>("Sunny/ToyJointOutline");
            if (outline != null) _socketOutline = new Material(outline) { hideFlags = HideFlags.HideAndDontSave };
            var sleeve = new[] {(.49f,-.10f),(.51f,.043f),(.47f,.097f),(.32f,.087f),(.28f,.033f),(.28f,-.13f)};
            _sleeveMesh = TurnedJoint(sleeve);
            _keyedSleeveMesh = TurnedJoint(sleeve, keyed: true);
            _studMesh = TurnedJoint(new[] {(0f,-.19f),(.19f,-.19f),(.245f,-.126f),(.247f,.155f),(.222f,.191f),(0f,.192f)});
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _jointBar = cube.GetComponent<MeshFilter>().sharedMesh;
            cube.SetActive(false);
            Release(cube);
        }

        static Material JointMaterial(Shader shader, Color color, float metal)
        {
            var material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_Smoothness", .57f);
            return material;
        }

        static void SetFitOutline(JointModel joint, bool enabled)
        {
            foreach (var shell in joint.Silhouette) shell.enabled = enabled;
        }

        static Transform Fixture(Transform parent, string label)
        {
            var node = new GameObject(label) { hideFlags = HideFlags.HideAndDontSave, layer = PreviewLayer };
            node.transform.SetParent(parent, false);
            return node.transform;
        }

        static MeshRenderer JointMesh(Transform parent, string label, Mesh mesh, Material mat, Vector3 at, Vector3 scale)
        {
            Transform node = Fixture(parent, label);
            node.localPosition = at;
            node.localScale = scale;
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            return renderer;
        }

        static Mesh TurnedJoint((float radius, float depth)[] profile, bool keyed = false)
        {
            const int sides = 36;
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            for (int row = 0; row < profile.Length; row++)
            for (int side = 0; side <= sides; side++)
            {
                var p = profile[row];
                float angle = side * Mathf.PI * 2 / sides;
                float radius = p.radius;
                if (keyed && row >= 3)
                    radius += .098f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.164f, .315f, Mathf.Abs(angle - Mathf.PI / 2))));
                vertices.Add(new Vector3(Mathf.Cos(angle)*radius, Mathf.Sin(angle)*radius, p.depth));
                if (row == profile.Length - 1 || side == sides) continue;
                int a = row * (sides + 1) + side, b = a + sides + 1;
                indices.Add(a); indices.Add(a + 1); indices.Add(b + 1);
                indices.Add(a); indices.Add(b + 1); indices.Add(b);
            }
            var mesh = new Mesh {name = "Machined toy joint", hideFlags = HideFlags.HideAndDontSave};
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        void ReleaseSpatialMaterials()
        {
            if (_socketMetal != null) Release(_socketMetal);
            if (_socketBore != null) Release(_socketBore);
            if (_socketKey != null) Release(_socketKey);
            if (_socketAccent != null) Release(_socketAccent);
            if (_socketOutline != null) Release(_socketOutline);
            if (_sleeveMesh != null) Release(_sleeveMesh);
            if (_keyedSleeveMesh != null) Release(_keyedSleeveMesh);
            if (_studMesh != null) Release(_studMesh);
        }
    }
}

