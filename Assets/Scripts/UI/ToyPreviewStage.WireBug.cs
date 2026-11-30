using System.Collections.Generic;
using UnityEngine;

namespace Faunaria.UI
{
    sealed partial class ToyPreviewStage
    {
        const int WireSamples = 24;
        Material _wireCopper, _wireInsulator;
        LineRenderer _looseWire;
        MeshRenderer _wirePlug;
        Transform _installedWire, _wireOutlet, _wireTerminal, _wireReel, _wireGrip, _wireFitting;
        Transform[] _wireLegs;
        Vector3 _wireModelRest;

        public bool PrepareWireBugMechanism()
        {
            if (_wireGrip != null) return true;
            var body = _workbenchParts[0].Node;
            var spool = _workbenchParts[1].Node;
            _installedWire = body.Find("Installed lead");
            _wireTerminal = body.Find("Wire terminal");
            _wireOutlet = spool.Find("Wire outlet");
            _wireReel = spool.Find("Winding drum");
            _wireGrip = _workbenchParts[2].Node.Find("Winding grip");
            if (_installedWire == null || _wireTerminal == null || _wireOutlet == null || _wireReel == null || _wireGrip == null)
            {
                _wireGrip = null;
                return false;
            }
            var legs = new List<Transform>();
            foreach (Transform node in body)
                if (node.name == "Leg linkage") legs.Add(node);
            _wireLegs = legs.ToArray();
            _wireModelRest = _model.transform.localPosition;
            Shader paint = Shader.Find("Universal Render Pipeline/Lit");
            _wireCopper ??= JointMaterial(paint, new Color(.56f,.22f,.092f), .51f);
            _wireInsulator ??= JointMaterial(paint, new Color(.384f,.741f,.667f), .07f);
            _looseWire = Fixture(_model.transform, "Free copper wire").gameObject.AddComponent<LineRenderer>();
            _looseWire.sharedMaterial = _wireCopper;
            _looseWire.useWorldSpace = false;
            _looseWire.alignment = LineAlignment.View;
            _looseWire.widthMultiplier = .022f;
            _looseWire.positionCount = WireSamples;
            _looseWire.numCapVertices = 5;
            _looseWire.generateLightingData = true;
            _wireFitting = Fixture(_looseWire.transform, "Wire terminal plug");
            _wirePlug = JointMesh(_wireFitting, "Contact pin", _studMesh, _socketMetal,
                Vector3.forward * .018f, new Vector3(.049f,.049f,.085f));
            JointMesh(_wireFitting, "Ceramic plug collar", _studMesh, _wireInsulator,
                Vector3.back * .020f, new Vector3(.077f,.077f,.037f));
            _looseWire.gameObject.SetActive(false);
            return true;
        }

        Vector3 FreeWireTip => _wireOutlet.localPosition + new Vector3(-.035f,-.056f,-.167f);

        public Vector2 WireTerminalScreen => ProjectSpatial(_wireTerminal.position);
        public Vector2 WireTipScreen => ProjectSpatial(_model.transform.TransformPoint(FreeWireTip));

        public Vector2 WireGroundContact()
        {
            Vector2 middle = Vector2.zero;
            float edge = 0;
            foreach (Transform leg in _wireLegs)
            {
                Transform boot = leg.Find("Copper boot");
                Vector2 point = ProjectSpatial(boot != null ? boot.position : leg.position);
                middle += point;
                edge = Mathf.Max(edge, point.y);
            }
            return _wireLegs.Length > 0 ? new Vector2(middle.x / _wireLegs.Length, edge + 8) : new Vector2(240, 495);
        }

        public bool CanAttachWire(Vector2 pointer) =>
            (pointer - WireTerminalScreen).sqrMagnitude <= 27 * 27 &&
            Vector3.Dot(_model.transform.TransformDirection(Vector3.back), (_spatialCamera - _wireTerminal.position).normalized) > .22f;

        public bool WireKeyAngle(Vector2 pointer, out float angle, out float clockwise)
        {
            var pose = _model.transform;
            var pivot = new Vector3(_wireGrip.localPosition.x, -.07f, .028f);
            Vector2 center = ProjectSpatial(pose.TransformPoint(pivot));
            Vector2 u = ProjectSpatial(pose.TransformPoint(pivot + Vector3.up * .12f)) - center;
            Vector2 v = ProjectSpatial(pose.TransformPoint(pivot + Vector3.forward * .12f)) - center;
            float determinant = u.x * v.y - u.y * v.x;
            Vector2 d = pointer - center;
            angle = 0;
            clockwise = Mathf.Sign(determinant);
            if (Mathf.Abs(determinant) < 70 || d.sqrMagnitude < 9 * 9) return false;
            float x = (d.x * v.y - d.y * v.x) / determinant;
            float y = (u.x * d.y - u.y * d.x) / determinant;
            angle = Mathf.Atan2(y, x) * Mathf.Rad2Deg;
            return true;
        }

        public void PoseWireBug(int stage, bool routing, Vector2 pointer, float keyTurn, float running)
        {
            bool loose = stage == 2;
            _installedWire.gameObject.SetActive(stage >= 3);
            _looseWire.gameObject.SetActive(loose);
            if (loose)
            {
                Vector3 start = _wireOutlet.localPosition;
                var restTip = FreeWireTip;
                Vector3 tip = restTip;
                bool attached = routing && CanAttachWire(pointer);
                if (routing)
                {
                    float depth = _spatialDistance - _radius * .40f;
                    tip = _model.transform.InverseTransformPoint(SpatialAtDepth(pointer, depth));
                    if (attached) tip = _wireTerminal.localPosition + Vector3.back * .051f;
                }
                Vector3 first = start + new Vector3(-.062f,-.014f,-.125f);
                Vector3 second = tip + new Vector3(.084f,-.055f,-.031f);
                for (int i = 0; i < WireSamples; i++)
                {
                    float t = i / (WireSamples - 1f), a = 1 - t;
                    _looseWire.SetPosition(i, start * (a*a*a) + first * (3*a*a*t) + second * (3*a*t*t) + tip * (t*t*t));
                }
                _wireFitting.localPosition = tip;
                _wireFitting.localRotation = Quaternion.LookRotation((tip - second).normalized, Vector3.up);
                _wirePlug.sharedMaterial = attached ? _socketAccent : _socketMetal;
            }
            if (stage < 3) return;

            float run = Mathf.Clamp01(running);
            float keyAngle = keyTurn * (1 - run);
            PoseSeated(2, keyAngle, 0);
            _wireReel.localRotation = Quaternion.AngleAxis(keyAngle * .52f + run * 510, Vector3.right);
            if (run > 0)
            {
                float phase = run * Mathf.PI * 9;
                float travel = Mathf.SmoothStep(0, .46f, run);
                _model.transform.localPosition = _wireModelRest + _model.transform.localRotation * new Vector3(-travel, Mathf.Abs(Mathf.Sin(phase)) * .020f, 0);
                for (int i = 0; i < _wireLegs.Length; i++)
                    _wireLegs[i].localRotation = Quaternion.Euler(0, Mathf.Sin(phase + i * Mathf.PI) * (9 - 6 * run), 0);
            }
        }

        void RestoreWireBugPresentation()
        {
            if (_wireGrip == null) return;
            _installedWire.gameObject.SetActive(true);
            _looseWire.gameObject.SetActive(false);
            _model.transform.localPosition = _wireModelRest;
            _wireReel.localRotation = Quaternion.identity;
            foreach (var leg in _wireLegs) leg.localRotation = Quaternion.identity;
        }

        void ClearWireBugRig()
        {
            _wireGrip = _wireOutlet = _wireTerminal = _installedWire = _wireReel = _wireFitting = null;
            _looseWire = null;
            _wirePlug = null;
            _wireLegs = null;
        }
    }
}
