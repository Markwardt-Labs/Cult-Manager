namespace Markwardt.CultManager;

/// <summary>
/// A burning candle, drawn with the theme's pictures.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Candle : TextureRect
{
    private readonly int flicker;
    private readonly int[] flames = [0, 1, 0, 2];

    /// <summary>
    /// Initializes a new instance of the <see cref="Candle"/> class.
    /// </summary>
    /// <param name="flicker">Where in its flickering it starts, so that neighbors do not move as one.</param>
    public Candle(int flicker)
    {
        this.flicker = flicker;
        // Half again its size on the sheet, which keeps every drawn pixel square.
        CustomMinimumSize = new Vector2(33, 72);
        ExpandMode = ExpandModeEnum.IgnoreSize;
        SizeFlagsVertical = SizeFlags.ShrinkEnd;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.Nearest;
    }

    /// <inheritdoc />
    public override void _Ready()
        => Burn();

    /// <inheritdoc />
    public override void _Process(double delta)
        => Burn();

    private void Burn()
        => Texture = GetThemeIcon($"flame{flames[(int)((Time.GetTicksMsec() / 170) + (ulong)flicker) % flames.Length]}", nameof(Candle));
}
