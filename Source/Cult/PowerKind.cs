namespace Markwardt.CultManager;

/// <summary>
/// A favour an organization under the cult's control can be asked for.
/// </summary>
internal enum PowerKind
{
    /// <summary>The police set jailed followers free.</summary>
    ReleasePrisoners,

    /// <summary>The mayor makes charges go away.</summary>
    DropCharges,

    /// <summary>The clinic patches up everybody laid up.</summary>
    HouseCalls,

    /// <summary>The newspaper runs a retraction that cools police attention.</summary>
    Retraction,

    /// <summary>The radio station airs the cult's message to the whole town.</summary>
    Broadcast,

    /// <summary>The supermarket hands out a food drive's supplies.</summary>
    FoodDrive,

    /// <summary>The library pulls the town's files on a few people nobody has found out about.</summary>
    Records,

    /// <summary>The church blesses the faithful, shoring up their loyalty.</summary>
    Blessing,
}
