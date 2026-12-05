namespace Markwardt.CultManager;

/// <summary>
/// What a cell's length of back wall carries, in the order of the columns of the wall sheet.
/// </summary>
internal enum WallLook
{
    /// <summary>Nothing.</summary>
    Plain,

    /// <summary>A window.</summary>
    Window,

    /// <summary>A framed picture.</summary>
    Picture,

    /// <summary>A clock.</summary>
    Clock,

    /// <summary>Shelves.</summary>
    Shelf,

    /// <summary>A board written on.</summary>
    Board,

    /// <summary>A mirror.</summary>
    Mirror,

    /// <summary>A poster.</summary>
    Poster,
}
