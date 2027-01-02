using RaidFight.Sim;
using Tests;

// Plays the game many times and prints what decides fights and how a guild grows. See the switch below for what can be asked.
//   dotnet run --project tools/playtest -c Release -- factors
string what = args.Length > 0 ? args[0] : "help";
int scale = args.Length > 1 && int.TryParse(args[1], out int many) ? many : 0;
switch (what)
{
    case "factors": Fights.Factors(scale > 0 ? scale : 100); break;      // gear, calls and people, one by one and together
    case "classes": Fights.ByClass(scale > 0 ? scale : 60, args.Length > 2 ? args[2..] : []); break;       // the same party with every class in turn
    case "talents": Fights.ByTalent(scale > 0 ? scale : 40, args.Length > 2 ? args[2..] : []); break;      // the same party with every talent in turn
    case "reflexes": Fights.Reflexes(scale > 0 ? scale : 100, args.Length > 2 ? args[2..] : []); break;    // what running faster and the like is worth
    case "leaders": Fights.ByLeader(scale > 0 ? scale : 30); break;      // every kind of co-leader, new and drilled
    case "manager": Fights.ByManager(scale > 0 ? scale : 400); break;    // what the talents of the player are worth in a fight
    case "heroic": Fights.Hard(scale > 0 ? scale : 200); break;          // the bosses for five, for guilds that come back to them
    case "race": Race.Compare(scale > 0 ? scale : 24); break;
    case "careers": Careers.Compare(scale > 0 ? scale : 16, args.Length > 2 ? args[2..] : []); break;      // whole guilds: gold, bosses, the rival
    case "testguild": TestGuild.Write(args.Length > 1 ? args[1] : "tools/testguild"); break;          // the guilds that test.cmd starts
    default: Console.WriteLine("factors, classes, talents, reflexes, leaders, manager, heroic, race or careers, and how many fights or guilds for each line"); break;
}
