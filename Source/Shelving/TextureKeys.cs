namespace Markwardt.CultManager;

/// <summary>
/// The names textures are registered under.
/// </summary>
internal static class TextureKeys
{
    internal const string Ground = nameof(Ground);
    internal const string People = nameof(People);
    internal const string Cars = nameof(Cars);
    internal const string Effects = nameof(Effects);
    internal const string Bubbles = nameof(Bubbles);
    internal const string Marker = nameof(Marker);
    internal const string Icons = nameof(Icons);
    internal const string MenuBackdrop = nameof(MenuBackdrop);

    /// <summary>
    /// Gets the name of a building's picture.
    /// </summary>
    /// <param name="kind">The building.</param>
    /// <returns>The key.</returns>
    internal static string Site(SiteKind kind)
        => $"Site.{kind}";

    /// <summary>
    /// Gets the name of the sanctum's picture at a level.
    /// </summary>
    /// <param name="level">The level, 1 to 4.</param>
    /// <returns>The key.</returns>
    internal static string Sanctum(int level)
        => $"Sanctum.{level}";

    /// <summary>
    /// Gets the name of a prop's picture.
    /// </summary>
    /// <param name="kind">The prop.</param>
    /// <returns>The key.</returns>
    internal static string Prop(PropKind kind)
        => $"Prop.{kind}";
}
