namespace Markwardt.CultManager;

/// <summary>
/// A part of the game that stays out of sight until its reputation level, so the player meets a few things at a time.
/// </summary>
internal enum Feature
{
    /// <summary>Controls for the speed of time.</summary>
    Speed,

    /// <summary>The list of people who might be won.</summary>
    Prospects,

    /// <summary>Rites, and the count of followers.</summary>
    Faithful,

    /// <summary>Somewhere to live, and moving up from it.</summary>
    Home,

    /// <summary>The list of followers.</summary>
    Followers,

    /// <summary>What midnight will bring: the nightly accounts and loyalty.</summary>
    Accounts,

    /// <summary>The map of the whole town.</summary>
    Map,

    /// <summary>Planned missions with teams.</summary>
    Missions,

    /// <summary>The skills people have.</summary>
    Skills,

    /// <summary>Pamphlets to hand out.</summary>
    Pamphlets,

    /// <summary>Supplies, which followers also eat.</summary>
    Supplies,

    /// <summary>The panel of duties followers can be kept at.</summary>
    Duties,

    /// <summary>The supply panel, with what each day brings in and uses up.</summary>
    SupplyPanel,

    /// <summary>Police attention.</summary>
    Heat,

    /// <summary>Businesses and organizations under the cult's control.</summary>
    Town,

    /// <summary>The dark magic and its price.</summary>
    DarkArts,

    /// <summary>Raising followers to higher rank.</summary>
    Ranks,

    /// <summary>The support of the whole town.</summary>
    Support,

    /// <summary>The map of the world, and journeys over it.</summary>
    World,

    /// <summary>The state of the city: its districts, rivals and secrets.</summary>
    City,
}
