# The arcade in VRChat

An **Arcade Cabinet** for VRChat worlds, with a scanline terminal screen and a keypad. Built on [E_DX Udon Core](https://github.com/Edx-X11/seedgen/wiki/Udon-Core).

In the VRChat Creator Companion: **Settings → Packages → Add Repository** with `https://arcade.etworks.xyz/vpm.json`, then add **EDX Terminal Arcade for VRChat** (VCC adds Udon Core with it). Or download [EDX-Arcade-Cabinet.unitypackage](https://arcade.etworks.xyz/vrchat/EDX-Arcade-Cabinet.unitypackage) and import E_DX Udon Core too. Needs VRChat Worlds SDK 3.10.4 or newer. Then use **EDX Assets → Arcade → Create Arcade Cabinet**, and stand it on a cabinet model or on its own.

## The games

The same rules as the terminal and [arcade.etworks.xyz](https://arcade.etworks.xyz/):

- **GUESS**: the original game. Press 1 to 6; three attempts.
- **HI-LO**: call the next die roll **HIGHER** or **LOWER**. A tie is safe, and one wrong call ends the run.
- **CODE**: type four different digits and press **ENTER**; **<** deletes. ● means right digit, right place; ○ means right digit, wrong place. Ten tries.

The room plays one shared game: anyone can press the keys, and everyone sees the same screen, late joiners included.

## Bests

Classic wins, the longest higher-or-lower streak and the fewest codebreaker tries are saved for the player who made them, between visits, with VRChat's persistence. They use the same names as the terminal app's scores.

## For your own scripts

Everything is in the `RBI.Arcade` namespace (`using RBI.Arcade;`). Listeners get `_OnGameStart`, `_OnWin` and `_OnGameOver` on every player. `cabinet.mode` and `cabinet.streak` are there to read, and `ArcadeRules` has the rules.

## Tested

On every push, `ArcadeRules` is compiled with .NET and checked against `spec/code-vectors.tsv` and `spec/hilo-vectors.tsv`, the files the Python arcade and the website pass.
