using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using RaidFight.Bridge;
using RaidFight.Sim;

namespace Tests;

/// <summary>Calls the rules the way Unreal does: through C function pointers and plain structs.</summary>
public unsafe class BridgeTests
{
    private static readonly delegate* unmanaged[Cdecl]<byte*, int, int, int, int, int> Start = &Exports.Start;
    private static readonly delegate* unmanaged[Cdecl]<int, int, int> Step = &Exports.Step;
    private static readonly delegate* unmanaged[Cdecl]<int, RfState*, int> State = &Exports.State;
    private static readonly delegate* unmanaged[Cdecl]<int, RfUnit*, int, int> Units = &Exports.Units;
    private static readonly delegate* unmanaged[Cdecl]<int, RfZone*, int, int> Zones = &Exports.Zones;
    private static readonly delegate* unmanaged[Cdecl]<int, RfEvent*, int, int> Events = &Exports.Events;
    private static readonly delegate* unmanaged[Cdecl]<int, byte*, int, float, float, byte*, int> Give = &Exports.Order;
    private static readonly delegate* unmanaged[Cdecl]<int, byte*, int, int> Text = &Exports.Text;
    private static readonly delegate* unmanaged[Cdecl]<byte*, int, int> Error = &Exports.Error;
    private static readonly delegate* unmanaged[Cdecl]<int, int> End = &Exports.End;

    private static int Begin(string boss, int size, int seed, int difficulty = 0)
    {
        fixed (byte* b = Encoding.UTF8.GetBytes(boss + "\0")) return Start(b, difficulty, size, seed, 0);
    }

    private static string Say(int number)
    {
        byte* room = stackalloc byte[256];
        int n = Text(number, room, 256);
        Assert.InRange(n, 0, 255);
        return Encoding.UTF8.GetString(room, n);
    }

    [Theory]
    [InlineData("morvane", 5), InlineData("ysolde", 10), InlineData("gravemaw", 20), InlineData("voltharax", 40)]
    public void AFightThroughTheBridgeIsTheSameFight(string boss, int size)
    {
        int h = Begin(boss, size, 7);
        Assert.True(h > 0);
        var direct = new Fight(7, Encounters.Get(boss), size == 5 ? Roster.Starting : Roster.Generate(7, size));
        var leader = new Leader(7);
        var units = new RfUnit[128];
        var zones = new RfZone[256];
        var events = new RfEvent[4096];
        fixed (RfUnit* u = units) fixed (RfZone* z = zones) fixed (RfEvent* e = events)
            while (!direct.Over)
            {
                direct.Step();
                leader.Lead(direct);
                Assert.Equal(1, Step(h, 1));
                RfState s;
                Assert.Equal(0, State(h, &s));
                Assert.Equal((direct.Time, direct.Over, direct.Won), (s.Time, s.Over == 1, s.Won == 1));
                Assert.Equal(s.Units, Units(h, u, 128));
                Assert.Equal(s.Zones, Zones(h, z, 256));
                Assert.Equal(s.Events, Events(h, e, 4096));
                for (int i = 0; i < direct.Raiders.Count; i++) Assert.Equal((direct.Raiders[i].Hp, direct.Raiders[i].Pos.X, direct.Raiders[i].Pos.Y), (u[i].Hp, u[i].X, u[i].Y));
                for (int i = 0; i < direct.Raiders.Count; i++) Assert.Equal((direct.Raiders[i].Stress, direct.Raiders[i].InterruptReadyAt, direct.Raiders[i].DamageDone), (u[i].Stress, u[i].InterruptAt, u[i].DamageDone));
                for (int i = 0; i < direct.Hazards.Count; i++) Assert.Equal((direct.Hazards[i].Id, direct.Hazards[i].Radius), (z[i].Id, z[i].Radius));
                for (int i = 0; i < direct.Events.Count; i++) Assert.Equal(((int)direct.Events[i].Kind, direct.Events[i].Amount), (e[i].Kind, e[i].Amount));
            }
        Assert.Equal(direct.Raiders[0].Name, Say(units[0].Name));
        Assert.Equal(direct.Boss.Def.Id, Say(units[size].Kind));
        Assert.Equal(0, Step(h, 1)); // over is over
        Assert.Equal(0, End(h));
    }

    [Fact]
    public void TheLogArrives()
    {
        delegate* unmanaged[Cdecl]<int, int, byte*, int, float, float, RfSum*, int, int> sums = &Exports.Sums;
        delegate* unmanaged[Cdecl]<int, int, byte*, float*, int, int> flow = &Exports.Flow;
        delegate* unmanaged[Cdecl]<int, RfMeter*, int, int> meters = &Exports.Meters;
        int h = Begin("morvane", 10, 3);
        for (int i = 0; i < 600; i++) Step(h, 1);
        var all = new RfMeter[10];
        var some = new RfSum[64];
        var seconds = new float[600];
        fixed (RfMeter* m = all) fixed (RfSum* s = some) fixed (float* f = seconds)
        {
            Assert.Equal(10, meters(h, m, 10));
            Assert.InRange(sums(h, 0, null, 0, 0, 1e9f, s, 64), 1, 10);
            RfMeter best = all.MaxBy(x => x.Damage);
            Assert.Equal((best.Unit, best.Damage), (s[0].Key, s[0].Amount), new Near());
            fixed (byte* who = Encoding.UTF8.GetBytes(Say(best.Unit) + "\0"))
            {
                int n = sums(h, 0, who, 1, 0, 1e9f, s, 64);
                Assert.InRange(n, 2, 64);
                Assert.Equal(best.Damage, some.Take(n).Sum(x => x.Amount), 0.5f);
                Assert.Equal(1, sums(h, 0, who, 1, 0, 1e9f, s, 1)); // never writes past the room it was given
                n = flow(h, 0, who, f, 600);
                Assert.InRange(n, 25, 31);
                Assert.Equal(best.Damage, seconds.Take(n).Sum(), 0.5f);
            }
            Assert.Equal(-1, sums(h, 9, null, 0, 0, 1, s, 64));
        }
        End(h);
    }

    private sealed class Near : IEqualityComparer<(int, float)>
    {
        public bool Equals((int, float) a, (int, float) b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 0.5f;
        public int GetHashCode((int, float) a) => a.Item1;
    }

    [Fact]
    public void OrdersArrive()
    {
        int h = Begin("morvane", 10, 3);
        for (int i = 0; i < 40; i++) Step(h, 0);
        fixed (byte* who = "*\0"u8) Assert.Equal(0, Give(h, who, (int)OrderKind.Spread, 0, 0, null));
        bool followed = false;
        var events = new RfEvent[512];
        fixed (RfEvent* e = events)
            for (int i = 0; i < 100; i++)
            {
                Step(h, 0);
                int n = Events(h, e, 512);
                for (int k = 0; k < n; k++) followed |= e[k].Kind == (int)EventKind.OrderFollowed && Say(e[k].Text) == nameof(OrderKind.Spread);
            }
        Assert.True(followed);
        End(h);
    }

    [Fact]
    public void MistakesAreAnsweredNotThrown()
    {
        byte* room = stackalloc byte[200];
        Assert.Equal(-1, Begin("nobody", 5, 1));
        Assert.Contains("nobody", Encoding.UTF8.GetString(room, Error(room, 200)));
        Assert.Equal(-1, Begin("morvane", 7, 1));
        Assert.Equal(-1, Begin("morvane", 5, 1, difficulty: 9));
        Assert.Equal(-1, Step(99999, 0));
        Assert.Equal(-1, Text(1 << 30, room, 200));
        int h = Begin("morvane", 5, 1);
        fixed (byte* who = "*\0"u8) Assert.Equal(-1, Give(h, who, 99, 0, 0, null));
        RfUnit two;
        Assert.Equal(1, Units(h, &two, 1)); // never writes past the room it was given
        Assert.Equal(0, End(h));
        Assert.Equal(-1, End(h));
    }

    [Theory]
    [InlineData(typeof(RfState)), InlineData(typeof(RfUnit)), InlineData(typeof(RfZone)), InlineData(typeof(RfEvent)), InlineData(typeof(RfTimer)), InlineData(typeof(RfPerson)), InlineData(typeof(RfAura)), InlineData(typeof(RfMeter)), InlineData(typeof(RfSum)), InlineData(typeof(RfHit)), InlineData(typeof(RfBoss)), InlineData(typeof(RfMove))]
    public void TheHeaderDescribesTheSameStructs(Type type)
    {
        string header = Source("bridge", "RaidRules.h");
        string body = Regex.Match(header, $@"typedef struct {type.Name} \{{(.*?)\}} {type.Name};", RegexOptions.Singleline).Groups[1].Value;
        var inHeader = Regex.Matches(body, @"(int32_t|float)\s+([^;]+);").SelectMany(m => m.Groups[2].Value.Split(',').Select(n => $"{m.Groups[1].Value} {n.Trim()}"));
        var inCode = type.GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => $"{(f.FieldType == typeof(int) ? "int32_t" : "float")} {f.Name}");
        Assert.Equal(inCode, inHeader);
    }

    [Fact]
    public void UnrealCountsTheEventsTheSameWay()
    {
        string code = Source("unreal", "Source", "Raid", "Private", "Rules.h");
        string body = Regex.Match(code, @"enum class EHappening : int32\s*\{(.*?)\}", RegexOptions.Singleline).Groups[1].Value;
        Assert.Equal(Enum.GetNames<EventKind>(), body.Split(',').Select(n => n.Trim()));
        Assert.Equal(Enum.GetNames<OrderKind>(), Regex.Match(code, @"enum class EOrder : int32 \{(.*?)\}").Groups[1].Value.Split(',').Select(n => n.Trim()));
        Assert.Equal(Enum.GetNames<LogKind>(), Regex.Match(code, @"enum class ELog : int32 \{(.*?)\}").Groups[1].Value.Split(',').Select(n => n.Trim()));
        Assert.Equal(Enum.GetNames<LogSplit>(), Regex.Match(code, @"enum class ESplit : int32 \{(.*?)\}").Groups[1].Value.Split(',').Select(n => n.Trim()));
        Assert.Equal([.. Enum.GetNames<CallKind>(), "Count"], Regex.Match(code, @"enum class ECall : int32 \{(.*?)\}").Groups[1].Value.Split(',').Select(n => n.Trim()));
    }

    internal static string Source(params string[] path) => File.ReadAllText(Find(path));

    /// <summary>The place of a file of this repository.</summary>
    internal static string Find(params string[] path)
    {
        string dir = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(dir, "bridge"))) dir = Path.GetDirectoryName(dir)!;
        return Path.Combine([dir, .. path]);
    }
}
