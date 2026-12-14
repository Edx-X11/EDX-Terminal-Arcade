// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Pong as a cartridge, against the computer: UP and DOWN move your paddle (tap to nudge, it keeps gliding a little),
// A serves. First to 7 wins; the score is your points times 100 plus your longest rally.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EDXPong : EDXCartridge
    {
        private float _bx, _by, _vx, _vy, _you, _cpu, _glide;
        private int _yourPoints, _cpuPoints, _rally, _bestRally;
        private bool _serving;
        private const int Top = 12;   // the court starts below the score line

        public override void _Begin()
        {
            _yourPoints = 0; _cpuPoints = 0; _rally = 0; _bestRally = 0;
            score = 0; over = false; scoreCounts = true;
            _you = PongRules.Height / 2f - PongRules.Paddle / 2f;
            _cpu = _you;
            Serve(1f);
        }

        private void Serve(float direction)
        {
            _bx = PongRules.Width / 2f - 1f;
            _by = PongRules.Height / 2f - 1f;
            _vx = 0.9f * direction;
            _vy = Random.Range(-0.5f, 0.5f);
            _rally = 0;
            _serving = true;
        }

        public override void _Press(int button)
        {
            if (over) return;
            if (button == ButtonUp) { _glide = -1.6f; _you = PongRules.ClampPaddle(_you - 3f); }
            else if (button == ButtonDown) { _glide = 1.6f; _you = PongRules.ClampPaddle(_you + 3f); }
            else if (button == ButtonA) _serving = false;
        }

        public override void _Tick()
        {
            if (!over)
            {
                _you = PongRules.ClampPaddle(_you + _glide);
                _glide *= 0.8f;
                _cpu = PongRules.ComputerMove(_cpu, _by, _vx, 0.9f);
                if (!_serving) Step();
            }
            Draw();
        }

        private void Step()
        {
            _bx += _vx;
            _by = PongRules.BounceWalls(_by + _vy, ref _vy);
            float speed = Mathf.Min(Mathf.Abs(_vx) * 1.05f, 2.2f);
            if (_vx < 0f && PongRules.HitsPaddle(_bx, _by, PongRules.PaddleX, _you))
            {
                _vx = speed;
                _vy = PongRules.Deflect(_by, _you, speed);
                _rally++;
                if (_rally > _bestRally) _bestRally = _rally;
            }
            else if (_vx > 0f && PongRules.HitsPaddle(_bx, _by, PongRules.Width - 1f - PongRules.PaddleX, _cpu))
            {
                _vx = -speed;
                _vy = PongRules.Deflect(_by, _cpu, speed);
            }
            if (_bx < -2f) { _cpuPoints++; Point(1f); }
            else if (_bx > PongRules.Width) { _yourPoints++; Point(-1f); }
        }

        private void Point(float serveTowards)
        {
            score = _yourPoints * 100 + _bestRally;
            if (_yourPoints >= 7 || _cpuPoints >= 7)
            {
                scoreCounts = _yourPoints >= 7;
                _GameOver();
                return;
            }
            Serve(serveTowards);
        }

        private void Draw()
        {
            screen.Clear(screen.Palette(0));
            screen.Text(4, 2, _yourPoints.ToString(), screen.Palette(3));
            screen.Text(57, 2, _cpuPoints.ToString(), screen.Palette(7));
            screen.TextCentred(2, _serving && !over ? "A SERVE" : "RALLY " + _rally, screen.Palette(11));
            for (int y = 0; y < (int)PongRules.Height; y += 4) screen.Pixel(32, Top + y, screen.Palette(2));
            screen.Rect((int)PongRules.PaddleX, Top + Mathf.RoundToInt(_you), 1, (int)PongRules.Paddle, screen.Palette(3));
            screen.Rect((int)(PongRules.Width - 1f - PongRules.PaddleX), Top + Mathf.RoundToInt(_cpu), 1, (int)PongRules.Paddle, screen.Palette(7));
            screen.Rect(Mathf.RoundToInt(_bx), Top + Mathf.RoundToInt(_by), (int)PongRules.Ball, (int)PongRules.Ball, screen.Palette(5));
        }
    }
}
