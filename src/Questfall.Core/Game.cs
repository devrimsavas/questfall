namespace Questfall.Core;

public enum Mode
{
    Explore,
    Encounter,
    Merchant,
    Victory,
    Dead,
}

/// <summary>Things that happened, for sounds and flashes in the user interface.</summary>
public enum GameEvent
{
    Step,
    Bump,
    Encounter,
    Hit,
    Critical,
    Miss,
    Hurt,
    Kill,
    LevelUp,
    Gold,
    Food,
    Item,
    Potion,
    Heal,
    Fled,
    FleeFailed,
    Starving,
    Clue,
    Buy,
    NoMoney,
    Merchant,
    Victory,
    Death,
}

public enum OfferKind
{
    Ration,
    Potion,
    Weapon,
    Armor,
}

public sealed record Offer(OfferKind Kind, string Name, int Price, Gear? Gear = null);

/// <summary>
/// One game of Questfall: the endless keep, the hero and the quest. The user
/// interface calls the commands (Move, Attack, Flee, UsePotion, Buy, Leave) and
/// reads the state; nothing here knows how it is drawn.
/// </summary>
public sealed class Game
{
    public const int StarveDamage = 2;
    public const int MaxLog = 60;

    private readonly Dictionary<(int, int), RoomState> _rooms = [];
    private readonly Dictionary<(int, int), RoomPlan> _plans = [];
    private readonly List<GameEvent> _events = [];
    private readonly RoomGenerator _generator;
    private readonly Rng _rng;

    public int Seed { get; }
    public World World { get; }
    public Quest Quest { get; }
    public Hero Hero { get; } = new();
    public Mode Mode { get; private set; } = Mode.Explore;
    /// <summary>Monsters in the current fight.</summary>
    public IReadOnlyList<Monster> Foes { get; private set; } = [];
    public double WinChance { get; private set; }
    public double FleeChance { get; private set; }
    public IReadOnlyList<Offer> Offers { get; private set; } = [];
    public List<string> Log { get; } = [];
    public int Turns { get; private set; }
    public int Kills { get; private set; }
    public int RoomsVisited { get; private set; }
    public int Deepest { get; private set; }
    /// <summary>The last clue the hero read, for the quest journal.</summary>
    public string? LastClue { get; private set; }
    /// <summary>What ended the game, for the final screen.</summary>
    public string Ending { get; private set; } = "";
    private int _fromX;
    private int _fromY;

    public Game(int seed, QuestKind? quest = null)
    {
        Seed = seed;
        World = new World(seed);
        Quest = quest is { } q ? new Quest(q, seed) : Quest.Random(seed);
        _generator = new RoomGenerator(World, Quest);
        _rng = new Rng((ulong)(uint)seed * 2654435761UL + 1);
        Say("You enter the Endless Keep.");
        Say($"Your quest: {Quest.Title}.");
        Enter(0, 0);
    }

    // ------------------------------------------------------------ queries

    public RoomPlan PlanAt(int x, int y)
    {
        if (!_plans.TryGetValue((x, y), out var plan))
        {
            plan = _generator.Plan(x, y);
            _plans[(x, y)] = plan;
        }
        return plan;
    }

    public RoomState StateAt(int x, int y)
    {
        if (!_rooms.TryGetValue((x, y), out var state))
        {
            state = new RoomState();
            _rooms[(x, y)] = state;
        }
        return state;
    }

    public bool Visited(int x, int y) => _rooms.TryGetValue((x, y), out var s) && s.Visited;

    /// <summary>A room seen through an open door of a visited room, but not entered.</summary>
    public bool Glimpsed(int x, int y)
    {
        if (!World.InBounds(x, y) || Visited(x, y)) return false;
        foreach (var d in Dirs.All)
        {
            var (dx, dy) = d.Offset();
            if (Visited(x + dx, y + dy) && World.IsOpen(x + dx, y + dy, d.Opposite())) return true;
        }
        return false;
    }

    public bool Over => Mode is Mode.Victory or Mode.Dead;

    public int Score => RoomsVisited * 10 + Kills * 25 + Hero.Gold + (Mode == Mode.Victory ? 1000 : 0);

    /// <summary>Events since the last call, oldest first.</summary>
    public List<GameEvent> DrainEvents()
    {
        var list = new List<GameEvent>(_events);
        _events.Clear();
        return list;
    }

    // ----------------------------------------------------------- commands

    public bool Move(Dir dir)
    {
        if (Mode == Mode.Merchant) Mode = Mode.Explore;
        if (Mode != Mode.Explore) return false;
        if (!World.IsOpen(Hero.X, Hero.Y, dir))
        {
            Emit(GameEvent.Bump);
            return false;
        }

        Turns++;
        if (Hero.Food > 0)
        {
            Hero.Food--;
            Hero.Hp = Math.Min(Hero.MaxHp, Hero.Hp + Hero.Regeneration);
            if (Hero.Food == 5) Say("Your pack is getting light. Find food!");
        }
        else
        {
            Hero.Hp -= StarveDamage;
            Emit(GameEvent.Starving);
            Say($"You are starving! -{StarveDamage} HP");
            if (!Hero.Alive)
            {
                Die("starved to death");
                return true;
            }
        }

        _fromX = Hero.X;
        _fromY = Hero.Y;
        var (dx, dy) = dir.Offset();
        Hero.X += dx;
        Hero.Y += dy;
        Emit(GameEvent.Step);
        Enter(Hero.X, Hero.Y);
        return true;
    }

    public void Attack()
    {
        if (Mode != Mode.Encounter) return;
        var target = Foes.First(m => m.Alive);
        var strike = Combat.Blow(Hero.Attack, target.Defense, _rng);
        switch (strike.Result)
        {
            case HitResult.Miss:
                Emit(GameEvent.Miss);
                Say($"You miss the {target.Name}.");
                break;
            default:
                target.Hp -= strike.Damage;
                Emit(strike.Result == HitResult.Critical ? GameEvent.Critical : GameEvent.Hit);
                Say(strike.Result == HitResult.Critical
                    ? $"Critical! {target.Name} -{strike.Damage}"
                    : $"You hit the {target.Name}. -{strike.Damage}");
                if (!target.Alive) Slay(target);
                break;
        }
        if (Mode != Mode.Encounter) return;
        if (Foes.All(m => !m.Alive))
        {
            WinFight();
            return;
        }
        FoesStrike();
    }

    public void Flee()
    {
        if (Mode != Mode.Encounter) return;
        if (_rng.Chance(FleeChance) && !(Hero.X == 0 && Hero.Y == 0))
        {
            Emit(GameEvent.Fled);
            Say("You run back the way you came!");
            Mode = Mode.Explore;
            Foes = [];
            Hero.X = _fromX;
            Hero.Y = _fromY;
            return;
        }
        Emit(GameEvent.FleeFailed);
        Say("You fail to get away!");
        FoesStrike();
    }

    public void UsePotion()
    {
        if (Hero.Potions <= 0)
        {
            Say("You have no potions.");
            return;
        }
        if (Hero.Hp >= Hero.MaxHp)
        {
            Say("You are not hurt.");
            return;
        }
        if (Mode is not (Mode.Explore or Mode.Encounter or Mode.Merchant)) return;
        Hero.Potions--;
        int heal = Math.Min(Hero.PotionHeal, Hero.MaxHp - Hero.Hp);
        Hero.Hp += heal;
        Emit(GameEvent.Potion);
        Say($"You drink a potion. +{heal} HP");
        // Drinking in a fight costs your turn.
        if (Mode == Mode.Encounter) FoesStrike();
    }

    public void Buy(int index)
    {
        if (Mode != Mode.Merchant || index < 0 || index >= Offers.Count) return;
        var offer = Offers[index];
        if (Hero.Gold < offer.Price)
        {
            Emit(GameEvent.NoMoney);
            Say("\"Come back with more gold.\"");
            return;
        }
        if (offer.Kind == OfferKind.Ration && Hero.Food >= Hero.MaxFood)
        {
            Say("Your pack is full of food.");
            return;
        }
        Hero.Gold -= offer.Price;
        Emit(GameEvent.Buy);
        switch (offer.Kind)
        {
            case OfferKind.Ration:
                Hero.Food = Math.Min(Hero.MaxFood, Hero.Food + Content.RationFood);
                Say($"You buy rations. +{Content.RationFood} food");
                break;
            case OfferKind.Potion:
                Hero.Potions++;
                Say("You buy a healing potion.");
                break;
            case OfferKind.Weapon:
                Hero.Weapon = offer.Gear!;
                Say($"You buy a {offer.Gear!.Name}.");
                break;
            case OfferKind.Armor:
                Hero.Armor = offer.Gear!;
                Say($"You buy {offer.Gear!.Name}.");
                break;
        }
        Offers = MakeOffers();
    }

    public void Leave()
    {
        if (Mode == Mode.Merchant) Mode = Mode.Explore;
    }

    // ------------------------------------------------------------ the rooms

    private void Enter(int x, int y)
    {
        var state = StateAt(x, y);
        var plan = PlanAt(x, y);
        if (!state.Visited)
        {
            state.Visited = true;
            RoomsVisited++;
            Deepest = Math.Max(Deepest, World.Distance(x, y));
        }

        if (!state.Cleared && plan.Monsters.Count > 0)
        {
            state.Monsters ??= plan.Monsters.Select(m => m.Clone()).ToList();
            if (state.Monsters.Any(m => m.Alive))
            {
                StartFight(state.Monsters, plan.Kind == RoomKind.Goal);
                return;
            }
        }
        Explore(x, y, plan, state);
    }

    private void StartFight(List<Monster> monsters, bool goal)
    {
        Mode = Mode.Encounter;
        Foes = monsters;
        Emit(GameEvent.Encounter);
        var alive = monsters.Where(m => m.Alive).ToList();
        if (goal && Quest.Kind == QuestKind.SlayDragon) Say("THE FIRE DRAGON awakes!");
        else if (goal) Say("The princess's tower! The Warlord stands guard.");
        else if (alive.Count == 1) Say($"{Capital(Article(alive[0].Name))} blocks your way!");
        else Say($"{alive.Count} monsters block your way!");
        UpdateChances();
    }

    private void UpdateChances()
    {
        ulong seed = Hash.Of(Seed, Hero.X, Hero.Y, 1000 + Turns * 7 + Hero.Hp);
        WinChance = Combat.WinChance(Hero, Foes, seed);
        FleeChance = Combat.FleeChance(Hero, Foes);
    }

    private void FoesStrike()
    {
        foreach (var m in Foes.Where(m => m.Alive))
        {
            var strike = Combat.Blow(m.Attack, Hero.Defense, _rng);
            if (strike.Result == HitResult.Miss)
            {
                Say($"The {m.Name} misses.");
                continue;
            }
            Hero.Hp -= strike.Damage;
            Emit(GameEvent.Hurt);
            Say($"The {m.Name} hits you. -{strike.Damage}");
            if (!Hero.Alive)
            {
                Die($"were slain by {Article(m.Name)}");
                return;
            }
        }
        UpdateChances();
    }

    private void Slay(Monster m)
    {
        Kills++;
        Emit(GameEvent.Kill);
        Say($"The {m.Name} is slain! +{m.Xp} XP");
        Hero.Gold += m.Gold;
        if (m.Type.Kind == MonsterKind.Goblin && Quest.Kind == QuestKind.SlayGoblins)
        {
            Quest.GoblinsSlain++;
            Say($"Goblins slain: {Math.Min(Quest.GoblinsSlain, Quest.GoblinsToSlay)}/{Quest.GoblinsToSlay}");
        }
        int levels = Hero.GainXp(m.Xp);
        if (levels > 0)
        {
            Emit(GameEvent.LevelUp);
            Say($"You reach level {Hero.Level}!");
        }
        // Monsters sometimes carry food.
        if (_rng.Chance(0.12))
        {
            int food = _rng.Range(2, 4);
            Hero.Food = Math.Min(Hero.MaxFood, Hero.Food + food);
            Say($"It carried rations. +{food} food");
        }
        if (m.Champion && Quest.RollSword(World.Distance(Hero.X, Hero.Y), _rng)) FindSword();
    }

    private void WinFight()
    {
        var state = StateAt(Hero.X, Hero.Y);
        int gold = Foes.Sum(m => m.Gold);
        if (gold > 0)
        {
            Emit(GameEvent.Gold);
            Say($"You pick up {gold} gold.");
        }
        state.Cleared = true;
        state.Monsters = null;
        Foes = [];
        Mode = Mode.Explore;
        if (Quest.Done) return;
        if (Quest.Kind == QuestKind.SlayGoblins && Quest.GoblinsSlain >= Quest.GoblinsToSlay)
        {
            Win("The goblins are broken and flee the keep.");
            return;
        }
        Explore(Hero.X, Hero.Y, PlanAt(Hero.X, Hero.Y), state);
    }

    private void Explore(int x, int y, RoomPlan plan, RoomState state)
    {
        Mode = Mode.Explore;
        switch (plan.Kind)
        {
            case RoomKind.Entrance:
                if (Turns > 0) Say("The entrance. Daylight behind you.");
                break;
            case RoomKind.Food when !state.Used:
                state.Used = true;
                int food = Math.Min(plan.Food, Hero.MaxFood - Hero.Food);
                Hero.Food += food;
                Emit(GameEvent.Food);
                Say(food > 0 ? $"You find provisions. +{food} food" : "Food here, but your pack is full.");
                break;
            case RoomKind.Treasure when !state.Used:
                state.Used = true;
                OpenChest(plan);
                break;
            case RoomKind.Shrine:
                if (state.Used)
                {
                    Say("The shrine is silent now.");
                    break;
                }
                state.Used = true;
                Hero.Hp = Hero.MaxHp;
                Emit(GameEvent.Heal);
                Say("A shrine! Its light heals you.");
                break;
            case RoomKind.Merchant:
                Mode = Mode.Merchant;
                Offers = MakeOffers();
                Emit(GameEvent.Merchant);
                Say("\"Welcome, traveller! Gold for goods.\"");
                break;
            case RoomKind.Clue:
                Emit(GameEvent.Clue);
                LastClue = Quest.Clue(x, y);
                Say(LastClue);
                break;
            case RoomKind.Goal:
                Win(Quest.Kind == QuestKind.RescuePrincess
                    ? "You free the princess and lead her home."
                    : "The Fire Dragon is dead. The keep is quiet.");
                break;
        }
    }

    private void OpenChest(RoomPlan plan)
    {
        Emit(GameEvent.Gold);
        Hero.Gold += plan.Gold;
        Say($"A chest! {plan.Gold} gold.");
        if (plan.Gear is { } gear)
        {
            var current = gear.Kind == ItemKind.Weapon ? Hero.Weapon : Hero.Armor;
            if (gear.Power > current.Power)
            {
                if (gear.Kind == ItemKind.Weapon) Hero.Weapon = gear;
                else Hero.Armor = gear;
                Emit(GameEvent.Item);
                Say($"Inside lies a {gear.Name}! You take it.");
            }
            else
            {
                Hero.Gold += gear.Price / 4;
                Say($"A {gear.Name}, no better than yours. Sold for {gear.Price / 4}.");
            }
        }
        if (_rng.Chance(0.3))
        {
            Hero.Potions++;
            Emit(GameEvent.Item);
            Say("And a healing potion!");
        }
        if (plan.GoldenSwordChance && Quest.RollSword(plan.Distance, _rng)) FindSword();
    }

    private void FindSword()
    {
        Hero.Weapon = Content.GoldenSword;
        Emit(GameEvent.Item);
        Say("It shines like the sun... THE GOLDEN SWORD!");
        Win("You hold the Golden Sword.");
    }

    private List<Offer> MakeOffers()
    {
        var offers = new List<Offer>
        {
            new(OfferKind.Ration, $"Rations (+{Content.RationFood} food)", Content.RationPrice),
            new(OfferKind.Potion, "Healing potion", Content.PotionPrice),
        };
        int d = World.Distance(Hero.X, Hero.Y);
        var weapon = Content.Weapons.FirstOrDefault(w => w.Power > Hero.Weapon.Power && w.MinDistance <= d + 6 && w.Price > 0);
        if (weapon is not null && Hero.Weapon != Content.GoldenSword) offers.Add(new(OfferKind.Weapon, weapon.Name, weapon.Price, weapon));
        var armor = Content.Armors.FirstOrDefault(a => a.Power > Hero.Armor.Power && a.MinDistance <= d + 6 && a.Price > 0);
        if (armor is not null) offers.Add(new(OfferKind.Armor, armor.Name, armor.Price, armor));
        return offers;
    }

    // -------------------------------------------------------------- endings

    private void Win(string how)
    {
        Quest.Done = true;
        Mode = Mode.Victory;
        Ending = how;
        Emit(GameEvent.Victory);
        Say("QUEST COMPLETE!");
    }

    private void Die(string how)
    {
        Hero.Hp = 0;
        Mode = Mode.Dead;
        Ending = $"You {how}.";
        Foes = [];
        Emit(GameEvent.Death);
        Say("You have died.");
    }

    private void Emit(GameEvent e) => _events.Add(e);

    private static string Article(string name) => ("AEIOU".Contains(name[0]) ? "an " : "a ") + name;

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private void Say(string text)
    {
        Log.Add(text);
        if (Log.Count > MaxLog) Log.RemoveAt(0);
    }
}
