namespace Markwardt.CultManager;

/// <summary>
/// The sheen of standing water on the paved ground, faded in with the rain by its owner.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class PuddlesView : Node2D
{
    private readonly Texture2D sheen;
    private readonly List<Vector2> spots;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuddlesView"/> class.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="puddles">Where the puddles are.</param>
    /// <param name="projection">The view's projection.</param>
    public PuddlesView(TownMap town, IPuddles puddles, IIsometricProjection projection)
    {
        sheen = Sheen();
        spots = [.. puddles.Cells(town).Select(cell => projection.ToScreen(new Vector2(cell.X + 0.5f, cell.Y + 0.5f)) - (sheen.GetSize() / 2))];
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        foreach (Vector2 spot in spots)
        {
            DrawTexture(sheen, spot);
        }
    }

    private Texture2D Sheen()
    {
        Image image = Image.CreateEmpty(26, 12, false, Image.Format.Rgba8);
        for (int y = 0; y < image.GetHeight(); y++)
        {
            for (int x = 0; x < image.GetWidth(); x++)
            {
                float distance = new Vector2((x - 12.5f) / 13f, (y - 5.5f) / 6f).Length();
                if (distance < 1f)
                {
                    // Two stepped bands keep it in keeping with the pixel art.
                    image.SetPixel(x, y, distance < 0.55f ? new Color(0.78f, 0.85f, 0.95f, 0.42f) : new Color(0.55f, 0.63f, 0.74f, 0.32f));
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
