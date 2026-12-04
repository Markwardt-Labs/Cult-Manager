namespace Markwardt.CultManager;

/// <summary>
/// The highlights lying on the ground. Each is cut up and sorted with what stands in the town, so that its far
/// side passes behind and its near side in front.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class GroundMarksView(IShelf shelf, IIsometricProjection projection, IFootprintOutline footprints, Node entities)
{
    private readonly List<GroundStroke> strokes = [];
    private readonly List<Sprite2D> rows = [];
    private int stroked;
    private int rowed;

    /// <summary>
    /// Starts the marks of a new frame.
    /// </summary>
    public void Begin()
    {
        stroked = 0;
        rowed = 0;
    }

    /// <summary>
    /// Takes away whatever was not marked again since <see cref="Begin"/>.
    /// </summary>
    public void End()
    {
        foreach (GroundStroke stroke in strokes.Skip(stroked))
        {
            stroke.Visible = false;
        }

        foreach (Sprite2D row in rows.Skip(rowed))
        {
            row.Visible = false;
        }
    }

    /// <summary>
    /// Outlines a site.
    /// </summary>
    /// <param name="site">The site.</param>
    /// <param name="color">The color.</param>
    public void Outline(Site site, Color color)
    {
        foreach (GroundLine line in footprints.Cut(site.Origin, site.Type.Width, site.Type.Depth))
        {
            Stroke(line.Depth, [line.From, line.To], color);
        }
    }

    /// <summary>
    /// Marks where somebody stands.
    /// </summary>
    /// <param name="feet">Their feet, in world pixels.</param>
    /// <param name="color">The tint.</param>
    public void Stand(Vector2 feet, Color color)
    {
        Texture2D marker = shelf.Get<Texture2D>(TextureKeys.Marker);
        int half = projection.TileHeight / 2;
        for (int line = 0; line < marker.GetHeight(); line++)
        {
            float top = feet.Y - half + line;
            // Never level with the feet, so that the one standing there is between the two halves.
            float depth = line < half ? top : top + 1;
            Sprite2D row = Row();
            row.Texture = marker;
            row.RegionRect = new Rect2(0, line, marker.GetWidth(), 1);
            row.Position = new Vector2(feet.X - (marker.GetWidth() / 2), depth);
            row.Offset = new Vector2(0, top - depth);
            row.Modulate = color;
        }
    }

    /// <summary>
    /// Draws a small diamond on the ground.
    /// </summary>
    /// <param name="center">Its middle, in world pixels.</param>
    /// <param name="reach">How far it reaches to either side.</param>
    /// <param name="color">The color.</param>
    public void Diamond(Vector2 center, float reach, Color color)
    {
        Vector2 left = center - new Vector2(reach, 0);
        Vector2 right = center + new Vector2(reach, 0);
        Stroke(center.Y - 1, [left, center - new Vector2(0, reach / 2), right], color);
        Stroke(center.Y + 1, [left, center + new Vector2(0, reach / 2), right], color);
    }

    private void Stroke(float depth, ReadOnlySpan<Vector2> through, Color color)
    {
        if (stroked == strokes.Count)
        {
            GroundStroke added = new();
            entities.AddChild(added);
            strokes.Add(added);
        }

        strokes[stroked++].Lay(depth, through, color);
    }

    private Sprite2D Row()
    {
        if (rowed == rows.Count)
        {
            Sprite2D added = new() { Centered = false, RegionEnabled = true };
            entities.AddChild(added);
            rows.Add(added);
        }

        Sprite2D row = rows[rowed++];
        row.Visible = true;
        return row;
    }
}
