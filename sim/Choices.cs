namespace RaidFight.Sim;

/// <summary>One of the answers to a <see cref="Choice"/>. Text says what it costs and what it brings.</summary>
public sealed record ChoiceOption(string Name, string Text, Action<Fight> Do);

/// <summary>A turning point. The game slows down, and the player decides for the raid.</summary>
public sealed record Choice(string Id, string Title, string Text, ChoiceOption[] Options);

public sealed partial class Fight
{
    private const float ChoiceLasts = 4f, ChoicePause = 28f;

    private readonly HashSet<string> _offered = new();
    private int _deadWhenAsked;
    private float _offerEndsAt, _nextOfferAt, _clearUntil;

    /// <summary>What the player is asked right now. Nothing happens if they do not answer.</summary>
    public Choice? Offer { get; private set; }

    /// <summary>Answers it. Anything that is not an option, such as -1, says nothing to the raid.</summary>
    public bool Choose(int option)
    {
        if (Offer is not Choice choice) return false;
        Offer = null;
        _nextOfferAt = Time + ChoicePause;
        if (option < 0 || option >= choice.Options.Length || Over) return false;
        _clearUntil = Time + 3f; // everybody was listening
        choice.Options[option].Do(this);
        return true;
    }

    private void StepChoices()
    {
        if (Encounter.IsLesson || !Encounter.Asks) return;
        if (Offer is not null)
        {
            if (Time >= _offerEndsAt) Choose(-1);
            return;
        }
        if (Time < _nextOfferAt || Time - PulledAt < 15f || _tick % 5 != 0) return;
        if (FindChoice() is not Choice next) return;
        _offered.Add(next.Id);
        Offer = next;
        _offerEndsAt = Time + ChoiceLasts;
    }

    /// <summary>A choice shouts over any cooldown.</summary>
    private void Shout(OrderKind kind, string who = Groups.Everyone, string? target = null)
    {
        _orderReadyAt[(int)kind] = 0f;
        Issue(new Order(who, kind, TargetId: target));
    }

    private Choice? FindChoice()
    {
        int alive = 0;
        float health = 0f, stress = 0f;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            alive++;
            health += r.HpFraction;
            stress += r.Stress;
        }
        if (alive == 0) return null;
        health /= alive;
        stress /= alive;
        int dead = Raiders.Count - alive;
        float boss = Boss.HpFraction, phase = NextPhase().Health;

        if (New("finish") && boss < 0.22f) return new("finish", "He is almost down",
            dead > 0 ? $"{Boss.Name} is at {boss * 100f:0}%, and {dead} of yours are on the floor." : $"{Boss.Name} is at {boss * 100f:0}%. How do you want to end this?",
        [
            new("DPS or death", "Ignore every mechanic, take the hits, kill the boss.", f => { f.Shout(OrderKind.Burn); f.Shout(OrderKind.Special); }),
            new("Get out, play it safe", "Slower, but everybody watches the floor.", f => f.Shout(OrderKind.PlaySafe)),
            new("One clean push", "Specials and a cheer. Mechanics still matter.", f => { f.Shout(OrderKind.Special); f.Shout(OrderKind.Hype); }),
        ]);

        if (New("tank") && Boss.Target is { Role: Role.Tank, Alive: true, HpFraction: < 0.3f } tank)
        {
            Raider? other = Raiders.Find(r => r.Alive && r.Role == Role.Tank && r != tank && Time >= r.TauntReadyAt);
            var options = new List<ChoiceOption>
            {
                new($"Everything on {tank.Name}", "Healers and protectors spend their specials.", f =>
                {
                    f.Shout(OrderKind.Special, Groups.Healers, tank.Id);
                    f.Shout(OrderKind.Defensive, tank.Id);
                    f.Shout(OrderKind.HealUp);
                }),
            };
            if (other is not null) options.Add(new($"{other.Name} takes him", "A fresh tank taunts. The boss will turn.", f => { f.Shout(OrderKind.Taunt, other.Id); f.Shout(OrderKind.Defensive, tank.Id); }));
            options.Add(new("You can take it", $"Nobody changes anything, and {tank.Name} grows from it. Or not.", f => { tank.Morale = MathF.Min(1f, tank.Morale + 0.3f); f.Say(tank, Moment.Holding); }));
            return new("tank", $"{tank.Name} is about to fall", "Your tank will not last long like this.", [.. options]);
        }

        if (dead > _deadWhenAsked && Raises > PromisedRaises() && dead > 0 && Raiders.Exists(r => r.Alive && CanRaise(r)))
        {
            _deadWhenAsked = dead; // and again when more have fallen
            var options = new List<ChoiceOption>();
            foreach (Raider r in Raiders.Where(r => !r.Alive).OrderBy(r => r.Role switch { Role.Tank => 0, Role.Healer => 1, _ => 2 }).ThenByDescending(r => r.DamageDone).Take(3))
                options.Add(new($"Raise {r.Name}", r.Role switch { Role.Tank => "Tank. Somebody has to hold him.", Role.Healer => "Healer. Keeps the others up.", _ => $"Damage. {r.DamageDone:0} done so far." }, f => f.Shout(OrderKind.Raise, target: r.Id)));
            options.Add(new("Not yet", "Keep it for somebody more important.", f => f.Shout(OrderKind.Hype)));
            return new("raise", dead == 1 ? "Somebody is down" : $"{dead} are down", $"You can bring back {Raises}.", [.. options]);
        }

        if (New("low") && health < 0.5f) return new("low", "The raid is bleeding", $"On average they have {health * 100f:0}% health left.",
        [
            new("Healers, everything!", "All healing specials now. Nothing left for later.", f => { f.Shout(OrderKind.HealUp); f.Shout(OrderKind.Special, Groups.Healers); }),
            new("Everybody, shields up!", "Every defensive at once.", f => f.Shout(OrderKind.Defensive)),
            new("Out! Get out!", "Away from the boss until it is quiet. Costs damage.", f => { f.Shout(OrderKind.PlaySafe); f.Shout(OrderKind.GetOut); }),
        ]);

        if (New("phase") && phase > 0f && boss - phase is > 0f and < 0.05f) return new("phase", "He is about to change", $"At {phase * 100f:0}% the fight gets harder.",
        [
            new("Break through", "All in now, so the next part starts with an advantage.", f => f.Shout(OrderKind.Burn)),
            new("Breathe first", "Heal up and calm down before it starts.", f => { f.Shout(OrderKind.HealUp); f.Shout(OrderKind.Calm); f.Shout(OrderKind.PlaySafe); }),
            new("Save your specials", "Nobody presses anything big until you say so.", f => f.Issue(new Order(Groups.Everyone, OrderKind.Save, new(1, 0)))),
        ]);

        if (New("nerves") && stress > 0.55f) return new("nerves", "They are losing their nerve", "Voices are getting loud, and mistakes are coming.",
        [
            new("Calm them down", "A deep breath for everybody.", f => f.Shout(OrderKind.Calm)),
            new("Shout louder", "Rage to the top. They will do exactly what you say, for now.", f => { f.Rage = 1f; f.Shout(OrderKind.Hype); }),
            new("Trust them", "Rage down. They know how to play.", f => { f.Rage = 0.15f; foreach (Raider r in f.Raiders) r.Morale = MathF.Min(1f, r.Morale + 0.1f); }),
        ]);
        return null;

        bool New(string id) => !_offered.Contains(id);
    }
}
