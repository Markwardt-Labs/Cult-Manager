namespace Markwardt.CultManager;

/// <summary>
/// One mission under way.
/// </summary>
internal sealed class Mission
{
    /// <summary>Gets or sets the identifier, from 1.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the kind.</summary>
    public MissionKind Kind { get; set; }

    /// <summary>Gets or sets the target place, or -1.</summary>
    public int Site { get; set; } = -1;

    /// <summary>Gets or sets the target person, or -1.</summary>
    public int Target { get; set; } = -1;

    /// <summary>Gets or sets the team.</summary>
    public List<int> Members { get; set; } = [];

    /// <summary>Gets or sets the townsfolk invited along.</summary>
    public List<int> Guests { get; set; } = [];

    /// <summary>Gets or sets whether somebody took it up as their standing duty rather than being sent.</summary>
    public bool Standing { get; set; }

    /// <summary>Gets or sets the phase.</summary>
    public MissionPhase Phase { get; set; }

    /// <summary>Gets or sets the game minutes spent in the present phase.</summary>
    public double Elapsed { get; set; }
}
