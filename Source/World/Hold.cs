namespace Markwardt.CultManager;

/// <summary>
/// Who holds a district of the city.
/// </summary>
internal enum Hold
{
    /// <summary>Nobody: it can be claimed.</summary>
    Free,

    /// <summary>The player's cult.</summary>
    Cult,

    /// <summary>The secret holy order.</summary>
    Order,

    /// <summary>The Ashen Choir.</summary>
    Ashen,

    /// <summary>The Tide Brethren.</summary>
    Tide,

    /// <summary>The Gilded Hand.</summary>
    Gilded,
}
