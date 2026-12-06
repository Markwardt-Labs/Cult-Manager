namespace Markwardt.CultManager;

/// <summary>
/// Paints what the cult has fitted to its home onto the picture of the house and its lot, in the yard in front of it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class HomeYard(ILivery livery)
{
    private readonly int lotCells = 14;
    private readonly Dictionary<Upgrade, (PropKind Kind, int X, int Y)[]> yards = new()
    {
        [Upgrade.TrainingYard] = [(PropKind.TyrePile, 12, 12), (PropKind.Log, 11, 10)],
        [Upgrade.Pantry] = [(PropKind.VegetableBed, 9, 12)],
        [Upgrade.PrintingPress] = [(PropKind.Pallets, 10, 12)],
        [Upgrade.Dormitory] = [(PropKind.Tarp, 12, 8)],
        [Upgrade.Safehouse] = [(PropKind.Doghouse, 11, 12)],
        [Upgrade.RitualChamber] = [(PropKind.Obelisk, 12, 11), (PropKind.Candles, 12, 10)],
        [Upgrade.Armory] = [(PropKind.Crates, 8, 12), (PropKind.Barrel, 9, 10)],
        [Upgrade.BroadcastBooth] = [(PropKind.PowerPole, 10, 9)],
    };

    /// <summary>
    /// Makes the picture of the house with the yard that goes with the rooms fitted.
    /// </summary>
    /// <param name="lot">The house as its rung made it.</param>
    /// <param name="upgrades">The rooms fitted.</param>
    /// <returns>The same picture if there is nothing to add, or a new one.</returns>
    public Texture2D Dress(Texture2D lot, IReadOnlyCollection<Upgrade> upgrades)
    {
        List<(PropKind Kind, int X, int Y)> placed = [.. yards.Where(yard => upgrades.Contains(yard.Key)).SelectMany(yard => yard.Value).OrderBy(prop => prop.X + prop.Y)];
        if (placed.Count == 0)
        {
            return lot;
        }

        Image image = lot.GetImage();
        image.Convert(Image.Format.Rgba8);
        int height = image.GetHeight();
        foreach ((PropKind kind, int x, int y) in placed)
        {
            Image prop = livery.Prop(kind).GetImage();
            prop.Convert(Image.Format.Rgba8);
            (int gx, int gy) = (x + kind.Width, y + kind.Depth);
            int left = ((gx - gy) * 16) + (lotCells * 16) - (kind.Width * 16);
            int top = height - ((((2 * lotCells) - (gx + gy)) * 8) + prop.GetHeight());
            image.BlendRect(prop, new Rect2I(Vector2I.Zero, prop.GetSize()), new Vector2I(left, top));
        }

        return ImageTexture.CreateFromImage(image);
    }
}
