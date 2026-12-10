namespace Questfall.Core;

public enum HitResult
{
    Miss,
    Hit,
    Critical,
}

public readonly record struct Strike(HitResult Result, int Damage);

public static class Combat
{
    public const double MissChance = 0.1;
    public const double CriticalChance = 0.08;

    /// <summary>One blow: attack plus up to half again, minus defense; at least 1 if it lands.</summary>
    public static Strike Blow(int attack, int defense, Rng rng)
    {
        if (rng.Chance(MissChance)) return new Strike(HitResult.Miss, 0);
        int roll = attack + rng.Range(0, Math.Max(1, attack / 2));
        int damage = Math.Max(1, roll - defense);
        if (rng.Chance(CriticalChance)) return new Strike(HitResult.Critical, damage * 2);
        return new Strike(HitResult.Hit, damage);
    }

    /// <summary>Chance to escape: better against fewer and weaker monsters.</summary>
    public static double FleeChance(Hero hero, IReadOnlyList<Monster> monsters)
    {
        var alive = monsters.Where(m => m.Alive).ToList();
        if (alive.Count == 0) return 1;
        int strongest = alive.Max(m => m.Level);
        double p = 0.6 + 0.06 * (hero.Level - strongest) - 0.08 * (alive.Count - 1);
        if (alive.Any(m => m.Type.Boss)) p -= 0.2;
        return Math.Clamp(p, 0.15, 0.9);
    }

    /// <summary>
    /// Chance to win, found by fighting the battle many times in the head:
    /// the hero strikes the first monster standing, then each monster strikes back.
    /// </summary>
    public static double WinChance(Hero hero, IReadOnlyList<Monster> monsters, ulong seed, int trials = 400)
    {
        var rng = new Rng(seed);
        int wins = 0;
        for (int t = 0; t < trials; t++)
        {
            int hp = hero.Hp;
            var hps = monsters.Select(m => m.Hp).ToArray();
            for (int round = 0; round < 200 && hp > 0; round++)
            {
                int target = Array.FindIndex(hps, h => h > 0);
                if (target < 0) break;
                hps[target] -= Blow(hero.Attack, monsters[target].Defense, rng).Damage;
                for (int i = 0; i < hps.Length; i++)
                {
                    if (hps[i] > 0) hp -= Blow(monsters[i].Attack, hero.Defense, rng).Damage;
                }
            }
            if (hp > 0 && hps.All(h => h <= 0)) wins++;
        }
        return (double)wins / trials;
    }
}
