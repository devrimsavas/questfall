namespace Questfall.Core;

public enum Dir
{
    North,
    East,
    South,
    West,
}

public static class Dirs
{
    public static readonly Dir[] All = [Dir.North, Dir.East, Dir.South, Dir.West];

    public static (int dx, int dy) Offset(this Dir d) => d switch
    {
        Dir.North => (0, 1),
        Dir.East => (1, 0),
        Dir.South => (0, -1),
        _ => (-1, 0),
    };

    public static Dir Opposite(this Dir d) => (Dir)(((int)d + 2) % 4);
}

/// <summary>
/// The endless keep. Rooms lie on a grid with x, y >= 0; the entrance is at (0, 0).
///
/// The doors form a maze that is computed, never stored: every room except the
/// entrance has a door to the west or to the south (chosen by hash), and rooms on
/// the edges always use the one that exists. Following those doors from any room
/// leads back to the entrance, so every room can be reached however far the keep
/// goes. Extra doors, also chosen by hash, add loops so it is not a pure tree.
/// </summary>
public sealed class World(int seed)
{
    /// <summary>Share of the remaining walls that get a door anyway.</summary>
    public const double LoopChance = 0.3;

    public int Seed { get; } = seed;

    public static bool InBounds(int x, int y) => x >= 0 && y >= 0;

    /// <summary>Distance from the entrance, counted in rooms.</summary>
    public static int Distance(int x, int y) => x + y;

    /// <summary>The door every room (but the entrance) has toward the entrance.</summary>
    public Dir HomeDoor(int x, int y)
    {
        if (x == 0) return Dir.South;
        if (y == 0) return Dir.West;
        return Hash.Unit(Seed, x, y, 11) < 0.5 ? Dir.West : Dir.South;
    }

    /// <summary>Is there a door from this room in this direction?</summary>
    public bool IsOpen(int x, int y, Dir dir)
    {
        if (!InBounds(x, y)) return false;
        var (dx, dy) = dir.Offset();
        int nx = x + dx;
        int ny = y + dy;
        if (!InBounds(nx, ny)) return false;
        // Look at the edge from its west or south room, so both sides agree.
        return dir switch
        {
            Dir.East => EastEdge(x, y),
            Dir.West => EastEdge(nx, ny),
            Dir.North => NorthEdge(x, y),
            _ => NorthEdge(nx, ny),
        };
    }

    private bool EastEdge(int x, int y)
    {
        bool tree = (x + 1, y) != (0, 0) && HomeDoor(x + 1, y) == Dir.West;
        return tree || Hash.Unit(Seed, x, y, 12) < LoopChance;
    }

    private bool NorthEdge(int x, int y)
    {
        bool tree = HomeDoor(x, y + 1) == Dir.South;
        return tree || Hash.Unit(Seed, x, y, 13) < LoopChance;
    }
}
