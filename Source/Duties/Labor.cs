namespace Markwardt.CultManager;

/// <summary>
/// How far somebody has got with their duty: what has built up but is not yet whole.
/// </summary>
internal sealed class Labor
{
    /// <summary>Gets or sets where the work is shown being done, or -1 while none is chosen.</summary>
    public int Site { get; set; } = -1;

    /// <summary>Gets or sets the place the spot below was chosen at, or -1 before one is.</summary>
    public int PostSite { get; set; } = -1;

    /// <summary>Gets or sets the column of the spot they work from.</summary>
    public float PostX { get; set; }

    /// <summary>Gets or sets the row of the spot they work from.</summary>
    public float PostY { get; set; }

    /// <summary>Gets or sets the way they face there.</summary>
    public Facing PostFacing { get; set; }

    /// <summary>Gets or sets the game minutes worked on this duty when the spot was chosen.</summary>
    public double PostWorked { get; set; }

    /// <summary>Gets or sets why the one being worked on cannot be had just now, or null.</summary>
    public string? Idle { get; set; }

    /// <summary>Gets or sets the game minutes toward the next piece of work.</summary>
    public double Minutes { get; set; }

    /// <summary>Gets or sets the game minutes worked on this duty in all.</summary>
    public double Worked { get; set; }

    /// <summary>Gets or sets the parts of things brought in that do not yet make a whole one.</summary>
    public Dictionary<Goods, double> Gathered { get; set; } = [];

    /// <summary>Gets or sets what has been paid for and not yet used.</summary>
    public Dictionary<Goods, double> Prepaid { get; set; } = [];

    /// <summary>Gets or sets what has been brought in since it was last shown over them.</summary>
    public Dictionary<Goods, int> Unshown { get; set; } = [];

    /// <summary>Gets or sets the trust or hold won since it was last shown.</summary>
    public double Won { get; set; }

    /// <summary>Gets or sets whether the gift being given has been counted.</summary>
    public bool Treated { get; set; }

    /// <summary>Gets or sets the game minute it was last said that this waits for what it uses up, or null.</summary>
    public double? Stalled { get; set; }
}
