// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// Mahjong solitaire as a cartridge: a 36-tile pyramid in pixel tiles. The arrows move between tiles, A picks a tile
// and then its match, B shows a hint (it costs 10 seconds). Free tiles are bright; every deal can be won.
// The score is your time in seconds, and lower is better.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EDXMahjong : EDXCartridge
    {
        private const int TileW = 8, TileH = 10, Ox = 7, Oy = 12;
        private int[] _faces, _present, _xs, _ys, _zs;
        private int _cursor, _picked, _frames, _hintA, _hintB, _hintTimer;
        private bool _stuck;

        public override void _Begin()
        {
            higherIsBetter = false;
            _xs = MahjongRules.Xs(); _ys = MahjongRules.Ys(); _zs = MahjongRules.Zs();
            _faces = new int[MahjongRules.Tiles];
            _present = new int[MahjongRules.Tiles];
            int[] picks = new int[60];
            for (int tries = 0; tries < 50; tries++)
            {
                for (int i = 0; i < picks.Length; i++) picks[i] = Roll(0, 100000);
                if (MahjongRules.Deal(_faces, picks)) break;
            }
            for (int i = 0; i < MahjongRules.Tiles; i++) _present[i] = 1;
            _cursor = MahjongRules.Tiles - 1;   // start on the top
            _picked = -1; _frames = 0; _hintA = -1; _hintB = -1; _stuck = false;
            score = 0; over = false; scoreCounts = true;
        }

        public override void _Press(int button)
        {
            if (over) return;
            if (button == ButtonA) Pick();
            else if (button == ButtonB) Hint();
            else Move(button);
        }

        private void Move(int button)
        {
            int dx = button == ButtonLeft ? -1 : (button == ButtonRight ? 1 : 0);
            int dy = button == ButtonUp ? -1 : (button == ButtonDown ? 1 : 0);
            int best = -1;
            float bestScore = 99999f;
            float cx = _xs[_cursor] - _zs[_cursor] * 0.25f, cy = _ys[_cursor] - _zs[_cursor] * 0.25f;
            for (int i = 0; i < MahjongRules.Tiles; i++)
            {
                if (_present[i] == 0 || i == _cursor) continue;
                float tx = _xs[i] - _zs[i] * 0.25f - cx, ty = _ys[i] - _zs[i] * 0.25f - cy;
                float along = tx * dx + ty * dy;
                if (along <= 0.01f) continue;
                float across = Mathf.Abs(tx * dy) + Mathf.Abs(ty * dx);
                float s = along + across * 2f - (MahjongRules.IsFree(_present, i, _xs, _ys, _zs) ? 0.3f : 0f) - _zs[i] * 0.1f;
                if (s < bestScore) { bestScore = s; best = i; }
            }
            if (best >= 0) _cursor = best;
        }

        private void Pick()
        {
            if (_present[_cursor] == 0 || !MahjongRules.IsFree(_present, _cursor, _xs, _ys, _zs)) return;
            if (_picked < 0 || _picked == _cursor) { _picked = _picked == _cursor ? -1 : _cursor; return; }
            if (MahjongRules.CanMatch(_faces, _present, _picked, _cursor, _xs, _ys, _zs))
            {
                _present[_picked] = 0;
                _present[_cursor] = 0;
                _picked = -1;
                _hintA = -1;
                if (MahjongRules.Left(_present) == 0) { score = Mathf.Max(1, _frames / 30); _GameOver(); return; }
                if (MahjongRules.Hint(_faces, _present, _xs, _ys, _zs) < 0) { _stuck = true; scoreCounts = false; _GameOver(); return; }
                for (int i = MahjongRules.Tiles - 1; i >= 0; i--) if (_present[i] == 1) { _cursor = i; break; }
            }
            else _picked = _cursor;
        }

        private void Hint()
        {
            int h = MahjongRules.Hint(_faces, _present, _xs, _ys, _zs);
            if (h < 0) return;
            _hintA = h / 100; _hintB = h % 100; _hintTimer = 60;
            _frames += 300;   // 10 seconds
        }

        public override void _Tick()
        {
            if (!over) _frames++;
            if (_hintTimer > 0 && --_hintTimer == 0) { _hintA = -1; _hintB = -1; }
            Draw();
        }

        private void Draw()
        {
            screen.Clear(screen.Palette(0));
            screen.Text(2, 2, "PAIRS " + (MahjongRules.Left(_present) / 2), screen.Palette(3));
            screen.Text(46, 2, (_frames / 30).ToString(), screen.Palette(11));
            for (int z = 0; z < 3; z++)
                for (int i = 0; i < MahjongRules.Tiles; i++)
                {
                    if (_present[i] == 0 || _zs[i] != z) continue;
                    int px = Ox + _xs[i] * TileW - z * 2, py = Oy + _ys[i] * TileH - z * 2;
                    bool free = MahjongRules.IsFree(_present, i, _xs, _ys, _zs);
                    screen.Rect(px + 1, py + 1, TileW, TileH, screen.Palette(2));                    // shadow / depth
                    screen.Rect(px, py, TileW - 1, TileH - 1, screen.Palette(free ? 5 : 11));
                    int face = _faces[i];
                    string mark = face < 9 ? (face + 1).ToString() : ((char)('A' + face - 9)).ToString();
                    screen.Text(px + 2, py + 2, mark, screen.Palette(face < 9 ? 12 : 14));
                    if (i == _picked) screen.Frame(px - 1, py - 1, TileW + 1, TileH + 1, screen.Palette(6));
                    if (i == _hintA || i == _hintB) screen.Frame(px - 1, py - 1, TileW + 1, TileH + 1, screen.Palette(9));
                }
            if (!over && _present[_cursor] == 1)
            {
                int cx = Ox + _xs[_cursor] * TileW - _zs[_cursor] * 2, cy = Oy + _ys[_cursor] * TileH - _zs[_cursor] * 2;
                screen.Frame(cx - 1, cy - 1, TileW + 1, TileH + 1, screen.Palette(3));
            }
            if (over) screen.TextCentred(56, _stuck ? "NO MOVES LEFT" : "CLEARED!", screen.Palette(_stuck ? 10 : 6));
        }
    }
}
