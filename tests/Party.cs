using RaidFight.Sim;

namespace Tests;

/// <summary>Raiders of the guild as a stage expects them: that level, points and talents spent, and most slots filled with what the stage before gives.</summary>
public static class Party
{
    /// <summary>These people of the guild against this boss, whether or not he is open to them yet.</summary>
    public static Fight Pull(this Guild g, EncounterDef boss) => new(g.Seed * 1009 + g.Rolls, boss, g.Members.Select(m => m.ForTheFight()));

    private static readonly Quirk[] Rare = [Quirk.CheatDeath, Quirk.Vampiric, Quirk.Unshaken, Quirk.QuickKick, Quirk.KillRush, Quirk.HealingDefense, Quirk.Fleet, Quirk.QuickDefense];

    /// <param name="level">Of everybody.</param>
    /// <param name="gear">The stage their gear comes from, in four of five slots. 0 for none.</param>
    public static RaiderDef[] Of(IEnumerable<RaiderDef> who, int level, int gear, int seed, int trained = 0) => [.. who.Select((r, i) =>
    {
        var rng = new Random(seed * 101 + i);
        ClassDef cls = Classes.Get(r.Class);
        string[] talents = [.. cls.Tree.Take(Prices.RowsOpenAt(cls.Tree.Length).Count(at => level >= at)).Select(row => row[rng.Next(row.Length)].Id)];
        var ranks = new Dictionary<string, int>();
        SpellDef[] kit = [.. Talents.Apply(cls, talents).Kit.Where(Skills.CanTrain)];
        for (int point = 1; point < level + trained && kit.Any(s => ranks.GetValueOrDefault(s.Id) < Skills.MostRanks);)
        {
            SpellDef s = kit[rng.Next(kit.Length)];
            if (ranks.GetValueOrDefault(s.Id) >= Skills.MostRanks) continue;
            ranks[s.Id] = ranks.GetValueOrDefault(s.Id) + 1;
            point++;
        }
        Item[] worn = Worn(r, gear, rng);
        return r with
        {
            Morale = 0.6f, Talents = talents, Ranks = ranks, Power = Loot.Power(worn) + Prices.Growth(Prices.XpAt(level)), Stats = Loot.Bonuses(worn),
            Vitality = 1f + worn.Sum(i => i.Armour) * 0.01f + Prices.Growth(Prices.XpAt(level)),
        };
    })];

    /// <summary>What bosses of that stage really carry, as it falls, on four of the five slots. No trinkets, so no reflexes either.</summary>
    public static Item[] Worn(RaiderDef r, int stage, Random rng)
    {
        if (stage == 0) return [];
        string[] bosses = Stages.All.First(s => s.Number == stage).Bosses.Select(b => b.Id).ToArray();
        var worn = new Dictionary<Slot, Item>();
        while (worn.Count < 4)
            foreach (Item i in Loot.Drop(Encounters.Get(bosses[rng.Next(bosses.Length)]), [Classes.Get(r.Class).Wears], rng))
                if (i.Slot != Slot.Trinket) worn.TryAdd(i.Slot, i);
        return [.. worn.Values];
    }

    /// <summary>The familiar five.</summary>
    public static RaiderDef[] Five(int level, int gear, int seed = 0) => Of(Roster.Starting, level, gear, seed);

    /// <summary>Five who found each other: one tank, one healer, and three others of any class.</summary>
    public static RaiderDef[] AnyFive(int level, int gear, int seed) => Of(Mixed(5, seed), level, gear, seed);

    /// <summary>As a guild goes on its first raids: two tanks, two healers, six for damage, people who have learned to play and trained by then, and two rare items.</summary>
    public static RaiderDef[] Ten(int level, int gear, int seed)
    {
        var rng = new Random(seed * 13 + 5);
        var taken = new HashSet<string>();
        float Around(float middle) => Math.Clamp(middle + (rng.NextSingle() - 0.5f) * 0.2f, 0f, 1f);
        float grown = 0.025f * Math.Clamp(level - 6, 0, 4); // better people come along
        Role[] jobs = [Role.Tank, Role.Tank, Role.Healer, Role.Healer, .. Enumerable.Range(0, 6).Select(_ => rng.Next(2) == 0 ? Role.Melee : Role.Ranged)];
        return [.. Of(jobs.Select(job => Roster.Stranger(rng, job, 0f, taken)), level, gear, seed, trained: gear == 0 ? 0 : 3).Select(r => r with
        {
            Personality = new(Around(0.58f + grown), Around(0.5f), Around(0.6f), Around(0.64f + grown)) { Rotation = Around(0.55f + grown), Footwork = Around(0.52f + grown) },
            Morale = 0.8f, Boons = gear == 0 ? Quirk.None : Rare[rng.Next(Rare.Length)] | Rare[rng.Next(Rare.Length)],
        })];
    }

    private static IEnumerable<RaiderDef> Mixed(int size, int seed)
    {
        var rng = new Random(seed * 13 + 5);
        return Roster.Generate(seed, size).Select(r =>
        {
            ClassDef[] fit = [.. Classes.All.Where(c => c.Role == r.Role || (c.Role is Role.Melee or Role.Ranged && r.Role is Role.Melee or Role.Ranged))];
            ClassDef cls = fit[rng.Next(fit.Length)];
            return r with { Class = cls.Id, Role = cls.Role, MaxHp = cls.MaxHp };
        });
    }

    /// <summary>As the stage of this boss expects them.</summary>
    public static RaiderDef[] For(EncounterDef boss, int seed)
    {
        int stage = Stages.Of(boss);
        return stage > 5 ? Ten(stage, stage - 1, seed) : AnyFive(stage, stage - 1, seed);
    }
}
