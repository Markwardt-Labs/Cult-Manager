namespace Markwardt.CultManager;

/// <summary>
/// The title screen.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class MainMenu : Control
{
    private VBoxContainer column = null!;
    private Dialogs dialogs = null!;
    private Label notice = null!;
    private Button resume = null!;
    private Label saved = null!;

    /// <summary>Gets the assets.</summary>
    [Inject]
    public required IShelf Shelf { get; init; }

    /// <summary>Gets the theme.</summary>
    [Inject]
    public required IThemeBuilder Themes { get; init; }

    /// <summary>Gets the pictures in the cult's colours.</summary>
    [Inject]
    public required ILivery Livery { get; init; }

    /// <summary>Gets the choices of identity.</summary>
    [Inject]
    public required IIdentityCatalog Identities { get; init; }

    /// <summary>Gets the game.</summary>
    [Inject]
    public required IGameSession Session { get; init; }

    /// <summary>Gets the saved game.</summary>
    [Inject]
    public required ISaveStore Saves { get; init; }

    /// <summary>Gets the player's preferences.</summary>
    [Inject]
    public required IPreferenceStore Preferences { get; init; }

    /// <summary>Gets sights and sounds.</summary>
    [Inject]
    public required ISignals Signals { get; init; }

    /// <summary>Gets what holds time still, which a question asks of it.</summary>
    [Inject]
    public required ISimulation Simulation { get; init; }

    /// <summary>Gets what time runs by, which a question asks of it.</summary>
    [Inject]
    public required IGameClock Clock { get; init; }

    /// <summary>Gets the game scene.</summary>
    [Inject(SceneKeys.Game)]
    public required ISceneAsset GameScene { get; init; }

    /// <inheritdoc />
    public override void _Ready()
    {
        Theme = Themes.Build();
        TextureRect backdrop = new() { Texture = Shelf.Get<Texture2D>(TextureKeys.MenuBackdrop), TextureFilter = TextureFilterEnum.Nearest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered };
        AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        Label title = new() { Text = "Cult Manager", ThemeTypeVariation = "Title", Position = new Vector2(80, 70) };
        AddChild(title);
        Label subtitle = new() { Text = "Something beneath Pine Valley is waiting for you.", ThemeTypeVariation = "Toast", Position = new Vector2(86, 140) };
        AddChild(subtitle);

        Flourish underline = new() { Position = new Vector2(86, 168), Size = new Vector2(380, 14) };
        AddChild(underline);

        Control shrine = new() { Position = new Vector2(12, 212), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shrine);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(300, 0) };
        shrine.Enshrine(panel, true);
        column = panel.Column(10);
        column.Action("New game", New).ThemeTypeVariation = "Rite";
        resume = column.Action("Continue", Continue, Saves.Exists ? null : "There is no saved game.");
        resume.ThemeTypeVariation = "Rite";
        saved = column.Text(string.Empty, "Faint");
        saved.HorizontalAlignment = HorizontalAlignment.Center;
        saved.Visible = false;
        column.Action("Settings", () => AddChild(new PreferencesPanel(Preferences, Signals, () => { }))).ThemeTypeVariation = "Rite";
        column.Action("Quit", () => GetTree().Quit()).ThemeTypeVariation = "Rite";
        notice = column.Text(string.Empty, "Faint");
        notice.Visible = false;
        dialogs = new Dialogs(Simulation, Clock);
        AddChild(dialogs);
        Look();
    }

    private async void Look()
    {
        if (Saves.Exists)
        {
            GameState? state = await Saves.Read();
            saved.Text = state?.Summary ?? "A saved game that cannot be read";
            saved.Visible = true;
            resume.Disabled = state is null;
            resume.TooltipText = state is null ? "The saved game is damaged or from another version." : string.Empty;
        }
    }

    private void New()
    {
        if (!Saves.Exists)
        {
            Found();
            return;
        }

        // The new game saves itself over the old one within minutes, so this is the moment to ask.
        dialogs.Ask("Start Anew?", $"There is a saved game: {saved.Text}.\n\nA new cult will be saved over it.",
            new Choice("Keep the saved game", () => { }, Escape: true),
            new Choice("Found a new cult", Found));
    }

    private void Found()
    {
        IdentityPanel panel = null!;
        panel = new IdentityPanel(Livery, Themes, Identities, Identities.Outfits(new CultState()), new CultIdentity(), "Found Your Cult", "Begin", identity => Begin(identity, panel.Wariness ?? Wariness.Ordinary), () => { }) { Wariness = Wariness.Ordinary };
        AddChild(panel);
    }

    private async void Begin(CultIdentity identity, Wariness wariness)
    {
        Session.New(Random.Shared.Next(1, 100000), identity, wariness);
        await GameScene.Open();
    }

    private async void Continue()
    {
        if (await Saves.Read() is GameState state)
        {
            Session.Restore(state);
            await GameScene.Open();
        }
        else
        {
            notice.Text = "The saved game could not be read.";
            notice.Visible = true;
        }
    }
}
