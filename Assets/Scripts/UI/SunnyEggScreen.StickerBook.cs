using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    public sealed partial class SunnyEggScreen
    {
        enum StickerStep { Shelf, Tear, Extract, Peel, Flip, Stick }
        static readonly Rect StickerWell = new Rect(177, 713, 126, 98);
        static readonly Rect StickerLeftPage = new Rect(42, 265, 199, 269);
        static readonly Rect StickerRightPage = new Rect(241, 265, 197, 269);
        static readonly Rect StickerCover = new Rect(14, 236, 452, 370);
        static readonly Color PageCream = Hex("FFEDC9"), PageEdge = Hex("CB9A66"), PageRule = Hex("EAD2A9");
        bool _showStickerBook;
        bool StickerBookVisible => _screen == 2 && _showStickerBook && !Opening && !AlbumInsertAnimating;
        StickerStep _stickerStep;
        int _stickerControl, _stickerSpread, _previousSpread;
        float _stickerProgress, _pageTurnAt = -10, _stickerFlipAt = -10, _stickerPressedProgress;
        float _stickerPlacedAt = -10;
        Vector2 _stickerPress, _stickerPointer;
        AlbumSticker _justPlaced;
        bool TurningStickerPage => Now - _pageTurnAt < .46f;
        bool _stickerAtBench;
        float _stickerStepAt, _stickerReturnAt = -10, _stickerReturnFrom;
        bool HasOpenPacket => _stickerStep is StickerStep.Tear or StickerStep.Extract or StickerStep.Peel or StickerStep.Flip;
        bool StickerUnpacking => _stickerAtBench && HasOpenPacket;
        const float PlacedStickerSize = 117;

        void DrawStickerBook()
        {
            if (_stickerStep == StickerStep.Flip && Now - _stickerFlipAt > StickerFlipDuration)
            {
                _stickerStep = StickerStep.Stick;
                _stickerAtBench = false;
            }
            int stock = P.StickerPackets.Count;
            if (StickerUnpacking && stock > 0)
            {
                HandleStickerBookInput();
                DrawStickerUnpacking(P.StickerPackets[0]);
                return;
            }
            Image(new Rect(0, 0, W, H), "Assembly/workbench", ScaleMode.ScaleAndCrop);
            Fill(new Rect(0, 0, W, H), new Color(.19f, .12f, .07f, .14f));
            DrawStickerPackets(stock);
            DrawStickerMotifs();
            HandleStickerBookInput();
            DrawBookBinding();
            if (TurningStickerPage)
            {
                bool starting = Now - _pageTurnAt < .23f;
                bool forward = _stickerSpread > _previousSpread;
                DrawBookPage((starting && forward ? _previousSpread : _stickerSpread) * 2, StickerLeftPage, true);
                DrawBookPage((starting && !forward ? _previousSpread : _stickerSpread) * 2 + 1, StickerRightPage, false);
                DrawStickerPageTurn();
            }
            else
            {
                DrawBookPage(_stickerSpread * 2, StickerLeftPage, true);
                DrawBookPage(_stickerSpread * 2 + 1, StickerRightPage, false);
            }

            DrawStickerPageControls();

            if (_stickerStep == StickerStep.Stick && stock > 0)
            {
                if (_stickerControl == 0)
                {
                    Plate(StickerWell, Hex("DEDCC1"), 17);
                    Outline(Inset(StickerWell, 5), Hex("A59063"), 13, 1.5f);
                    StickerArt(P.StickerPackets[0], Inset(StickerWell, 7), false);
                    var tip = new Rect(26, 743, 137, 53);
                    Panel(tip, Hex("29483B"), 12);
                    Label(Inset(tip, 7), "Перетащи на страницу", 16, Cream, true);
                }
                else
                {
                    int design = P.StickerPackets[0];
                    Vector2 at = _stickerPointer;
                    bool overPage = StickerDrop(design, out Rect page, out _, out Vector2 center);
                    if (overPage)
                    {
                        at = center;
                        Outline(Inset(page, 5), Hex("ADCB96"), 9, 1.7f);
                    }
                    DrawToyShadow(new Rect(at.x - 43, at.y + 41, 86, 21), new Vector2(.55f, .6f));
                    float size = overPage ? PlacedStickerSize : 124f;
                    StickerArt(design, new Rect(at - Vector2.one * size / 2, Vector2.one * size), false);
                }
            }
            else DrawStickerCollectionSummary();
        }

        void DrawStickerPackets(int stock)
        {
            var rack = new Rect(22, 103, 436, 72);
            Plate(rack, Paper, 20);
            Outline(Inset(rack, 4), Hex("D4AB79"), 15, 1.1f);
            if (Event.current.type == EventType.Repaint)
            {
                var old = GUI.matrix;
                GUIUtility.RotateAroundPivot(-10, new Vector2(59, 139));
                DrawStickerPacket(new Rect(41, 115, 35, 48));
                GUI.matrix = old;
            }
            Label(new Rect(89, 113, 161, 29), $"Пакетики · {stock}", 19, Ink, align: TextAnchor.MiddleLeft);
            Label(new Rect(89, 141, 160, 22), "Находки из капсул", 13, Muted, align: TextAnchor.MiddleLeft);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && stock > 0 && (_stickerStep == StickerStep.Shelf || HasOpenPacket);
            if (Button(new Rect(258, 117, 179, 45), HasOpenPacket ? "Продолжить" : "Открыть стикер", true, 18))
            {
                if (!HasOpenPacket) StartStickerUnpacking();
                _stickerAtBench = true;
            }
            GUI.enabled = enabled;
        }

        void DrawStickerPageControls()
        {
            var strip = new Rect(105, 625, 270, 40);
            Panel(strip, Hex("234D44"), 15, Hex("CDAD76"));
            bool enabled = GUI.enabled;
            bool ready = enabled && !StickerUnpacking && !TurningStickerPage && _stickerControl == 0;
            GUI.enabled = ready && _stickerSpread > 0;
            if (Button(new Rect(113, 630, 39, 30), "‹", false, 22)) ChangeStickerSpread(-1);
            GUI.enabled = ready && _stickerSpread < EggGame.StickerPages / 2 - 1;
            if (Button(new Rect(328, 630, 39, 30), "›", false, 22)) ChangeStickerSpread(1);
            GUI.enabled = enabled;
            Label(new Rect(152, 628, 176, 34), $"Страницы {_stickerSpread * 2 + 1}–{_stickerSpread * 2 + 2}", 17, Paper);
        }

        void DrawStickerMotifs()
        {
            int seen = 0;
            foreach (var sticker in P.AlbumStickers) seen |= 1 << sticker.Design;

            var index = new Rect(43, 186, 394, 42);
            Panel(index, Hex("345648"), 13, Hex("AC9367"));
            for (int design = 0; design < EggAlbum.Series.Length; design++)
            {
                var cell = new Rect(52 + design * 38, 191, 34, 32);
                Outline(cell, Hex("788666"), 7, 1);
                if ((seen & (1 << design)) != 0) StickerArt(design, Inset(cell, 3), false);
                else Label(cell, "·", 20, Hex("D0BC8F"));
            }
        }

        void DrawStickerCollectionSummary()
        {
            int seen = 0, designs = 0;
            foreach (var sticker in P.AlbumStickers)
            {
                int bit = 1 << sticker.Design;
                if ((seen & bit) == 0) designs++;
                seen |= bit;
            }
            var plate = new Rect(103, 744, 274, 47);
            Panel(plate, Hex("F4E2C3"), 14, Hex("CDA97D"));
            Label(Inset(plate, 5), $"Мотивы · {designs} из {EggAlbum.Series.Length}     Вклеено · {P.AlbumStickers.Count}", 16, Ink);
        }

        void DrawBookBinding()
        {
            DrawToyShadow(new Rect(17, 577, 446, 33), new Vector2(.66f, .8f));
            if (Art("Album/Stickers/book-binding") != null)
            {
                Image(StickerCover, "Album/Stickers/book-binding", ScaleMode.ScaleToFit);
                return;
            }
            var cover = StickerCover;
            Plate(cover, Hex("326B62"), 21);
            Outline(Inset(cover, 5), Hex("A08151"), 17, 1.6f);
            Panel(Inset(cover, 11), Hex("AC7950"), 12);
            Panel(Inset(cover, 17), Hex("E2C396"), 10);
            for (int i = 0; i < 4; i++)
                Fill(new Rect(38, 582 + i, 403, .7f), PageEdge);
            Panel(new Rect(227, 245, 26, 23), Hex("BA5844"), 4);
        }

        void DrawBookPage(int number, Rect page, bool left, bool turning = false)
        {
            if (turning || Art("Album/Stickers/book-binding") == null)
            {
                var texture = Art(left ? "Album/Stickers/paper-left" : "Album/Stickers/paper-right");
                if (texture != null)
                {
                    if (Event.current.type == EventType.Repaint) GUI.DrawTexture(page, texture, ScaleMode.StretchToFill, true);
                }
                else
                {
                    Panel(page, PageCream, 11, PageEdge);
                    Outline(Inset(page, 11), PageRule, 10, 1);
                }
            }
            Label(new Rect(page.x + 12, page.yMax - 21, page.width - 24, 19), (number + 1).ToString(), 13, Hex("94663D"),
                align: left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
            if (Event.current.type != EventType.Repaint) return;

            GUI.BeginGroup(page);
            foreach (var item in P.AlbumStickers)
            {
                if (item.Page != number) continue;
                float scale = 1;
                if (item == _justPlaced)
                {
                    float t = Mathf.Clamp01((Now - _stickerPlacedAt) / .36f);
                    scale = 1 + Mathf.Sin(t * Mathf.PI * 2) * (1 - t) * .19f;
                }
                Vector2 center = new Vector2(page.width * item.X, page.height * item.Y);
                float size = PlacedStickerSize * scale;
                var sticker = new Rect(center - Vector2.one * size / 2, Vector2.one * size);
                StickerArt(item.Design, sticker, false);
                if (item == _justPlaced && Now - _stickerPlacedAt < .34f)
                {
                    float t = Mathf.InverseLerp(0, .34f, Now - _stickerPlacedAt);
                    Color gold = new Color(.8f, .48f, .14f, 1 - t);
                    Label(new Rect(sticker.xMax - 14, sticker.y - t * 12, 24, 24), "✦", 20, gold);
                    Label(new Rect(sticker.x - 9, sticker.center.y + 6, 25, 25), "✧", 20, gold);
                }
            }
            GUI.EndGroup();
        }

        void ChangeStickerSpread(int direction)
        {
            int next = Mathf.Clamp(_stickerSpread + direction, 0, EggGame.StickerPages / 2 - 1);
            if (next == _stickerSpread) return;
            _previousSpread = _stickerSpread;
            _stickerSpread = next;
            _pageTurnAt = Now;
        }

        void DrawStickerPageTurn()
        {
            if (Event.current.type != EventType.Repaint) return;
            bool forward = _stickerSpread > _previousSpread;
            float time = Mathf.InverseLerp(0, .46f, Now - _pageTurnAt);
            float cosine = Mathf.Cos(Mathf.SmoothStep(0, Mathf.PI, time));
            bool front = cosine >= 0;
            bool left = forward ^ front;
            var bounds = left ? StickerLeftPage : StickerRightPage;
            float scale = Mathf.Max(.013f, Mathf.Abs(cosine));
            int page = front ? _previousSpread * 2 + (forward ? 1 : 0) :
                _stickerSpread * 2 + (forward ? 0 : 1);
            float pivot = StickerLeftPage.xMax;
            float lift = Mathf.Sin(time * Mathf.PI) * 15;
            var old = GUI.matrix;
            var bend = Matrix4x4.identity;
            bend.m10 = (left ? 1 : -1) * (1 - scale) * .075f;
            GUI.matrix = old * Matrix4x4.Translate(new Vector3(pivot, -lift, 0)) * bend *
                Matrix4x4.Scale(new Vector3(scale, 1, 1)) * Matrix4x4.Translate(new Vector3(-pivot, 0));
            DrawBookPage(page, bounds, left, turning: true);
            for (int i = 0; i < 8; i++)
            {
                float width = bounds.width / 32;
                float x = left ? bounds.xMax - (i + 1) * width : bounds.x + i * width;
                Color tone = new Color(.30f, .18f, .09f, (1 - scale) * .46f * (8 - i) / 8);
                Fill(new Rect(x, bounds.y, width + .5f, bounds.height), tone);
            }
            GUI.matrix = old;
        }

        void HandleStickerBookInput()
        {
            int control = GUIUtility.GetControlID(FocusType.Passive);
            if (!GUI.enabled || P.StickerPackets.Count == 0 || TurningStickerPage) return;
            var input = Event.current;
            if (input.type == EventType.MouseDown && input.button == 0 && GUIUtility.hotControl == 0)
            {
                bool grabbed = _stickerStep switch
                {
                    StickerStep.Tear => StickerUnpacking && Vector2.Distance(input.mousePosition, TearHandle(_stickerProgress)) <= 32,
                    StickerStep.Extract => StickerUnpacking && StickerExtractGrip.Contains(input.mousePosition),
                    StickerStep.Peel => StickerUnpacking && Now - _stickerStepAt >= StickerSettleDuration &&
                        Vector2.Distance(input.mousePosition, BackingGrip(P.StickerPackets[0])) <= 35,
                    StickerStep.Stick => StickerWell.Contains(input.mousePosition),
                    _ => false
                };
                if (!grabbed) return;
                _stickerControl = GUIUtility.hotControl = control;
                _stickerPress = _stickerPointer = input.mousePosition;
                _stickerProgress = _stickerPressedProgress = StickerProgressShown;
                _stickerReturnAt = -10;
                input.Use();
                return;
            }
            if (_stickerControl == 0 || GUIUtility.hotControl != _stickerControl) return;
            bool released = input.type == EventType.MouseUp && input.button == 0;
            if (input.type != EventType.MouseDrag && !released) return;
            _stickerPointer = input.mousePosition;
            Vector2 delta = _stickerPointer - _stickerPress;
            if (_stickerStep == StickerStep.Tear && Mathf.Abs(delta.y) <= 55f)
                _stickerProgress = Mathf.Max(_stickerProgress, Mathf.Clamp01(_stickerPressedProgress + delta.x / StickerSeamWidth));
            if (_stickerStep == StickerStep.Extract)
                _stickerProgress = Mathf.Clamp01(_stickerPressedProgress - delta.y / StickerExtractDistance);
            if (_stickerStep == StickerStep.Peel)
                _stickerProgress = Mathf.Clamp01(_stickerPressedProgress + Vector2.Dot(delta, StickerPeelDirection) / 156);
            if (released) FinishStickerGesture();
            input.Use();
        }

        void FinishStickerGesture()
        {
            GUIUtility.hotControl = _stickerControl = 0;
            if (_stickerStep == StickerStep.Stick)
            {
                if (!StickerDrop(P.StickerPackets[0], out Rect page, out bool left, out Vector2 at)) return;
                float x = Mathf.InverseLerp(page.x, page.xMax, at.x);
                float y = Mathf.InverseLerp(page.y, page.yMax, at.y);
                if (!_game.PlaceSticker(_stickerSpread * 2 + (left ? 0 : 1), x, y)) return;
                _justPlaced = P.AlbumStickers[P.AlbumStickers.Count - 1];
                _stickerPlacedAt = Now;
                _stickerStep = StickerStep.Shelf;
                Save();
                return;
            }
            if (_stickerProgress >= .94f)
            {
                _stickerStep = _stickerStep switch
                {
                    StickerStep.Tear => StickerStep.Extract,
                    StickerStep.Extract => StickerStep.Peel,
                    _ => StickerStep.Flip
                };
                _stickerStepAt = Now;
                if (_stickerStep == StickerStep.Flip) _stickerFlipAt = Now;
                _stickerProgress = 0;
            }
            else if (_stickerStep != StickerStep.Tear)
            {
                _stickerReturnFrom = _stickerProgress;
                _stickerReturnAt = Now;
                _stickerProgress = 0;
            }
        }

        bool StickerDrop(int design, out Rect page, out bool left, out Vector2 at)
        {
            at = _stickerPointer;
            left = StickerLeftPage.Contains(at);
            page = left ? StickerLeftPage : StickerRightPage;
            if (!page.Contains(at)) return false;
            var texture = Art($"Album/Stickers/front-{design + 1:D2}");
            Vector2 half = Vector2.one * (PlacedStickerSize / 2);
            if (texture != null)
            {
                if (texture.width > texture.height) half.y *= texture.height / (float)texture.width;
                else half.x *= texture.width / (float)texture.height;
            }
            at.x = Mathf.Clamp(at.x, page.x + half.x + 3, page.xMax - half.x - 3);
            at.y = Mathf.Clamp(at.y, page.y + half.y + 3, page.yMax - half.y - 3);
            return true;
        }

        void StickerArt(int design, Rect rect, bool reverse)
        {
            if (Event.current.type != EventType.Repaint) return;
            Image(rect, $"Album/Stickers/{(reverse ? "back" : "front")}-{design + 1:D2}");
        }

        void CancelStickerGesture()
        {
            if (_stickerControl == 0) return;
            _stickerControl = 0;
            if (_stickerStep != StickerStep.Tear) _stickerProgress = 0;
            _releasePointer = true;
        }

        void ResetStickerBook()
        {
            CancelStickerGesture();
            _showStickerBook = false;
            _stickerStep = StickerStep.Shelf;
            _stickerAtBench = false;
            _stickerReturnAt = -10;
            _stickerSpread = 0;
            _stickerProgress = 0;
            _pageTurnAt = _stickerPlacedAt = -10;
            _justPlaced = null;
        }
    }
}
