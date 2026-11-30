using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float CapsulePullDistance = 64f, CapsuleTravelLimit = 95f;
        const float CapsuleReturnDuration = .17f, CapsuleExitDuration = .27f;
        const float CapsuleRevealDuration = .65f;
        const float CapsuleToySize = 139f, CapsuleToyY = 363f;
        const int BothCapsuleHalves = EggGame.CapsuleTop | EggGame.CapsuleBottom;
        static readonly Rect CapsuleTopRect = new Rect(156, 273, 168, 121);
        static readonly Rect CapsuleBottomRect = new Rect(156, 385, 168, 141);
        static readonly Rect CapsuleClip = new Rect(40, 235, 400, 325);
        // A 10 px transparent gutter separates the 409 px lid and 477 px cup.
        static readonly Rect CapsuleTopUv = new Rect(0, 487f / 896, 1, 409f / 896);
        static readonly Rect CapsuleBottomUv = new Rect(0, 0, 1, 477f / 896);

        int _capsuleHalf;
        float _capsuleTravel, _capsuleGrabTravel;
        CapsuleRelease _capsuleTopRelease, _capsuleBottomRelease;

        readonly struct CapsuleRelease
        {
            public readonly float At, Travel;

            public CapsuleRelease(float at, float travel)
            {
                At = at;
                Travel = travel;
            }
        }

        void ResetCapsulePresentation()
        {
            _capsuleTopRelease = default;
            _capsuleBottomRelease = default;
        }

        bool TryGrabCapsule(Vector2 pointer) =>
            TryGrabCapsuleHalf(pointer, EggGame.CapsuleTop, CapsuleTopRect, _capsuleTopRelease, -1)
            || TryGrabCapsuleHalf(pointer, EggGame.CapsuleBottom, CapsuleBottomRect, _capsuleBottomRelease, 1);

        bool TryGrabCapsuleHalf(Vector2 pointer, int half, Rect bounds, CapsuleRelease release, int direction)
        {
            if ((P.PendingUnwrapProgress & half) != 0) return false;
            float travel = CapsuleReturnTravel(release);
            bounds.y += travel * direction;
            if (!bounds.Contains(pointer)) return false;
            _capsuleHalf = half;
            _capsuleGrabTravel = _capsuleTravel = travel;
            return true;
        }

        void HandleCapsulePull(Vector2 pointer, bool released)
        {
            bool top = _capsuleHalf == EggGame.CapsuleTop;
            int direction = top ? -1 : 1;
            _capsuleTravel = Mathf.Clamp(_capsuleGrabTravel + (pointer.y - _unwrapPress.y) * direction,
                0, CapsuleTravelLimit);
            if (!released) return;

            var release = new CapsuleRelease(Now, _capsuleTravel);
            if (top) _capsuleTopRelease = release;
            else _capsuleBottomRelease = release;
            if (_capsuleTravel >= CapsulePullDistance && _game.PullCapsuleHalf(_capsuleHalf))
                UnwrapChanged(UnwrapStage.Capsule);
        }

        float CapsuleReturnTravel(CapsuleRelease release) =>
            Mathf.SmoothStep(release.Travel, 0, (Now - release.At) / CapsuleReturnDuration);

        void DrawCapsule()
        {
            if (Event.current.type != EventType.Repaint) return;
            int removed = _game.Unwrapping == UnwrapStage.Assembly ? BothCapsuleHalves : P.PendingUnwrapProgress;
            DrawCapsuleLayers(P.PendingToy, CapsuleToySize, CapsuleToyY, removed);
            if (_capsuleHalf == 0)
            {
                if ((removed & EggGame.CapsuleTop) == 0 && CapsuleReturnTravel(_capsuleTopRelease) < 2)
                    DrawPullArrow(new Vector2(240, 254), -1);
                if ((removed & EggGame.CapsuleBottom) == 0 && CapsuleReturnTravel(_capsuleBottomRelease) < 2)
                    DrawPullArrow(new Vector2(240, 541), 1);
            }
            DrawFinalChocolateBreak();
        }

        void DrawCapsuleRewardArt(int toy)
        {
            if (Event.current.type != EventType.Repaint) return;
            float time = Mathf.Clamp01((Now - _rewardRevealAt) / CapsuleRevealDuration);
            float growth = Mathf.SmoothStep(0, 1, time);
            float lift = Mathf.Sin(time * Mathf.PI);
            float size = Mathf.Lerp(CapsuleToySize, 257, growth) + 17 * lift * growth;
            float y = Mathf.Lerp(CapsuleToyY, 394, growth) - 23 * lift;

            var color = GUI.color;
            GUI.color *= new Color(1, 1, 1, Mathf.SmoothStep(0, 1, growth));
            Sparkles(new Vector2(240, 406), growth);
            GUI.color = color;
            DrawCapsuleLayers(toy, size, y, BothCapsuleHalves);
        }

        void DrawCapsuleLayers(int toy, float size, float centerY, int removed)
        {
            var shell = Art("unwrap-capsule");
            GUI.BeginGroup(CapsuleClip);
            if (removed == EggGame.CapsuleBottom)
                centerY += Mathf.SmoothStep(0, 58, (Now - _capsuleBottomRelease.At) / CapsuleExitDuration);
            Vector2 center = new Vector2(240, centerY) - CapsuleClip.position;
            if (removed != 0) DrawCapsuleLoad(toy, center, size);
            else
            {
                float top = CapsuleTopRect.yMax - PullTravel(EggGame.CapsuleTop, _capsuleTopRelease);
                float bottom = CapsuleBottomRect.yMin + PullTravel(EggGame.CapsuleBottom, _capsuleBottomRelease);
                if (bottom > top)
                {
                    var opening = Rect.MinMaxRect(159, top, 321, bottom);
                    opening.position -= CapsuleClip.position;
                    GUI.BeginGroup(opening);
                    DrawCapsuleLoad(toy, center - opening.position, size);
                    GUI.EndGroup();
                }
            }
            if (shell != null)
            {
                DrawCapsuleHalf(shell, EggGame.CapsuleBottom, CapsuleBottomRect, CapsuleBottomUv,
                    _capsuleBottomRelease, (removed & EggGame.CapsuleBottom) != 0, 1);
                // The lid overlaps the cup rim when both halves are closed.
                DrawCapsuleHalf(shell, EggGame.CapsuleTop, CapsuleTopRect, CapsuleTopUv,
                    _capsuleTopRelease, (removed & EggGame.CapsuleTop) != 0, -1);
            }
            GUI.EndGroup();
        }

        float PullTravel(int half, CapsuleRelease release) => _capsuleHalf == half ? _capsuleTravel : CapsuleReturnTravel(release);

        void DrawCapsuleLoad(int toy, Vector2 center, float size)
        {
            if (P.PendingSticker)
                DrawStickerPacket(new Rect(center.x + 24, center.y - 53, 54, 67));
            if (_game.HasAssemblyPieces)
                DrawCapsuleContents(toy, center, size);
            else InspectionArt(new Rect(center - Vector2.one * size / 2, Vector2.one * size), toy);
        }

        void DrawCapsuleHalf(Texture2D shell, int half, Rect bounds, Rect uv, CapsuleRelease release,
            bool removed, int direction)
        {
            float opacity = 1, travel;
            if (removed)
            {
                float time = (Now - release.At) / CapsuleExitDuration;
                if (release.Travel < CapsulePullDistance || time >= 1) return;
                float remaining = 1 - time;
                travel = release.Travel + 92 * (1 - remaining * remaining);
                opacity = 1 - Mathf.SmoothStep(0, 1, time);
            }
            else
                travel = PullTravel(half, release);

            bounds.position -= CapsuleClip.position;
            bounds.y += travel * direction;
            var color = GUI.color;
            GUI.color *= new Color(1, 1, 1, opacity);
            GUI.DrawTextureWithTexCoords(bounds, shell, uv, true);
            GUI.color = color;
        }

        static void DrawPullArrow(Vector2 center, int direction)
        {
            Vector2 tip = center + Vector2.up * (direction * 11);
            UnwrapStroke(center - Vector2.up * (direction * 8), tip, Ink, 3);
            UnwrapStroke(tip + new Vector2(-7, -direction * 6), tip, Ink, 3);
            UnwrapStroke(tip + new Vector2(7, -direction * 6), tip, Ink, 3);
        }
    }
}
