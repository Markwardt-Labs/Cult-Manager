namespace Markwardt.CultManager;

/// <summary>
/// The names textures are registered under.
/// </summary>
internal static class TextureKeys
{
    internal const string Ground = nameof(Ground);
    internal const string People = nameof(People);
    internal const string Cars = nameof(Cars);
    internal const string Lamps = nameof(Lamps);
    internal const string Effects = nameof(Effects);
    internal const string Bubbles = nameof(Bubbles);
    internal const string Marker = nameof(Marker);
    internal const string Icons = nameof(Icons);
    internal const string MenuBackdrop = nameof(MenuBackdrop);
    internal const string Banners = nameof(Banners);
    internal const string Symbols = nameof(Symbols);
    internal const string Frames = nameof(Frames);
    internal const string Lot = nameof(Lot);
    internal const string Floors = nameof(Floors);
    internal const string Walls = nameof(Walls);
    internal const string Furniture = nameof(Furniture);
    internal const string Animations = nameof(Animations);
    internal const string Decals = nameof(Decals);
    internal const string Shore = nameof(Shore);
    internal const string Grime = nameof(Grime);
    internal const string Terrain = nameof(Terrain);
    internal const string Landmarks = nameof(Landmarks);

    /// <summary>
    /// Gets the name of a building's picture.
    /// </summary>
    /// <param name="kind">The building.</param>
    /// <param name="look">Which of its pictures.</param>
    /// <param name="metropolitan">Whether it is the city's tower of the kind rather than the town's building.</param>
    /// <returns>The key.</returns>
    internal static string Site(SiteKind kind, int look = 0, bool metropolitan = false)
        => $"Site.{(metropolitan ? "City." : string.Empty)}{kind}{(look == 0 ? string.Empty : $".{look}")}";

    /// <summary>
    /// Gets the name of a picture that bears one of the cult's symbols.
    /// </summary>
    /// <param name="symbol">The symbol.</param>
    /// <param name="name">The picture's file name.</param>
    /// <returns>The key.</returns>
    internal static string Cult(CultSymbol symbol, string name)
        => $"Cult.{symbol}.{name}";

    /// <summary>
    /// Gets the name of a prop's picture.
    /// </summary>
    /// <param name="kind">The prop.</param>
    /// <param name="look">Which of its pictures.</param>
    /// <returns>The key.</returns>
    internal static string Prop(PropKind kind, int look = 0)
        => look == 0 ? $"Prop.{kind}" : $"Prop.{kind}.{look}";
}
