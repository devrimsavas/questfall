namespace Questfall.Core;

public enum QuestKind
{
    RescuePrincess,
    GoldenSword,
    SlayGoblins,
    SlayDragon,
}

/// <summary>
/// The hero's quest, drawn at random when the game starts. The princess and the
/// dragon have a fixed room, placed from the seed at a distance from the entrance;
/// the Golden Sword turns up in a treasure chest or with a champion, more surely
/// the longer the search goes on; the goblins must simply be hunted down.
/// </summary>
public sealed class Quest
{
    public const int GoblinsToSlay = 10;
    public const int SwordMinDistance = 20;

    public QuestKind Kind { get; }
    /// <summary>The goal room, for the princess and the dragon.</summary>
    public int GoalX { get; }
    public int GoalY { get; }
    public int GoblinsSlain { get; set; }
    /// <summary>Chances the Golden Sword has had to appear without doing so.</summary>
    public int SwordTries { get; set; }
    public bool Done { get; set; }

    public Quest(QuestKind kind, int seed)
    {
        Kind = kind;
        (int min, int max) = kind switch
        {
            QuestKind.RescuePrincess => (30, 60),
            QuestKind.SlayDragon => (50, 90),
            _ => (0, 0),
        };
        if (max > 0)
        {
            int distance = Hash.Range(seed, 0, 0, 100, min, max);
            double share = 0.15 + 0.7 * Hash.Unit(seed, 0, 0, 101);
            GoalX = (int)Math.Round(distance * share);
            GoalY = distance - GoalX;
        }
    }

    public static Quest Random(int seed) => new((QuestKind)Hash.Range(seed, 0, 0, 99, 0, 3), seed);

    public bool HasGoalRoom => Kind is QuestKind.RescuePrincess or QuestKind.SlayDragon;

    public bool IsGoalRoom(int x, int y) => HasGoalRoom && x == GoalX && y == GoalY;

    public string Title => Kind switch
    {
        QuestKind.RescuePrincess => "Rescue the Princess",
        QuestKind.GoldenSword => "Find the Golden Sword",
        QuestKind.SlayGoblins => $"Slay {GoblinsToSlay} Goblins",
        _ => "Slay the Fire Dragon",
    };

    public string Story => Kind switch
    {
        QuestKind.RescuePrincess => "The princess is held in a tower deep in the Endless Keep, guarded by a cruel warlord. Bring her home.",
        QuestKind.GoldenSword => "The Golden Sword was lost in the Endless Keep long ago. It lies in some far chest, or in the hands of a champion.",
        QuestKind.SlayGoblins => $"Goblins swarm the Endless Keep and raid the villages at night. Slay {GoblinsToSlay} of them.",
        _ => "A fire dragon sleeps in a lair far inside the Endless Keep. Few who went looking for it came back.",
    };

    public string Progress(Hero hero) => Kind switch
    {
        QuestKind.SlayGoblins => $"Goblins {GoblinsSlain}/{GoblinsToSlay}",
        _ => Title,
    };

    /// <summary>Guards of the goal room.</summary>
    public List<Monster> GoalGuards(int seed, int x, int y)
    {
        int d = World.Distance(x, y);
        if (Kind == QuestKind.SlayDragon) return [Monster.Create(Content.Get(MonsterKind.Dragon), d / 2, false)];
        var guards = new List<Monster> { Monster.Create(Content.Get(MonsterKind.Warlord), d / 2, false) };
        int extra = Hash.Range(seed, x, y, 102, 1, 2);
        for (int i = 0; i < extra; i++) guards.Add(Monster.Create(Content.Get(MonsterKind.Bandit), d, false));
        return guards;
    }

    /// <summary>
    /// Roll for the Golden Sword in a chest or on a champion. It cannot appear near the
    /// entrance; after that each chance is more likely than the last.
    /// </summary>
    public bool RollSword(int distance, Rng rng)
    {
        if (Kind != QuestKind.GoldenSword || distance < SwordMinDistance) return false;
        double p = Math.Min(1, 0.06 + 0.05 * SwordTries);
        SwordTries++;
        return rng.Chance(p);
    }

    /// <summary>A traveller's hint, read in a room with a clue.</summary>
    public string Clue(int x, int y)
    {
        switch (Kind)
        {
            case QuestKind.GoldenSword:
                return World.Distance(x, y) < SwordMinDistance
                    ? "An old map: the Golden Sword lies far from the entrance, past the twentieth hall."
                    : "Scratched on the wall: 'The sword shines in the chests of the deep, and in champions' hands.'";
            case QuestKind.SlayGoblins:
                return GoblinsSlain >= GoblinsToSlay
                    ? "The goblins are fleeing the keep!"
                    : $"Goblin tracks everywhere. {GoblinsToSlay - GoblinsSlain} still to slay.";
        }
        int dx = GoalX - x;
        int dy = GoalY - y;
        int far = Math.Abs(dx) + Math.Abs(dy);
        string where = (dy > 0 ? "north" : dy < 0 ? "south" : "") + (dx > 0 ? (dy != 0 ? "-east" : "east") : dx < 0 ? (dy != 0 ? "-west" : "west") : "");
        string how = far > 40 ? "very far" : far > 20 ? "far" : far > 8 ? "not far" : "very close";
        string what = Kind == QuestKind.RescuePrincess ? "A traveller heard a princess crying" : "The walls are scorched. The dragon's lair is";
        return Kind == QuestKind.RescuePrincess ? $"{what} {how} to the {where}." : $"{what} {how} to the {where}.";
    }
}
