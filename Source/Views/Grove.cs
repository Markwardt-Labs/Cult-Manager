namespace Markwardt.CultManager;

/// <summary>
/// A row of trees nobody ever passes behind, drawn once from the farthest to the nearest.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Grove(Texture2D sheet, IReadOnlyList<(Rect2 Area, Vector2 Corner, float Foot)> trees) : Node2D
{
    /// <inheritdoc />
    public override void _Draw()
    {
        foreach ((Rect2 area, Vector2 corner, float _) in trees)
        {
            DrawTextureRectRegion(sheet, new Rect2(corner, area.Size), area);
        }
    }
}
