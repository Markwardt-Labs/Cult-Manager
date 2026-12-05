namespace Markwardt.CultManager;

/// <summary>
/// What the duties have brought in since the last evening's report.
/// </summary>
internal sealed class DutyTake
{
    /// <summary>Gets or sets the dollars.</summary>
    public int Funds { get; set; }

    /// <summary>Gets or sets the supplies.</summary>
    public int Supplies { get; set; }

    /// <summary>Gets or sets the pamphlets printed.</summary>
    public int Pamphlets { get; set; }

    /// <summary>Gets or sets the essence.</summary>
    public int Essence { get; set; }
}
