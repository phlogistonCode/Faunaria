using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    sealed partial class ToyPreviewStage
    {
        Transform _catalogSignal;

        Material CatalogJointMaterial(int part, Material fallback)
        {
            if (_model.transform.Find(BespokeAssembly.SocketName(part)) == null)
                return fallback;
            return part == 1 ? _socketMetal : _socketKey;
        }

        Vector3 CatalogAxis(ToyMechanism mechanism)
        {
            var joint = _spatialJoints[mechanism.Part].Spec;
            string shape = mechanism.Part == 1 ? mechanism.ShapeA : mechanism.ShapeB;
            return mechanism.Operation switch
            {
                ToyOperation.Roll => Vector3.right,
                ToyOperation.Spin or ToyOperation.Crank => mechanism.Key is "clock-09" or "festival-07" or "summit-10"
                    ? Vector3.up : shape is "Axle" or "Roller" or "Wheel" ? Vector3.right : joint.Outward,
                ToyOperation.Twist => joint.Outward,
                ToyOperation.Sweep or ToyOperation.Steer => shape == "Needle" ? joint.Outward : Vector3.up,
                ToyOperation.Swing => shape is "Bell" or "Fringe" ? Vector3.right : Vector3.up,
                ToyOperation.Open => shape is "Door" or "Shell" or "Panel" ? Vector3.up : Vector3.right,
                ToyOperation.Unfold => shape is "Wing" or "Panel" ? Vector3.forward : Vector3.right,
                ToyOperation.Squeeze => Vector3.up,
                ToyOperation.Tilt or ToyOperation.Tip or ToyOperation.Strike => Vector3.right,
                ToyOperation.Lift => Vector3.up,
                ToyOperation.Lower or ToyOperation.Pump => Vector3.down,
                ToyOperation.Press => -joint.Outward,
                ToyOperation.Slide => Vector3.right,
                _ => joint.Outward
            };
        }

        public Vector2 CatalogTravelVector(ToyMechanism mechanism, Vector2 pointer)
        {
            var joint = _spatialJoints[mechanism.Part].Spec;
            Vector3 origin = _model.transform.TransformPoint(joint.Position);
            Vector3 direction = _model.transform.TransformDirection(CatalogAxis(mechanism));
            Vector2 anchor = ProjectSpatial(origin);
            Vector2 tip = ProjectSpatial(origin + direction * .3f);
            if (!mechanism.Turns)
                return (tip - anchor).sqrMagnitude > 16 ? (tip - anchor).normalized : Vector2.up;

            Vector3 grip = _workbenchParts[mechanism.Part].Node.TransformPoint(_spatialJoints[mechanism.Part].PartBounds.center);
            Vector3 radial = Vector3.ProjectOnPlane(grip - origin, direction);
            if (radial.sqrMagnitude < .007f)
                radial = Vector3.ProjectOnPlane(SpatialAtDepth(pointer, _spatialDistance) - origin, direction);
            var tangent = ProjectSpatial(grip + Vector3.Cross(direction, radial).normalized * .28f) - ProjectSpatial(grip);
            return tangent.sqrMagnitude > 16 ? tangent.normalized : Vector2.right;
        }

        public float CatalogDrag(ToyMechanism mechanism, Vector2 from, Vector2 to, Vector2 fallback)
        {
            Vector2 delta = to - from;
            if (!mechanism.Turns) return Vector2.Dot(delta, fallback) / 70;
            var joint = _spatialJoints[mechanism.Part].Spec;
            Vector3 pivot = _model.transform.TransformPoint(joint.Position);
            Vector3 axis = _model.transform.TransformDirection(CatalogAxis(mechanism));
            Vector2 center = ProjectSpatial(pivot);
            Vector2 a = from - center, b = to - center;
            float incidence = Vector3.Dot(axis, (_spatialCamera - pivot).normalized);
            float pull = Vector2.Dot(delta, fallback);
            if (Mathf.Abs(incidence) > .45f && a.sqrMagnitude > 19 * 19 && b.sqrMagnitude > 19 * 19)
            {
                float angle = Mathf.Sign(incidence) * Vector2.SignedAngle(a, b);
                if (mechanism.Operation is ToyOperation.Spin or ToyOperation.Crank or ToyOperation.Roll)
                    return Mathf.Clamp(angle, -24, 24) / Mathf.Max(95, mechanism.Travel);
                if (Mathf.Sign(angle) == Mathf.Sign(pull))
                    return Mathf.Clamp(angle, -24, 24) / Mathf.Max(80, mechanism.Travel);
            }
            return pull / (mechanism.Operation is ToyOperation.Spin or ToyOperation.Crank ? 124 : 70);
        }

        public void PoseCatalogMechanism(ToyMechanism mechanism, float fraction, float celebration, float pump)
        {
            var part = _workbenchParts[mechanism.Part];
            Vector3 hinge = _spatialJoints[mechanism.Part].Spec.Position;
            Vector3 axis = CatalogAxis(mechanism);
            float travel = mechanism.Travel * fraction;
            bool freeSpin = mechanism.Operation is ToyOperation.Spin or ToyOperation.Crank or ToyOperation.Roll;
            if (celebration > 0 && freeSpin)
                travel += (1 - Mathf.Pow(1 - celebration, 2)) * 225;
            if (mechanism.Operation == ToyOperation.Pump)
                travel = celebration > 0 ? Mathf.Abs(Mathf.Sin(celebration * 3 * Mathf.PI)) * mechanism.Travel : pump * mechanism.Travel;
            if (mechanism.Operation == ToyOperation.Press && celebration > 0)
                travel *= 1 - Mathf.SmoothStep(0, 1, celebration);
            Quaternion turn = mechanism.Turns ? Quaternion.AngleAxis(travel, axis) : Quaternion.identity;
            Vector3 shift = mechanism.Turns ? Vector3.zero : axis * travel;
            part.Node.SetLocalPositionAndRotation(hinge + turn * (part.RestPosition - hinge) + shift, turn * part.RestRotation);

            float reaction = Mathf.SmoothStep(0, 1, fraction);
            var carried = _workbenchParts[3 - mechanism.Part];
            if (mechanism.Key is "riverpost-01" or "dino-08")
                carried.Node.localPosition = carried.RestPosition + Vector3.up * (.35f * reaction);
            else if (mechanism.Key is "clock-10" or "clock-07" or "garden-04")
                carried.Node.localRotation = Quaternion.AngleAxis(-travel * .62f,
                    mechanism.Key == "garden-04" ? Vector3.up : _spatialJoints[3 - mechanism.Part].Spec.Outward) * carried.RestRotation;
            else if (mechanism.Key == "festival-04")
            {
                Quaternion orbit = Quaternion.AngleAxis(travel, axis);
                carried.Node.localPosition = hinge + orbit * (carried.RestPosition - hinge);
            }
            if (mechanism.Operation == ToyOperation.Squeeze)
                part.Node.localScale = Vector3.Scale(part.RestScale, new Vector3(1 - .26f * reaction, 1, 1));
            if (mechanism.Operation is ToyOperation.Press or ToyOperation.Strike ||
                mechanism.Key is "garden-03" or "dino-08" or "lanterns-01" or "riverpost-04" or "aurora-08" or "cloud-06")
                PoseCatalogSignal(mechanism, part.Node.localPosition, celebration);
            if (celebration <= 0) return;
            bool rolls = mechanism.BodyShape is "Cart" or "Rover" or "Bike" or "Engine" or "Boat" or "Aircraft";
            float arc = Mathf.Sin(Mathf.PI * celebration);
            _model.transform.rotation *= Quaternion.Euler(rolls ? -2 * arc : 0, (rolls ? 24 : 8) * arc, rolls ? -6 * arc : 0);
            if (rolls)
                for (int i = 0; i < _workbenchParts.Length; i++)
                    _workbenchParts[i].Node.localPosition += new Vector3(.31f * arc, .055f * arc, -.10f * arc);
        }

        void PoseCatalogSignal(ToyMechanism mechanism, Vector3 at, float phase)
        {
            if (_catalogSignal == null)
            {
                var drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _catalogSignal = drop.transform;
                _catalogSignal.SetParent(_spatialFixtures, false);
                drop.layer = PreviewLayer;
                drop.GetComponent<Collider>().enabled = false;
                drop.GetComponent<MeshRenderer>().sharedMaterial = _socketKey;
            }
            _catalogSignal.gameObject.SetActive(phase > 0 && phase < 1);
            if (phase <= 0 || phase >= 1) return;
            bool water = mechanism.Key == "garden-03";
            float power = Mathf.Sin(Mathf.PI * phase);
            _catalogSignal.localPosition = at + (water ? new Vector3(-.19f, -.62f * phase, -.145f) :
                new Vector3(0, .12f + phase * .15f, -.17f));
            _catalogSignal.localScale = (water ? new Vector3(.061f, .10f, .061f) : Vector3.one * .12f) * power;
            var renderer = _catalogSignal.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = water ? _socketAccent : _socketKey;
        }

#if UNITY_EDITOR
        public string CheckCatalogGeometry(string key, int profile, int first, int toy)
        {
            if (!PrepareSpatialAssembly(key, profile)) throw new System.InvalidOperationException(key + " has no spatial assembly.");
            var poses = new SpatialPartPose[3];
            var locations = new Vector2[2];
            var orbit = Quaternion.Euler(SocketFacesDown(first) ? 18 : -17, -19, 8);
            for (int i = 0; i < 2; i++)
            {
                int part = i == 0 ? first : 3 - first;
                poses[0] = new SpatialPartPose(true, default, default);
                for (int p = 1; p < 3; p++)
                {
                    int order = (toy & 1) == 0 ? p : 3 - p;
                    var stock = order == 1 ? new Vector2(174, 610 + toy % 3 * 5) : new Vector2(304, 626 - toy % 3 * 5);
                    poses[p] = new SpatialPartPose(i == 1 && p == first, stock, InspectPartRotation(p));
                }
                PoseSpatialAssembly(orbit, poses, part, 0, true, false);
                var start = SocketGuide(part);
                locations[i] = start.Visible ? start.Screen : Vector2.zero;
                var facing = start.Visible ? orbit : FaceSocket(orbit, part);
                PoseSpatialAssembly(facing, poses, part, 0, true, false);
                var guide = SocketGuide(part);
                poses[part] = new SpatialPartPose(false, guide.Screen, InspectPartRotation(part), true);
                if (!PoseSpatialAssembly(facing, poses, part, part, true, false).Ready)
                    throw new System.InvalidOperationException(key + " socket " + part + " cannot accept its part.");
            }
            poses[1] = poses[2] = new SpatialPartPose(true, default, default);
            PoseSpatialAssembly(Quaternion.Euler(-13, -25, 0), poses, 1, 0, false, false);
            if (!ToyMechanisms.TryGet(key, out var mechanism)) return string.Empty;
            Vector2 grip = SpatialPartCenter(mechanism.Part);
            Vector2 tangent = CatalogTravelVector(mechanism, grip);
            PartWorldPose(mechanism.Part, out var before, out var rotation);
            PoseCatalogMechanism(mechanism, 1, .5f, .52f);
            PartWorldPose(mechanism.Part, out var after, out var turned);
            if (before == after && rotation == turned) throw new System.InvalidOperationException(key + " has a static final step.");
            var values = new[] { locations[0].x, locations[0].y, locations[1].x, locations[1].y, grip.x, grip.y, tangent.x, tangent.y };
            return string.Join(",", System.Array.ConvertAll(values, value =>
                value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)));
        }
#endif
    }
}
