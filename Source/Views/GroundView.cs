namespace Markwardt.CultManager;

/// <summary>
/// One square of ground tiles, drawn once. Past the edge of town it is the same turf, with the streets running on.
/// Under water it is turf too, as ponds are painted over it whole.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class GroundView(Texture2D atlas, Texture2D decals, TownMap town, IReadOnlyList<Street> streets, IIsometricProjection projection, Rect2I cells) : Node2D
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
            }
        }
    }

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
