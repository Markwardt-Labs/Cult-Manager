namespace Markwardt.CultManager;

/// <summary>
/// A small thing standing in town. The names match their sprite files.
/// </summary>
internal enum PropKind
{
    /// <summary>An oak.</summary>
    TreeOak,

    /// <summary>A pine.</summary>
    TreePine,

    /// <summary>A birch.</summary>
    TreeBirch,

    /// <summary>A tree in autumn color.</summary>
    TreeAutumn,

    /// <summary>A dead tree.</summary>
    TreeDead,

    /// <summary>A bush.</summary>
    Bush,

    /// <summary>A flower bed.</summary>
    Flowers,

    /// <summary>A street lamp.</summary>
    StreetLight,

    /// <summary>A traffic light.</summary>
    TrafficLight,

    /// <summary>A fire hydrant.</summary>
    Hydrant,

    /// <summary>A bench.</summary>
    Bench,

    /// <summary>A mailbox.</summary>
    Mailbox,

    /// <summary>A trash can.</summary>
    TrashCan,

    /// <summary>A dumpster.</summary>
    Dumpster,

    /// <summary>A power pole.</summary>
    PowerPole,

    /// <summary>Fence running along X.</summary>
    FenceX,

    /// <summary>Fence running along Y.</summary>
    FenceY,

    /// <summary>The square's fountain.</summary>
    Fountain,

    /// <summary>The park's gazebo.</summary>
    Gazebo,

    /// <summary>A rounded headstone.</summary>
    Gravestone1,

    /// <summary>A square headstone.</summary>
    Gravestone2,

    /// <summary>A grave cross.</summary>
    GraveCross,

    /// <summary>An advertising billboard.</summary>
    Billboard,

    /// <summary>A billboard carrying the cult's message.</summary>
    BillboardCult,

    /// <summary>A crate to preach from.</summary>
    Soapbox,

    /// <summary>A newspaper stand.</summary>
    NewsStand,

    /// <summary>A picnic table.</summary>
    PicnicTable,

    /// <summary>A rock.</summary>
    Rock,

    /// <summary>A chalked ritual circle.</summary>
    RitualCircle,

    /// <summary>Candles.</summary>
    Candles,

    /// <summary>A barrel.</summary>
    Barrel,

    /// <summary>Stacked crates.</summary>
    Crates,

    /// <summary>A garden shed.</summary>
    Shed,

    /// <summary>A back yard pool.</summary>
    Pool,

    /// <summary>A bed of vegetables.</summary>
    VegetableBed,

    /// <summary>Washing on a line.</summary>
    Clothesline,

    /// <summary>A table under an umbrella with chairs.</summary>
    PatioSet,

    /// <summary>A barbecue.</summary>
    Grill,

    /// <summary>Stacked firewood.</summary>
    WoodPile,

    /// <summary>A kennel.</summary>
    Doghouse,

    /// <summary>A bird bath.</summary>
    Birdbath,

    /// <summary>A folding chair.</summary>
    LawnChair,

    /// <summary>Hedge running along X.</summary>
    HedgeX,

    /// <summary>Hedge running along Y.</summary>
    HedgeY,

    /// <summary>A planter.</summary>
    Planter,

    /// <summary>A bed of red flowers.</summary>
    FlowersRed,

    /// <summary>A bed of blue flowers.</summary>
    FlowersBlue,

    /// <summary>A clipped bush.</summary>
    BushRound,

    /// <summary>A plastic flamingo.</summary>
    Flamingo,

    /// <summary>A propane tank.</summary>
    PropaneTank,

    /// <summary>A maple.</summary>
    TreeMaple,

    /// <summary>A young tree.</summary>
    TreeSapling,

    /// <summary>A stump.</summary>
    Stump,

    /// <summary>A fallen log.</summary>
    Log,

    /// <summary>Long grass.</summary>
    TallGrass,

    /// <summary>Reeds by water.</summary>
    Reeds,

    /// <summary>A stone statue.</summary>
    Statue,

    /// <summary>A memorial obelisk.</summary>
    Obelisk,

    /// <summary>A grave angel.</summary>
    AngelStatue,

    /// <summary>A family crypt.</summary>
    Crypt,

    /// <summary>A parking meter.</summary>
    ParkingMeter,

    /// <summary>A bus shelter.</summary>
    BusShelter,

    /// <summary>A phone booth.</summary>
    PhoneBooth,

    /// <summary>A pavement table with a parasol.</summary>
    CafeTable,

    /// <summary>A vending machine.</summary>
    VendingMachine,

    /// <summary>A bollard.</summary>
    Bollard,

    /// <summary>A bicycle rack.</summary>
    BikeRack,

    /// <summary>A stop sign.</summary>
    StopSign,

    /// <summary>A traffic cone.</summary>
    TrafficCone,

    /// <summary>A planter on the pavement.</summary>
    StreetPlanter,

    /// <summary>A cash machine.</summary>
    Atm,

    /// <summary>A pavement sign.</summary>
    SandwichBoard,

    /// <summary>Stacked pallets.</summary>
    Pallets,

    /// <summary>A stack of pipes.</summary>
    Pipes,

    /// <summary>A shipping container.</summary>
    Container,

    /// <summary>A storage tank.</summary>
    StorageTank,

    /// <summary>A pile of tyres.</summary>
    TyrePile,

    /// <summary>A campfire.</summary>
    Campfire,

    /// <summary>A lean-to under a tarp.</summary>
    Tarp,

    /// <summary>A stray shopping cart.</summary>
    ShoppingCart,

    /// <summary>Flattened boxes and bags.</summary>
    Cardboard,

    /// <summary>Black bags heaped at the curb.</summary>
    TrashBags,

    /// <summary>A spilled heap of rubbish.</summary>
    GarbagePile,

    /// <summary>Wrappers, cans and newspaper blown about.</summary>
    Litter,

    /// <summary>A public bin that has not been emptied in a week.</summary>
    OverflowingBin,

    /// <summary>A coin-operated newspaper box.</summary>
    NewsBox,

    /// <summary>A manhole breathing steam.</summary>
    SteamVent,

    /// <summary>The stairs down to the subway.</summary>
    SubwayEntrance,

    /// <summary>A hot dog cart.</summary>
    HotdogCart,

    /// <summary>A street tree in an iron grate.</summary>
    StreetTree,

    /// <summary>A concrete barrier.</summary>
    JerseyBarrier,

    /// <summary>A stall serving soup, the cult's soup kitchen.</summary>
    SoupStall,

    /// <summary>A marquee with cots and a drip stand, the cult's clinic wing.</summary>
    FieldClinic,

    /// <summary>A granite marker with a badge and flowers, for the police pension fund.</summary>
    PoliceMemorial,

    /// <summary>Swings, a slide and a sandbox.</summary>
    Playground,

    /// <summary>A book kiosk with a bench, the cult's reading room.</summary>
    ReadingKiosk,

    /// <summary>Raised beds of vegetables behind a scarecrow, the cult's community garden.</summary>
    CommunityGarden,

    /// <summary>A stall under a striped awning, set up in the town square for the Saturday market.</summary>
    MarketStall,

    /// <summary>A car left standing along X. It is drawn from the car sheet.</summary>
    ParkedAlongX,

    /// <summary>A car left standing along Y. It is drawn from the car sheet.</summary>
    ParkedAlongY,

    /// <summary>A car in a parking stall. It is drawn from the car sheet.</summary>
    ParkedInStall,
}
