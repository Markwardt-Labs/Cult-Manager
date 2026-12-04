namespace Markwardt.CultManager;

/// <summary>
/// The things that can happen to the cult unasked.
/// </summary>
internal enum HappeningKind
{
    /// <summary>A dropped wallet.</summary>
    LostWallet,

    /// <summary>Relatives come for a follower.</summary>
    WorriedFamily,

    /// <summary>A follower wavers.</summary>
    Doubts,

    /// <summary>Another preacher speaks against the cult.</summary>
    RivalPreacher,

    /// <summary>Flyers the print shop threw out.</summary>
    Misprints,

    /// <summary>The town holds its fair.</summary>
    FoundersFair,

    /// <summary>The church collects for its pantry.</summary>
    ChurchDrive,

    /// <summary>Wind takes the roof.</summary>
    Storm,

    /// <summary>Money arrives from nobody.</summary>
    Envelope,

    /// <summary>The paper asks questions.</summary>
    Reporter,

    /// <summary>The county counts the sleepers.</summary>
    Inspector,

    /// <summary>A detective will deal.</summary>
    Detective,

    /// <summary>Something shows over the water.</summary>
    Lights,

    /// <summary>Several followers dream alike.</summary>
    SharedDream,

    /// <summary>The town hall takes questions.</summary>
    CandidatesEvening,
}
