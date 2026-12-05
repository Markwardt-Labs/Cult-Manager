namespace Markwardt.CultManager;

/// <summary>
/// Every plain prop's picture on one sheet. Thousands of them stand in town, and neighbours in drawing order are
/// only drawn together when they come from the same texture.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class PropSheet
{
    private readonly Dictionary<(PropKind Kind, int Look), Rect2> areas = [];

    /// <summary>
    /// Initializes a new instance of the <see cref="PropSheet"/> class and packs the pictures.
    /// </summary>
    /// <param name="livery">Pictures.</param>
    public PropSheet(ILivery livery)
    {
        int width = 1024;
        // What wears the cult's colours is repainted when they change, so it stays on its own.
        List<((PropKind Kind, int Look) Prop, Image Picture)> pictures =
        [
            .. Enum.GetValues<PropKind>()
                .Where(kind => !kind.Parked && kind is not (PropKind.BillboardCult or PropKind.RitualCircle or PropKind.Soapbox))
                .SelectMany(kind => Enumerable.Range(0, kind.Looks).Select(look => ((kind, look), livery.Prop(kind, look).GetImage())))
                .OrderByDescending(entry => entry.Item2.GetHeight()),
        ];
        (int x, int y, int row) = (0, 0, 0);
        foreach (((PropKind Kind, int Look) prop, Image picture) in pictures)
        {
            if (x + picture.GetWidth() > width)
            {
                (x, y, row) = (0, y + row + 1, 0);
            }

            areas[prop] = new Rect2(x, y, picture.GetWidth(), picture.GetHeight());
            x += picture.GetWidth() + 1;
            row = Math.Max(row, picture.GetHeight());
        }

        Image sheet = Image.CreateEmpty(width, y + row, false, Image.Format.Rgba8);
        foreach (((PropKind Kind, int Look) prop, Image picture) in pictures)
        {
            picture.Convert(Image.Format.Rgba8);
            sheet.BlitRect(picture, new Rect2I(Vector2I.Zero, picture.GetSize()), (Vector2I)areas[prop].Position);
        }

        Texture = ImageTexture.CreateFromImage(sheet);
    }

    /// <summary>Gets the sheet.</summary>
    public Texture2D Texture { get; }

    /// <summary>
    /// Gets where a prop's picture lies on the sheet.
    /// </summary>
    /// <param name="kind">The prop.</param>
    /// <param name="look">Which of its pictures.</param>
    /// <returns>The rectangle, or null for those not on it.</returns>
    public Rect2? Area(PropKind kind, int look = 0)
        => areas.TryGetValue((kind, look), out Rect2 area) ? area : null;
}
