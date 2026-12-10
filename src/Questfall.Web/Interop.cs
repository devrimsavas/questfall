using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Questfall.Core;
using Questfall.Vga;

namespace Questfall.Web;

/// <summary>
/// The bridge between the C# game and the browser. JavaScript runs the frame loop
/// and calls <see cref="Frame"/> and <see cref="Key"/>; C# draws into the
/// 320 x 200 framebuffer and hands the bytes and the palette back to JavaScript,
/// which only copies them to the canvas and plays the sounds.
/// </summary>
[SupportedOSPlatform("browser")]
public static partial class Interop
{
    /// <summary>Redraw at least this often (for blinking text and the hero's breathing).</summary>
    private const double RedrawInterval = 0.1;

    private static GameView? _view;
    private static bool _dirty = true;
    private static double _lastDraw = double.NegativeInfinity;

    [JSImport("present", "vga")]
    private static partial void Present([JSMarshalAs<JSType.MemoryView>] ArraySegment<byte> pixels, [JSMarshalAs<JSType.MemoryView>] ArraySegment<byte> palette);

    [JSImport("play", "vga")]
    private static partial void Play(string sounds);

    [JSImport("start", "vga")]
    internal static partial void Start();

    [JSImport("stop", "vga")]
    internal static partial void Stop();

    [JSImport("setting", "vga")]
    internal static partial bool Setting(string name, bool fallback);

    [JSImport("setSetting", "vga")]
    internal static partial void SetSetting(string name, bool value);

    [JSImport("zoom", "vga")]
    internal static partial string GetZoom();

    [JSImport("setZoom", "vga")]
    internal static partial void SetZoom(string zoom);

    public static bool Ready => _view is not null;

    public static void Init(int seed)
    {
        _view ??= new GameView(seed);
        _dirty = true;
    }

    /// <summary>Called by JavaScript every animation frame.</summary>
    [JSExport]
    public static void Frame(double seconds)
    {
        if (_view is null) return;
        if (_dirty || seconds - _lastDraw >= RedrawInterval)
        {
            _view.Render(seconds);
            _lastDraw = seconds;
            _dirty = false;
        }
        Present(new ArraySegment<byte>(_view.Screen.Pixels), new ArraySegment<byte>(Palette.At(seconds)));
    }

    /// <summary>Called by JavaScript on a key press (KeyboardEvent.code) or a touch button.</summary>
    [JSExport]
    public static void Key(string code)
    {
        if (_view is null) return;
        Vga.Key? key = code switch
        {
            "ArrowUp" or "KeyW" or "Numpad8" => Vga.Key.Up,
            "ArrowDown" or "KeyS" or "Numpad2" => Vga.Key.Down,
            "ArrowLeft" or "Numpad4" => Vga.Key.Left,
            "ArrowRight" or "KeyD" or "Numpad6" => Vga.Key.Right,
            "Enter" or "NumpadEnter" or "Space" => Vga.Key.Confirm,
            "KeyA" => _view.Game.Mode == Mode.Encounter ? Vga.Key.Attack : Vga.Key.Left,
            "KeyR" or "KeyF" => Vga.Key.Flee,
            "KeyP" => Vga.Key.Potion,
            "KeyH" or "F1" => Vga.Key.Help,
            "Escape" or "Backspace" => Vga.Key.Back,
            "Digit1" or "Numpad1" => Vga.Key.One,
            "Digit2" => Vga.Key.Two,
            "Digit3" or "Numpad3" => Vga.Key.Three,
            "Digit4" => Vga.Key.Four,
            "KeyN" => Vga.Key.NewQuest,
            "KeyQ" => Vga.Key.Quest,
            _ => null,
        };
        if (key is null) return;
        _view.Press(key.Value);
        _dirty = true;
        var events = _view.DrainEvents();
        if (events.Count > 0) Play(string.Join(",", events));
    }
}
