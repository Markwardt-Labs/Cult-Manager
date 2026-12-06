namespace Markwardt.CultManager;

/// <summary>
/// A rule across its room with a stone at its middle, drawn with the theme's pictures.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Flourish : Control
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Flourish"/> class.
    /// </summary>
    public Flourish()
    {
        CustomMinimumSize = new Vector2(0, 10);
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        Texture2D line = GetThemeIcon("line", nameof(Flourish));
        Texture2D gem = GetThemeIcon("gem", nameof(Flourish));
        float side = MathF.Floor((Size.X - gem.GetWidth()) / 2);
        float top = MathF.Floor((Size.Y - line.GetHeight()) / 2);
        Rect2 half = new(0, top, side, line.GetHeight());
        DrawTextureRect(line, half, false);
        DrawTexture(gem, new Vector2(side, top));
        // The other side is the same, turned about.
        DrawSetTransform(new Vector2(Size.X, 0), 0, new Vector2(-1, 1));
        DrawTextureRect(line, half, false);
    }
}
