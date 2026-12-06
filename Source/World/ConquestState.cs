namespace Markwardt.CultManager;

/// <summary>
/// What the cult has done beyond the valley, which goes with it wherever it is.
/// </summary>
internal sealed class ConquestState
{
    /// <summary>Gets or sets the small places the cult has claimed.</summary>
    public HashSet<Destination> Claimed { get; set; } = [];

    /// <summary>Gets or sets the rival cults, in the order of the catalog.</summary>
    public List<RivalState> Rivals { get; set; } = [new(), new(), new()];

    /// <summary>Gets or sets the districts of the city, in the order of the city's quarters. Empty until the city is first reached.</summary>
    public List<DistrictState> Districts { get; set; } = [];

    /// <summary>Gets or sets whether the cult has learned of the secret holy order.</summary>
    public bool OrderKnown { get; set; }

    /// <summary>Gets or sets whether the order's cathedral has been stormed.</summary>
    public bool OrderBroken { get; set; }

    /// <summary>Gets or sets how strong the order is, 0 to 100.</summary>
    public int OrderStrength { get; set; } = 100;

    /// <summary>Gets or sets the raid on the valley that is coming, or null.</summary>
    public Threat? Threat { get; set; }

    /// <summary>Gets or sets the day on which the valley was last threatened, so that raids do not follow at once.</summary>
    public int LastThreatDay { get; set; }

    /// <summary>Gets or sets how many raids on the valley were beaten.</summary>
    public int Defended { get; set; }

    /// <summary>Gets or sets how many raids on the valley were lost.</summary>
    public int Overrun { get; set; }

    /// <summary>Gets or sets the day on which the cult last looked for something in the city, so that it cannot be done twice in one.</summary>
    public int LastScoutDay { get; set; }

    /// <summary>
    /// Tells whether there is still something to find out about the cult's enemies, at a level of the climb in the city.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns>Whether there is.</returns>
    public bool HasLeads(int level)
        => (level >= 3 && Rivals.Any(rival => !rival.Known))
            || (level >= 5 && Rivals.Any(rival => rival.Known && !rival.HomeKnown && !rival.Destroyed))
            || (level >= 9 && !OrderKnown);
}

/// <summary>
/// One rival cult.
/// </summary>
internal sealed class RivalState
{
    /// <summary>Gets or sets whether the cult has learned of them.</summary>
    public bool Known { get; set; }

    /// <summary>Gets or sets whether the cult has learned where they come from.</summary>
    public bool HomeKnown { get; set; }

    /// <summary>Gets or sets whether they are destroyed.</summary>
    public bool Destroyed { get; set; }

    /// <summary>Gets or sets how strong they are, 0 to 100.</summary>
    public int Strength { get; set; } = 70;
}

/// <summary>
/// One district of the city.
/// </summary>
internal sealed class DistrictState
{
    /// <summary>Gets or sets who holds it.</summary>
    public Hold Owner { get; set; }

    /// <summary>Gets or sets whether the guard on it has been broken, so that it can be taken.</summary>
    public bool Broken { get; set; }
}

/// <summary>
/// A raid on the valley that has been announced.
/// </summary>
internal sealed class Threat
{
    /// <summary>Gets or sets which rival comes.</summary>
    public int Rival { get; set; }

    /// <summary>Gets or sets the day they come.</summary>
    public int Day { get; set; }
}
