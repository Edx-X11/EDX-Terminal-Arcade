# Running it locally

You need Python 3.10 or newer. Nothing else is installed.

```sh
git clone https://github.com/Edx-X11/EDX-Terminal-Arcade
cd edx-s-number-game
python3 main.py
```

At the `arcade$` prompt type `help`, `guess`, `hilo`, `code`, `fetch`, `scores`, `clear` or `exit`. To go straight into a game, name it: `python3 main.py code`.

## Installing the command

```sh
pip install git+https://github.com/Edx-X11/EDX-Terminal-Arcade
edx-arcade
```

## Options

- `--plain`: no colours (also used when output isn't a terminal).
- `--version`: prints the version.

## Scores

Your bests are saved in `.edx-arcade.json` in your home folder. Delete it to start again.

## fetch

`fetch` reads your system's name from `/etc/os-release` where there is one (Linux), and otherwise uses Python's own platform details.
