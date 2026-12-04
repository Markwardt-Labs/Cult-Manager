namespace Markwardt.CultManager;

/// <summary>
/// The interface over the world: resources, objectives, missions, the side panel, news and dialogs.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Hud : CanvasLayer
{
    private readonly Dictionary<PageKind, ISidePage> pages = [];
    private readonly Dictionary<Icon, (Control Box, Label Value)> stats = [];
    private readonly Dictionary<int, Button> speeds = [];
    private readonly List<(Label Label, double Born)> toasts = [];
    private readonly Dictionary<PageKind, Button> tabs = [];
    private readonly Dictionary<int, ProgressBar> bars = [];
    private Control root = null!;
    private Dialogs dialogs = null!;
    private PanelContainer side = null!;
    private VBoxContainer sideContent = null!;
    private ScrollContainer sideScroll = null!;
    private VBoxContainer stagePanel = null!;
    private PanelContainer missionsPanel = null!;
    private VBoxContainer missionList = null!;
    private PanelContainer battlePanel = null!;
    private VBoxContainer battleContent = null!;
    private VBoxContainer toastList = null!;
    private PanelContainer hover = null!;
    private Label hoverText = null!;
    private Label aimText = null!;
    private Label time = null!;
    private TextureRect sky = null!;
    private string sideSignature = string.Empty;
    private string stageSignature = string.Empty;
    private string missionSignature = string.Empty;
    private string battleSignature = string.Empty;
    private PageKind shown;
    private double now;
    private double sinceRefresh;
    private bool patronAsked;
    private bool stageHidden;

    /// <summary>Gets or sets the world under the interface.</summary>
    [Export]
    public NodePath World { get; set; } = "../World";

    /// <summary>Gets the assets.</summary>
    [Inject]
    public required IShelf Shelf { get; init; }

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

    /// <summary>Gets the stages.</summary>
    [Inject]
    public required IStageCatalog Stages { get; init; }

    /// <summary>Gets progress.</summary>
    [Inject]
    public required IProgression Progression { get; init; }

    /// <summary>Gets the missions.</summary>
    [Inject]
    public required IMissionCatalog Missions { get; init; }

    /// <summary>Gets the mission board.</summary>
    [Inject]
    public required IMissionBoard Board { get; init; }

    /// <summary>Gets the followers.</summary>
    [Inject]
    public required IFlock Flock { get; init; }

    /// <summary>Gets the spells.</summary>
    [Inject]
    public required ISorcery Sorcery { get; init; }

    /// <summary>Gets the fights.</summary>
    [Inject]
    public required IBattlefield Battlefield { get; init; }

    /// <summary>Gets the news.</summary>
    [Inject]
    public required IJournal Journal { get; init; }

    /// <summary>Gets sights and sounds.</summary>
    [Inject]
    public required ISignals Signals { get; init; }

    /// <summary>Gets the saved game.</summary>
    [Inject]
    public required ISaveStore Saves { get; init; }

    /// <summary>Gets the sound settings.</summary>
    [Inject]
    public required ISoundSettings Sound { get; init; }

    /// <summary>Gets the main menu.</summary>
    [Inject(SceneKeys.MainMenu)]
    public required ISceneAsset MenuScene { get; init; }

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

    /// <summary>Gets the journal page.</summary>
    [Inject]
    public required IJournalPage JournalPage { get; init; }

    /// <inheritdoc />
    public override void _Ready()
    {
        foreach (ISidePage page in new ISidePage[] { MissionsPage, PlanPage, PersonPage, SitePage, FlockPage, SanctumPage, TownPage, SpellsPage, JournalPage })
        {
            pages[page.Kind] = page;
        }

        root = new Control { Theme = Themes.Build(), MouseFilter = Control.MouseFilterEnum.Ignore, TextureFilter = CanvasItem.TextureFilterEnum.Linear };
        AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        BuildTop();
        BuildStage();
        BuildMissions();
        BuildSide();
        BuildTabs();
        BuildNotices();
        dialogs = new Dialogs(Simulation);
        root.AddChild(dialogs);

        Journal.Written += Toast;
        Progression.Advanced += Advanced;
        Progression.Won += Ending;

        if (Session.State.Journal.Count == 0)
        {
            Welcome();
        }
        else if (Session.State.Finished)
        {
            Ending();
        }

        Refresh();
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Journal.Written -= Toast;
        Progression.Advanced -= Advanced;
        Progression.Won -= Ending;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        now += delta;
        sinceRefresh += delta;
        if (sinceRefresh >= 0.15)
        {
            sinceRefresh = 0;
            Refresh();
        }

        Hover();
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is not InputEventKey { Pressed: true, Echo: false } key || dialogs.Open)
        {
            return;
        }

        switch (key.PhysicalKeycode)
        {
            case Key.M:
                Open(PageKind.Missions);
                break;
            case Key.F:
                Open(PageKind.Flock);
                break;
            case Key.H:
                Open(PageKind.Sanctum);
                break;
            case Key.T:
                Open(PageKind.Town);
                break;
            case Key.G:
                Open(PageKind.Spells);
                break;
            case Key.J:
                Open(PageKind.Journal);
                break;
            case Key.C:
                Attention.Watch(0);
                break;
            case Key.Space:
                Clock.Speed = Clock.Speed == 0 ? 1 : 0;
                break;
            case Key.Key1:
                Clock.Speed = 1;
                break;
            case Key.Key2:
                Clock.Speed = 3;
                break;
            case Key.Key3:
                Clock.Speed = 8;
                break;
            case Key.Escape when Attention.Page != PageKind.None || Attention.Aiming is not null:
                Attention.Close();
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
        Attention.Toggle(page);
        Refresh();
    }

    private void BuildTop()
    {
        PanelContainer bar = new();
        root.AddChild(bar);
        bar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        HBoxContainer row = bar.Row(10);
        (Icon Icon, string Tip)[] shownStats =
        [
            (Icon.Money, "Money"), (Icon.Followers, "Followers and the room your sanctum has"), (Icon.Supplies, "Supplies"), (Icon.Pamphlets, "Pamphlets"),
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
        row.AddChild(sky);
        time = row.Tag(string.Empty, "Heading");
        foreach ((int speed, Icon icon, string tip) in new[] { (0, Icon.Pause, "Pause (Space)"), (1, Icon.Play, "Normal (1)"), (3, Icon.Fast, "Fast (2)"), (8, Icon.Fastest, "Fastest (3)") })
        {
            int value = speed;
            speeds[speed] = IconButton(row, icon, tip, () => Clock.Speed = value, 20);
        }

        IconButton(row, Icon.Help, "How to play", HowTo, 20);
        IconButton(row, Icon.Menu, "Menu (Esc)", Pause, 20);
    }

    private void BuildStage()
    {
        PanelContainer panel = new() { Position = new Vector2(8, 52), CustomMinimumSize = new Vector2(270, 0) };
        root.AddChild(panel);
        stagePanel = panel.Column(3);
    }

    private void BuildMissions()
    {
        missionsPanel = new PanelContainer { CustomMinimumSize = new Vector2(270, 0), GrowVertical = Control.GrowDirection.Begin };
        root.AddChild(missionsPanel);
        missionsPanel.AnchorTop = 1;
        missionsPanel.AnchorBottom = 1;
        missionsPanel.OffsetLeft = 8;
        missionsPanel.OffsetBottom = -8;
        missionsPanel.OffsetTop = -8;
        missionList = missionsPanel.Column(3);
    }

    private void BuildSide()
    {
        side = new PanelContainer { Visible = false };
        root.AddChild(side);
        side.AnchorLeft = 1;
        side.AnchorRight = 1;
        side.AnchorBottom = 1;
        side.OffsetLeft = -348;
        side.OffsetRight = -8;
        side.OffsetTop = 52;
        side.OffsetBottom = -66;
        sideScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        side.AddChild(sideScroll);
        sideContent = sideScroll.Column(6);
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
        foreach ((PageKind page, Icon icon, string tip) in new[]
        {
            (PageKind.Missions, Icon.Missions, "Missions (M)"), (PageKind.Flock, Icon.Flock, "The faithful (F)"), (PageKind.Sanctum, Icon.Sanctum, "Sanctum (H)"),
            (PageKind.Town, Icon.Town, "The town (T)"), (PageKind.Spells, Icon.Spells, "Dark arts (G)"), (PageKind.Journal, Icon.Journal, "Journal (J)"),
        })
        {
            PageKind target = page;
            tabs[page] = IconButton(row, icon, tip, () => Open(target), 36);
        }

        IconButton(row, Icon.Prophet, "Find the prophet (C)", () => Attention.Watch(0), 36);
    }

    private void BuildNotices()
    {
        toastList = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.End };
        root.AddChild(toastList);
        toastList.AnchorLeft = 0.5f;
        toastList.AnchorRight = 0.5f;
        toastList.AnchorTop = 1;
        toastList.AnchorBottom = 1;
        toastList.OffsetLeft = -340;
        toastList.OffsetRight = 270;
        toastList.OffsetTop = -190;
        toastList.OffsetBottom = -70;

        battlePanel = new PanelContainer { Visible = false, GrowHorizontal = Control.GrowDirection.Both };
        root.AddChild(battlePanel);
        battlePanel.AnchorLeft = 0.5f;
        battlePanel.AnchorRight = 0.5f;
        battlePanel.OffsetTop = 52;
        battleContent = battlePanel.Column(4);

        aimText = new Label { ThemeTypeVariation = "Toast", HorizontalAlignment = HorizontalAlignment.Center, Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(aimText);
        aimText.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);
        aimText.OffsetTop = 160;
        aimText.OffsetBottom = 190;

        hover = new PanelContainer { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(hover);
        hoverText = new Label { MouseFilter = Control.MouseFilterEnum.Ignore };
        hover.AddChild(hoverText);
    }

    private Button IconButton(Container row, Icon icon, string tip, Action pressed, int size)
    {
        Button button = new() { Icon = Shelf.Icon(icon), TooltipText = tip, FocusMode = Control.FocusModeEnum.None, ExpandIcon = true, CustomMinimumSize = new Vector2(size + 12, size + 6), IconAlignment = HorizontalAlignment.Center };
        button.Pressed += pressed;
        row.AddChild(button);
        return button;
    }

    private void Refresh()
    {
        GameState state = Session.State;
        CultState cult = state.Cult;
        Stat(Icon.Money, $"${cult.Money}", true);
        Stat(Icon.Followers, $"{Flock.Count}/{Flock.Capacity}", true);
        Stat(Icon.Supplies, $"{cult.Supplies}", true);
        Stat(Icon.Pamphlets, $"{cult.Pamphlets}", true);
        Stat(Icon.Essence, $"{cult.Essence}", cult.Relics.Contains(Relic.BlackCodex));
        Stat(Icon.Heat, $"{(int)cult.Heat}", cult.Stage >= 6);
        stats[Icon.Heat].Value.AddThemeColorOverride("font_color", cult.Heat >= 75 ? Palette.Bad : cult.Heat >= 50 ? Palette.Gold : Palette.Bone);
        Stat(Icon.Support, $"{(int)state.Support}%", cult.Stage >= 16);
        time.Text = $"Day {state.Day}  {state.Clock / 60:00}:{state.Clock % 60 / 10 * 10:00}";
        ((AtlasTexture)sky.Texture).Region = new Rect2((int)(state.IsNight ? Icon.Moon : Icon.Sun) * 32, 0, 32, 32);
        foreach ((int speed, Button button) in speeds)
        {
            button.Modulate = Clock.Speed == speed ? Colors.White : new Color(1, 1, 1, 0.5f);
        }

        foreach ((PageKind page, Button button) in tabs)
        {
            button.Modulate = Attention.Page == page ? new Color(1.25f, 1.15f, 0.9f) : Colors.White;
        }

        StageBox();
        MissionBox();
        SideBox();
        BattleBox();
        aimText.Visible = Attention.Aiming is not null;
        aimText.Text = $"Click in town to cast {Attention.Aiming}. Right-click to cancel.";
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            double age = now - toasts[i].Born;
            if (age > 9)
            {
                toasts[i].Label.QueueFree();
                toasts.RemoveAt(i);
            }
            else
            {
                toasts[i].Label.Modulate = new Color(1, 1, 1, (float)Math.Clamp(9 - age, 0, 1));
            }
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

    private void StageBox()
    {
        GameState state = Session.State;
        Stage stage = Progression.Current;
        string signature = $"{stage.Number}|{stageHidden}|{string.Join(',', stage.Objectives.Select(objective => objective.Value(state)))}";
        if (signature == stageSignature)
        {
            return;
        }

        stageSignature = signature;
        stagePanel.Clear();
        HBoxContainer header = stagePanel.Row();
        header.Text($"Act {stage.Act}: {Stages.Acts[stage.Act - 1]}", "Faint");
        header.Action(stageHidden ? "+" : "-", () => stageHidden = !stageHidden, tooltip: "Show or hide objectives");
        header.Action("?", () => Tell(stage), tooltip: "About this stage");
        stagePanel.Heading($"{stage.Number}. {stage.Title}");
        if (stageHidden)
        {
            return;
        }

        foreach (Objective objective in stage.Objectives)
        {
            bool met = objective.Met(state);
            HBoxContainer row = stagePanel.Row();
            row.AddChild(UiExtensions.Picture(Shelf.Icon(met ? Icon.Check : Icon.Sigil), new Vector2(18, 18)));
            string amount = objective.Target > 1 ? $"  {Math.Min(objective.Value(state), objective.Target)}/{objective.Target}" : string.Empty;
            row.Text(objective.Text + amount).AddThemeColorOverride("font_color", met ? Palette.Good : Palette.Bone);
        }
    }

    private void MissionBox()
    {
        GameState state = Session.State;
        missionsPanel.Visible = state.Missions.Count > 0;
        string signature = string.Join('|', state.Missions.Select(mission => $"{mission.Id}{mission.Phase}{mission.Members.Count}"));
        if (signature != missionSignature)
        {
            missionSignature = signature;
            missionList.Clear();
            bars.Clear();
            missionList.Heading($"Under way: {state.Missions.Count}");
            foreach (Mission mission in state.Missions.TakeLast(5))
            {
                Mission current = mission;
                VBoxContainer card = missionList.Card();
                HBoxContainer row = card.Row();
                string where = mission.Site >= 0 ? Session.Town.Sites[mission.Site].Name : state.People[mission.Target].Name;
                Button name = row.Action($"{Missions.Get(mission.Kind).Name} ({mission.Members.Count})", () =>
                {
                    if (current.Members.Count > 0)
                    {
                        Attention.Watch(current.Members[0]);
                    }
                }, tooltip: $"{where}. Click to watch.");
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                name.ClipText = true;
                row.Action("x", () => Board.Recall(current), current.Phase == MissionPhase.Fighting ? "Fighting" : null, "Call them back");
                card.Text($"{where}: {(mission.Phase == MissionPhase.Gathering ? "on the way" : mission.Phase == MissionPhase.Fighting ? "fighting" : "at work")}", "Faint");
                ProgressBar bar = new() { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 5) };
                card.AddChild(bar);
                bars[mission.Id] = bar;
            }
        }

        foreach (Mission mission in state.Missions)
        {
            if (bars.TryGetValue(mission.Id, out ProgressBar? bar))
            {
                bar.Value = mission.Phase == MissionPhase.Working ? mission.Elapsed / Missions.Get(mission.Kind).Duration * 100 : 0;
            }
        }
    }

    private void SideBox()
    {
        if (!pages.TryGetValue(Attention.Page, out ISidePage? page))
        {
            side.Visible = false;
            shown = PageKind.None;
            return;
        }

        side.Visible = true;
        string signature = $"{page.Kind}:{page.Signature()}";
        if (signature == sideSignature && shown == page.Kind)
        {
            return;
        }

        int scroll = shown == page.Kind ? sideScroll.ScrollVertical : 0;
        shown = page.Kind;
        sideSignature = signature;
        sideContent.Clear();
        HBoxContainer close = sideContent.Row();
        close.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        close.Action("Close", Attention.Close);
        page.Build(sideContent);
        sideScroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, scroll);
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

        List<SpellDefinition> spells = [.. Sorcery.All.Where(spell => spell.Stage <= Session.State.Cult.Stage && Session.State.Cult.Relics.Contains(Relic.BlackCodex) && spell.Kind != SpellKind.Whisper)];
        int faithful = skirmish.Fighters.Count(fighter => !fighter.Police && !fighter.Down);
        int police = skirmish.Fighters.Count(fighter => fighter.Police && !fighter.Down);
        string signature = $"{faithful}|{police}|{Session.State.Cult.Essence}|{string.Join(',', spells.Select(spell => Sorcery.Refusal(spell.Kind) ?? "ok"))}";
        if (signature == battleSignature)
        {
            return;
        }

        battleSignature = signature;
        battleContent.Clear();
        battleContent.Heading($"The faithful {faithful}  against  {police} police").HorizontalAlignment = HorizontalAlignment.Center;
        GridContainer row = new() { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        battleContent.AddChild(row);
        foreach (SpellDefinition spell in spells)
        {
            SpellKind kind = spell.Kind;
            Button button = row.Action($"{spell.Name} {spell.Cost}", () => Sorcery.Cast(kind), Sorcery.Refusal(kind), spell.Effect);
            button.Icon = Shelf.Icon(kind);
            button.ExpandIcon = true;
            button.CustomMinimumSize = new Vector2(168, 34);
        }

        if (spells.Count == 0)
        {
            battleContent.Text("Your people fight with fists and fervor.", "Faint");
        }

        row.Action("Watch", () => Attention.Watch(Session.Town.Sites[skirmish.Site].Entrance.Center + new Vector2(0, 3)));
    }

    private void Hover()
    {
        WorldView world = GetNode<WorldView>(World);
        Vector2 pointer = root.GetGlobalMousePosition();
        // Over a panel the world beneath is not being pointed at.
        string text = dialogs.Open || GetViewport().GuiGetHoveredControl() is { MouseFilter: not Control.MouseFilterEnum.Ignore } ? string.Empty : world.Describe(GetViewport().GetMousePosition());
        hover.Visible = text.Length > 0;
        hoverText.Text = text;
        hover.ResetSize();
        hover.Position = pointer + new Vector2(14, 14);
    }

    private void Toast(JournalEntry entry)
    {
        Label label = new() { Text = entry.Text, ThemeTypeVariation = "Toast", HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart, MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeColorOverride("font_color", Palette.Of(entry.Tone));
        toastList.AddChild(label);
        toasts.Add((label, now));
        while (toasts.Count > 4)
        {
            toasts[0].Label.QueueFree();
            toasts.RemoveAt(0);
        }
    }

    private void Welcome()
    {
        Journal.Write("You have seen what sleeps beneath the valley.", Tone.Omen);
        Dialogs queue = dialogs;
        queue.Ask("The Open Eye", "Pine Valley is a quiet town. People go to work, eat at the diner, drink at the Rusty Nail and lock their doors at night.\n\nThey have no idea what turns over in its sleep beneath their streets. You do. Today you begin.");
        Tell(Progression.Current);
        HowTo();
    }

    private void Tell(Stage stage)
        => dialogs.Ask($"{stage.Number}. {stage.Title}", $"{stage.Story}\n\n{stage.Advice}");

    private void Advanced(Stage stage)
    {
        if ((stage.Number - 1) % 5 == 0)
        {
            dialogs.Ask($"Act {stage.Act}: {Stages.Acts[stage.Act - 1]}", stage.Act switch
            {
                2 => "They are no longer a curiosity. They are an organization, and organizations need money. Not all of it will be given freely.",
                3 => "The money, the muscle and the silence were only ever the means. Now comes the thing itself.",
                4 => "The police have learned to look away. What remains is to make the town look toward you.",
                _ => string.Empty,
            });
        }

        string[] missions = [.. Missions.All.Where(mission => mission.Stage == stage.Number).Select(mission => mission.Name)];
        string[] spells = [.. Sorcery.All.Where(spell => spell.Stage == stage.Number).Select(spell => spell.Name)];
        string learned = (missions.Length > 0 ? $"\n\nNew missions: {string.Join(", ", missions)}." : string.Empty) + (spells.Length > 0 ? $"\nNew spells: {string.Join(", ", spells)}." : string.Empty);
        dialogs.Ask($"{stage.Number}. {stage.Title}", $"{stage.Story}\n\n{stage.Advice}{learned}");
    }

    private void ChoosePatron()
        => dialogs.Ask("The Codex Asks a Name", "The pages stop turning at three names. To which do you swear the faithful?",
            new Choice("The Drowned Mother: devotion and hardier followers", () => Session.State.Cult.Patron = Patron.DrownedMother),
            new Choice("The Hollow King: your followers strike harder", () => Session.State.Cult.Patron = Patron.HollowKing),
            new Choice("The Many-Eyed: stealth, and heat that fades faster", () => Session.State.Cult.Patron = Patron.ManyEyed));

    private void Ending()
        => dialogs.Ask("The Town Is Ours", $"On day {Session.State.Day} the sky above Pine Valley opened its eye, and the town did not look away.\n\nThe mayor kneels. The radio repeats your words. {Flock.Count} of the faithful load their cars before dawn.\n\nBeyond the hills the city is still awake: a million souls who have never heard the name.\n\nThe city will be the next chapter.",
            new Choice("Stay a while in your town", () => { }),
            new Choice("Return to the main menu", Leave));

    private void HowTo()
        => dialogs.Ask("How to Play", "Look: WASD or arrows to pan, mouse wheel to zoom, middle-drag to move.\nClick a person or building to learn about them and act on them. Right-click to walk the prophet there.\n\nM missions, F the faithful, H sanctum, T town, G dark arts, J journal, C find yourself.\nSpace pauses; 1, 2 and 3 set the speed.\n\nPeople keep their own hours. The objectives at the top left lead you on.");

    private void Pause()
        => dialogs.Ask("Paused", "The town holds its breath.",
            new Choice("Resume", () => { }),
            new Choice("Save game", async () => await Save()),
            new Choice("How to play", HowTo),
            new Choice(Sound.Muted ? "Turn sound on" : "Turn sound off", () => Sound.Muted = !Sound.Muted),
            new Choice("Save and return to main menu", async () =>
            {
                // Waited for, so the menu finds the save it offers to continue; stays here if it failed.
                if (await Save())
                {
                    Leave();
                }
            }),
            new Choice("Save and quit", async () =>
            {
                if (await Save())
                {
                    GetTree().Quit();
                }
            }));

    private async Task<bool> Save()
    {
        try
        {
            await Saves.Write(Session.State);
            Journal.Write("Game saved.");
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Journal.Write($"The game could not be saved: {exception.Message}", Tone.Bad);
            return false;
        }
    }

    private async void Leave()
        => await MenuScene.Open();
}
