using System.Runtime.InteropServices;
using System.Text;
using RaidFight.Bridge;
using RaidFight.Sim;

namespace Tests;

[Collection("one open guild")] // the bridge has only one
public class OwnTests
{
    private static Dictionary<string, int> Gifts(int rotation = 4, int footwork = 4, int awareness = 0, int discipline = 0, int composure = 0) =>
        new() { ["rotation"] = rotation, ["footwork"] = footwork, ["awareness"] = awareness, ["discipline"] = discipline, ["composure"] = composure };

    private static Guild With(out Member own, string cls = "ranger", string trait = "sharp", int outfit = 1)
    {
        Guild g = Guild.FoundFive("T", 5);
        Assert.True(g.MakeOwn(" mira ", cls, trait, outfit, Gifts()));
        own = g.Own!;
        return g;
    }

    [Fact]
    public void DraftSurvivesReloadAndTheChildKeepsTheChosenFive()
    {
        HashSet<string> lineups = [];
        for (int seed = 0; seed < 12; seed++)
        {
            Guild g = Guild.FoundFive("Draft", seed);
            Assert.True(g.Draft(0));
            Assert.Equal(new[] { 2, 2, 3, 3 }, Enum.GetValues<Role>().Select(role => g.Members.Count(m => m.Role == role)));
            Assert.Equal(10, g.Members.Select(m => m.Id).Distinct().Count());
            string[] ids = [.. g.Members.Select(m => m.Id)];
            lineups.Add(string.Join(",", ids));
            g = Guild.Load(g.Save());
            Assert.Equal(ids, g.Members.Select(m => m.Id));
            Assert.False(g.Draft(0));
            Assert.False(g.Draft(31));
            Assert.False(g.Draft(1 | 4 | 16 | 32));
            Assert.False(g.MakeOwn("Qyra", "ranger", "sharp", 8, Gifts()));
            int picks = 1 | 4 | (seed % 2 == 0 ? 112 : 896);
            Assert.True(g.Draft(picks));
            Assert.False(g.Draft(picks));
            g = Guild.Load(g.Save());
            Assert.True(g.MakeOwn("Qyra", "ranger", "sharp", 8, Gifts()));
            Assert.Equal(ids.Where((_, i) => (picks & (1 << i)) != 0), g.Party.Select(m => m.Id));
            Assert.False(g.Own!.InParty);
            Assert.Equal("", g.Warning);
            Assert.All(g.Shelf, item => Assert.NotEmpty(g.Wanting(item)));
        }
        Assert.True(lineups.Count > 1);
    }

    [Fact]
    public void TheFirstPartyHasFiveJobsAndTheShopFitsThem()
    {
        for (int seed = 0; seed < 24; seed++)
        {
            Guild g = Guild.FoundFive("Test", seed);
            Assert.True(g.MakeOwn("Mira", "ranger", "sharp", 1, Gifts(), beforeRecruits: true));
            Assert.Equal(5, g.Party.Count());
            Assert.Equal("", g.Warning);
            Assert.Same(g.Own, g.Members.Last());
            Assert.False(g.Pick(g.Own!, true));
            Assert.NotEmpty(g.Shelf);
            Assert.All(g.Shelf, i => Assert.NotEmpty(g.Wanting(i)));
            var sub = g.Party.First(m => m.Role == Role.Melee);
            Assert.True(g.Assign(sub, 0));
            Assert.True(g.Assign(g.Own!, 1));
            Assert.Equal("", Guild.Load(g.Save()).Warning);
        }
    }

    [Fact]
    public void TheyJoinWeakOnTheBenchAndTakeNobodysPlace()
    {
        Guild g = With(out Member own);
        Assert.Equal(("Mira", "ranger", "sharp", 1, 0, 1), (own.Name, own.Def.Class, own.Trait, own.Outfit, Guild.TierOf(own.Def), Guild.LevelOf(own)));
        Assert.Equal((6, 11, false, 5), (g.Members.Count, g.MostRaiders, own.InParty, g.Party.Count()));
        Assert.True(Guild.Rating(own.Def) <= g.Members.Min(m => Guild.Rating(m.Def)) + 0.02f, "nobody else is much worse");
        Assert.False(g.MakeOwn("Nora", "ranger", "sharp", 2, Gifts()));
        Assert.False(g.LetGo(own));
        Assert.Contains(own, g.Members);
    }

    [Fact]
    public void NamesAndLooksAreTheirOwn()
    {
        Guild g = Guild.FoundFive("T", 5);
        Assert.Equal("There is a Cruella already.", g.OwnProblem("cruella", "ranger", 1));
        Assert.Equal("Somebody in the guild looks like that already.", g.OwnProblem("Mira", "ranger", g.Find("yolofant")!.Outfit));
        Assert.NotEqual("", g.OwnProblem(" ", "ranger", 1));
        Assert.NotEqual("", g.OwnProblem("Mira the Great", "ranger", 1));
        Assert.NotEqual("", g.OwnProblem("M1ra", "ranger", 1));
        Assert.Equal("", g.OwnProblem("Zoë", "ranger", 1));
        Member stranger = g.Pool[0];
        Assert.Equal("", g.OwnProblem(stranger.Name, "ranger", 1)); // somebody nobody has met makes room
        Assert.True(g.MakeOwn(stranger.Name, "ranger", "sharp", 1, Gifts()));
        Assert.DoesNotContain(g.Pool, m => m.Name == stranger.Name);
    }

    [Fact]
    public void AllPointsHaveToBeSpentAndTraitsHaveToFit()
    {
        Guild g = Guild.FoundFive("T", 5);
        Assert.Throws<ArgumentException>(() => g.MakeOwn("Mira", "ranger", "sharp", 1, Gifts(4, 3)));
        Assert.Throws<ArgumentException>(() => g.MakeOwn("Mira", "ranger", "sharp", 1, Gifts(5, 3)));
        Assert.Throws<ArgumentException>(() => g.MakeOwn("Mira", "wildkeeper", "kick", 1, Gifts())); // healers do not kick
        Assert.Null(g.Own);
        foreach (ClassDef cls in Classes.All) Assert.InRange(Guild.TraitsFor(cls).Length, 4, Trait.All.Length);
    }

    [Fact]
    public void AnyClassCanFight()
    {
        foreach (ClassDef cls in Classes.All)
        {
            Guild g = Guild.FoundFive("T", 5);
            Assert.True(g.MakeOwn("Mira", cls.Id, Guild.TraitsFor(cls)[0].Id, 7, Gifts()));
            Member goes = g.Party.First(m => m.Role == cls.Role || (cls.Role == Role.Melee && m.Role == Role.Ranged));
            g.Pick(goes, false);
            Assert.True(g.Pick(g.Own!, true));
            Fight f = g.Begin(Guild.Ladder[0], 3);
            while (!f.Over && f.Time < 500f) f.Step();
            g.Finish(f);
        }
    }

    [Fact]
    public void FightsMakeThemBetterAndTheBenchDoesNot()
    {
        Guild g = With(out Member own);
        float before = Guild.Rating(own.Def);
        Pull();
        Assert.Equal(before, Guild.Rating(own.Def)); // on the bench
        g.Pick(g.Find("yolofant")!, false);
        g.Pick(own, true);
        Fight left = g.Begin(Guild.Ladder[0], 1);
        g.Finish(left); // walked out
        Assert.InRange(Guild.Rating(own.Def) - before, 0f, 0.0001f);
        for (int i = 0; i < 6; i++) Pull();
        Assert.True(Guild.Rating(own.Def) > before + 0.02f);

        void Pull()
        {
            Fight f = g.Begin(Guild.Ladder[0], 7 + g.Rolls);
            var leader = new Leader(1);
            while (!f.Over && f.Time < 500f) { f.Step(); leader.Lead(f); }
            g.Finish(f);
        }
    }

    [Fact]
    public void TheySurviveSavingAndEvenTheEndOfTheirClass()
    {
        Guild g = With(out Member own);
        Guild back = Guild.Load(g.Save());
        Assert.Equal((own.Name, own.Trait, own.Outfit, 4), (back.Own!.Name, back.Own.Trait, back.Own.Outfit, back.Own.Gifts!["rotation"]));
        Assert.Equal(own.Def.Personality, back.Own.Def.Personality);
        Guild later = Guild.Load(g.Save().Replace("\"Id\":\"own\",\"Name\":\"Mira\",\"Class\":\"ranger\"", "\"Id\":\"own\",\"Name\":\"Mira\",\"Class\":\"gone\""));
        Assert.Equal(("Mira", Role.Ranged), (later.Own!.Name, later.Own.Role));
        Assert.Contains(Classes.All, c => c.Id == later.Own.Def.Class);
        Assert.Null(Guild.Load(Guild.FoundFive("T", 5).Save()).Own); // and a guild without one stays without
    }

    [Fact]
    public unsafe void SeveralGamesDoNotTouchEachOther()
    {
        string folder = Directory.CreateTempSubdirectory("games").FullName, first = Path.Combine(folder, "Guild.json"), second = Path.Combine(folder, "Guild 2.json");
        delegate* unmanaged[Cdecl]<byte*, int> open = &Exports.GuildOpen;
        delegate* unmanaged[Cdecl]<byte*, RfSave*, int> peek = &Exports.GuildPeek;
        try
        {
            Guild old = Guild.FoundFive("Old", 5);
            old.Gold = 1234;
            File.WriteAllText(first, old.Save());
            RfSave has;
            fixed (byte* a = Text(first), b = Text(second))
            {
                Assert.Equal(1, open(a));
                string before = File.ReadAllText(first);
                Assert.Equal((0, 1), (open(b), peek(a, &has))); // a new one, and the old one can still be looked at
                Assert.Equal((1234, 5, 1, 0, 0), (has.Gold, has.Raiders, has.Level, has.Bosses, has.Own));
                Assert.Equal((before, 1, Prices.Start), (File.ReadAllText(first), peek(b, &has), has.Gold));
                File.WriteAllText(second, "{ broken");
                Assert.Equal((0, "{ broken"), (peek(b, &has), File.ReadAllText(second))); // looking does not move it away
                Assert.Equal(1, open(a));
                Assert.Equal(before, File.ReadAllText(first));
            }
        }
        finally { Directory.Delete(folder, true); }

        static byte[] Text(string s) => [.. Encoding.UTF8.GetBytes(s), 0];
    }

    [Fact]
    public unsafe void PreviewShowsEveryClassBeforeJoining()
    {
        delegate* unmanaged[Cdecl]<byte*, byte*, RfSkill*, int, int> skills = &Exports.GuildOwnSkills;
        delegate* unmanaged[Cdecl]<byte*, byte*, RfPick*, int, int> talents = &Exports.GuildOwnTalents;
        var spells = stackalloc RfSkill[32];
        var picks = stackalloc RfPick[32];
        foreach (ClassDef cls in Classes.All)
        {
            string trait = Guild.TraitsFor(cls)[0].Id;
            Member child = Guild.Newborn(cls, "", trait, new());
            fixed (byte* id = Encoding.UTF8.GetBytes(cls.Id + "\0"), chosen = Encoding.UTF8.GetBytes(trait + "\0"))
            {
                int count = skills(id, chosen, spells, 32);
                Assert.Equal(Guild.Kit(child).Count() + (cls.Role == Role.Healer ? 0 : 1), count);
                if (cls.Role != Role.Healer) Assert.Equal((0, 0), (spells[count - 1].CanTrain, spells[count - 1].MostRanks));
                for (int i = 0; i < count; i++) Assert.True(spells[i].Text != 0 && spells[i].Rank == 0);
                int n = talents(id, chosen, picks, 32);
                Assert.Equal(cls.Tree.Sum(row => row.Length), n);
                for (int i = 0; i < n; i++) Assert.Equal(Prices.RowsOpenAt(cls.Tree.Length)[picks[i].Row], picks[i].OpensAt);
            }
        }
    }

    [Fact]
    public unsafe void TheScreenCanMakeThem()
    {
        string path = Path.Combine(Path.GetTempPath(), $"own_{Guid.NewGuid():n}.json");
        delegate* unmanaged[Cdecl]<byte*, int> open = &Exports.GuildOpen, dismiss = &Exports.GuildDismiss;
        delegate* unmanaged[Cdecl]<RfTown*, int> town = &Exports.GuildTown;
        delegate* unmanaged[Cdecl]<byte*, RfTalent*, int, int> traits = &Exports.GuildOwnTraits;
        delegate* unmanaged[Cdecl]<byte*, int*, RfStat*, int, int> stats = &Exports.GuildOwnStats;
        delegate* unmanaged[Cdecl]<byte*, byte*, int, int> problem = &Exports.GuildOwnProblem;
        delegate* unmanaged[Cdecl]<byte*, byte*, byte*, int, int*, int> make = &Exports.GuildOwnMake;
        delegate* unmanaged[Cdecl]<RfMember*, int, int> members = &Exports.GuildMembers;
        try
        {
            RfTown t; var s = stackalloc RfStat[5]; var c = stackalloc RfTalent[8]; var m = stackalloc RfMember[8];
            int* none = stackalloc int[5] { 0, 0, 0, 0, 0 }, all = stackalloc int[5] { 3, 0, 1, 0, 4 };
            fixed (byte* file = Text(path), cls = Text("ranger"), name = Text("Zoë"), taken = Text("Cruella"), trait = Text("feet"), id = Text("own"))
            {
                Assert.Equal((0, 0, 1), (open(file), town(&t), t.CanMakeOwn));
                Assert.Equal((8, 5, 5), (traits(cls, c, 8), stats(cls, none, s, 5), stats(cls, all, s, 5)));
                Assert.Equal((0, -1), (problem(name, cls, 1), make(name, cls, trait, 1, none)));
                Assert.True(problem(taken, cls, 1) > 0 && make(taken, cls, trait, 1, all) == 0);
                Assert.Equal((1, 6, 1, 0), (make(name, cls, trait, 1, all), members(m, 8), m[5].Own, m[0].Own));
                Assert.Equal((45, 30, 0, 0), (m[5].Rotation, m[5].Footwork, dismiss(id), town(&t)));
                Assert.Equal((0, 11), (t.CanMakeOwn, t.MostRaiders));
            }
        }
        finally { File.Delete(path); }

        static byte[] Text(string s) => [.. Encoding.UTF8.GetBytes(s), 0];
    }
}
