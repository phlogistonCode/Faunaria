using System;
using System.Collections.Generic;
using UnityEngine;

namespace Faunaria.Core
{
    public enum ToyOperation { Twist, Spin, Crank, Steer, Unfold, Lift, Tilt, Extend, Sweep, Press, Slide, Tip, Roll, Swing, Open, Squeeze, Lower, Pump, Strike }

    public sealed class ToyMechanism
    {
        public readonly string Key, BodyShape, ShapeA, ShapeB, Body, PartA, PartB, Instruction, Result;
        public readonly int Part;
        public readonly ToyOperation Operation;

        internal ToyMechanism(string[] columns)
        {
            Key = columns[0];
            BodyShape = columns[1];
            ShapeA = columns[2];
            ShapeB = columns[3];
            Body = columns[4];
            PartA = columns[5];
            PartB = columns[6];
            Part = int.Parse(columns[7]);
            Operation = (ToyOperation)Enum.Parse(typeof(ToyOperation), columns[8]);
            Instruction = columns[9];
            Result = columns[10];
        }

        public string PartName(int part) => part == 0 ? Body : part == 1 ? PartA : PartB;
        public bool Turns => Operation is ToyOperation.Twist or ToyOperation.Spin or ToyOperation.Crank or ToyOperation.Sweep or
            ToyOperation.Roll or ToyOperation.Steer or ToyOperation.Unfold or ToyOperation.Tilt or ToyOperation.Tip or
            ToyOperation.Swing or ToyOperation.Open or ToyOperation.Squeeze or ToyOperation.Strike;
        public float Travel => Operation switch
        {
            ToyOperation.Crank => 222, ToyOperation.Spin => 168, ToyOperation.Roll => 112,
            ToyOperation.Open => 75, ToyOperation.Unfold => 63, ToyOperation.Twist => 55,
            ToyOperation.Sweep => 44, ToyOperation.Steer => 36, ToyOperation.Swing => 33,
            ToyOperation.Tip => 39, ToyOperation.Tilt => 31, ToyOperation.Squeeze => 23, ToyOperation.Strike => 46,
            ToyOperation.Press => .08f, ToyOperation.Pump => .12f, ToyOperation.Slide => .28f,
            ToyOperation.Extend => .23f, _ => .205f
        };

        public string Symbol => Operation switch
        {
            ToyOperation.Open or ToyOperation.Unfold => "↗",
            ToyOperation.Lift => "↑",
            ToyOperation.Press or ToyOperation.Strike or ToyOperation.Lower => "↓",
            ToyOperation.Pump => "↕",
            ToyOperation.Slide or ToyOperation.Extend => "→",
            _ => "↻"
        };
    }

    public static class ToyMechanisms
    {
        static Dictionary<string, ToyMechanism> _entries;

        public static bool TryGet(string key, out ToyMechanism mechanism)
        {
            _entries ??= Load();
            return _entries.TryGetValue(key, out mechanism);
        }

        static Dictionary<string, ToyMechanism> Load()
        {
            var index = new Dictionary<string, ToyMechanism>(StringComparer.Ordinal);
            var source = Resources.Load<TextAsset>("Sunny/Assembly/catalog");
            if (source == null) return index;
            foreach (string raw in source.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var columns = line.Split('|');
                if (columns.Length != 11) throw new FormatException("Invalid toy assembly entry: " + line);
                var mechanism = new ToyMechanism(columns);
                if (mechanism.Part is < 1 or > 2) throw new FormatException("Invalid actuator part: " + line);
                index.Add(mechanism.Key, mechanism);
            }
            return index;
        }
    }
}
