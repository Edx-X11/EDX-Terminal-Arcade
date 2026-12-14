// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//
// The base for an arcade game ("cartridge"). Make your own with EDX Assets > Arcade > Cartridge Maker, or by hand:
//
//   public class MyGame : EDXCartridge
//   {
//       public override void _Begin() { score = 0; }                 // a new game
//       public override void _Tick()                                   // 30 times a second while playing
//       {
//           screen.Clear(screen.Palette(0));
//           screen.Text(2, 2, "SCORE " + score, screen.Palette(3));
//       }
//       public override void _Press(int button) { if (button == ButtonA) score++; }
//   }
//
// Put it on a GameObject (any child of the cabinet), add it to the cabinet's Cartridges list, and it appears in the
// menu. Each player plays on their own screen; call _GameOver() when the game ends and the cabinet records the score.
using UdonSharp;
using UnityEngine;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public abstract class EDXCartridge : UdonSharpBehaviour
    {
        public const int ButtonUp = 0, ButtonDown = 1, ButtonLeft = 2, ButtonRight = 3, ButtonA = 4, ButtonB = 5;

        [Tooltip("The name in the menu and on the high-score table.")]
        public string title = "My Game";
        [Tooltip("A short id for saved bests, letters and dashes only, e.g. 'tetris'. Keep it the same once released.")]
        public string id = "my-game";
        [Tooltip("Higher is better (most games). Untick for games where a lower score wins, like a fastest time.")]
        public bool higherIsBetter = true;

        [System.NonSerialized] public EDXPixelScreen screen;
        [System.NonSerialized] public EDXGameCabinet cabinet;
        [System.NonSerialized] public int score;
        [System.NonSerialized] public bool over;
        [System.NonSerialized] public bool scoreCounts = true;   // false: the game was lost, so the score isn't a record

        /// A new game: reset everything.
        public virtual void _Begin() { }

        /// One frame, 30 times a second: move things, then draw and the cabinet shows it.
        public virtual void _Tick() { }

        /// A button went down (ButtonUp ... ButtonB).
        public virtual void _Press(int button) { }

        /// A button came up (for things that move while a button is held).
        public virtual void _Release(int button) { }

        /// Call when the game ends: the cabinet shows the score, saves a best and offers it to the high-score table.
        public void _GameOver()
        {
            if (over) return;
            over = true;
            if (cabinet != null) cabinet._CartridgeOver(this);
        }

        /// A random whole number from min to max - 1 (UnityEngine.Random): games are played locally, so it's fine.
        public int Roll(int min, int max)
        {
            return Random.Range(min, max);
        }
    }
}
