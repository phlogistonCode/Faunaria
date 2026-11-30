using System.Collections.Generic;
using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Vector2 EggVisualSize = new Vector2(82, 103);
        static readonly float EggVisualRadius = EggVisualSize.magnitude / 2;
        readonly List<EggFlight> _drops = new List<EggFlight>();

        readonly struct EggFlight
        {
            const float Gravity = 660;
            public readonly float StartTime;
            readonly Vector2 _start;
            readonly float _sideSpeed, _downSpeed, _tilt, _spin;

            public EggFlight(float startTime)
            {
                StartTime = startTime;
                _start = MachineOutlet + new Vector2(Random.Range(-8f, 8f), Random.Range(-5f, 5f));
                _sideSpeed = Random.Range(24f, 75f) * (Random.value < .5f ? -1 : 1);
                _downSpeed = Random.Range(45f, 82f);
                _tilt = Random.Range(-30f, 30f);
                _spin = Mathf.Sign(_sideSpeed) * Random.Range(105f, 230f);
            }

            public Vector2 Position(float age) =>
                _start + new Vector2(_sideSpeed * age, _downSpeed * age + .5f * Gravity * age * age);

            public float Angle(float age) => _tilt + _spin * age;

            // Use the rotated sprite's maximum extent so the whole egg can pass the viewport edge.
            public bool HasExited(float age) => age >= 0 && Position(age).y - EggVisualRadius >= H;
        }

        void FallingEggs()
        {
            if (Event.current.type != EventType.Repaint || _drops.Count == 0) return;
            var wrapper = EggWrapper(EggGame.Ordinary);
            if (wrapper == null) return;

            float now = Now;
            var matrix = GUI.matrix;
            foreach (var drop in _drops)
            {
                float age = now - drop.StartTime;
                if (age < 0 || drop.HasExited(age)) continue;
                Vector2 center = drop.Position(age);
                GUI.matrix = matrix * Matrix4x4.TRS(center, Quaternion.AngleAxis(drop.Angle(age), Vector3.forward), Vector3.one)
                    * Matrix4x4.Translate(-center);
                GUI.DrawTexture(new Rect(center - EggVisualSize / 2, EggVisualSize), wrapper, ScaleMode.StretchToFill, true);
            }
            GUI.matrix = matrix;
        }
    }
}

