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
        new() { Level = 0, Name = "Park Bench", Phrase = "a park bench", Capacity = 1, ReputationLevel = 1, Upkeep = 0 },
        new() { Level = 1, Name = "Motel Room", Phrase = "a motel room", Capacity = 3, Funds = 30, ReputationLevel = 3, Upkeep = 4 },
        new() { Level = 2, Name = "Apartment", Phrase = "an apartment", Capacity = 6, Funds = 900, ReputationLevel = 4, Upkeep = 60 },
        new() { Level = 3, Name = "Rented Shack", Phrase = "the shack", Capacity = 12, Funds = 2500, Supplies = 15, ReputationLevel = 5, Upkeep = 100 },
        new() { Level = 4, Name = "Meeting House", Phrase = "the Meeting House", Capacity = 20, Funds = 37500, Supplies = 30, ReputationLevel = 7, Upkeep = 1000 },
        new() { Level = 5, Name = "Compound", Phrase = "the Compound", Capacity = 32, Funds = 400000, Supplies = 60, ReputationLevel = 10, Upkeep = 9000 },
        new() { Level = 6, Name = "Black Temple", Phrase = "the Black Temple", Capacity = 56, Funds = 1000000, Supplies = 100, ReputationLevel = 12, Upkeep = 20000 },
    ];

    /// <inheritdoc />
    public IReadOnlyList<UpgradeDefinition> Upgrades { get; } =
    [
        new() { Upgrade = Upgrade.PrintingPress, Name = "Printing Press", Effect = $"20{Icon.Pamphlets.Glyph} a day, and printing at home.", Funds = 500, Supplies = 8, ReputationLevel = 5 },
        new() { Upgrade = Upgrade.Pantry, Name = "Pantry", Effect = $"4{Icon.Supplies.Glyph} a day.", Funds = 600, Supplies = 5, ReputationLevel = 5 },
        new() { Upgrade = Upgrade.Dormitory, Name = "Dormitory", Effect = "Room for 8 more followers; loyalty grows faster.", Funds = 8750, Supplies = 15, ReputationLevel = 7 },
        new() { Upgrade = Upgrade.Safehouse, Name = "Safehouse", Effect = $"{Icon.Heat.Glyph} cools 6 more a day, and arrested followers are held half as long.", Funds = 50000, Supplies = 20, ReputationLevel = 8 },
        new() { Upgrade = Upgrade.TrainingYard, Name = "Training Yard", Effect = "Followers learn faster and fight harder.", Funds = 12500, Supplies = 20, ReputationLevel = 7 },
        new() { Upgrade = Upgrade.RitualChamber, Name = "Ritual Chamber", Effect = $"Rites take hold faster and the Midnight Rite yields half as much again; 5{Icon.Essence.Glyph} a day.", Funds = 120000, Supplies = 40, ReputationLevel = 9 },
        new() { Upgrade = Upgrade.Armory, Name = "Armory", Effect = "Followers strike a third harder.", Funds = 150000, Supplies = 40, ReputationLevel = 10 },
        new() { Upgrade = Upgrade.BroadcastBooth, Name = "Broadcast Booth", Effect = "Propaganda is a third stronger.", Funds = 200000, Supplies = 40, ReputationLevel = 11 },
        new() { Upgrade = Upgrade.Infirmary, Name = "Infirmary", Effect = "The hurt among the faithful mend in a quarter of the time.", Funds = 25000, Supplies = 25, ReputationLevel = 8 },
        new() { Upgrade = Upgrade.Watchtower, Name = "Watchtower", Effect = "Raiders are seen coming: two fewer of them, and the valley holds half as well again while you are away.", Funds = 75000, Supplies = 30, ReputationLevel = 9 },
    ];

    /// <inheritdoc />
    public SanctumLevel Get(int level)
        => Levels[Math.Clamp(level, 0, Levels.Count - 1)];
}
