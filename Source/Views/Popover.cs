namespace Markwardt.CultManager;

/// <summary>
/// An explanation put up by a click, which stays until the next click or Esc. Neither of those reaches what is
/// underneath, or looking something up would also walk the prophet or close the panel asked about.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Popover : Control
{
    private readonly Control about;
    private readonly string words;

    /// <summary>
    /// Initializes a new instance of the <see cref="Popover"/> class.
    /// </summary>
    /// <param name="about">What was clicked, which the words go beneath.</param>
    /// <param name="words">The explanation.</param>
    public Popover(Control about, string words)
    {
        this.about = about;
        this.words = words;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        PanelContainer panel = new() { ThemeTypeVariation = "TooltipPanel", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(panel);
        panel.AddChild(new Label { Text = words, ThemeTypeVariation = "TooltipLabel" });
        Vector2 under = about.GlobalPosition + new Vector2(0, about.Size.Y + 2);
        Vector2 room = GetViewportRect().Size - panel.GetCombinedMinimumSize() - new Vector2(4, 4);
        panel.GlobalPosition = under.Clamp(Vector2.Zero, room.Max(Vector2.Zero));
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, PhysicalKeycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            QueueFree();
        }
    }

    /// <inheritdoc />
    public override void _GuiInput(InputEvent @event)
    {
        AcceptEvent();
        // On letting go, so that the release does not fall to whatever was under the pointer.
        if (@event is InputEventMouseButton { Pressed: false })
        {
            QueueFree();
        }
    }
}
