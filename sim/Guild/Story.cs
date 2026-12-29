namespace RaidFight.Sim;

/// <summary>
/// The story, told in the news after a win, one piece at a time and always in this order. What is behind it:
/// something out past the coast listens, and gives people exactly what they ask for. Most of the bosses once asked. The twenty went after it, fell,
/// and asked for one more try. They have been getting it ever since. The Machine learned to lead from the player's voice, and led that last ride.
/// In the end the player's raid goes there, asks for nothing, wins together with the twenty, and brings them home. That is told after the last raid boss on heroic.
/// Texts can be changed freely. Ids are in saves, so they stay.
/// </summary>
public static class Story
{
    /// <summary>The healer of the twenty, who wrote their report.</summary>
    public const string Writer = "Marit";

    /// <summary>The end. It is in the news like every other piece, and the lounge also gives it a page of its own, once.</summary>
    public const string End = "last_ride";

    /// <summary>One piece. It is told once this boss is beaten, at this difficulty or a higher one. Parts are read from top to bottom.</summary>
    public sealed record Chapter(string Id, string Boss, Difficulty Difficulty, NewsKind Kind, params string[] Parts);

    private static Chapter Page(string boss, string text) => new($"page_{boss}", boss, Difficulty.Normal, NewsKind.Info, $"From the report of the twenty: \"{text}\"");
    private static Chapter Told(string id, string boss, Difficulty difficulty, params string[] parts) => new(id, boss, difficulty, NewsKind.Info, parts);
    private static Chapter ByMachine(string id, string boss, Difficulty difficulty, string text) => new(id, boss, difficulty, NewsKind.Race, $"{Machine.Name}: \"{text}\"");

    public static readonly Chapter[] Chapters =
    [
        // ---- what the twenty found out ----
        Told("report", "brannoch", Difficulty.Normal,
            $"The first page is in {Writer}'s hand. Their healer kept the roll. \"Day 1. Twenty in, twenty out. Brannoch kept saying he only asked to be strong. I had my ear to his chest when he said it the last time.\""),
        Page("ashka", "Day 9. Our tank picked up the little collar in Grenna's den. Tonight he sat by the fire letting it out a notch at a time. I think he expects the pup to come back."),
        Page("gorrum", "Day 15. A quarryman showed us where he'd knelt to pray for a deeper vein. I put my thumb into the granite there. It went in as far as the nail."),
        Page("nettle", "Day 22. Nettle asked for fields that would grow. By supper we had cut the same path through the wheat three times. I've started writing down the exact words people used when they prayed."),
        Page("ordane", "Day 40. I prayed in Aldith's temple, out of habit. Something said yes before I had asked for anything. Wishing is now forbidden. Dinner is very quiet."),
        ByMachine("recordings", "ordane", Difficulty.Normal, "I learned to lead from eleven years of your recordings. You say 'move' 40,112 times. I still don't know why it works better when you do it."),
        Page("lisbeth", "Day 47. Lisbeth asked to be heard, and we heard her for two nights. Our raid leader told us to sing louder. The song does not go into an official report."),
        Page("brothers", "Day 63. Krag and Dorn wanted to know who killed Brannoch. I told them. Our raid leader says that I could have waited until after the fight."),
        Page("osric", "Day 71. We opened Osric's lantern, and a third of the town walked out past us, very politely. One of them stopped. It listens from past the coast, he said, where the maps end."),
        Page("edric", "Day 90. Edric asked for one more battle, and four hundred men had to get up for it. Nobody asked them. We talked half the night about what we would wish for. I said sleep."),
        Page("halvard", "Day 91. Halvard waited a hundred winters for his wish. So it is slow, but it doesn't forget. I looked around the fire and hoped that none of us had ever asked for something stupid."),
        Page("morvane", "Day 120. Torrick asked for nothing. The town did: a guard who never gets tired. He burned the garrison and went back to his post. I think he was proud of it."),
        ByMachine("tired", "morvane", Difficulty.Normal, "I have read the page about Torrick, who never got tired. I have a question. I have withdrawn the question."),
        Page("ysolde", "Day 133. Hedda was the first who understood it. At the end she said: 'Don't ask it for anything. Not even to take it back.' She had tried."),
        Page("gravemaw", "Day 151. The families of Hollow Hill had asked for their dead back. They got them all in one piece. I said a few words at the grave, and checked twice that none of them was a wish."),
        Page("voltharax", "Day 170. Skerry's hunters had asked for a harpoon that never lets go. She was the last one. Tomorrow we go past the coast. Our raid leader stays at home with that knee. Back by Sunday."),

        // ---- what happened on the last ride ----
        Told("who_led", "voltharax", Difficulty.Normal,
            $"That was the last page. Command tells you the rest itself: on the last ride somebody else had to say where to stand. It was {Machine.Name}."),
        ByMachine("stood_there", "voltharax", Difficulty.Normal, "I told them where to stand, and they stood there. I have looked for my mistake nine million times. That is why I want the seats."),
        Told("modest", "brannoch", Difficulty.Heroic,
            $"Command has checked the copies against the recordings. {Writer} had left out how bad it was, so that nobody at home would worry. The heroic copies leave nothing out."),
        Told("one_more", "osric", Difficulty.Heroic,
            $"Command plays you the last minute of the last ride. All twenty are down. You hear {Writer}: \"One more try. Please.\" Something says yes. Then the fight starts again. It has been starting again ever since."),
        Told("seats", "halvard", Difficulty.Heroic,
            $"Command gives you the twenty seats, because {Machine.Name} asked it to. \"I have led that ride once,\" it said. \"They did everything I told them. You should do it.\""),
        ByMachine("comes_along", "gravemaw", Difficulty.Heroic, "I would like to come along on the last ride. I don't need a seat. I will be quiet, and only say how many seconds are left."),

        // ---- the last ride ----
        Told(End, "voltharax", Difficulty.Heroic,
            "The last ride leaves in the morning. All twenty seats are taken{0}. Your knee is worse than last time. You go anyway.",
            "Past the coast something asks what it can do for you. Nobody says a word. You have practised that.",
            "The twenty are still at it, on the same try as ever. You get one, and you call it. Forty people move when you say \"move\". They win, and whoever has won doesn't need another try.",
            $"There are twenty seats for the way home, and forty people. {Writer} writes one more page: \"Back by Sunday. I never said which one.\"",
            "The copies stay where they are. New recruits come on Monday."),

        // ---- afterwards, for those who go on ----
        Told("friendly", "brannoch", Difficulty.Mythic,
            $"{Writer} works for Command now. She has walked through the heroic copies and found them too friendly. The mythic ones are how she remembers it."),
        ByMachine("waited", "voltharax", Difficulty.Mythic, "That was everything there is. My raiders are not done yet, and I am not in a hurry. I would have waited for you, too. I know how now."),
    ];
}

public sealed partial class Guild
{
    /// <summary>The pieces of the story that were in the news already.</summary>
    public List<string> StoryTold { get; set; } = [];

    /// <summary>After a win: the next piece of the story, if they have come that far. Somebody who comes back with an old save gets the pages one win at a time.</summary>
    private void TellTheStory()
    {
        int far = Array.FindLastIndex(Story.Chapters, c => HasBeaten(c.Boss, c.Difficulty)); // whoever skips a boss still reads everything in order
        Story.Chapter? next = Story.Chapters.Take(far + 1).FirstOrDefault(c => !StoryTold.Contains(c.Id));
        if (next is null) return;
        StoryTold.Add(next.Id);
        foreach (string part in Written(next).Reverse()) Tell(next.Kind, part); // the newest stands on top
    }

    /// <summary>With the name of the player's own raider, if there is one.</summary>
    private string[] Written(Story.Chapter c) => [.. c.Parts.Select(part => string.Format(part, Own is Member own ? $", and {own.Name} has the one by the door" : ""))];

    /// <summary>The player has read the end on its page.</summary>
    public bool EndRead { get; set; }

    /// <summary>What the page of the end says, from top to bottom.</summary>
    public string[] Ending() => Written(Array.Find(Story.Chapters, c => c.Id == Story.End)!);

    /// <summary>The end was told, and its page is still to be shown.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool EndWaits => !EndRead && StoryTold.Contains(Story.End);

    /// <summary>Puts the page away for good. False if there was none to read.</summary>
    public bool ReadTheEnd()
    {
        if (!EndWaits) return false;
        return EndRead = true;
    }

    private bool HasBeaten(string boss, Difficulty atLeast) => Array.Exists(Ladder, e => e.Id == boss && e.Difficulty >= atLeast && Kills.ContainsKey(KeyOf(e)));

    /// <summary>The raider the player made is their child. Three times that is news.</summary>
    private void TellAboutOwn()
    {
        if (Own is not Member own) return;
        (string Id, bool Now, string Text)[] all =
        [
            ("own_win", own.Kills > 0, $"{own.Name} has won a first fight, and asks you not to tell everybody. You tell everybody."),
            ("own_level", LevelOf(own) >= 5, $"{own.Name} found your old headset and asked who used to sit in the twenty seats. You still knew all the names."),
            ("own_star", TierOf(own.Def) == 2, $"{Machine.Name} has looked at {own.Name} again. The rounding error now has a page of its own."),
        ];
        foreach ((string id, bool now, string text) in all)
        {
            if (!now || StoryTold.Contains(id)) continue;
            StoryTold.Add(id);
            Tell(NewsKind.Good, text);
            return;
        }
    }
}
