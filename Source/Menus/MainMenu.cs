namespace Markwardt.CultManager;

/// <summary>
/// The title screen.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class MainMenu : Control
{
    private VBoxContainer column = null!;
    private Label notice = null!;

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

        PanelContainer panel = new() { Position = new Vector2(86, 200), CustomMinimumSize = new Vector2(300, 0) };
        AddChild(panel);
        column = panel.Column(10);
        column.Action("New Game", New);
        column.Action("Continue", Continue, Saves.Exists ? null : "There is no saved game.");
        column.Action("Settings", () => AddChild(new PreferencesPanel(Preferences, Signals, () => { })));
        column.Action("Quit", () => GetTree().Quit());
        notice = column.Text(string.Empty, "Faint");
    }

    private void New()
        => AddChild(new IdentityPanel(Livery, Themes, Identities, new CultIdentity(), "Found Your Cult", "Begin", Begin, () => { }));

    private async void Begin(CultIdentity identity)
    {
        Session.New(Random.Shared.Next(1, 100000), identity);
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
        }
    }
}
