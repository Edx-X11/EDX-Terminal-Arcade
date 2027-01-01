#!/usr/bin/env python3
"""Packs the terminal game into one file that runs wherever Python 3.8 or newer does:
    python3 app/make-pyz.py EDX-Terminal-Arcade.pyz      then      python3 EDX-Terminal-Arcade.pyz   (or ./EDX-Terminal-Arcade.pyz on Unix)
"""
import os, shutil, sys, tempfile, zipapp

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = sys.argv[1] if len(sys.argv) > 1 else "EDX-Terminal-Arcade.pyz"
with tempfile.TemporaryDirectory() as stage:
    shutil.copytree(os.path.join(ROOT, "edx_arcade"), os.path.join(stage, "edx_arcade"), ignore=shutil.ignore_patterns("__pycache__"))
    with open(os.path.join(stage, "__main__.py"), "w", encoding="utf-8") as f:
        f.write("import sys\nfrom edx_arcade.cli import main\nsys.exit(main())\n")
    zipapp.create_archive(stage, out, interpreter="/usr/bin/env python3", compressed=True)
print("Wrote", out, os.path.getsize(out), "bytes")
