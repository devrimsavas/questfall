using Questfall.Core;
using Questfall.Vga;

// Renders a few screens to PPM images (for checking the look without a browser).
// Usage: dotnet run --project tools/Questfall.Preview -- <output folder> [seed]
string dir = args.Length > 0 ? args[0] : "preview";
int seed = args.Length > 1 ? int.Parse(args[1]) : 12345;
Directory.CreateDirectory(dir);

void Save(GameView view, string name, double t = 1.0)
{
    view.Render(t);
    var pal = Palette.At(t);
    using var f = File.Create(Path.Combine(dir, name + ".ppm"));
    var header = System.Text.Encoding.ASCII.GetBytes($"P6 {Framebuffer.Width} {Framebuffer.Height} 255\n");
    f.Write(header);
    var rgb = new byte[Framebuffer.Width * Framebuffer.Height * 3];
    var px = view.Screen.Pixels;
    for (int i = 0; i < px.Length; i++)
    {
        rgb[i * 3] = pal[px[i] * 3];
        rgb[i * 3 + 1] = pal[px[i] * 3 + 1];
        rgb[i * 3 + 2] = pal[px[i] * 3 + 2];
    }
    f.Write(rgb);
}

var view = new GameView(seed, () => seed + 1);
Save(view, "1_title");
view.Press(Key.Confirm);
Save(view, "2_start");

// Wander until a fight, a merchant and some explored rooms have been seen.
var rng = new Random(seed);
bool battle = false, merchant = false;
for (int step = 0; step < 4000 && !(battle && merchant); step++)
{
    var g = view.Game;
    if (g.Over) break;
    if (g.Mode == Mode.Encounter)
    {
        if (!battle) { Save(view, "4_battle"); battle = true; }
        g.Hero.Hp = g.Hero.MaxHp;
        view.Press(Key.Attack);
        continue;
    }
    if (g.Mode == Mode.Merchant)
    {
        if (!merchant) { Save(view, "5_merchant"); merchant = true; }
        view.Press(Key.Back);
    }
    g.Hero.Food = 20;
    var dirs = Dirs.All.Where(d => g.World.IsOpen(g.Hero.X, g.Hero.Y, d)).ToList();
    // Prefer unvisited neighbours.
    var fresh = dirs.Where(d => { var (dx, dy) = d.Offset(); return !g.Visited(g.Hero.X + dx, g.Hero.Y + dy); }).ToList();
    var pick = (fresh.Count > 0 ? fresh : dirs)[rng.Next((fresh.Count > 0 ? fresh : dirs).Count)];
    view.Press(pick switch { Dir.North => Key.Up, Dir.South => Key.Down, Dir.West => Key.Left, _ => Key.Right });
    if (step == 25) Save(view, "3_explore");
}
Save(view, "6_later");
view.Press(Key.Help);
Save(view, "7_help");
view.Press(Key.Confirm);
// Die on purpose for the end screen.
view.Game.Hero.Hp = 1;
view.Game.Hero.Food = 0;
foreach (var d in Dirs.All) if (view.Game.World.IsOpen(view.Game.Hero.X, view.Game.Hero.Y, d)) { view.Game.Leave(); view.Game.Move(d); break; }
view.Press(Key.Up);
Save(view, "8_end", 50);
Console.WriteLine($"Saved to {dir}");
