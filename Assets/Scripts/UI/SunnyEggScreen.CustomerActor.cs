using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        enum CustomerFrame { Idle, Ready, Reach, Take, Anticipate, Cheer, Settle, Decline }

        void DrawCustomerActor(EggOrder order, Rect stage, CustomerFrame frame)
        {
            int actor = EggGame.CustomerActorIndex(order.Client);
            string asset = $"Workshop/Customers/Frames/actor-{actor + 1:D2}-{(int)frame + 1:D2}";
            float span = Mathf.Min(stage.width * .86f, stage.height * .97f);
            var art = new Rect(stage.center.x - span / 2, stage.yMax - span - 7, span, span);
            if (actor >= 0 && Art(asset) != null) Image(art, asset);
            else InspectionArt(art, order.Client);
        }
    }
}
