namespace Markwardt.CultManager;

/// <summary>
/// Somebody coming up to a person at work, there, and gone again.
/// </summary>
internal sealed class Visit
{
    /// <summary>Gets who is visited.</summary>
    public required Person Host { get; init; }

    /// <summary>Gets who comes.</summary>
    public required Person Visitor { get; init; }

    /// <summary>Gets why.</summary>
    public required VisitKind Kind { get; init; }

    /// <summary>Gets where the visitor stands.</summary>
    public required Place Spot { get; init; }

    /// <summary>Gets the duty the host was at.</summary>
    public required DutyKind Duty { get; init; }

    /// <summary>Gets or sets whether the visitor has got there.</summary>
    public bool Arrived { get; set; }

    /// <summary>Gets or sets the game minutes spent in the present part of it.</summary>
    public double Minutes { get; set; }
}
