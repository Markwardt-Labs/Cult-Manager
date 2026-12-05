namespace Markwardt.CultManager;

/// <summary>
/// Where a way of earning reputation is worked on: a plan, a person to look for or, failing those, a page.
/// </summary>
internal sealed record Lead
{
    /// <summary>Gets what the player is told clicking will do.</summary>
    public required string Hint { get; init; }

    /// <summary>Gets the page to open.</summary>
    public PageKind Page { get; init; }

    /// <summary>Gets the mission to begin planning, or null.</summary>
    public MissionKind? Plan { get; init; }

    /// <summary>Gets the kind of person to look for, or null.</summary>
    public Role? Role { get; init; }

    /// <summary>Gets the kinds of place whose head to look for.</summary>
    public IReadOnlyList<SiteKind> Heads { get; init; } = [];

    /// <summary>Gets whether to look for a stranger who might listen.</summary>
    public bool Stranger { get; init; }

    /// <summary>Gets whether to look for the prospect furthest along, whose own page has every way to win them.</summary>
    public bool Prospect { get; init; }

    /// <summary>Gets the duty to bring into sight on the page opened, or null.</summary>
    public DutyKind? Duty { get; init; }
}
