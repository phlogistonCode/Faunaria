using UnityEngine;

namespace Faunaria.UI
{
    readonly struct ToySocket
    {
        public readonly Vector3 Position, Outward;
        public readonly float Diameter;
        public readonly bool Round;

        public ToySocket(Vector3 position, Vector3 outward, float diameter, bool round = false)
        {
            Position = position;
            Outward = outward.normalized;
            Diameter = diameter;
            Round = round;
        }

        public Quaternion Rotation => Quaternion.LookRotation(Outward,
            Mathf.Abs(Vector3.Dot(Outward, Vector3.up)) > .90f ? Vector3.forward : Vector3.up);
    }

    static class ToySocketCatalog
    {
        static readonly ToySocket[][] Sockets =
        {
            new[] { Up(0,.304f,0,.235f), Down(0,-.387f,0,.253f) },
            new[] { Up(0,.615f,0,.275f,true), Down(0,-.554f,0,.255f,true) },
            new[] { Side(-.322f,.026f,0,-1,.159f), Side(.322f,.026f,0,1,.159f) },
            new[] { Up(0,.183f,.005f,.290f), Down(0,-.563f,-.14f,.250f) },
            new[] { Up(0,-.167f,0,.293f,true), Down(0,-.506f,0,.267f) },
            new[] { Up(.093f,.427f,0,.177f), Down(0,-.282f,0,.215f) },
            new[] { Up(0,.167f,.028f,.298f), Down(0,-.451f,0,.252f) },
            new[] { Up(-.072f,.135f,.043f,.188f), Down(0,-.588f,0,.199f) },
            new[] { Up(0,.174f,0,.233f), Side(.243f,-.086f,0,1,.167f) },
            new[] { Up(-.001f,.392f,.122f,.175f), Side(.254f,-.047f,.079f,1,.206f,true) },
            new[] { Up(0,-.20f,0,.28f,true), Up(0,.44f,0,.233f,true) },
            new[] { Up(0,.078f,0,.25f,true), Side(.386f,-.070f,.028f,1,.16f) },
            new[] { Up(.05f,.025f,0,.25f), Down(0,-.164f,0,.185f,true) },
            new[] { Up(-.01f,-.14f,0,.24f), Side(.45f,.19f,.014f,1,.18f,true) },
            new[] { Up(-.10f,.006f,0,.28f), Side(.53f,-.045f,0,1,.168f,true) },
            new[] { Front(0,.325f,-.235f,.178f), Up(0,.576f,0,.24f,true) },
            new[] { Up(0,.25f,0,.238f,true), Up(0,.60f,0,.19f) },
            new[] { Front(0,-.03f,-.23f,.22f), Up(0,.14f,.08f,.18f) }
        };

        public static ToySocket Get(int slot, int part) => Sockets[slot][part - 1];

        static ToySocket Up(float x, float y, float z, float size, bool round = false) =>
            new ToySocket(new Vector3(x,y,z), Vector3.up, size, round);

        static ToySocket Down(float x, float y, float z, float size, bool round = false) =>
            new ToySocket(new Vector3(x,y,z), Vector3.down, size, round);

        static ToySocket Side(float x, float y, float z, int side, float size, bool round = false) =>
            new ToySocket(new Vector3(x,y,z), Vector3.right * side, size, round);

        static ToySocket Front(float x, float y, float z, float size) =>
            new ToySocket(new Vector3(x,y,z), Vector3.back, size);
    }
}

