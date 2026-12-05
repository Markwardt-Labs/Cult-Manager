namespace Markwardt.CultManager;

/// <summary>
/// A piece of furniture, in the order of the furniture sheet.
/// </summary>
internal enum FurnitureKind
{
    /// <summary>A shop or bar counter.</summary>
    Counter,

    /// <summary>A counter with a till.</summary>
    Register,

    /// <summary>A small round table.</summary>
    Table,

    /// <summary>A long table.</summary>
    LongTable,

    /// <summary>A chair.</summary>
    Chair,

    /// <summary>A bar stool.</summary>
    Stool,

    /// <summary>A diner booth bench.</summary>
    Booth,

    /// <summary>A sofa.</summary>
    Sofa,

    /// <summary>An armchair.</summary>
    Armchair,

    /// <summary>A bed.</summary>
    Bed,

    /// <summary>A hospital bed.</summary>
    HospitalBed,

    /// <summary>An office desk.</summary>
    Desk,

    /// <summary>A student's desk.</summary>
    SchoolDesk,

    /// <summary>A bookshelf.</summary>
    Bookshelf,

    /// <summary>A shop shelf of goods.</summary>
    Goods,

    /// <summary>A filing cabinet.</summary>
    Cabinet,

    /// <summary>A row of lockers.</summary>
    Lockers,

    /// <summary>A refrigerator.</summary>
    Fridge,

    /// <summary>A stove.</summary>
    Stove,

    /// <summary>A sink.</summary>
    Sink,

    /// <summary>A washing machine.</summary>
    Washer,

    /// <summary>A television.</summary>
    Television,

    /// <summary>A potted plant.</summary>
    Plant,

    /// <summary>A jukebox.</summary>
    Jukebox,

    /// <summary>A pool table.</summary>
    PoolTable,

    /// <summary>A church pew.</summary>
    Pew,

    /// <summary>An altar.</summary>
    Altar,

    /// <summary>A pulpit.</summary>
    Pulpit,

    /// <summary>A length of jail bars.</summary>
    Bars,

    /// <summary>A vault door.</summary>
    Vault,

    /// <summary>Stacked crates.</summary>
    Boxes,

    /// <summary>A car on a lift.</summary>
    CarLift,

    /// <summary>A printing press.</summary>
    Press,

    /// <summary>A factory machine.</summary>
    Machine,

    /// <summary>A workbench.</summary>
    Workbench,

    /// <summary>A broadcasting desk.</summary>
    RadioDesk,

    /// <summary>Pigeonholes for sorting mail.</summary>
    Sorter,

    /// <summary>A rug.</summary>
    Rug,

    /// <summary>A loudspeaker.</summary>
    Speaker,

    /// <summary>A lit dance floor.</summary>
    DanceFloor,

    /// <summary>A flag on a stand.</summary>
    Flag,

    /// <summary>A fire station's pole.</summary>
    Pole,

    /// <summary>The mat inside the door.</summary>
    Mat,

    /// <summary>Shelves of bottles.</summary>
    BottleShelf,

    /// <summary>A stand of candles.</summary>
    Candles,

    /// <summary>A low stool drawn up to a desk.</summary>
    DeskStool,

    /// <summary>A flight of stairs climbing away.</summary>
    StairsUp,

    /// <summary>The well of a flight of stairs going down.</summary>
    StairsDown,

    /// <summary>A movie screen.</summary>
    Screen,

    /// <summary>A bench with a barbell over it.</summary>
    WeightBench,
}

/// <summary>
/// How much floor furniture takes.
/// </summary>
internal static class FurnitureKindExtensions
{
    extension(FurnitureKind kind)
    {
        /// <summary>
        /// Gets the cells covered as drawn, along X and Y.
        /// </summary>
        public Vector2I Size => kind switch
        {
            FurnitureKind.Pew or FurnitureKind.Screen => new(3, 1),
            FurnitureKind.StairsUp or FurnitureKind.StairsDown => new(1, 2),
            FurnitureKind.Bed or FurnitureKind.HospitalBed => new(1, 2),
            FurnitureKind.PoolTable or FurnitureKind.CarLift or FurnitureKind.Press or FurnitureKind.Machine or FurnitureKind.Rug or FurnitureKind.DanceFloor => new(2, 2),
            FurnitureKind.Counter or FurnitureKind.LongTable or FurnitureKind.Booth or FurnitureKind.Sofa or FurnitureKind.Desk or FurnitureKind.Bookshelf or FurnitureKind.Goods or FurnitureKind.Lockers => new(2, 1),
            FurnitureKind.Altar or FurnitureKind.Vault or FurnitureKind.Workbench or FurnitureKind.RadioDesk or FurnitureKind.Sorter or FurnitureKind.BottleShelf or FurnitureKind.WeightBench => new(2, 1),
            _ => new(1, 1),
        };

        /// <summary>
        /// Gets whether it lies flat on the floor and can be walked over.
        /// </summary>
        public bool Flat => kind is FurnitureKind.Rug or FurnitureKind.DanceFloor or FurnitureKind.Mat;
    }
}
