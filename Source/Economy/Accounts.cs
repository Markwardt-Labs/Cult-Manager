namespace Markwardt.CultManager;

/// <summary>
/// What comes in and goes out of the cult each day.
/// </summary>
internal sealed record Accounts
{
    /// <summary>Gets the followers' tithes.</summary>
    public required int Tithes { get; init; }

    /// <summary>Gets protection money.</summary>
    public required int Protection { get; init; }

    /// <summary>Gets earnings of owned businesses.</summary>
    public required int Business { get; init; }

    /// <summary>Gets the upkeep of the sanctum and campaign.</summary>
    public required int Upkeep { get; init; }

    /// <summary>Gets the supplies the followers use.</summary>
    public required int SuppliesUsed { get; init; }

    /// <summary>Gets how much police attention cools.</summary>
    public required double Cooling { get; init; }

    /// <summary>Gets the supplies that arrive overnight.</summary>
    public required int SuppliesGained { get; init; }

    /// <summary>Gets the pamphlets that are printed overnight.</summary>
    public required int PamphletsGained { get; init; }

    /// <summary>Gets the essence that gathers overnight.</summary>
    public required int EssenceGained { get; init; }

    /// <summary>Gets the money gained, which can be negative.</summary>
    public int Net => Tithes + Protection + Business - Upkeep;
}
