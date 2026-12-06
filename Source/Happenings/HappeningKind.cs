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

    /// <summary>Funds arrive from nobody.</summary>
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

    /// <summary>A dog attaches itself to the prophet.</summary>
    StrayDog,

    /// <summary>The county shelter closes for a while.</summary>
    ShutShelter,

    /// <summary>A follower's birthday comes round.</summary>
    Birthday,

    /// <summary>Funds are missing from the takings.</summary>
    LightTin,

    /// <summary>A farmer offers a day's work.</summary>
    FieldWork,

    /// <summary>Somebody photographs the home.</summary>
    ParkedCar,

    /// <summary>The home is burgled.</summary>
    BreakIn,

    /// <summary>The taps run salt.</summary>
    SaltTaps,

    /// <summary>The patron wants a gift.</summary>
    PatronsDue,

    /// <summary>A billboard is defaced.</summary>
    PaintedSign,

    /// <summary>Strangers wait outside the compound.</summary>
    GateCrowd,

    /// <summary>An officer hurt by the faithful is still in hospital.</summary>
    HurtSergeant,

    /// <summary>The town council wants a word about the budget.</summary>
    BudgetVote,

    /// <summary>The transmitter burns out.</summary>
    Transmitter,

    /// <summary>A newspaper from the city sends somebody.</summary>
    CityPress,

    /// <summary>The water rises over the lake road.</summary>
    RisingWater,

    /// <summary>The next town writes to ask for a visit.</summary>
    LetterFromAway,

    /// <summary>A follower gathers others about them.</summary>
    Splinter,

    /// <summary>The faithful count what they have given up.</summary>
    Murmurs,

    /// <summary>A follower asks after those given to the dark.</summary>
    WhereTheyWent,

    /// <summary>A follower's husband or wife outside the flock asks questions.</summary>
    OtherHalf,

    /// <summary>A married pair of followers ask to be wed again.</summary>
    Vows,

    /// <summary>A follower writes from jail.</summary>
    CellLetter,

    /// <summary>A follower is set upon while out begging or handing out pamphlets.</summary>
    Jeered,

    /// <summary>The neighbors have had enough of the chanting.</summary>
    Complaints,

    /// <summary>The power fails.</summary>
    Blackout,

    /// <summary>A retiree offers their savings.</summary>
    LastWill,

    /// <summary>Somebody wants to make a film about the cult.</summary>
    FilmCrew,

    /// <summary>The valley's harvest fair has a spare table.</summary>
    HarvestFair,

    /// <summary>The paper's letters page runs against the cult.</summary>
    LettersPage,

    /// <summary>A stranger asks at the door for a meal.</summary>
    HungryCaller,

    /// <summary>A follower asks the faithful to sit up for a relative's anniversary.</summary>
    Anniversary,

    /// <summary>A pilgrim has walked a long way to see the Codex.</summary>
    Pilgrim,

    /// <summary>A shopkeeper in the valley still will not hang the cult's sign.</summary>
    Holdout,

    /// <summary>A cold snap makes the faithful ask for more blankets.</summary>
    ColdSnap,

    /// <summary>Money goes missing from the collection plate.</summary>
    ShortPlate,

    /// <summary>A visiting choir offers to sing for the cult.</summary>
    Choir,

    /// <summary>A street musician plays outside and draws a crowd.</summary>
    Busker,

    /// <summary>A heatwave wilts the faithful.</summary>
    Heatwave,

    /// <summary>A traveler has lost the trail into the valley.</summary>
    LostHiker,

    /// <summary>A neighbor's chimney catches fire.</summary>
    ChimneyFire,

    /// <summary>The church raffle is short of prizes.</summary>
    Raffle,

    /// <summary>A follower is found walking in their sleep.</summary>
    Sleepwalker,

    /// <summary>A troupe of players sets up in the square.</summary>
    StreetTheatre,

    /// <summary>A water main bursts on the street.</summary>
    BurstMain,

    /// <summary>Somebody new has moved onto the street.</summary>
    NewNeighbor,

    /// <summary>A neighbor's cat has been missing for a week.</summary>
    LostCat,

    /// <summary>A funeral passes down the street.</summary>
    Funeral,

    /// <summary>Somebody has sprayed the cult's symbol on a wall.</summary>
    Graffiti,

    /// <summary>The school's bake sale is short of buyers.</summary>
    BakeSale,

    /// <summary>A driver is stranded with a flat tyre.</summary>
    FlatTyre,

    /// <summary>A marching band comes down the main street.</summary>
    MarchingBand,

    /// <summary>A stranger in a suit is stuck in a lift with the faithful.</summary>
    StuckLift,

    /// <summary>A company's people are laid off on the pavement.</summary>
    Layoffs,

    /// <summary>A window cleaner hangs from a tower with an opinion.</summary>
    WindowCleaner,

    /// <summary>One of the cult's pamphlets lies in a gutter.</summary>
    GutterPamphlet,

    /// <summary>A mild man from the tax office asks to see the books.</summary>
    Auditor,

    /// <summary>A child asks what the symbol on the banner means.</summary>
    ChildsQuestion,

    /// <summary>A line of black cars stops at the cult's door.</summary>
    Motorcade,

    /// <summary>A tourist cannot find the way to anything.</summary>
    LostTourist,

    /// <summary>Two men are fighting outside a bar.</summary>
    StreetBrawl,

    /// <summary>A family is being put out with their furniture on the pavement.</summary>
    Eviction,

    /// <summary>A shopkeeper hands the cult a forged banknote.</summary>
    Counterfeit,

    /// <summary>A packed train platform is stalled and restless.</summary>
    RushHour,

    /// <summary>A cab driver recognizes the prophet from the news.</summary>
    Cabbie,

    /// <summary>A follower's cousin is up before the night magistrate.</summary>
    NightCourt,

    /// <summary>A rooftop party's host invites the cult to speak.</summary>
    RooftopParty,

    /// <summary>An invitation to a donors' gala arrives, engraved.</summary>
    Gala,
}
