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
    /// <param name="level">The level, 0 to 6.</param>
    /// <returns>Its facts.</returns>
    SanctumLevel Get(int level);
}

/// <inheritdoc />
internal sealed class SanctumCatalog : ISanctumCatalog
{
    /// <inheritdoc />
    public IReadOnlyList<SanctumLevel> Levels { get; } =
    [
        new() { Level = 0, Name = "Park Bench", Phrase = "a park bench", Capacity = 1, Stage = 1, Upkeep = 0 },
        new() { Level = 1, Name = "Motel Room", Phrase = "a motel room", Capacity = 3, Money = 30, Stage = 5, Upkeep = 4 },
        new() { Level = 2, Name = "Apartment", Phrase = "an apartment", Capacity = 6, Money = 180, Stage = 8, Upkeep = 12 },
        new() { Level = 3, Name = "Rented Shack", Phrase = "the shack", Capacity = 12, Money = 500, Supplies = 15, Stage = 10, Upkeep = 20 },
        new() { Level = 4, Name = "Meeting House", Phrase = "the Meeting House", Capacity = 20, Money = 1500, Supplies = 30, Stage = 13, Upkeep = 40 },
        new() { Level = 5, Name = "Compound", Phrase = "the Compound", Capacity = 32, Money = 4000, Supplies = 60, Stage = 20, Upkeep = 90 },
        new() { Level = 6, Name = "Black Temple", Phrase = "the Black Temple", Capacity = 56, Money = 10000, Supplies = 100, Stage = 25, Upkeep = 200 },
    ];

    /// <inheritdoc />
    public IReadOnlyList<UpgradeDefinition> Upgrades { get; } =
    [
        new() { Upgrade = Upgrade.PrintingPress, Name = "Printing Press", Effect = "20 pamphlets a day, and printing at home.", Money = 100, Supplies = 8, Stage = 10, Level = 3 },
        new() { Upgrade = Upgrade.Pantry, Name = "Pantry", Effect = "4 supplies a day.", Money = 120, Supplies = 5, Stage = 10, Level = 3 },
        new() { Upgrade = Upgrade.Dormitory, Name = "Dormitory", Effect = "Room for 8 more followers; loyalty grows faster.", Money = 350, Supplies = 15, Stage = 13, Level = 4 },
        new() { Upgrade = Upgrade.Safehouse, Name = "Safehouse", Effect = "Police attention cools 6 more a day.", Money = 500, Supplies = 20, Stage = 13, Level = 4 },
        new() { Upgrade = Upgrade.TrainingYard, Name = "Training Yard", Effect = "Followers learn faster and fight harder.", Money = 500, Supplies = 20, Stage = 14, Level = 4 },
        new() { Upgrade = Upgrade.RitualChamber, Name = "Ritual Chamber", Effect = "Rites take hold faster and the Midnight Rite yields half as much again; 5 essence a day.", Money = 1200, Supplies = 40, Stage = 20, Level = 5 },
        new() { Upgrade = Upgrade.Armory, Name = "Armory", Effect = "Followers strike a third harder.", Money = 1500, Supplies = 40, Stage = 20, Level = 5 },
        new() { Upgrade = Upgrade.BroadcastBooth, Name = "Broadcast Booth", Effect = "Propaganda is a third stronger.", Money = 2000, Supplies = 40, Stage = 23, Level = 5 },
    ];

    /// <inheritdoc />
    public SanctumLevel Get(int level)
        => Levels[Math.Clamp(level, 0, Levels.Count - 1)];
}
