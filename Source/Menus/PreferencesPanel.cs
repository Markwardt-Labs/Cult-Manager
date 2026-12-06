namespace Markwardt.CultManager;

/// <summary>
/// The settings screen. It covers whatever is behind it, takes effect as it is changed and writes the
/// preferences as it closes.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class PreferencesPanel : Control
{
    private readonly IPreferenceStore preferences;
    private readonly ISignals signals;
    private readonly Action closed;
    private readonly ulong settling = 500;
    private ulong raised;
    private CheckButton full = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesPanel"/> class.
    /// </summary>
    /// <param name="preferences">The preferences.</param>
    /// <param name="signals">Sounds, to let a loudness be heard.</param>
    /// <param name="closed">What happens once the screen has gone.</param>
    public PreferencesPanel(IPreferenceStore preferences, ISignals signals, Action closed)
    {
        this.preferences = preferences;
        this.signals = signals;
        this.closed = closed;
        Name = nameof(PreferencesPanel);
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        raised = Time.GetTicksMsec();
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.7f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer middle = new() { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(420, 0) };
        middle.Enshrine(panel, false);
        VBoxContainer column = panel.Column(10);
        column.Heading("Settings").HorizontalAlignment = HorizontalAlignment.Center;
        column.Rule();

        Loudness(column, "Music", preferences.Current.Music, value => preferences.Change(preferences.Current with { Music = value }));
        Loudness(column, "Sounds", preferences.Current.Effects, value =>
        {
            preferences.Change(preferences.Current with { Effects = value });
            signals.Play(Cue.Click);
        });

        full = new() { Text = "Full screen", TooltipText = "F11 toggles it from anywhere.", ButtonPressed = preferences.Current.Fullscreen, FocusMode = FocusModeEnum.None };
        full.Toggled += on =>
        {
            preferences.Change(preferences.Current with { Fullscreen = on });
            DisplayServer.WindowSetMode(on ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        };
        column.AddChild(full);
        CheckButton large = new() { Text = "Larger interface", ButtonPressed = preferences.Current.UiScale > 1, FocusMode = FocusModeEnum.None, TooltipText = "Draws everything a quarter larger. The town can be zoomed back out with the wheel." };
        large.Toggled += on =>
        {
            preferences.Change(preferences.Current with { UiScale = on ? 1.25 : 1 });
            GetWindow().ContentScaleFactor = (float)preferences.Current.UiScale;
        };
        column.AddChild(large);
        CheckButton news = new() { Text = "Keep news up longer", ButtonPressed = preferences.Current.LongNews, FocusMode = FocusModeEnum.None, TooltipText = "News fades after twenty seconds, not nine." };
        news.Toggled += on => preferences.Change(preferences.Current with { LongNews = on });
        column.AddChild(news);
        CheckButton plain = new() { Text = "Plain weather", ButtonPressed = preferences.Current.PlainWeather, FocusMode = FocusModeEnum.None, TooltipText = "Leaves out the rain's rings and puddles, the birds and the cloud shadows. Rain and fog still show." };
        plain.Toggled += on => preferences.Change(preferences.Current with { PlainWeather = on });
        column.AddChild(plain);
        CheckButton slow = new() { Text = "Slow time on bad news", ButtonPressed = preferences.Current.SlowOnTrouble, FocusMode = FocusModeEnum.None, TooltipText = "Arrests, raids, fights, desertions, unpaid bills and hunger end the fast forward." };
        slow.Toggled += on => preferences.Change(preferences.Current with { SlowOnTrouble = on });
        column.AddChild(slow);
        CheckButton done = new() { Text = "Slow time when an order is done", ButtonPressed = preferences.Current.SlowOnDone, FocusMode = FocusModeEnum.None, TooltipText = "A mission finishing, or a duty that can go no further." };
        done.Toggled += on => preferences.Change(preferences.Current with { SlowOnDone = on });
        column.AddChild(done);
        CheckButton away = new() { Text = "Pause while in another window", TooltipText = "The game holds still while another program has focus.", ButtonPressed = preferences.Current.PauseAway, FocusMode = FocusModeEnum.None };
        away.Toggled += on => preferences.Change(preferences.Current with { PauseAway = on });
        column.AddChild(away);
        CheckButton hints = new() { Text = "Hints for new cults", ButtonPressed = preferences.Current.Hints, FocusMode = FocusModeEnum.None, TooltipText = "Up to the fifth reputation level, a line points out what is idle or stuck." };
        hints.Toggled += on => preferences.Change(preferences.Current with { Hints = on });
        column.AddChild(hints);
        CheckButton cheats = new() { Text = "Cheat mode", ButtonPressed = preferences.Current.Cheats, FocusMode = FocusModeEnum.None, TooltipText = "Adds a cheat page (F9) in a game, with shortcuts to funds, supplies, followers and reputation." };
        cheats.Toggled += on => preferences.Change(preferences.Current with { Cheats = on });
        column.AddChild(cheats);
        column.Action("Done", Leave).ThemeTypeVariation = "Rite";
    }

    /// <inheritdoc />
    public override void _Process(double delta)
        => full.SetPressedNoSignal(preferences.Current.Fullscreen);

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // The second press of a double click that opened this must not flip whatever lies under it.
        if (@event is InputEventMouseButton { Pressed: true, DoubleClick: true } && Time.GetTicksMsec() - raised < settling)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape or Key.Enter or Key.KpEnter })
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    private void Loudness(Container parent, string name, double value, Action<double> changed)
    {
        HBoxContainer row = parent.Row(10);
        row.Tag(name).CustomMinimumSize = new Vector2(80, 0);
        HSlider slider = new() { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = FocusModeEnum.None };
        row.AddChild(slider);
        Label shown = row.Tag($"{value:P0}");
        shown.CustomMinimumSize = new Vector2(52, 0);
        shown.HorizontalAlignment = HorizontalAlignment.Right;
        slider.ValueChanged += to =>
        {
            shown.Text = $"{to:P0}";
            changed(to);
        };
    }

    private async void Leave()
    {
        QueueFree();
        closed();
        await preferences.Save();
    }
}
