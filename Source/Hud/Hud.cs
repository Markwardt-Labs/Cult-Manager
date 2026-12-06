namespace Markwardt.CultManager;

/// <summary>
/// The interface over the world: resources, reputation, quick actions, missions, the side panel, news
/// and dialogs. It starts nearly bare; each part appears once a reputation level reveals it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Hud : CanvasLayer
{
    private readonly Dictionary<PageKind, ISidePage> pages = [];
    private readonly Dictionary<Icon, (Control Box, Label Value)> stats = [];
    private readonly Dictionary<int, Button> speeds = [];
    private readonly List<(Control Line, double Born, bool Grave)> toasts = [];
    private readonly Dictionary<PageKind, int> scrolls = [];
    private readonly List<(Label Words, Person Over, Vector2 At, int Place, double Born)> floaters = [];
    private readonly double floating = 2.2;
    private readonly float toastWidth = 600;
    private readonly float insideWidth = 300;
    private readonly float barHeight = 56;
    private readonly int tabSize = 36;
    // Roughly the room one mission takes in the corner, and what frames the list of them.
    private readonly ulong settling = 500;
    private readonly float missionHeight = 78;
    private readonly float missionFrame = 110;
    private readonly float missionRest = 48;
    private readonly float moreHeight = 32;
    private readonly string[] standingNames = ["Overlooked", "Ordinary", "Respected", "Influential", "Powerful"];
    private readonly Dictionary<PageKind, Button> tabs = [];
    private readonly Dictionary<int, (Label Status, ProgressBar Bar)> progress = [];
    private readonly HashSet<PageKind> seenTabs = [];
    private readonly List<(SpellDefinition Spell, Button Button)> battleSpells = [];
    private readonly (PageKind Page, Icon Icon, Key Key, string Tip, Feature Feature)[] tabbed =
    [
        (PageKind.Prospects, Icon.Charm, Key.P, "Prospects (P)", Feature.Prospects),
        (PageKind.Flock, Icon.Flock, Key.F, "The faithful (F)", Feature.Followers),
        (PageKind.Duties, Icon.Duties, Key.U, "Duties (U)", Feature.Duties),
        (PageKind.Supply, Icon.Supplies, Key.R, "Supply (R)", Feature.SupplyPanel),
        (PageKind.Sanctum, Icon.Sanctum, Key.H, "Home (H)", Feature.Home),
        (PageKind.Missions, Icon.Missions, Key.M, "Missions (M)", Feature.Missions),
        (PageKind.Town, Icon.Town, Key.T, "The town (T)", Feature.Town),
        (PageKind.Spells, Icon.Spells, Key.G, "Dark arts (G)", Feature.DarkArts),
        (PageKind.City, Icon.Sigil, Key.Y, "The city (Y)", Feature.City),
        (PageKind.World, Icon.Map, Key.O, "World map (O)", Feature.World),
    ];
    private Control root = null!;
    private Dialogs dialogs = null!;
    private PanelContainer side = null!;
    private VBoxContainer sideContent = null!;
    private Label sideTitle = null!;
    private Label sideAside = null!;
    private Button sideAsk = null!;
    private ScrollContainer sideScroll = null!;
    private VBoxContainer reputationPanel = null!;
    private PanelContainer missionsPanel = null!;
    private VBoxContainer missionList = null!;
    private VBoxContainer corner = null!;
    private VBoxContainer actionList = null!;
    private Label counsel = null!;
    private HBoxContainer speedRow = null!;
    private string actionSignature = string.Empty;
    private int depthSeen;
    private int resumed = 1;
    private Label battleTime = null!;
    private PanelContainer battlePanel = null!;
    private VBoxContainer battleContent = null!;
    private VBoxContainer toastList = null!;
    private PanelContainer hover = null!;
    private Label hoverText = null!;
    private Label aimText = null!;
    private Button leave = null!;
    private HBoxContainer indoorRow = null!;
    private Button lower = null!;
    private Button higher = null!;
    private Button storey = null!;
    private Button walls = null!;
    private Label time = null!;
    private TextureRect sky = null!;
    private string sideSignature = string.Empty;
    private string reputationSignature = string.Empty;
    private string missionSignature = string.Empty;
    private ulong recalledAt;
    private string battleSignature = string.Empty;
    private PageKind shown;
    private double now;
    private double sinceRefresh;
    private bool patronAsked;
    private bool sourcesHidden;
    private bool indoors;
    private Label ready = null!;
    private Label wavering = null!;
    private Label idle = null!;
    private Label movable = null!;
    private Label stuck = null!;
    private Button sideBack = null!;
    private IdentityPanel? editor;
    private PreferencesPanel? settings;
    private MapPanel? map;
    private WorldMap? world;
    private Button mapButton = null!;
    private Button cheatButton = null!;
    private Button cultButton = null!;

    /// <summary>Gets or sets the world under the interface.</summary>
    [Export]
    public NodePath World { get; set; } = "../World";

    /// <summary>Gets the assets.</summary>
    [Inject]
    public required IShelf Shelf { get; init; }

    /// <summary>Gets the pictures in the cult's colours.</summary>
    [Inject]
    public required ILivery Livery { get; init; }

    /// <summary>Gets the choices of identity.</summary>
    [Inject]
    public required IIdentityCatalog Identities { get; init; }

    /// <summary>Gets the theme.</summary>
    [Inject]
    public required IThemeBuilder Themes { get; init; }

    /// <summary>Gets the game.</summary>
    [Inject]
    public required IGameSession Session { get; init; }

    /// <summary>Gets time.</summary>
    [Inject]
    public required IGameClock Clock { get; init; }

    /// <summary>Gets the simulation.</summary>
    [Inject]
    public required ISimulation Simulation { get; init; }

    /// <summary>Gets what the player is looking at.</summary>
    [Inject]
    public required IAttention Attention { get; init; }

    /// <summary>Gets the reputation levels.</summary>
    [Inject]
    public required IReputationCatalog Levels { get; init; }

    /// <summary>Gets progress.</summary>
    [Inject]
    public required IProgression Progression { get; init; }

    /// <summary>Gets what counts toward the reputation.</summary>
    [Inject]
    public required IReputation Reputation { get; init; }

    /// <summary>Gets the missions.</summary>
    [Inject]
    public required IMissionCatalog Missions { get; init; }

    /// <summary>Gets the mission board.</summary>
    [Inject]
    public required IMissionBoard Board { get; init; }

    /// <summary>Gets where the player is looking from.</summary>
    [Inject]
    public required IViewpoint Viewpoint { get; init; }

    /// <summary>Gets the followers.</summary>
    [Inject]
    public required IFlock Flock { get; init; }

    /// <summary>Gets the spells.</summary>
    [Inject]
    public required ISorcery Sorcery { get; init; }

    /// <summary>Gets the fights.</summary>
    [Inject]
    public required IBattlefield Battlefield { get; init; }

    /// <summary>Gets or sets the chances of missions.</summary>
    [Inject]
    public required IMissionOdds Odds { get; init; }

    /// <summary>Gets the news.</summary>
    [Inject]
    public required INewsFeed Feed { get; init; }

    /// <summary>Gets sights and sounds.</summary>
    [Inject]
    public required ISignals Signals { get; init; }

    /// <summary>Gets the saved game.</summary>
    [Inject]
    public required ISaveStore Saves { get; init; }

    /// <summary>Gets the player's preferences.</summary>
    [Inject]
    public required IPreferenceStore Preferences { get; init; }

    /// <summary>Gets what has come into view.</summary>
    [Inject]
    public required IUnlocks Unlocks { get; init; }

    /// <summary>Gets who is in view.</summary>
    [Inject]
    public required ICrowds Crowds { get; init; }

    /// <summary>Gets the way from a way of earning reputation to where it is worked on.</summary>
    [Inject]
    public required IGuide Guide { get; init; }

    /// <summary>Gets what to say to a player who has nothing going on.</summary>
    [Inject]
    public required ICounsel Counsel { get; init; }

    /// <summary>Gets the followers kept at the prophet's side.</summary>
    [Inject]
    public required IEntourage Entourage { get; init; }

    /// <summary>Gets the dark magic.</summary>
    [Inject]
    public required IDarkArts Arts { get; init; }

    /// <summary>Gets the cult's home.</summary>
    [Inject]
    public required IHeadquarters Headquarters { get; init; }

    /// <summary>Gets the prospects page.</summary>
    [Inject]
    public required IProspectsPage ProspectsPage { get; init; }

    /// <summary>Gets the things that happen unasked.</summary>
    [Inject]
    public required IHappenings Happenings { get; init; }

    /// <summary>Gets the sky.</summary>
    [Inject]
    public required IWeather Weather { get; init; }

    /// <summary>Gets what the day and the sky change.</summary>
    [Inject]
    public required IAlmanac Almanac { get; init; }

    /// <summary>Gets where funds and trouble are heading.</summary>
    [Inject]
    public required ILedger Ledger { get; init; }

    /// <summary>Gets the town map's projection.</summary>
    [Inject]
    public required IMapProjection MapProjection { get; init; }

    /// <summary>Gets where water ends.</summary>
    [Inject]
    public required IShoreline Shoreline { get; init; }

    /// <summary>Gets the main menu.</summary>
    [Inject(SceneKeys.MainMenu)]
    public required ISceneAsset MenuScene { get; init; }

    /// <summary>Gets the duties page.</summary>
    [Inject]
    public required IDutiesPage DutiesPage { get; init; }

    /// <summary>Gets what everybody is kept at.</summary>
    [Inject]
    public required IDuties Duties { get; init; }

    /// <summary>Gets what the police make of the cult.</summary>
    [Inject]
    public required IPoliceWork Police { get; init; }

    /// <summary>Gets the rules duties are held to.</summary>
    [Inject]
    public required IDutyRules Rules { get; init; }

    /// <summary>Gets the list of people to win over.</summary>
    [Inject]
    public required ICourtship Courtship { get; init; }

    /// <summary>Gets the kinds of duty.</summary>
    [Inject]
    public required IDutyCatalog DutyKinds { get; init; }

    /// <summary>Gets the sizes and rooms of the home.</summary>
    [Inject]
    public required ISanctumCatalog SanctumKinds { get; init; }

    /// <summary>Gets the missions page.</summary>
    [Inject]
    public required IMissionsPage MissionsPage { get; init; }

    /// <summary>Gets the planning page.</summary>
    [Inject]
    public required IPlanPage PlanPage { get; init; }

    /// <summary>Gets the person page.</summary>
    [Inject]
    public required IPersonPage PersonPage { get; init; }

    /// <summary>Gets the place page.</summary>
    [Inject]
    public required ISitePage SitePage { get; init; }

    /// <summary>Gets the flock page.</summary>
    [Inject]
    public required IFlockPage FlockPage { get; init; }

    /// <summary>Gets the sanctum page.</summary>
    [Inject]
    public required ISanctumPage SanctumPage { get; init; }

    /// <summary>Gets the town page.</summary>
    [Inject]
    public required ITownPage TownPage { get; init; }

    /// <summary>Gets the spells page.</summary>
    [Inject]
    public required ISpellsPage SpellsPage { get; init; }

    /// <summary>Gets the tally of the cult's deeds.</summary>
    [Inject]
    public required IChronicle Chronicle { get; init; }

    /// <summary>Gets the way from news to what it is about.</summary>
    [Inject]
    public required IGlance Glance { get; init; }

    /// <summary>Gets the supply page.</summary>
    [Inject]
    public required ISupplyPage SupplyPage { get; init; }

    /// <summary>Gets the places of the world map.</summary>
    [Inject]
    public required IAtlas Atlas { get; init; }

    /// <summary>Gets what can be done to the places of the world map.</summary>
    [Inject]
    public required IConquest Conquest { get; init; }

    /// <summary>Gets the page about the war for the city.</summary>
    [Inject]
    public required ICityPage CityPage { get; init; }

    /// <summary>Gets the cheat page.</summary>
    [Inject]
    public required ICheatPage CheatPage { get; init; }

    /// <summary>Gets the shortcuts of cheat mode.</summary>
    [Inject]
    public required ICheats Cheats { get; init; }

    /// <summary>Gets the roads between places.</summary>
    [Inject]
    public required ITravel Travel { get; init; }

    /// <summary>Gets the game scene, which is built again for the place the cult arrives in.</summary>
    [Inject(SceneKeys.Game)]
    public required ISceneAsset GameScene { get; init; }

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (ISidePage page in new ISidePage[] { MissionsPage, PlanPage, PersonPage, SitePage, FlockPage, SanctumPage, TownPage, SpellsPage, ProspectsPage, DutiesPage, SupplyPage, CityPage, CheatPage })
        {
            pages[page.Kind] = page;
        }

        Livery.Dress(Session.State.Identity);
        Themes.Tint(Session.State.Identity);
        root = new Control { Theme = Themes.Build(), MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        BuildTop();
        BuildReputation();
        BuildCorner();
        BuildSide();
        BuildTabs();
        BuildNotices();
        dialogs = new Dialogs(Simulation, Clock);
        root.AddChild(dialogs);

        // Time may have been left racing or stopped by the last game; every game starts in normal time.
        Clock.Speed = 1;
        depthSeen = Session.State.Cult.DarkLevel;
        seenTabs.UnionWith(tabbed.Where(tab => Unlocks.Has(tab.Feature)).Select(tab => tab.Page));
        Feed.Posted += Toast;
        Signals.Floated += Rise;
        Signals.Said += Remark;
        Progression.Advanced += Advanced;
        Progression.Won += Ending;
        Travel.Arrived += Arrived;
        Happenings.Arose += Happened;

        if (Session.State.Unwelcomed)
        {
            Welcome();
        }
        else if (Session.State.Finished)
        {
            Ending();
        }

        // A saved game may have been left with something still waiting.
        if (Happenings.Waiting is not null)
        {
            Happened();
        }

        Refresh();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Feed.Posted -= Toast;
        Signals.Floated -= Rise;
        Signals.Said -= Remark;
        Progression.Advanced -= Advanced;
        Progression.Won -= Ending;
        Travel.Arrived -= Arrived;
        Happenings.Arose -= Happened;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        now += delta;
        Hold(delta);
        sinceRefresh += delta;
        if (sinceRefresh >= 0.15)
        {
            sinceRefresh = 0;
            Refresh();
        }

        FitSide();
        Drift();
        Hover();
        Arrange();
        Doorway();
        Caption();
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key || dialogs.Open || editor is not null || settings is not null)
        {
            return;
        }

        // Letters are the ones printed on the keys, whatever the layout; everything else keeps its place on the keyboard.
        Key code = key.Keycode is >= Key.A and <= Key.Z ? key.Keycode : key.PhysicalKeycode;
        foreach ((PageKind page, _, Key shortcut, _, Feature feature) in tabbed)
        {
            if (code == shortcut && Unlocks.Has(feature))
            {
                Open(page);
                return;
            }
        }

        bool timed = Unlocks.Has(Feature.Speed);
        switch (code)
        {
            case Key.F9 when Cheats.Enabled:
                Open(PageKind.Cheats);
                break;
            case Key.N when Unlocks.Has(Feature.Map):
                ToggleMap();
                break;
            case Key.Escape when map is not null || world is not null:
                CloseMap();
                break;
            case Key.C when Session.State.Prophet.Away:
                Signals.Say($"You are in {(Session.State.Locale == Locale.City ? "Pine Valley" : "the city")}: the world map (O) shows where.");
                break;
            case Key.C:
                Attention.Watch(0);
                break;
            case Key.Home when !Unlocks.Has(Feature.Home):
                Signals.Say("Your home is in Pine Valley.");
                break;
            case Key.Home:
                CloseMap();
                Attention.WatchHome();
                break;
            case Key.Equal or Key.KpAdd when map is null && world is null:
                GetNode<WorldView>(World).Zoom(1);
                break;
            case Key.Minus or Key.KpSubtract when map is null && world is null:
                GetNode<WorldView>(World).Zoom(-1);
                break;
            case Key.Space when timed:
                // Time goes on as fast as it was going when it was stopped.
                Clock.Speed = Clock.Speed == 0 ? resumed : 0;
                break;
            case Key.Key1 when timed:
                Clock.Speed = 1;
                break;
            case Key.Key2 when timed:
                Clock.Speed = Clock.Fast;
                break;
            case Key.Key3 when timed:
                Clock.Speed = Clock.Fastest;
                break;
            case Key.Escape when Attention.Page != PageKind.None || Attention.Aiming is not null:
                Attention.Close();
                break;
            case Key.Escape when Viewpoint.Inside >= 0:
                Viewpoint.Leave();
                break;
            case Key.Backspace when map is null && world is null && Attention.Origin != PageKind.None:
                Attention.Return();
                break;
            case Key.Pageup when Viewpoint.Inside >= 0:
                Climb(1);
                break;
            case Key.Pagedown when Viewpoint.Inside >= 0:
                Climb(-1);
                break;
            case Key.V when Viewpoint.Inside >= 0:
                SwitchWalls();
                break;
            case Key.Escape:
                Pause();
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Opens a page of the side panel.
    /// </summary>
    /// <param name="page">The page.</param>
    public void Open(PageKind page)
    {
        Signals.Play(Cue.Click);
        if (page == PageKind.World)
        {
            ToggleWorld();
            seenTabs.Add(page);
            Refresh();
            return;
        }

        // A page opened under the map could not be reached, and one already open there is not shut.
        bool hidden = (map is not null || world is not null) && Attention.Page == page;
        CloseMap();
        seenTabs.Add(page);
        if (!hidden)
        {
            Attention.Toggle(page);
        }
        Refresh();
    }

    private void BuildTop()
    {
        // Smoothed, the tiles of the bar's picture bleed into one another along their edges when the window is scaled, so the
        // bar alone is drawn sharp, with what stands on it smoothed as everything else is.
        PanelContainer bar = new() { ThemeTypeVariation = "Bar", TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        root.AddChild(bar);
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        HBoxContainer row = bar.Row(10);
        row.TextureFilter = CanvasItem.TextureFilterEnum.Linear;
        // A fixed width, so that a long name cannot push the rest of the bar off the screen.
        cultButton = new Button { FocusMode = Control.FocusModeEnum.None, Icon = Livery.Symbol(Session.State.Identity.Symbol), ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, CustomMinimumSize = new Vector2(200, 30), TextureFilter = CanvasItem.TextureFilterEnum.Nearest };
        cultButton.AddThemeConstantOverride("icon_max_width", 24);
        cultButton.Pressed += () => Customize();
        row.AddChild(cultButton);
        (Icon Icon, string Tip)[] shownStats =
        [
            (Icon.Funds, "Funds"), (Icon.Followers, "Followers and the room your home has"), (Icon.Supplies, "Supplies"), (Icon.Pamphlets, "Pamphlets"),
            (Icon.Essence, "Dark essence"), (Icon.Heat, "Police attention"), (Icon.Support, "Town support"),
        ];
        foreach ((Icon icon, string tip) in shownStats)
        {
            HBoxContainer box = new() { TooltipText = tip, MouseFilter = Control.MouseFilterEnum.Stop };
            row.AddChild(box);
            TextureRect picture = UiExtensions.Picture(Shelf.Icon(icon), new Vector2(26, 26));
            picture.MouseFilter = Control.MouseFilterEnum.Ignore;
            box.AddChild(picture);
            stats[icon] = (box, box.Tag(string.Empty));
        }

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        sky = UiExtensions.Picture(Shelf.Icon(Icon.Sun), new Vector2(24, 24));
        sky.MouseFilter = Control.MouseFilterEnum.Stop;
        row.AddChild(sky);
        time = row.Tag(string.Empty, "Heading");
        time.MouseFilter = Control.MouseFilterEnum.Stop;
        speedRow = new HBoxContainer();
        row.AddChild(speedRow);
        foreach ((int speed, Icon icon, string tip) in new[] { (0, Icon.Pause, "Pause (Space)"), (1, Icon.Play, "Normal (1)"), (Clock.Fast, Icon.Fast, $"{Clock.Fast} times as fast (2)"), (Clock.Fastest, Icon.Fastest, $"{Clock.Fastest} times as fast (3)") })
        {
            int value = speed;
            speeds[speed] = IconButton(speedRow, icon, tip, () => Clock.Speed = value, 20);
        }

        mapButton = IconButton(row, Icon.Map, "Town map (N)", ToggleMap, 20);
        cheatButton = IconButton(row, Icon.Warning, "Cheats (F9)", () => Open(PageKind.Cheats), 20);
        IconButton(row, Icon.Help, "How to play", HowTo, 20);
        IconButton(row, Icon.Menu, "Menu (Esc)", Pause, 20);
    }

    private void BuildReputation()
    {
        PanelContainer panel = new() { Position = new Vector2(8, barHeight), CustomMinimumSize = new Vector2(270, 0) };
        root.AddChild(panel);
        reputationPanel = panel.Column(3);
    }

    private void BuildCorner()
    {
        corner = new VBoxContainer { CustomMinimumSize = new Vector2(270, 0), GrowVertical = Control.GrowDirection.Begin, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(corner);
        // Room between the two panels for the corners of their frames.
        corner.AddThemeConstantOverride("separation", 10);
        corner.AnchorTop = 1;
        corner.AnchorBottom = 1;
        corner.OffsetLeft = 8;
        corner.OffsetBottom = -8;
        corner.OffsetTop = -8;
        missionsPanel = new PanelContainer { Visible = false };
        corner.AddChild(missionsPanel);
        missionList = missionsPanel.Column(3);
        PanelContainer actions = new();
        corner.AddChild(actions);
        VBoxContainer column = actions.Column(4);
        // Above the buttons, which a panel growing upward leaves where they are.
        counsel = column.Text(string.Empty);
        counsel.AddThemeColorOverride("font_color", Palette.Gold);
        counsel.Visible = false;
        actionList = column.Column(4);
    }

    private void BuildSide()
    {
        side = new PanelContainer { ThemeTypeVariation = "Side", Visible = false };
        root.AddChild(side);
        side.AnchorLeft = 1;
        side.AnchorRight = 1;
        side.OffsetLeft = -348;
        side.OffsetRight = -8;
        side.OffsetTop = barHeight;
        side.OffsetBottom = barHeight;
        VBoxContainer column = side.Column(6);
        // Above the scrolling part, so that it is never scrolled out of reach.
        HBoxContainer header = column.Row(6);
        sideBack = header.Small("<", Attention.Return, tooltip: "Back (Backspace)");
        sideTitle = header.Line(string.Empty, "Heading");
        sideAside = header.Tag(string.Empty, "Faint");
        sideAsk = header.Help(string.Empty);
        header.Small("X", Attention.Close, tooltip: "Close (Esc)");
        column.Rule();
        sideScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(sideScroll);
        sideContent = sideScroll.Column(4);
    }

    private void BuildTabs()
    {
        PanelContainer panel = new() { GrowHorizontal = Control.GrowDirection.Begin, GrowVertical = Control.GrowDirection.Begin };
        root.AddChild(panel);
        panel.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        panel.OffsetRight = -8;
        panel.OffsetBottom = -8;
        panel.OffsetLeft = -8;
        panel.OffsetTop = -8;
        HBoxContainer row = panel.Row(4);
        foreach ((PageKind page, Icon icon, _, string tip, _) in tabbed)
        {
            PageKind target = page;
            tabs[page] = IconButton(row, icon, tip, () => Open(target), tabSize);
        }

        ready = Badge(tabs[PageKind.Prospects], Palette.Bone);
        wavering = Badge(tabs[PageKind.Flock], Palette.Bad);
        idle = Badge(tabs[PageKind.Duties], Palette.Bone);
        movable = Badge(tabs[PageKind.Sanctum], Palette.Good);
        stuck = Badge(tabs[PageKind.Supply], Palette.Gold);
    }

    private Label Badge(Button on, Color color)
    {
        Label badge = new() { ThemeTypeVariation = "Toast", MouseFilter = Control.MouseFilterEnum.Ignore, HorizontalAlignment = HorizontalAlignment.Right, Visible = false };
        badge.AddThemeColorOverride("font_color", color);
        on.AddChild(badge);
        badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        badge.OffsetRight = -3;
        badge.OffsetTop = -4;
        return badge;
    }

    private void BuildNotices()
    {
        // Lines too many or too long for the room spill upward, never over the panel buttons or off the screen.
        toastList = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End, GrowVertical = Control.GrowDirection.Begin };
        root.AddChild(toastList);
        toastList.AnchorLeft = 0.5f;
        toastList.AnchorRight = 0.5f;
        toastList.AnchorTop = 1;
        toastList.AnchorBottom = 1;
        toastList.OffsetLeft = -340;
        toastList.OffsetRight = 270;
        toastList.OffsetTop = -200;
        toastList.OffsetBottom = -80;

        battlePanel = new PanelContainer { Visible = false, GrowHorizontal = Control.GrowDirection.Both, CustomMinimumSize = new Vector2(380, 0) };
        root.AddChild(battlePanel);
        battlePanel.AnchorLeft = 0.5f;
        battlePanel.AnchorRight = 0.5f;
        battlePanel.OffsetTop = barHeight;
        battleContent = battlePanel.Column(4);

        aimText = new Label { ThemeTypeVariation = "Toast", HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(aimText);
        aimText.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        aimText.OffsetTop = 160;
        aimText.OffsetBottom = 190;

        // Shown while a building is looked into.
        leave = new Button { TooltipText = "Esc", FocusMode = Control.FocusModeEnum.None, Visible = false, GrowHorizontal = Control.GrowDirection.Both };
        leave.Pressed += () => Viewpoint.Leave();
        root.AddChild(leave);
        leave.AnchorLeft = 0.5f;
        leave.AnchorRight = 0.5f;

        // Under it, how the walls are shown and, where a building has more than one, which floor.
        indoorRow = new HBoxContainer { Visible = false, GrowHorizontal = Control.GrowDirection.Both };
        root.AddChild(indoorRow);
        indoorRow.AnchorLeft = 0.5f;
        indoorRow.AnchorRight = 0.5f;
        lower = new Button { Name = "Lower", Text = "Down", TooltipText = "PgDn", FocusMode = Control.FocusModeEnum.None };
        lower.Pressed += () => Climb(-1);
        indoorRow.AddChild(lower);
        storey = new Button { FocusMode = Control.FocusModeEnum.None, MouseFilter = Control.MouseFilterEnum.Ignore };
        indoorRow.AddChild(storey);
        higher = new Button { Name = "Higher", Text = "Up", TooltipText = "PgUp", FocusMode = Control.FocusModeEnum.None };
        higher.Pressed += () => Climb(1);
        indoorRow.AddChild(higher);
        walls = new Button { Name = "Walls", TooltipText = "V", FocusMode = Control.FocusModeEnum.None };
        walls.Pressed += SwitchWalls;
        indoorRow.AddChild(walls);

        hover = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore, ThemeTypeVariation = "TooltipPanel" };
        root.AddChild(hover);
        hoverText = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        hover.AddChild(hoverText);
    }

    private void Climb(int floors)
    {
        if (Viewpoint.Climb(floors))
        {
            Signals.Play(Cue.Click);
        }
    }

    private async void SwitchWalls()
    {
        Signals.Play(Cue.Click);
        Preferences.Change(Preferences.Current with { FullWalls = !Preferences.Current.FullWalls });
        await Preferences.Save();
    }

    private void ToggleMap()
    {
        Signals.Play(Cue.Click);
        if (map is not null)
        {
            CloseMap();
            return;
        }

        CloseMap();
        map = new MapPanel(Session, MapProjection, Shoreline, Identities, Crowds, Headquarters, Unlocks, Missions, person => GetNode<WorldView>(World).Describe(person), () => GetNode<WorldView>(World).Corners(), () => Attention.Person, LookAt, spot =>
        {
            if (GetNode<WorldView>(World).Walk(spot))
            {
                Signals.Play(Cue.Click);
                Signals.Say("On the way.");
            }
        }, CloseMap);
        root.AddChild(map);
        // Whatever must be answered still comes up over the map.
        root.MoveChild(map, dialogs.GetIndex());
    }

    private void ToggleWorld()
    {
        if (world is not null)
        {
            CloseMap();
            return;
        }

        CloseMap();
        Attention.Close();
        world = new WorldMap(Session, Atlas, Travel, Conquest, Shelf, CloseMap);
        root.AddChild(world);
        root.MoveChild(world, dialogs.GetIndex());
    }

    // What was clicked on the map is opened as well as looked at, and somebody is followed.
    private void LookAt(Vector2 spot, Person? person, Site? site)
    {
        if (person is not null && Attention.Aiming is null)
        {
            Attention.PickPerson(person.Id);
            Attention.Watch(person.Id);
        }
        else
        {
            if (site is not null && Attention.Aiming is null)
            {
                Attention.PickSite(site.Id);
            }

            Attention.Watch(spot);
        }

        CloseMap();
    }

    private void CloseMap()
    {
        map?.QueueFree();
        map = null;
        world?.QueueFree();
        world = null;
    }

    private Button IconButton(Container row, Icon icon, string tip, Action pressed, int size)
    {
        Button button = new() { Icon = Shelf.Icon(icon), TooltipText = tip, FocusMode = Control.FocusModeEnum.None, ExpandIcon = true, CustomMinimumSize = new Vector2(size + 12, size + 6), IconAlignment = HorizontalAlignment.Center, ThemeTypeVariation = size >= tabSize ? "Tab" : "Glyph" };
        button.Pressed += pressed;
        row.AddChild(button);
        return button;
    }

    private void Refresh()
    {
        GameState state = Session.State;
        CultState cult = state.Cult;
        Stat(Icon.Funds, cult.Funds.Figure, true);
        Stat(Icon.Followers, $"{Flock.Count}/{Flock.Capacity}", Unlocks.Has(Feature.Faithful));
        Stat(Icon.Supplies, $"{cult.Supplies}", Unlocks.Has(Feature.Supplies));
        Stat(Icon.Pamphlets, $"{cult.Pamphlets}", Unlocks.Has(Feature.Pamphlets));
        Stat(Icon.Essence, $"{cult.Essence}", Unlocks.Has(Feature.DarkArts));
        Stat(Icon.Heat, $"{(int)cult.Heat}", Unlocks.Has(Feature.Heat));
        stats[Icon.Heat].Value.AddThemeColorOverride("font_color", cult.Heat >= Police.Raiding ? Palette.Bad : cult.Heat >= Police.Watchful ? Palette.Gold : Palette.Bone);
        Stat(Icon.Support, $"{(int)state.Support}%", Unlocks.Has(Feature.Support));
        Explain(Icon.Funds, Ledger.Funds);
        Explain(Icon.Supplies, Ledger.Supplies);
        Explain(Icon.Essence, Ledger.Essence);
        Explain(Icon.Heat, Ledger.Heat);
        Explain(Icon.Followers, Ledger.Loyalty);
        Explain(Icon.Pamphlets, $"Pamphlets. Printing stops once there are {Rules.PamphletLimit}.");
        Explain(Icon.Support, "Town support. It decides Election Day, where less than half counts against you.");
        cultButton.Text = state.Identity.Name;
        cultButton.TooltipText = $"{state.Identity.Name}. Click to change its name and looks.";
        ((AtlasTexture)cultButton.Icon).Region = new Rect2((int)state.Identity.Symbol * 32, 0, 32, 32);
        speedRow.Visible = Unlocks.Has(Feature.Speed);
        mapButton.Visible = Unlocks.Has(Feature.Map);
        cheatButton.Visible = Cheats.Enabled;
        if (!Cheats.Enabled && Attention.Page == PageKind.Cheats)
        {
            Attention.Close();
        }
        time.Text = $"{state.Weekday.ToString()[..3]}, Day {state.Day}  {state.Clock / 60:00}:{state.Clock % 60:00}";
        Icon overhead = Weather.Now switch
        {
            Sky.Rain => Icon.Rain,
            Sky.Fog => Icon.Fog,
            _ => state.IsNight ? Icon.Moon : Icon.Sun,
        };
        ((AtlasTexture)sky.Texture).Region = new Rect2((int)overhead * 32, 0, 32, 32);
        string today = Almanac.Words;
        if (time.TooltipText != today)
        {
            time.TooltipText = today;
            sky.TooltipText = today;
        }
        // Noted however time was last set going, since it may be stopped by key or button.
        resumed = Clock.Speed > 0 ? Clock.Speed : resumed;
        foreach ((int speed, Button button) in speeds)
        {
            button.Modulate = Clock.Speed == speed ? Colors.White : new Color(1, 1, 1, 0.65f);
            button.ThemeTypeVariation = Clock.Speed == speed ? "GlyphChosen" : "Glyph";
        }

        foreach ((PageKind page, _, _, _, Feature feature) in tabbed)
        {
            Button button = tabs[page];
            button.Visible = Unlocks.Has(feature);
            if (Attention.Page == page)
            {
                seenTabs.Add(page);
            }

            // A tab that has just appeared pulses gold until it is opened.
            bool fresh = button.Visible && !seenTabs.Contains(page);
            float pulse = fresh ? 1.2f + (0.6f * Math.Abs(MathF.Sin((float)now * 3f))) : 1.25f;
            button.Modulate = fresh ? new Color(pulse, pulse * 0.85f, 0.4f) : Colors.White;
            button.ThemeTypeVariation = (page == PageKind.World ? world is not null : Attention.Page == page) ? "TabChosen" : "Tab";
        }

        RiteBadge();
        WaveringBadge();
        IdleBadge();
        HomeBadge();
        StuckBadge();
        ReputationBox();
        ActionBox();
        Advise();
        MissionBox();
        SideBox();
        BattleBox();
        aimText.Visible = Attention.Aiming is not null;
        aimText.Text = $"{(Viewpoint.Inside >= 0 ? "Step outside" : "Click a target")} to cast {Attention.Aiming}";
        // While a click in town is choosing a target, news lets it through.
        bool choosing = Attention.Aiming is not null || Attention.Page == PageKind.Plan;
        double lasting = Preferences.Current.LongNews ? 20 : 9;
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            if (toasts[i].Line is Button news)
            {
                news.MouseFilter = choosing ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop;
            }

            double age = now - toasts[i].Born;
            if (age > lasting)
            {
                toasts[i].Line.QueueFree();
                toasts.RemoveAt(i);
            }
            else
            {
                toasts[i].Line.Modulate = new Color(1, 1, 1, (float)Math.Clamp(lasting - age, 0, 1));
            }
        }

        if (cult.DarkLevel > depthSeen)
        {
            depthSeen = cult.DarkLevel;
            DarkDepth depth = Arts.Depths[depthSeen - 1];
            string outfit = depth.Level == Identities.VestmentDepth ? $"\n\nNew outfit: {ProphetOutfit.Vestments}" : string.Empty;
            dialogs.Ask($"Depth {depth.Level}: {depth.Name}", $"{depth.Boon}{outfit}");
        }

        if (!patronAsked && cult.Relics.Contains(Relic.BlackCodex) && cult.Patron == Patron.None)
        {
            patronAsked = true;
            ChoosePatron();
        }
    }

    private void Stat(Icon icon, string value, bool visible)
    {
        stats[icon].Box.Visible = visible;
        stats[icon].Value.Text = value;
    }

    // A count on the prospects button, so that nobody ready for a rite is kept waiting unnoticed.
    private void RiteBadge()
    {
        int waiting = Unlocks.Has(Feature.Faithful) ? Duties.Ready.Count : 0;
        Flag(PageKind.Prospects, ready, waiting > 0 ? $"{waiting}" : string.Empty, $"{waiting} ready for a rite");
    }

    // The same on the faithful button, for those close to walking out.
    private void WaveringBadge()
    {
        int count = Unlocks.Has(Feature.Followers) ? Flock.Wavering : 0;
        Flag(PageKind.Flock, wavering, count > 0 ? $"{count}" : string.Empty, $"{count} wavering");
    }

    // On the duties button, those who could be given something to do.
    private void IdleBadge()
    {
        int count = Unlocks.Has(Feature.Duties) ? Session.State.Followers.Count(person => person.Doing is null && !person.Rounds && Flock.Free(person)) : 0;
        Flag(PageKind.Duties, idle, count > 0 ? $"{count}" : string.Empty, $"{count} idle");
    }

    // On the supply button, those whose duty is held up for want of something.
    private void StuckBadge()
    {
        int count = Unlocks.Has(Feature.Duties) ? Session.State.People.Count(person => person.Doing is not null && Duties.Waiting(person) is not null) : 0;
        Flag(PageKind.Supply, stuck, count > 0 ? $"{count}" : string.Empty, $"{count} held up");
    }

    // On the home button, a move that can be made now.
    private void HomeBadge()
    {
        bool can = Unlocks.Has(Feature.Home) && Headquarters.ExpandRefusal() is null;
        Flag(PageKind.Sanctum, movable, can ? "!" : string.Empty, can ? $"You can move into the {SanctumKinds.Get(Session.State.Cult.SanctumLevel + 1).Name}" : string.Empty);
    }

    // The tooltip is set only when it changes, so that one being read is left alone.
    private void Flag(PageKind page, Label badge, string mark, string note)
    {
        badge.Visible = mark.Length > 0;
        badge.Text = mark;
        string name = tabbed.First(tab => tab.Page == page).Tip;
        string tip = mark.Length > 0 ? $"{name}\n{note}" : name;
        if (tabs[page].TooltipText != tip)
        {
            tabs[page].TooltipText = tip;
        }
    }


    // Set only when it changes, so that a tooltip being read is left alone.
    private void Explain(Icon icon, string words)
    {
        if (stats[icon].Box.TooltipText != words)
        {
            stats[icon].Box.TooltipText = words;
        }
    }

    private void ReputationBox()
    {
        GameState state = Session.State;
        ReputationStep step = Progression.Current;
        string signature = $"{step.Level}|{state.Points}|{state.Finished}|{sourcesHidden}|{string.Join(',', step.Sources.Select(source => Reputation.Exhausted(source.Deed)))}";
        if (signature == reputationSignature)
        {
            return;
        }

        reputationSignature = signature;
        reputationPanel.Clear();
        if (state.Finished)
        {
            reputationPanel.Heading("The City Is Ours");
            reputationPanel.Action("Look back on it", Ending, tooltip: "The record of how it was done.");
            return;
        }

        HBoxContainer header = reputationPanel.Row();
        header.Heading($"{step.Level}. {step.Title}");
        header.Small(sourcesHidden ? "+" : "-", () => sourcesHidden = !sourcesHidden, tooltip: "Show or hide what earns reputation").CustomMinimumSize = new Vector2(22, 0);
        header.Help(state.Identity.Speak(step.Advice));
        reputationPanel.Rule();
        reputationPanel.Text($"Reputation {state.Points}/{step.Needed}");
        reputationPanel.AddChild(new ProgressBar { MaxValue = step.Needed, Value = state.Points, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        if (sourcesHidden)
        {
            return;
        }

        foreach (ReputationSource source in step.Sources)
        {
            bool exhausted = Reputation.Exhausted(source.Deed);
            HBoxContainer row = reputationPanel.Row();
            row.AddChild(UiExtensions.Picture(exhausted ? Shelf.Icon(Icon.Check) : Livery.Symbol(state.Identity.Symbol), new Vector2(18, 18)));
            string words = $"+{source.Points}  {source.Text}";
            if (!exhausted && source.Lead is Lead lead)
            {
                Button goal = row.Action($"{words}  \u00bb", () => Follow(lead), tooltip: lead.Hint);
                goal.ThemeTypeVariation = "Goal";
                goal.Alignment = HorizontalAlignment.Left;
                goal.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                goal.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                goal.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            }
            else
            {
                Label label = row.Text(words);
                label.AddThemeColorOverride("font_color", exhausted ? Palette.Good : Palette.Bone);
            }
        }
    }

    private void Follow(Lead lead)
    {
        if (dialogs.Open || editor is not null || settings is not null)
        {
            return;
        }

        CloseMap();
        Guide.Follow(lead);
        seenTabs.Add(Attention.Page);
        Refresh();
    }

    private void MissionBox()
    {
        GameState state = Session.State;
        missionsPanel.Visible = state.Missions.Count > 0;
        List<Mission> ordered = state.Missions;
        // No more than fit between the reputation above and the buttons below.
        int fit = Math.Clamp((int)((root.Size.Y - ((Control)reputationPanel.GetParent()).GetRect().End.Y - ((Control)actionList.GetParent().GetParent()).Size.Y - missionFrame) / missionHeight), 1, 4);
        // A large room reaches into the corner, so only as many are listed as stay clear of it.
        if (GetNode<WorldView>(World).Room() is Vector2[] room)
        {
            while (fit > 0 && Covers(room, Math.Min(fit, ordered.Count), ordered.Count > fit))
            {
                fit--;
            }
        }

        string signature = $"{fit}|{string.Join('|', ordered.Select(mission => $"{mission.Id}{mission.Phase}{mission.Members.Count}"))}";
        if (signature != missionSignature)
        {
            missionSignature = signature;
            missionList.Clear();
            progress.Clear();
            if (fit > 0)
            {
                missionList.Heading($"Under way: {state.Missions.Count}");
            }
            else
            {
                missionList.Action($"Under way: {state.Missions.Count} \u00bb", ShowMissions, tooltip: "See and call back any of them.");
            }

            foreach (Mission mission in ordered.TakeLast(fit))
            {
                Mission current = mission;
                VBoxContainer card = missionList.Card();
                HBoxContainer row = card.Row();
                string where = Headquarters.NameOf(Session.Town.Sites[mission.Site]);
                Button name = row.Action($"{Missions.Get(mission.Kind).Name} ({mission.Members.Count})", () =>
                {
                    if (current.Members.Count > 0)
                    {
                        Attention.Watch(current.Members[0]);
                    }
                }, tooltip: $"{where}. Click to watch.");
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                name.ClipText = true;
                row.Action("x", () => CallOff(current), current.Phase == MissionPhase.Fighting ? "Fighting" : null, Missions.Get(current.Kind).Price(Board.Cost(current.Kind)).Length > 0 ? "Call them back. What was paid is not returned." : "Call them back");
                Label status = card.Text(string.Empty, "Faint");
                ProgressBar bar = new() { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) };
                card.AddChild(bar);
                progress[mission.Id] = (status, bar);
            }

            if (fit > 0 && ordered.Count > fit)
            {
                missionList.Action($"And {ordered.Count - fit} more \u00bb", ShowMissions, tooltip: "See and call back any of them.");
            }
        }

        foreach (Mission mission in state.Missions)
        {
            if (progress.TryGetValue(mission.Id, out (Label Status, ProgressBar Bar) shown))
            {
                MissionDefinition definition = Missions.Get(mission.Kind);
                int duration = definition.Duration;
                string where = Headquarters.NameOf(Session.Town.Sites[mission.Site]);
                string doing = Board.Stage(mission);
                // The roll comes at the end, so a chance that has since turned can still be walked away from.
                string chance = definition.Fight || definition.Certain ? string.Empty : $", {Odds.Estimate(definition, mission.Site, mission.Members).Percent}% chance";
                shown.Status.Text = $"{where}: {doing}{chance}";
                shown.Bar.Value = mission.Phase == MissionPhase.Working ? mission.Elapsed / duration * 100 : 0;
            }
        }
    }

    private void ShowMissions()
    {
        if (Attention.Page != PageKind.Missions)
        {
            Open(PageKind.Missions);
        }
    }

    // Judged by the room the list would take, not what it takes now, or it would grow and shrink by turns.
    private bool Covers(Vector2[] room, int listed, bool more)
    {
        Control actions = (Control)actionList.GetParent().GetParent();
        float bottom = actions.GetGlobalRect().Position.Y - 4;
        float top = bottom - missionRest - (listed * missionHeight) - (more ? moreHeight : 0);
        float left = corner.OffsetLeft;
        float right = left + corner.Size.X;
        Vector2[] box = [new(left, top), new(right, top), new(right, bottom), new(left, bottom)];
        return Geometry2D.IntersectPolygons(room, box).Count > 0;
    }

    // Written in place, so that a line coming or going never rebuilds a button under the pointer.
    private void Advise()
    {
        (string words, string about) = Counsel.Now ?? (string.Empty, string.Empty);
        counsel.Text = words;
        counsel.Visible = words.Length > 0;
        counsel.Explain(about);
    }

    private void ActionBox()
    {
        Person prophet = Session.State.Prophet;
        List<DutyKind> errands = [.. new[] { DutyKind.Beg, DutyKind.Dig }.Where(kind => DutyKinds.Get(kind).ReputationLevel <= Session.State.Cult.ReputationLevel)];
        string? words = Duties.Words(prophet);
        string? waiting = Duties.Waiting(prophet) ?? Duties.Resting(prophet);
        double minutes = Session.State.Minutes;
        bool jailed = prophet.JailedUntil > minutes;
        string? confined = jailed || prophet.HurtUntil > minutes ? prophet.Status(minutes) : null;
        int escort = Entourage.Count;
        string? callRefusal = escort == 0 && Session.State.Followers.Any() ? Entourage.Refusal() : null;
        string signature = $"{prophet.Away}|{Session.State.Cult.ReputationLevel}|{prophet.Doing}|{words}|{waiting}|{confined}|{escort}|{Session.State.Followers.Any()}|{callRefusal}";
        if (signature == actionSignature)
        {
            return;
        }

        actionSignature = signature;
        actionList.Clear();
        if (prophet.Away)
        {
            actionList.Text($"You are in {(Session.State.Locale == Locale.City ? "Pine Valley" : "the city")}.", "Faint").Explain("You are looking at a place you are not in. Orders to the faithful here can still be given; the world map (O) sends you there.");
            return;
        }

        // Said here, or a prophet who is held would only be found out by an order that does nothing.
        if (confined is not null)
        {
            Label held = actionList.Text($"You are {char.ToLowerInvariant(confined[0])}{confined[1..]}.", "Faint");
            held.AddThemeColorOverride("font_color", Palette.Bad);
            if (jailed && Session.State.Cult.ReputationLevel >= Missions.Get(MissionKind.Bail).ReputationLevel)
            {
                held.Explain("Post Bail (M) can get you out sooner.");
            }
        }

        if (words is not null)
        {
            Label doing = actionList.Text($"You: {words}", "Faint");
            doing.AddThemeColorOverride("font_color", Palette.Gold);
            if (waiting is not null && confined is null)
            {
                actionList.Text(waiting, "Faint");
            }

            // The two duties with buttons of their own are stopped from those.
            if (prophet.Doing is DutyKind held && !errands.Contains(held))
            {
                actionList.Action("Stop", () => Duties.Stop(prophet), tooltip: prophet.Stopping);
            }
        }

        foreach (DutyKind kind in errands)
        {
            DutyKind errand = kind;
            DutyDefinition duty = DutyKinds.Get(kind);
            bool held = prophet.Doing == kind;
            string name = kind == DutyKind.Beg ? "Beg" : duty.Name;
            Button button = actionList.Action(held ? $"Stop {duty.Doing.ToLowerInvariant()}" : name, () =>
            {
                if (prophet.Doing == errand)
                {
                    Duties.Stop(prophet);
                }
                else
                {
                    Duties.Assign(prophet, errand);
                }
            }, held ? null : Duties.Refusal(prophet, kind), held ? prophet.Stopping : $"{duty.Description} You keep at it until you stop.");
            button.ClipText = true;
        }

        if (Session.State.Followers.Any())
        {
            Button call = escort > 0
                ? actionList.Action($"Send followers home ({escort})", Entourage.Dismiss, tooltip: "Release them to their own affairs.")
                : actionList.Action("Call followers", Entourage.Call, callRefusal, "Every follower who is free comes to your side and goes where you go, in a group behind you and into every building you enter. They go home to bed at night.");
            call.ClipText = true;
        }
    }

    // The panel is as tall as its page, up to the room there is above the tabs, and scrolls beyond that.
    private void FitSide()
    {
        if (!side.Visible)
        {
            return;
        }

        float room = root.Size.Y - barHeight - 80;
        float chrome = side.GetCombinedMinimumSize().Y - sideScroll.GetCombinedMinimumSize().Y;
        sideScroll.CustomMinimumSize = new Vector2(0, Math.Max(0, Math.Min(sideContent.GetCombinedMinimumSize().Y, room - chrome)));
    }

    private void SideBox()
    {
        if (Attention.Page == PageKind.World)
        {
            Attention.Close();
            ToggleWorld();
        }

        if (!pages.TryGetValue(Attention.Page, out ISidePage? page))
        {
            Bookmark();
            side.Visible = false;
            shown = PageKind.None;
            return;
        }

        side.Visible = true;
        Head(page);
        string signature = $"{page.Kind}:{page.Signature()}";
        if (signature == sideSignature && shown == page.Kind)
        {
            page.Update();
            return;
        }

        // A button held down is left standing, or the click would be lost with it.
        if (shown == page.Kind && Input.IsMouseButtonPressed(MouseButton.Left))
        {
            return;
        }

        // A list is gone back to where it was left; a person, place or plan starts at its head.
        int scroll = sideScroll.ScrollVertical;
        bool turned = shown != page.Kind;
        if (turned)
        {
            Bookmark();
            scroll = page.Kind is PageKind.Person or PageKind.Site or PageKind.Plan ? 0 : scrolls.GetValueOrDefault(page.Kind);
        }

        shown = page.Kind;
        sideSignature = signature;
        sideContent.Clear();
        page.Build(sideContent);
        sideScroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, scroll);
        if (turned && scroll > 0)
        {
            Restore(page.Kind, scroll);
        }

        Reveal();
    }

    private void Bookmark()
    {
        if (shown != PageKind.None)
        {
            scrolls[shown] = sideScroll.ScrollVertical;
        }
    }

    // Kept up to date apart from the page, whose counts change without anything on it moving.
    private void Head(ISidePage page)
    {
        sideBack.Visible = Attention.Origin != PageKind.None;
        sideTitle.Text = page.Title;
        sideAside.Text = page.Aside;
        sideAsk.Visible = page.About.Length > 0;
        sideAsk.Explain(page.About);
    }

    // A page turned to has to be laid out first, or the scroll is cut to the length of the one before it.
    private async void Restore(PageKind page, int scroll)
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (shown == page)
        {
            sideScroll.ScrollVertical = scroll;
        }
    }

    private async void Reveal()
    {
        if (!sideContent.FindChildren("*", nameof(Control), true, false).OfType<Control>().Any(part => part.IsInGroup(ISidePage.Reveal)))
        {
            return;
        }

        // Once the new page has been laid out and the scroll put back.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (sideContent.FindChildren("*", nameof(Control), true, false).OfType<Control>().FirstOrDefault(part => part.IsInGroup(ISidePage.Reveal)) is Control wanted)
        {
            sideScroll.EnsureControlVisible(wanted);
        }
    }

    private void BattleBox()
    {
        Skirmish? skirmish = Battlefield.Current;
        battlePanel.Visible = skirmish is not null;
        if (skirmish is null)
        {
            battleSignature = string.Empty;
            return;
        }

        List<SpellDefinition> spells = [.. Sorcery.All.Where(spell => spell.Level <= Session.State.Cult.DarkLevel && spell.Kind is not (SpellKind.Whisper or SpellKind.Veil or SpellKind.Kindle or SpellKind.Bounty))];
        int faithful = skirmish.Fighters.Count(fighter => !fighter.Police && !fighter.Down);
        int police = skirmish.Fighters.Count(fighter => fighter.Police && !fighter.Down);
        bool inside = Viewpoint.Inside >= 0;
        string signature = $"{inside}|{faithful}|{police}|{Session.State.Cult.Essence}|{string.Join(',', spells.Select(spell => Sorcery.Refusal(spell.Kind) ?? "ok"))}";
        if (signature == battleSignature)
        {
            Countdown();
            return;
        }

        battleSignature = signature;
        battleSpells.Clear();
        battleContent.Clear();
        string foes = skirmish.Cause switch
        {
            SkirmishCause.Police => police == 1 ? "officer" : "officers",
            SkirmishCause.Purge => police == 1 ? "knight" : "knights",
            _ => police == 1 ? "rival" : "rivals",
        };
        Label standing = battleContent.Heading($"{faithful} faithful against {police} {foes}");
        standing.HorizontalAlignment = HorizontalAlignment.Center;
        standing.Explain(skirmish.Cause == SkirmishCause.Police
            ? "Lose, and the prophet is arrested and each of the faithful is arrested or laid up. Win, and only those who fell are laid up."
            : "Lose, and the prophet is taken and each of the faithful is taken or laid up. Win, and only those who fell are laid up.");
        battleContent.Rule();
        if (spells.Count > 0)
        {
            battleContent.Text($"{Session.State.Cult.Essence}{Icon.Essence.Glyph}", "Faint").HorizontalAlignment = HorizontalAlignment.Center;
        }

        // Narrower at the side of a room.
        battlePanel.CustomMinimumSize = new Vector2(inside ? 320 : 380, 0);
        GridContainer row = new() { Columns = inside ? 2 : 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        battleContent.AddChild(row);
        foreach (SpellDefinition spell in spells)
        {
            SpellKind kind = spell.Kind;
            Button button = row.Action($"{spell.Name} ({spell.Cost})", () => Sorcery.Cast(kind), Sorcery.Refusal(kind), spell.Effect);
            button.Icon = Shelf.Icon(kind);
            button.ExpandIcon = true;
            button.CustomMinimumSize = new Vector2(inside ? 150 : 168, 34);
            battleSpells.Add((spell, button));
        }

        if (skirmish.Mission == 0)
        {
            (string heading, string stake) = skirmish.Cause switch
            {
                SkirmishCause.Turf => ("Turf war", "Win, and the guard the rival keeps on this district is broken. Lose, and the faithful are driven off."),
                SkirmishCause.Assault => ("Storming their town", "Win, and the rival cult is destroyed and the districts it held fall open. Lose, and the faithful are driven off."),
                SkirmishCause.Purge => ("The cathedral", "Win, and the order is broken and its districts fall open. Lose, and the faithful are driven off."),
                SkirmishCause.Defence => ("Defending the valley", "Win, and the raiders go home. Lose, and they take a fifth of your funds and shake the faithful."),
                _ => ($"Raid: {Icon.Funds.Glyph} at stake", $"Lose, and they also seize {(int)(Police.Seized * 100)}% of your {Icon.Funds.Glyph}."),
            };
            Label raid = battleContent.Text(heading, "Faint");
            raid.HorizontalAlignment = HorizontalAlignment.Center;
            raid.Explain(stake);
        }

        battleTime = battleContent.Text(string.Empty, "Faint");
        battleTime.HorizontalAlignment = HorizontalAlignment.Center;
        battleTime.Explain(skirmish.Cause == SkirmishCause.Police ? "Break them before the law arrives in numbers." : "Break them before the time runs out.");
        battleContent.Action("Watch the fight", () => Attention.Watch(Session.Town.Sites[skirmish.Site].Entrance.Center + new Vector2(0, 3))).SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        Countdown();
    }

    // Counts down in place, as rebuilding the buttons every second would swallow clicks.
    private void Countdown()
    {
        battleTime.Text = $"{Math.Ceiling(Battlefield.Remaining)} s left";
        if (Battlefield.Remaining <= 30)
        {
            battleTime.AddThemeColorOverride("font_color", Palette.Bad);
        }
        else
        {
            battleTime.RemoveThemeColorOverride("font_color");
        }

        foreach ((SpellDefinition spell, Button button) in battleSpells)
        {
            // A fight runs at normal speed, so game minutes still to wait are real seconds at that rate.
            double wait = (Session.State.Cult.SpellReady.GetValueOrDefault(spell.Kind.ToString()) - Session.State.Minutes) / Clock.Rate;
            // One that takes longer to gather than the fight can last is simply used up.
            button.Text = wait > Battlefield.Remaining ? $"{spell.Name} (spent)" : wait > 0 ? $"{spell.Name} ({Math.Ceiling(wait)} s)" : $"{spell.Name} ({spell.Cost})";
        }
    }

    // Inside a building the room takes the middle and the foot of the window, so a fight and the news stand at the
    // upper right, beside any page open there.
    private void Arrange()
    {
        bool inside = Viewpoint.Inside >= 0;
        float edge = side.Visible ? side.OffsetLeft - 8 : -8;
        float across = inside ? 1 : 0.5f;
        battlePanel.AnchorLeft = across;
        battlePanel.AnchorRight = across;
        battlePanel.GrowHorizontal = inside ? Control.GrowDirection.Begin : Control.GrowDirection.Both;
        battlePanel.OffsetLeft = inside ? edge : 0;
        battlePanel.OffsetRight = inside ? edge : 0;

        float down = inside ? 0 : 1;
        toastList.AnchorLeft = across;
        toastList.AnchorRight = across;
        toastList.AnchorTop = down;
        toastList.AnchorBottom = down;
        toastList.GrowVertical = inside ? Control.GrowDirection.End : Control.GrowDirection.Begin;
        toastList.Alignment = inside ? BoxContainer.AlignmentMode.Begin : BoxContainer.AlignmentMode.End;
        float under = barHeight + (battlePanel.Visible ? battlePanel.Size.Y + 6 : 0);
        toastList.OffsetLeft = inside ? edge - insideWidth : -340;
        toastList.OffsetRight = inside ? edge : 270;
        toastList.OffsetTop = inside ? under : -200;
        toastList.OffsetBottom = inside ? under : -80;

        if (inside != indoors)
        {
            indoors = inside;
            foreach ((Control line, _, _) in toasts)
            {
                Fit(line);
            }
        }
    }

    private void Doorway()
    {
        leave.Visible = Viewpoint.Inside >= 0;
        indoorRow.Visible = leave.Visible;
        if (!leave.Visible)
        {
            return;
        }

        string words = $"Leave {Headquarters.NameOf(Session.Town.Sites[Viewpoint.Inside])}";
        if (leave.Text != words)
        {
            leave.Text = words;
        }

        // The room moves aside for a page, and the ways out go with it.
        float aside = side.Visible ? side.OffsetLeft / 2 : 0;
        leave.OffsetLeft = aside;
        leave.OffsetRight = aside;
        indoorRow.OffsetLeft = aside;
        indoorRow.OffsetRight = aside;
        leave.OffsetTop = barHeight;
        leave.OffsetBottom = leave.OffsetTop + leave.GetCombinedMinimumSize().Y;
        string height = Preferences.Current.FullWalls ? "Walls: full" : "Walls: half";
        if (walls.Text != height)
        {
            walls.Text = height;
        }

        lower.Visible = storey.Visible = higher.Visible = Viewpoint.Floors > 1;
        string level = $"Floor {Viewpoint.Floor + 1} of {Viewpoint.Floors}";
        if (storey.Text != level)
        {
            storey.Text = level;
        }

        lower.Disabled = Viewpoint.Floor == 0;
        higher.Disabled = Viewpoint.Floor == Viewpoint.Floors - 1;
        indoorRow.OffsetTop = leave.OffsetBottom + 4;
        indoorRow.OffsetBottom = indoorRow.OffsetTop + indoorRow.GetCombinedMinimumSize().Y;
    }

    // The list moves up under the pointer, where the second press of a double click would call off another.
    private void CallOff(Mission mission)
    {
        if (Time.GetTicksMsec() - recalledAt >= settling)
        {
            recalledAt = Time.GetTicksMsec();
            Board.Recall(mission);
        }
    }

    // Below whatever else stands at the top, so that it is not written across a fight or the ways out.
    private void Caption()
    {
        Control? above = indoorRow.Visible ? indoorRow : leave.Visible ? leave : battlePanel.Visible ? battlePanel : null;
        aimText.OffsetTop = Math.Max(160, above is null ? 0 : above.GetRect().End.Y + 6);
        aimText.OffsetBottom = aimText.OffsetTop + 30;
    }

    private void Hover()
    {
        WorldView world = GetNode<WorldView>(World);
        Vector2 pointer = root.GetGlobalMousePosition();
        // Over a panel the world beneath is not being pointed at.
        bool covered = dialogs.Open || Over(pointer) || GetViewport().GuiGetHoveredControl() is { MouseFilter: not Control.MouseFilterEnum.Ignore };
        string text = world.Point(covered ? null : GetViewport().GetMousePosition());
        hover.Visible = text.Length > 0;
        hoverText.Text = text;
        hover.ResetSize();
        // Turned to the other side of the pointer rather than run off the screen or under the side panel.
        Vector2 at = pointer + new Vector2(14, 14);
        float edge = side.Visible ? side.GetGlobalRect().Position.X : root.Size.X;
        hover.Position = new Vector2(at.X + hover.Size.X > edge ? pointer.X - hover.Size.X - 8 : at.X, at.Y + hover.Size.Y > root.Size.Y ? pointer.Y - hover.Size.Y - 8 : at.Y);
    }

    // The hovered control alone is not enough: it is not found again until the pointer moves, so a
    // panel opened or rebuilt under a still pointer would be missed.
    private bool Over(Vector2 point)
        => root.GetChildren().Concat(corner.GetChildren()).Concat(toastList.GetChildren()).OfType<Control>()
            .Any(part => part.IsVisibleInTree() && part.MouseFilter != Control.MouseFilterEnum.Ignore && part.GetGlobalRect().HasPoint(point));

    private void Toast(NewsItem entry)
    {
        Control line;
        if (Glance.Leads(entry))
        {
            Button news = toastList.News(entry.Text, Palette.Of(entry.Tone), () =>
            {
                if (!dialogs.Open && editor is null && settings is null)
                {
                    CloseMap();
                    Glance.Follow(entry);
                }
            });
            Fit(news);
            line = news;
        }
        else
        {
            Label label = new() { Text = entry.Text, ThemeTypeVariation = "Line", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_color", Palette.Of(entry.Tone));
            Fit(label);
            toastList.AddChild(label);
            line = label;
        }

        Post(line, entry.Tone == Tone.Bad);
    }

    private void Rise(Floater floater)
    {
        // Only so many at once, so that a busy hour does not paper over the town.
        if (floaters.Count >= 12)
        {
            floaters[0].Words.QueueFree();
            floaters.RemoveAt(0);
        }

        Label words = new() { Text = floater.Words, ThemeTypeVariation = "Toast", MouseFilter = Control.MouseFilterEnum.Ignore };
        words.AddThemeColorOverride("font_color", Palette.Of(floater.Tone));
        // Under every panel, since it belongs to the town.
        root.AddChild(words);
        root.MoveChild(words, 0);
        // Others still rising from the same person are stacked above rather than written over.
        int place = floaters.Count(other => other.Over == floater.Over && now - other.Born < 0.6);
        // Fixed where it happened: somebody arrested is at the station a moment later.
        floaters.Add((words, floater.Over, GetNode<WorldView>(World).Above(floater.Over), place, now));
        Drift();
    }

    private void Drift()
    {
        WorldView world = GetNode<WorldView>(World);
        for (int i = floaters.Count - 1; i >= 0; i--)
        {
            (Label words, Person over, Vector2 at, int place, double born) = floaters[i];
            double age = now - born;
            if (age > floating)
            {
                words.QueueFree();
                floaters.RemoveAt(i);
                continue;
            }

            Vector2 size = words.GetMinimumSize();
            // Inside a building only those in the room are written over.
            Vector2? seen = world.Seen(over, at);
            words.Visible = seen is not null;
            words.Position = ((seen ?? Vector2.Zero) - new Vector2(size.X / 2, size.Y + (place * size.Y * 0.8f) + (float)(age * 22))).Round();
            words.Modulate = new Color(1, 1, 1, (float)Math.Clamp((floating - age) / 0.6, 0, 1));
        }
    }

    private void Remark(string words)
    {
        // Said again while it is still showing, it is only kept up longer.
        int shown = toasts.FindIndex(toast => toast.Line is Label said && said.Text == words);
        if (shown >= 0)
        {
            toasts[shown] = toasts[shown] with { Born = now };
            return;
        }

        Label label = new() { Text = words, ThemeTypeVariation = "Line", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", Palette.Bone);
        Fit(label);
        toastList.AddChild(label);
        Post(label);
    }

    // Only as wide as its words, so the plate is no bigger and the town beside it can still be clicked.
    private void Fit(Control line)
    {
        string words = line is Button news ? news.Text : ((Label)line).Text;
        float width = root.GetThemeDefaultFont().GetStringSize(words, fontSize: root.GetThemeDefaultFontSize()).X + 24;
        line.CustomMinimumSize = new Vector2(Math.Min(indoors ? insideWidth : toastWidth, width), 0);
        line.SizeFlagsHorizontal = indoors ? Control.SizeFlags.ShrinkEnd : Control.SizeFlags.ShrinkCenter;
    }

    private void Post(Control line, bool grave = false)
    {
        toasts.Add((line, now, grave));
        while (toasts.Count > 4)
        {
            // Bad news outlasts the rest however much of that follows it, and the newest line is always shown.
            int dropped = Math.Max(toasts.FindIndex(0, toasts.Count - 1, toast => !toast.Grave), 0);
            toasts[dropped].Line.QueueFree();
            toasts.RemoveAt(dropped);
        }
    }

    // News is not aged away while something stands over it, nor while it is pointed at.
    private void Hold(double delta)
    {
        bool covered = dialogs.Open || editor is not null || settings is not null || map is not null || world is not null;
        Vector2 pointer = GetViewport().GetMousePosition();
        for (int i = 0; i < toasts.Count; i++)
        {
            if (covered || toasts[i].Line.GetGlobalRect().HasPoint(pointer))
            {
                toasts[i] = toasts[i] with { Born = toasts[i].Born + delta };
            }
        }
    }

    private void Welcome()
    {
        Session.State.Unwelcomed = false;
        if (Session.State.Locale == Locale.City)
        {
            Feed.Post("The city lights come on.", Tone.Omen);
            return;
        }

        Feed.Post("You have seen what sleeps beneath the valley.", Tone.Omen);
        Tell(Progression.Current);
    }

    private void Tell(ReputationStep step)
        => dialogs.Ask($"{step.Level}. {step.Title}", Session.State.Identity.Speak(step.Story));

    private void Advanced(ReputationStep step)
    {
        ReputationStep last = Levels.Step(step.Level - 1);
        List<string> news = [];
        if (step.Reveals.Select(News).Where(words => words.Length > 0).ToList() is { Count: > 0 } revealed)
        {
            news.Add($"Unlocked: {string.Join(", ", revealed)}");
        }

        if (step.Reaches > last.Reaches)
        {
            news.Add($"{standingNames[step.Reaches]} people now listen");
        }

        string[] homes = [.. SanctumKinds.Levels.Where(home => home.ReputationLevel == step.Level).Select(home => $"{home.Name} (room for {home.Capacity})")];
        if (homes.Length > 0)
        {
            news.Add($"Home: {string.Join(", ", homes)}");
        }

        string[] duties = [.. DutyKinds.All.Where(duty => duty.ReputationLevel == step.Level && !duty.ForPerson && Unlocks.Has(Feature.Duties)).Select(duty => duty.Name)];
        if (duties.Length > 0 && !step.Reveals.Contains(Feature.Duties))
        {
            news.Add($"Duties: {string.Join(", ", duties)}");
        }

        string[] approaches = [.. DutyKinds.Approaches.Where(approach => approach.ReputationLevel == step.Level && step.Level > 1).Select(approach => approach.Name)];
        if (approaches.Length > 0)
        {
            news.Add($"Approaches: {string.Join(", ", approaches)}");
        }

        string[] rooms = [.. SanctumKinds.Upgrades.Where(room => room.ReputationLevel == step.Level).Select(room => room.Name)];
        if (rooms.Length > 0)
        {
            news.Add($"Rooms: {string.Join(", ", rooms)}");
        }

        string[] missions = [.. Missions.All.Where(mission => mission.ReputationLevel == step.Level && !mission.Hidden).Select(mission => mission.Awaits.Length > 0 ? $"{mission.Name} ({mission.Awaits})" : mission.Name)];
        if (missions.Length > 0)
        {
            news.Add($"Missions: {string.Join(", ", missions)}");
        }

        string[] places = [.. Atlas.All.Where(place => place.Reveal == step.Level && place.Kind == WaypointKind.Outpost).Select(place => place.Name)];
        if (places.Length > 0)
        {
            news.Add($"On the world map: {string.Join(", ", places)}");
        }

        if (step.Level == Identities.PreachingLevel)
        {
            news.Add($"Outfit: {ProphetOutfit.Preacher}");
        }

        string learned = news.Count > 0 ? "\n\n" + string.Join('\n', news) : string.Empty;
        dialogs.Ask($"Reputation level {step.Level}: {step.Title}", Session.State.Identity.Speak(step.Story) + learned);
    }

    private void Happened()
    {
        if (Happenings.Waiting is not Happening waiting)
        {
            return;
        }

        Choice[] answers = [.. waiting.Choices.Select((choice, index) =>
        {
            return new Choice(Happenings.Words(index), () =>
            {
                Happenings.Choose(index);
                // Asked again if the answer could no longer be given, or nothing else would ever happen.
                if (Happenings.Waiting is not null)
                {
                    Happened();
                }
            }, Happenings.Refusal(index));
        })];
        dialogs.Ask(waiting.Title, Happenings.Story, answers);
    }

    private string News(Feature feature)
        => feature switch
        {
            Feature.Speed => "Time controls",
            Feature.Prospects => "Prospects",
            Feature.Faithful => "Rites",
            Feature.Home => "Home",
            Feature.Followers => "The faithful",
            Feature.Accounts => "Midnight accounts",
            Feature.Map => "Town map",
            Feature.Missions => "Missions",
            Feature.Skills => "Talents",
            Feature.Pamphlets => $"{Icon.Pamphlets.Glyph} Pamphlets",
            Feature.Supplies => $"{Icon.Supplies.Glyph} Supplies",
            Feature.Duties => "Duties",
            Feature.SupplyPanel => "Supply",
            Feature.Heat => $"{Icon.Heat.Glyph} Police attention",
            Feature.Town => "The town",
            Feature.DarkArts => "Dark Arts",
            Feature.Ranks => "Ranks",
            Feature.Support => $"{Icon.Support.Glyph} Town support",
            Feature.World => "World map",
            Feature.City => "The city",
            _ => string.Empty,
        };

    private void ChoosePatron()
        => dialogs.Ask("The Codex Asks a Name", "The pages stop turning at three names. To which do you swear the faithful?",
            new Choice($"The Drowned Mother: {Patron.DrownedMother.Effect}", () => Session.State.Cult.Patron = Patron.DrownedMother),
            new Choice($"The Hollow King: {Patron.HollowKing.Effect}", () => Session.State.Cult.Patron = Patron.HollowKing),
            new Choice($"The Many-Eyed: {Patron.ManyEyed.Effect}", () => Session.State.Cult.Patron = Patron.ManyEyed));

    private void Ending()
        => dialogs.Ask("The City Is Ours", $"{Chronicle.Conquest}\n\nThe record\n{Chronicle.Words}",
            new Choice("Stay a while in your city", () => { }, Escape: true),
            new Choice("Return to the main menu", async () =>
            {
                // The win is written first, or Continue would come back to the night before it.
                if (await Save())
                {
                    Leave();
                }
                else
                {
                    Ending();
                }
            }));

    private async void Arrived()
    {
        GetNode<WorldView>(World).ProcessMode = ProcessModeEnum.Disabled;
        Clock.Speed = 0;
        Attention.Close();
        Attention.Team.Clear();
        await Save();
        await GameScene.Open();
    }

    private void HowTo()
    {
        List<string> lines =
        [
            "Look: WASD or arrows to pan, mouse wheel to zoom, middle-drag to move.",
            "Click a person or building to learn about them and act on them. Right-click, in the street or on the town map, to walk.",
            "C finds yourself, Home your home, and + and - bring the view closer or take it further off.",
            "Double click a building to look inside; Esc comes back out. Whoever you follow, you go in and out with.",
        ];
        if (Unlocks.Has(Feature.Prospects))
        {
            lines.Add("The small square over a head: gray is somebody you know about, green one open to you, red one ready for a rite, purple one of the faithful.");
        }
        (Icon Icon, bool Shown)[] pictured =
        [
            (Icon.Funds, true), (Icon.Supplies, Unlocks.Has(Feature.Supplies)), (Icon.Pamphlets, Unlocks.Has(Feature.Pamphlets)), (Icon.Essence, Unlocks.Has(Feature.DarkArts)),
            (Icon.Heat, Unlocks.Has(Feature.Heat)), (Icon.Support, Unlocks.Has(Feature.Support)), (Icon.Find, Unlocks.Has(Feature.Duties)),
        ];
        lines.Add(string.Join("   ", pictured.Where(entry => entry.Shown).Select(entry => $"{entry.Icon.Glyph} {entry.Icon.Named.ToLowerInvariant()}")));
        lines.Add("Nobody can be talked round until you know something about them. Only investigations find that out, from the trash for drifters and the retired up to tapped phones for the heads of the town: better ones cost more, ask for more followers and open at higher levels.");

        if (Unlocks.Has(Feature.Speed))
        {
            lines.Add("Space pauses; 1, 2 and 3 set the speed.");
        }

        string shortcuts = string.Join(", ", tabbed.Where(tab => Unlocks.Has(tab.Feature)).Select(tab => tab.Tip));
        if (shortcuts.Length > 0)
        {
            lines.Add($"Panels: {shortcuts}.");
        }

        if (Unlocks.Has(Feature.Map))
        {
            lines.Add("N shows the town map; click it to look at that spot.");
        }

        if (Unlocks.Has(Feature.Accounts))
        {
            string watched = Unlocks.Has(Feature.Heat) ? $"{Icon.Funds.Glyph}, {Icon.Supplies.Glyph} or {Icon.Heat.Glyph}" : Unlocks.Has(Feature.Supplies) ? $"{Icon.Funds.Glyph} or {Icon.Supplies.Glyph}" : Icon.Funds.Glyph;
            lines.Add($"Hover over {watched} in the top bar to see what is coming in and going out.");
        }

        if (Courtship.Open)
        {
            lines.Add("Put people on the list from their page or Prospects, then send an Acolyte down it: each is taken from talk to joining without further orders.");
        }

        lines.Add($"Duties such as begging, or winning somebody over, carry on by themselves until you stop them or they can go no further. Duties never spend the {Icon.Funds.Glyph} tonight's bills need.");
        lines.Add("The figures of a duty are what it uses and brings every hour its holder is awake, from the moment it is given. What you see of it in town is only that: walking, weather and opening hours change none of it.");
        lines.Add("People keep their own hours, and the weather and the day of the week change them: hover over the clock.");
        lines.Add("The top left lists what earns reputation now. Filling the bar raises your level, which opens more and asks for new deeds.");
        dialogs.Ask("How to Play", string.Join('\n', lines.Select(line => $"\u2022 {line}")));
    }

    private void Pause()
        => Pause("The town holds its breath.");

    // Whatever is opened from the pause menu comes back to it, so that time never starts again unasked.
    private void Pause(string words)
        => dialogs.Ask("Paused", words,
            new Choice("Resume", () => { }, Escape: true),
            new Choice("Save game", async () => Pause(await Save() ? "The game is saved." : "The game could not be saved.")),
            new Choice("How to play", () =>
            {
                HowTo();
                Pause();
            }),
            new Choice("Name and looks of the cult", () => Customize(Pause)),
            new Choice("Settings", () => Configure(Pause)),
            new Choice("Save and return to main menu", async () =>
            {
                // Waited for, so the menu finds the save it offers to continue; stays here if it failed.
                if (await Save())
                {
                    Leave();
                }
                else
                {
                    Pause("The game could not be saved.");
                }
            }),
            new Choice("Save and quit", async () =>
            {
                if (await Save())
                {
                    GetTree().Quit();
                }
                else
                {
                    Pause("The game could not be saved.");
                }
            }));

    private void Configure(Action closed)
    {
        CloseMap();
        Simulation.Hold();
        settings = new PreferencesPanel(Preferences, Signals, () =>
        {
            settings = null;
            Simulation.Release();
            closed();
        });
        root.AddChild(settings);
    }

    // Time stands still while the cult is being changed.
    private void Customize(Action? closed = null)
    {
        if (editor is not null || settings is not null || dialogs.Open)
        {
            return;
        }

        CloseMap();
        Simulation.Hold();
        editor = new IdentityPanel(Livery, Themes, Identities, Identities.Outfits(Session.State.Cult), Session.State.Identity, "Your Cult", "Done", Adopt, () =>
        {
            editor = null;
            Simulation.Release();
            closed?.Invoke();
        });
        root.AddChild(editor);
    }

    private void Adopt(CultIdentity identity)
    {
        Session.Adopt(identity);
        GetNode<WorldView>(World).Restyle();
        // Names are written into the panels, so each is built afresh.
        sideSignature = string.Empty;
        reputationSignature = string.Empty;
        actionSignature = string.Empty;
        missionSignature = string.Empty;
        Refresh();
    }

    private async Task<bool> Save()
    {
        try
        {
            await Saves.Write(Session.State);
            Feed.Post("Game saved.");
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Feed.Post($"The game could not be saved: {exception.Message}", Tone.Bad);
            return false;
        }
    }

    private async void Leave()
        => await MenuScene.Open();
}
