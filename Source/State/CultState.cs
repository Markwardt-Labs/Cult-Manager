namespace Markwardt.CultManager;

/// <summary>
/// Everything the cult holds and has done.
/// </summary>
internal sealed class CultState
{
    /// <summary>Gets or sets the money in hand.</summary>
    public int Money { get; set; } = 40;

    /// <summary>Gets or sets the stock of supplies.</summary>
    public int Supplies { get; set; }

    /// <summary>Gets or sets the stack of pamphlets.</summary>
    public int Pamphlets { get; set; } = 30;

    /// <summary>Gets or sets the dark essence gathered.</summary>
    public int Essence { get; set; }

    /// <summary>Gets or sets police attention, 0 to 100.</summary>
    public double Heat { get; set; }

    /// <summary>Gets or sets the sanctum level, 1 to 4.</summary>
    public int SanctumLevel { get; set; } = 1;

    /// <summary>Gets or sets the rooms fitted.</summary>
    public HashSet<Upgrade> Upgrades { get; set; } = [];

    /// <summary>Gets or sets the relics held.</summary>
    public HashSet<Relic> Relics { get; set; } = [];

    /// <summary>Gets or sets the god sworn to.</summary>
    public Patron Patron { get; set; }

    /// <summary>Gets or sets the stage reached, 1 to 20.</summary>
    public int Stage { get; set; } = 1;

    /// <summary>Gets or sets the deeds done.</summary>
    public Dictionary<Counter, int> Counters { get; set; } = [];

    /// <summary>Gets or sets the businesses paying protection.</summary>
    public HashSet<int> Protected { get; set; } = [];

    /// <summary>Gets or sets the businesses owned.</summary>
    public HashSet<int> Owned { get; set; } = [];

    /// <summary>Gets or sets how many of the town's two voices, radio and newspaper, are owned.</summary>
    public int Voices { get; set; }

    /// <summary>Gets or sets the officials under the cult's thumb.</summary>
    public HashSet<int> Blackmailed { get; set; } = [];

    /// <summary>Gets or sets the billboards carrying the cult's message.</summary>
    public HashSet<int> Billboards { get; set; } = [];

    /// <summary>Gets or sets the propaganda on air.</summary>
    public Campaign Campaign { get; set; }

    /// <summary>Gets or sets whether the mayor is the cult's.</summary>
    public bool ElectionWon { get; set; }

    /// <summary>Gets or sets the day of the last police raid.</summary>
    public int LastRaidDay { get; set; }

    /// <summary>Gets or sets the day the collection plate last went round.</summary>
    public int LastCollectionDay { get; set; }

    /// <summary>Gets or sets the game minute each spell is ready again, by spell name.</summary>
    public Dictionary<string, double> SpellReady { get; set; } = [];

    /// <summary>
    /// Gets how often a deed was done.
    /// </summary>
    /// <param name="counter">The deed.</param>
    /// <returns>The count.</returns>
    public int Count(Counter counter)
        => Counters.GetValueOrDefault(counter);

    /// <summary>
    /// Records a deed.
    /// </summary>
    /// <param name="counter">The deed.</param>
    public void Tally(Counter counter)
        => Counters[counter] = Count(counter) + 1;
}
