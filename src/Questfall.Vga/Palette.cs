namespace Questfall.Vga;

/// <summary>
/// A 256-colour palette in the style of VGA mode 13h: the 16 standard colours,
/// then ramps of 16 shades for the materials of the keep. Two short ranges are
/// rotated over time ("palette cycling", the old trick for animated fire and
/// water): the pixels never change, only the colours they point to.
/// </summary>
public static class Palette
{
    // The 16 standard colours.
    public const byte Black = 0, Blue = 1, Green = 2, Cyan = 3, Red = 4, Magenta = 5, Brown = 6, LightGray = 7;
    public const byte DarkGray = 8, LightBlue = 9, LightGreen = 10, LightCyan = 11, LightRed = 12, LightMagenta = 13, Yellow = 14, White = 15;

    // Ramps: 16 shades each, dark to light.
    public const byte Gray = 16, Stone = 32, Leaf = 48, Blood = 64, Sky = 80, Gold = 96, Skin = 112, Purple = 144, Teal = 160, Rust = 176, Moss = 192;

    // Cycled ranges (8 entries each).
    public const byte Fire = 128, Water = 136;

    private static readonly byte[] Base = Build();

    /// <summary>The palette as 768 bytes (r, g, b), with the cycled ranges turned for this time.</summary>
    public static byte[] At(double seconds)
    {
        var p = (byte[])Base.Clone();
        Rotate(p, Fire, (int)(seconds * 12));
        Rotate(p, Water, (int)(seconds * 6));
        return p;
    }

    public static (byte r, byte g, byte b) Color(byte index) => (Base[index * 3], Base[index * 3 + 1], Base[index * 3 + 2]);

    private static void Rotate(byte[] p, byte start, int steps)
    {
        const int n = 8;
        var copy = new byte[n * 3];
        Array.Copy(Base, start * 3, copy, 0, n * 3);
        for (int i = 0; i < n; i++)
        {
            int from = ((i + steps) % n) * 3;
            p[(start + i) * 3] = copy[from];
            p[(start + i) * 3 + 1] = copy[from + 1];
            p[(start + i) * 3 + 2] = copy[from + 2];
        }
    }

    private static byte[] Build()
    {
        var p = new byte[768];
        void Set(int i, int r, int g, int b)
        {
            p[i * 3] = (byte)r;
            p[i * 3 + 1] = (byte)g;
            p[i * 3 + 2] = (byte)b;
        }
        void Ramp(int start, int count, (int r, int g, int b) dark, (int r, int g, int b) light)
        {
            for (int i = 0; i < count; i++)
            {
                double t = count == 1 ? 0 : i / (double)(count - 1);
                Set(start + i, (int)(dark.r + (light.r - dark.r) * t), (int)(dark.g + (light.g - dark.g) * t), (int)(dark.b + (light.b - dark.b) * t));
            }
        }

        int[] ega =
        [
            0x000000, 0x0000AA, 0x00AA00, 0x00AAAA, 0xAA0000, 0xAA00AA, 0xAA5500, 0xAAAAAA,
            0x555555, 0x5555FF, 0x55FF55, 0x55FFFF, 0xFF5555, 0xFF55FF, 0xFFFF55, 0xFFFFFF,
        ];
        for (int i = 0; i < 16; i++) Set(i, ega[i] >> 16, (ega[i] >> 8) & 0xFF, ega[i] & 0xFF);

        Ramp(Gray, 16, (10, 10, 14), (236, 236, 240));
        Ramp(Stone, 16, (24, 20, 18), (196, 176, 150));
        Ramp(Leaf, 16, (8, 28, 10), (150, 230, 110));
        Ramp(Blood, 16, (36, 4, 6), (255, 120, 100));
        Ramp(Sky, 16, (8, 12, 40), (150, 200, 255));
        Ramp(Gold, 16, (60, 36, 4), (255, 240, 150));
        Ramp(Skin, 16, (70, 40, 26), (250, 210, 170));
        Ramp(Purple, 16, (24, 8, 36), (220, 160, 255));
        Ramp(Teal, 16, (4, 30, 34), (140, 240, 230));
        Ramp(Rust, 16, (40, 16, 8), (230, 140, 80));
        Ramp(Moss, 16, (20, 26, 12), (170, 190, 120));

        // Fire: dark red to white-yellow and back, rotated for flicker.
        (int, int, int)[] fire = [(120, 20, 0), (190, 50, 0), (240, 110, 10), (255, 170, 30), (255, 230, 120), (255, 170, 30), (240, 110, 10), (190, 50, 0)];
        for (int i = 0; i < 8; i++) Set(Fire + i, fire[i].Item1, fire[i].Item2, fire[i].Item3);
        // Water: deep blue shimmer.
        (int, int, int)[] water = [(20, 50, 110), (30, 70, 140), (50, 100, 170), (90, 150, 210), (150, 200, 240), (90, 150, 210), (50, 100, 170), (30, 70, 140)];
        for (int i = 0; i < 8; i++) Set(Water + i, water[i].Item1, water[i].Item2, water[i].Item3);
        return p;
    }
}
