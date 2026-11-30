using Faunaria.Core;
using UnityEngine;

namespace Faunaria.UI
{
    sealed class BespokePuzzle
    {
        public readonly BespokeFinale Kind;
        public readonly float[] Water = new float[3];
        public readonly int[] Notes = { -1, -1, -1 };
        public static readonly int[] Score = { 0, 2, 1 };
        public float A, B, C, Speed, Angle, LastTime, CompletedAt = -1;
        public int Action = -1, Phase, Pulse, NextNote = -1;
        public bool FirstPin, SecondPin, Click;
        public string Status;
        float _pressedAt, _nextBeat, _retryAt;

        public bool Complete => CompletedAt >= 0;
        public bool Holding => Action >= 0;
        public BespokePuzzle(BespokeFinale kind)
        {
            Kind = kind;
            if (kind == BespokeFinale.Optics) A = .13f;
            if (kind == BespokeFinale.Water) { Water[1] = .32f; Water[2] = .63f; }
        }

        public void Start(int action, float now)
        {
            Action = action;
            _pressedAt = now;
            Status = null;
            if (Kind == BespokeFinale.Brake && Phase == 0 && now >= _retryAt)
            {
                A = 0;
                Speed = .22f;
                Phase = 1;
            }
            else if (Kind == BespokeFinale.Pilot && Phase == 0)
                Phase = 1;
            else if (Kind == BespokeFinale.Grip && Phase == 0)
                Phase = 1;
        }

        public void Drag(Vector2 delta, float now)
        {
            if (!Holding || Complete) return;
            switch (Kind)
            {
                case BespokeFinale.Optics:
                    A = Mathf.Clamp01(A + delta.x / 125);
                    break;
                case BespokeFinale.Sluice:
                    if (Action == 0) A = Mathf.Clamp01(A + (delta.x - delta.y) / 100);
                    if (Action == 1 && B >= .94f) C = Mathf.Clamp01(C - delta.y / 81);
                    if (Action == 1 && B < .94f) Status = "Давление держит створку. Сравняй поплавки.";
                    break;
                case BespokeFinale.Pilot:
                    B = Mathf.Clamp(B + delta.y / 92, -.94f, .94f);
                    break;
                case BespokeFinale.Balance:
                    if (Action == 1 && Phase == 1) A = Mathf.Repeat(A + delta.x / 242, 1);
                    break;
                case BespokeFinale.Grip:
                    if (Phase == 1)
                    {
                        A = Mathf.Clamp01(A - delta.x / 95);
                        B = Mathf.Clamp01(B - delta.y / 103);
                    }
                    break;
                case BespokeFinale.Bolt:
                    if (Action == 0 && delta.y < -1) FirstPin = true;
                    if (Action == 1 && delta.y > 1) SecondPin = true;
                    if (Action == 2 && FirstPin && SecondPin) A = Mathf.Clamp01(A + delta.x / 82);
                    if (Action == 2 && !(FirstPin && SecondPin)) Status = "Штифт перекрывает прорезь";
                    break;
                case BespokeFinale.Water:
                    A = Mathf.Clamp(A + delta.x / 114, -1, 1);
                    B = Mathf.Clamp01(B + delta.y / 65);
                    break;
                case BespokeFinale.Melody:
                    if (Action == 0 && Phase == 0) A = Mathf.Clamp01(A + Mathf.Abs(delta.x) / 61);
                    break;
            }
        }

        public void Release(float now)
        {
            if (!Holding) return;
            int action = Action;
            Action = -1;
            if (Complete) return;
            switch (Kind)
            {
                case BespokeFinale.Optics:
                    if (OpticsAligned) { A = .63f; Finish(now); }
                    break;
                case BespokeFinale.Sluice:
                    if (C > .84f) Finish(now);
                    break;
                case BespokeFinale.Balance:
                    if (action == 0 && Phase == 0)
                    {
                        Phase = 1;
                        Angle = 225;
                        Status = "Тяжёлая лопасть опустилась";
                    }
                    else if (action == 0 && Mathf.Abs(Mathf.DeltaAngle(A * 360, 242)) < 31)
                        Finish(now);
                    else if (action == 0)
                    {
                        Angle = 225;
                        Status = "Ротор ещё тянет в сторону";
                    }
                    break;
                case BespokeFinale.Signal:
                    bool longPulse = now - _pressedAt >= .38f;
                    if (longPulse == (Pulse == 1))
                    {
                        Pulse++;
                        Click = true;
                        if (Pulse == 3) Finish(now);
                        else Status = Pulse == 1 ? "Две вспышки впереди · ━  ●" : "Осталась короткая вспышка · ●";
                    }
                    else Status = Pulse == 1 ? "Удерживай ключ немного дольше" : "Для короткой вспышки быстро отпусти ключ";
                    break;
                case BespokeFinale.Grip:
                    if (A > .76f && B > .63f) Finish(now);
                    else { A = B = 0; Phase = 0; Status = "Подними письмо к устью сумки"; }
                    break;
                case BespokeFinale.Bolt:
                    if (action == 2 && A > .83f) Finish(now);
                    break;
                case BespokeFinale.Melody:
                    if (action > 0 && Phase == 0)
                    {
                        int socket = action - 1;
                        Notes[socket / 3] = socket % 3;
                        Click = true;
                    }
                    else if (A >= .65f && Phase == 0)
                    {
                        Phase = 1;
                        Pulse = 0;
                        _nextBeat = now;
                    }
                    else if (Phase == 0) A = 0;
                    break;
            }
        }

        public bool OpticsAligned => Mathf.Abs(A - .63f) < .065f;
        public bool TakeClick() { bool click = Click; Click = false; return click; }

        void Finish(float now)
        {
            CompletedAt = now;
            Click = true;
        }

        public void Tick(float now)
        {
            float dt = LastTime > 0 ? Mathf.Clamp(now - LastTime, 0, .05f) : 0;
            LastTime = now;
            if (Kind == BespokeFinale.Balance)
            {
                Angle = Complete ? Angle + dt * 390 : Mathf.MoveTowardsAngle(Angle, Phase > 0 ? 165 : 0, dt * 230);
                return;
            }
            if (Complete) return;
            switch (Kind)
            {
                case BespokeFinale.Brake when Phase == 1:
                    bool braking = Holding && now - _pressedAt > .23f;
                    // Near the stop, the lever leaves just enough travel to ease into the rubber buffer.
                    float creep = braking && A > .80f ? .11f : 0;
                    Speed = Mathf.Clamp(Speed + (braking ? -1.43f : .54f) * dt, creep, .95f);
                    A += Speed * dt;
                    if (A < 1) break;
                    A = 1;
                    if (Speed < .51f) Finish(now);
                    else
                    {
                        Phase = 0;
                        _retryAt = now + .32f;
                        Status = "Буфер качнулся. Отпусти и попробуй притормозить раньше.";
                    }
                    break;
                case BespokeFinale.Sluice:
                    if (A >= .25f) B = Mathf.MoveTowards(B, 1, dt * (.25f + A * .63f));
                    break;
                case BespokeFinale.Pilot when Phase > 0:
                    B = Mathf.Clamp(B + dt * (Phase == 1 ? .095f : -.095f), -1, 1);
                    float checkpoint = Phase == 1 ? .40f : .74f;
                    if (A < checkpoint || Phase >= 3) A += dt * .35f;
                    else if (Mathf.Abs(B - (Phase == 1 ? .39f : -.34f)) < .27f)
                    {
                        Phase++;
                        Status = Phase == 2 ? "Держи курс ко второму буйку" : "Выходи к причалу";
                        Click = true;
                    }
                    else Status = Phase == 1 ? "Подрули к первому буйку" : "Подрули ко второму буйку";
                    if (Phase >= 3 && A >= 1) { A = 1; Finish(now); }
                    break;
                case BespokeFinale.Water:
                    if (Holding && B > .22f)
                    {
                        int pot = Mathf.Clamp(Mathf.RoundToInt(A + 1), 0, 2);
                        if (Mathf.Abs(A - (pot - 1)) < .29f)
                            Water[pot] = Mathf.Clamp01(Water[pot] + dt * B * 1.10f);
                        if (Water[0] >= 1 && Water[1] >= 1 && Water[2] >= 1) Finish(now);
                    }
                    else if (!Holding) B = Mathf.MoveTowards(B, 0, 5 * dt);
                    break;
                case BespokeFinale.Melody when Phase == 1:
                    Angle += 280 * dt;
                    if (now < _nextBeat) break;
                    if (Pulse < 3)
                    {
                        NextNote = Notes[Pulse++];
                        _nextBeat = now + .27f;
                    }
                    else if (Notes[0] == Score[0] && Notes[1] == Score[1] && Notes[2] == Score[2])
                        Finish(now);
                    else
                    {
                        Phase = 0;
                        A = 0;
                        Status = "Сверь штифты с тремя колонками на схеме";
                    }
                    break;
            }
        }
    }
}
