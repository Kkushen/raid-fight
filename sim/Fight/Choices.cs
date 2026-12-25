namespace RaidFight.Sim;

/// <summary>One of the answers to a <see cref="Choice"/>. Text says what it costs and what it brings.</summary>
public sealed record ChoiceOption(string Name, string Text, Action<Fight> Do);

/// <summary>A turning point. The game slows down, and the player decides for the raid.</summary>
public sealed record Choice(string Id, string Title, string Text, ChoiceOption[] Options);

public sealed partial class Fight
{
    private const float ChoiceLasts = 4f;

    private bool _asked;
    private float _offerEndsAt, _clearUntil;

    /// <summary>What the player is asked right now. Nothing happens if they do not answer.</summary>
    public Choice? Offer { get; private set; }

    internal float OfferEndsAt => _offerEndsAt;

    /// <summary>Answers it. Anything that is not an option, such as -1, says nothing to the raid.</summary>
    public bool Choose(int option)
    {
        if (Offer is not Choice choice) return false;
        Offer = null;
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
        if (_asked || Encounter.IsLesson || !Encounter.Asks || Time - PulledAt < 15f || _tick % 5 != 0) return;
        if (FindChoice() is not Choice next) return;
        _asked = true;
        Offer = next;
        _offerEndsAt = Time + ChoiceLasts;
    }

    /// <summary>What was chosen costs the player no rage.</summary>
    private void Shout(OrderKind kind, string who = Groups.Everyone, string? target = null)
    {
        Issue(new Order(who, kind, TargetId: target), null);
    }

    /// <summary>The fallen, those the raid misses most first.</summary>
    internal IEnumerable<Raider> Missed() =>
        Raiders.Where(r => !r.Alive).OrderBy(r => r.Role switch { Role.Tank => 0, Role.Healer => 1, _ => 2 }).ThenByDescending(r => r.DamageDone);

    /// <summary>
    /// Time slows once in a fight at most, and only for what decides it: whom to bring back when one in five is down.
    /// Everything else the player can say with a call or an order, and otherwise the raid settles it.
    /// </summary>
    private Choice? FindChoice()
    {
        int dead = Raiders.Count(r => !r.Alive);
        if (dead * 5 < Raiders.Count || dead < 2 || Raises <= PromisedRaises() || !Raiders.Exists(r => r.Alive && CanRaise(r))) return null;
        var options = new List<ChoiceOption>();
        foreach (Raider r in Missed().Take(3))
            options.Add(new($"Raise {r.Name}", r.Role switch { Role.Tank => "Tank. Somebody has to hold him.", Role.Healer => "Healer. Keeps the others up.", _ => $"Damage. {r.DamageDone:0} done so far." }, f => f.Shout(OrderKind.Raise, target: r.Id)));
        options.Add(new("Not yet", "Keep it for somebody more important.", f => f.Shout(OrderKind.Hype)));
        return new("raise", $"{dead} are down", $"You can bring back {Raises}.", [.. options]);
    }
}
