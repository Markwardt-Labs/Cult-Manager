namespace Markwardt.CultManager;

/// <summary>
/// The ground each kind of prop covers.
/// </summary>
internal static class PropFootprints
{
    extension(PropKind kind)
    {
        /// <summary>Gets the size along X in cells.</summary>
        public int Width => kind switch
        {
            PropKind.Fountain or PropKind.Gazebo or PropKind.Billboard or PropKind.BillboardCult or PropKind.RitualCircle => 4,
            PropKind.Pool or PropKind.Crypt or PropKind.Container or PropKind.BusShelter or PropKind.Playground or PropKind.CommunityGarden => 3,
            PropKind.SubwayEntrance or PropKind.HotdogCart or PropKind.Dumpster or PropKind.PicnicTable or PropKind.Shed or PropKind.VegetableBed or PropKind.Clothesline or PropKind.PatioSet
                or PropKind.Log or PropKind.Statue or PropKind.Pipes or PropKind.StorageTank or PropKind.Tarp or PropKind.ParkedAlongX
                or PropKind.ParkedInStall or PropKind.SoupStall or PropKind.FieldClinic or PropKind.ReadingKiosk or PropKind.MarketStall => 2,
            _ => 1,
        };

        /// <summary>Gets the size along Y in cells.</summary>
        public int Depth => kind switch
        {
            PropKind.Fountain or PropKind.Gazebo or PropKind.RitualCircle => 4,
            PropKind.SubwayEntrance or PropKind.PicnicTable or PropKind.Shed or PropKind.Pool or PropKind.PatioSet or PropKind.Statue or PropKind.Crypt
                or PropKind.Container or PropKind.StorageTank or PropKind.Tarp or PropKind.ParkedAlongY or PropKind.ParkedInStall or PropKind.Playground or PropKind.CommunityGarden => 2,
            _ => 1,
        };

        /// <summary>Gets whether it is big enough that the planner keeps it from doors and from where it would part open ground.</summary>
        public bool Bulky => kind is PropKind.Fountain or PropKind.Gazebo or PropKind.Billboard or PropKind.BillboardCult
            or PropKind.Dumpster or PropKind.SubwayEntrance or PropKind.HotdogCart or PropKind.PicnicTable or PropKind.FenceX or PropKind.FenceY or PropKind.HedgeX or PropKind.HedgeY or PropKind.Shed or PropKind.Pool
            or PropKind.PatioSet or PropKind.Statue or PropKind.Crypt or PropKind.Container or PropKind.StorageTank or PropKind.BusShelter
            or PropKind.ParkedAlongX or PropKind.ParkedAlongY or PropKind.ParkedInStall;

        /// <summary>Gets whether nobody can walk or stand where it is: all but what lies flat or low enough to step through.</summary>
        public bool Solid => !kind.Low && kind is not (PropKind.Reeds or PropKind.RitualCircle or PropKind.Candles);

        /// <summary>Gets whether it lies so low that walkers are always drawn over it.</summary>
        public bool Low => kind is PropKind.Flowers or PropKind.FlowersRed or PropKind.FlowersBlue or PropKind.TallGrass
            or PropKind.Cardboard or PropKind.VegetableBed or PropKind.TrashBags or PropKind.GarbagePile or PropKind.Litter or PropKind.SteamVent;

        /// <summary>Gets whether it is a parked car, drawn from the car sheet rather than a picture of its own.</summary>
        public bool Parked => kind is PropKind.ParkedAlongX or PropKind.ParkedAlongY or PropKind.ParkedInStall;

        /// <summary>Gets how many pictures it has, named for it and then numbered from 2.</summary>
        public int Looks => kind switch
        {
            PropKind.Billboard => 4,
            PropKind.Bench or PropKind.TrashCan or PropKind.Dumpster or PropKind.StreetPlanter => 3,
            PropKind.Hydrant => 2,
            PropKind.VendingMachine or PropKind.Barrel or PropKind.CafeTable or PropKind.Mailbox or PropKind.NewsBox or PropKind.PhoneBooth => 3,
            PropKind.MarketStall or PropKind.PicnicTable or PropKind.Crates or PropKind.Grill or PropKind.Doghouse or PropKind.LawnChair
                or PropKind.Shed or PropKind.Bollard or PropKind.BikeRack or PropKind.SandwichBoard or PropKind.Planter or PropKind.ParkingMeter or PropKind.BusShelter => 3,
            _ => 1,
        };

        /// <summary>
        /// Gets which of its pictures one standing at a cell wears, the same whenever the town is rebuilt and without drawing on its dice.
        /// </summary>
        /// <param name="x">The cell's column.</param>
        /// <param name="y">The cell's row.</param>
        /// <returns>The picture, counting from zero.</returns>
        public int LookAt(int x, int y)
            => (int)(((uint)(x * 73856093) ^ (uint)(y * 19349663)) >> 9) % kind.Looks;
    }
}
