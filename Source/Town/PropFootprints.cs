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
            PropKind.Dumpster or PropKind.PicnicTable => 2,
            _ => 1,
        };

        /// <summary>Gets the size along Y in cells.</summary>
        public int Depth => kind switch
        {
            PropKind.Fountain or PropKind.Gazebo or PropKind.RitualCircle => 4,
            PropKind.PicnicTable => 2,
            _ => 1,
        };

        /// <summary>Gets whether walkers must go round it.</summary>
        public bool Blocks => kind is PropKind.Fountain or PropKind.Gazebo or PropKind.Billboard or PropKind.BillboardCult
            or PropKind.Dumpster or PropKind.PicnicTable or PropKind.FenceX or PropKind.FenceY;
    }
}
