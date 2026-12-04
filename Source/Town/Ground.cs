namespace Markwardt.CultManager;

/// <summary>
/// A kind of ground tile. The order is the order of the rows of the ground atlas.
/// </summary>
internal enum Ground
{
    /// <summary>Wild grass.</summary>
    Grass,

    /// <summary>Bare dirt.</summary>
    Dirt,

    /// <summary>Plain road surface.</summary>
    Asphalt,

    /// <summary>Sidewalk slabs.</summary>
    Sidewalk,

    /// <summary>Road with a yellow center line along its +Y edge.</summary>
    YellowSouth,

    /// <summary>Road with a yellow center line along its +X edge.</summary>
    YellowEast,

    /// <summary>Road with a dashed lane line along its +Y edge.</summary>
    DashSouth,

    /// <summary>Road with a dashed lane line along its +X edge.</summary>
    DashEast,

    /// <summary>Crosswalk over a road running along X.</summary>
    CrossingX,

    /// <summary>Crosswalk over a road running along Y.</summary>
    CrossingY,

    /// <summary>Parking stalls.</summary>
    Parking,

    /// <summary>Paved square.</summary>
    Plaza,

    /// <summary>Industrial yard.</summary>
    Concrete,

    /// <summary>Pond water.</summary>
    Water,

    /// <summary>Gravel path.</summary>
    Path,

    /// <summary>Mown lawn.</summary>
    Lawn,

    /// <summary>Turned soil.</summary>
    Soil,

    /// <summary>The unpainted surface of a parking lot, walked like the stalls rather than like a road.</summary>
    Aisle,
}
