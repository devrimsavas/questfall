using Questfall.Core;

namespace Questfall.Vga;

/// <summary>Which drawing and which colours each thing in the keep uses.</summary>
public static class Looks
{
    private static Dictionary<char, byte> Map(params (char role, byte color)[] roles)
    {
        var map = new Dictionary<char, byte>
        {
            ['k'] = Palette.Gray + 1,
            ['w'] = Palette.Stone + 15,
            ['m'] = Palette.Gray + 11,
            ['n'] = Palette.Gray + 7,
            ['r'] = Palette.Blood + 9,
            ['y'] = Palette.Gold + 11,
            ['s'] = Palette.Skin + 11,
            ['t'] = Palette.Skin + 7,
            ['h'] = Palette.Rust + 5,
            ['o'] = Palette.Rust + 6,
            ['g'] = Palette.Leaf + 8,
            ['f'] = Palette.Fire + 3,
            ['l'] = Palette.Water + 2,
            ['p'] = Palette.Purple + 9,
            ['e'] = Palette.Yellow,
            ['a'] = Palette.Gray + 9,
            ['b'] = Palette.Gray + 6,
            ['c'] = Palette.Gray + 13,
        };
        foreach (var (role, color) in roles) map[role] = color;
        return map;
    }

    public static readonly Dictionary<char, byte> Hero = Map(('a', Palette.Sky + 8), ('b', Palette.Sky + 5), ('c', Palette.Gray + 14));
    public static readonly Dictionary<char, byte> Princess = Map(('p', Palette.Purple + 10), ('c', Palette.Purple + 14), ('h', Palette.Gold + 9), ('y', Palette.Gold + 13));
    public static readonly Dictionary<char, byte> Chest = Map(('o', Palette.Rust + 7), ('y', Palette.Gold + 12));
    public static readonly Dictionary<char, byte> Bread = Map(('c', Palette.Gold + 11), ('b', Palette.Rust + 8));
    public static readonly Dictionary<char, byte> Item = Map(('c', Palette.Stone + 11), ('b', Palette.Stone + 7), ('m', Palette.Gray + 9), ('w', Palette.Gray + 13));
    public static readonly Dictionary<char, byte> Stairs = Map(('c', Palette.Stone + 12), ('b', Palette.Stone + 8));
    public static readonly Dictionary<char, byte> Coin = Map(('y', Palette.Gold + 12), ('c', Palette.Gold + 15));
    public static readonly Dictionary<char, byte> Tower = Map(('m', Palette.Gray + 10));

    public sealed record MonsterLook(Sprite Sprite, Dictionary<char, byte> Colors);

    private static readonly Dictionary<MonsterKind, MonsterLook> MonsterLooks = new()
    {
        [MonsterKind.Rat] = new(Sprites.Rat, Map(('a', Palette.Gray + 8), ('b', Palette.Gray + 5), ('c', Palette.Gray + 11), ('e', Palette.Blood + 12), ('r', Palette.Blood + 11))),
        [MonsterKind.Goblin] = new(Sprites.Goblin, Map(('a', Palette.Leaf + 9), ('b', Palette.Rust + 5))),
        [MonsterKind.Skeleton] = new(Sprites.Humanoid, Map(('a', Palette.Stone + 14), ('b', Palette.Stone + 10), ('e', Palette.Blood + 10), ('w', Palette.Gray + 4))),
        [MonsterKind.Wolf] = new(Sprites.Wolf, Map(('a', Palette.Gray + 7), ('b', Palette.Gray + 4), ('w', Palette.Gray + 14))),
        [MonsterKind.Bandit] = new(Sprites.Humanoid, Map(('a', Palette.Skin + 10), ('b', Palette.Rust + 4), ('e', Palette.Gray + 2), ('w', Palette.Blood + 7))),
        [MonsterKind.Orc] = new(Sprites.Humanoid, Map(('a', Palette.Moss + 8), ('b', Palette.Gray + 5), ('e', Palette.Blood + 12))),
        [MonsterKind.Zombie] = new(Sprites.Humanoid, Map(('a', Palette.Moss + 11), ('b', Palette.Sky + 4), ('e', Palette.Blood + 11), ('w', Palette.Blood + 6))),
        [MonsterKind.Wraith] = new(Sprites.Ghost, Map(('a', Palette.Teal + 6), ('c', Palette.Teal + 11), ('e', Palette.Blood + 13))),
        [MonsterKind.Troll] = new(Sprites.Brute, Map(('a', Palette.Moss + 6), ('b', Palette.Rust + 3))),
        [MonsterKind.Ogre] = new(Sprites.Brute, Map(('a', Palette.Skin + 8), ('b', Palette.Stone + 5), ('e', Palette.Blood + 10))),
        [MonsterKind.Minotaur] = new(Sprites.Minotaur, Map(('a', Palette.Rust + 7), ('b', Palette.Rust + 3), ('c', Palette.Stone + 14), ('e', Palette.Blood + 12))),
        [MonsterKind.Warlord] = new(Sprites.Humanoid, Map(('a', Palette.Skin + 9), ('b', Palette.Purple + 5), ('e', Palette.Blood + 12), ('m', Palette.Gold + 12))),
        [MonsterKind.Dragon] = new(Sprites.Dragon, Map(('a', Palette.Blood + 8), ('b', Palette.Blood + 5), ('c', Palette.Gold + 10), ('w', Palette.Stone + 15))),
    };

    public static MonsterLook Monster(MonsterKind kind) => MonsterLooks[kind];

    /// <summary>A champion wears a golden outline.</summary>
    public static Dictionary<char, byte> Champion(Dictionary<char, byte> colors) => new(colors) { ['k'] = Palette.Gold + 9 };
}
