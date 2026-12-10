using Questfall.Core;

namespace Questfall.Tests;

public class WorldTests
{
    [Fact]
    public void Hashing_is_repeatable()
    {
        Assert.Equal(Hash.Of(7, 3, 4, 1), Hash.Of(7, 3, 4, 1));
        Assert.NotEqual(Hash.Of(7, 3, 4, 1), Hash.Of(8, 3, 4, 1));
        Assert.NotEqual(Hash.Of(7, 3, 4, 1), Hash.Of(7, 4, 3, 1));
        for (int i = 0; i < 1000; i++)
        {
            int v = Hash.Range(1, i, 0, 0, 2, 5);
            Assert.InRange(v, 2, 5);
        }
    }

    [Fact]
    public void Doors_agree_from_both_sides()
    {
        var world = new World(42);
        for (int x = 0; x < 30; x++)
        {
            for (int y = 0; y < 30; y++)
            {
                Assert.Equal(world.IsOpen(x, y, Dir.East), world.IsOpen(x + 1, y, Dir.West));
                Assert.Equal(world.IsOpen(x, y, Dir.North), world.IsOpen(x, y + 1, Dir.South));
            }
        }
    }

    [Fact]
    public void No_doors_lead_out_of_the_keep()
    {
        var world = new World(3);
        for (int i = 0; i < 50; i++)
        {
            Assert.False(world.IsOpen(0, i, Dir.West));
            Assert.False(world.IsOpen(i, 0, Dir.South));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    [InlineData(2026)]
    public void Every_room_can_be_reached_from_the_entrance(int seed)
    {
        var world = new World(seed);
        const int size = 60;
        var seen = new HashSet<(int, int)> { (0, 0) };
        var queue = new Queue<(int, int)>();
        queue.Enqueue((0, 0));
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            foreach (var d in Dirs.All)
            {
                if (!world.IsOpen(x, y, d)) continue;
                var (dx, dy) = d.Offset();
                int nx = x + dx, ny = y + dy;
                // Paths home only go west and south, so a square is closed under them.
                if (nx >= size || ny >= size) continue;
                if (seen.Add((nx, ny))) queue.Enqueue((nx, ny));
            }
        }
        Assert.Equal(size * size, seen.Count);
    }

    [Fact]
    public void The_maze_has_loops_and_dead_ends()
    {
        var world = new World(5);
        int doors = 0;
        int deadEnds = 0;
        for (int x = 1; x < 40; x++)
        {
            for (int y = 1; y < 40; y++)
            {
                int n = Dirs.All.Count(d => world.IsOpen(x, y, d));
                doors += n;
                if (n == 1) deadEnds++;
            }
        }
        // A tree would average 2 doors per room.
        Assert.True(doors / (39.0 * 39) > 2.2);
        Assert.True(deadEnds > 20);
    }

    [Fact]
    public void Quest_goals_lie_far_away()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var princess = new Quest(QuestKind.RescuePrincess, seed);
            Assert.InRange(World.Distance(princess.GoalX, princess.GoalY), 30, 60);
            var dragon = new Quest(QuestKind.SlayDragon, seed);
            Assert.InRange(World.Distance(dragon.GoalX, dragon.GoalY), 50, 90);
            Assert.True(dragon.GoalX >= 0 && dragon.GoalY >= 0);
        }
    }

    [Fact]
    public void All_four_quests_are_drawn()
    {
        var kinds = Enumerable.Range(0, 200).Select(s => Quest.Random(s).Kind).Distinct().ToList();
        Assert.Equal(4, kinds.Count);
    }

    [Fact]
    public void Rooms_are_the_same_every_time()
    {
        var a = new Game(77);
        var b = new Game(77);
        for (int x = 0; x < 15; x++)
        {
            for (int y = 0; y < 15; y++)
            {
                var pa = a.PlanAt(x, y);
                var pb = b.PlanAt(x, y);
                Assert.Equal(pa.Kind, pb.Kind);
                Assert.Equal(pa.Monsters.Select(m => m.Name), pb.Monsters.Select(m => m.Name));
            }
        }
    }

    [Fact]
    public void Room_mix_is_sensible()
    {
        var game = new Game(11, QuestKind.SlayDragon);
        var kinds = new Dictionary<RoomKind, int>();
        int n = 0;
        for (int x = 0; x < 60; x++)
        {
            for (int y = 0; y < 60; y++)
            {
                if (x + y < 5) continue;
                var k = game.PlanAt(x, y).Kind;
                kinds[k] = kinds.GetValueOrDefault(k) + 1;
                n++;
            }
        }
        double share(RoomKind k) => kinds.GetValueOrDefault(k) / (double)n;
        Assert.InRange(share(RoomKind.Food), 0.08, 0.14);
        Assert.InRange(share(RoomKind.Monsters), 0.3, 0.5);
        Assert.InRange(share(RoomKind.Merchant), 0.02, 0.05);
        Assert.Equal(1, kinds.GetValueOrDefault(RoomKind.Goal) <= 1 ? 1 : 0);
    }

    [Fact]
    public void Goblins_swarm_when_they_are_the_quest()
    {
        double goblinShare(QuestKind kind)
        {
            var game = new Game(4, kind);
            var monsters = new List<Monster>();
            for (int x = 0; x < 30; x++)
                for (int y = 0; y < 30; y++)
                    monsters.AddRange(game.PlanAt(x, y).Monsters);
            return monsters.Count(m => m.Type.Kind == MonsterKind.Goblin) / (double)monsters.Count;
        }
        Assert.True(goblinShare(QuestKind.SlayGoblins) > 2 * goblinShare(QuestKind.SlayDragon));
    }

    [Fact]
    public void Monsters_grow_stronger_deeper_in()
    {
        var near = Monster.Create(Content.Get(MonsterKind.Orc), 10, false);
        var far = Monster.Create(Content.Get(MonsterKind.Orc), 60, false);
        Assert.True(far.MaxHp > near.MaxHp);
        Assert.True(far.Attack > near.Attack);
        Assert.True(far.Xp > near.Xp);
    }
}
