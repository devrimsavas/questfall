namespace Questfall.Core;

public enum RoomKind
{
    Entrance,
    Empty,
    Monsters,
    Food,
    Treasure,
    Shrine,
    Merchant,
    Clue,
    /// <summary>The princess's tower or the dragon's lair.</summary>
    Goal,
}

/// <summary>What a room holds when it is first found. Computed from the seed and the place.</summary>
public sealed record RoomPlan(int X, int Y, RoomKind Kind, IReadOnlyList<Monster> Monsters, int Gold, int Food, Gear? Gear, bool GoldenSwordChance)
{
    public int Distance => World.Distance(X, Y);
}

/// <summary>What the hero has changed in a room. Only these are stored.</summary>
public sealed class RoomState
{
    public bool Visited { get; set; }
    /// <summary>Monsters still here, once met (they keep their wounds if the hero runs).</summary>
    public List<Monster>? Monsters { get; set; }
    public bool Cleared { get; set; }
    /// <summary>Food, treasure or the shrine has been used.</summary>
    public bool Used { get; set; }
}

/// <summary>Decides what each room contains.</summary>
public sealed class RoomGenerator(World world, Quest quest)
{
    private int Seed => world.Seed;

    public RoomPlan Plan(int x, int y)
    {
        int d = World.Distance(x, y);
        if (d == 0) return new RoomPlan(x, y, RoomKind.Entrance, [], 0, 0, null, false);
        if (quest.IsGoalRoom(x, y)) return new RoomPlan(x, y, RoomKind.Goal, quest.GoalGuards(Seed, x, y), 0, 0, null, false);

        double r = Hash.Unit(Seed, x, y, 1);
        double monsterShare = Math.Min(0.46, 0.3 + d * 0.004);
        RoomKind kind =
            r < 0.11 ? RoomKind.Food :
            r < 0.17 ? RoomKind.Treasure :
            r < 0.20 && d >= 3 ? RoomKind.Shrine :
            r < 0.23 && d >= 4 ? RoomKind.Merchant :
            r < 0.29 && d >= 2 ? RoomKind.Clue :
            r < 0.29 + monsterShare ? RoomKind.Monsters :
            RoomKind.Empty;

        var monsters = new List<Monster>();
        int gold = 0;
        int food = 0;
        Gear? gear = null;
        bool swordChance = false;
        switch (kind)
        {
            case RoomKind.Monsters:
                monsters.AddRange(RollMonsters(x, y, d));
                break;
            case RoomKind.Food:
                food = Hash.Range(Seed, x, y, 2, 4, 8);
                break;
            case RoomKind.Treasure:
                gold = Hash.Range(Seed, x, y, 3, 8, 20) + d * 2;
                if (Hash.Unit(Seed, x, y, 4) < 0.35) gear = RollGear(x, y, d);
                // Half the chests are guarded.
                if (Hash.Unit(Seed, x, y, 5) < 0.5) monsters.AddRange(RollMonsters(x, y, d));
                swordChance = true;
                break;
        }
        // A champion may guard the Golden Sword as well.
        if (monsters.Any(m => m.Champion)) swordChance = true;
        return new RoomPlan(x, y, kind, monsters, gold, food, gear, swordChance);
    }

    private IEnumerable<Monster> RollMonsters(int x, int y, int d)
    {
        double c = Hash.Unit(Seed, x, y, 20);
        int count = d < 4 || c < 0.62 ? 1 : c < 0.92 || d < 10 ? 2 : 3;
        bool goblinHunt = quest.Kind == QuestKind.SlayGoblins;
        // Goblins come in bands when they are the quest.
        if (goblinHunt && d >= 4 && Hash.Unit(Seed, x, y, 21) < 0.35) count = Math.Max(count, Hash.Range(Seed, x, y, 22, 2, 3));

        var eligible = Content.Monsters.Where(m => !m.Boss && m.MinDistance <= d).ToArray();
        int Weight(MonsterType t)
        {
            int w = t.Weight;
            if (goblinHunt && t.Kind == MonsterKind.Goblin) w *= 4;
            // The weakest monsters fade away deep in the keep.
            if (d > t.MinDistance + 35) w = Math.Max(1, w / 3);
            return w;
        }
        int total = eligible.Sum(Weight);
        for (int i = 0; i < count; i++)
        {
            double pick = Hash.Unit(Seed, x, y, 30 + i) * total;
            MonsterType type = eligible[^1];
            foreach (var t in eligible)
            {
                pick -= Weight(t);
                if (pick < 0)
                {
                    type = t;
                    break;
                }
            }
            bool champion = d >= 4 && Hash.Unit(Seed, x, y, 40 + i) < 0.08;
            yield return Monster.Create(type, d, champion);
        }
    }

    private Gear RollGear(int x, int y, int d)
    {
        var pool = Hash.Unit(Seed, x, y, 6) < 0.5 ? Content.Weapons : Content.Armors;
        var fitting = pool.Where(g => g.Price > 0 && g.MinDistance <= d + 4).ToArray();
        return fitting[Hash.Range(Seed, x, y, 7, Math.Max(0, fitting.Length - 2), fitting.Length - 1)];
    }
}
