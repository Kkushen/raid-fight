namespace RaidFight.Sim;

/// <summary>Shorthand for the files of the classes.</summary>
internal static class ClassParts
{
    /// <summary>How fast things fly, and how far a blade reaches.</summary>
    public const float Bolt = 20f, Arrow = 34f, Close = SpellDef.MeleeRange;

    public static AuraDef Dot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { Harmful = true, TickEvery = every, TickAmount = amount };

    public static AuraDef Hot(string id, string name, School school, float duration, float every, float amount) =>
        new(id, name, school, duration) { TickEvery = every, TickAmount = amount };
}
