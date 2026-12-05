namespace Markwardt.CultManager;

/// <summary>
/// Cuts a wide sprite into narrow upright strips that each sort by the front edge of the ground under
/// them, so that walkers pass correctly in front of and behind long walls.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class Strips
{
    /// <summary>
    /// Makes the strips of a footprint sprite and adds them to a y-sorted parent.
    /// </summary>
    /// <param name="parent">The y-sorted layer.</param>
    /// <param name="texture">The sprite, (width + depth) * 16 pixels wide with the footprint at its bottom.</param>
    /// <param name="anchor">The world pixel of the footprint's bottom vertex.</param>
    /// <param name="width">The footprint size along X.</param>
    /// <param name="material">The material, or null.</param>
    /// <param name="area">Where the picture lies on the texture, or null for the whole of it.</param>
    /// <returns>The strips.</returns>
    public static List<Sprite2D> Add(Node parent, Texture2D texture, Vector2 anchor, int width, Material? material = null, Rect2? area = null)
    {
        List<Sprite2D> strips = [];
        Rect2 picture = area ?? new Rect2(Vector2.Zero, texture.GetSize());
        int span = (int)picture.Size.X;
        int height = (int)picture.Size.Y;
        int apex = width * 16;
        for (int left = 0; left < span; left += 16)
        {
            int size = Math.Min(16, span - left);
            // The front edges climb one pixel for every two away from the bottom vertex.
            float edge = -MathF.Abs(left + (size / 2f) - apex) / 2f;
            float sort = MathF.Round(anchor.Y + edge);
            Sprite2D strip = new()
            {
                Texture = texture,
                Centered = false,
                RegionEnabled = true,
                RegionRect = new Rect2(picture.Position.X + left, picture.Position.Y, size, height),
                Position = new Vector2(anchor.X - apex + left, sort),
                Offset = new Vector2(0, anchor.Y - height - sort),
                Material = material,
            };
            parent.AddChild(strip);
            strips.Add(strip);
        }

        return strips;
    }
}
