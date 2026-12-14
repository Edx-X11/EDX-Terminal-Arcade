"""A gromfetch-style card about this computer, in E_DX Rose."""
import getpass
import os
import platform
import shutil
import socket
import sys
from datetime import datetime

MOON = [
    "      .-''''-.     ",
    "    .'  .--.  '.   ",
    "   /   (    )   \\  ",
    "  ;     '--'     ; ",
    "  ;   E_DX  ARC  ; ",
    "   \\            /  ",
    "    '.        .'   ",
    "      '-....-'     ",
]


def facts():
    size = shutil.get_terminal_size((80, 24))
    try:
        user = getpass.getuser()
    except Exception:
        user = "guest"
    system = platform.system() or "Unknown"
    if system == "Linux":
        name = "Linux"
        try:
            with open("/etc/os-release", encoding="utf-8") as f:
                info = dict(line.rstrip("\n").split("=", 1) for line in f if "=" in line)
            name = info.get("PRETTY_NAME", "Linux").strip('"')
        except OSError:
            pass
        os_line = name
    elif system == "Darwin":
        os_line = f"macOS {platform.mac_ver()[0]}".strip()
    else:
        os_line = f"{system} {platform.release()}".strip()
    return [
        ("OS", os_line),
        ("Kernel", platform.release() or "?"),
        ("Arch", platform.machine() or "?"),
        ("Python", platform.python_version()),
        ("Shell", os.path.basename(os.environ.get("SHELL", os.environ.get("COMSPEC", "?")))),
        ("Terminal", f"{size.columns}x{size.lines}"),
        ("Time", datetime.now().strftime("%H:%M, %a %d %b")),
    ], f"{user}@{socket.gethostname().split('.')[0] or 'arcade'}"


def card(colour=True):
    rose, dim, bold, reset = ("\033[38;2;231;163;173m", "\033[38;2;158;140;153m", "\033[1m", "\033[0m") if colour else ("",) * 4
    rows, who = facts()
    right = [f"{rose}{bold}{who}{reset}", dim + "-" * len(who) + reset] + [f"{rose}{k}{reset}: {v}" for k, v in rows]
    right.append("")
    right.append("".join(f"\033[48;2;{c}m   " for c in ("15;8;12", "36;19;27", "196;107;120", "231;163;173", "243;193;201", "143;214;165")) + reset if colour else "")
    lines = []
    for i in range(max(len(MOON), len(right))):
        left = MOON[i] if i < len(MOON) else " " * len(MOON[0])
        lines.append(f"{rose}{left}{reset}  {right[i] if i < len(right) else ''}")
    return "\n".join(lines)


if __name__ == "__main__":
    print(card(sys.stdout.isatty()))
