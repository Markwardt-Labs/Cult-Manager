namespace Markwardt.CultManager;

/// <summary>
/// Every order the cult can give.
/// </summary>
internal enum MissionKind
{
    /// <summary>An evening meeting for the curious.</summary>
    Meeting,

    /// <summary>Pass the collection plate.</summary>
    Collection,

    /// <summary>A rite for several at once.</summary>
    Vigil,

    /// <summary>Buy followers out of jail.</summary>
    Bail,

    /// <summary>Break into a home.</summary>
    Burglary,

    /// <summary>Sell protection to a business.</summary>
    Racket,

    /// <summary>Move contraband.</summary>
    Smuggling,

    /// <summary>Rob the bank.</summary>
    BankJob,

    /// <summary>Steal the Black Codex.</summary>
    StealCodex,

    /// <summary>Give followers to the dark.</summary>
    Offering,

    /// <summary>A rite that draws essence.</summary>
    MidnightRite,

    /// <summary>Curse those who oppose the cult.</summary>
    Curse,

    /// <summary>Ambush a police patrol.</summary>
    Ambush,

    /// <summary>Free the jailed.</summary>
    Jailbreak,

    /// <summary>Attack the police station.</summary>
    StormPrecinct,

    /// <summary>Blackmail an official.</summary>
    Blackmail,

    /// <summary>Put the cult's message on a billboard.</summary>
    RaiseBillboard,

    /// <summary>Win the mayor's chair.</summary>
    Election,

    /// <summary>A great public rally.</summary>
    Rally,

    /// <summary>Take the town.</summary>
    FinalRite,
}
