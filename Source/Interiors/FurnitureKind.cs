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

    /// <summary>A bathtub.</summary>
    Bathtub,

    /// <summary>A toilet.</summary>
    Toilet,

    /// <summary>A shower stall.</summary>
    Shower,

    /// <summary>A wardrobe.</summary>
    Wardrobe,

    /// <summary>A chest of drawers.</summary>
    Dresser,

    /// <summary>A bedside table with its lamp.</summary>
    Nightstand,

    /// <summary>A standing lamp.</summary>
    FloorLamp,

    /// <summary>A low table.</summary>
    CoffeeTable,

    /// <summary>A kitchen worktop with cupboards.</summary>
    KitchenCounter,

    /// <summary>A hearth.</summary>
    Fireplace,

    /// <summary>An upright piano.</summary>
    Piano,

    /// <summary>A tall clock.</summary>
    GrandfatherClock,

    /// <summary>A fish tank.</summary>
    Aquarium,

    /// <summary>A statue.</summary>
    Statue,

    /// <summary>A laundry basket.</summary>
    Basket,

    /// <summary>A waste bin.</summary>
    TrashBin,

    /// <summary>A coat stand.</summary>
    CoatRack,

    /// <summary>A drinks machine.</summary>
    VendingMachine,

    /// <summary>A water cooler.</summary>
    WaterCooler,

    /// <summary>A bench.</summary>
    Bench,

    /// <summary>A wall of letter boxes.</summary>
    Mailboxes,

    /// <summary>A queue rope.</summary>
    RopePost,

    /// <summary>A cash machine.</summary>
    CashMachine,

    /// <summary>A glass-fronted cold cabinet.</summary>
    Cooler,

    /// <summary>A stand of fruit and vegetables.</summary>
    Produce,

    /// <summary>A rail of clothes.</summary>
    ClothesRail,

    /// <summary>A glass counter of valuables.</summary>
    DisplayCase,

    /// <summary>A shopping cart.</summary>
    ShoppingCart,

    /// <summary>A barrel.</summary>
    Barrel,

    /// <summary>A pallet of crates.</summary>
    Pallet,

    /// <summary>A rolling tool chest.</summary>
    ToolChest,

    /// <summary>A stack of tyres.</summary>
    Tyres,

    /// <summary>A forklift.</summary>
    Forklift,

    /// <summary>A fire engine.</summary>
    FireTruck,

    /// <summary>An arcade cabinet.</summary>
    Arcade,

    /// <summary>A popcorn machine.</summary>
    Popcorn,

    /// <summary>A treadmill.</summary>
    Treadmill,

    /// <summary>A punching bag.</summary>
    PunchingBag,

    /// <summary>A rack of weights.</summary>
    Dumbbells,

    /// <summary>A photocopier.</summary>
    Copier,

    /// <summary>A globe on its stand.</summary>
    Globe,

    /// <summary>A patient monitor and drip.</summary>
    Monitor,

    /// <summary>A privacy screen.</summary>
    Curtain,

    /// <summary>A safe.</summary>
    Safe,

    /// <summary>A rack of electronics.</summary>
    EquipmentRack,

    /// <summary>A conveyor belt.</summary>
    Conveyor,

    /// <summary>A pipe organ.</summary>
    Organ,

    /// <summary>A baptismal font.</summary>
    Font,

    /// <summary>A tall potted palm.</summary>
    Palm,

    /// <summary>A blue rug.</summary>
    BlueRug,

    /// <summary>A length of carpet.</summary>
    Runner,

    /// <summary>Children's toys.</summary>
    Toys,

    /// <summary>Suitcases.</summary>
    Luggage,

    /// <summary>A bed for two.</summary>
    DoubleBed,

    /// <summary>The left end of a wide cinema screen, with its curtain.</summary>
    ScreenLeft,

    /// <summary>A stretch of a wide cinema screen that runs on at both ends.</summary>
    ScreenMiddle,

    /// <summary>The right end of a wide cinema screen, with its curtain.</summary>
    ScreenRight,

    /// <summary>Three cinema seats in a row.</summary>
    SeatRow,

    /// <summary>Two cinema seats.</summary>
    SeatPair,

    /// <summary>One cinema seat.</summary>
    SingleSeat,

    /// <summary>The backs of three cinema seats, drawn over whoever sits.</summary>
    SeatBacks,

    /// <summary>The backs of two cinema seats, drawn over whoever sits.</summary>
    SeatBackPair,

    /// <summary>The back of one cinema seat, drawn over whoever sits.</summary>
    SeatBack,

    /// <summary>A tall warehouse shelving bay with crates.</summary>
    StorageRack,

    /// <summary>A toilet in its own stall.</summary>
    ToiletStall,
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
            FurnitureKind.Pew or FurnitureKind.Screen or FurnitureKind.FireTruck or FurnitureKind.ScreenLeft or FurnitureKind.ScreenMiddle or FurnitureKind.ScreenRight or FurnitureKind.SeatRow or FurnitureKind.SeatBacks => new(3, 1),
            FurnitureKind.StairsUp or FurnitureKind.StairsDown or FurnitureKind.Forklift or FurnitureKind.Treadmill => new(1, 2),
            FurnitureKind.Bed or FurnitureKind.HospitalBed => new(1, 2),
            FurnitureKind.DoubleBed or FurnitureKind.PoolTable or FurnitureKind.CarLift or FurnitureKind.Press or FurnitureKind.Machine or FurnitureKind.Rug or FurnitureKind.DanceFloor or FurnitureKind.Pallet or FurnitureKind.BlueRug => new(2, 2),
            FurnitureKind.Counter or FurnitureKind.LongTable or FurnitureKind.Booth or FurnitureKind.Sofa or FurnitureKind.Desk or FurnitureKind.Bookshelf or FurnitureKind.Goods or FurnitureKind.Lockers => new(2, 1),
            FurnitureKind.Altar or FurnitureKind.Vault or FurnitureKind.Workbench or FurnitureKind.RadioDesk or FurnitureKind.Sorter or FurnitureKind.BottleShelf or FurnitureKind.WeightBench => new(2, 1),
            FurnitureKind.Bathtub or FurnitureKind.Wardrobe or FurnitureKind.Dresser or FurnitureKind.KitchenCounter or FurnitureKind.Fireplace or FurnitureKind.Piano or FurnitureKind.Aquarium => new(2, 1),
            FurnitureKind.Bench or FurnitureKind.Mailboxes or FurnitureKind.Cooler or FurnitureKind.Produce or FurnitureKind.ClothesRail or FurnitureKind.DisplayCase => new(2, 1),
            FurnitureKind.Dumbbells or FurnitureKind.Curtain or FurnitureKind.Conveyor or FurnitureKind.Organ or FurnitureKind.SeatPair or FurnitureKind.SeatBackPair or FurnitureKind.StorageRack => new(2, 1),
            _ => new(1, 1),
        };

        /// <summary>
        /// Gets whether it lies flat on the floor and can be walked over.
        /// </summary>
        public bool Flat => kind is FurnitureKind.Rug or FurnitureKind.DanceFloor or FurnitureKind.Mat or FurnitureKind.BlueRug or FurnitureKind.Runner;

        /// <summary>
        /// Gets whether it has a front, which must not be turned to a wall.
        /// </summary>
        public bool Fronted => kind is not (FurnitureKind.Plant or FurnitureKind.Palm or FurnitureKind.Candles or FurnitureKind.FloorLamp or FurnitureKind.Boxes or FurnitureKind.Barrel or FurnitureKind.Basket or FurnitureKind.TrashBin or FurnitureKind.CoatRack or FurnitureKind.Globe or FurnitureKind.Statue or FurnitureKind.Tyres or FurnitureKind.Luggage or FurnitureKind.RopePost);

        /// <summary>
        /// Gets the picture drawn over whoever sits on it, which is its own so that they sit between the two, if it has one.
        /// </summary>
        public FurnitureKind? Back => kind switch
        {
            FurnitureKind.SeatRow => FurnitureKind.SeatBacks,
            FurnitureKind.SeatPair => FurnitureKind.SeatBackPair,
            FurnitureKind.SingleSeat => FurnitureKind.SeatBack,
            _ => null,
        };

        /// <summary>
        /// Tells whether what hangs on a wall suits a large piece standing against it, so that no shelves rise behind a fridge and no poster behind a fireplace.
        /// </summary>
        /// <param name="look">What the wall carries.</param>
        /// <returns>Whether it suits it; a small piece suits anything.</returns>
        public bool Suits(WallLook look)
            => kind switch
            {
                FurnitureKind.Fireplace or FurnitureKind.Piano or FurnitureKind.Dresser => look is WallLook.Plain or WallLook.Picture or WallLook.Mirror or WallLook.Clock,
                FurnitureKind.Bookshelf or FurnitureKind.StorageRack or FurnitureKind.EquipmentRack => look is WallLook.Plain or WallLook.Shelf,
                FurnitureKind.GrandfatherClock or FurnitureKind.Organ or FurnitureKind.Statue => look is WallLook.Plain or WallLook.Picture,
                FurnitureKind.Fridge or FurnitureKind.Wardrobe or FurnitureKind.Cooler or FurnitureKind.VendingMachine or FurnitureKind.Mailboxes or FurnitureKind.ToiletStall or FurnitureKind.Shower or FurnitureKind.CoatRack
                    or FurnitureKind.FloorLamp or FurnitureKind.Palm or FurnitureKind.Aquarium or FurnitureKind.StairsUp or FurnitureKind.ScreenLeft or FurnitureKind.ScreenMiddle or FurnitureKind.ScreenRight => look == WallLook.Plain,
                _ => true,
            };

        /// <summary>
        /// Gets where its frames lie among the rows of the animation sheet, in the order the art script draws them, or minus one if it never moves.
        /// </summary>
        public int Animation => kind switch
        {
            FurnitureKind.Fireplace => 0,
            FurnitureKind.Candles => 1,
            FurnitureKind.Television => 2,
            FurnitureKind.Aquarium => 3,
            FurnitureKind.Jukebox => 4,
            FurnitureKind.Arcade => 5,
            FurnitureKind.Monitor => 6,
            FurnitureKind.GrandfatherClock => 7,
            FurnitureKind.Washer => 8,
            FurnitureKind.Font => 9,
            FurnitureKind.Stove => 10,
            _ => -1,
        };

        /// <summary>
        /// Gets how many frames it changes by each second.
        /// </summary>
        public float Tempo => kind switch
        {
            FurnitureKind.Fireplace => 9,
            FurnitureKind.Candles => 7,
            FurnitureKind.Television => 3,
            FurnitureKind.Arcade => 5,
            FurnitureKind.Washer or FurnitureKind.Stove => 6,
            FurnitureKind.Jukebox => 4,
            FurnitureKind.GrandfatherClock or FurnitureKind.Font => 3,
            FurnitureKind.Aquarium => 2.5f,
            _ => 2,
        };

        /// <summary>
        /// Gets whether it is on only while somebody uses it, and shows its last frame switched off the rest of the time.
        /// </summary>
        public bool Switched => kind is FurnitureKind.Fireplace or FurnitureKind.Television or FurnitureKind.Washer or FurnitureKind.Stove or FurnitureKind.Jukebox or FurnitureKind.Arcade or FurnitureKind.Monitor;

        /// <summary>
        /// Gets how far from its middle somebody can be and still be using it, in cells.
        /// </summary>
        public float Reach => kind switch
        {
            FurnitureKind.Television => 6f,
            FurnitureKind.Fireplace => 4.5f,
            FurnitureKind.Jukebox => 3.5f,
            _ => 2.2f,
        };

        /// <summary>
        /// Gets whether its frames come in no set order, like flames and a changing picture, in place of a cycle.
        /// </summary>
        public bool Flickers => kind is FurnitureKind.Fireplace or FurnitureKind.Candles or FurnitureKind.Television or FurnitureKind.Arcade;

        /// <summary>
        /// Gets whether it stands high enough to hide what hangs on the wall behind it.
        /// </summary>
        public bool Tall => kind is FurnitureKind.Bookshelf or FurnitureKind.StairsUp or FurnitureKind.Wardrobe or FurnitureKind.Fireplace or FurnitureKind.GrandfatherClock or FurnitureKind.Cooler or FurnitureKind.VendingMachine or FurnitureKind.CoatRack or FurnitureKind.Organ or FurnitureKind.Statue or FurnitureKind.Shower or FurnitureKind.FloorLamp or FurnitureKind.Palm or FurnitureKind.EquipmentRack or FurnitureKind.Mailboxes or FurnitureKind.StorageRack or FurnitureKind.ToiletStall or FurnitureKind.ScreenLeft or FurnitureKind.ScreenMiddle or FurnitureKind.ScreenRight;
    }
}
