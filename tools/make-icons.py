#!/usr/bin/env python3
"""Makes the website's app icons from app/icon.png (needs Pillow). Run it again when the icon changes:
    python3 tools/make-icons.py
  icon-192.png, icon-512.png     the icon as drawn (rounded square), for Android, Windows, Linux and macOS
  maskable-512.png               the sheep on a full square, for Android's shaped icons
  apple-touch-icon.png (180)     the same full square: iPhone and iPad round the corners themselves
"""
import os
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "site", "static", "img")
icon = Image.open(os.path.join(ROOT, "app", "icon.png")).convert("RGBA")
assert icon.size == (1024, 1024), icon.size

for size in (192, 512):
    icon.resize((size, size), Image.LANCZOS).save(os.path.join(OUT, f"icon-{size}.png"), optimize=True)

# The middle of the icon (inside its border) on a square of the icon's own background colour.
background = icon.getpixel((512, 80))
full = Image.new("RGBA", (1024, 1024), background)
middle = icon.crop((180, 180, 920, 920))
full.paste(middle, (142, 142), middle)
full = full.convert("RGB")
full.resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "maskable-512.png"), optimize=True)
full.resize((180, 180), Image.LANCZOS).save(os.path.join(OUT, "apple-touch-icon.png"), optimize=True)
print("Icons written to", OUT)
