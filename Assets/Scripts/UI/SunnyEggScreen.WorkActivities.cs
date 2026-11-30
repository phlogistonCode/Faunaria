using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Vector2 StampCenter = new Vector2(240, 398);
        static readonly Rect WorkStampAction = new Rect(135, 597, 210, 44);
        readonly int[] _parcel = new int[3];
        int _workRound, _parcelCount;
        float _sealTarget, _sealAngle, _sealPointerAngle, _imprintAt = -10;

        void PrepareExtraWork()
        {
            _workRound = _parcelCount = 0;
            _imprintAt = -10;
            ResetSealAngle();
        }

        void ResetSealAngle()
        {
            _sealTarget = 15 * Random.Range(0, 24);
            _sealAngle = _sealTarget + 15 * (Random.value < .5f ? -5 : 5);
        }

        void DrawWorkParcel(Rect r)
        {
            Panel(r, Hex("BA8050"), 9, Hex("825B37"));
            Panel(new Rect(r.center.x - r.width * .13f, r.y + 2, r.width * .26f, r.height - 4), Hex("E3BB7E"), 2);
            Panel(new Rect(r.x + 4, r.yMax - r.height * .29f, r.width - 8, 2), Hex("96663C"), 1);
        }

        void DrawPackingWork()
        {
            Label(new Rect(48, 208, 384, 38), $"Посылка {_workRound + 1} из 2", 24, Ink);
            Label(new Rect(52, 246, 376, 38), "Добавь яйца, которые просит получатель.", 17, Muted, true);
            int doubleEgg = _workPattern[_workRound * 2], singleEgg = _workPattern[_workRound * 2 + 1];
            DrawParcelRequirement(new Rect(94, 290, 139, 77), doubleEgg, 2);
            DrawParcelRequirement(new Rect(247, 290, 139, 77), singleEgg, 1);

            var open = new Rect(62, 387, 356, 106);
            Panel(open, Hex("AB784B"), 13, Hex("7F5835"));
            Panel(Inset(open, 8), Hex("DABC8A"), 9);
            for (int slot = 0; slot < _parcel.Length; slot++)
            {
                var place = new Rect(100 + slot * 100, 397, 80, 85);
                Panel(place, Hex("EFDBAE"), 13, Hex("C0915E"));
                if (slot >= _parcelCount) continue;
                DrawWorkEgg(place.center, _parcel[slot], 66, -7 + slot * 7);
                if (!GUI.Button(place, GUIContent.none, GUIStyle.none)) continue;
                for (int i = slot; i + 1 < _parcelCount; i++) _parcel[i] = _parcel[i + 1];
                _parcelCount--;
                _workWrong = false;
            }

            for (int slot = 0; slot < WorkTiles; slot++)
            {
                var source = new Rect(57 + slot * 94, 518, 82, 70);
                DrawWorkTile(source, slot, 0, false, false);
                if (_parcelCount < _parcel.Length && GUI.Button(source, GUIContent.none, GUIStyle.none))
                {
                    _parcel[_parcelCount++] = slot;
                    _workWrong = false;
                }
            }
            bool enabled = GUI.enabled;
            GUI.enabled &= _parcelCount == _parcel.Length;
            bool send = Button(WorkStampAction, "Отправить посылку", true, 18);
            GUI.enabled = enabled;
            if (_workWrong)
                Label(new Rect(51, 643, 378, 28), "Сверь состав. Нажми на яйцо в коробке, чтобы убрать.", 13, Hex("824335"), true);
            if (!send) return;
            int first = 0, second = 0;
            foreach (int egg in _parcel)
            {
                if (egg == doubleEgg) first++;
                if (egg == singleEgg) second++;
            }
            _workWrong = first != 2 || second != 1;
            if (_workWrong) return;
            if (++_workRound == 2) FinishCoinWork();
            _parcelCount = 0;
        }

        void DrawParcelRequirement(Rect r, int egg, int amount)
        {
            Panel(r, Hex("F5E5C1"), 15, WorkEdge);
            DrawWorkEgg(new Vector2(r.x + 43, r.center.y), egg, 59, 0);
            Label(new Rect(r.x + 86, r.y + 7, 42, r.height - 14), $"×{amount}", 23, Ink);
        }

        static Vector2 SealDirection(float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad), -Mathf.Cos(rad));
        }

        void DrawWorkSeal(Vector2 center, float radius, float angle, Color ink, bool filled)
        {
            var well = new Rect(center - Vector2.one * radius, Vector2.one * radius * 2);
            if (filled) Panel(well, ink, radius);
            Outline(well, filled ? Hex("E2BB73") : ink, radius, 2);
            Vector2 facing = center + SealDirection(angle) * (radius * .78f);
            UnwrapStroke(center, facing, filled ? Paper : ink, Mathf.Max(2, radius * .084f));
            Panel(new Rect(facing - Vector2.one * 4, Vector2.one * 8), filled ? WorkGold : ink, 4);
            var centerDot = new Rect(center - Vector2.one * 5, Vector2.one * 10);
            Panel(centerDot, filled ? WorkGold : ink, 5);
        }

        void DrawStampWork()
        {
            bool stamping = _imprintAt >= 0;
            if (stamping && Now - _imprintAt > .44f)
            {
                _imprintAt = -10;
                if (++_workRound == 3) { FinishCoinWork(); return; }
                ResetSealAngle();
                stamping = false;
            }
            HandleSealRotation(stamping);
            bool aligned = Mathf.Abs(Mathf.DeltaAngle(_sealAngle, _sealTarget)) <= 11;
            Label(new Rect(55, 208, 370, 38), $"Конверт {_workRound + 1} из 3", 24, Ink);
            Label(new Rect(56, 247, 368, 39), "Поверни указатель к золотой метке.", 18, Muted, true);
            Panel(new Rect(82, 286, 316, 231), Hex("FCEDCB"), 16, WorkEdge);
            UnwrapStroke(new Vector2(85, 296), new Vector2(240, 386), Hex("D7B482"), 2);
            UnwrapStroke(new Vector2(395, 296), new Vector2(240, 386), Hex("D7B482"), 2);
            DrawWorkSeal(StampCenter, 101, _sealTarget, Hex("A6753D"), false);
            Vector2 aim = StampCenter + SealDirection(_sealTarget) * 91;
            Panel(new Rect(aim - Vector2.one * 7, Vector2.one * 14), WorkGold, 7, Hex("815530"));
            Color seal = stamping ? Hex("A34C39") : aligned ? Hex("42744E") : WorkTeal;
            float size = stamping ? 66 + 14 * Mathf.Sin(Mathf.Clamp01((Now - _imprintAt) / .44f) * Mathf.PI) : 72;
            DrawWorkSeal(StampCenter, size, _sealAngle, seal, true);
            if (!stamping && Button(new Rect(103, 538, 105, 37), "↶ Влево", false, 16)) _sealAngle -= 15;
            if (!stamping && Button(new Rect(272, 538, 105, 37), "Вправо ↷", false, 16)) _sealAngle += 15;
            bool enabled = GUI.enabled;
            GUI.enabled &= aligned && !stamping;
            if (Button(WorkStampAction, "Поставить печать", true, 18)) _imprintAt = Now;
            GUI.enabled = enabled;
        }

        void HandleSealRotation(bool stamping)
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (stamping) return;
            Event input = Event.current;
            Vector2 offset = input.mousePosition - StampCenter;
            float angle = Mathf.Atan2(offset.x, -offset.y) * Mathf.Rad2Deg;
            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0 &&
                offset.sqrMagnitude >= 15 * 15 && offset.sqrMagnitude < 112 * 112)
            {
                _workPointer = GUIUtility.hotControl = control;
                _sealPointerAngle = angle;
                input.Use();
            }
            else if (_workPointer == control && GUIUtility.hotControl == control)
            {
                if (input.type == EventType.MouseDrag)
                {
                    _sealAngle += Mathf.DeltaAngle(_sealPointerAngle, angle);
                    _sealPointerAngle = angle;
                    input.Use();
                }
                else if (input.type == EventType.MouseUp && input.button == 0)
                {
                    _workPointer = GUIUtility.hotControl = 0;
                    input.Use();
                }
            }
        }
    }
}
