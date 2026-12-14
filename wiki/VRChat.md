# The arcade in VRChat

Two kinds of arcade machine for VRChat worlds: the **Game Cabinet** (a pixel screen and game cartridges) and the terminal **Arcade Cabinet**. Built on [E_DX Udon Core](https://github.com/Edx-X11/seedgen/wiki/Udon-Core).

In the VRChat Creator Companion: **Settings → Packages → Add Repository** with `https://arcade.etworks.xyz/vpm.json`, then add **EDX Terminal Arcade for VRChat** (VCC adds Udon Core with it). Or download [EDX-Arcade-Cabinet.unitypackage](https://arcade.etworks.xyz/vrchat/EDX-Arcade-Cabinet.unitypackage) and import E_DX Udon Core too. Needs VRChat Worlds SDK 3.10.4 or newer. Then use the **EDX Assets → Arcade** menu.

## Game Cabinet

**EDX Assets → Arcade → Create Game Cabinet** places a cabinet with a 64 × 64 pixel screen, a D-pad, **A**, **B** and **MENU**, loaded with four games:

| Game | Controls | Score |
| --- | --- | --- |
| **Tetris** | ← → move, ↑ or A turn, ↓ down one row, B drop | points (lines, soft and hard drops), levels every 10 lines |
| **Pong** | ↑ ↓ move (taps glide), A serves | first to 7 against the computer: your points × 100 plus your longest rally |
| **Minesweeper** | arrows move, A opens, B flags | your time in seconds (lower is better); your first square is never a mine |
| **Mahjong** | arrows move between tiles, A picks and matches, B hint (+10 s) | your time (lower is better); every deal can be won |

Each player plays on their own screen, so action games never lag. The cabinet keeps a **top 5 for each game** that everyone in the instance sees (late joiners too), and each player's own best is saved between visits with VRChat's persistence. In the menu, **B** shows a game's table.

**Ready-made prefabs** (EDX Assets → Arcade → Ready-made): one-game cabinets for each game, a wide **Wall Screen**, and **Make All Prefabs**, which saves them all in `Assets/EDX Assets/Arcade/Prefabs`.

### Make your own game: EDX Cartridge Maker

**EDX Assets → Arcade → Cartridge Maker** opens a window. Name your game, then draw up to four 8 × 8 sprites in the E_DX palette (left-click paints, right-click rubs out, Flip mirrors). Press **Make the cartridge** to get `Assets/EDX Assets/My Cartridges/<Name>.cs`: a small working game (move your sprite, catch stars, dodge the enemy) with your sprites in it, ready to change. If a Game Cabinet is selected, the new game is added to it once Unity has compiled it.

A cartridge is an UdonSharp script that extends `EDXCartridge`:

```csharp
using RBI.Arcade;

public class MyGame : EDXCartridge
{
    public override void _Begin() { score = 0; }               // a new game
    public override void _Tick()                                 // 30 times a second
    {
        screen.Clear(screen.Palette(0));
        screen.Text(2, 2, "SCORE " + score, screen.Palette(3));
    }
    public override void _Press(int button) { if (button == ButtonA) score++; }
}
```

Call `_GameOver()` when the game ends. Set `scoreCounts = false` first if the player lost and the score shouldn't be a record. The screen has `Clear`, `Pixel`, `Rect`, `Frame`, `Text`, `TextCentred` and `Sprite` (patterns of palette digits, rows split by `/`), and 16 E_DX colours from `Palette(0)` to `Palette(15)`.

## The terminal Arcade Cabinet

**EDX Assets → Arcade → Create Arcade Cabinet** places a scanline terminal with a keypad. Stand it on a cabinet model or on its own.

### Its games

The same rules as the terminal and [arcade.etworks.xyz](https://arcade.etworks.xyz/):

- **GUESS**: the original game. Press 1 to 6; three attempts.
- **HI-LO**: call the next die roll **HIGHER** or **LOWER**. A tie is safe, and one wrong call ends the run.
- **CODE**: type four different digits and press **ENTER**; **<** deletes. ● means right digit, right place; ○ means right digit, wrong place. Ten tries.

The room plays one shared game: anyone can press the keys, and everyone sees the same screen, late joiners included.

### Bests

Classic wins, the longest higher-or-lower streak and the fewest codebreaker tries are saved for the player who made them, between visits, with VRChat's persistence. They use the same names as the terminal app's scores.

## For your own scripts

Everything is in the `RBI.Arcade` namespace (`using RBI.Arcade;`). The terminal cabinet's listeners get `_OnGameStart`, `_OnWin` and `_OnGameOver` on every player; the Game Cabinet's get `_OnGameStart`, `_OnGameOver` and `_OnHighScore`. `cabinet.mode` and `cabinet.streak` are there to read, and `ArcadeRules` has the rules.

## Tested

On every push the rules are compiled with .NET and checked: `ArcadeRules` against `spec/code-vectors.tsv` and `spec/hilo-vectors.tsv` (the files the Python arcade and the website pass), Tetris boards and Minesweeper reveals against separate Python code, every Tetris piece's turns against geometry, and every test Mahjong deal against a solver that wins it. That's about 10,000 checks.
