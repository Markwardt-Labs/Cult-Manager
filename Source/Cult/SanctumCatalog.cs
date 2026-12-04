namespace Markwardt.CultManager;

/// <summary>
/// The sizes of the headquarters and the rooms that can be fitted.
/// </summary>
internal interface ISanctumCatalog
{
    /// <summary>
    /// Gets the sizes, smallest first.
    /// </summary>
    IReadOnlyList<SanctumLevel> Levels { get; }

    /// <summary>
    /// Gets the rooms.
    /// </summary>
    IReadOnlyList<UpgradeDefinition> Upgrades { get; }

    /// <summary>
    /// Gets one size.
    /// </summary>
    /// <param name="level">The level, 1 to 4.</param>
    /// <returns>Its facts.</returns>
    SanctumLevel Get(int level);
}

/// <inheritdoc />
internal sealed class SanctumCatalog : ISanctumCatalog
{
    /// <inheritdoc />
    public IReadOnlyList<SanctumLevel> Levels { get; } =
    [
        new() { Level = 1, Name = "The Rented Shack", Capacity = 6, Stage = 1, Upkeep = 5 },
        new() { Level = 2, Name = "The Meeting House", Capacity = 16, Money = 400, Supplies = 20, Stage = 5, Upkeep = 25 },
        new() { Level = 3, Name = "The Compound", Capacity = 32, Money = 2500, Supplies = 60, Stage = 12, Upkeep = 80 },
        new() { Level = 4, Name = "The Black Temple", Capacity = 56, Money = 7000, Supplies = 120, Stage = 19, Upkeep = 180 },
    ];

    /// <inheritdoc />
    public IReadOnlyList<UpgradeDefinition> Upgrades { get; } =
    [
        new() { Upgrade = Upgrade.PrintingPress, Name = "Printing Press", Effect = "20 pamphlets a day, and printing at home.", Money = 120, Supplies = 8, Stage = 3 },
        new() { Upgrade = Upgrade.Pantry, Name = "Pantry", Effect = "4 supplies a day.", Money = 150, Supplies = 5, Stage = 4 },
        new() { Upgrade = Upgrade.Dormitory, Name = "Dormitory", Effect = "Room for 8 more followers; loyalty grows faster.", Money = 350, Supplies = 15, Stage = 6, Level = 2 },
        new() { Upgrade = Upgrade.TrainingYard, Name = "Training Yard", Effect = "Followers learn faster and fight harder.", Money = 500, Supplies = 20, Stage = 7, Level = 2 },
        new() { Upgrade = Upgrade.Safehouse, Name = "Safehouse", Effect = "Police attention cools 6 more a day.", Money = 600, Supplies = 20, Stage = 8, Level = 2 },
        new() { Upgrade = Upgrade.RitualChamber, Name = "Ritual Chamber", Effect = "5 essence a day; rites yield half as much again.", Money = 1200, Supplies = 40, Stage = 12, Level = 3 },
        new() { Upgrade = Upgrade.Armory, Name = "Armory", Effect = "Followers strike a third harder.", Money = 1500, Supplies = 40, Stage = 14, Level = 3 },
        new() { Upgrade = Upgrade.BroadcastBooth, Name = "Broadcast Booth", Effect = "Propaganda is a third stronger.", Money = 2000, Supplies = 40, Stage = 17, Level = 3 },
    ];

    /// <inheritdoc />
    public SanctumLevel Get(int level)
        => Levels[Math.Clamp(level, 1, Levels.Count) - 1];
}
