using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        const float StickerSettleDuration = .24f;
        const float StickerFlipDuration = .64f;
        const float StickerExtractDistance = 151;
        const float PacketCut = .165f;
        const float StickerSeamWidth = 210;
        static readonly Rect WorkPacket = new Rect(121, 263, 238, 329);
        static readonly Rect StickerExtractGrip = new Rect(147, 264, 186, 58);
        static readonly Rect StickerExtraction = new Rect(146, 273, 188, 188);
        static readonly Rect StickerPeelView = new Rect(98, 273, 284, 284);
        static readonly Vector2 StickerPeelDirection = new Vector2(-.78f, .625f);
        static readonly Color PacketGuide = Hex("FFF2C8");
        static readonly Color PacketShadow = Hex("604324");
        Material _stickerFoldMaterial;
        RenderTexture _stickerFoldTarget;
        Texture _lastFoldPaper;
        float _lastFoldProgress = -1;
        // Position of the top-right usable point of each die-cut backing, in the original art.
        static readonly Vector2[] BackingCorners =
        {
            new Vector2(.964f,.464f), new Vector2(.864f,.185f), new Vector2(.547f,.038f),
            new Vector2(.700f,.160f), new Vector2(.950f,.045f), new Vector2(.924f,.058f),
            new Vector2(.767f,.076f), new Vector2(.947f,.344f), new Vector2(.962f,.225f), new Vector2(.886f,.024f)
        };

        float StickerProgressShown
        {
            get
            {
                float returning = Mathf.SmoothStep(0, 1, (Now - _stickerReturnAt) / .23f);
                return Mathf.Max(_stickerProgress, _stickerReturnFrom * (1 - returning));
            }
        }

        void StartStickerUnpacking()
        {
            _stickerStep = StickerStep.Tear;
            _stickerStepAt = Now;
            _stickerProgress = 0;
            _stickerReturnAt = -10;
        }

        static float PacketMouthY => WorkPacket.y + WorkPacket.height * PacketCut;

        static Vector2 TearHandle(float progress) =>
            new Vector2(WorkPacket.x + 14 + StickerSeamWidth * progress,
                PacketMouthY - 1);

        Rect StickerBackingRect(int design)
        {
            var tex = Art($"Album/Stickers/back-{design + 1:D2}");
            return tex == null ? StickerPeelView : FitWorkbenchRect(StickerPeelView, tex.width / (float)tex.height);
        }

        Vector2 BackingGrip(int design)
        {
            Rect rect = StickerBackingRect(design);
            var corner = BackingCorners[design];
            return new Vector2(rect.x + rect.width * corner.x, rect.y + rect.height * corner.y) - StickerPeelDirection * 9;
        }

        void DrawStickerUnpacking(int design)
        {
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            Fill(new Rect(0, 0, W, H), new Color(.10f, .105f, .07f, .24f));
            Plate(new Rect(20, 22, 440, 86), Paper, 22);

            string title, hint;
            int step = 1;
            switch (_stickerStep)
            {
                case StickerStep.Tear:
                    title = "Оторви край";
                    hint = "Возьми язычок и веди вправо вдоль шва.";
                    break;
                case StickerStep.Extract:
                    title = "Достань стикер";
                    hint = "Возьми выступающий край и потяни вверх.";
                    step = 2;
                    break;
                case StickerStep.Peel:
                    title = "Сними подложку";
                    hint = "Подхвати уголок и потяни наискосок вниз.";
                    step = 3;
                    break;
                default:
                    title = "Стикер готов";
                    hint = "Выбери место в альбоме.";
                    step = 3;
                    break;
            }
            Label(new Rect(38, 33, 287, 56), title, 30, Ink, align: TextAnchor.MiddleLeft);
            if (Button(new Rect(333, 41, 107, 42), "К книге", false, 17))
            {
                CancelStickerGesture();
                _stickerAtBench = false;
                return;
            }
            for (int i = 0; i < 3; i++)
                Panel(new Rect(204 + 25 * i, 674, 19, 4), i < step ? Hex("DFBB76") : Hex("83927E"), 2);
            Plate(new Rect(48, 695, 384, 72), Paper, 19);
            Label(new Rect(66, 701, 348, 57), hint, 20, Ink, true);
            if (Event.current.type != EventType.Repaint) return;

            float progress = StickerProgressShown;
            switch (_stickerStep)
            {
                case StickerStep.Tear: DrawStickerTear(progress); break;
                case StickerStep.Extract: DrawStickerExtraction(design, progress); break;
                case StickerStep.Peel: DrawStickerBacking(design, progress); break;
                default: DrawStickerFlip(design); break;
            }
        }

        void DrawStickerPacket(Rect rect) =>
            Image(rect, "Album/Stickers/packet", ScaleMode.ScaleToFit);

        void DrawStickerTear(float progress)
        {
            DrawToyShadow(new Rect(137, 554, 206, 61), new Vector2(.67f, .53f));
            var texture = Art("Album/Stickers/packet");
            if (texture == null) return;
            if (progress <= .001f)
            {
                GUI.DrawTexture(WorkPacket, texture, ScaleMode.StretchToFill, true);
            }
            else
            {
                DrawPacketBody(texture);
                float edge = Mathf.Clamp01((TearHandle(progress).x - WorkPacket.x) / WorkPacket.width);
                var intact = new Rect(WorkPacket.x + edge * WorkPacket.width, WorkPacket.y,
                    (1 - edge) * WorkPacket.width, WorkPacket.height * PacketCut + 1);
                StickerSlice(texture, intact, edge, 0, 1, PacketCut);
                DrawTornStrip(texture, edge, 11 * progress);
            }

            for (int i = 0; i < 22; i++)
            {
                float a = i / 22f, b = a + .025f;
                if (a < progress) continue;
                Vector2 from = TearHandle(a), to = TearHandle(b);
                UnwrapStroke(from + Vector2.down, to + Vector2.down, PacketShadow, 2.7f);
                UnwrapStroke(from, to, PacketGuide, 1.6f);
            }
            Vector2 handle = TearHandle(progress);
            if (progress >= .94f) return;
            var mark = new Rect(handle - Vector2.one * 8, Vector2.one * 16);
            Panel(Inset(mark, -3), new Color(.99f, .84f, .50f, .24f), 11);
            Outline(mark, PacketGuide, 8, 1.9f);
        }

        void DrawPacketBody(Texture texture)
        {
            float y = PacketMouthY;
            var lower = new Rect(WorkPacket.x, y, WorkPacket.width, WorkPacket.yMax - y);
            StickerSlice(texture, lower, 0, PacketCut, 1, 1);
            UnwrapStroke(new Vector2(lower.x + 8, y + 2), new Vector2(lower.xMax - 8, y + 2),
                Hex("CFAE67"), 2f);
        }

        void DrawTornStrip(Texture texture, float fraction, float lift)
        {
            float width = WorkPacket.width * fraction;
            var scrap = new Rect(WorkPacket.x, WorkPacket.y - lift, width, WorkPacket.height * PacketCut);
            StickerSlice(texture, scrap, 0, 0, fraction, PacketCut);
        }

        Rect ExtractedSticker(float progress)
        {
            var item = StickerExtraction;
            item.y -= progress * StickerExtractDistance;
            return item;
        }

        void DrawStickerExtraction(int design, float progress)
        {
            var packet = Art("Album/Stickers/packet");
            if (packet == null) return;
            float age = Now - _stickerStepAt;
            if (age < .38f)
            {
                float flight = Mathf.SmoothStep(0, 1, age / .38f);
                var color = GUI.color;
                GUI.color *= new Color(1, 1, 1, 1 - flight);
                DrawTornStrip(packet, 1, 11 + 104 * flight);
                GUI.color = color;
            }
            DrawToyShadow(new Rect(137, 554, 206, 61), new Vector2(.67f, .53f));
            var lip = new Rect(WorkPacket.x + 7, PacketMouthY - 6, WorkPacket.width - 14, 16);
            Panel(lip, Hex("503A27"), 6, Hex("AA854D"));
            var clip = new Rect(115, 114, 250, PacketMouthY - 113);
            var revealed = ExtractedSticker(progress);
            GUI.BeginGroup(clip);
            revealed.position -= clip.position;
            StickerArt(design, revealed, true);
            GUI.EndGroup();
            DrawPacketBody(packet);
            if (_stickerControl == 0)
            {
                var point = new Vector2(240, PacketMouthY - 26);
                UnwrapStroke(point + Vector2.down * 11, point - Vector2.down * 7, PacketGuide, 2);
                UnwrapStroke(point + new Vector2(-6, -1), point - Vector2.down * 7, PacketGuide, 2);
                UnwrapStroke(point + new Vector2(6, -1), point - Vector2.down * 7, PacketGuide, 2);
            }
        }

        void DrawStickerBacking(int design, float progress)
        {
            float settle = Mathf.SmoothStep(0, 1, (Now - _stickerStepAt) / StickerSettleDuration);
            if (settle < 1)
            {
                var emerge = ExtractedSticker(1);
                var at = new Rect(Vector2.Lerp(emerge.position, StickerPeelView.position, settle),
                    Vector2.Lerp(emerge.size, StickerPeelView.size, settle));
                StickerArt(design, at, true);
                return;
            }
            Rect fit = StickerBackingRect(design);
            var texture = Art($"Album/Stickers/back-{design + 1:D2}");
            if (texture == null) return;
            DrawToyShadow(new Rect(fit.x + 12, fit.yMax - 28, fit.width - 24, 52), new Vector2(.62f, .60f));
            DrawPeelingPaper(texture, fit, BackingCorners[design], progress);

            var tab = BackingGrip(design);
            tab += StickerPeelDirection * Mathf.Min(141, progress * 158);
            var old = GUI.matrix;
            GUIUtility.RotateAroundPivot(-34 - progress * 36, tab);
            var tabRect = new Rect(tab.x - 14, tab.y - 6, 28, 12);
            Panel(tabRect, Hex("F6E9CD"), 4, Hex("BF9969"));
            Fill(new Rect(tabRect.x + 5, tabRect.y + 3, 18, 1), Hex("FFF8EA"));
            GUI.matrix = old;
            if (progress <= .01f)
                Outline(new Rect(tab - Vector2.one * 18, Vector2.one * 36), PacketGuide, 18, 1.4f);
        }

        void DrawPeelingPaper(Texture texture, Rect rect, Vector2 corner, float progress)
        {
            if (progress <= .001f)
            {
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
                return;
            }
            if (_stickerFoldMaterial == null)
            {
                var shader = Resources.Load<Shader>("Sunny/StickerBackingFold");
                _stickerFoldMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                _stickerFoldTarget = new RenderTexture(512, 512, 0, RenderTextureFormat.ARGB32)
                {
                    name = "Sticker release liner",
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
            }
            if (_lastFoldPaper != texture || _lastFoldProgress != progress || !_stickerFoldTarget.IsCreated())
            {
                _stickerFoldMaterial.SetVector("_Fold", new Vector4(corner.x - corner.y + .024f, progress, 0, 0));
                var active = RenderTexture.active;
                try { Graphics.Blit(texture, _stickerFoldTarget, _stickerFoldMaterial); }
                finally { RenderTexture.active = active; }
                _lastFoldPaper = texture;
                _lastFoldProgress = progress;
            }
            GUI.DrawTexture(rect, _stickerFoldTarget, ScaleMode.StretchToFill, true);
        }

        void DisposeStickerFold()
        {
            if (_stickerFoldTarget != null)
            {
                _stickerFoldTarget.Release();
                Destroy(_stickerFoldTarget);
            }
            if (_stickerFoldMaterial != null) Destroy(_stickerFoldMaterial);
        }

        void DrawStickerFlip(int design)
        {
            float t = Mathf.InverseLerp(0, StickerFlipDuration, Now - _stickerFlipAt);
            float spin = Mathf.Cos(Mathf.SmoothStep(0, Mathf.PI, Mathf.Clamp01(t * 1.25f)));
            var center = Vector2.Lerp(StickerPeelView.center, StickerWell.center, Mathf.Pow(t, 3.3f));
            float size = Mathf.Lerp(StickerPeelView.width, 103, Mathf.Pow(t, 2.6f));
            var previous = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(Mathf.Max(.015f, Mathf.Abs(spin)), 1), center);
            StickerArt(design, new Rect(center - Vector2.one * (size / 2), Vector2.one * size), spin > 0);
            GUI.matrix = previous;
        }

        static void StickerSlice(Texture texture, Rect target, float x0, float y0, float x1, float y1)
        {
            if (target.width <= 0.01f || target.height <= 0.01f) return;
            GUI.DrawTextureWithTexCoords(target, texture, new Rect(x0, 1 - y1, x1 - x0, y1 - y0), true);
        }
    }
}
