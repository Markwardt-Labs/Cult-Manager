namespace Markwardt.CultManager;

/// <summary>
/// A fight between the faithful and the police.
/// </summary>
internal sealed class Skirmish
{
    /// <summary>Gets or sets the mission that started it, or 0 for a raid.</summary>
    public int Mission { get; set; }

    /// <summary>Gets or sets who is fought.</summary>
    public SkirmishCause Cause { get; set; }

    /// <summary>Gets or sets the district or rival at stake, or -1.</summary>
    public int Subject { get; set; } = -1;

    /// <summary>Gets or sets where it is fought.</summary>
    public int Site { get; set; }

    /// <summary>Gets or sets the combatants.</summary>
    public List<Fighter> Fighters { get; set; } = [];

    /// <summary>Gets or sets the seconds fought.</summary>
    public double Elapsed { get; set; }

    /// <summary>Gets what the other side is called, with its article.</summary>
    [JsonIgnore]
    public string Foes => Cause switch
    {
        SkirmishCause.Police => "the officers",
        SkirmishCause.Purge => "the order's knights",
        _ => "a rival cult's host",
    };
}
