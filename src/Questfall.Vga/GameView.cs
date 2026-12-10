using Questfall.Core;

namespace Questfall.Vga;

public enum Key
{
    Up,
    Down,
    Left,
    Right,
    Confirm,
    Attack,
    Flee,
    Potion,
    Help,
    Back,
    One,
    Two,
    Three,
    Four,
    NewQuest,
    Quest,
}

public enum Screen
{
    Title,
    Play,
    End,
}

/// <summary>
/// The whole game as the player sees it: turns keys into commands for the game
/// and draws the 320 x 200 screen. It knows nothing about browsers; the host
/// only passes keys in and copies the pixels out.
/// </summary>
public sealed class GameView
{
    // Layout.
    private const int Room = 28;
    private const int MapX = 4;
    private const int MapY = 4;
    private const int MapCols = 7;
    private const int MapRows = 5;
    private const int PanelX = 206;
    private const int LogY = 150;
    private const int LogLines = 5;

    // Text colours.
    private const byte Ink = Palette.Stone + 14;
    private const byte Dim = Palette.Stone + 9;
    private const byte Title = Palette.Gold + 13;
    private const byte Bad = Palette.Blood + 11;
    private const byte Good = Palette.Leaf + 11;

    private static readonly byte[] DarkMap = BuildDarkMap();

    private readonly Func<int> _newSeed;
    private readonly List<GameEvent> _events = [];
    private double _time;
    private double _hurtUntil;
    private double _hitUntil;
    private double _endAt = -1;

    public GameView(int seed, Func<int>? newSeed = null)
    {
        _newSeed = newSeed ?? (() => System.Random.Shared.Next(1, int.MaxValue));
        Game = new Game(seed);
    }

    public Framebuffer Screen { get; } = new();
    public Game Game { get; private set; }
    public Screen Current { get; private set; } = Vga.Screen.Title;
    public bool HelpOpen { get; private set; }
    public bool JournalOpen { get; private set; }

    /// <summary>Game events since the last call (for sounds), plus "Start" style UI events.</summary>
    public List<GameEvent> DrainEvents()
    {
        var list = new List<GameEvent>(_events);
        _events.Clear();
        return list;
    }

    public void NewGame(int seed)
    {
        Game = new Game(seed);
        Current = Vga.Screen.Title;
        _endAt = -1;
        HelpOpen = false;
        JournalOpen = false;
    }

    // ---------------------------------------------------------------- input

    public void Press(Key key)
    {
        if (HelpOpen || JournalOpen)
        {
            HelpOpen = false;
            JournalOpen = false;
            return;
        }
        if (key == Key.Quest && Current == Vga.Screen.Play && _endAt < 0)
        {
            JournalOpen = true;
            return;
        }
        if (key == Key.Help && Current != Vga.Screen.End)
        {
            HelpOpen = true;
            return;
        }
        switch (Current)
        {
            case Vga.Screen.Title:
                if (key == Key.Confirm) Current = Vga.Screen.Play;
                else if (key == Key.NewQuest) Game = new Game(_newSeed());
                break;
            case Vga.Screen.End:
                if (key is Key.Confirm or Key.NewQuest) NewGame(_newSeed());
                break;
            case Vga.Screen.Play:
                if (_endAt >= 0) break;
                Command(key);
                Collect();
                if (Game.Over) _endAt = _time + 1.6;
                break;
        }
    }

    private void Command(Key key)
    {
        var g = Game;
        switch (g.Mode)
        {
            case Mode.Explore:
            case Mode.Merchant:
                switch (key)
                {
                    case Key.Up: g.Move(Dir.North); break;
                    case Key.Down: g.Move(Dir.South); break;
                    case Key.Left: g.Move(Dir.West); break;
                    case Key.Right: g.Move(Dir.East); break;
                    case Key.Potion: g.UsePotion(); break;
                    case Key.One: g.Buy(0); break;
                    case Key.Two: g.Buy(1); break;
                    case Key.Three: g.Buy(2); break;
                    case Key.Four: g.Buy(3); break;
                    case Key.Back or Key.Confirm: g.Leave(); break;
                }
                break;
            case Mode.Encounter:
                switch (key)
                {
                    case Key.Attack or Key.Confirm: g.Attack(); break;
                    case Key.Flee: g.Flee(); break;
                    case Key.Potion: g.UsePotion(); break;
                }
                break;
        }
    }

    private void Collect()
    {
        foreach (var e in Game.DrainEvents())
        {
            _events.Add(e);
            if (e == GameEvent.Hurt || e == GameEvent.Starving) _hurtUntil = _time + 0.25;
            if (e is GameEvent.Hit or GameEvent.Critical) _hitUntil = _time + 0.18;
        }
    }

    // ------------------------------------------------------------------ draw

    /// <summary>Draw the screen for this moment. The palette for the same moment is Palette.At(seconds).</summary>
    public void Render(double seconds)
    {
        _time = seconds;
        if (_endAt >= 0 && _time >= _endAt && Current == Vga.Screen.Play)
        {
            Current = Vga.Screen.End;
            _endAt = -1;
        }
        var fb = Screen;
        switch (Current)
        {
            case Vga.Screen.Title:
                DrawTitle(fb);
                break;
            case Vga.Screen.Play:
                DrawPlay(fb);
                break;
            case Vga.Screen.End:
                DrawPlay(fb);
                fb.Shade(0, 0, Framebuffer.Width, Framebuffer.Height, DarkMap);
                DrawEnd(fb);
                break;
        }
        if (JournalOpen && Current == Vga.Screen.Play) DrawJournal(fb);
        if (HelpOpen) DrawHelp(fb);
    }

    private void DrawPlay(Framebuffer fb)
    {
        fb.Clear(Palette.Gray + 1);
        DrawMap(fb);
        DrawPanel(fb);
        DrawLog(fb);
        if (Game.Mode == Mode.Encounter) DrawBattle(fb);
        else if (Game.Mode == Mode.Merchant) DrawMerchant(fb);
        if (_time < _hurtUntil)
        {
            fb.Rect(0, 0, Framebuffer.Width, Framebuffer.Height, Palette.Blood + 10);
            fb.Rect(1, 1, Framebuffer.Width - 2, Framebuffer.Height - 2, Palette.Blood + 7);
        }
    }

    // ------------------------------------------------------------------- map

    private void DrawMap(Framebuffer fb)
    {
        var hero = Game.Hero;
        for (int row = 0; row < MapRows; row++)
        {
            for (int col = 0; col < MapCols; col++)
            {
                int wx = hero.X + col - MapCols / 2;
                int wy = hero.Y + (MapRows / 2 - row);
                DrawRoom(fb, wx, wy, MapX + col * Room, MapY + row * Room);
            }
        }
        // The hero in the middle, breathing.
        int hx = MapX + (MapCols / 2) * Room + 6;
        int hy = MapY + (MapRows / 2) * Room + 5 + (((int)(_time * 2.5)) % 2);
        Sprites.Hero.Draw(fb, hx, hy, Looks.Hero);
        fb.Rect(MapX - 1, MapY - 1, MapCols * Room + 2, MapRows * Room + 2, Palette.Stone + 6);
    }

    private void DrawRoom(Framebuffer fb, int x, int y, int px, int py)
    {
        if (!World.InBounds(x, y))
        {
            // Solid rock outside the keep.
            for (int j = 0; j < Room; j++)
                for (int i = 0; i < Room; i++)
                    fb.Set(px + i, py + j, (byte)(Palette.Stone + 1 + (Noise(px + i, py + j) & 1)));
            return;
        }
        bool visited = Game.Visited(x, y);
        bool glimpsed = !visited && Game.Glimpsed(x, y);
        if (!visited && !glimpsed)
        {
            // Darkness: unknown.
            fb.Fill(px, py, Room, Room, Palette.Black);
            for (int j = 0; j < Room; j += 3)
                for (int i = (j / 3) % 2 * 2; i < Room; i += 4)
                    fb.Set(px + i, py + j, Palette.Gray + 1);
            return;
        }

        // Floor: flagstones.
        for (int j = 3; j < Room - 3; j++)
        {
            for (int i = 3; i < Room - 3; i++)
            {
                bool mortar = (i - 3) % 7 == 6 || (j - 3) % 7 == 6;
                byte c = mortar ? (byte)(Palette.Stone + 2) : (byte)(Palette.Stone + 4 + (Noise(px + i, py + j) % 3 == 0 ? 1 : 0));
                fb.Set(px + i, py + j, c);
            }
        }

        // Walls, lit from the top left.
        fb.Fill(px, py, Room, 3, Palette.Stone + 9);
        fb.HLine(px, py, Room, Palette.Stone + 11);
        fb.Fill(px, py, 3, Room, Palette.Stone + 8);
        fb.Fill(px + Room - 3, py, 3, Room, Palette.Stone + 6);
        fb.Fill(px, py + Room - 3, Room, 3, Palette.Stone + 5);
        fb.HLine(px, py + Room - 1, Room, Palette.Stone + 3);

        // Doors.
        int mid = Room / 2 - 4;
        var w = Game.World;
        if (w.IsOpen(x, y, Dir.North)) Door(fb, px + mid, py, 8, 3);
        if (w.IsOpen(x, y, Dir.South)) Door(fb, px + mid, py + Room - 3, 8, 3);
        if (w.IsOpen(x, y, Dir.West)) Door(fb, px, py + mid, 3, 8);
        if (w.IsOpen(x, y, Dir.East)) Door(fb, px + Room - 3, py + mid, 3, 8);

        if (glimpsed)
        {
            fb.Shade(px, py, Room, Room, DarkMap);
            fb.Text(px + 10, py + 10, "?", Palette.Gray + 6);
            return;
        }

        // A torch on some walls, its flame cycling in the palette.
        if (Hash.Unit(Game.Seed, x, y, 500) < 0.45 && !(x == Game.Hero.X && y == Game.Hero.Y))
            Sprites.Torch.Draw(fb, px + 4, py + 2, Looks.Item);

        if (x == Game.Hero.X && y == Game.Hero.Y) return;
        DrawContents(fb, x, y, px, py);
    }

    private static void Door(Framebuffer fb, int x, int y, int w, int h)
    {
        fb.Fill(x, y, w, h, Palette.Stone + 4);
        if (w > h)
        {
            fb.VLine(x - 1, y, h, Palette.Rust + 4);
            fb.VLine(x + w, y, h, Palette.Rust + 4);
        }
        else
        {
            fb.HLine(x, y - 1, w, Palette.Rust + 4);
            fb.HLine(x, y + h, w, Palette.Rust + 4);
        }
    }

    private void DrawContents(Framebuffer fb, int x, int y, int px, int py)
    {
        var plan = Game.PlanAt(x, y);
        var state = Game.StateAt(x, y);
        int ix = px + 8;
        int iy = py + 8;
        if (!state.Cleared && state.Monsters is { } monsters && monsters.Any(m => m.Alive))
        {
            var m = monsters.First(m => m.Alive);
            var look = Looks.Monster(m.Type.Kind);
            look.Sprite.Draw(fb, px + 6, py + 6, m.Champion ? Looks.Champion(look.Colors) : look.Colors);
            return;
        }
        switch (plan.Kind)
        {
            case RoomKind.Entrance: Sprites.Stairs.Draw(fb, ix, iy, Looks.Stairs); break;
            case RoomKind.Treasure when !state.Used: Sprites.Chest.Draw(fb, ix, iy, Looks.Chest); break;
            case RoomKind.Food when !state.Used: Sprites.Bread.Draw(fb, ix, iy, Looks.Bread); break;
            case RoomKind.Shrine: Sprites.Shrine.Draw(fb, ix, iy, Looks.Item); break;
            case RoomKind.Merchant: Sprites.Merchant.Draw(fb, ix, iy, Looks.Item); break;
            case RoomKind.Clue: Sprites.Scroll.Draw(fb, ix, iy, Looks.Item); break;
            case RoomKind.Goal: Sprites.Tower.Draw(fb, ix, iy, Looks.Tower); break;
        }
    }

    // ----------------------------------------------------------------- panel

    private void DrawPanel(Framebuffer fb)
    {
        var h = Game.Hero;
        int x = PanelX;
        int y = 4;
        Frame(fb, x - 2, 2, Framebuffer.Width - x, 144);
        fb.Text(x + 4, y + 3, "QUESTFALL", Title, shadow: Palette.Rust + 3);
        y += 16;
        Bar(fb, x + 4, y, "HP", h.Hp, h.MaxHp, (byte)(h.Hp * 4 < h.MaxHp ? Palette.Blood + 11 : Palette.Blood + 8));
        y += 14;
        Bar(fb, x + 4, y, "FOOD", h.Food, Hero.MaxFood, (byte)(h.Food <= 5 ? Palette.Gold + 14 : Palette.Gold + 9));
        y += 14;
        fb.Text(x + 4, y, $"LV {h.Level}", Ink);
        fb.Text(x + 52, y, $"XP{Pct(h)}", Dim);
        y += 10;
        fb.Text(x + 4, y, $"ATK {h.Attack}", Ink);
        fb.Text(x + 60, y, $"DEF {h.Defense}", Ink);
        y += 10;
        Sprites.Coin.Draw(fb, x + 1, y - 3, Looks.Coin);
        fb.Text(x + 14, y, $"{h.Gold}", Palette.Gold + 13);
        Sprites.Potion.Draw(fb, x + 58, y - 3, Looks.Item);
        fb.Text(x + 72, y, $"x{h.Potions}", Ink);
        y += 12;
        fb.Text(x + 4, y, Short(h.Weapon.Name), Dim);
        y += 9;
        fb.Text(x + 4, y, Short(h.Armor.Name), Dim);
        y += 12;
        fb.HLine(x + 2, y - 3, 104, Palette.Stone + 6);
        fb.Text(x + 4, y, "QUEST", Title);
        y += 10;
        foreach (var line in Framebuffer.Wrap(Game.Quest.Kind == QuestKind.SlayGoblins ? Game.Quest.Progress(h) : Game.Quest.Title, 13))
        {
            fb.Text(x + 4, y, line, Ink);
            y += 9;
        }
        fb.Text(x + 4, 133, $"DEPTH {World.Distance(h.X, h.Y)}", Dim);
    }

    private static string Percent(double p) => $"{(int)Math.Round(p * 100)}%";

    private static string Pct(Hero h) => $"{Math.Min(99, 100 * h.Xp / h.NextLevelXp)}%".PadLeft(4);

    private static string Short(string name) => name.Length <= 13 ? name : name[..13];

    private static void Bar(Framebuffer fb, int x, int y, string label, int value, int max, byte color)
    {
        fb.Text(x, y, label, Ink);
        int bx = x + 36;
        int w = 40;
        fb.Fill(bx, y, w, 8, Palette.Gray + 2);
        int fill = max > 0 ? (int)Math.Round(w * Math.Clamp(value / (double)max, 0, 1)) : 0;
        fb.Fill(bx, y, fill, 8, color);
        fb.HLine(bx, y, fill, (byte)(color + 3));
        fb.Rect(bx - 1, y - 1, w + 2, 10, Palette.Stone + 6);
        fb.Text(bx + w + 4, y, $"{value}", Ink);
    }

    private static void Frame(Framebuffer fb, int x, int y, int w, int h)
    {
        fb.Fill(x, y, w, h, Palette.Gray + 2);
        fb.Rect(x, y, w, h, Palette.Stone + 10);
        fb.Rect(x + 1, y + 1, w - 2, h - 2, Palette.Stone + 5);
    }

    // ------------------------------------------------------------------- log

    private void DrawLog(Framebuffer fb)
    {
        Frame(fb, 2, LogY - 3, Framebuffer.Width - 4, Framebuffer.Height - LogY + 1);
        var lines = new List<(string text, bool latest)>();
        for (int i = Game.Log.Count - 1; i >= 0 && lines.Count < LogLines; i--)
        {
            var wrapped = Framebuffer.Wrap(Game.Log[i], 38);
            for (int k = wrapped.Count - 1; k >= 0 && lines.Count < LogLines; k--) lines.Insert(0, (wrapped[k], i == Game.Log.Count - 1));
        }
        int y = LogY + 1;
        foreach (var (text, latest) in lines)
        {
            fb.Text(6, y, text, latest ? Ink : Dim);
            y += 9;
        }
    }

    // ---------------------------------------------------------------- battle

    private void DrawBattle(Framebuffer fb)
    {
        int x = 10;
        int y = 14;
        int w = 186;
        int h = 124;
        fb.Shade(MapX, MapY, MapCols * Room, MapRows * Room, DarkMap);
        Frame(fb, x, y, w, h);
        fb.Fill(x + 2, y + 2, w - 4, 11, Palette.Blood + 3);
        fb.TextCentered(x + w / 2, y + 4, Game.Foes.Any(f => f.Type.Boss) ? "BOSS BATTLE!" : "BATTLE!", Palette.Gold + 14);

        var foes = Game.Foes;
        int n = foes.Count;
        int slot = (w - 8) / Math.Max(1, n);
        bool flashFirst = _time < _hitUntil;
        int firstAlive = foes.ToList().FindIndex(f => f.Alive);
        for (int i = 0; i < n; i++)
        {
            var m = foes[i];
            var look = Looks.Monster(m.Type.Kind);
            int scale = n == 1 ? 3 : 2;
            int size = 16 * scale;
            int sx = x + 4 + slot * i + (slot - size) / 2;
            int sy = y + 18 + (48 - size) / 2 + (m.Alive ? ((int)(_time * 3 + i) % 2) : 0);
            if (m.Alive)
            {
                var colors = m.Champion ? Looks.Champion(look.Colors) : look.Colors;
                look.Sprite.Draw(fb, sx, sy, colors, scale, flash: flashFirst && i == firstAlive ? Palette.White : null);
            }
            else
            {
                Sprites.Skull.Draw(fb, sx + size / 2 - 6, sy + size / 2 - 6, Looks.Item);
            }
            int cx = x + 4 + slot * i + slot / 2;
            string name = m.Champion ? $"*{m.Type.Name}" : m.Type.Name;
            if (name.Length * 8 > slot - 2) name = name[..Math.Max(3, (slot - 2) / 8)];
            fb.TextCentered(cx, y + 70, name, m.Alive ? Ink : Dim);
            int bw = Math.Min(slot - 10, 50);
            fb.Fill(cx - bw / 2, y + 80, bw, 4, Palette.Gray + 3);
            fb.Fill(cx - bw / 2, y + 80, (int)(bw * Math.Max(0, m.Hp) / (double)m.MaxHp), 4, Palette.Blood + 9);
        }

        int ty = y + 90;
        fb.Text(x + 8, ty, $"WIN {Percent(Game.WinChance)}", (byte)(Game.WinChance >= 0.7 ? Good : Game.WinChance >= 0.4 ? Palette.Gold + 12 : Bad));
        fb.Text(x + 104, ty, $"RUN {Percent(Game.FleeChance)}", Ink);
        fb.Text(x + 8, ty + 14, "[A]TTACK [R]UN", Title);
        fb.Text(x + 128, ty + 14, "[P]OT", Game.Hero.Potions > 0 ? Title : Dim);
    }

    // -------------------------------------------------------------- merchant

    private void DrawMerchant(Framebuffer fb)
    {
        int x = 18;
        int y = 22;
        int w = 170;
        int h = 104;
        fb.Shade(MapX, MapY, MapCols * Room, MapRows * Room, DarkMap);
        Frame(fb, x, y, w, h);
        Sprites.Merchant.Draw(fb, x + 6, y + 6, Looks.Item, 2);
        fb.Text(x + 36, y + 8, "MERCHANT", Title);
        fb.Text(x + 36, y + 20, $"You have {Game.Hero.Gold}g", Dim);
        int ly = y + 38;
        for (int i = 0; i < Game.Offers.Count; i++)
        {
            var o = Game.Offers[i];
            bool afford = Game.Hero.Gold >= o.Price;
            string name = o.Kind switch
            {
                OfferKind.Ration => "Rations +5",
                OfferKind.Potion => "Potion",
                _ => Short(o.Name),
            };
            fb.Text(x + 8, ly, $"{i + 1}", Title);
            fb.Text(x + 22, ly, name, afford ? Ink : Dim);
            fb.Text(x + w - 8 - Framebuffer.TextWidth($"{o.Price}g"), ly, $"{o.Price}g", (byte)(afford ? Palette.Gold + 13 : Dim));
            ly += 11;
        }
        fb.Text(x + 8, y + h - 12, "[ESC] LEAVE", Dim);
    }

    // ------------------------------------------------------------ title, end

    private void DrawTitle(Framebuffer fb)
    {
        fb.Clear(Palette.Black);
        // A wall of stone with two torches.
        for (int y = 0; y < 200; y++)
        {
            for (int x = 0; x < 320; x++)
            {
                bool mortar = y % 10 == 9 || (x + (y / 10 % 2) * 10) % 20 == 19;
                byte c = mortar ? Palette.Stone : (byte)(Palette.Stone + 2 + (Noise(x, y) % 4 == 0 ? 1 : 0));
                fb.Set(x, y, c);
            }
        }
        for (int i = 0; i < 2; i++)
        {
            int tx = i == 0 ? 26 : 286;
            Sprites.Torch.Draw(fb, tx, 26, Looks.Item, 2);
        }
        // Logo.
        fb.TextCentered(161, 22, "QUESTFALL", Palette.Rust + 2, 3);
        fb.TextCentered(160, 20, "QUESTFALL", Palette.Gold + 13, 3);
        fb.TextCentered(160, 48, "THE ENDLESS KEEP", Palette.Stone + 12);

        Frame(fb, 30, 64, 260, 98);
        var q = Game.Quest;
        fb.TextCentered(160, 72, "YOUR QUEST", Dim);
        fb.TextCentered(160, 84, q.Title.ToUpperInvariant(), Title);
        int y2 = 100;
        foreach (var line in Framebuffer.Wrap(q.Story, 30))
        {
            fb.TextCentered(160, y2, line, Ink);
            y2 += 10;
        }
        // The quest's face.
        switch (q.Kind)
        {
            case QuestKind.RescuePrincess: Sprites.Princess.Draw(fb, 36, 70, Looks.Princess); break;
            case QuestKind.GoldenSword: Sprites.Hero.Draw(fb, 36, 70, Looks.Hero); break;
            case QuestKind.SlayGoblins: Sprites.Goblin.Draw(fb, 36, 70, Looks.Monster(MonsterKind.Goblin).Colors); break;
            case QuestKind.SlayDragon: Sprites.Dragon.Draw(fb, 36, 70, Looks.Monster(MonsterKind.Dragon).Colors); break;
        }
        bool blink = ((int)(_time * 2)) % 2 == 0;
        if (blink) fb.TextCentered(160, 170, "PRESS ENTER TO BEGIN", Palette.Gold + 14, shadow: Palette.Gray + 1);
        fb.TextCentered(160, 182, "N: ANOTHER QUEST   H: HELP", Palette.Stone + 11, shadow: Palette.Gray + 1);
    }

    private void DrawEnd(Framebuffer fb)
    {
        bool won = Game.Mode == Mode.Victory;
        Frame(fb, 30, 24, 260, 150);
        fb.TextCentered(160, 34, won ? "VICTORY!" : "YOU HAVE DIED", (byte)(won ? Palette.Gold + 14 : Bad), 2, Palette.Gray + 1);
        int y = 58;
        foreach (var line in Framebuffer.Wrap(Game.Ending, 30))
        {
            fb.TextCentered(160, y, line, Ink);
            y += 10;
        }
        if (won && Game.Quest.Kind == QuestKind.RescuePrincess)
        {
            Sprites.Hero.Draw(fb, 136, y + 2, Looks.Hero);
            Sprites.Princess.Draw(fb, 156, y + 2, Looks.Princess);
        }
        else if (!won)
        {
            Sprites.Skull.Draw(fb, 154, y + 4, Looks.Item);
        }
        else
        {
            Sprites.Hero.Draw(fb, 152, y + 2, Looks.Hero);
        }
        y += 24;
        var h = Game.Hero;
        string[] stats =
        [
            $"Rooms explored {Game.RoomsVisited,6}",
            $"Deepest room   {Game.Deepest,6}",
            $"Monsters slain {Game.Kills,6}",
            $"Level          {h.Level,6}",
            $"Gold           {h.Gold,6}",
            $"SCORE          {Game.Score,6}",
        ];
        foreach (var s in stats)
        {
            fb.TextCentered(160, y, s, s.StartsWith("SCORE") ? Title : Ink);
            y += 9;
        }
        if (((int)(_time * 2)) % 2 == 0) fb.TextCentered(160, 162, "ENTER: A NEW QUEST", Palette.Gold + 14);
    }

    private void DrawJournal(Framebuffer fb)
    {
        var g = Game;
        var q = g.Quest;
        fb.Shade(0, 0, Framebuffer.Width, Framebuffer.Height, DarkMap);
        Frame(fb, 20, 12, 280, 176);
        Sprites.Scroll.Draw(fb, 28, 18, Looks.Item);
        fb.Text(46, 21, "QUEST JOURNAL", Title);
        fb.HLine(26, 34, 268, Palette.Stone + 6);
        fb.Text(30, 40, q.Title.ToUpperInvariant(), Palette.Gold + 14);
        int y = 54;
        foreach (var line in Framebuffer.Wrap(q.Story, 32))
        {
            fb.Text(30, y, line, Ink);
            y += 10;
        }
        y += 4;
        string progress = q.Kind switch
        {
            QuestKind.SlayGoblins => $"Goblins slain: {Math.Min(q.GoblinsSlain, Quest.GoblinsToSlay)} of {Quest.GoblinsToSlay}",
            QuestKind.GoldenSword => World.Distance(g.Hero.X, g.Hero.Y) < Quest.SwordMinDistance && g.Deepest < Quest.SwordMinDistance
                ? $"Go deeper: past room {Quest.SwordMinDistance}"
                : "Search chests and champions",
            _ => g.LastClue is null ? "Find a scroll for a clue" : "Follow the last clue",
        };
        fb.Text(30, y, progress, Good);
        y += 14;
        fb.Text(30, y, "LAST CLUE", Dim);
        y += 10;
        foreach (var line in Framebuffer.Wrap(g.LastClue ?? "None yet. Scrolls lie in some rooms.", 32))
        {
            fb.Text(30, y, line, Ink);
            y += 10;
        }
        int sy = 156;
        fb.HLine(26, sy - 4, 268, Palette.Stone + 6);
        fb.Text(30, sy, $"DEPTH {World.Distance(g.Hero.X, g.Hero.Y)}", Ink);
        fb.Text(116, sy, $"DEEPEST {g.Deepest}", Ink);
        fb.Text(222, sy, $"TURN {g.Turns}", Ink);
        fb.Text(30, sy + 10, $"ROOMS {g.RoomsVisited}", Ink);
        fb.Text(116, sy + 10, $"SLAIN {g.Kills}", Ink);
        fb.TextCentered(160, 178, "ANY KEY TO CLOSE", Dim);
    }

    private static void DrawHelp(Framebuffer fb)
    {
        fb.Shade(0, 0, Framebuffer.Width, Framebuffer.Height, DarkMap);
        Frame(fb, 24, 16, 272, 168);
        fb.TextCentered(160, 24, "HOW TO PLAY", Title);
        string[] lines =
        [
            "ARROWS/WASD  move",
            "A or ENTER   attack",
            "R            run away",
            "P            drink a potion",
            "1-4          buy (merchant)",
            "Q            quest journal",
            "",
            "Each step eats 1 food and",
            "heals 1 HP. No food: you starve.",
            "Deeper rooms: worse monsters,",
            "better loot. Scrolls tell you",
            "where to go. Shrines heal.",
            "Chests hold gold, gear, potions.",
        ];
        int y = 42;
        foreach (var l in lines)
        {
            fb.Text(32, y, l, Ink);
            y += 10;
        }
        fb.TextCentered(160, 172, "ANY KEY TO CLOSE", Dim);
    }

    // --------------------------------------------------------------- helpers

    private static int Noise(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177;
        return (int)((h ^ (h >> 16)) & 0xFF);
    }

    /// <summary>For every colour, a darker colour from the same ramp (for overlays and fog).</summary>
    private static byte[] BuildDarkMap()
    {
        var map = new byte[256];
        for (int i = 0; i < 256; i++)
        {
            if (i < 16) map[i] = i == 0 ? (byte)0 : (byte)(Palette.Gray + 2);
            else if (i is >= Palette.Fire and < Palette.Water + 8) map[i] = Palette.Gray + 3;
            else
            {
                int start = i / 16 * 16;
                map[i] = (byte)(start + Math.Max(0, (i - start) / 3));
            }
        }
        return map;
    }
}
