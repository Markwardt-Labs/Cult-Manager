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
            PropKind.Pool or PropKind.Crypt or PropKind.Container or PropKind.BusShelter => 3,
            PropKind.Dumpster or PropKind.PicnicTable or PropKind.Shed or PropKind.VegetableBed or PropKind.Clothesline or PropKind.PatioSet
                or PropKind.Log or PropKind.Statue or PropKind.Pipes or PropKind.StorageTank or PropKind.Tarp or PropKind.ParkedAlongX
                or PropKind.ParkedInStall => 2,
            _ => 1,
        };

        /// <summary>Gets the size along Y in cells.</summary>
        public int Depth => kind switch
        {
            PropKind.Fountain or PropKind.Gazebo or PropKind.RitualCircle => 4,
            PropKind.PicnicTable or PropKind.Shed or PropKind.Pool or PropKind.PatioSet or PropKind.Statue or PropKind.Crypt
                or PropKind.Container or PropKind.StorageTank or PropKind.Tarp or PropKind.ParkedAlongY or PropKind.ParkedInStall => 2,
            _ => 1,
        };

        /// <summary>Gets whether walkers must go round it.</summary>
        public bool Blocks => kind is PropKind.Fountain or PropKind.Gazebo or PropKind.Billboard or PropKind.BillboardCult
            or PropKind.Dumpster or PropKind.PicnicTable or PropKind.FenceX or PropKind.FenceY or PropKind.HedgeX or PropKind.HedgeY or PropKind.Shed or PropKind.Pool
            or PropKind.PatioSet or PropKind.Statue or PropKind.Crypt or PropKind.Container or PropKind.StorageTank or PropKind.BusShelter
            or PropKind.ParkedAlongX or PropKind.ParkedAlongY or PropKind.ParkedInStall;

        /// <summary>Gets whether it lies so low that walkers are always drawn over it.</summary>
        public bool Low => kind is PropKind.Flowers or PropKind.FlowersRed or PropKind.FlowersBlue or PropKind.TallGrass
            or PropKind.Cardboard or PropKind.VegetableBed;

        /// <summary>Gets whether it is a parked car, drawn from the car sheet rather than a picture of its own.</summary>
        public bool Parked => kind is PropKind.ParkedAlongX or PropKind.ParkedAlongY or PropKind.ParkedInStall;

        /// <summary>Gets how many pictures it has, named for it and then numbered from 2.</summary>
        public int Looks => kind == PropKind.Billboard ? 4 : 1;
    }
}
