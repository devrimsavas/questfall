namespace Questfall.Vga;

/// <summary>
/// Pixel art, one character per pixel. Letters are roles, not colours: each
/// drawing is given a colour map, so the same shape can be a goblin, an orc or
/// a skeleton (the "palette swap" of old games). '.' is transparent.
///
/// Roles: k outline, a main, b shade, c light, e eye, w white or bone,
/// m metal, n dark metal, r red, y gold, s skin, t skin shade, h hair,
/// o wood, g green, f fire, l water, p purple.
/// </summary>
public sealed class Sprite
{
    public Sprite(string[] rows)
    {
        Rows = rows;
        Width = rows[0].Length;
        Height = rows.Length;
    }

    public string[] Rows { get; }
    public int Width { get; }
    public int Height { get; }

    /// <summary>Draw with a colour map; `flash` paints every pixel one colour (for hits).</summary>
    public void Draw(Framebuffer fb, int x, int y, IReadOnlyDictionary<char, byte> colors, int scale = 1, bool flipX = false, byte? flash = null)
    {
        for (int row = 0; row < Height; row++)
        {
            string line = Rows[row];
            for (int col = 0; col < Width; col++)
            {
                char ch = line[flipX ? Width - 1 - col : col];
                if (ch == '.') continue;
                byte c = flash ?? (colors.TryGetValue(ch, out var v) ? v : Palette.Magenta);
                if (scale == 1) fb.Set(x + col, y + row, c);
                else fb.Fill(x + col * scale, y + row * scale, scale, scale, c);
            }
        }
    }
}

public static class Sprites
{
    public static readonly Sprite Hero = new(
    [
        "................",
        "......kkkk......",
        ".....kmmmmk.....",
        "....kmcmmmmk....",
        "....knmmmmnk....",
        "....kssssssk....",
        "....kskssksk..k.",
        ".....kssssk..kwk",
        "...kkaaaaaakkkwk",
        "..kyyakaakabkkwk",
        "..kyrykaaabk.kwk",
        "..kyyykaaabkkyyk",
        "...kyykbbbbk.ko.",
        "....kkakkakk.k..",
        "....knk..knk....",
        "....kkk..kkk....",
    ]);

    public static readonly Sprite Princess = new(
    [
        "................",
        ".....k.k.k......",
        ".....kykyk......",
        ".....kyyyk......",
        "....khhhhhk.....",
        "...khsssshhk....",
        "...khskskhhk....",
        "...khssssshk....",
        "....kkpppkhk....",
        "...kppcppppk....",
        "...kspppppsk....",
        "....kpppppk.....",
        "...kpppcpppk....",
        "..kppppppppk....",
        "..kppppppppk....",
        "..kkkkkkkkkk....",
    ]);

    public static readonly Sprite Humanoid = new(
    [
        "................",
        ".....kkkkk......",
        "....kaaaaak.....",
        "....kaekeak.....",
        "....kaaaaak.....",
        ".....kawak......",
        "...kkkbbbkk..k..",
        "..kabkbbbkbak.mk",
        "..kakbbbbbkakmk.",
        "..kakbbbbbkakk..",
        "..kak.bbb.kak...",
        "...k.kbkbk.k....",
        ".....kbkbk......",
        ".....kb.bk......",
        "....kak.kak.....",
        "....kkk.kkk.....",
    ]);

    public static readonly Sprite Goblin = new(
    [
        "................",
        "................",
        "................",
        ".kk..kkkkk..kk..",
        ".kakkaaaaakkak..",
        "..kaaaaaaaaak...",
        "...kaekaaekak...",
        "....kaaaaaak....",
        "....kawwwwak....",
        ".....kkkkkk..m..",
        "....kbbbbbbk.m..",
        "...kakbbbbkakm..",
        "...kk.kbbk.kok..",
        ".....kbkkbk.....",
        "....kak..kak....",
        "....kkk..kkk....",
    ]);

    public static readonly Sprite Rat = new(
    [
        "................",
        "................",
        "................",
        "................",
        "................",
        "................",
        "..........kk....",
        ".........kcak...",
        "....kkkkkaaaak..",
        "...kaaaaaaaaekk.",
        "..kaaaaaaaaaaark",
        ".kbaaaaaaaabbkk.",
        "k.kbbbbbbbbbk...",
        "k..kk.kk.kk.....",
        ".kk.............",
        "................",
    ]);

    public static readonly Sprite Wolf = new(
    [
        "................",
        "................",
        "...........k.k..",
        "..........kakak.",
        ".........kaaaak.",
        "..k......kaeaaak",
        ".kak.....kaaawwk",
        ".kakkkkkkkaaakk.",
        "..kaaaaaaaaaak..",
        "..kaaaaaaaaaak..",
        "..kbaaaaaaaabk..",
        "...kbbkbbbkbbk..",
        "...kbk.kbk.kbk..",
        "...kbk.kbk.kbk..",
        "...kkk.kkk.kkk..",
        "................",
    ]);

    public static readonly Sprite Ghost = new(
    [
        "................",
        ".....kkkkkk.....",
        "....kcccccck....",
        "...kccaaaacck...",
        "...kcakkkkack...",
        "...kcaeakeack...",
        "...kcakkkkack...",
        "...kcaaaaaack...",
        "..kccaaaaaacck..",
        ".kcaaaaaaaaaack.",
        "kcaa.aaaaaa.aack",
        "kaa..aaaaaa..aak",
        ".ka..aa..aa..ak.",
        "..k..a....a..k..",
        ".....k....k.....",
        "................",
    ]);

    public static readonly Sprite Brute = new(
    [
        "................",
        "....kkkkkkk.....",
        "...kaaaaaaak....",
        "...kaekaaeak....",
        "...kaaaaaaak....",
        "...kawkkkwak....",
        "..kkaaaaaaakk...",
        ".kaabbbbbbbaak..",
        "kaakbbbbbbbkaak.",
        "kaakbbbbbbbkaako",
        "kaakbbbbbbbkaoko",
        ".kk.kbbbbbk.kook",
        "....kbbkbbk..kk.",
        "...kbbk.kbbk....",
        "..kaaak.kaaak...",
        "..kkkkk.kkkkk...",
    ]);

    public static readonly Sprite Minotaur = new(
    [
        "................",
        ".kc.........ck..",
        ".kck.kkkkk.kck..",
        "..kckaaaaakck...",
        "...kaaaaaaak....",
        "...kaekaeak.....",
        "...kaaaaaak.....",
        "...kkwkwkkk..mk.",
        "..kaabbbbbaak.mk",
        ".kaakbbbbbkaakmk",
        ".kaakbbbbbkaakk.",
        "..kk.kbbbk.kk...",
        "....kbbkbbk.....",
        "...kbbk.kbbk....",
        "..kaak...kaak...",
        "..kkkk...kkkk...",
    ]);

    public static readonly Sprite Dragon = new(
    [
        "..........kk....",
        "....k....kcak...",
        "...kak..kaaaek..",
        "..kaaak.kaaaakk.",
        ".kaacaak.kaawwk.",
        "kaacccaakkaaak..",
        "kacccccaaaaak...",
        "kaccccaaaaaak...",
        ".kccaaaabbbaak..",
        "..kaaaabbbbbak..",
        "...kaaabbbbak..k",
        "....kaaaabak.kak",
        "....kakkkaakkak.",
        "...kak..kaaaaak.",
        "...kkk...kkkkk..",
        "................",
    ]);

    public static readonly Sprite Chest = new(
    [
        "............",
        "............",
        "..kkkkkkkk..",
        ".koooooooook",
        ".kooooooooo.",
        "kkkkkyykkkkk",
        "koooykyooook",
        "koooyyoooook",
        "kooooooooook",
        "kkkkkkkkkkkk",
        "............",
        "............",
    ]);

    public static readonly Sprite Bread = new(
    [
        "............",
        "............",
        "............",
        "....kkkk....",
        "..kkccccck..",
        ".kcbcbcbcbk.",
        ".kbcbcbcbbk.",
        ".kbbbbbbbbk.",
        "..kkkkkkkk..",
        "............",
        "............",
        "............",
    ]);

    public static readonly Sprite Potion = new(
    [
        "............",
        ".....kk.....",
        ".....oo.....",
        "....kmmk....",
        "....kmmk....",
        "...krrrrk...",
        "..krcrrrrk..",
        "..krrrrrrk..",
        "..krrrrrrk..",
        "...krrrrk...",
        "....kkkk....",
        "............",
    ]);

    public static readonly Sprite Scroll = new(
    [
        "............",
        "............",
        "..kkkkkkkk..",
        ".kwcwwwwwwk.",
        ".kkwkkkkwk..",
        "..kwwwwwwk..",
        "..kwkkkkwk..",
        "..kwwwwwwk..",
        "..kwkkkwwkk.",
        ".kwwwwwwcwk.",
        "..kkkkkkkk..",
        "............",
    ]);

    public static readonly Sprite Shrine = new(
    [
        ".....ff.....",
        "....fyyf....",
        ".....yy.....",
        "..kkkkkkkk..",
        "..kwlllllk..",
        ".kwlllllllk.",
        ".kwwwwwwwwk.",
        "..kmwwwwmk..",
        "...kmwwmk...",
        "...kmwwmk...",
        "..kkmmmmkk..",
        "..kkkkkkkk..",
    ]);

    public static readonly Sprite Merchant = new(
    [
        "....kkkk....",
        "...kppppk...",
        "..kppppppk..",
        "..kkssssk...",
        "...kskskk...",
        "...ksssk....",
        "..kkyyykk...",
        ".kpkyyykpk..",
        ".kpkyyykpk..",
        "..kkkkkkk...",
        "..kok.kok...",
        "..kkk.kkk...",
    ]);

    public static readonly Sprite Stairs = new(
    [
        "............",
        "........kkkk",
        "........kcck",
        "....kkkkkbbk",
        "....kcccccck",
        "....kbbbbbbk",
        "kkkkkbbbbbbk",
        "kcccccccccck",
        "kbbbbbbbbbbk",
        "kbbbbbbbbbbk",
        "kkkkkkkkkkkk",
        "............",
    ]);

    public static readonly Sprite Coin = new(
    [
        "............",
        "............",
        "...kkkk.....",
        "..kyyyyk....",
        ".kycyyyyk...",
        ".kyyykyyk...",
        ".kyyyykyk...",
        ".kyyyyyyk...",
        "..kyyyyk....",
        "...kkkk.....",
        "............",
        "............",
    ]);

    public static readonly Sprite Tower = new(
    [
        "..k.k.k.k...",
        "..kmkmkmk...",
        "..kmmmmmk...",
        "...kmmmk....",
        "...kmekk....",
        "...kmmmk....",
        "...kmmmk....",
        "...kmkmk....",
        "...kmmmk....",
        "..kmmmmmk...",
        "..kmmmmmk...",
        "..kkkkkkk...",
    ]);

    public static readonly Sprite Skull = new(
    [
        "............",
        "...kkkkkk...",
        "..kwwwwwwk..",
        ".kwwwwwwwwk.",
        ".kwkkwwkkwk.",
        ".kwkkwwkkwk.",
        ".kwwwkkwwwk.",
        "..kwwwwwwk..",
        "...kwkwkk...",
        "...kkkkkk...",
        "............",
        "............",
    ]);

    public static readonly Sprite Torch = new(
    [
        ".ff.",
        "fyyf",
        ".ff.",
        ".kk.",
        ".ok.",
        ".ok.",
        ".ok.",
        "....",
    ]);
}
