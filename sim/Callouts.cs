namespace RaidFight.Sim;

/// <summary>Occasions to say something.</summary>
public enum Moment
{
    // answers to the leader
    Moving, KickedOnOrder, CannotKick, DefensiveOnOrder, NotReady, Switching, AlreadyDead,
    Spreading, Stacking, Bursting, BurstSpent, Taunt, NotATank, Warned, Turning, Holding, Burning, Careful, Healing, Calmed, Hyped, ReadyToPull,
    SpecialNow, Saving, WontSave, Freed, Raising, Raised, InTheFire,
    // their own idea
    Forgot, TooLate, Searching, Dispelled,
    Dodge, Panic, Greedy, Defensive, Kicked, Marked, Soaking, NotMySoak, CheatDeath,
    // about somebody
    Rescue, CoverFriend, WarnFriend, Steady, Praise, RaceAhead, RaceBehind,
    FriendDown, RivalDown, BlameKick, BlameSoak, BlameMark,
}

/// <summary>What kind of person would say it. A raider can be several of these at once.</summary>
[Flags]
public enum Tone
{
    Anyone = 0,
    Sharp = 1,    // sees everything
    Dozy = 2,     // sees nothing
    Greedy = 4,
    Calm = 8,
    Nervous = 16,
    Dutiful = 32,
    Stubborn = 64,
}

/// <summary>Everything raiders say. {0} is the name of whoever it is about.</summary>
public static class Callouts
{
    private sealed record Line(Tone Tone, string Text, string? OnlyFrom = null);

    private static readonly Dictionary<Moment, Line[]> Lines = new()
    {
        [Moment.Moving] =
        [
            new(Tone.Anyone, "Moving!"), new(Tone.Anyone, "On my way."), new(Tone.Dutiful, "Right away, boss."),
            new(Tone.Stubborn, "I liked it here, but fine."), new(Tone.Greedy, "Mid-cast? Really?"), new(Tone.Calm, "Sure thing."),
            new(Tone.Nervous, "There? Is it safe there?"), new(Tone.Dozy, "Where? Oh. There."),
        ],
        [Moment.KickedOnOrder] =
        [
            new(Tone.Anyone, "Kicked it!"), new(Tone.Anyone, "Interrupted!"), new(Tone.Calm, "Shh. Not today."),
            new(Tone.Greedy, "There goes my global."), new(Tone.Nervous, "Got it! I got it! Did you see?"), new(Tone.Stubborn, "I was about to, you know."),
        ],
        [Moment.CannotKick] =
        [
            new(Tone.Anyone, "Can't kick!"), new(Tone.Anyone, "My kick's down!"), new(Tone.Dozy, "Kick what?"),
            new(Tone.Nervous, "I can't, I can't, somebody else!"), new(Tone.Calm, "No kick here. Next in line."),
        ],
        [Moment.DefensiveOnOrder] =
        [
            new(Tone.Anyone, "Shield up!"), new(Tone.Anyone, "Bracing!"), new(Tone.Dutiful, "Up and holding."),
            new(Tone.Stubborn, "I had it under control."), new(Tone.Nervous, "Thank you. Yes. Good idea."),
        ],
        [Moment.NotReady] =
        [
            new(Tone.Anyone, "Not ready!"), new(Tone.Anyone, "Still on cooldown!"), new(Tone.Stubborn, "Used it. Keep up."),
            new(Tone.Nervous, "I already pressed everything!"), new(Tone.Greedy, "I spent that ages ago."),
        ],
        [Moment.Switching] =
        [
            new(Tone.Anyone, "Switching!"), new(Tone.Anyone, "On it!"), new(Tone.Greedy, "But my boss damage..."),
            new(Tone.Dutiful, "Target swapped."), new(Tone.Dozy, "Wait, there's a new one?"), new(Tone.Calm, "New dance partner. Fine."),
        ],
        [Moment.InTheFire] =
        [
            new(Tone.Anyone, "It's burning there!"), new(Tone.Anyone, "Not into the fire!"), new(Tone.Dutiful, "Can't. That spot's on fire, boss."),
            new(Tone.Nervous, "In THERE? No, no, no."), new(Tone.Stubborn, "You first."), new(Tone.Calm, "Not while it burns."),
        ],
        [Moment.AlreadyDead] = [new(Tone.Anyone, "It's dead!"), new(Tone.Sharp, "That one died a while ago."), new(Tone.Calm, "It's past caring.")],
        [Moment.Searching] =
        [
            new(Tone.Anyone, "Where is {0}?"), new(Tone.Anyone, "I can't reach {0}!"), new(Tone.Calm, "Coming, {0}. Hold on."),
            new(Tone.Nervous, "{0} is too far! Where are you?"), new(Tone.Stubborn, "{0}, stay near me next time."),
        ],
        [Moment.Dispelled] =
        [
            new(Tone.Anyone, "Dispelled!"), new(Tone.Anyone, "It's off."), new(Tone.Calm, "All clean."),
            new(Tone.Dozy, "Oh, that? Gone."), new(Tone.Stubborn, "I would have got to it."),
        ],
        [Moment.Forgot] =
        [
            new(Tone.Anyone, "You said that ages ago!"), new(Tone.Anyone, "I forgot already!"), new(Tone.Dozy, "Dodge what? When was that?"),
            new(Tone.Stubborn, "Call it when it matters."), new(Tone.Nervous, "I was waiting and waiting!"),
        ],
        [Moment.TooLate] =
        [
            new(Tone.Anyone, "Too late!"), new(Tone.Anyone, "Earlier next time!"), new(Tone.Dozy, "I can't go that fast."),
            new(Tone.Calm, "A little sooner, please."), new(Tone.Nervous, "No time, no time!"),
        ],
        [Moment.Spreading] =
        [
            new(Tone.Anyone, "Spreading!"), new(Tone.Anyone, "Give me room!"), new(Tone.Stubborn, "This is my spot. Find your own."),
            new(Tone.Nervous, "Nobody follow me!"), new(Tone.Calm, "Personal space. Lovely."),
        ],
        [Moment.Stacking] =
        [
            new(Tone.Anyone, "Stacking!"), new(Tone.Anyone, "Coming in!"), new(Tone.Stubborn, "Who smells like that?"),
            new(Tone.Dutiful, "On the marker."), new(Tone.Nervous, "All of us? In one place?"),
        ],
        [Moment.Bursting] =
        [
            new(Tone.Anyone, "Everything! Now!"), new(Tone.Anyone, "For the guild!"), new(Tone.Greedy, "FINALLY."),
            new(Tone.Calm, "Here we go."), new(Tone.Nervous, "AAAAAH! In a good way!"),
        ],
        [Moment.BurstSpent] = [new(Tone.Anyone, "We already did that!"), new(Tone.Anyone, "Drums are packed away!"), new(Tone.Stubborn, "Once a night, boss.")],
        [Moment.Taunt] =
        [
            new(Tone.Anyone, "Mine now!"), new(Tone.Anyone, "Swapping!"), new(Tone.Calm, "Eyes on me, big one."),
            new(Tone.Stubborn, "Finally, a professional takes over."), new(Tone.Nervous, "I have it! Oh no. I have it."),
        ],
        [Moment.NotATank] = [new(Tone.Anyone, "I'm not a tank!"), new(Tone.Nervous, "You want me to WHAT?"), new(Tone.Dozy, "Sure. Wait, no.")],

        [Moment.Turning] =
        [
            new(Tone.Anyone, "Turning him!"), new(Tone.Calm, "Look over here, big one."), new(Tone.Dutiful, "Turning. Clear behind him."), new(Tone.Nervous, "He's so close. Turning!"),
            new(Tone.Stubborn, "He was fine where he was."), new(Tone.Dozy, "Which way? Okay, that way."),
        ],
        [Moment.Holding] =
        [
            new(Tone.Anyone, "Not moving!"), new(Tone.Nervous, "Even if it hurts?"), new(Tone.Stubborn, "Finally an order I like."), new(Tone.Dutiful, "Holding."), new(Tone.Dozy, "Wasn't going to anyway."),
        ],
        [Moment.Burning] =
        [
            new(Tone.Anyone, "All in!"), new(Tone.Greedy, "THIS is raid leading!"), new(Tone.Nervous, "We're going to die!"), new(Tone.Calm, "Fast, then. Fine."), new(Tone.Stubborn, "I never moved for fire anyway."), new(Tone.Dutiful, "Damage only. Understood."),
        ],
        [Moment.Careful] =
        [
            new(Tone.Anyone, "Playing it safe!"), new(Tone.Greedy, "There goes my damage."), new(Tone.Nervous, "Oh, thank you."), new(Tone.Calm, "Slow and tidy."), new(Tone.Sharp, "Eyes on the floor, everybody."),
        ],
        [Moment.Healing] =
        [
            new(Tone.Anyone, "Topping everybody up!"), new(Tone.Nervous, "I'm trying, I'm trying!"), new(Tone.Calm, "You'll all be fine."), new(Tone.Stubborn, "Stand still and I might."), new(Tone.Greedy, "Watch this throughput."),
        ],
        [Moment.Calmed] =
        [
            new(Tone.Anyone, "Okay. Breathing."), new(Tone.Nervous, "I am calm. I AM CALM."), new(Tone.Calm, "I wasn't worried."), new(Tone.Stubborn, "Don't tell me to relax."), new(Tone.Dutiful, "Focused."),
        ],
        [Moment.Hyped] =
        [
            new(Tone.Anyone, "LET'S GO!"), new(Tone.Greedy, "Top of the meter, here I come!"), new(Tone.Calm, "Yes. Hurrah."), new(Tone.Nervous, "We can actually do this!"), new(Tone.Stubborn, "About time somebody said it."),
        ],
        [Moment.ReadyToPull] =
        [
            new(Tone.Anyone, "Ready!"), new(Tone.Nervous, "Is it too late to go home?"), new(Tone.Greedy, "Pull already."), new(Tone.Calm, "Whenever you like."), new(Tone.Dozy, "Wait, which boss is this?"), new(Tone.Dutiful, "In position."), new(Tone.Sharp, "Watch the feet, not the face."), new(Tone.Stubborn, "I know the fight."),
        ],
        [Moment.SpecialNow] =
        [
            new(Tone.Anyone, "Here it comes!"), new(Tone.Greedy, "Watch the numbers now!"), new(Tone.Calm, "Using it."), new(Tone.Dutiful, "On your word!"), new(Tone.Nervous, "Now? NOW?"), new(Tone.Stubborn, "I was about to anyway."),
        ],
        [Moment.Saving] =
        [
            new(Tone.Anyone, "Saving it."), new(Tone.Dutiful, "Waiting for your call."), new(Tone.Greedy, "This hurts, you know."), new(Tone.Dozy, "Saving what?"),
        ],
        [Moment.WontSave] =
        [
            new(Tone.Anyone, "I'll use it when I need it."), new(Tone.Greedy, "And lose the damage? No."), new(Tone.Stubborn, "My ability, my call."),
        ],
        [Moment.Freed] =
        [
            new(Tone.Anyone, "Using it when I can."), new(Tone.Greedy, "Finally!"), new(Tone.Calm, "As you like."),
        ],
        [Moment.Raising] =
        [
            new(Tone.Anyone, "Hold on, I'm getting them up!"), new(Tone.Calm, "Raising. Cover me."), new(Tone.Nervous, "Don't hit me, don't hit me!"), new(Tone.Stubborn, "Next time, dodge."),
        ],
        [Moment.Raised] =
        [
            new(Tone.Anyone, "Back! Thank you!"), new(Tone.Nervous, "I saw a light!"), new(Tone.Greedy, "How far behind am I?"), new(Tone.Dozy, "Did we win?"), new(Tone.Calm, "Where were we?"), new(Tone.Stubborn, "That wasn't my fault."),
        ],
        [Moment.Warned] =
        [
            new(Tone.Anyone, "Ready!"), new(Tone.Anyone, "Heard you!"), new(Tone.Dutiful, "Understood, everybody watch it!"), new(Tone.Calm, "We know. We're ready."),
            new(Tone.Nervous, "Already? Okay. Okay!"), new(Tone.Sharp, "I see it coming."), new(Tone.Stubborn, "I had that, but fine."),
        ],
        [Moment.Dodge] =
        [
            new(Tone.Anyone, "Moving out!"), new(Tone.Sharp, "Saw that coming."), new(Tone.Greedy, "Ugh, fine, moving."),
            new(Tone.Dozy, "Oh! That's under ME."), new(Tone.Nervous, "Nope nope nope."), new(Tone.Stubborn, "It's in MY spot."), new(Tone.Dutiful, "Repositioning."), new(Tone.Calm, "Excuse me."), new(Tone.Anyone, "Not standing in that."),
        ],
        [Moment.Panic] =
        [
            new(Tone.Anyone, "I'm in it, I'm in it!"), new(Tone.Nervous, "Hot hot hot!"), new(Tone.Nervous, "Which way? WHICH WAY?"),
            new(Tone.Dozy, "Why is my screen red?"), new(Tone.Anyone, "Heal me I'm moving!"),
        ],
        [Moment.Greedy] =
        [
            new(Tone.Anyone, "One more cast..."), new(Tone.Greedy, "I can finish this."), new(Tone.Greedy, "It's a small fire."),
            new(Tone.Greedy, "Healers exist for a reason."), new(Tone.Stubborn, "Nobody tells me when to move."),
        ],
        [Moment.Defensive] =
        [
            new(Tone.Anyone, "Popping defensive!"), new(Tone.Nervous, "I'm low! I'm LOW!"), new(Tone.Calm, "Defensive. Take your time."),
            new(Tone.Stubborn, "Didn't need the heal anyway."), new(Tone.Anyone, "Ahh, le tonk!", "cruella"),
        ],
        [Moment.Kicked] =
        [
            new(Tone.Anyone, "Got the kick!"), new(Tone.Sharp, "Too slow, big one."), new(Tone.Stubborn, "Am I the only one kicking?"),
            new(Tone.Dozy, "Did I just do that?"), new(Tone.Dutiful, "Kick's done, next one's yours."),
        ],
        [Moment.Marked] =
        [
            new(Tone.Anyone, "It's on me!"), new(Tone.Dutiful, "Marked, taking it out."), new(Tone.Nervous, "Why is it always me?"),
            new(Tone.Dozy, "Is this circle mine?"), new(Tone.Calm, "I'll take this one for a walk."),
        ],
        [Moment.Soaking] =
        [
            new(Tone.Anyone, "I've got this circle!"), new(Tone.Dutiful, "Soaking."), new(Tone.Nervous, "I'm going in. Tell my mum."),
            new(Tone.Calm, "Room for one more here."), new(Tone.Stubborn, "Fine. I'll do it myself."),
        ],
        [Moment.NotMySoak] =
        [
            new(Tone.Anyone, "Somebody soak that!"), new(Tone.Greedy, "Not it. I'm casting."), new(Tone.Stubborn, "I did the last one."),
            new(Tone.Dozy, "Pretty circle."), new(Tone.Nervous, "Do we HAVE to stand in it?"),
        ],
        [Moment.CheatDeath] = [new(Tone.Anyone, "Not today!"), new(Tone.Calm, "That was the spare one."), new(Tone.Nervous, "I saw my grandmother!"), new(Tone.Stubborn, "I refuse.")],

        [Moment.Rescue] = [new(Tone.Anyone, "Cooldown on {0}!"), new(Tone.Dutiful, "{0} is covered."), new(Tone.Stubborn, "You owe me one, {0}."), new(Tone.Calm, "Breathe, {0}.")],
        [Moment.CoverFriend] =
        [
            new(Tone.Anyone, "I've got you, {0}!"), new(Tone.Anyone, "Nobody touches {0}!"), new(Tone.Calm, "Right behind you, {0}."),
            new(Tone.Nervous, "Don't you dare die, {0}!"), new(Tone.Stubborn, "Not my {0}, you don't."),
        ],
        [Moment.WarnFriend] =
        [
            new(Tone.Anyone, "{0}, MOVE!"), new(Tone.Anyone, "{0}! Feet!"), new(Tone.Anyone, "Behind you, {0}!"), new(Tone.Sharp, "Floor, {0}. FLOOR."), new(Tone.Dutiful, "{0}, two steps out, now."), new(Tone.Sharp, "{0}, left! Your other left!"),
            new(Tone.Calm, "{0}, love, you're on fire."), new(Tone.Nervous, "{0} {0} {0} GET OUT!"),
        ],
        [Moment.Steady] =
        [
            new(Tone.Anyone, "Easy, {0}. We've got this."), new(Tone.Calm, "Breathe, {0}. One thing at a time."),
            new(Tone.Sharp, "You're fine, {0}. Watch the floor."), new(Tone.Dutiful, "Stay with me, {0}."),
        ],
        [Moment.Praise] = [new(Tone.Anyone, "Nice kick, {0}!"), new(Tone.Anyone, "Beautiful, {0}."), new(Tone.Greedy, "Good. That saved my cast, {0}."), new(Tone.Anyone, "That's my {0}!"), new(Tone.Calm, "Clean, {0}."), new(Tone.Stubborn, "Even {0} gets one.")],
        [Moment.RaceAhead] =
        [
            new(Tone.Anyone, "Check the meter, {0}."), new(Tone.Greedy, "Wave to me from down there, {0}."),
            new(Tone.Calm, "No pressure, {0}."), new(Tone.Stubborn, "And I'm not even trying, {0}."),
        ],
        [Moment.RaceBehind] =
        [
            new(Tone.Anyone, "I'm coming for you, {0}."), new(Tone.Greedy, "{0} gets nothing. NOTHING."),
            new(Tone.Nervous, "How is {0} doing that?"), new(Tone.Stubborn, "{0} pads. Everybody knows."),
        ],
        [Moment.FriendDown] =
        [
            new(Tone.Anyone, "{0}! NO!"), new(Tone.Nervous, "They got {0}! They got {0}!"), new(Tone.Calm, "Rest, {0}. We'll finish it."),
            new(Tone.Stubborn, "That was for {0}. And this. And this."), new(Tone.Dozy, "Where did {0} go?"),
        ],
        [Moment.RivalDown] =
        [
            new(Tone.Anyone, "Well, {0} is on the floor."), new(Tone.Greedy, "That's one off the meter."),
            new(Tone.Calm, "Somebody step over {0}, please."), new(Tone.Stubborn, "Told you, {0}."),
        ],
        [Moment.BlameKick] =
        [
            new(Tone.Anyone, "{0}, your kick was UP!"), new(Tone.Nervous, "Why did nobody kick?!"), new(Tone.Stubborn, "Kicks are free, {0}."),
            new(Tone.Sharp, "Ready for six seconds, {0}. Six."), new(Tone.Greedy, "I'd have kicked, but I was busy winning, {0}."),
        ],
        [Moment.BlameSoak] =
        [
            new(Tone.Anyone, "{0}, that was your circle!"), new(Tone.Nervous, "It just needed ONE more!"),
            new(Tone.Stubborn, "Do I have to draw you a map, {0}?"), new(Tone.Sharp, "You were two steps away, {0}."),
        ],
        [Moment.BlameMark] =
        [
            new(Tone.Anyone, "Take that away from us, {0}!"), new(Tone.Nervous, "{0}! Why would you come HERE?"),
            new(Tone.Stubborn, "Thanks for sharing, {0}."), new(Tone.Greedy, "You cost me a cast, {0}!"),
        ],
    };

    internal static Tone ToneOf(Personality p)
    {
        Tone tone = Tone.Anyone;
        if (p.Awareness > 0.7f) tone |= Tone.Sharp;
        if (p.Awareness < 0.4f) tone |= Tone.Dozy;
        if (p.Greed > 0.65f) tone |= Tone.Greedy;
        if (p.Composure > 0.7f) tone |= Tone.Calm;
        if (p.Composure < 0.4f) tone |= Tone.Nervous;
        if (p.Discipline > 0.75f) tone |= Tone.Dutiful;
        if (p.Discipline < 0.45f) tone |= Tone.Stubborn;
        return tone;
    }

    /// <summary>Whether this is something one says at that moment. For lines about nobody.</summary>
    public static bool IsAbout(Moment moment, string? text) => Array.Exists(Lines[moment], l => l.Text == text);

    /// <summary>A line that fits the moment and the speaker. Lines in character come up three times as often.</summary>
    internal static string Pick(Moment moment, Raider speaker, Raider? about, Random chatter, Queue<string> heard)
    {
        Line[] lines = Lines[moment];
        Tone tone = ToneOf(speaker.Def.Personality);
        int total = 0;
        foreach (Line l in lines) total += Weight(l, speaker, tone, heard);
        Line said = lines[0]; // if all they could say is what they just said
        int roll = total > 0 ? chatter.Next(total) : 0;
        foreach (Line l in lines)
        {
            roll -= Weight(l, speaker, tone, heard);
            if (roll >= 0) continue;
            said = l;
            break;
        }
        speaker.LastLine = said.Text;
        heard.Enqueue(said.Text); // the next ones say something else
        if (heard.Count > 3) heard.Dequeue();
        return about is null ? said.Text : said.Text.Replace("{0}", about.Name);
    }

    private static int Weight(Line l, Raider speaker, Tone tone, Queue<string> heard)
    {
        if (l.Text == speaker.LastLine || heard.Contains(l.Text)) return 0;
        if (l.OnlyFrom is not null) return l.OnlyFrom == speaker.Id ? 4 : 0;
        return l.Tone == Tone.Anyone ? 1 : (l.Tone & tone) != 0 ? 3 : 0;
    }
}
