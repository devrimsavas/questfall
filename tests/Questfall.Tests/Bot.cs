using Questfall.Core;

namespace Questfall.Tests;

/// <summary>
/// A simple player for tests, playing roughly like a careful person would:
/// explores the nearest unknown rooms, avoids rooms it ran away from until it is
/// stronger, heads for the quest goal once it is strong enough, fights when the
/// odds are good, drinks potions when hurt and buys food and gear from merchants.
/// </summary>
public static class Bot
{
    public static Game Play(int seed, QuestKind? quest = null, int maxTurns = 3000)
    {
        var game = new Game(seed, quest);
        var avoid = new Dictionary<(int, int), int>();
        int actions = 0;
        while (!game.Over && actions++ < maxTurns * 4)
        {
            var hero = game.Hero;
            switch (game.Mode)
            {
                case Mode.Encounter:
                    if (hero.Hp < hero.MaxHp * 0.4 && hero.Potions > 0) game.UsePotion();
                    else if (game.WinChance >= 0.8 || game.FleeChance < 0.2) game.Attack();
                    else
                    {
                        avoid[(hero.X, hero.Y)] = hero.Level;
                        game.Flee();
                    }
                    break;
                case Mode.Merchant:
                    if (hero.Food < 18 && hero.Gold >= Content.RationPrice) game.Buy(0);
                    else if (hero.Potions < 3 && hero.Gold >= Content.PotionPrice + 10) game.Buy(1);
                    else if (game.Offers.Count > 2 && hero.Gold >= game.Offers[2].Price + 10) game.Buy(2);
                    else if (game.Offers.Count > 3 && hero.Gold >= game.Offers[3].Price + 10) game.Buy(3);
                    else game.Leave();
                    break;
                case Mode.Explore:
                    if (hero.Hp < hero.MaxHp * 0.5 && hero.Potions > 0) game.UsePotion();
                    var dir = NextStep(game, avoid);
                    if (dir is null) return game;
                    game.Move(dir.Value);
                    break;
            }
        }
        return game;
    }

    private static Dir? NextStep(Game game, Dictionary<(int, int), int> avoid)
    {
        var start = (game.Hero.X, game.Hero.Y);
        var q = game.Quest;
        // Strong enough to go for the goal?
        bool goForGoal = q.HasGoalRoom && game.Hero.Level >= 2 + World.Distance(q.GoalX, q.GoalY) / 9;
        var prev = new Dictionary<(int, int), ((int, int) from, Dir dir)>();
        var dist = new Dictionary<(int, int), int> { [start] = 0 };
        var queue = new Queue<(int, int)>();
        queue.Enqueue(start);
        (int, int)? best = null;
        double bestScore = double.MaxValue;
        while (queue.Count > 0 && dist.Count < 6000)
        {
            var (x, y) = queue.Dequeue();
            int here = dist[(x, y)];
            if (!game.Visited(x, y))
            {
                double score = here;
                if (goForGoal) score = Math.Abs(q.GoalX - x) + Math.Abs(q.GoalY - y) + here * 0.3;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = (x, y);
                }
                continue;
            }
            // Do not walk through a room with monsters we ran from, until we have grown.
            if ((x, y) != start && avoid.TryGetValue((x, y), out int lvl) && game.Hero.Level <= lvl && !game.StateAt(x, y).Cleared) continue;
            foreach (var d in Dirs.All)
            {
                if (!game.World.IsOpen(x, y, d)) continue;
                var (dx, dy) = d.Offset();
                var next = (x + dx, y + dy);
                if (dist.TryAdd(next, here + 1))
                {
                    prev[next] = ((x, y), d);
                    queue.Enqueue(next);
                }
            }
        }
        if (best is null) return null;
        var cur = best.Value;
        Dir step = Dir.North;
        while (cur != start)
        {
            var (from, dir) = prev[cur];
            step = dir;
            cur = from;
        }
        return step;
    }
}
