namespace Markwardt.CultManager;

/// <summary>
/// Keeps the view with whoever is followed, and places the view and all that moves on one grid of screen pixels, so
/// that neither shakes against the other.
/// </summary>
internal interface ITracking
{
    /// <summary>
    /// Gets or sets how many screen pixels make one pixel of the art, which is how finely things are placed.
    /// </summary>
    int Fineness { get; set; }

    /// <summary>
    /// Brings a point of the world onto the grid of screen pixels.
    /// </summary>
    /// <param name="point">The point, in pixels of the art.</param>
    /// <returns>The nearest point on the grid.</returns>
    Vector2 Snap(Vector2 point);

    /// <summary>
    /// Moves the view along with whoever is followed.
    /// </summary>
    /// <param name="person">Who is followed.</param>
    /// <param name="view">The middle of the view so far.</param>
    /// <param name="target">Where they are now.</param>
    /// <param name="seconds">Real seconds since the last call.</param>
    /// <returns>The new middle of the view, which is the target itself once it has caught up.</returns>
    Vector2 Follow(int person, Vector2 view, Vector2 target, double seconds);

    /// <summary>
    /// Forgets whoever was followed, as when the view is moved or turned elsewhere.
    /// </summary>
    void Rest();
}

/// <inheritdoc />
internal sealed class Tracking : ITracking
{
    private readonly float easing = 8f;
    // Further than anybody walks between two frames: they have been put somewhere else.
    private readonly float leap = 96f;
    private int followed = -1;
    private Vector2 last;

    /// <inheritdoc />
    public int Fineness { get; set; } = 1;

    /// <inheritdoc />
    public Vector2 Snap(Vector2 point)
        => (point * Fineness).Round() / Fineness;

    /// <inheritdoc />
    public Vector2 Follow(int person, Vector2 view, Vector2 target, double seconds)
    {
        // Their own movement is matched outright and only the distance still to make up is eased shut. Easing
        // after them instead would trail by more or less with every uneven frame.
        Vector2 moved = person == followed && target.DistanceTo(last) < leap ? target - last : Vector2.Zero;
        (followed, last) = (person, target);
        Vector2 gap = (target - view - moved) * MathF.Exp(-easing * (float)seconds);
        return gap.Length() < 0.05f ? target : target - gap;
    }

    /// <inheritdoc />
    public void Rest()
        => followed = -1;
}
