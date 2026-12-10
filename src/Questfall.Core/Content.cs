namespace Questfall.Core;

public enum MonsterKind
{
    Rat,
    Goblin,
    Skeleton,
    Wolf,
    Bandit,
    Orc,
    Zombie,
    Wraith,
    Troll,
    Ogre,
    Minotaur,
    Warlord,
    Dragon,
}

/// <summary>A kind of monster: its stats at the entrance and where it starts to appear.</summary>
public sealed record MonsterType(MonsterKind Kind, string Name, int Hp, int Attack, int Defense, int Xp, int Gold, int MinDistance, int Weight, bool Boss = false);

public enum ItemKind
{
    Weapon,
    Armor,
}

/// <summary>A weapon or a piece of armor. Power is attack for weapons, defense for armor.</summary>
public sealed record Gear(ItemKind Kind, string Name, int Power, int Price, int MinDistance);

public static class Content
{
    public static readonly MonsterType[] Monsters =
    [
        new(MonsterKind.Rat, "Giant Rat", 6, 3, 0, 3, 2, 0, 10),
        new(MonsterKind.Goblin, "Goblin", 9, 4, 1, 5, 4, 0, 12),
        new(MonsterKind.Skeleton, "Skeleton", 12, 5, 2, 7, 5, 3, 10),
        new(MonsterKind.Wolf, "Dire Wolf", 13, 6, 1, 8, 2, 5, 8),
        new(MonsterKind.Bandit, "Bandit", 14, 6, 2, 9, 12, 6, 8),
        new(MonsterKind.Orc, "Orc", 18, 7, 3, 12, 8, 10, 9),
        new(MonsterKind.Zombie, "Zombie", 22, 6, 2, 11, 3, 12, 7),
        new(MonsterKind.Wraith, "Wraith", 18, 9, 4, 16, 10, 18, 6),
        new(MonsterKind.Troll, "Troll", 32, 10, 4, 22, 14, 24, 6),
        new(MonsterKind.Ogre, "Ogre", 38, 11, 3, 26, 18, 30, 5),
        new(MonsterKind.Minotaur, "Minotaur", 44, 13, 5, 34, 22, 40, 4),
        new(MonsterKind.Warlord, "Warlord", 60, 13, 6, 80, 120, 999, 0, Boss: true),
        new(MonsterKind.Dragon, "Fire Dragon", 110, 18, 8, 200, 400, 999, 0, Boss: true),
    ];

    public static MonsterType Get(MonsterKind kind) => Monsters[(int)kind];

    public static readonly Gear[] Weapons =
    [
        new(ItemKind.Weapon, "Fists", 0, 0, 0),
        new(ItemKind.Weapon, "Dagger", 2, 15, 0),
        new(ItemKind.Weapon, "Short Sword", 4, 40, 4),
        new(ItemKind.Weapon, "Mace", 6, 80, 10),
        new(ItemKind.Weapon, "Long Sword", 8, 140, 18),
        new(ItemKind.Weapon, "Battle Axe", 11, 230, 28),
        new(ItemKind.Weapon, "Rune Blade", 14, 360, 40),
    ];

    public static readonly Gear GoldenSword = new(ItemKind.Weapon, "Golden Sword", 20, 0, 0);

    public static readonly Gear[] Armors =
    [
        new(ItemKind.Armor, "Rags", 0, 0, 0),
        new(ItemKind.Armor, "Leather", 1, 20, 0),
        new(ItemKind.Armor, "Studded Leather", 2, 50, 5),
        new(ItemKind.Armor, "Chain Mail", 4, 110, 12),
        new(ItemKind.Armor, "Scale Mail", 5, 180, 20),
        new(ItemKind.Armor, "Plate Armor", 7, 300, 32),
        new(ItemKind.Armor, "Dragon Scale", 9, 480, 45),
    ];

    public const int RationPrice = 5;
    public const int RationFood = 5;
    public const int PotionPrice = 18;
}
