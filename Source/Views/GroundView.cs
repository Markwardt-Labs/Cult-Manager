namespace Markwardt.CultManager;

/// <summary>
/// One square of ground tiles, drawn once. Past the edge of town it is the same turf, with the streets running on.
/// Under water it is turf too, as ponds are painted over it whole. In the city the pavements and roads are littered and
/// stained, from a sheet of four rows: rubbish, stains, cracks and soot.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class GroundView(Texture2D atlas, Texture2D decals, Texture2D? grime, TownMap town, IReadOnlyList<Street> streets, IIsometricProjection projection, Rect2I cells) : Node2D
{
    /// <inheritdoc />
    public override void _Draw()
    {
        for (int y = cells.Position.Y; y < cells.End.Y; y++)
        {
            for (int x = cells.Position.X; x < cells.End.X; x++)
            {
                Ground ground = At(new GridCell(x, y));
                ground = ground == Ground.Water ? Ground.Lawn : ground;
                uint hash = (((uint)x * 374761393u) ^ ((uint)y * 668265263u)) >> 7;
                Vector2 corner = projection.ToScreen(new Vector2(x, y)) - new Vector2(16, 8);
                DrawTextureRectRegion(atlas, new Rect2(corner, new Vector2(32, 16)), new Rect2((int)(hash & 3) * 32, (int)ground * 16, 32, 16));
                // Tufts, daisies and pebbles keep open turf from looking like a carpet.
                if (ground is Ground.Lawn or Ground.Grass && (hash >> 2) % 5 == 0)
                {
                    DrawTextureRectRegion(decals, new Rect2(corner, new Vector2(32, 16)), new Rect2((int)((hash >> 6) & 7) * 32, 0, 32, 16));
                }

                if (grime is not null && Grimy(ground, (hash >> 3) % 100) is int row)
                {
                    DrawTextureRectRegion(grime, new Rect2(corner, new Vector2(32, 16)), new Rect2((int)((hash >> 10) & 7) * 32, row * 16, 32, 16));
                }
            }
        }
    }

    private int? Grimy(Ground ground, uint roll)
        => ground switch
        {
            Ground.Sidewalk => roll < 14 ? 0 : roll < 26 ? 1 : roll < 34 ? 2 : roll < 48 ? 3 : null,
            Ground.Concrete => roll < 25 ? 0 : roll < 45 ? 1 : roll < 60 ? 2 : roll < 80 ? 3 : null,
            Ground.Plaza => roll < 10 ? 0 : roll < 22 ? 1 : roll < 30 ? 2 : null,
            Ground.Path => roll < 8 ? 0 : null,
            Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast => roll < 8 ? 2 : roll < 15 ? 1 : roll < 19 ? 0 : null,
            _ => null,
        };

    private Ground At(GridCell cell)
    {
        if (town.Has(cell))
        {
            return town.GroundAt(cell);
        }

        foreach (Street street in streets)
        {
            int across = street.AlongX ? cell.Y : cell.X;
            if (across >= street.Start && across < street.End)
            {
                GridCell inside = new(Math.Clamp(cell.X, 0, town.Width - 1), Math.Clamp(cell.Y, 0, town.Height - 1));
                return town.GroundAt(inside);
            }
        }

        return town.Quarters.Count > 0 ? Ground.Concrete : Ground.Lawn;
    }
}
