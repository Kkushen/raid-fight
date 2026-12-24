namespace RaidFight.Sim;

/// <summary>One of the answers to a <see cref="Choice"/>. Text says what it costs and what it brings.</summary>
public sealed record ChoiceOption(string Name, string Text, Action<Fight> Do);

/// <summary>A turning point. The game slows down, and the player decides for the raid.</summary>
public sealed record Choice(string Id, string Title, string Text, ChoiceOption[] Options);

public sealed partial class Fight
{
    private const float ChoiceLasts = 4f, ChoicePause = 40f;

    private readonly HashSet<string> _offered = new();
    private int _deadWhenAsked;
    private float _offerEndsAt, _nextOfferAt, _clearUntil;

    /// <summary>What the player is asked right now. Nothing happens if they do not answer.</summary>
    public Choice? Offer { get; private set; }

    internal float OfferEndsAt => _offerEndsAt;

    /// <summary>Answers it. Anything that is not an option, such as -1, says nothing to the raid.</summary>
    public bool Choose(int option)
    {
        if (Offer is not Choice choice) return false;
        Offer = null;
        _nextOfferAt = Time + ChoicePause;
        if (option < 0 || option >= choice.Options.Length || Over) return false;
        _clearUntil = Time + 3f; // everybody was listening
        _player.OrderedAt = Time;
        choice.Options[option].Do(this);
        return true;
    }

    private void StepChoices()
    {
        if (Offer is not null)
        {
            if (Time >= _offerEndsAt) Choose(-1);
            return;
        }
        if (Encounter.IsLesson || !Encounter.Asks) return;
        if (Time < _nextOfferAt || Time - PulledAt < 15f || _tick % 5 != 0) return;
        if (FindChoice() is not Choice next) return;
        _offered.Add(next.Id);
        Offer = next;
        _offerEndsAt = Time + ChoiceLasts;
    }

    /// <summary>What was chosen costs the player no rage.</summary>
    private void Shout(OrderKind kind, string who = Groups.Everyone, string? target = null)
    {
        Issue(new Order(who, kind, TargetId: target), null);
    }

    private int _releaseAt = -1; // the phase in which specials that were held go off

    private void ReleaseSpecials()
    {
        if (_phase != _releaseAt) return;
        _releaseAt = -1;
        Issue(new Order(Groups.Everyone, OrderKind.Save), null);
        Shout(OrderKind.Special);
    }

    private int FreshAdds()
    {
        int n = 0;
        foreach (Enemy e in Enemies) if (e is { IsBoss: false, Alive: true, HpFraction: > 0.8f } && !e.Def.Twin && !e.Def.Still) n++;
        return n;
    }

    /// <summary>These groups go for the helpers, the most dangerous one first.</summary>
    private void SendAt(params string[] groups)
    {
        Enemy? first = Enemies.Where(e => !e.IsBoss && e.Alive && !e.Def.Twin).MaxBy(e => e.Def.Abilities.Length);
        if (first is not null) foreach (string group in groups) Issue(new Order(group, OrderKind.Focus, TargetId: first.Id), null);
    }

    private Choice? FindChoice()
    {
        int alive = 0;
        float health = 0f;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            alive++;
            health += r.HpFraction;
        }
        if (alive == 0) return null;
        health /= alive;
        int dead = Raiders.Count - alive;
        float boss = Boss.HpFraction, phase = NextPhase().Health;

        if (New("finish") && boss < 0.22f) return new("finish", "He is almost down",
            dead > 0 ? $"{boss * 100f:0}% left, and {dead} of yours are on the floor." : $"{boss * 100f:0}% left.",
        [
            new("All in", "Specials now, a quarter more damage, and nobody dodges.", f => { f.Shout(OrderKind.Burn); f.Shout(OrderKind.Special); }),
            new("Keep it clean", "Everybody watches the floor. It takes longer.", f => f.Shout(OrderKind.PlaySafe)),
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
            else options.Add(new($"{tank.Name} holds on", "The tank's own defensive only. The healers keep their specials for later.", f => f.Shout(OrderKind.Defensive, tank.Id)));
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

        if (Raiders.Count >= 10 && New("adds") && FreshAdds() >= 3) return new("adds", "Who takes them?", $"{FreshAdds()} of them, and {Boss.Name} is still at {boss * 100f:0}%.",
        [
            new("Everybody", "They die fast. Nobody hits the boss meanwhile.", f => f.SendAt(Groups.Ranged, Groups.Melee)),
            new("Only the ranged", "Melee stay on the boss. The adds live longer.", f => f.SendAt(Groups.Ranged)),
            new("Nobody. Kill the boss", "All in on the boss, and the tanks hold what they can.", f => f.Shout(OrderKind.Burn)),
        ]);

        if (New("low") && health < 0.5f) return new("low", "The raid is bleeding", $"{health * 100f:0}% health on average. What do you spend?",
        [
            new("The healers' specials", "Heals everybody up. Gone for the next big hit.", f => { f.Shout(OrderKind.HealUp); f.Shout(OrderKind.Special, Groups.Healers); }),
            new("Everybody's defensive", "Much less damage for a few seconds. Then nobody has one left.", f => f.Shout(OrderKind.Defensive)),
        ]);

        if (New("phase") && phase > 0f && boss - phase is > 0f and < 0.05f) return new("phase", $"At {phase * 100f:0}% he changes", "Your big abilities: now, or into the harder part?",
        [
            new("Use them now", "A push that shortens this part.", f => { f.Shout(OrderKind.Special); f.Shout(OrderKind.Hype); }),
            new("Hold them", "Everybody waits, and they all go off the moment he changes.", f => { f.Issue(new Order(Groups.Everyone, OrderKind.Save, new(1, 0)), null); f._releaseAt = f._phase + 1; }),
        ]);
        return null;

        bool New(string id) => !_offered.Contains(id);
    }
}
