namespace Markwardt.CultManager;

/// <summary>
/// Every pond of the town, painted whole over the ground: an earth bank round a smooth edge, and water that
/// darkens toward the middle, so that no tile shows.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class WaterView : Node2D
{
    // How far the bank reaches over the grass, and the height in pixels of its far side seen over the water.
    private readonly float bank = 0.3f;
    private readonly int lip = 3;

    private readonly Color[] water;
    private readonly Color[] earth;

    /// <summary>
    /// Initializes a new instance of the <see cref="WaterView"/> class.
    /// </summary>
    /// <param name="shades">The colours of the art: water along the first row and earth along the second, dark to light.</param>
    /// <param name="town">The town.</param>
    /// <param name="shore">Where its water ends.</param>
    /// <param name="projection">The view's projection.</param>
    public WaterView(Texture2D shades, TownMap town, IShoreline shore, IIsometricProjection projection)
    {
        Image colors = shades.GetImage();
        water = [.. Enumerable.Range(0, colors.GetWidth()).Select(shade => colors.GetPixel(shade, 0))];
        earth = [.. Enumerable.Range(0, colors.GetWidth()).Select(shade => colors.GetPixel(shade, 1))];

        List<GridCell> cells = [.. from y in Enumerable.Range(0, town.Height) from x in Enumerable.Range(0, town.Width) let cell = new GridCell(x, y) where town.GroundAt(cell) == Ground.Water select cell];
        if (cells.Count == 0)
        {
            return;
        }

        // The cells' outermost points on screen, with room for the bank.
        Vector2 room = new(projection.TileWidth, projection.TileHeight);
        List<Vector2> middles = [.. cells.Select(cell => projection.ToScreen(new Vector2(cell.X, cell.Y)))];
        Vector2 from = new Vector2(middles.Min(at => at.X), middles.Min(at => at.Y)) - room;
        Vector2 to = new Vector2(middles.Max(at => at.X), middles.Max(at => at.Y)) + room;
        Rect2I area = new((Vector2I)from.Floor(), (Vector2I)(to - from).Ceil());
        AddChild(new Sprite2D { Texture = ImageTexture.CreateFromImage(Paint(area, town, shore, projection)), Centered = false, Position = area.Position });
    }

    private Image Paint(Rect2I area, TownMap town, IShoreline shore, IIsometricProjection projection)
    {
        float[,] depth = new float[area.Size.X, area.Size.Y];
        for (int y = 0; y < area.Size.Y; y++)
        {
            for (int x = 0; x < area.Size.X; x++)
            {
                depth[x, y] = shore.Depth(town, projection.ToGrid(area.Position + new Vector2(x + 0.5f, y + 0.5f)));
            }
        }

        Image image = Image.CreateEmpty(area.Size.X, area.Size.Y, false, Image.Format.Rgba8);
        for (int y = 0; y < area.Size.Y; y++)
        {
            for (int x = 0; x < area.Size.X; x++)
            {
                // Patterns hang from the world's own pixels, so that they do not move with the size of the picture.
                Vector2I at = area.Position + new Vector2I(x, y);
                if (depth[x, y] > 0)
                {
                    // Rows of water this far below dry land are under the far bank.
                    int under = Enumerable.Range(1, lip + 2).FirstOrDefault(above => y >= above && depth[x, y - above] <= 0);
                    bool near = y + 1 < area.Size.Y && depth[x, y + 1] <= 0;
                    image.SetPixel(x, y, Water(at, depth[x, y], under, near));
                }
                else if (depth[x, y] > -bank && Bank(at, -depth[x, y] / bank) is Color soil)
                {
                    image.SetPixel(x, y, soil);
                }
            }
        }

        return image;
    }

    // Damp earth at the water's edge, breaking up into the grass further out.
    private Color? Bank(Vector2I at, float outward)
    {
        if (outward > 0.55f && Threshold(at) < (outward - 0.55f) / 0.45f)
        {
            return null;
        }

        // Here and there a pale stone.
        uint stone = Hash(at.X / 3, at.Y / 2);
        return stone % 23 == 0 && outward < 0.7f ? earth[(at.Y & 1) == 0 ? ^1 : ^2]
            : outward < 0.2f ? earth[0]
            : earth[Hash(at.X, at.Y) % 4 == 0 ? 2 : 1];
    }

    private Color Water(Vector2I at, float depth, int under, bool near)
    {
        // The far bank stands above the water and throws a shadow on it.
        if (under > 0)
        {
            return under == 1 ? earth[1] : under <= lip ? earth[0] : water[0];
        }

        // Light catches the water lapping at the near bank.
        if (near && Hash(at.X / 5, at.Y) % 3 != 0)
        {
            return water[^1];
        }

        // Short strokes of light, each set anywhere within its own patch so that they never line up.
        Vector2I patch = new(Mathf.FloorToInt(at.X / 26f), Mathf.FloorToInt(at.Y / 11f));
        uint chance = Hash(patch.X, patch.Y);
        int along = at.X - (patch.X * 26) - (int)(chance % 18);
        int down = at.Y - (patch.Y * 11) - (int)(chance / 18 % 9);
        if (depth > 0.5f && chance % 5 < 2 && down == 0 && along >= 0 && along < 3 + (chance / 162 % 4))
        {
            return water[chance % 7 == 0 ? ^1 : ^2];
        }

        // Paler in the shallows, dithered from shade to shade, with slow swells so that the rings are not even.
        float shade = 3.4f - (depth * 1.5f) + (Mathf.Sin((at.X * 0.045f) + (Mathf.Sin(at.Y * 0.11f) * 2f)) * 0.3f);
        shade = Math.Clamp(shade, 0.6f, water.Length - 2);
        int low = (int)shade;
        // Dithered only near where two shades meet, so that most of the water lies flat.
        float step = ((shade - low - 0.5f) * 3f) + 0.5f;
        return water[Math.Min(low + (step > Threshold(at) ? 1 : 0), water.Length - 2)];
    }

    // Ordered dithering, as in the art: a different bar for each pixel of a four by four square.
    private float Threshold(Vector2I at)
    {
        ReadOnlySpan<byte> order = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
        return (order[((at.Y & 3) * 4) + (at.X & 3)] + 0.5f) / 16f;
    }

    private uint Hash(int x, int y)
    {
        uint hash = ((uint)x * 374761393u) ^ ((uint)y * 668265263u);
        return (hash ^ (hash >> 13)) * 1274126177u >> 8;
    }
}
