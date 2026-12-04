namespace Markwardt.CultManager;

/// <summary>
/// What standing duties have brought in since they were last reported.
/// </summary>
internal sealed class DutyTake
{
    /// <summary>Gets or sets the errands finished.</summary>
    public int Errands { get; set; }

    /// <summary>Gets or sets the money brought in.</summary>
    public int Money { get; set; }

    /// <summary>Gets or sets the supplies brought in.</summary>
    public int Supplies { get; set; }

    /// <summary>Gets or sets the pamphlets printed.</summary>
    public int Pamphlets { get; set; }
}
