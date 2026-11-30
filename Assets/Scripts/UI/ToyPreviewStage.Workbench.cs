using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    readonly struct ToyPartPose
    {
        public readonly Rect View;
        public readonly float Turn, Fold;
        public readonly bool Held;

        public ToyPartPose(Rect view, float turn = 0, float fold = 0, bool held = false)
        {
            View = view;
            Turn = turn;
            Fold = fold;
            Held = held;
        }
    }

    sealed partial class ToyPreviewStage
    {
        static readonly Quaternion BenchRotation = Quaternion.Euler(13, 22, 0);
        WorkbenchPart[] _workbenchParts;
        Rect _workbenchViewport;
        Vector3 _workbenchCameraCenter;
        float _workbenchPixelsPerUnit;

        readonly struct WorkbenchPart
        {
            public readonly Transform Node;
            public readonly Vector3 RestPosition, RestScale, Center;
            public readonly Quaternion RestRotation;
            public readonly Rect Projection;

            public WorkbenchPart(Transform node, Vector3 center, Rect projection)
            {
                Node = node;
                RestPosition = node.localPosition;
                RestRotation = node.localRotation;
                RestScale = node.localScale;
                Center = center;
                Projection = projection;
            }
        }

        void CacheWorkbenchParts()
        {
            int count = BespokeAssembly.For(_key)?.Parts.Length + 1 ?? 3;
            var parts = new WorkbenchPart[count];
            Quaternion project = Quaternion.Inverse(BenchRotation);
            for (int part = 0; part < parts.Length; part++)
            {
                var node = _model.transform.Find(BespokeAssembly.NodeName(part));
                if (node == null) return;
                var renderers = node.GetComponentsInChildren<Renderer>();
                if (renderers.Length == 0) return;
                var projection = new Bounds(project * (renderers[0].bounds.center - Origin), Vector3.zero);
                foreach (var renderer in renderers)
                {
                    Bounds bounds = renderer.bounds;
                    for (int x = -1; x <= 1; x += 2)
                    for (int y = -1; y <= 1; y += 2)
                    for (int z = -1; z <= 1; z += 2)
                        projection.Encapsulate(project * (bounds.center - Origin +
                            Vector3.Scale(bounds.extents, new Vector3(x, y, z))));
                }
                Vector3 approximateCenter = Origin + BenchRotation * projection.center;
                parts[part] = new WorkbenchPart(node, _model.transform.InverseTransformPoint(approximateCenter),
                    Rect.MinMaxRect(projection.min.x, projection.min.y, projection.max.x, projection.max.y));
            }
            _workbenchParts = parts;
        }

        public bool LayOutWorkbench(string modelKey, Rect viewport, Rect assembledBounds, Rect[] seats)
        {
            if (!LoadModel(modelKey) || _workbenchParts == null) return false;
            LeaveSpatialAssembly();
            UpdateFinishedSticker(modelKey, true);
            Rect union = _workbenchParts[0].Projection;
            for (int i = 1; i < _workbenchParts.Length; i++)
            {
                Rect rect = _workbenchParts[i].Projection;
                union = Rect.MinMaxRect(Mathf.Min(union.xMin, rect.xMin), Mathf.Min(union.yMin, rect.yMin),
                    Mathf.Max(union.xMax, rect.xMax), Mathf.Max(union.yMax, rect.yMax));
            }
            _workbenchViewport = viewport;
            _workbenchPixelsPerUnit = Mathf.Min(assembledBounds.width / union.width, assembledBounds.height / union.height) * .98f;
            Vector2 offset = (assembledBounds.center - viewport.center) / _workbenchPixelsPerUnit;
            _workbenchCameraCenter = Origin + BenchRotation * new Vector3(union.center.x - offset.x, union.center.y + offset.y, 0);
            for (int i = 0; i < seats.Length; i++)
            {
                Rect projected = _workbenchParts[i].Projection;
                Vector2 center = assembledBounds.center + Vector2.Scale(projected.center - union.center,
                    new Vector2(_workbenchPixelsPerUnit, -_workbenchPixelsPerUnit));
                Vector2 size = projected.size * _workbenchPixelsPerUnit;
                seats[i] = new Rect(center - size / 2, size);
            }
            return true;
        }

        public Texture RenderWorkbench(Rect[] seats, ToyPartPose[] poses)
        {
            for (int i = 0; i < poses.Length; i++)
            {
                WorkbenchPart part = _workbenchParts[i];
                ToyPartPose pose = poses[i];
                Rect seat = seats[i];
                if (pose.View == seat && pose.Turn == 0 && pose.Fold == 0)
                {
                    ResetPart(part);
                    continue;
                }
                float scale = pose.View.width / seat.width;
                Vector2 delta = (pose.View.center - seat.center) / _workbenchPixelsPerUnit;
                Vector3 offset = BenchRotation * new Vector3(delta.x, -delta.y, pose.Held ? -.39f : -.02f);
                Quaternion rotation = Quaternion.AngleAxis(-pose.Turn, BenchRotation * Vector3.forward) *
                    Quaternion.AngleAxis(pose.Fold, Vector3.up);
                part.Node.localPosition = part.Center + offset + rotation * ((part.RestPosition - part.Center) * scale);
                part.Node.localRotation = rotation * part.RestRotation;
                part.Node.localScale = part.RestScale * scale;
            }
            _camera.orthographic = true;
            return RenderView(_workbenchCameraCenter, BenchRotation, _workbenchViewport.height / (2 * _workbenchPixelsPerUnit),
                _radius * 4.35f, 576, 1080);
        }

#if UNITY_EDITOR
        public Texture RenderAssemblySprite(string modelKey, int visiblePart)
        {
            var seats = new Rect[BespokeAssembly.For(modelKey)?.Parts.Length + 1 ?? 3];
            if (!LayOutWorkbench(modelKey, new Rect(0, 0, 480, 900), new Rect(38, 205, 404, 490), seats)) return null;
            if (_finishedSticker != null) _finishedSticker.gameObject.SetActive(false);
            var bakedLead = _workbenchParts[0].Node.Find("Installed lead");
            if (bakedLead != null) bakedLead.gameObject.SetActive(false);
            var poses = new ToyPartPose[seats.Length];
            for (int i = 0; i < seats.Length; i++)
            {
                poses[i] = new ToyPartPose(seats[i]);
                _workbenchParts[i].Node.gameObject.SetActive(i == visiblePart);
            }
            try
            {
                _lastFrame = -1;
                return RenderWorkbench(seats, poses);
            }
            finally
            {
                foreach (var part in _workbenchParts) part.Node.gameObject.SetActive(true);
            }
        }
#endif

        void ResetWorkbenchParts()
        {
            if (_workbenchParts == null) return;
            foreach (var part in _workbenchParts) ResetPart(part);
        }

        static void ResetPart(WorkbenchPart part)
        {
            part.Node.localPosition = part.RestPosition;
            part.Node.localRotation = part.RestRotation;
            part.Node.localScale = part.RestScale;
        }
    }
}

