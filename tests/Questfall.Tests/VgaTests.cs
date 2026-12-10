using Questfall.Core;
using Questfall.Vga;

namespace Questfall.Tests;

public class VgaTests
{
    [Fact]
    public void Framebuffer_is_mode_13h_sized_and_clips()
    {
        var fb = new Framebuffer();
        Assert.Equal(64_000, fb.Pixels.Length);
        fb.Set(-1, 5, 9);
        fb.Set(320, 5, 9);
        fb.Fill(310, 190, 50, 50, 7);
        Assert.Equal(7, fb.Get(319, 199));
        Assert.Equal(0, fb.Get(309, 199));
    }

    [Fact]
    public void Text_uses_the_8x8_font()
    {
        var fb = new Framebuffer();
        int w = fb.Text(0, 0, "A", 15);
        Assert.Equal(8, w);
        // 'A' row 0 is 0x0C: pixels 2 and 3 are set.
        Assert.Equal(15, fb.Get(2, 0));
        Assert.Equal(15, fb.Get(3, 0));
        Assert.Equal(0, fb.Get(0, 0));
    }

    [Fact]
    public void Wrap_splits_on_spaces()
    {
        Assert.Equal(["the quick", "brown fox"], Framebuffer.Wrap("the quick brown fox", 10));
        Assert.Equal(["abcde", "fgh"], Framebuffer.Wrap("abcdefgh", 5));
    }

    [Fact]
    public void Palette_cycles_only_fire_and_water()
    {
        var a = Palette.At(0);
        var b = Palette.At(0.25);
        Assert.Equal(768, a.Length);
        for (int i = 0; i < 256; i++)
        {
            bool cycled = i is >= Palette.Fire and < Palette.Water + 8;
            bool same = a[i * 3] == b[i * 3] && a[i * 3 + 1] == b[i * 3 + 1] && a[i * 3 + 2] == b[i * 3 + 2];
            if (!cycled) Assert.True(same, $"colour {i} changed");
        }
        Assert.NotEqual(a[Palette.Fire * 3 + 1], b[Palette.Fire * 3 + 1]);
    }

    [Fact]
    public void All_sprites_are_rectangular()
    {
        foreach (var field in typeof(Sprites).GetFields())
        {
            var sprite = (Sprite)field.GetValue(null)!;
            Assert.All(sprite.Rows, r => Assert.Equal(sprite.Width, r.Length));
        }
    }

    [Fact]
    public void Every_screen_draws_without_error()
    {
        var view = new GameView(321, () => 322);
        view.Render(0);
        view.Press(Key.Help);
        view.Render(0.5);
        view.Press(Key.Confirm);
        view.Press(Key.Confirm);
        var rng = new Random(1);
        for (int i = 0; i < 600 && view.Current != Screen.End; i++)
        {
            var g = view.Game;
            g.Hero.Food = 20;
            Key key = g.Mode switch
            {
                Mode.Encounter => Key.Attack,
                Mode.Merchant => Key.One,
                _ => (Key)rng.Next(0, 4),
            };
            view.Press(key);
            view.Render(i * 0.1);
        }
        Assert.Contains(view.Screen.Pixels, p => p != 0);
    }

    [Fact]
    public void Keys_drive_the_game()
    {
        var view = new GameView(5);
        Assert.Equal(Screen.Title, view.Current);
        view.Press(Key.Confirm);
        Assert.Equal(Screen.Play, view.Current);
        var g = view.Game;
        var open = Dirs.All.First(d => g.World.IsOpen(0, 0, d));
        view.Press(open switch { Dir.North => Key.Up, Dir.East => Key.Right, Dir.South => Key.Down, _ => Key.Left });
        Assert.Equal(1, g.Turns);
        Assert.Contains(GameEvent.Step, view.DrainEvents());
    }
}
