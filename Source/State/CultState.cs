namespace Markwardt.CultManager;

/// <summary>
/// Everything the cult holds and has done.
/// </summary>
internal sealed class CultState
{
    /// <summary>Gets or sets the funds in hand.</summary>
    public int Funds { get; set; }

    /// <summary>Gets or sets the stock of supplies.</summary>
    public int Supplies { get; set; }

    /// <summary>Gets or sets the stack of pamphlets.</summary>
    public int Pamphlets { get; set; }

    /// <summary>Gets or sets the dark essence gathered.</summary>
    public int Essence { get; set; }

    /// <summary>Gets or sets police attention, 0 to 100.</summary>
    public double Heat { get; set; }

    /// <summary>Gets or sets the sanctum level, 0 for the park bench to 6 for the Black Temple.</summary>
    public int SanctumLevel { get; set; }

    /// <summary>Gets or sets the good works paid for.</summary>
    public HashSet<PublicWork> Works { get; set; } = [];

    /// <summary>Gets or sets the rooms fitted.</summary>
    public HashSet<Upgrade> Upgrades { get; set; } = [];

    /// <summary>Gets or sets the relics held.</summary>
    public HashSet<Relic> Relics { get; set; } = [];

    /// <summary>Gets or sets the god sworn to.</summary>
    public Patron Patron { get; set; }

    /// <summary>Gets or sets the reputation level reached, one ladder for the valley and the city both.</summary>
    public int ReputationLevel { get; set; } = 1;

    /// <summary>Gets or sets the reputation earned toward the next level.</summary>
    public int Reputation { get; set; }

    /// <summary>Gets or sets how many of the faithful the cult's home in the valley holds, which is what it has room for wherever else it goes.</summary>
    public int Housing { get; set; }

    /// <summary>Gets or sets who is lined up to be won over, in the order they are to be seen to.</summary>
    public List<int> Listed { get; set; } = [];

    /// <summary>Gets or sets the deeds done.</summary>
    public Dictionary<Counter, int> Counters { get; set; } = [];

    /// <summary>Gets or sets the businesses paying protection.</summary>
    public HashSet<int> Protected { get; set; } = [];

    /// <summary>Gets or sets the officials under the cult's thumb.</summary>
    public HashSet<int> Blackmailed { get; set; } = [];

    /// <summary>Gets or sets the billboards carrying the cult's message.</summary>
    public HashSet<int> Billboards { get; set; } = [];

    /// <summary>Gets or sets the propaganda on air.</summary>
    public Campaign Campaign { get; set; }

    /// <summary>Gets or sets whether a campaign has been on air since the last bill for one.</summary>
    public bool CampaignOwed { get; set; }

    /// <summary>Gets or sets the hours order has been called for since the last midnight.</summary>
    public int CalmingHours { get; set; }

    /// <summary>Gets or sets the evening of the last meeting.</summary>
    public int LastMeetingDay { get; set; }

    /// <summary>Gets or sets the evening of the last vigil.</summary>
    public int LastVigilDay { get; set; }

    /// <summary>Gets or sets whether the mayor is the cult's.</summary>
    public bool ElectionWon { get; set; }

    /// <summary>Gets or sets the day it was last said that somebody would join if there were room.</summary>
    public int FullNoticeDay { get; set; }

    /// <summary>Gets or sets the day of the last police raid.</summary>
    public int LastRaidDay { get; set; }

    /// <summary>Gets or sets the day the collection plate last went round.</summary>
    public int LastCollectionDay { get; set; }

    /// <summary>Gets or sets the day from which the bank's vault is worth robbing again.</summary>
    public int VaultDay { get; set; }

    /// <summary>Gets or sets the day before which the police are too bruised to raid.</summary>
    public int RaidsHeldTo { get; set; }

    /// <summary>Gets or sets the evening each mission that happens once an evening was last sent, by mission name.</summary>
    public Dictionary<string, int> Evenings { get; set; } = [];

    /// <summary>Gets or sets the evening a good work was last paid for.</summary>
    public int LastWorkDay { get; set; }

    /// <summary>Gets or sets the game minute from which the patrols come out again to be ambushed.</summary>
    public double PatrolsOutAt { get; set; }

    /// <summary>Gets or sets the game minute each spell is ready again, by spell name.</summary>
    public Dictionary<string, double> SpellReady { get; set; } = [];

    /// <summary>
    /// Gets or sets how deep into the dark magic the cult has gone, 0 to 4.
    /// </summary>
    public int DarkLevel { get; set; }

    /// <summary>
    /// Gets or sets how much of the prophet's skill from a greater reputation has been added.
    /// </summary>
    public int GrownRenown { get; set; }

    /// <summary>
    /// Gets or sets how many depths of dark magic have been added to the prophet's skills.
    /// </summary>
    public int GrownDepth { get; set; }

    /// <summary>
    /// Gets or sets when each business or organization power can next be used, by name.
    /// </summary>
    public Dictionary<string, double> PowerReady { get; set; } = [];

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

    /// <summary>
    /// Takes up what the cult carries from place to place: its means, its patron, the Codex and what it has learned from it.
    /// </summary>
    /// <param name="other">The cult as it was where it came from.</param>
    public void Carry(CultState other)
    {
        Funds = other.Funds;
        Supplies = other.Supplies;
        Pamphlets = other.Pamphlets;
        Essence = other.Essence;
        Patron = other.Patron;
        DarkLevel = other.DarkLevel;
        GrownRenown = other.GrownRenown;
        GrownDepth = other.GrownDepth;
        ReputationLevel = other.ReputationLevel;
        Reputation = other.Reputation;
        Relics = [.. other.Relics];
        Counters = new(other.Counters);
        SpellReady = new(other.SpellReady);
        PowerReady = new(other.PowerReady);
    }
}
