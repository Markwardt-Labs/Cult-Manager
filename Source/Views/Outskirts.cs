namespace Markwardt.CultManager;

/// <summary>
/// The country past the edge of town, wooded further than the camera can ever see, with the lamps of the streets
/// running on into it. Nothing out there takes part in the game.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class Outskirts
{
    private readonly int close = 5;
    private readonly int band = 64;
    private readonly PropKind[] woods = [PropKind.TreePine, PropKind.TreePine, PropKind.TreeOak, PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeMaple, PropKind.TreeAutumn, PropKind.TreeSapling, PropKind.Bush, PropKind.BushRound];
    private readonly PropKind[] clearings = [PropKind.Bush, PropKind.Flowers, PropKind.FlowersRed, PropKind.FlowersBlue, PropKind.TallGrass, PropKind.TallGrass, PropKind.Rock, PropKind.Stump, PropKind.Log, PropKind.TreeSapling];

    /// <summary>
    /// Initializes a new instance of the <see cref="Outskirts"/> class and plants the country.
    /// </summary>
    /// <param name="town">The town.</param>
    /// <param name="streets">Its streets.</param>
    /// <param name="seed">The seed.</param>
    /// <param name="margin">How many cells past the town it reaches.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="scenery">The town's scenery, whose pictures it shares and which lights the lamps.</param>
    /// <param name="far">The layer for what nobody ever passes behind.</param>
    public Outskirts(TownMap town, IReadOnlyList<Street> streets, int seed, int margin, IIsometricProjection projection, SceneryView scenery, Node far)
    {
        Random random = new(seed + 9);
        SortedDictionary<int, List<(Rect2 Area, Vector2 Corner, float Foot)>> bands = [];
        for (int y = -margin; y < town.Height + margin; y += 2)
        {
            for (int x = -margin; x < town.Width + margin; x += 2)
            {
                GridCell cell = new(x + random.Next(2), y + random.Next(2));
                int road = streets.Min(street => Beside(street, cell));
                if (town.Has(cell) || road < 2)
                {
                    continue;
                }

                // Broad patches of thick wood with open ground between them.
                float thickness = MathF.Sin(cell.X * 0.11f) + MathF.Sin(cell.Y * 0.13f) + MathF.Sin((cell.X + cell.Y) * 0.07f);
                bool wooded = thickness > -0.5f;
                if (random.Next(10) >= (wooded ? 8 : 5))
                {
                    continue;
                }

                PropKind[] kinds = wooded ? woods : clearings;
                PropKind kind = kinds[random.Next(kinds.Length)];
                if (kind.Width > 1)
                {
                    kind = PropKind.Bush;
                }

                Rect2 area = scenery.Sheet.Area(kind) ?? default;
                Vector2 anchor = projection.FootprintAnchor(cell, 1, 1);
                bool passed = road < close || (cell.X >= -close && cell.Y >= -close && cell.X < town.Width + close && cell.Y < town.Height + close);
                if (passed)
                {
                    scenery.Single(kind, anchor);
                    continue;
                }

                int row = (int)MathF.Floor(anchor.Y / band);
                if (!bands.TryGetValue(row, out List<(Rect2 Area, Vector2 Corner, float Foot)>? planted))
                {
                    bands[row] = planted = [];
                }

                planted.Add((area, anchor - new Vector2(16, area.Size.Y), anchor.Y));
            }
        }

        // Nearer rows are added later and so drawn over those behind.
        foreach (List<(Rect2 Area, Vector2 Corner, float Foot)> planted in bands.Values)
        {
            far.AddChild(new Grove(scenery.Sheet.Texture, [.. planted.OrderBy(tree => tree.Foot)]) { Material = scenery.Glass });
        }

        foreach (Street street in streets)
        {
            int length = street.AlongX ? town.Width : town.Height;
            for (int along = 4 - (12 * (margin / 12)); along < length + margin; along += 12)
            {
                if (along >= 0 && along < length)
                {
                    continue;
                }

                int across = (along / 12 % 2) == 0 ? street.Start : street.End - 1;
                scenery.Light(street.AlongX ? new GridCell(along, across) : new GridCell(across, along));
            }
        }
    }

    // How many cells lie between a cell and a street, run on past the town.
    private int Beside(Street street, GridCell cell)
    {
        int across = street.AlongX ? cell.Y : cell.X;
        return across < street.Start ? street.Start - across : across >= street.End ? across - street.End + 1 : 0;
    }
}
