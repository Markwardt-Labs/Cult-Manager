#if DEBUG
namespace Markwardt.CultManager;

/// <summary>
/// A Debug-only walk through the game that saves screenshots, for checking the look of things on a
/// virtual display. Start it with <c>godot --path . -- --tour=some/folder</c>.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Tour : Node
{
    /// <summary>
    /// Starts the tour when the command line asks for one.
    /// </summary>
    /// <param name="tree">The scene tree.</param>
    public static void StartIfAsked(SceneTree tree)
    {
        if (Folder() is string folder)
        {
            tree.Root.AddChild(new Tour(folder));
        }
    }

    /// <summary>
    /// Gets where the command line asks the screenshots to go.
    /// </summary>
    /// <returns>The folder, or null when no tour was asked for.</returns>
    public static string? Folder()
        => OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("--tour=", StringComparison.Ordinal))?["--tour=".Length..];

    private readonly string folder;

    /// <summary>
    /// Initializes a new instance of the <see cref="Tour"/> class.
    /// </summary>
    /// <param name="folder">Where the screenshots go.</param>
    [SetsRequiredMembers]
#pragma warning disable CS8618 // The services are injected as the node enters the tree.
    private Tour(string folder)
        => this.folder = folder;
#pragma warning restore CS8618

    /// <summary>Gets the game.</summary>
    [Inject]
    public required IGameSession Session { get; init; }

    /// <summary>Gets the cult's looks.</summary>
    [Inject]
    public required ILivery Livery { get; init; }

    /// <summary>Gets what the player looks at.</summary>
    [Inject]
    public required IAttention Attention { get; init; }

    /// <summary>Gets what everybody is kept at.</summary>
    [Inject]
    public required IDuties Duties { get; init; }

    /// <summary>Gets the news.</summary>
    [Inject]
    public required INewsFeed Feed { get; init; }

    /// <summary>Gets the followers.</summary>
    [Inject]
    public required IFlock Flock { get; init; }

    /// <summary>Gets the sanctum.</summary>
    [Inject]
    public required IHeadquarters Headquarters { get; init; }

    /// <summary>Gets the missions.</summary>
    [Inject]
    public required IMissionBoard Board { get; init; }

    /// <summary>Gets the fights.</summary>
    [Inject]
    public required IBattlefield Battlefield { get; init; }

    /// <summary>Gets the spells.</summary>
    [Inject]
    public required ISorcery Sorcery { get; init; }

    /// <summary>Gets time.</summary>
    [Inject]
    public required IGameClock Clock { get; init; }

    /// <summary>Gets the things that happen unasked.</summary>
    [Inject]
    public required IHappenings Happenings { get; init; }

    /// <summary>Gets the sky.</summary>
    [Inject]
    public required IWeather Weather { get; init; }

    /// <summary>Gets what people lack.</summary>
    [Inject]
    public required INeeds Needs { get; init; }

    /// <summary>Gets what the day and sky change.</summary>
    [Inject]
    public required IAlmanac Almanac { get; init; }

    /// <summary>Gets which buildings can be seen into.</summary>
    [Inject]
    public required IInteriors Interiors { get; init; }

    /// <summary>Gets where the player looks from.</summary>
    [Inject]
    public required IViewpoint Viewpoint { get; init; }

    /// <summary>Gets movement.</summary>
    [Inject]
    public required ITownLife Life { get; init; }

    /// <summary>Gets who has come up to whom.</summary>
    [Inject]
    public required IEncounters Encounters { get; init; }

    /// <summary>Gets where people stand and sit.</summary>
    [Inject]
    public required ISpots Spots { get; init; }

    /// <summary>Gets who is marching.</summary>
    [Inject]
    public required IMarches Marches { get; init; }

    /// <summary>Gets how the player likes things to look.</summary>
    [Inject]
    public required IPreferenceStore Preferences { get; init; }

    /// <summary>Gets how people take to the cult.</summary>
    [Inject]
    public required IRecruiting Recruiting { get; init; }

    /// <summary>Gets the game scene.</summary>
    [Inject(SceneKeys.Game)]
    public required ISceneAsset GameScene { get; init; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        Directory.CreateDirectory(folder);
        await Wait(1);
        await Shot("01-menu");
        await Founding();
        Session.New(1234);
        // Nothing happens by chance during the tour; one thing is made to happen where it is wanted.
        Session.State.NextHappening = 1e12;
        await GameScene.Open();
        await Wait(1.5);
        await Shot("02-welcome");
        await Dismiss();
        await Wait(1);
        await Shot("03-start");
        await CheckClicks();
        try
        {
            await Opening();
            await Middle();
            await Indoors();
            await Storeys();
            await Activities();
            await Gestures();
            await Late();
            await Resize();
            await Ending();
            await CloseWindow();
        }
        finally
        {
            // A tour that went wrong must not leave the game running.
            GetTree().Quit();
        }
    }

    // The screen that makes the cult is tried and then left, so the rest of the tour starts the same each time.
    private async Task Founding()
    {
        await Press("Start");
        await Wait(0.5);
        await Shot("01b-founding");
        await Press("Woman");
        await PressNamed("SymbolNext");
        Expect(Livery.Identity.Symbol == CultSymbol.Moon, "the arrows beside the banner change the symbol");
        await PressNamed("ClothColorSapphire");
        await PressNamed("TrimColorSilver");
        await PressNamed("HairColorBlonde");
        await Press("Watchful");
        Expect(Find<IdentityPanel>(GetTree().Root)?.Wariness == Wariness.Watchful, "how wary the town is can be chosen");
        await Wait(0.5);
        await Shot("01c-founding-changed");
        await Press("Surprise me");
        await Wait(0.5);
        await Shot("01d-founding-invented");
        await Press("Back");
        await Wait(0.5);
        Expect(Find<IdentityPanel>(GetTree().Root) is null, "the founding screen can be left");
    }

    // The cult is renamed and repainted in the middle of a game, which the world must follow at once.
    private async Task Restyle()
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = true });
        await Wait(0.6);
        await Press("Name and looks of the cult");
        await Wait(0.5);
        Find<IdentityPanel>(GetTree().Root)!.FindChildren("*", nameof(LineEdit), true, false).OfType<LineEdit>().First().Text = string.Empty;
        await Type("Daughters of the Deep");
        await Press("Woman");
        await Press("Tied back");
        await PressNamed("SymbolPrevious");
        await PressNamed("ClothColorTeal");
        await PressNamed("TrimColorSilver");
        await PressNamed("RobeColorMidnight");
        await PressNamed("HairColorWhite");
        await PressNamed("SkinToneBrown");
        for (int i = 0; i < 3 && Livery.Identity.Outfit != ProphetOutfit.Preacher; i++)
        {
            await PressNamed("OutfitNext");
        }

        await Shot("31b-restyle");
        await Press("Done");
        Expect(Find<IdentityPanel>(GetTree().Root) is null, "the identity screen closes");
        Expect(Find<Dialogs>(GetTree().Root) is { Open: true }, "the pause menu comes back after it");
        await Tap(Key.Escape);
        Expect(Session.State.Identity is { Name: "Daughters of the Deep", Symbol: CultSymbol.Trident, Body: ProphetBody.Woman, Outfit: ProphetOutfit.Preacher }, "the cult can be changed during play");
        await Wait(0.8);
        await Shot("31c-temple-restyled");
        Attention.Watch(Session.Town.First(SiteKind.Billboard).Center);
        await Wait(1.5);
        await Shot("31d-billboard-restyled");
        Attention.Watch(0);
        Attention.PickPerson(0);
        await Wait(1.5);
        await Shot("31e-prophet-restyled");
        Attention.Close();
        Attention.PickSite(Session.Town.First(SiteKind.TownSquare).Id);
        await Page(PageKind.Flock, "31f-flock-restyled");
        Attention.Close();
        CultIdentity chosen = Session.State.Identity;
        Session.Adopt(chosen with { Name = "WWWWWWWWWWWWWWWWWWWWWWWW" });
        await Wait(0.5);
        await Shot("31g-long-name");
        Expect(GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>().Where(button => button.IsVisibleInTree()).All(button => button.GetGlobalRect().End.X <= GetViewport().GetVisibleRect().End.X), "the longest name leaves every button on screen");
        Session.Adopt(chosen);
    }

    // Typed with real key events into the first field of the identity screen.
    private async Task Type(string text)
    {
        LineEdit field = Find<IdentityPanel>(GetTree().Root)!.FindChildren("*", nameof(LineEdit), true, false).OfType<LineEdit>().First();
        await Click(GetViewport().GetScreenTransform() * (field.GlobalPosition + (field.Size / 2)), MouseButton.Left);
        foreach (char letter in text)
        {
            Input.ParseInputEvent(new InputEventKey { Unicode = letter, Pressed = true });
            await Wait(0.02);
        }
    }

    // The first levels are played by pressing the buttons a new player would press.
    private async Task Opening()
    {
        CultState cult = Session.State.Cult;
        Expect(VisibleTabs() == 2, "a new game shows only the prospects and the faithful");
        await Press("Beg");
        Person prophet = Session.State.Prophet;
        Expect(prophet.Doing == DutyKind.Beg, "begging can be taken up");
        await Wait(0.5);
        await Shot("04-begging");
        await Until(() => cult.Count(Counter.Begs) >= 1);
        await Wait(0.3);
        Expect(GetTree().Root.FindChildren("*", nameof(Label), true, false).OfType<Label>().Any(label => label.IsVisibleInTree() && label.Text.StartsWith('+') && label.Text.EndsWith(Icon.Funds.Glyph, StringComparison.Ordinal)), "what was begged rises over the prophet");
        await Shot("04b-gains");
        await Until(() => cult.Count(Counter.Begs) >= 2);
        Expect(prophet.Doing == DutyKind.Beg, "begging carries on by itself");
        cult.Funds = Math.Max(cult.Funds, 8);
        await Press(button => button.Text.Contains("Find out about somebody", StringComparison.Ordinal), "Find out about somebody");
        await Wait(0.8);
        Expect(Attention.Page == PageKind.Prospects, "a way of earning reputation leads to who has been found");
        await Shot("05b-source-followed");
        Attention.Close();
        Person unknown = Session.State.People.First(person => person.Role == Role.Drifter && !person.Known);
        Attention.PickPerson(unknown.Id);
        await Wait(0.6);
        await Shot("06-stranger");
        Expect(Showing(button => button.Text.StartsWith("Talk", StringComparison.Ordinal)) is null, "a stranger cannot be talked to");
        Attention.Close();
        await Press("Search Trash");
        await Until(() => Session.State.People.Any(person => person.Known && !person.IsProphet));
        Duties.Stop(prophet);
        await Dismiss();
        int found = Session.State.People.First(person => person.Known && !person.IsProphet).Id;
        cult.Reputation = 16;
        await Until(() => cult.ReputationLevel >= 2);
        await Wait(0.5);
        await Shot("05-level-two");
        await Dismiss();

        Attention.Close();
        Attention.PickPerson(found);
        await Wait(0.6);
        await Press("Talk");
        await Until(() => Session.State.People[found].Confidence > 0);
        await Dismiss();
        await Shot("07-met");
        Duties.Stop(prophet);

        cult.ReputationLevel = 2;
        cult.Funds = 40;
        Person target = Session.State.People.First(person => person.Role == Role.Drifter);
        target.Known = true;
        target.Confidence = Recruiting.Trust;
        target.Brainwash = 40;
        Attention.Close();
        Attention.PickPerson(target.Id);
        Attention.Watch(target.Id);
        await Wait(0.8);
        Expect(Duties.Ready.Count > 0, "somebody ready for a rite is counted");
        Expect(Needs.Read(target) is not null, "what somebody lacks is told");
        await Shot("08-rite-ready");
        await Page(PageKind.Prospects, "09-prospects");
        // Coffee is only for somebody whose trust is not yet complete.
        target.Confidence = 75;
        Attention.Close();
        Attention.PickPerson(target.Id);
        await Wait(0.3);
        await Press("Coffee");
        Person prophet2 = Session.State.Prophet;
        Expect(prophet2 is { Doing: DutyKind.Befriend, Approach: Approach.Coffee }, "somebody can be kept company");
        double trusted = target.Confidence;
        await Until(() => target.Confidence > trusted + 5);
        await Dismiss();
        Attention.Watch(target.Id);
        await Wait(0.6);
        await Shot("09b-coffee");
        Duties.Stop(prophet2);
        target.Confidence = Recruiting.Trust;
        Attention.Close();
        Attention.PickPerson(target.Id);
        await Wait(0.3);
        await Press("Hold Rites");
        Expect(prophet2.Doing == DutyKind.Rite, "rites can be started");
        double washed = target.Brainwash;
        await Until(() => target.Brainwash > washed + 5 || target.IsFollower);
        await Dismiss();
        Attention.Watch(0);
        await Wait(0.6);
        await Shot("09c-rite");
        await Page(PageKind.Prospects, "09d-prospects-rite");
        Duties.Stop(prophet2);
        Attention.Close();
    }

    private async Task Middle()
    {
        CultState cult = Session.State.Cult;
        cult.ReputationLevel = 4;
        cult.Funds = 600;
        cult.Supplies = 30;
        cult.Pamphlets = 30;
        Headquarters.Expand();
        foreach (Person person in Session.State.People.Where(person => person.Role == Role.Drifter).Take(2))
        {
            Flock.Join(person);
        }

        await Wait(0.8);
        await Dismiss();
        await Page(PageKind.Sanctum, "10-home");
        await Page(PageKind.Missions, "11-missions");
        await Page(PageKind.Flock, "12-flock");
        await News();
        Attention.Close();
        await Map();
        await Happening();
        await DutyPanel();
        await Tooltip();
        await Faithful();
        await Skies();
        Attention.PickSite(Session.Town.First(SiteKind.TownSquare).Id);
        await Wait(0.6);
        await Shot("14-site");
        // The far side of a highlight should pass behind whatever stands on it.
        Site diner = Session.Town.First(SiteKind.Diner);
        Attention.PickSite(diner.Id);
        Attention.Watch(diner.Center);
        await Wait(1.5);
        await Shot("14a-highlight-building");
        Attention.PickPerson(0);
        Attention.Watch(0);
        // From the street, even if the prophet is at somebody's door.
        Viewpoint.Leave();
        await Wheel(MouseButton.WheelUp, 2);
        await Wait(1.5);
        await Shot("14a2-highlight-person");
        await Wheel(MouseButton.WheelDown, 2);
        Attention.PickSite(Session.Town.First(SiteKind.TownSquare).Id);
        // A few acquaintances, so there is somebody for the meeting to invite.
        foreach (Person person in Session.State.People.Where(person => !person.IsProphet && !person.IsFollower && person.Role is Role.Student or Role.Retiree).Take(4))
        {
            person.Known = true;
            person.Confidence = 20;
        }

        Session.State.Minutes = (Session.State.Day * 1440) + 1080;
        cult.LastMeetingDay = 0;
        // It takes two followers to help.
        Attention.Prepare(MissionKind.Meeting, Headquarters.Base.Id, [0, .. Session.State.Followers.Where(Flock.Free).Take(2).Select(person => person.Id)]);
        await Wait(0.6);
        Expect(Board.Expected(MissionKind.Meeting, 1) > 0, "a meeting says who would come");
        await Shot("14b-plan-meeting");
        await Press("Begin");
        Expect(Session.State.Missions.Count == 1, "a planned mission goes ahead");
        Clock.Speed = Clock.Fastest;
        await Wait(1.5);
        Clock.Speed = 1;
        await Shot("15b-under-way");
        foreach (Mission mission in Session.State.Missions.ToList())
        {
            Board.Recall(mission);
        }

        await Dismiss();
        await Again();
        await Street();

        Attention.Watch(Session.Town.First(SiteKind.TownSquare).Center);
        await Wheel(MouseButton.WheelDown, 3);
        await Shot("17-wide");
        // Where the two avenues cross, to see the traffic keep to the painted lanes.
        Attention.Watch(new Vector2(75.5f, 67.5f));
        await Wheel(MouseButton.WheelUp, 1);
        await Wait(1.5);
        await Shot("17b-avenues");
        await Wheel(MouseButton.WheelUp, 5);
        await Shot("18-close");
        await Wheel(MouseButton.WheelDown, 2);

        Session.State.Minutes = (Session.State.Day * 1440) - 100;
        await Wait(0.8);
        await Dismiss();
        await Shot("19-night");
        Attention.Watch(Session.Town.First(SiteKind.TownSquare).Center);
        await Wait(1.5);
        await Shot("19b-night-square");
        Attention.Watch(Session.Town.First(SiteKind.Headquarters).Center);
        await Wait(1.5);
        await Shot("20-empty-lot");
    }

    // What was just planned is sent out again with one click.
    private async Task Again()
    {
        Session.State.Cult.LastMeetingDay = 0;
        await Page(PageKind.Missions, "16b-again");
        Button? again = GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>().FirstOrDefault(button => button.Text == "Again" && button.IsVisibleInTree());
        Expect(again is not null, "a planned mission can be sent again");
        if (again is not null)
        {
            Hover(GetViewport().GetScreenTransform() * (again.GlobalPosition + (again.Size / 2)));
            await Wait(1.5);
            await Shot("16c-again-tooltip");
            int under = Session.State.Missions.Count;
            await Press("Again");
            Expect(Session.State.Missions.Count == under + 1, "it goes out again as it went before");
            foreach (Mission mission in Session.State.Missions.ToList())
            {
                Board.Recall(mission);
            }
        }

        Attention.Close();
    }

    // Followers are set to hand out paper in the street, and watched at it.
    private async Task Street()
    {
        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        Session.State.Cult.Pamphlets = 40;
        Site square = Session.Town.First(SiteKind.TownSquare);
        foreach (Person person in Session.State.Followers)
        {
            Duties.Assign(person, DutyKind.Pamphlets, post: square.Id);
        }

        Attention.Watch(square.Center);
        Clock.Speed = Clock.Fastest;
        await Wait(6);
        Clock.Speed = 1;
        await Dismiss();
        await Shot("16-pamphlets");
        Expect(Session.State.Cult.Pamphlets < 40, "paper is handed out as long as they are at it");
        Duties.StopAll();
    }

    // A building is double clicked and looked about, then the prophet is followed in and out of it.
    private async Task Indoors()
    {
        Dictionary<int, (int At, Activity Activity, Queue<Vector2> Path, Vector2 Position)> before = Session.State.People.ToDictionary(person => person.Id, person => (person.At, person.Activity, new Queue<Vector2>(person.Path), person.Position));
        double minutes = Session.State.Minutes;
        Vector2 middle = DisplayServer.WindowGetSize() / 2;
        Site diner = Session.Town.First(SiteKind.Diner);
        Session.State.Minutes = (Session.State.Day * 1440) + 750;
        Clock.Speed = 0;
        Populate(diner, Activity.Working, 1, 2);
        Populate(diner, Activity.Eating, 3, 7);
        Attention.Close();
        Attention.Watch(diner.Center);
        await Wait(0.5);
        await Click(middle, MouseButton.Left);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true, Position = middle, GlobalPosition = middle });
        await Wait(0.05);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = middle, GlobalPosition = middle });
        await Wait(0.8);
        Expect(Viewpoint.Inside == diner.Id && Attention.Page == PageKind.None, "double clicking a building looks inside it");
        await Dismiss();
        await Shot("I1-diner");
        WorldView world = Find<WorldView>(GetTree().Root)!;
        // The words over somebody's head sit well above them; their body is a little way down the screen.
        Vector2 head = world.Seen(Session.State.People[7], default) ?? default;
        await Click(GetViewport().GetScreenTransform() * (head + new Vector2(0, 54)), MouseButton.Left);
        Expect(Attention.Page == PageKind.Person && Attention.Person > 0, "somebody indoors can be clicked");
        await Wait(0.6);
        await Shot("I2-diner-person");
        int clicked = Attention.Person;
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, DoubleClick = true, Position = GetViewport().GetMousePosition(), GlobalPosition = GetViewport().GetMousePosition() });
        await Wait(0.05);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = GetViewport().GetMousePosition(), GlobalPosition = GetViewport().GetMousePosition() });
        await Wait(0.3);
        Expect(Viewpoint.Following == clicked, "double clicking somebody follows them");
        await Tap(Key.Escape);
        Expect(Viewpoint.Inside == diner.Id && Attention.Page == PageKind.None, "escape closes the page first");
        await Tap(Key.Escape);
        await Wait(0.5);
        Expect(Viewpoint.Inside < 0, "escape again leaves the building");
        await Shot("I3-left");

        Person prophet = Session.State.Prophet;
        Duties.StopAll();
        prophet.Path.Clear();
        prophet.At = -1;
        prophet.Position = diner.Entrance.Offset(-4, 1).Center;
        Attention.Watch(0);
        await Wait(0.3);
        Life.Send(prophet, diner.Id, Activity.Waiting);
        Clock.Speed = 1;
        await Until(() => Viewpoint.Inside == diner.Id);
        Expect(Viewpoint.Inside == diner.Id, "whoever is followed is gone in with");
        await Wait(0.8);
        await Shot("I4-followed-in");
        Life.Send(prophet, Session.Town.First(SiteKind.Park).Id, Activity.Waiting);
        await Wait(0.6);
        Expect(Viewpoint.Inside < 0 && Viewpoint.Following == prophet.Id, "and come out with");
        await Shot("I5-followed-out");
        Clock.Speed = 0;
        Attention.Close();
        Viewpoint.Enter(diner.Id);
        await Wait(0.5);
        await Press("Leave ");
        Expect(Viewpoint.Inside < 0, "the button at the top leaves the building");

        // Everything is put back, so the rest of the tour is as it was.
        foreach (Person person in Session.State.People)
        {
            (person.At, person.Activity, person.Path, person.Position) = before[person.Id];
        }

        Session.State.Minutes = minutes;
        Clock.Speed = 1;
        Attention.Watch(0);
    }

    // Floors and rooms: home is gone to from its page, tenants are in their own rooms, and the stairs are climbed.
    private async Task Storeys()
    {
        Dictionary<int, (int At, Activity Activity, Queue<Vector2> Path, Vector2 Position)> before = Session.State.People.ToDictionary(person => person.Id, person => (person.At, person.Activity, new Queue<Vector2>(person.Path), person.Position));
        CultState cult = Session.State.Cult;
        (int reputation, int sanctum, double minutes) = (cult.ReputationLevel, cult.SanctumLevel, Session.State.Minutes);
        cult.ReputationLevel = 12;
        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        Clock.Speed = 0;
        Duties.StopAll();
        await Dismiss();
        Person prophet = Session.State.Prophet;
        WorldView world = Find<WorldView>(GetTree().Root)!;
        // Nobody is followed, so that whoever is found at home is already settled there.
        Viewpoint.Leave();

        foreach (int level in new[] { 1, 2, 3, 4, 5, 6 })
        {
            cult.SanctumLevel = level;
            Site home = Session.Town.Base(level);
            House(home);
            (prophet.At, prophet.Goal, prophet.Activity, prophet.Position) = (home.Id, home.Id, Activity.Waiting, home.Entrance.Center);
            prophet.Path.Clear();
            Attention.Close();
            Attention.Toggle(PageKind.Sanctum);
            await Wait(0.4);
            await Press("Find it");
            await Wait(0.8);
            BuildingPlan plan = Interiors.Plan(home.Id);
            Expect(Viewpoint.Inside == home.Id && Viewpoint.Floor == plan.Heart.Floor && plan.Seat, $"home {level} is gone to at the cult's own room");
            await Dismiss();
            await Shot($"S{level}-home");
            Attention.Close();
            await Wheel(MouseButton.WheelDown, 1);
            for (int floor = 0; floor < plan.Floors.Count; floor++)
            {
                Viewpoint.Climb(floor - Viewpoint.Floor);
                await Wait(0.4);
                await Shot($"S{level}-floor{floor + 1}");
            }

            Viewpoint.Leave();
            await Wait(0.3);
        }

        cult.SanctumLevel = 0;
        Site apartments = Session.Town.First(SiteKind.Apartments);
        House(apartments);
        Viewpoint.Enter(apartments.Id);
        await Wait(0.6);
        await Tap(Key.Pageup);
        Expect(Viewpoint.Floor == 1, "page up looks a floor higher");
        await Tap(Key.Pagedown);
        Expect(Viewpoint.Floor == 0, "page down looks a floor lower");
        await PressNamed("Higher");
        Expect(Viewpoint.Floor == 1, "the button looks a floor higher");
        await PressNamed("Walls");
        Expect(!Preferences.Current.FullWalls, "the walls between rooms can be cut down");
        await Wait(0.5);
        await Shot("G1b-half-walls");
        await Tap(Key.V);
        Expect(Preferences.Current.FullWalls, "and raised again");
        Viewpoint.Climb(-1);
        await Wait(0.5);
        Vector2 window = DisplayServer.WindowGetSize();
        Vector2? flight = null;
        for (float y = window.Y * 0.2f; y < window.Y * 0.9f && flight is null; y += 14)
        {
            for (float x = window.X * 0.15f; x < window.X * 0.85f && flight is null; x += 14)
            {
                Vector2 at = GetViewport().GetScreenTransform().AffineInverse() * new Vector2(x, y);
                flight = world.Point(at) == "Stairs up (click)" ? new Vector2(x, y) : null;
            }
        }

        Expect(flight is not null, "the stairs are named under the pointer");
        if (flight is Vector2 stairs)
        {
            await Click(stairs, MouseButton.Left);
            Expect(Viewpoint.Floor == 1, "clicking the stairs goes up");
        }

        // A tenant is followed up to their own room.
        BuildingPlan flats = Interiors.Plan(apartments.Id);
        Person tenant = Session.State.People[flats.Lodgings.First(lodging => lodging.Value.Floor == 2).Key];
        Viewpoint.Leave();
        (tenant.At, tenant.Goal, tenant.Activity) = (-1, -1, Activity.Waiting);
        tenant.Position = apartments.Entrance.Offset(-3, 1).Center;
        tenant.Path.Clear();
        Attention.Watch(tenant.Id);
        await Wait(0.3);
        // At night, so that the day's round does not call them away again.
        Session.State.Minutes = (Session.State.Day * 1440) + 1380;
        Life.Send(tenant, apartments.Id, Activity.Sleeping);
        Clock.Speed = 1;
        await Until(() => Viewpoint.Inside == apartments.Id);
        await Wait(1.5);
        await Shot("S7-tenant-comes-in");
        await Until(() => Viewpoint.Floor == 2);
        Expect(Viewpoint.Floor == 2 && Viewpoint.Following == tenant.Id, "whoever is followed is gone upstairs with");
        await Wait(8);
        await Shot("S8-tenant-in-their-room");
        Clock.Speed = 0;
        Viewpoint.Leave();

        foreach (Person person in Session.State.People)
        {
            (person.At, person.Activity, person.Path, person.Position) = before[person.Id];
        }

        (cult.ReputationLevel, cult.SanctumLevel, Session.State.Minutes) = (reputation, sanctum, minutes);
        Clock.Speed = 1;
        Attention.Close();
        Attention.Watch(0);

        // Those who live and work there are put inside, and some followers of the cult at its home.
        void House(Site site)
        {
            foreach (Person person in Session.State.People)
            {
                if (person.At == site.Id)
                {
                    person.At = -1;
                }
            }

            foreach ((Person person, int index) in Session.State.People.Where(person => !person.IsProphet && !person.Gone && (person.Home == site.Id || person.Work == site.Id)).Select((person, index) => (person, index)))
            {
                person.Path.Clear();
                (person.At, person.Activity) = (site.Id, person.Work == site.Id ? Activity.Working : index % 3 == 0 ? Activity.Sleeping : Activity.AtHome);
            }

            if (site.Kind == SiteKind.Headquarters)
            {
                foreach ((Person person, int index) in Session.State.People.Where(person => !person.IsProphet && !person.Gone).Take(18).Select((person, index) => (person, index)))
                {
                    person.Path.Clear();
                    (person.At, person.Activity) = (site.Id, index < 12 ? Activity.Gathering : Activity.Sleeping);
                }
            }
        }
    }

    // What people are at is staged and looked at close: who comes, where they stand and which way they face.
    private async Task Activities()
    {
        CultState cult = Session.State.Cult;
        (int level, int sanctum, int funds, double minutes, int pamphlets, int supplies) = (cult.ReputationLevel, cult.SanctumLevel, cult.Funds, Session.State.Minutes, cult.Pamphlets, cult.Supplies);
        (cult.ReputationLevel, cult.SanctumLevel, cult.Funds, cult.Pamphlets, cult.Supplies) = (12, 2, 500000, 60, 100);
        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        Duties.StopAll();
        Person prophet = Session.State.Prophet;
        Duties.Stop(prophet);
        foreach (Person person in Session.State.People.Where(person => !person.IsProphet && !person.IsFollower && person.Role is Role.Drifter or Role.Student).Take(5 - Math.Min(5, Flock.Count)).ToList())
        {
            Flock.Join(person);
        }

        List<Person> hands = [.. Session.State.Followers.Where(Flock.Free).Take(4)];
        Site square = Session.Town.First(SiteKind.TownSquare);
        Site market = Session.Town.First(SiteKind.Supermarket);
        Site park = Session.Town.First(SiteKind.Park);
        await Dismiss();
        Attention.Close();
        await Wheel(MouseButton.WheelUp, 2);

        Stand(prophet, square.Entrance.Center);
        Duties.Assign(prophet, DutyKind.Beg, post: square.Id);
        await Until(() => Encounters.Visits.Any(visit => visit.Arrived && visit.Host == prophet));
        await Look(prophet.Position, "A1-begging-given");
        Expect(Session.Town.GroundAt(GridCell.At(prophet.Position)) == Ground.Sidewalk, "begging is done on the sidewalk");
        Expect(Encounters.Visits.Any(visit => visit.Host == prophet && visit.Visitor.Position.DistanceTo(prophet.Position) < 1.6f), "somebody walks up to give");
        Duties.Stop(prophet);

        Person stranger = Session.State.People.First(person => person.Role == Role.Drifter && !person.IsFollower);
        Stand(prophet, Spots.Grounds(park) + new Vector2(3, 0));
        Stand(stranger, Spots.Grounds(park) + new Vector2(-3, 0));
        stranger.Known = true;
        stranger.Confidence = 10;
        Duties.Assign(prophet, DutyKind.Befriend, stranger.Id);
        await Until(() => prophet.Pose == Pose.Talk);
        await Look(prophet.Position, "A2-talking");
        Expect(prophet.Position.DistanceTo(stranger.Position) < 1.3f && stranger.Facing == (prophet.Position - stranger.Position).ToFacing(), "those talking stand face to face");
        Duties.Stop(prophet);

        // Coffee is taken at the diner, the two sat at one table.
        Site diner = Session.Town.First(SiteKind.Diner);
        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        Person server = Session.State.People.First(person => person.Work == diner.Id && !person.IsFollower);
        Stand(prophet, diner.Entrance.Center);
        Stand(server, diner.Entrance.Center);
        (prophet.At, prophet.Goal, server.At, server.Goal, server.Activity) = (diner.Id, diner.Id, diner.Id, diner.Id, Activity.Working);
        (server.Known, server.Confidence) = (true, 10);
        Attention.Close();
        Viewpoint.Enter(diner.Id);
        await Wait(0.5);
        Duties.Assign(prophet, DutyKind.Befriend, server.Id, Approach.Coffee);
        await Until(() => prophet.Partner == server.Id);
        await Wait(10);
        await Dismiss();
        Attention.Close();
        await Shot("A2b-coffee-at-the-diner");
        Expect(Viewpoint.Inside == diner.Id && prophet.At == diner.Id && server.At == diner.Id && prophet.Partner == server.Id, "coffee is had together at the diner");
        Duties.Stop(prophet);
        Viewpoint.Leave();

        Duties.Assign(prophet, DutyKind.Sermon, post: square.Id);
        await Until(() => Encounters.Visits.Count(visit => visit.Arrived && visit.Host == prophet) >= 3);
        await Look(prophet.Position, "A3-sermon");
        Duties.Stop(prophet);

        Duties.Assign(hands[0], DutyKind.Beg, post: market.Id);
        Duties.Assign(hands[1], DutyKind.Pamphlets, post: market.Id);
        Duties.Assign(hands[2], DutyKind.BakeSale, post: market.Id);
        Duties.Assign(hands[3], DutyKind.Dig, post: market.Id);
        await Until(() => hands.All(hand => hand.Pose != Pose.None) && Encounters.Visits.Any(visit => visit.Arrived));
        await Look(hands[0].Position, "A4-outside-the-market");
        Duties.StopAll();

        Site house = Session.Town.First(SiteKind.House2);
        Session.State.Minutes = (Session.State.Day * 1440) + (18 * 60);
        // Only the raised may knock for the prophet.
        hands[0].Rank = Rank.Acolyte;
        Expect(Duties.Assign(hands[0], DutyKind.DoorKnocking, post: house.Id) is null, "an Acolyte can knock on doors");
        await Until(() => hands[0].At == house.Id && !hands[0].IsMoving && Encounters.Visits.Any(visit => visit.Kind == VisitKind.Answer));
        await Look(house.Entrance.Center, "A5-at-the-door");
        Duties.StopAll();
        hands[0].Rank = Rank.Follower;

        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        foreach (Person hand in hands)
        {
            Stand(hand, park.Entrance.Center + new Vector2((hand.Id % 5) - 2, -1));
        }

        Stand(prophet, park.Entrance.Center);
        List<int> team = [0, .. hands.Take(2).Select(hand => hand.Id)];
        Site billboard = Session.Town.First(SiteKind.Billboard);
        Expect(Board.Launch(MissionKind.RaiseBillboard, billboard.Id, team) is null, "a billboard can be ordered");
        Mission raising = Session.State.Missions[^1];
        await Until(() => Marches.Underway(raising.Id));
        Clock.Speed = Clock.Fast;
        await Wait(1.5);
        await Look(prophet.Position, "A6-marching");
        await Until(() => raising.Phase == MissionPhase.Working && team.All(id => Session.State.People[id].Pose == Pose.Hammer));
        await Look(prophet.Position, "A7-at-work-in-a-line");
        Board.Recall(raising);

        // The rest start from the square, so that it does not take long to get there.
        foreach (int id in team.Concat(hands.Select(hand => hand.Id)))
        {
            Stand(Session.State.People[id], square.Entrance.Center + new Vector2((id % 5) - 2, 0));
        }

        Expect(Board.Launch(MissionKind.Rally, square.Id, [0, .. hands.Select(hand => hand.Id)]) is null, "a rally can be called");
        Mission rally = Session.State.Missions[^1];
        await Until(() => rally.Phase == MissionPhase.Working && prophet.Pose == Pose.Cheer);
        await Look(prophet.Position + new Vector2(2, 0), "A8-rally");
        Board.Recall(rally);

        cult.SanctumLevel = 0;
        Session.State.Cult.LastVigilDay = 0;
        Session.State.Minutes = (Session.State.Day * 1440) + (19 * 60);
        foreach (Person person in Session.State.People.Where(person => !person.IsProphet && !person.IsFollower && !person.Gone && person.Mission == 0 && Recruiting.Reluctance(person) is null).Take(5))
        {
            (person.Known, person.Confidence, person.NextRitual, person.Attending, person.Activity) = (true, Recruiting.Trust, 0, false, Activity.Relaxing);
            Stand(person, park.Entrance.Center + new Vector2((person.Id % 7) - 3, -2));
        }

        Stand(prophet, park.Entrance.Center);
        foreach (Person hand in hands)
        {
            Stand(hand, park.Entrance.Center + new Vector2((hand.Id % 5) - 2, 1));
        }

        Expect(Board.Launch(MissionKind.Vigil, park.Id, [0, .. hands.Take(3).Select(hand => hand.Id)]) is null, "a vigil can be held");
        Mission vigil = Session.State.Missions[^1];
        await Until(() => vigil.Phase == MissionPhase.Working && prophet.Pose == Pose.Cheer);
        await Wait(1);
        await Look(prophet.Position + new Vector2(0, 1), "A9-vigil");
        Board.Recall(vigil);

        await Wheel(MouseButton.WheelDown, 2);
        (cult.ReputationLevel, cult.SanctumLevel, cult.Funds, Session.State.Minutes, cult.Pamphlets, cult.Supplies) = (level, sanctum, funds, minutes, pamphlets, supplies);
        Clock.Speed = 1;
        Attention.Watch(0);

        void Stand(Person person, Vector2 spot)
        {
            person.Path.Clear();
            person.Position = spot;
            person.At = -1;
            person.Goal = -1;
        }

        // Time is stopped while the camera comes round.
        async Task Look(Vector2 at, string name)
        {
            int speed = Clock.Speed;
            Clock.Speed = 0;
            await Dismiss();
            Attention.Close();
            Viewpoint.Leave();
            Attention.Watch(at);
            await Wait(0.8);
            await Shot(name);
            Clock.Speed = speed;
        }
    }

    // Benches out of doors, then rooms full of people, to see that each is drawn at what they are there for.
    private async Task Gestures()
    {
        Dictionary<int, (int At, Activity Activity, Queue<Vector2> Path, Vector2 Position, Facing Facing)> before = Session.State.People.ToDictionary(person => person.Id, person => (person.At, person.Activity, new Queue<Vector2>(person.Path), person.Position, person.Facing));
        double minutes = Session.State.Minutes;
        Session.State.Minutes = (Session.State.Day * 1440) + 720;
        Clock.Speed = 0;
        await Dismiss();
        Attention.Close();
        Viewpoint.Leave();

        Site square = Session.Town.First(SiteKind.TownSquare);
        List<Person> sitters = [.. Session.State.People.Where(person => !person.IsProphet && !person.IsFollower && !person.Gone).Take(14)];
        List<Prop> benches = [.. Session.Town.Props.Where(prop => prop.Kind == PropKind.Bench && square.Contains(prop.Cell)).Take(6)];
        Pose[] idle = [Pose.Read, Pose.Phone, Pose.Drink, Pose.Eat, Pose.None, Pose.Talk];
        foreach ((Person person, Prop bench, int index) in sitters.Zip(benches, Enumerable.Range(0, 6)))
        {
            Strike(person, Spots.Seat(bench.Cell.Center)!.Value, idle[index]);
            (person.Seated, person.Facing) = (true, Facing.SouthWest);
        }

        Pose[] standing = [Pose.Work, Pose.Hammer, Pose.Sweep, Pose.Search, Pose.Read, Pose.Phone, Pose.Dance, Pose.Cheer];
        GridCell first = benches[0].Cell;
        foreach ((Person person, int index) in sitters.Skip(6).Select((person, index) => (person, index)))
        {
            Strike(person, first.Center + new Vector2(1 + (index * 0.8f), 2.5f - (index * 0.8f)), standing[index]);
            person.Facing = Facing.SouthEast;
        }

        await Wheel(MouseButton.WheelUp, 2);
        Attention.Watch(first.Center + new Vector2(2, 2));
        await Wait(0.8);
        await Shot("G1-benches-and-poses");
        Attention.Watch(benches[1].Cell.Center);
        await Wait(0.8);
        await Shot("G2-bench");
        await Wheel(MouseButton.WheelDown, 2);

        foreach ((SiteKind kind, Activity staff, Activity guests, int hour) in new[]
        {
            (SiteKind.Diner, Activity.Working, Activity.Eating, 12),
            (SiteKind.Bar, Activity.Working, Activity.Drinking, 21),
            (SiteKind.Nightclub, Activity.Working, Activity.Drinking, 22),
            (SiteKind.Newspaper, Activity.Working, Activity.Waiting, 11),
            (SiteKind.Library, Activity.Working, Activity.Studying, 11),
            (SiteKind.AutoShop, Activity.Working, Activity.Waiting, 11),
            (SiteKind.Supermarket, Activity.Working, Activity.Shopping, 11),
            (SiteKind.House2, Activity.AtHome, Activity.Relaxing, 19),
            (SiteKind.TownHall, Activity.Working, Activity.Waiting, 11),
            (SiteKind.Cafe, Activity.Working, Activity.Drinking, 10),
            (SiteKind.BurgerBar, Activity.Working, Activity.Eating, 13),
            (SiteKind.Cinema, Activity.Working, Activity.Relaxing, 20),
            (SiteKind.Gym, Activity.Working, Activity.Relaxing, 17),
            (SiteKind.Mansion, Activity.AtHome, Activity.AtHome, 19),
            (SiteKind.Trailer, Activity.AtHome, Activity.AtHome, 19),
        })
        {
            Site site = Session.Town.First(kind);
            Session.State.Minutes = (Session.State.Day * 1440) + (hour * 60);
            foreach ((Person person, int index) in Session.State.People.Where(person => !person.IsProphet).Take(14).Select((person, index) => (person, index)))
            {
                Strike(person, site.Entrance.Center, Pose.None);
                (person.At, person.Activity) = (site.Id, index < 5 ? staff : guests);
            }

            Viewpoint.Enter(site.Id);
            await Wait(0.8);
            await Dismiss();
            Attention.Close();
            await Shot($"G3-{kind}");
            Viewpoint.Leave();
            foreach (Person person in Session.State.People.Where(person => !person.IsProphet).Take(14))
            {
                person.At = -1;
            }
        }

        Session.State.Minutes = (Session.State.Day * 1440) + (12 * 60);
        foreach ((string name, Vector2 spot) in new (string, Vector2)[] { ("mansions", new(170, 40)), ("trailers", new(53, 153)), ("tents", new(14, 155)), ("south-businesses", new(98, 150)), ("east-streets", new(168, 100)) })
        {
            Attention.Watch(spot);
            await Wait(1.2);
            await Dismiss();
            await Shot($"G4-{name}");
        }

        foreach (Person person in Session.State.People)
        {
            (person.At, person.Activity, person.Path, person.Position, person.Facing) = before[person.Id];
            (person.Pose, person.Seated, person.Partner) = (Pose.None, false, null);
        }

        Session.State.Minutes = minutes;
        Clock.Speed = 1;
        Attention.Watch(0);

        void Strike(Person person, Vector2 spot, Pose pose)
        {
            person.Path.Clear();
            person.Position = spot;
            person.At = square.Id;
            person.Goal = -1;
            person.Mission = 0;
            (person.Pose, person.Seated, person.Partner) = (pose, false, null);
        }
    }

    private void Populate(Site site, Activity activity, int first, int count)
    {
        foreach (Person person in Session.State.People.Skip(first).Take(count))
        {
            person.Path.Clear();
            person.At = site.Id;
            person.Activity = activity;
        }
    }

    // The map is opened with its key, looked at and clicked, which should look there.
    private async Task Map()
    {
        await Tap(Key.N);
        await Wait(0.6);
        MapPanel? map = Find<MapPanel>(GetTree().Root);
        Expect(map is not null, "the map opens with its key");
        await Shot("13b-map");
        await Click(GetViewport().GetScreenTransform() * (GetViewport().GetVisibleRect().Size / 2), MouseButton.Left);
        await Wait(0.6);
        Expect(Find<MapPanel>(GetTree().Root) is null, "a click on the map looks there");
        Expect(Attention.Page is PageKind.Site or PageKind.Person, "and opens what was under it");
        await Shot("13c-from-the-map");
        Attention.Close();
        await Tap(Key.N);
        await Tap(Key.Escape);
        await Wait(0.3);
        Expect(Find<MapPanel>(GetTree().Root) is null && Find<Dialogs>(GetTree().Root) is not { Open: true }, "Escape closes the map and nothing more");
    }

    private async Task Happening()
    {
        Expect(Happenings.Raise(HappeningKind.RivalPreacher), "something can happen");
        await Wait(0.6);
        await Shot("13d-happening");
        await Press("Ignore them");
        Expect(Happenings.Waiting is null, "a happening can be answered");
        Expect(Happenings.Raise(HappeningKind.ShutShelter), "something else can happen");
        await Wait(0.6);
        await Shot("13d2-shelter");
        await Press("Draw the curtains");
        // Answering one books the next, and a chance one could take a follower the tour still needs.
        Session.State.NextHappening = 1e12;
    }

    // Followers are given duties from the panel, one is relieved from their own page, and all are called off.
    private async Task DutyPanel()
    {
        CultState cult = Session.State.Cult;
        cult.ReputationLevel = 5;
        cult.Funds = Math.Max(cult.Funds, 200);
        Session.State.Minutes = (Session.State.Day * 1440) + 600;
        await Page(PageKind.Duties, "13e-duties");
        // Preaching is one of the ways of winning people, which followers may not take up yet.
        Label? sermon = GetTree().Root.FindChildren("*", nameof(Label), true, false).OfType<Label>().FirstOrDefault(label => label.Text == "Street Sermon" && label.IsVisibleInTree());
        Node? scroll = sermon?.GetParent();
        while (scroll is not null and not ScrollContainer)
        {
            scroll = scroll.GetParent();
        }

        Expect(scroll is not null, "preaching is listed among the duties");
        if (scroll is ScrollContainer list && sermon?.GetParent()?.GetParent() is Control card)
        {
            list.EnsureControlVisible(card);
            await Wait(0.4);
            await Shot("13e2-duties-preaching");
        }

        // What was learned first is listed last, so the buttons are found by the duty they stand beside.
        bool Begging(Button button)
            => button.GetParent().GetChildren().OfType<Label>().Any(label => label.Text == "Beg for Change");
        await Press(button => button.Text == "All" && !button.Disabled && Begging(button), "all idle followers");
        Expect(Session.State.Followers.All(person => person.Doing == DutyKind.Beg), "everyone is given the duty");
        Clock.Speed = Clock.Fastest;
        await Wait(5);
        Clock.Speed = 1;
        await Dismiss();
        await Page(PageKind.Duties, "13f-duties-given");
        await Press(button => button.Text.StartsWith("Who (", StringComparison.Ordinal), "who is doing it");
        await Wait(0.4);
        await Shot("13f2-duties-listed");
        Person bound = Session.State.Followers.First();
        Attention.Close();
        Attention.PickPerson(bound.Id);
        Attention.Watch(bound.Id);
        await Wait(0.8);
        await Shot("13g-duty-page");
        await Press(button => button.Text == "None", "None");
        Expect(bound.Doing is null, "somebody can be relieved of a duty");
        await Page(PageKind.Duties, "13h-duties-after");
        await Press(button => button.Text == "+" && Begging(button), "one more");
        Expect(Duties.Doing(DutyKind.Beg).Count == Session.State.Followers.Count(), "an idle follower is added");
        await Press(button => button.Text == "-" && Begging(button), "one fewer");
        Expect(Duties.Idle == 1, "and taken off again");
        await Press("Stop all followers");
        await Wait(0.5);
        await Press("Sure?");
        Expect(Duties.Idle == Session.State.Followers.Count(), "everybody can be called off at once");
        Attention.Close();
        Attention.PickSite(Session.Town.First(SiteKind.TownSquare).Id);
        await Wait(0.6);
        await Shot("13h2-duties-here");
        Attention.Close();
        cult.ReputationLevel = 4;
    }

    private async Task Tooltip()
    {
        Control funds = GetTree().Root.FindChildren("*", nameof(HBoxContainer), true, false).OfType<Control>().First(box => box.TooltipText.StartsWith("Funds", StringComparison.Ordinal));
        Vector2 at = GetViewport().GetScreenTransform() * (funds.GlobalPosition + (funds.Size / 2));
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Wait(1.5);
        Expect(funds.TooltipText.Contains("At midnight", StringComparison.Ordinal), "the funds tell what midnight will bring");
        await Shot("13i-funds-tooltip");
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at + new Vector2(0, 300), GlobalPosition = at + new Vector2(0, 300) });
        await Wait(0.3);
    }

    // A line of news is clicked, and the wheel is turned over the panel it opens.
    private async Task News()
    {
        Attention.Close();
        Feed.Post("Something stirs in the park.", Tone.Omen, site: Session.Town.First(SiteKind.Park).Id);
        await Wait(0.3);
        await Press(button => button.ThemeTypeVariation == "News", "a line of news");
        await Wait(0.8);
        Expect(Attention.Page is PageKind.Person or PageKind.Site, "news takes the player to what it speaks of");
        await Shot("13b-news-followed");
        WorldView world = Find<WorldView>(GetTree().Root)!;
        float across = world.Corners()[0].DistanceTo(world.Corners()[2]);
        Vector2 panel = new(DisplayServer.WindowGetSize().X - 120, 300);
        Hover(panel);
        await Wait(0.2);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Pressed = true, Position = panel });
        await Wait(0.5);
        Expect(Mathf.IsEqualApprox(across, world.Corners()[0].DistanceTo(world.Corners()[2])), "the wheel over a panel leaves the town's zoom alone");
        // A page asked for from under the map brings the map down.
        Attention.Close();
        await Tap(Key.N);
        await Tap(Key.F);
        Expect(Attention.Page == PageKind.Flock && Find<MapPanel>(GetTree().Root) is null, "opening a panel closes the map");
        Hover(new Vector2(500, 360));
    }

    private void Hover(Vector2 at)
    {
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
    }

    // A follower is made to waver and put right again.
    private async Task Faithful()
    {
        Person follower = Session.State.Followers.First();
        Attention.Close();
        double loyalty = follower.Loyalty;
        follower.Loyalty = 20;
        await Page(PageKind.Flock, "13l-wavering");
        Control count = GetTree().Root.FindChildren("*", nameof(HBoxContainer), true, false).OfType<Control>().First(box => box.TooltipText.StartsWith("Followers", StringComparison.Ordinal));
        Vector2 at = GetViewport().GetScreenTransform() * (count.GlobalPosition + (count.Size / 2));
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Wait(1.5);
        Expect(count.TooltipText.Contains("Loyalty at midnight", StringComparison.Ordinal), "the followers tell what midnight will do to loyalty");
        await Shot("13m-loyalty-tooltip");
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at + new Vector2(0, 300), GlobalPosition = at + new Vector2(0, 300) });
        Attention.Close();
        Attention.PickPerson(follower.Id);
        await Wait(0.6);
        await Shot("13n-wavering-follower");
        follower.Loyalty = loyalty;
        Attention.Close();
    }

    // Rain, fog and the market are found on the calendar, looked at, and the time put back.
    private async Task Skies()
    {
        double before = Session.State.Minutes;
        Attention.Close();
        Attention.Watch(Session.Town.First(SiteKind.TownSquare).Center);
        await Under(Sky.Rain, 13, "14c-rain");
        await Under(Sky.Rain, 22, "14d-rain-night");
        await Under(Sky.Fog, 7, "14e-fog");

        int saturday = Enumerable.Range(1, 40).Select(week => (week * 7) + 5).First(day => Weather.At((day * 1440) + 600) != Sky.Rain);
        Session.State.Minutes = (saturday * 1440) + 590;
        // Long enough for people to walk there.
        Clock.Speed = Clock.Fastest;
        await Wait(5);
        Clock.Speed = 1;
        await Dismiss();
        await Wait(5);
        Expect(Almanac.Market, "the market is on");
        await Shot("14f-market");
        Session.State.Minutes = before;
        await Wait(5);
    }

    private async Task Under(Sky sky, int hour, string name)
    {
        double from = Session.State.Minutes;
        double when = Enumerable.Range(1, 2000).Select(day => (double)((((int)(from / 1440) + day) * 1440) + (hour * 60))).First(time => Weather.At(time) == sky);
        Session.State.Minutes = when;
        // The weather eases in.
        await Wait(5);
        await Dismiss();
        Expect(Weather.Now == sky, $"the sky can be {sky.ToString().ToLowerInvariant()}");
        await Shot(name);
    }

    // Closing the window must write the game before it goes. The tour ends here, so what was written
    // is looked for by whoever ran it.
    private async Task CloseWindow()
    {
        Directory.Delete(Path.Combine(folder, "saves"), true);
        GD.Print("Tour: closing the window");
        GetTree().Root.PropagateNotification((int)NotificationWMCloseRequest);
        await Wait(5);
        Expect(false, "closing the window closes the game");
    }

    private async Task Late()
    {
        CultState cult = Session.State.Cult;
        cult.ReputationLevel = 9;
        cult.Funds = 20000;
        cult.Supplies = 200;
        cult.Essence = 80;
        cult.Heat = 55;
        cult.Relics.Add(Relic.BlackCodex);
        cult.DarkLevel = 2;
        cult.SanctumLevel = 3;
        Headquarters.Expand();
        SiteKind[] controlled = [SiteKind.Diner, SiteKind.Hardware, SiteKind.Clinic, SiteKind.TownHall];
        foreach (SiteKind kind in controlled)
        {
            Flock.Join(Session.State.People.First(person => person.Owns == Session.Town.First(kind).Id));
        }

        foreach (Person person in Session.State.People.Where(person => !person.IsProphet && person.Role != Role.Officer && person.Owns < 0).Take(18))
        {
            Flock.Join(person);
        }

        Session.State.Minutes = (Session.State.Day * 1440) + 780;
        await Wait(0.8);
        await Shot("21-patron");
        await Dismiss();
        Attention.Watch(Session.Town.First(SiteKind.Headquarters).Center);
        await Wait(1.5);
        await Shot("22-meeting-house");
        Person raised = Session.State.People.First(person => person.IsFollower && person.Owns < 0);
        raised.Loyalty = 90;
        Attention.Close();
        Attention.PickPerson(raised.Id);
        await Wait(0.6);
        await Shot("23-follower");
        await Press("Cast out");
        await Wait(0.4);
        await Shot("23b-cast-out");
        await Press("Keep them");
        Expect(raised.IsFollower, "nobody is cast out by one click");
        // Once somebody is raised, prospects can be lined up and worked down with no further orders.
        raised.Rank = Rank.Acolyte;
        foreach (Person person in Session.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone).Take(8))
        {
            person.Known = true;
        }

        await Page(PageKind.Prospects, "23c-prospects-list");
        await Press("Add the likeliest");
        Expect(Session.State.Cult.Listed.Count > 0, "the likeliest can be listed");
        await Press($"Send {raised.Name.Split(' ')[0]} down it");
        Expect(raised.Rounds, "an Acolyte works down the list");
        await Wait(0.6);
        await Shot("23d-list");
        Attention.Close();
        Attention.PickPerson(Session.State.Cult.Listed[0]);
        await Wait(0.6);
        await Shot("23e-listed-person");
        Attention.Close();
        Attention.PickPerson(raised.Id);
        await Press("Stop working the list");
        Expect(!raised.Rounds, "the list can be left off");
        Session.State.Cult.Listed.Clear();
        Duties.Stop(raised);
        raised.Rank = Rank.Follower;
        Attention.Close();
        await Page(PageKind.Town, "24-town");
        await Page(PageKind.Spells, "25-dark-arts");
        await Page(PageKind.Missions, "26-late-missions");
        await Page(PageKind.Duties, "26b-late-duties");
        Attention.Close();
        Attention.PickSite(Session.Town.First(SiteKind.Diner).Id);
        await Wait(0.6);
        await Shot("27-business");
        Attention.Close();

        Site bank = Session.Town.First(SiteKind.Bank);
        List<int> fighters = [.. Session.State.People.Where(Flock.Free).Take(10).Select(person => person.Id)];
        foreach (int id in fighters)
        {
            Session.State.People[id].Position = bank.Entrance.Center;
            Session.State.People[id].Path.Clear();
        }

        Battlefield.Start(0, bank.Id, fighters, 5, 2);
        Attention.Watch(bank.Entrance.Center + new Vector2(0, 3));
        await Wait(2);
        await Shot("28-battle");
        Sorcery.Cast(SpellKind.Hex);
        await Wait(0.3);
        await Shot("29-spells-in-battle");
        await Wait(5);
        await Dismiss();
    }

    // The town's pixels keep step with the window, and a panel opened under a still pointer hides the town's name plates.
    private async Task Resize()
    {
        WorldView world = Find<WorldView>(GetTree().Root)!;
        Attention.Close();
        Attention.Watch(Session.Town.First(SiteKind.Diner).Center);
        await Wait(0.8);
        float Across() => world.Corners()[0].DistanceTo(world.Corners()[2]);
        float before = Across();
        Vector2I size = GetWindow().Size;
        GetWindow().Size = size * 2;
        await Wait(0.8);
        Expect(Mathf.Abs(Across() - before) < before * 0.1f, "the town keeps its scale when the window grows");
        GetWindow().Size = size;
        await Wait(0.8);
        Expect(Mathf.Abs(Across() - before) < before * 0.1f, "and when it shrinks again");

        Attention.Watch(Session.Town.First(SiteKind.Diner).Center);
        Hover(new Vector2(size.X - 160, size.Y / 2));
        await Wait(0.6);
        Attention.Toggle(PageKind.Flock);
        await Wait(0.8);
        await Shot("29b-panel-under-pointer");
        Attention.Close();
        Hover(new Vector2(500, 360));
    }

    private async Task Ending()
    {
        CultState cult = Session.State.Cult;
        cult.ReputationLevel = 12;
        cult.Funds = 20000;
        cult.Supplies = 200;
        cult.Billboards.UnionWith(Session.Town.AllOf(SiteKind.Billboard).Select(site => site.Id));
        cult.Campaign = Campaign.Hope;
        cult.SanctumLevel = 5;
        Headquarters.Expand();
        await Wait(1);
        await Dismiss();
        Attention.Watch(Session.Town.First(SiteKind.Billboard).Center);
        await Wait(1.5);
        await Shot("30-billboard");
        Attention.Watch(Session.Town.First(SiteKind.Headquarters).Center);
        await Wait(1.5);
        await Shot("31-temple");
        await Page(PageKind.Town, "32-town-late");
        Attention.Close();
        await Restyle();
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = true });
        await Wait(0.6);
        await Shot("33-pause");
        await Tap(Key.Escape);
        Expect(Find<Dialogs>(GetTree().Root) is { Open: false }, "Escape closes the pause menu");
        await Tap(Key.Escape);
        await Wait(0.4);
        Expect(Find<Dialogs>(GetTree().Root) is { Open: true }, "Escape opens it again");
        await Press("Settings");
        await Wait(0.6);
        Expect(Find<PreferencesPanel>(GetTree().Root) is not null, "the settings open from the pause menu");
        await Shot("33b-settings");
        await Press("Done");
        Expect(Find<PreferencesPanel>(GetTree().Root) is null, "the settings close");
        Expect(Find<Dialogs>(GetTree().Root) is { Open: true }, "the pause menu comes back after them");
        await Wait(0.6);
        int reached = Session.State.Cult.ReputationLevel;
        await Press("Save and return to main menu");
        await Wait(1);
        await Shot("34-menu-again");
        await Press("Load");
        await Wait(0.5);
        await Shot("34b-load");
        Expect(Find<LoadPanel>(GetTree().Root) is not null, "the saved cults are listed");
        await Press("Back");
        await Wait(0.3);
        Expect(Find<LoadPanel>(GetTree().Root) is null, "the list closes");
        await Press("Continue");
        await Wait(1.5);
        await Dismiss();
        Expect(Find<GameView>(GetTree().Root) is not null && Session.State.Cult.ReputationLevel == reached, "the saved game continues from the menu");
        Expect(Session.State.Identity.Name == "Daughters of the Deep", "the saved game keeps the cult's name");
        await Shot("35-continued");
        // The last level of the town is filled, to see the notice of the next one.
        Session.State.Cult.ReputationLevel = 12;
        Session.State.Cult.DarkLevel = 4;
        Session.State.Cult.Reputation = 2000;
        await Wait(1.5);
        Expect(Session.State.Level == 13 && !Session.State.Finished, "taking the town is the next level of the climb");
        await Shot("36-town-taken");
        await Dismiss();
        await Page(PageKind.World, "37-world");
    }

    // Runs the game fast until something has happened, closing any dialog that would hold time.
    private async Task Until(Func<bool> met)
    {
        for (int i = 0; i < 200 && !met(); i++)
        {
            Clock.Speed = Clock.Fastest;
            await Wait(0.25);
            if (i % 8 == 7 && !met())
            {
                await Dismiss();
            }
        }

        Clock.Speed = 1;
        Expect(met(), "the game moved on");
    }

    // The panel buttons are the large icon buttons along the bottom.
    private int VisibleTabs()
        => GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>()
            .Count(button => button.IsVisibleInTree() && button.Icon is not null && button.CustomMinimumSize.X is >= 48 and < 60);

    private async Task Tap(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        await Wait(0.1);
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
        await Wait(0.2);
    }

    private async Task Wait(double seconds)
        => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private async Task Shot(string name)
    {
        await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw);
        GetViewport().GetTexture().GetImage().SavePng(Path.Combine(folder, $"{name}.png"));
        GD.Print($"Tour: {name}");
    }

    private async Task Page(PageKind page, string name)
    {
        Attention.Close();
        Attention.Toggle(page);
        await Wait(0.6);
        await Shot(name);
    }

    private async Task Wheel(MouseButton button, int times)
    {
        Vector2 over = new(500, 360);
        Input.WarpMouse(over);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = over, GlobalPosition = over });
        await Wait(0.1);
        for (int i = 0; i < times; i++)
        {
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = over });
            await Wait(0.15);
        }

        await Wait(0.8);
    }

    // Real mouse events, so the way clicks reach the world and the interface is checked too.
    private async Task CheckClicks()
    {
        Vector2 middle = DisplayServer.WindowGetSize() / 2;
        Attention.Watch(0);
        await Wait(0.5);
        await Click(middle - new Vector2(0, 22), MouseButton.Left);
        Expect(Attention.Page == PageKind.Person && Attention.Person == 0, "clicking the prophet shows who they are");

        Attention.Close();
        await Click(middle + new Vector2(-200, 140), MouseButton.Right);
        Expect(Session.State.Prophet.IsMoving, "right-clicking the ground walks the prophet");
        await Shot("03b-walking");

        Attention.Watch(Session.Town.First(SiteKind.Diner).Center);
        await Wait(0.5);
        Hover(middle);
        await Wait(0.5);
        await Shot("03c-hover");
        // At the edge of the window the name must turn back inward.
        Attention.Watch(Session.Town.First(SiteKind.Park).Center);
        await Wait(0.5);
        Hover(new Vector2(DisplayServer.WindowGetSize().X - 6, DisplayServer.WindowGetSize().Y / 2));
        await Wait(0.5);
        await Shot("03d-hover-edge");
        Attention.Watch(Session.Town.First(SiteKind.Diner).Center);
        await Wait(0.5);
        await Click(middle, MouseButton.Left);
        Expect(Attention.Site == Session.Town.First(SiteKind.Diner).Id, "clicking a building shows it");
        Attention.Close();
        // The prophet is stopped again, so the errands that follow start from rest.
        Session.State.Prophet.Path.Clear();
        Attention.Watch(0);
    }

    private async Task Press(string text)
        => await Press(button => button.Text.StartsWith(text, StringComparison.Ordinal), text);

    private async Task PressNamed(string name)
        => await Press(button => button.Name == name, name);

    private Button? Showing(Func<Button, bool> wanted)
        => GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>().FirstOrDefault(button => !button.IsQueuedForDeletion() && wanted(button) && button.IsVisibleInTree());

    private async Task Press(Func<Button, bool> wanted, string what)
    {
        await Wait(0.3);
        Button? button = Showing(wanted);
        Expect(button is { Disabled: false }, $"\"{what}\" can be pressed");
        if (button is null)
        {
            return;
        }

        // A button further down a long panel is brought into sight first, as a player would scroll to it.
        for (Node? parent = button.GetParent(); parent is not null; parent = parent.GetParent())
        {
            if (parent is ScrollContainer scroll)
            {
                scroll.EnsureControlVisible(button);
                await Wait(0.2);
                // A panel may have been laid out again meanwhile.
                button = Showing(wanted) ?? button;
                break;
            }
        }

        await Click(GetViewport().GetScreenTransform() * (button.GlobalPosition + (button.Size / 2)), MouseButton.Left);
    }

    private async Task Click(Vector2 at, MouseButton button)
    {
        Input.WarpMouse(at);
        Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
        await Wait(0.1);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = at, GlobalPosition = at });
        await Wait(0.05);
        Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = false, Position = at, GlobalPosition = at });
        await Wait(0.3);
    }

    private void Expect(bool met, string what)
        => GD.Print($"Tour: {(met ? "ok" : "FAILED")}: {what}");

    private async Task Dismiss()
    {
        for (int i = 0; i < 12; i++)
        {
            await Wait(0.1);
            Dialogs? dialogs = Find<Dialogs>(GetTree().Root);
            if (dialogs is not { Open: true })
            {
                return;
            }

            dialogs.FindChildren("*", nameof(Button), true, false).OfType<Button>().FirstOrDefault(button => !button.IsQueuedForDeletion())?.EmitSignal(BaseButton.SignalName.Pressed);
        }
    }

    private T? Find<T>(Node from)
        where T : Node
        => from as T ?? from.GetChildren().Select(Find<T>).FirstOrDefault(found => found is not null);
}
#endif
