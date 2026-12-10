namespace Questfall.Core;

public sealed class Hero
{
    public const int StartFood = 20;
    public const int MaxFood = 30;
    public const int BaseAttack = 5;
    public const int BaseDefense = 2;
    /// <summary>Health regained per step while the hero has food.</summary>
    public const int Regeneration = 1;

    public int X { get; set; }
    public int Y { get; set; }
    public int Hp { get; set; } = 40;
    public int MaxHp { get; set; } = 40;
    public int Level { get; private set; } = 1;
    public int Xp { get; private set; }
    public int Gold { get; set; }
    public int Food { get; set; } = StartFood;
    public int Potions { get; set; } = 1;
    public Gear Weapon { get; set; } = Content.Weapons[1];
    public Gear Armor { get; set; } = Content.Armors[1];
    public int Attack => BaseAttack + (Level - 1) + Weapon.Power;
    public int Defense => BaseDefense + (Level - 1) / 2 + Armor.Power;
    public bool Alive => Hp > 0;

    /// <summary>Experience needed to reach the next level.</summary>
    public int NextLevelXp => 15 * Level * (Level + 1) / 2;

    /// <summary>How much a potion heals at this level.</summary>
    public int PotionHeal => 15 + 3 * Level;

    /// <summary>Gain experience; returns how many levels were gained.</summary>
    public int GainXp(int amount)
    {
        Xp += amount;
        int levels = 0;
        while (Xp >= NextLevelXp)
        {
            Level++;
            levels++;
            MaxHp += 8;
            Hp = Math.Min(MaxHp, Hp + 8 + MaxHp / 4);
        }
        return levels;
    }

    public Hero Clone() => (Hero)MemberwiseClone();
}

public sealed class Monster(MonsterType type, int hp, int attack, int defense, int level, bool champion)
{
    public MonsterType Type { get; } = type;
    public string Name => Champion ? $"Champion {Type.Name}" : Type.Name;
    public int Hp { get; set; } = hp;
    public int MaxHp { get; } = hp;
    public int Attack { get; } = attack;
    public int Defense { get; } = defense;
    public int Level { get; } = level;
    public bool Champion { get; } = champion;
    public bool Alive => Hp > 0;
    public int Xp => (int)Math.Round(Type.Xp * (1 + Level * 0.25) * (Champion ? 1.6 : 1));
    public int Gold => (int)Math.Round(Type.Gold * (1 + Level * 0.1) * (Champion ? 2 : 1));

    /// <summary>A monster of this kind, made stronger the deeper it lives.</summary>
    public static Monster Create(MonsterType type, int distance, bool champion)
    {
        double grow = 1 + distance * 0.025;
        double boost = champion ? 1.4 : 1;
        int level = 1 + distance / 5;
        return new Monster(
            type,
            (int)Math.Round(type.Hp * grow * boost),
            (int)Math.Round((type.Attack + distance / 12.0) * (champion ? 1.25 : 1)),
            type.Defense + distance / 15 + (champion ? 1 : 0),
            level,
            champion);
    }

    public Monster Clone() => (Monster)MemberwiseClone();
}
