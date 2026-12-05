namespace Markwardt.CultManager;

/// <summary>
/// What a room is for, which decides how it is furnished.
/// </summary>
internal enum RoomUse
{
    /// <summary>An entrance hall or landing.</summary>
    Lobby,

    /// <summary>A passage between rooms.</summary>
    Corridor,

    /// <summary>One lodger's motel room.</summary>
    Unit,

    /// <summary>The cult's own room in a motel or apartment house.</summary>
    Shrine,

    /// <summary>The main hall of the cult's own house.</summary>
    Sanctum,

    /// <summary>Beds for the faithful.</summary>
    Dorm,

    /// <summary>Candles and a place for rites.</summary>
    Ritual,

    /// <summary>A family's living room.</summary>
    Living,

    /// <summary>A kitchen.</summary>
    Kitchen,

    /// <summary>A bedroom of a house.</summary>
    Bedroom,

    /// <summary>A bathroom of a home.</summary>
    Washroom,

    /// <summary>The toilets of a public place.</summary>
    Restroom,

    /// <summary>A room for the household's laundry.</summary>
    Utility,

    /// <summary>A dining room.</summary>
    DiningRoom,

    /// <summary>A study with a desk and books.</summary>
    Study,

    /// <summary>A room to take one's ease in, with company.</summary>
    Lounge,

    /// <summary>A cinema's front hall, with its sweets and amusements.</summary>
    Foyer,

    /// <summary>Running machines and punching bags.</summary>
    Cardio,

    /// <summary>Stands of fresh food and cold cabinets.</summary>
    Grocery,

    /// <summary>Where goods are loaded and unloaded.</summary>
    Loading,

    /// <summary>A diner's counter and tables.</summary>
    Dining,

    /// <summary>A bar's counter, tables and pool.</summary>
    Barroom,

    /// <summary>A drinks counter.</summary>
    Servery,

    /// <summary>A dance floor.</summary>
    Dance,

    /// <summary>Shelves of goods and a counter.</summary>
    Shop,

    /// <summary>A big shop with checkouts.</summary>
    Market,

    /// <summary>Washing machines to hire.</summary>
    Laundry,

    /// <summary>Boxes put by.</summary>
    Store,

    /// <summary>Rows of crates.</summary>
    Racks,

    /// <summary>Desks.</summary>
    Office,

    /// <summary>Workbenches.</summary>
    Workshop,

    /// <summary>Cars on lifts.</summary>
    Garage,

    /// <summary>A public hall with counters.</summary>
    Counters,

    /// <summary>A strongroom.</summary>
    Vault,

    /// <summary>A mayor's or a chief's office.</summary>
    Chief,

    /// <summary>A long table to sit round.</summary>
    Council,

    /// <summary>The lockup, which has no way out.</summary>
    Cells,

    /// <summary>Lockers.</summary>
    Lockers,

    /// <summary>Where fire engines are seen to.</summary>
    Bay,

    /// <summary>Bunks for those on duty.</summary>
    Bunks,

    /// <summary>A table to eat at.</summary>
    Mess,

    /// <summary>A church's altar and pews.</summary>
    Sanctuary,

    /// <summary>A classroom.</summary>
    Classroom,

    /// <summary>Bookshelves.</summary>
    Stacks,

    /// <summary>Tables to read at.</summary>
    Reading,

    /// <summary>Where the sick are seen.</summary>
    Exam,

    /// <summary>Hospital beds.</summary>
    Ward,

    /// <summary>A reception and seats to wait on.</summary>
    Waiting,

    /// <summary>A broadcasting studio.</summary>
    Studio,

    /// <summary>A printing press.</summary>
    Press,

    /// <summary>Pigeonholes for sorting mail.</summary>
    Sorting,

    /// <summary>Factory machines.</summary>
    Machines,

    /// <summary>A bedroll and what little else somebody owns.</summary>
    Camp,

    /// <summary>Seats before a movie screen.</summary>
    Screen,

    /// <summary>Benches and bars to train at.</summary>
    Weights,
}
