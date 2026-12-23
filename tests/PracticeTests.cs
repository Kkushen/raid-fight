using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using RaidFight.Bridge;
using RaidFight.Sim;

namespace Tests;

public class PracticeTests
{
    public static IEnumerable<object[]> EveryClass => Classes.All.Select(c => new object[] { c.Id });

    /// <summary>Every class with every talent that teaches something, so that new classes are looked at without anybody writing a test.</summary>
    [Theory, MemberData(nameof(EveryClass))]
    public void EverySpellCanBeWatchedOnItsOwn(string cls)
    {
        string[] talents = Classes.Get(cls).Tree.Select(row => (row.FirstOrDefault(t => t.Perks.Any(p => p is Learn)) ?? row[0]).Id).ToArray();
        foreach (int targets in new[] { 1, 5 })
        {
            Fight f = Practice.Begin(cls, talents, targets, 3);
            Raider hero = f.Raiders[0];
            for (int i = 0; i < hero.Kit.Count; i++)
            {
                f.Perform(i);
                int done = 0;
                for (float until = f.Time + 9f; f.Time < until;)
                {
                    f.Step();
                    done += f.Events.Count(e => e.Kind == EventKind.CastDone && e.SourceId == hero.Id);
                    Assert.All(f.Events.Where(e => e.Kind == EventKind.CastDone && e.SourceId == hero.Id), e => Assert.Equal(hero.Kit[i].Id, e.Text));
                }
                Assert.True(done == 1, $"{hero.Kit[i].Name} was cast {done} times");
            }
        }
    }

    [Theory, MemberData(nameof(EveryClass))]
    public void DummiesTakeEverythingAndNeverHitBack(string cls)
    {
        Fight f = Practice.Begin(cls, [], 3, 1);
        f.Rotates = true;
        while (f.Time < 400f)
        {
            f.Step();
            Assert.DoesNotContain(f.Events, e => e.Kind == EventKind.Swing);
        }
        Assert.False(f.Over);
        Assert.Equal(f.Raiders[0].MaxHp, f.Raiders[0].Hp);
        Assert.All(f.Enemies, e => Assert.True(e.Alive));
        Assert.All(f.Raiders, r => Assert.True(r.Alive));
    }

    [Fact]
    public void DefenceInterruptAndTauntCanBeWatchedAndRepeated()
    {
        Fight f = Practice.Begin("dawnguard", [], 1, 1);
        int kit = f.Raiders[0].Kit.Count;
        EventKind[] expected = [EventKind.Defensive, EventKind.Interrupted, EventKind.Taunt];
        for (int i = 0; i < 3; i++)
        {
            f.Perform(kit + i, again: true);
            int seen = 0;
            for (float until = f.Time + 8f; f.Time < until;) { f.Step(); seen += f.Events.Count(e => e.Kind == expected[i]); }
            Assert.InRange(seen, 3, 6);
        }
        Assert.Throws<ArgumentException>(() => f.Perform(kit + 3));
        Assert.Throws<InvalidOperationException>(() => new Fight(1, Roster.Starting).Perform(0));
    }

    [Fact]
    public void MeasurementsAreRepeatableAndAddUp()
    {
        foreach (ClassDef cls in Classes.All)
        {
            Measurement one = Practice.Measure(cls.Id, [], 1), again = Practice.Measure(cls.Id, [], 1), many = Practice.Measure(cls.Id, [], 5);
            Assert.Equal((one.Damage, one.Healing), (again.Damage, again.Healing));
            Assert.Equal(one.Damage + one.Healing, one.Parts.Sum(p => p.Amount), 0.3f);
            if (cls.Role == Role.Healer) Assert.True(many.Healing > one.Healing && one.Healing > 1f, cls.Name);
            else Assert.True(many.Damage >= one.Damage * 0.98f && one.Damage > 1f, cls.Name); // some need a talent to hit more than one
        }
    }

    [Theory]
    [InlineData(typeof(RfClass)), InlineData(typeof(RfTalent)), InlineData(typeof(RfAction)), InlineData(typeof(RfMeasured))]
    public void TheHeaderDescribesTheSameStructs(Type type)
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "bridge"))) dir = Path.GetDirectoryName(dir)!;
        string body = Regex.Match(File.ReadAllText(Path.Combine(dir, "bridge", "PracticeRules.h")), $@"typedef struct {type.Name} \{{(.*?)\}} {type.Name};").Groups[1].Value;
        var inHeader = Regex.Matches(body, @"(int32_t|float)\s+([^;]+);").SelectMany(m => m.Groups[2].Value.Split(',').Select(n => $"{m.Groups[1].Value} {n.Trim()}"));
        Assert.Equal(type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(Said), inHeader);

        static string Said(FieldInfo f)
        {
            var many = f.GetCustomAttribute<System.Runtime.CompilerServices.FixedBufferAttribute>();
            return $"{((many?.ElementType ?? f.FieldType) == typeof(int) ? "int32_t" : "float")} {f.Name}{(many is null ? "" : $"[{many.Length}]")}";
        }
    }

    [Fact]
    public unsafe void PracticeWorksThroughTheBridge()
    {
        delegate* unmanaged[Cdecl]<byte*, byte*, int, int, int> begin = &Exports.BeginPractice;
        delegate* unmanaged[Cdecl]<int, RfAction*, int, int> actions = &Exports.Actions;
        delegate* unmanaged[Cdecl]<int, int, int, int> perform = &Exports.Perform;
        delegate* unmanaged[Cdecl]<byte*, byte*, int, RfMeasured*, int> measure = &Exports.Measure;
        delegate* unmanaged[Cdecl]<int, int> end = &Exports.End;
        fixed (byte* cls = Encoding.UTF8.GetBytes("shadowblade\0"), talents = Encoding.UTF8.GetBytes("shadowblade_knives,shadowblade_long\0"), wrong = Encoding.UTF8.GetBytes("ranger_mark\0"))
        {
            int h = begin(cls, talents, 3, 1);
            Assert.True(h > 0);
            RfAction* room = stackalloc RfAction[16];
            Assert.Equal(7, actions(h, room, 16)); // five spells, defence, interrupt
            Assert.Equal((0, -1), (perform(h, 6, 0), perform(h, 7, 0)));
            Assert.Equal(0, end(h));
            Assert.Equal(-1, begin(cls, wrong, 1, 1));
            RfMeasured found;
            Assert.Equal(0, measure(cls, talents, 5, &found));
            Assert.Equal(Practice.Measure("shadowblade", ["shadowblade_knives", "shadowblade_long"], 5).Damage, found.Damage);
            Assert.InRange(found.Count, 4, 12);
        }
    }
}
