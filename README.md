# Questfall - The Endless Keep

An endless quest dungeon in the style of early-nineties DOS games, written entirely in C# and running in
the browser with **Blazor WebAssembly**.

Every game starts with a quest drawn at random:

- **Rescue the Princess**, held in a tower 30-60 rooms from the entrance, guarded by a warlord
- **Find the Golden Sword**, hidden in a far chest or carried by a champion
- **Slay 10 Goblins**, which swarm the keep when they are the quest
- **Slay the Fire Dragon**, sleeping in a lair 50-90 rooms deep

Then the keep opens room by room, for as long as it takes. Every step eats a ration and heals one hit
point, so the food runs out if you wander too long. Deeper rooms hold stronger monsters and better
loot. Before every fight you see your chance to win and to run away. Scrolls point toward the goal,
shrines heal, chests hold gold, gear and potions, and merchants sell food and better weapons.

## Controls

| Key | Action |
| --- | --- |
| Arrows / WASD | Move from room to room |
| A or Enter | Attack |
| R | Run back the way you came |
| P | Drink a healing potion |
| 1-4 | Buy from a merchant |
| Q | Quest journal: the story, your progress and the last clue |
| H | Help |
| N | Another quest (on the title screen) |

The toolbar above the screen turns sound and the CRT effect on and off, opens the quest journal and sets the
zoom: FIT fills the window, 2x, 3x and 4x keep every pixel sharp. On phones and tablets, touch buttons appear under the screen. `?seed=123` in the address builds the same
keep again.

## How it works

**An endless world that is never stored.** Every room, its doors, monsters and treasure are computed from
the game's seed and the room's position with a hash, so the same seed always gives the same keep. Only
what the player changes (a monster slain, a chest opened) is kept, in a dictionary of room states.

**A maze that always connects.** Each room (except the entrance) has a door to the west or the south,
chosen by hash; on the edges it uses the one that exists. Following those doors from any room leads
back to the entrance, so every room is reachable however far the keep goes. Extra doors, also from the
hash, add loops. A test walks a 60 x 60 area of three different seeds to check it.

**Combat with honest odds.** Before a fight the game plays the battle 400 times in its head and shows
the share it won. Running away depends on your level against the monsters'.

**A VGA screen in C#.** The screen is a 320 x 200 framebuffer of palette indices with a 256-colour
palette: the memory layout of VGA mode 13h. The C# code draws everything into it: the map, the sprites,
the 8x8 font, the panels. JavaScript only copies the bytes to a canvas each frame. Sprites are pixel art
written as text in the code, recoloured per monster (the old "palette swap"). Torch flames and fountain
water are animated by rotating palette entries ("palette cycling"), without redrawing any pixels.

**Balance tested by a bot.** A test bot plays 60 games of each quest the way a careful player would.
About half of them end in victory, and the rest end in death by monsters or starvation.

## Project structure

```
src/Questfall.Core     the game: world, rooms, monsters, combat, quests (no UI)
src/Questfall.Vga      the screen: framebuffer, palette, font, sprites, game view and input
src/Questfall.Web      Blazor WebAssembly host: pages, JS interop, sound, CRT effect
tests/Questfall.Tests  xUnit tests, including the playing bot
tools/Questfall.Preview  renders screens to images without a browser
```

The interop uses `[JSImport]`/`[JSExport]`: JavaScript calls `Interop.Frame` every animation frame and
`Interop.Key` on input, and C# hands back the framebuffer and the palette as memory views.

## Running it

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/Questfall.Web     # play at the address it prints
dotnet test                                 # run the tests
dotnet run --project tools/Questfall.Preview -- preview   # save screens as images
```

## Deploying

`vercel.json` installs the .NET SDK during the build, publishes the Blazor app and serves
`publish/wwwroot`. Any static host works: publish with
`dotnet publish src/Questfall.Web -c Release -o publish` and serve `publish/wwwroot`, sending unknown
paths to `index.html`.

## Credits

Questfall by Devrim Savas, 2026. Grown from an earlier console prototype, DynamicRooms.
8x8 font: [font8x8](https://github.com/dhepper/font8x8) by Daniel Hepper, public domain, based on the IBM PC
BIOS font. In the spirit of *Rogue* (1980) and the dungeon crawlers that followed it.
