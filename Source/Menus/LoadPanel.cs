namespace Markwardt.CultManager;

/// <summary>
/// The list of saved cults, from which one is resumed or thrown away. It covers whatever is behind it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class LoadPanel : Control
{
    private readonly IReadOnlyList<SavedGame> games;
    private readonly Action<SavedGame> load;
    private readonly Action<SavedGame> remove;
    private readonly Action closed;

    /// <summary>
    /// Initializes a new instance of the <see cref="LoadPanel"/> class.
    /// </summary>
    /// <param name="games">The saved cults, in the order to list them.</param>
    /// <param name="load">What happens when one is chosen.</param>
    /// <param name="remove">What happens when one is to be thrown away.</param>
    /// <param name="closed">What happens once the list has gone without a choice.</param>
    public LoadPanel(IReadOnlyList<SavedGame> games, Action<SavedGame> load, Action<SavedGame> remove, Action closed)
    {
        this.games = games;
        this.load = load;
        this.remove = remove;
        this.closed = closed;
        Name = nameof(LoadPanel);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.7f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer middle = new() { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(620, 0) };
        middle.Enshrine(panel, false);
        VBoxContainer column = panel.Column(10);
        column.Heading("Load a Cult").HorizontalAlignment = HorizontalAlignment.Center;
        column.Rule();

        ScrollContainer scroll = new() { CustomMinimumSize = new Vector2(0, Math.Min(games.Count, 8) * 40), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddChild(scroll);
        VBoxContainer list = new() { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);
        foreach (SavedGame game in games)
        {
            HBoxContainer row = list.Row(6);
            Button choose = row.Action(game.Summary, () => load(game), game.Readable ? null : "This saved game is damaged or from another version.", $"Last played {game.Saved.ToLocalTime():yyyy-MM-dd HH:mm}.");
            choose.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            choose.Alignment = HorizontalAlignment.Left;
            row.Action("Delete", () => remove(game), tooltip: "Throws this cult away for good.");
        }

        column.Action("Back", Leave).ThemeTypeVariation = "Rite";
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    private void Leave()
    {
        QueueFree();
        closed();
    }
}
