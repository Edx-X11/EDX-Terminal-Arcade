// EDX Terminal Arcade for VRChat, by Maddie/Matta (E_DX). MIT licence: see LICENSE.md in the package.
// A 3 x 5 pixel font for the arcade's pixel screen: A to Z (lower case is drawn as upper case), 0 to 9 and common
// punctuation. Each glyph is 15 bits, five rows of three from the top, the left pixel in the highest bit.

namespace RBI.Arcade
{
    public static class PixelFont
    {
        public const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.,:!?-+/'<>=*#_()%";

        /// The glyph's 15 bits, or 0 (blank) for a space or a character the font doesn't have.
        public static int Glyph(char c)
        {
            if (c >= 'a' && c <= 'z') c = (char)(c - 32);
            int i = Chars.IndexOf(c);
            if (i < 0) return 0;
            int[] glyphs = { 11245,27566,14627,27502,31143,31140,14699,23533,29847,4714,23469,18727,24557,27501,11114,27556,11123,27565,14478,29842,23407,23402,23549,23213,23186,29351,31599,11415,25255,25230,23497,31118,14831,29330,31727,31694,2,20,1040,9346,25218,448,1488,4772,9216,5393,17492,3640,2728,24445,7,5265,17556,21157 };
            return glyphs[i];
        }

        /// Whether the glyph has a pixel at column x (0 to 2) and row y (0 to 4, from the top).
        public static bool At(int glyph, int x, int y)
        {
            return ((glyph >> (14 - (y * 3 + x))) & 1) == 1;
        }

        /// Width of text in pixels: 4 per character (3 and a gap), less the last gap.
        public static int Width(string text)
        {
            return text == null || text.Length == 0 ? 0 : text.Length * 4 - 1;
        }
    }
}
