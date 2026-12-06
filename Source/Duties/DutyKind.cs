namespace Markwardt.CultManager;

/// <summary>
/// Something the prophet or a follower keeps at until told otherwise.
/// </summary>
internal enum DutyKind
{
    /// <summary>Begging for funds.</summary>
    Beg,

    /// <summary>Searching trash, which finds the overlooked, a few funds and some supplies.</summary>
    Dig,

    /// <summary>Watching a place, which finds ordinary folk.</summary>
    StakeOut,

    /// <summary>Buying talk from neighbors, which finds the respected.</summary>
    AskAround,

    /// <summary>Paying informants, which finds the influential.</summary>
    Informant,

    /// <summary>Listening in on telephones, which finds even the powerful.</summary>
    Wiretap,

    /// <summary>Honest labor for pay.</summary>
    OddJobs,

    /// <summary>Handing pamphlets to passers-by.</summary>
    Pamphlets,

    /// <summary>Printing pamphlets.</summary>
    Print,

    /// <summary>Knocking on doors.</summary>
    DoorKnocking,

    /// <summary>Preaching in the open.</summary>
    Sermon,

    /// <summary>Selling baking.</summary>
    BakeSale,

    /// <summary>Singing for coins on the sidewalk.</summary>
    Busk,

    /// <summary>Buying rounds for the lonely.</summary>
    NightRecruiting,

    /// <summary>Gathering building materials.</summary>
    Scavenge,

    /// <summary>Taking things from shops.</summary>
    Shoplift,

    /// <summary>Picking pockets.</summary>
    Pickpocket,

    /// <summary>Gathering essence from graves.</summary>
    Reagents,

    /// <summary>Winning one person's trust.</summary>
    Befriend,

    /// <summary>Holding rites for one person until they join.</summary>
    Rite,
}
