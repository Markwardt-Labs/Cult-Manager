namespace Markwardt.CultManager;

/// <summary>
/// A building or large prop standing in the world view.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class StandingThing
{
    /// <summary>Gets or sets the place it shows, or -1 for a prop.</summary>
    public required int Site { get; init; }

    /// <summary>Gets or sets the sprite's rectangle in world pixels.</summary>
    public required Rect2 Bounds { get; set; }

    /// <summary>Gets or sets the picture's pixels, for picking.</summary>
    public required Image Pixels { get; set; }

    /// <summary>Gets or sets the strips.</summary>
    public required List<Sprite2D> Strips { get; set; }

    /// <summary>Gets or sets the tint that sets it apart from others of its kind.</summary>
    public Color Shade { get; set; } = Colors.White;

    /// <summary>Gets or sets the world pixel row of the footprint's bottom vertex.</summary>
    public required float Front { get; init; }

    /// <summary>
    /// Tells whether a world pixel lands on the picture.
    /// </summary>
    /// <param name="point">The world pixel.</param>
    /// <returns>Whether it is covered.</returns>
    public bool Covers(Vector2 point)
    {
        if (!Bounds.HasPoint(point))
        {
            return false;
        }

        Vector2I local = (Vector2I)(point - Bounds.Position);
        return local.X < Pixels.GetWidth() && local.Y < Pixels.GetHeight() && Pixels.GetPixel(local.X, local.Y).A > 0.5f;
    }
}
