namespace Markwardt.CultManager;

/// <summary>
/// A major task that builds the cult's reputation, while the cult's reputation is at the level that counts it.
/// </summary>
internal enum Deed
{
    /// <summary>An investigation finding somebody out.</summary>
    Discovery,

    /// <summary>Somebody joining the faithful.</summary>
    Convert,

    /// <summary>The cult moving into a bigger home.</summary>
    MoveIn,

    /// <summary>An evening meeting with guests.</summary>
    Meeting,

    /// <summary>A vigil with guests.</summary>
    Vigil,

    /// <summary>A house burgled.</summary>
    Burglary,

    /// <summary>A business made to pay protection.</summary>
    Racket,

    /// <summary>The head of a business or office joining the faithful.</summary>
    Takeover,

    /// <summary>Contraband moved.</summary>
    Smuggling,

    /// <summary>The bank robbed.</summary>
    BankJob,

    /// <summary>The Black Codex taken.</summary>
    Codex,

    /// <summary>An offering accepted.</summary>
    Offering,

    /// <summary>A midnight rite answered.</summary>
    MidnightRite,

    /// <summary>A fight with a patrol won.</summary>
    Ambush,

    /// <summary>A curse laid.</summary>
    Curse,

    /// <summary>The precinct stormed.</summary>
    StormPrecinct,

    /// <summary>An official blackmailed.</summary>
    Blackmail,

    /// <summary>A billboard raised.</summary>
    Billboard,

    /// <summary>A good work paid for.</summary>
    GoodWorks,

    /// <summary>A great rally held.</summary>
    Rally,

    /// <summary>The election won.</summary>
    Election,

    /// <summary>The Final Rite performed.</summary>
    FinalRite,

    /// <summary>A district of the city staked out.</summary>
    Claim,

    /// <summary>Something found out about the cult's enemies in the city.</summary>
    Scout,

    /// <summary>A rival cult beaten in its own district.</summary>
    Turf,

    /// <summary>A rival's home town stormed.</summary>
    Assault,

    /// <summary>A raid on the valley beaten off.</summary>
    Defence,

    /// <summary>The order's cathedral stormed.</summary>
    Purge,

    /// <summary>Takes the road from the valley to the city.</summary>
    Journey,
}
