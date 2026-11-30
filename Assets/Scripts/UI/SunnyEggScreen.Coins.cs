using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float MachineSceneTop = 90f;
        const float MachineArtScale = W / 1024f;
        static readonly Rect CoinSlot = new Rect(MachinePoint(622, 750), new Vector2(74, 147) * MachineArtScale);
        static readonly Vector2 CoinRest = MachinePoint(859, 1142);
        static readonly Rect CoinPickup = new Rect(CoinRest.x - 39, CoinRest.y - 20, 78, 36);
        static readonly Rect DishLip = new Rect(MachinePoint(757, 1125), new Vector2(207, 74) * MachineArtScale);
        static readonly Vector2[] CoinOffsets = { Vector2.zero, new Vector2(-13, -2), new Vector2(13, -3), new Vector2(4, -7) };
        static readonly Rect CoinWork = new Rect(CoinRest.x - 71, CoinRest.y + 38, 142, 42);
        static readonly Color SlotRim = Hex("EDAF55");
        const float CoinSize = 48, CoinLiftSize = 66, CoinInsertionTime = .34f, CoinReturnTime = .30f;
        static readonly Quaternion SlotPose = Quaternion.Euler(5, 86, 0);
        CoinPreviewStage _coinStudio;
        int _coinPointer, _coinsInFlight;
        Vector2 _coinPosition, _coinOffset, _coinFlightFrom;
        Quaternion _coinPose, _coinFlightPose, _coinReturnPose;
        float _coinFlightAt = -10, _coinPickedAt, _coinRoll, _coinFlightSize;
        bool _coinToSlot;
        float _coinRejectedAt = -10;
        float CoinRejection => 1 - Mathf.Clamp01((Now - _coinRejectedAt) / .65f);
        float CoinRejectionAngle
        {
            get
            {
                float t = Mathf.Clamp01((Now - _coinRejectedAt) / .37f);
                return Mathf.Sin(t * 2.2f * Mathf.PI) * (1 - t) * (1 - t) * 18;
            }
        }

        void RejectUnpaidTurn()
        {
            if (Now - _coinRejectedAt >= .37f) _coinRejectedAt = Now;
        }
        bool CoinMoving => Now - _coinFlightAt < (_coinToSlot ? CoinInsertionTime : CoinReturnTime);
        bool CoinArriving => _coinToSlot && CoinMoving;
        Rect CoinMouth => new Rect(CoinSlot.x - 12, CoinSlot.y - 9, CoinSlot.width + 24, CoinSlot.height + 18);
        bool CoinOverSlot => CoinMouth.Contains(_coinPosition) || CoinMouth.Contains(_coinPosition - _coinOffset);
        float LiftFraction => Mathf.SmoothStep(0, 1, (Now - _coinPickedAt) / .13f);
        Vector2 HeldCoinCenter => _coinPosition + Vector2.up * (LiftFraction * 5);
        float HeldCoinSize => Mathf.Lerp(CoinSize, CoinLiftSize, LiftFraction);

        static Vector2 MachinePoint(float x, float y) => new Vector2(x * MachineArtScale, MachineSceneTop + y * MachineArtScale);

        void DrawMachineBackdrop()
        {
            const float sceneHeight = 1536 * MachineArtScale;
            Fill(new Rect(0, 0, W, MachineSceneTop + 1), Hex("F2DABC"));
            Fill(new Rect(0, MachineSceneTop + sceneHeight - 1, W, H - MachineSceneTop - sceneHeight + 1), Hex("C9834F"));
            Image(new Rect(0, MachineSceneTop, W, sceneHeight), _game.NewOnboarding ? "Workshop/tutorial-machine" : "coin-machine",
                ScaleMode.ScaleToFit);
            Fill(new Rect(0, MachineSceneTop - 2, W, 2), Hex("C39061"));
            Fill(new Rect(0, MachineSceneTop + sceneHeight, W, 2), Hex("A86B46"));
        }

        void DrawMachineHeader()
        {
            var title = new Rect(24, 15, 245, 61);
            Plate(title, Cream, 27);
            Label(title, "Collectorria", 34, Ink);
            var wallet = new Rect(324, 21, 130, 50);
            Plate(wallet, Paper, 22);
            if (CoinRejection > 0)
                Outline(wallet, new Color(.68f, .26f, .18f, CoinRejection), 22, 2.5f);
            Coin(new Rect(336, 32, 28, 28));
            Label(new Rect(369, 21, 73, 50), CompactCoins(P.Coins), 19, Ink, align: TextAnchor.MiddleLeft);
        }

        void HandleMachineCoin()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (!GUI.enabled) return;
            var input = Event.current;
            if (_coinPointer == 0 && !CoinMoving && _game.CanInsertCoin &&
                input.type == EventType.MouseDown && input.button == 0 &&
                GUIUtility.hotControl == 0 && CoinPickup.Contains(input.mousePosition))
            {
                _coinPointer = GUIUtility.hotControl = control;
                _coinOffset = CoinRest - input.mousePosition;
                _coinPosition = CoinRest;
                _coinPickedAt = Now;
                _coinPose = _coinReturnPose = P.Coins > 1 ? CoinPreviewStage.StackedPose : CoinPreviewStage.RestPose;
                _coinRoll = -10;
                input.Use();
            }
            else if (_coinPointer != 0 && GUIUtility.hotControl == _coinPointer)
            {
                if (input.type == EventType.MouseDrag)
                {
                    _coinPosition = input.mousePosition + _coinOffset;
                    _coinRoll = Mathf.Clamp(_coinRoll + input.delta.x * .24f, -34, 34);
                    input.Use();
                }
                else if (input.type == EventType.MouseUp && input.button == 0)
                {
                    _coinPosition = input.mousePosition + _coinOffset;
                    _coinsInFlight = CoinOverSlot ? _game.InsertCoinBatch() : 0;
                    _coinToSlot = _coinsInFlight > 0;
                    _coinFlightAt = Now;
                    _coinFlightFrom = HeldCoinCenter;
                    _coinFlightPose = _coinPose;
                    _coinFlightSize = HeldCoinSize;
                    _coinPointer = GUIUtility.hotControl = 0;
                    if (_coinToSlot) Save();
                    input.Use();
                }
            }
        }

        void UpdateHeldCoin()
        {
            if (_coinPointer == 0) return;
            Quaternion target = CoinOverSlot ? SlotPose : Quaternion.Euler(17, _coinRoll, 7);
            float step = 1 - Mathf.Exp(-19 * Time.unscaledDeltaTime);
            _coinPose = Quaternion.Slerp(_coinPose, target, step);
        }

        void DrawMachineCoinScene()
        {
            HandleMachineCoin();
            bool canWork = _game.CanOpenWork;
            if (canWork && Button(CoinWork, "Подработка", false, 17))
            {
                OpenCoinWork();
                return;
            }
            if (Event.current.type != EventType.Repaint) return;
            if (canWork && CoinRejection > 0)
                Outline(Inset(CoinWork, -3), new Color(1, .81f, .38f, CoinRejection), 21, 2.5f);

            bool targeted = _coinPointer != 0 && CoinOverSlot;
            if (_coinPointer != 0)
                Outline(CoinSlot, targeted ? Hex("D5EDA1") : SlotRim, 9, targeted ? 1.9f : 1.35f);

            int count = Mathf.Min(4, P.Coins + (CoinArriving ? _coinsInFlight : 0));
            bool topAway = _coinPointer != 0 || CoinMoving;
            if (count > 0 || topAway)
            {
                _coinStudio ??= new CoinPreviewStage();
                var flat = count > 0 ? _coinStudio.Resting() : null;
                int missing = CoinArriving ? _coinsInFlight : topAway ? 1 : 0;
                for (int i = count - 1; i >= missing; i--)
                {
                    var texture = i == 0 && count > 1 ? _coinStudio.Resting(stacked: true) : flat;
                    DrawCoinObject(texture, CoinRest + CoinOffsets[i], CoinSize);
                }
            }
            Image(DishLip, "Workshop/coin-dish-lip", ScaleMode.StretchToFill);
            if (_coinPointer != 0)
                DrawCoinObject(_coinStudio.Moving(_coinPose), HeldCoinCenter, HeldCoinSize);
            else if (CoinMoving)
                DrawReleasedCoin();
        }

        void DrawReleasedCoin()
        {
            float age = Now - _coinFlightAt;
            if (!_coinToSlot)
            {
                float t = Mathf.Clamp01(age / CoinReturnTime);
                float travel = Mathf.SmoothStep(0, 1, t);
                var at = Vector2.Lerp(_coinFlightFrom, CoinRest, travel);
                at.y -= Mathf.Sin(travel * Mathf.PI) * Mathf.Min(19, Vector2.Distance(at, CoinRest) * .13f);
                var pose = Quaternion.Slerp(_coinFlightPose, _coinReturnPose, travel);
                DrawCoinObject(_coinStudio.Moving(pose), at, Mathf.Lerp(_coinFlightSize, CoinSize, travel));
                return;
            }

            const float approachTime = .19f;
            Vector2 slit = MachinePoint(659, 823);
            Vector2 mouth = slit + Vector2.right * 10;
            float approach = Mathf.SmoothStep(0, 1, age / approachTime);
            var aligned = Quaternion.Slerp(_coinFlightPose, SlotPose, approach);
            float size = Mathf.Lerp(_coinFlightSize, 41, approach);
            if (age < approachTime)
            {
                var at = Vector2.Lerp(_coinFlightFrom, mouth, approach);
                var texture = _coinStudio.Moving(aligned);
                if (_coinsInFlight == 2) DrawCoinObject(texture, at + new Vector2(6, 4), size * .93f);
                DrawCoinObject(texture, at, size);
                return;
            }

            float depth = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(approachTime, CoinInsertionTime, age));
            Vector2 center = Vector2.Lerp(mouth, slit + Vector2.left * 10, depth);
            var opening = new Rect(slit.x - 2, slit.y - 23, 33, 46);
            GUI.BeginGroup(opening);
            DrawCoinObject(_coinStudio.Moving(SlotPose), center - opening.position, size);
            GUI.EndGroup();
        }

        static void DrawCoinObject(Texture texture, Vector2 at, float size)
        {
            if (texture != null)
                GUI.DrawTexture(new Rect(at.x - size / 2, at.y - size / 2, size, size), texture, ScaleMode.StretchToFill, true);
        }

        void CancelCoinDrag()
        {
            if (_coinPointer == 0) return;
            _coinPointer = 0;
            _releasePointer = true;
            _coinToSlot = false;
            _coinFlightAt = -10;
        }
    }
}
