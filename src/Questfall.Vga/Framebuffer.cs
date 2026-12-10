namespace Questfall.Vga;

/// <summary>
/// The screen: 320 x 200 pixels, one byte each, an index into the palette.
/// Exactly the memory layout of VGA mode 13h at address A000:0000.
/// </summary>
public sealed class Framebuffer
{
    public const int Width = 320;
    public const int Height = 200;

    public byte[] Pixels { get; } = new byte[Width * Height];

    public void Clear(byte color) => Array.Fill(Pixels, color);

    public void Set(int x, int y, byte color)
    {
        if ((uint)x < Width && (uint)y < Height) Pixels[y * Width + x] = color;
    }

    public byte Get(int x, int y) => (uint)x < Width && (uint)y < Height ? Pixels[y * Width + x] : (byte)0;

    public void Fill(int x, int y, int w, int h, byte color)
    {
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y);
        int x1 = Math.Min(Width, x + w), y1 = Math.Min(Height, y + h);
        for (int yy = y0; yy < y1; yy++) Pixels.AsSpan(yy * Width + x0, Math.Max(0, x1 - x0)).Fill(color);
    }

    public void HLine(int x, int y, int w, byte color) => Fill(x, y, w, 1, color);

    public void VLine(int x, int y, int h, byte color) => Fill(x, y, 1, h, color);

    public void Rect(int x, int y, int w, int h, byte color)
    {
        HLine(x, y, w, color);
        HLine(x, y + h - 1, w, color);
        VLine(x, y, h, color);
        VLine(x + w - 1, y, h, color);
    }

    /// <summary>Two colours in a checkerboard, for fog and shading on a 256-colour screen.</summary>
    public void Dither(int x, int y, int w, int h, byte a, byte b)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Set(xx, yy, ((xx + yy) & 1) == 0 ? a : b);
    }

    /// <summary>Darken a region by mapping each pixel through a table (for overlays).</summary>
    public void Shade(int x, int y, int w, int h, byte[] map)
    {
        for (int yy = Math.Max(0, y); yy < Math.Min(Height, y + h); yy++)
            for (int xx = Math.Max(0, x); xx < Math.Min(Width, x + w); xx++)
                Pixels[yy * Width + xx] = map[Pixels[yy * Width + xx]];
    }

    /// <summary>Draw text in the 8x8 font; returns the width drawn.</summary>
    public int Text(int x, int y, string text, byte color, int scale = 1, byte? shadow = null)
    {
        if (shadow is { } s) Text(x + scale, y + scale, text, s, scale);
        int cx = x;
        foreach (char c in text)
        {
            var glyph = Font.Glyph(c);
            for (int row = 0; row < 8; row++)
            {
                byte bits = glyph[row];
                for (int col = 0; col < 8; col++)
                {
                    if ((bits & (1 << col)) == 0) continue;
                    if (scale == 1) Set(cx + col, y + row, color);
                    else Fill(cx + col * scale, y + row * scale, scale, scale, color);
                }
            }
            cx += 8 * scale;
        }
        return cx - x;
    }

    public static int TextWidth(string text, int scale = 1) => text.Length * 8 * scale;

    public void TextCentered(int cx, int y, string text, byte color, int scale = 1, byte? shadow = null) =>
        Text(cx - TextWidth(text, scale) / 2, y, text, color, scale, shadow);

    /// <summary>Split text into lines of at most `width` characters, on spaces.</summary>
    public static List<string> Wrap(string text, int width)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' '))
        {
            if (line.Length == 0) line = word;
            else if (line.Length + 1 + word.Length <= width) line += " " + word;
            else
            {
                lines.Add(line);
                line = word;
            }
            while (line.Length > width)
            {
                lines.Add(line[..width]);
                line = line[width..];
            }
        }
        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
