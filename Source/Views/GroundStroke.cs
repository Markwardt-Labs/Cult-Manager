namespace Markwardt.CultManager;

/// <summary>
/// One line on the ground, running from left to right and standing among the sorted things at its own depth.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class GroundStroke : Node2D
{
    private Vector2[] points = [];
    private Color color;

    /// <inheritdoc />
    public override void _Draw()
    {
        // Pixel by pixel: a line one wide, cut this short, is snapped away to nothing in the world's view.
        for (int i = 1; i < points.Length; i++)
        {
            Vector2 from = points[i - 1];
            Vector2 to = points[i];
            for (float x = from.X; x < to.X; x++)
            {
                float y = Mathf.Lerp(from.Y, to.Y, (x + 0.5f - from.X) / (to.X - from.X));
                DrawRect(new Rect2(x, MathF.Floor(y), 1, 1), color);
            }
        }
    }

    /// <summary>
    /// Lays the line down.
    /// </summary>
    /// <param name="depth">The depth it is sorted at.</param>
    /// <param name="through">What it runs through from left to right, in world pixels.</param>
    /// <param name="shade">Its color.</param>
    public void Lay(float depth, ReadOnlySpan<Vector2> through, Color shade)
    {
        Position = new Vector2(0, depth);
        Vector2[] local = new Vector2[through.Length];
        for (int i = 0; i < through.Length; i++)
        {
            local[i] = through[i] - Position;
        }

        Visible = true;
        if (shade == color && local.AsSpan().SequenceEqual(points))
        {
            return;
        }

        points = local;
        color = shade;
        QueueRedraw();
    }
}
