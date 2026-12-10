using Questfall.Core;
using Xunit.Abstractions;

namespace Questfall.Tests;

public class GameTests(ITestOutputHelper output)
{
    /// <summary>A direction with a door from the hero's room, if any.</summary>
    private static Dir? OpenDoor(Game g) => Dirs.All.Cast<Dir?>().FirstOrDefault(d => g.World.IsOpen(g.Hero.X, g.Hero.Y, d!.Value));

    [Fact]
    public void Starts_at_the_entrance_with_a_quest()
    {
        var g = new Game(1);
        Assert.Equal((0, 0), (g.Hero.X, g.Hero.Y));
        Assert.Equal(Mode.Explore, g.Mode);
        Assert.Equal(Hero.StartFood, g.Hero.Food);
        Assert.Contains(g.Log, l => l.StartsWith("Your quest"));
        Assert.True(g.Visited(0, 0));
    }

    [Fact]
    public void Walls_stop_the_hero_for_free()
    {
        var g = new Game(1);
        Assert.False(g.Move(Dir.West));
        Assert.Equal(Hero.StartFood, g.Hero.Food);
        Assert.Contains(GameEvent.Bump, g.DrainEvents());
    }

    [Fact]
    public void Every_step_costs_food()
    {
        var g = new Game(1);
        var d = OpenDoor(g)!.Value;
        Assert.True(g.Move(d));
        Assert.Equal(Hero.StartFood - 1, g.Hero.Food);
        Assert.Equal(1, g.Turns);
    }

    [Fact]
    public void Starving_costs_health_and_can_kill()
    {
        var g = new Game(1);
        g.Hero.Food = 0;
        g.Hero.Hp = Game.StarveDamage;
        // Find a free step (no fight in the next room).
        foreach (var d in Dirs.All)
        {
            if (!g.World.IsOpen(0, 0, d)) continue;
            g.Move(d);
            break;
        }
        Assert.Equal(Mode.Dead, g.Mode);
        Assert.Contains("starved", g.Ending);
    }

    [Fact]
    public void A_fight_is_won_by_attacking()
    {
        // Search for a seed whose first room holds monsters.
        for (int seed = 0; seed < 500; seed++)
        {
            var g = new Game(seed, QuestKind.SlayGoblins);
            var d = OpenDoor(g);
            if (d is null) continue;
            g.Move(d.Value);
            if (g.Mode != Mode.Encounter) continue;
            g.Hero.Hp = g.Hero.MaxHp = 999;
            int goldBefore = g.Hero.Gold;
            while (g.Mode == Mode.Encounter) g.Attack();
            Assert.Equal(Mode.Explore, g.Mode);
            Assert.True(g.Kills > 0);
            Assert.True(g.Hero.Gold > goldBefore);
            Assert.True(g.StateAt(g.Hero.X, g.Hero.Y).Cleared);
            return;
        }
        Assert.Fail("No seed with a monster next to the entrance");
    }

    [Fact]
    public void Fleeing_returns_to_the_last_room()
    {
        for (int seed = 0; seed < 500; seed++)
        {
            var g = new Game(seed);
            var d = OpenDoor(g);
            if (d is null) continue;
            g.Move(d.Value);
            if (g.Mode != Mode.Encounter) continue;
            g.Hero.Hp = g.Hero.MaxHp = 999;
            while (g.Mode == Mode.Encounter) g.Flee();
            Assert.Equal((0, 0), (g.Hero.X, g.Hero.Y));
            Assert.Equal(Mode.Explore, g.Mode);
            return;
        }
        Assert.Fail("No seed with a monster next to the entrance");
    }

    [Fact]
    public void Win_chance_reflects_the_odds()
    {
        var hero = new Hero();
        var rat = new List<Monster> { Monster.Create(Content.Get(MonsterKind.Rat), 1, false) };
        var dragon = new List<Monster> { Monster.Create(Content.Get(MonsterKind.Dragon), 30, false) };
        Assert.True(Combat.WinChance(hero, rat, 1) > 0.9);
        Assert.True(Combat.WinChance(hero, dragon, 1) < 0.05);
        Assert.Equal(Combat.WinChance(hero, rat, 5), Combat.WinChance(hero, rat, 5));
    }

    [Fact]
    public void A_blow_that_lands_does_at_least_one_damage()
    {
        var rng = new Rng(3);
        for (int i = 0; i < 1000; i++)
        {
            var s = Combat.Blow(2, 50, rng);
            if (s.Result != HitResult.Miss) Assert.True(s.Damage >= 1);
        }
    }

    [Fact]
    public void Levels_raise_health_and_attack()
    {
        var hero = new Hero();
        int attack = hero.Attack;
        int levels = hero.GainXp(hero.NextLevelXp);
        Assert.Equal(1, levels);
        Assert.Equal(2, hero.Level);
        Assert.Equal(48, hero.MaxHp);
        Assert.Equal(attack + 1, hero.Attack);
    }

    [Fact]
    public void Potions_heal()
    {
        var g = new Game(1);
        g.Hero.Hp = 5;
        g.UsePotion();
        Assert.Equal(0, g.Hero.Potions);
        Assert.Equal(5 + g.Hero.PotionHeal, g.Hero.Hp);
    }

    [Fact]
    public void The_golden_sword_needs_distance_then_gets_likelier()
    {
        var q = new Quest(QuestKind.GoldenSword, 1);
        var rng = new Rng(1);
        for (int i = 0; i < 200; i++) Assert.False(q.RollSword(Quest.SwordMinDistance - 1, rng));
        Assert.Equal(0, q.SwordTries);
        int tries = 0;
        while (!q.RollSword(30, rng)) tries++;
        // The chance rises by 5% each time, so it is found within 19 tries.
        Assert.InRange(tries, 0, 19);
    }

    [Fact]
    public void Clues_point_toward_the_goal()
    {
        var q = new Quest(QuestKind.RescuePrincess, 8);
        string clue = q.Clue(0, 0);
        Assert.Contains("north", clue);
        Assert.Contains("east", clue);
    }

    [Theory]
    [InlineData(QuestKind.RescuePrincess)]
    [InlineData(QuestKind.GoldenSword)]
    [InlineData(QuestKind.SlayGoblins)]
    [InlineData(QuestKind.SlayDragon)]
    public void Each_quest_can_be_won_and_lost(QuestKind kind)
    {
        int wins = 0;
        int deaths = 0;
        var turns = new List<int>();
        var causes = new Dictionary<string, int>();
        for (int seed = 1; seed <= 60; seed++)
        {
            var g = Bot.Play(seed, kind);
            if (g.Mode == Mode.Victory)
            {
                wins++;
                turns.Add(g.Turns);
            }
            if (g.Mode == Mode.Dead)
            {
                deaths++;
                string cause = g.Ending.Contains("starved") ? "starved" : "slain";
                causes[cause] = causes.GetValueOrDefault(cause) + 1;
            }
        }
        output.WriteLine($"{kind}: {wins} wins, {deaths} deaths ({string.Join(", ", causes.Select(c => $"{c.Key} {c.Value}"))}), turns to win {(turns.Count > 0 ? $"{turns.Min()}-{turns.Max()} avg {turns.Average():F0}" : "-")}");
        Assert.True(wins > 0, "The quest should be winnable");
        Assert.True(deaths > 0, "The quest should be dangerous");
    }
}
