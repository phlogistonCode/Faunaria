using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        static readonly Rect OrderTicket = new Rect(320, 178, 148, 83);
        static readonly Rect GuestViewport = new Rect(319, 264, 151, 126);
        static readonly Rect OrderCounter = new Rect(319, 357, 151, 37.5f);
        static readonly Rect OrderReach = new Rect(323, 264, 144, 153);
        static readonly Rect OrderCradle = new Rect(368, 358, 54, 17);
        static readonly Color OrderParchment = Hex("FFF1D5");
        static readonly Color OrderBrown = Hex("553627");
        static readonly Color OrderGreen = Hex("326442");
        static readonly Color OrderMutedRed = Hex("843D35");
        const float EggGlide = .36f, EggRest = .16f;
        const float GuestLeaveStart = .82f, GuestLeaveEnd = 1.16f, GuestEnterEnd = 1.48f;

        EggOrder _departingGuest;
        int _eggToGuest;
        Vector2 _handoverFrom;
        float _handoverScale = 1;
        float _guestInterest, _handoverAt = -10, _departureAt = -10;
        float HandoverAge => Now - _handoverAt;
        float GuestChangeAge => Now - _departureAt;
        bool GuestDeparting => _departingGuest != null && GuestChangeAge < GuestLeaveEnd;
        bool GuestEntering => _departingGuest != null && GuestChangeAge >= GuestLeaveEnd && GuestChangeAge < GuestEnterEnd;
        bool CounterReady => !GuestDeparting && !GuestEntering && HandoverAge >= EggGlide + EggRest;
        Vector2 EggLanding => new Vector2(OrderCradle.center.x, OrderCradle.center.y);

        bool IsOrderDrop(Vector2 pointer)
        {
            return _game.MarketUnlocked && (OrderReach.Contains(pointer) ||
                (_dragged && Inset(OrderCradle, 3).Contains(HeldEggPosition)));
        }

        bool HandOverEgg(int index)
        {
            if (!CounterReady) return false;
            var order = _game.GetTrayOrder();
            int egg = P.Basket[index];
            if (order == null || order.Remaining(egg) <= 0)
            {
                Toast("Заказчик ждёт другое яйцо");
                return false;
            }

            Vector2 position = HeldEggPosition;
            float scale = index == _selected
                ? 1 + Mathf.Sin(Mathf.Clamp01((Now - _mergeAt) / .32f) * Mathf.PI) * .12f
                : 1;
            if (!_game.AcceptBasketDelivery(index, out int reward)) return false;

            _eggToGuest = egg;
            _handoverAt = Now;
            _handoverFrom = position;
            _handoverScale = scale;
            _basket.Remove(index);
            _selected = -1;
            if (reward > 0)
            {
                _departingGuest = order;
                _departureAt = Now;
            }
            Save();
            return true;
        }

        void UpdateGuestReaction()
        {
            if (_screen != 1 || Opening) return;
            int offeredEgg = OfferedEgg(out var order);
            float nextPose = offeredEgg == 0 ? 0 : order.Remaining(offeredEgg) > 0 ? 1 : -.81f;
            _guestInterest = Mathf.MoveTowards(_guestInterest, nextPose, Time.unscaledDeltaTime * 7.5f);
        }

        int OfferedEgg(out EggOrder order)
        {
            order = GuestDeparting ? _departingGuest : _game.GetTrayOrder();
            return order != null && CounterReady && _dragged && _game.HasBasketEgg(_dragFrom) &&
                IsOrderDrop(_dragPointer) ? P.Basket[_dragFrom] : 0;
        }

        void DrawCustomer()
        {
            int offered = OfferedEgg(out var order);
            if (order != null)
            {
                bool matching = offered > 0 && order.Remaining(offered) > 0;
                bool wrongEgg = offered > 0 && !matching;
                bool complete = GuestDeparting && HandoverAge >= EggGlide;
                DrawOrderTicket(order, offered, complete);
                if (!Opening && CounterReady && _game.CanSwitchDelivery(order) &&
                    Button(new Rect(322, 432, 145, 33), "Сменить состав", false, 15) &&
                    _game.SwitchDelivery()) Save();
                DrawGuestOnStage(order);
                DrawOrderCounter(order.Client, matching, wrongEgg);
                DrawHandoverEgg();
                if (HandoverAge >= EggGlide - .025f && HandoverAge < EggGlide + EggRest)
                    DrawCounterLip();

                if (matching || wrongEgg)
                {
                    var hint = new Rect(443, 335, 23, 23);
                    Panel(hint, matching ? OrderGreen : OrderMutedRed, 12);
                    Label(hint, matching ? "✓" : "×", 16, Paper);
                }
            }
        }

        void DrawOrderTicket(EggOrder order, int offered, bool complete)
        {
            Panel(new Rect(OrderTicket.x + 1, OrderTicket.y + 3, OrderTicket.width, OrderTicket.height),
                new Color(.28f, .16f, .11f, .17f), 9);
            Panel(OrderTicket, OrderParchment, 9);
            Fill(new Rect(327, 199, 134, 1), Hex("D2AB80"));
            Label(new Rect(330, 180, 63, 17), "Заказ", 15, OrderBrown, align: TextAnchor.MiddleLeft);
            Coin(new Rect(397, 181, 14, 14));
            Label(new Rect(416, 179, 43, 18), $"+{order.Reward}", 14, OrderBrown, align: TextAnchor.MiddleRight);

            if (complete)
            {
                Label(new Rect(327, 211, 134, 40), "Спасибо!", 22, OrderGreen);
                return;
            }
            DrawOrderLine(order.FirstEgg, VisibleDelivered(order.FirstEgg, order.FirstDelivered),
                order.FirstCount, order.SecondCount == 0 ? 216 : 201, offered == order.FirstEgg);
            if (order.SecondCount > 0)
                DrawOrderLine(order.SecondEgg, VisibleDelivered(order.SecondEgg, order.SecondDelivered),
                    order.SecondCount, 230, offered == order.SecondEgg);
        }

        void DrawGuestOnStage(EggOrder order)
        {
            if (Event.current.type != EventType.Repaint) return;
            float stepOut = GuestDeparting ? Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(GuestLeaveStart, GuestLeaveEnd, GuestChangeAge)) : 0;
            float stepIn = GuestEntering ? 1 - Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(GuestLeaveEnd, GuestEnterEnd, GuestChangeAge)) : 0;
            float change = Mathf.Clamp01(stepOut + stepIn);
            GUI.BeginGroup(GuestViewport);
            var before = GUI.color;
            GUI.color *= new Color(1, 1, 1, 1 - change * .6f);
            DrawCustomerActor(order, new Rect(4 + change * 132f, 1, 142, 114), GuestFrame());
            GUI.color = before;
            GUI.EndGroup();
        }

        CustomerFrame GuestFrame()
        {
            if (GuestEntering) return CustomerFrame.Idle;
            float age = HandoverAge;
            if (GuestDeparting || age >= 0 && age < EggGlide + EggRest)
            {
                if (age < .16f) return _guestInterest > .45f ? CustomerFrame.Reach : CustomerFrame.Ready;
                if (age < EggGlide - .05f) return CustomerFrame.Reach;
                if (age < EggGlide + .055f) return CustomerFrame.Take;
                if (!GuestDeparting) return CustomerFrame.Ready;
                if (age < .52f) return CustomerFrame.Anticipate;
                return age < .83f ? CustomerFrame.Cheer : CustomerFrame.Settle;
            }
            if (_guestInterest < -.25f) return CustomerFrame.Decline;
            if (_guestInterest > .62f) return CustomerFrame.Reach;
            return _guestInterest > .20f ? CustomerFrame.Ready : CustomerFrame.Idle;
        }

        int VisibleDelivered(int egg, int delivered)
        {
            return egg == _eggToGuest && HandoverAge < EggGlide ? Mathf.Max(0, delivered - 1) : delivered;
        }

        void DrawOrderLine(int egg, int delivered, int count, float y, bool highlighted)
        {
            bool filled = delivered == count;
            if (highlighted && !filled)
                Fill(new Rect(326, y + 1, 136, 27), Hex("E3EDD5"));
            var wrapper = EggWrapper(egg);
            if (wrapper != null && Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(331, y + 5, 15, 19), wrapper, ScaleMode.ScaleToFit, true);
            string series = _game.CampaignSeries(EggGame.SeriesForEgg(egg)).Name;
            Label(new Rect(351, y, 83, 28), series, 12, OrderBrown, true, TextAnchor.MiddleLeft);
            string remaining = filled ? "✓" : $"×{count - delivered}";
            Label(new Rect(438, y, 20, 28), remaining, 14, filled ? OrderGreen : OrderBrown);
        }

        void DrawOrderCounter(int client, bool matching, bool wrongEgg)
        {
            DrawToyShadow(new Rect(324, 386, 140, 22), new Vector2(.67f, .58f));
            if (Art("Workshop/order-counter") != null)
                Image(OrderCounter, "Workshop/order-counter", ScaleMode.ScaleToFit);
            else
            {
                Panel(new Rect(323, 366, 143, 51), Hex("9D6140"), 10);
                Panel(new Rect(327, 371, 135, 42), Hex("C18353"), 9);
                Panel(new Rect(319, 355, 151, 18), Hex("DFB586"), 8);
                Panel(OrderCradle, Hex("A87652"), 15);
                Panel(Inset(OrderCradle, 3), Hex("D6AC7A"), 12);
                DrawCounterLip();
            }

            if (matching || wrongEgg)
            {
                Color surface = matching ? new Color(.69f, .84f, .54f, .38f) : new Color(.65f, .23f, .15f, .33f);
                Panel(Inset(OrderCradle, 2), surface, 12);
                Outline(OrderCradle, matching ? Hex("BADE99") : Hex("E4AA86"), 14, 2f);
            }
            else if (CounterReady)
            {
                var previous = GUI.color;
                GUI.color *= new Color(.34f, .23f, .15f, .54f);
                Image(new Rect(EggLanding.x - 9, EggLanding.y - 12, 18, 23), EggOutline(EggGame.Ordinary));
                GUI.color = previous;
            }
            if (!GuestDeparting && !GuestEntering)
            {
                var nameplate = new Rect(334, 397, 122, 23);
                Panel(nameplate, OrderParchment, 8, Hex("D2A477"));
                Label(nameplate, EggGame.ToyNames[client], 13, OrderBrown);
            }
        }

        void DrawCounterLip()
        {
            if (Art("Workshop/order-counter") != null)
            {
                float rim = OrderCradle.yMax - 2;
                GUI.BeginGroup(new Rect(OrderCounter.x, rim, OrderCounter.width, OrderCounter.yMax - rim));
                Image(new Rect(0, OrderCounter.y - rim, OrderCounter.width, OrderCounter.height),
                    "Workshop/order-counter", ScaleMode.ScaleToFit);
                GUI.EndGroup();
                return;
            }
            var lip = new Rect(OrderCradle.x + 5, OrderCradle.yMax - 4, OrderCradle.width - 10, 5);
            Panel(lip, Hex("AB784D"), 3);
            Panel(new Rect(lip.x + 3, lip.y, lip.width - 6, 2), Hex("DCB280"), 1);
        }

        void DrawHandoverEgg()
        {
            float time = HandoverAge;
            if (time < 0 || time >= EggGlide + EggRest || Event.current.type != EventType.Repaint) return;
            var wrapper = EggWrapper(_eggToGuest);
            if (wrapper == null) return;

            float glide = Mathf.SmoothStep(0, 1, Mathf.Clamp01(time / EggGlide));
            float seated = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(EggGlide + .035f, EggGlide + EggRest, time));
            Vector2 at = Vector2.Lerp(_handoverFrom, EggLanding, glide);
            float bow = Mathf.Min(8f, Mathf.Abs(_handoverFrom.x - EggLanding.x) * .12f);
            at.y -= Mathf.Sin(glide * Mathf.PI) * bow;
            at.y += seated * 6;
            float sizeFactor = Mathf.Lerp(_handoverScale, .42f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.12f, 1, glide)));
            Vector2 size = EggVisualSize * sizeFactor;
            var before = GUI.color;
            GUI.color *= new Color(1, 1, 1, 1 - seated);
            GUI.DrawTexture(new Rect(at - size / 2, size), wrapper, ScaleMode.StretchToFill, true);
            GUI.color = before;
        }

        void DrawTrayWallet()
        {
            var wallet = new Rect(325, 24, 130, 55);
            Plate(wallet, Paper, 21);
            Coin(new Rect(336, 36, 29, 29));
            Label(new Rect(369, 29, 76, 43), CompactCoins(P.Coins), 19, Ink, align: TextAnchor.MiddleLeft);
            if (GuestDeparting && HandoverAge >= .58f) PulseOrderWallet();
        }

        void PulseOrderWallet()
        {
            if (Event.current.type != EventType.Repaint) return;
            for (int i = 0; i < 2; i++)
            {
                float travel = (GuestChangeAge - .57f - i * .08f) / .51f;
                if (travel <= 0 || travel >= 1) continue;
                float smoothed = Mathf.SmoothStep(0, 1, travel);
                Vector2 at = Vector2.Lerp(new Vector2(434 + i * 7, 200), new Vector2(351, 51), smoothed);
                at.x += Mathf.Sin(travel * Mathf.PI) * (12 + i * 10);
                float span = Mathf.Lerp(17, 12, smoothed);
                Coin(new Rect(at - Vector2.one * span / 2, Vector2.one * span));
            }
        }

    }
}
