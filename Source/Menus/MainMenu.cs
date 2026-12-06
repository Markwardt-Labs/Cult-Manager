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
    private Button load = null!;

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
        resume = column.Action("Continue", Continue, Saves.Exists ? null : "There is no saved game.", "Resumes the cult played last.");
        resume.ThemeTypeVariation = "Rite";
        column.Action("Start", Found, tooltip: "Founds a new cult. Cults already saved are kept.").ThemeTypeVariation = "Rite";
        load = column.Action("Load", Choose, Saves.Exists ? null : "There is no saved game.", "Resumes any cult that has been saved.");
        load.ThemeTypeVariation = "Rite";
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
        if (Saves.Exists && await Saves.Read() is null)
        {
            resume.Disabled = true;
            resume.TooltipText = "The saved games are damaged or from another version.";
        }
    }

    private async void Choose()
    {
        IReadOnlyList<SavedGame> games = await Saves.List();
        if (games.Count == 0)
        {
            notice.Text = "There is no saved game.";
            notice.Visible = true;
            return;
        }

        AddChild(new LoadPanel(games, async game => await Resume(game.Id), Discard, () => { }));
    }

    private void Discard(SavedGame game)
        => dialogs.Ask("Throw this cult away?", $"{game.Summary}\n\nIts saved game will be deleted for good.",
            new Choice("Keep it", () => { }, Escape: true),
            new Choice("Delete it", async () =>
            {
                await Saves.Delete(game.Id);
                GetNodeOrNull<LoadPanel>(nameof(LoadPanel))?.QueueFree();
                bool left = Saves.Exists;
                resume.Disabled = !left;
                load.Disabled = !left;
                if (left)
                {
                    Choose();
                }
            }));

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
        => await Resume(null);

    private async Task Resume(string? id)
    {
        if ((id is null ? await Saves.Read() : await Saves.Open(id)) is GameState state)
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
