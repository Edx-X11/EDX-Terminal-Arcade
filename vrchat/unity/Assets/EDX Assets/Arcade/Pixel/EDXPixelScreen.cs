// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
//
// A small pixel screen for UdonSharp games: a texture you draw into with Clear, Pixel, Rect, Text and Sprite, then
// _Present() to show it. Shown on a RawImage (or any material's main texture), with point filtering so the pixels
// stay crisp. 64 x 64 by default. Cartridges draw through cart.screen.
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace RBI.Arcade
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class EDXPixelScreen : UdonSharpBehaviour
    {
        public int width = 64;
        public int height = 64;
        [Tooltip("Where the screen shows: a RawImage on a canvas...")]
        public RawImage target;
        [Tooltip("...or a renderer's material (its main texture).")]
        public Renderer targetRenderer;

        [System.NonSerialized] public Texture2D texture;
        private Color32[] _pixels;

        // E_DX Rose, for games to share (index with Palette(i))
        private Color32[] _palette;

        private void Start()
        {
            _Init();
        }

        /// Makes the texture if it isn't made yet. Safe to call more than once.
        public void _Init()
        {
            if (texture != null) return;
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            _pixels = new Color32[width * height];
            _palette = new Color32[] {
                new Color32(0x16, 0x0C, 0x12, 255), new Color32(0x24, 0x13, 0x1B, 255), new Color32(0x4A, 0x27, 0x35, 255),
                new Color32(0xE7, 0xA3, 0xAD, 255), new Color32(0xF3, 0xC1, 0xC9, 255), new Color32(0xF1, 0xDF, 0xE3, 255),
                new Color32(0x8F, 0xD6, 0xA5, 255), new Color32(0x78, 0xC2, 0xC0, 255), new Color32(0xB9, 0xA0, 0xF0, 255),
                new Color32(0xF0, 0xA3, 0x59, 255), new Color32(0xEC, 0x7A, 0x98, 255), new Color32(0x9E, 0x8C, 0x99, 255),
                new Color32(0xC4, 0x6B, 0x78, 255), new Color32(0xFA, 0xCC, 0x15, 255), new Color32(0x3B, 0x82, 0xF6, 255),
                new Color32(0xFF, 0xFF, 0xFF, 255)
            };
            if (target != null) target.texture = texture;
            if (targetRenderer != null) targetRenderer.material.mainTexture = texture;
            Clear(_palette[0]);
            _Present();
        }

        /// The E_DX palette: 0 night, 1 panel, 2 line, 3 rose, 4 blush, 5 ink, 6 green, 7 teal, 8 lilac, 9 gold,
        /// 10 red, 11 dim, 12 deep rose, 13 yellow, 14 blue, 15 white.
        public Color32 Palette(int i)
        {
            return _palette[((i % 16) + 16) % 16];
        }

        public void Clear(Color32 c)
        {
            for (int i = 0; i < _pixels.Length; i++) _pixels[i] = c;
        }

        /// A pixel at (x, y), with (0, 0) the top-left corner. Off-screen pixels are ignored.
        public void Pixel(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            _pixels[(height - 1 - y) * width + x] = c;   // textures count rows from the bottom
        }

        public void Rect(int x, int y, int w, int h, Color32 c)
        {
            for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) Pixel(x + i, y + j, c);
        }

        public void Frame(int x, int y, int w, int h, Color32 c)
        {
            for (int i = 0; i < w; i++) { Pixel(x + i, y, c); Pixel(x + i, y + h - 1, c); }
            for (int j = 0; j < h; j++) { Pixel(x, y + j, c); Pixel(x + w - 1, y + j, c); }
        }

        /// Text in the 3 x 5 pixel font, top-left at (x, y). Returns where the next character would go.
        public int Text(int x, int y, string text, Color32 c)
        {
            if (text == null) return x;
            for (int k = 0; k < text.Length; k++)
            {
                int glyph = PixelFont.Glyph(text[k]);
                for (int gy = 0; gy < 5; gy++)
                    for (int gx = 0; gx < 3; gx++)
                        if (PixelFont.At(glyph, gx, gy)) Pixel(x + gx, y + gy, c);
                x += 4;
            }
            return x;
        }

        /// Text centred across the screen.
        public void TextCentred(int y, string text, Color32 c)
        {
            Text((width - PixelFont.Width(text)) / 2, y, text, c);
        }

        /// A sprite from a string: rows separated by '/', one character per pixel. '.' or ' ' is see-through;
        /// '0' to '9' and 'a' to 'f' pick palette colours 0 to 15. Example: ".33./3553/.33."
        public void Sprite(int x, int y, string pattern)
        {
            if (pattern == null) return;
            int px = x, py = y;
            for (int k = 0; k < pattern.Length; k++)
            {
                char ch = pattern[k];
                if (ch == '/') { py++; px = x; continue; }
                int idx = ch >= '0' && ch <= '9' ? ch - '0' : (ch >= 'a' && ch <= 'f' ? ch - 'a' + 10 : -1);
                if (idx >= 0) Pixel(px, py, _palette[idx]);
                px++;
            }
        }

        /// Shows what's been drawn.
        public void _Present()
        {
            if (texture == null) return;
            texture.SetPixels32(_pixels);
            texture.Apply(false);
        }
    }
}
