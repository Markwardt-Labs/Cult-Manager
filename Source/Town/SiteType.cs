namespace Markwardt.CultManager;

/// <summary>
/// The fixed facts of a kind of place.
/// </summary>
internal sealed record SiteType
{
    /// <summary>Gets the kind these facts describe.</summary>
    public required SiteKind Kind { get; init; }

    /// <summary>Gets the display name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets the footprint size along X.</summary>
    public required int Width { get; init; }

    /// <summary>Gets the footprint size along Y.</summary>
    public required int Depth { get; init; }

    /// <summary>Gets the column of the main door within the footprint's +Y face.</summary>
    public int Door { get; init; }

    /// <summary>Gets whether this is open ground where visitors stay visible, rather than a building.</summary>
    public bool Outdoor { get; init; }

    /// <summary>Gets whether the public may walk in.</summary>
    public bool Public { get; init; }

    /// <summary>Gets how many pictures buildings of this kind are drawn from.</summary>
    public int Looks { get; init; } = 1;

    /// <summary>Gets how many people live here.</summary>
    public int Residents { get; init; }

    /// <summary>
    /// Gets how many bedrooms have a double bed, each sleeping a couple or one on their own; every other
    /// resident has a bed to themselves.
    /// </summary>
    public int Doubles { get; init; }

    /// <summary>Gets the hour the doors open.</summary>
    public int OpenHour { get; init; } = 8;

    /// <summary>Gets the hour the doors close; less than the opening hour when open past midnight.</summary>
    public int CloseHour { get; init; } = 18;

    /// <summary>Gets what a day of protection funds from this business is worth, or zero if it cannot be squeezed.</summary>
    public int Protection { get; init; }

    /// <summary>Gets what owning this business earns in a day, or zero if it cannot be owned.</summary>
    public int Income { get; init; }

    /// <summary>Gets the funds needed to take the business over.</summary>
    public int Price { get; init; }

    /// <summary>Gets whether this is the city's own, much larger version of its kind, which has a picture and an inside of its own.</summary>
    public bool Metropolitan { get; init; }

    /// <summary>Gets how many floors the inside has, where the building is built up rather than laid out by its kind alone.</summary>
    public int Storeys { get; init; } = 1;

    /// <summary>Gets how many times over the usual staff of its kind it employs, a large building doing the work of several small ones.</summary>
    public int Staffing { get; init; } = 1;

    /// <summary>Gets a short description.</summary>
    public required string Blurb { get; init; }

    /// <summary>
    /// Tells whether the doors are open in an hour; hours that end before they begin run past midnight.
    /// </summary>
    /// <param name="hour">The hour of the day.</param>
    /// <returns>Whether they are.</returns>
    public bool OpenAt(int hour)
        => OpenHour < CloseHour ? hour >= OpenHour && hour < CloseHour : hour >= OpenHour || hour < CloseHour;
}
