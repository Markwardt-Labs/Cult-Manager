namespace Markwardt.CultManager;

/// <summary>
/// One kind of duty.
/// </summary>
internal sealed record DutyDefinition
{
    /// <summary>Gets the kind.</summary>
    public required DutyKind Kind { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the words for somebody at it.</summary>
    public required string Doing { get; init; }

    /// <summary>Gets what it amounts to.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the reputation level at which it is learned.</summary>
    public required int ReputationLevel { get; init; }

    /// <summary>Gets the talent that makes somebody better at it.</summary>
    public Skill Skill { get; init; } = Skill.Charm;

    /// <summary>Gets how much talent it asks of those who break the law at it; higher is harder.</summary>
    public int Difficulty { get; init; } = 2;

    /// <summary>Gets the kinds of place it is done at.</summary>
    public IReadOnlyList<SiteKind> Places { get; init; } = [];

    /// <summary>Gets whether it is done out of doors even where the place is a building.</summary>
    public bool Outside { get; init; }

    /// <summary>
    /// Gets whether it deals with passers-by, and so is done on the sidewalk of the nearest street rather than in
    /// whatever lot lies before a building. In a square or park only begging keeps to the sidewalk.
    /// </summary>
    public bool Sidewalk { get; init; }

    /// <summary>Gets the things it is done beside, where there are any at the place.</summary>
    public IReadOnlyList<PropKind> Beside { get; init; } = [];

    /// <summary>Gets the gesture of somebody at it.</summary>
    public Pose Pose { get; init; } = Pose.Work;

    /// <summary>Gets whether its money is handed over by whoever they deal with.</summary>
    public bool ByHand { get; init; }

    /// <summary>Gets whether home will also do, once it has what is needed.</summary>
    public bool AtHome { get; init; }

    /// <summary>Gets whether its money follows how many have time to stop, so that it fails with nobody about.</summary>
    public bool Passers { get; init; }

    /// <summary>Gets whether it can only be done while the place is open.</summary>
    public bool WhenOpen { get; init; }

    /// <summary>Gets whether it goes wherever most outsiders are.</summary>
    public bool Crowded { get; init; }

    /// <summary>Gets whether it only reaches those indoors.</summary>
    public bool Indoors { get; init; }

    /// <summary>Gets whether it is worked on one person.</summary>
    public bool ForPerson { get; init; }

    /// <summary>Gets who is able to do it.</summary>
    public Leader Leader { get; init; }

    /// <summary>Gets how many followers at liberty it takes to back whoever does it.</summary>
    public int Followers { get; init; }

    /// <summary>
    /// Gets the highest standing of person it can find out about, or null where it is not an investigation. Only an
    /// investigation turns a stranger into somebody who can be worked on.
    /// </summary>
    public int? Uncovers { get; init; }

    /// <summary>Gets how many minutes an ordinary hand takes to find somebody out.</summary>
    public double Search { get; init; }

    /// <summary>Gets what an hour of it brings in.</summary>
    public IReadOnlyDictionary<Goods, double> Yields { get; init; } = new Dictionary<Goods, double>();

    /// <summary>Gets what an hour of it uses up.</summary>
    public IReadOnlyDictionary<Goods, double> Uses { get; init; } = new Dictionary<Goods, double>();

    /// <summary>Gets the police attention an hour of it draws.</summary>
    public double Heat { get; init; }

    /// <summary>Gets whether it is against the law.</summary>
    public bool Crime => Heat > 0 && Skill == Skill.Stealth;
}
