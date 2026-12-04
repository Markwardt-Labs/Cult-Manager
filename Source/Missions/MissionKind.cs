namespace Markwardt.CultManager;

/// <summary>
/// Every order the cult can give.
/// </summary>
internal enum MissionKind
{
    /// <summary>Beg for change.</summary>
    Beg,

    /// <summary>Meet somebody and learn what they need.</summary>
    Talk,

    /// <summary>Small talk with somebody already known.</summary>
    Chat,

    /// <summary>Search the trash.</summary>
    Dig,

    /// <summary>Buy somebody a coffee.</summary>
    GiftCoffee,

    /// <summary>Buy somebody a hot meal.</summary>
    GiftMeal,

    /// <summary>A rite for one person.</summary>
    Ritual,

    /// <summary>Hand out pamphlets.</summary>
    Pamphlets,

    /// <summary>Print more pamphlets.</summary>
    Print,

    /// <summary>Honest work for pay.</summary>
    OddJobs,

    /// <summary>Go door to door.</summary>
    DoorKnocking,

    /// <summary>An evening meeting for the curious.</summary>
    Meeting,

    /// <summary>A thoughtful present.</summary>
    GiftPresent,

    /// <summary>Preach in public.</summary>
    Sermon,

    /// <summary>Pass the collection plate.</summary>
    Collection,

    /// <summary>Sell cakes.</summary>
    BakeSale,

    /// <summary>A rite for several at once.</summary>
    Vigil,

    /// <summary>Listen to the lonely at a bar.</summary>
    NightRecruiting,

    /// <summary>Gather building materials.</summary>
    Scavenge,

    /// <summary>Steal from a shop.</summary>
    Shoplift,

    /// <summary>Pick pockets.</summary>
    Pickpocket,

    /// <summary>Buy followers out of jail.</summary>
    Bail,

    /// <summary>Break into a home.</summary>
    Burglary,

    /// <summary>A lavish gift.</summary>
    GiftLavish,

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

    /// <summary>Collect essence from graves.</summary>
    Reagents,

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
