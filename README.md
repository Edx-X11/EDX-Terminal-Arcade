<p align="center"><img src="docs/arcade-icon.png" alt="EDX Terminal Arcade icon" width="96"></p>

<h1 align="center">EDX Terminal Arcade</h1>

<p align="center">Small number games you play by typing, in a terminal. It started as <b>EDX's Terminal Number Game</b>, and that game is still here, word for word, as one cabinet in the arcade.<br>
Play it <a href="https://arcade.etworks.xyz/">in your browser</a>, or run it in a real terminal with Python. No dependencies. Themed with <a href="https://github.com/Edx-X11/E_DX-Rose">E_DX Rose</a>.</p>

<p align="center">
<a href="https://github.com/Edx-X11/EDX-Terminal-Arcade/actions/workflows/ci.yml"><img alt="Build" src="https://img.shields.io/github/actions/workflow/status/Edx-X11/EDX-Terminal-Arcade/ci.yml?branch=main&style=for-the-badge&labelColor=160c12&color=8fd6a5&label=build"></a>
<a href="https://arcade.etworks.xyz/"><img alt="Website" src="https://img.shields.io/badge/play-arcade.etworks.xyz-e7a3ad?style=for-the-badge&labelColor=160c12"></a>
<a href="https://github.com/Edx-X11/EDX-Terminal-Arcade/wiki"><img alt="Wiki" src="https://img.shields.io/badge/wiki-read%20me-f3c1c9?style=for-the-badge&labelColor=160c12"></a>
<a href="LICENSE"><img alt="MIT licence" src="https://img.shields.io/badge/licence-MIT-b9a0f0?style=for-the-badge&labelColor=160c12"></a>
</p>

![EDX Terminal Arcade in the browser: the fetch card and a game of codebreaker](docs/screenshot.png)

## Download

**Install it from the website**: open [arcade.etworks.xyz](https://arcade.etworks.xyz/) and use your browser's Install option (on iPhone and iPad: Share, then Add to Home Screen). It gets its own icon and window and opens offline.

**[Or get the latest release](https://github.com/Edx-X11/EDX-Terminal-Arcade/releases/latest)**: apps for Windows, macOS, Linux (AppImage, .deb, .rpm, Flatpak, Snap; x86-64 and ARM), FreeBSD and Android, plus terminal editions that run as far back as Windows 7 and a one-file `.pyz` for anything with Python 3.8. See the wiki's [Apps](https://github.com/Edx-X11/EDX-Terminal-Arcade/wiki/Apps) page for which to pick.

## The games

| Command | What it is |
| --- | --- |
| `guess` | The original: a number from 1 to 6, three attempts, too high or too low. |
| `hilo` | A die is rolled. Call the next roll higher or lower; a tie is safe, one wrong call ends the run. Build a streak. |
| `code` | Codebreaker (Bulls and Cows). Crack four different digits in ten tries. ● is right and in place, ○ is right but elsewhere. |
| `fetch` | A card about your computer with the E_DX moon and the Rose palette, in the style of [Gromfetch](https://gromfetch.etworks.xyz/). |
| `scores` | Your bests: classic wins, longest higher-or-lower streak, fewest tries to crack a code. |

The browser version also has `seed` (today's Minecraft seed from [RBI Seedgen](https://seeds.etworks.xyz/)), `progress` (the year so far, as in [EDX Days](https://days.etworks.xyz/)), `baa` (a link to today's [Daily Baa](https://guess.etworks.xyz/)), `theme` and `clear`. Use ↑ and ↓ for history, Tab to complete a command and Ctrl+C to leave a game.

## In a real terminal

You need Python 3.8 or newer.

```sh
git clone https://github.com/Edx-X11/EDX-Terminal-Arcade
cd EDX-Terminal-Arcade
python3 main.py           # the arcade
python3 main.py guess     # straight into the original game
python3 main.py fetch
```

Or install it as a command:

```sh
pip install git+https://github.com/Edx-X11/EDX-Terminal-Arcade
edx-arcade
```

`--plain` turns colours off, and `--version` prints the version. Scores are kept in `~/.edx-arcade.json`.

## One set of rules

The rules live in `edx_arcade/rules.py`, and the website has its own copy in `site/static/arcade.js`. Both are tested against the same files in `spec/`: every codebreaker score in `code-vectors.tsv` and every higher-or-lower call in `hilo-vectors.tsv`.

```sh
python3 -m unittest discover -s tests   # the Python package
node --test test/*.test.js              # the website's rules
```

## Layout

| Path | What's there |
| --- | --- |
| `edx_arcade/` | The Python package: rules, the fetch card and the arcade itself. |
| `main.py` | Runs the arcade from a clone, as before. |
| `site/` | The website, arcade.etworks.xyz. |
| `spec/` | The shared test files. |
| `tests/`, `test/` | Python tests and the website's tests. |
| `wiki/` | The wiki's pages, published to the GitHub wiki on every change. |

## In VRChat

**EDX Terminal Arcade for VRChat** (VCC listing `https://arcade.etworks.xyz/vpm.json`, built from [`vrchat/`](vrchat)): a **Game Cabinet** with Tetris, Pong, Minesweeper and Mahjong solitaire on a pixel screen, synced top-5 tables and saved bests, plus **EDX Cartridge Maker** for making your own games; and the terminal **Arcade Cabinet** for guess, higher or lower and codebreaker. The rules are checked by about 10,000 tests on every push. Every push checks the rules against the same `spec/` files. See [the wiki](https://github.com/Edx-X11/EDX-Terminal-Arcade/wiki/VRChat).

## More by E_DX

[Daily Baa](https://guess.etworks.xyz/), [RBI Seedgen](https://seeds.etworks.xyz/), [EDX Days](https://days.etworks.xyz/), [Gromfetch](https://gromfetch.etworks.xyz/), and everything else on [etworks.xyz](https://etworks.xyz/). Made by [Maddie/Matta (E_DX)](https://maddie.etworks.xyz/).

MIT licensed: see [LICENSE](LICENSE).

## Releases

Releases happen on their own when a new version reaches `main`. Bumping the version in `pyproject.toml` (with its `CHANGELOG.md` entry) publishes the wheel and source package. Bumping a VRChat package's version publishes its VCC zip and .unitypackage. Both appear on the [Releases page](https://github.com/Edx-X11/EDX-Terminal-Arcade/releases).

