namespace Markwardt.CultManager;

/// <summary>
/// The cult's symbol in a round setting over the top of the panel it is a child of, drawn with the theme's
/// pictures. It takes no room.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Crest : Control
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Crest"/> class.
    /// </summary>
    public Crest()
    {
        CustomMinimumSize = new Vector2(56, 0);
        SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        // Lifted out of the panel it is laid in, to sit astride the top of the frame.
        Vector2 at = new(0, -((PanelContainer)GetParent()).GetThemeStylebox("panel").GetMargin(Side.Top) - 30);
        DrawTexture(GetThemeIcon("medallion", nameof(Crest)), at);
        DrawTextureRect(GetThemeIcon("symbol", nameof(Crest)), new Rect2(at + new Vector2(12, 12), 32, 32), false);
    }
}
