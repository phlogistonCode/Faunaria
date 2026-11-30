using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect MotorMount = new Rect(324, 506, 148, 82);
        static readonly Rect HopperMount = new Rect(338, 279, 118, 167);
        static readonly Color MotorDark = Hex("285855");
        static readonly Color MotorBrass = Hex("88572D");

        void DrawMachineUpgrades()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_game.HasUpgrade(WorkshopUpgrade.Hopper)) DrawHopper();
            if (_game.HasMotor) DrawInstalledMotor();
            if (_game.HasUpgrade(WorkshopUpgrade.Handle))
            {
                const float size = 149;
                Image(new Rect(HandleSocket - Vector2.one * size / 2, Vector2.one * size), "Workshop/transmission");
            }
            else if (_game.HasUpgrade(WorkshopUpgrade.Gear))
                Image(new Rect(HandleSocket - Vector2.one * 52, Vector2.one * 104), "Workshop/transmission");
            if (_game.HasUpgrade(WorkshopUpgrade.CoinCassette))
            {
                var gauge = new Rect(CoinSlot.x - 3, CoinSlot.yMax + 4, CoinSlot.width + 6, 18);
                Panel(gauge, Hex("69482E"), 6, Hex("C7985D"));
                for (int i = 0; i < 2; i++)
                    Panel(new Rect(gauge.x + 7 + 14 * i, gauge.y + 5, 8, 8),
                        _game.LoadedCoins > i ? Hex("FFD883") : Hex("A68565"), 4);
            }
        }

        void DrawHopper()
        {
            Image(new Rect(310, 413, 135, 19), "Workshop/hopper-bracket", ScaleMode.ScaleToFit);
            Image(HopperMount, _game.NewOnboarding ? "Workshop/tutorial-hopper" : "Workshop/hopper");
            var gauge = new Rect(HopperMount.xMax - 19, HopperMount.y + 68, 8, 54);
            Panel(gauge, MotorDark, 4, MotorBrass);
            float fill = Mathf.Clamp01(P.Stock / (float)_game.MotorStockLimit) * (gauge.height - 6);
            if (fill > 0)
                Panel(new Rect(gauge.x + 2, gauge.yMax - 3 - fill, 4, fill), Hex("A7E2C4"), 2);
        }

        void DrawInstalledMotor()
        {
            bool rapid = _game.HasUpgrade(WorkshopUpgrade.FasterMotor);
            string asset = rapid ? "Workshop/rapid-motor" : "Workshop/motor";
            var texture = Art(asset);
            if (texture == null) return;
            var housing = FitWorkbenchRect(MotorMount, texture.width / (float)texture.height);
            housing.y += MotorMount.yMax - housing.yMax;
            Image(new Rect(317, housing.yMax - 4, 154, 43), "Workshop/motor-bracket", ScaleMode.StretchToFill);
            GUI.DrawTexture(housing, texture, ScaleMode.StretchToFill, true);

            bool turning = P.MotorRunning && (_game.PaidTurn || P.Coins > 0) &&
                P.Stock <= _game.MotorStockLimit - _game.EggsPerTurn && !Opening;
            Vector2 hub = rapid
                ? new Vector2(housing.x + housing.width * (437f / 562), housing.y + housing.height * (171f / 392))
                : new Vector2(housing.x + housing.width * (368f / 523), housing.y + housing.height * (160f / 356));
            float radius = housing.height * (rapid ? 81f / 392 : 71f / 356);
            var previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(_angle * (rapid ? 4 : 2), hub);
            Image(new Rect(hub - Vector2.one * radius, Vector2.one * radius * 2), asset + "-rotor");
            GUI.matrix = previous;

            Vector2 led = new Vector2(housing.x + housing.width * .48f, housing.y + housing.height * .77f);
            if (turning)
                Panel(new Rect(led - Vector2.one * 6, Vector2.one * 12), new Color(.73f, .99f, .69f, .28f), 6);
            Panel(new Rect(led - Vector2.one * 3, Vector2.one * 6), turning ? Hex("DDFFC2") : Hex("A37E4D"), 3);
        }
    }
}
