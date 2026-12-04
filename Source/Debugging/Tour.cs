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

    /// <summary>Gets what the player looks at.</summary>
    [Inject]
    public required IAttention Attention { get; init; }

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

    /// <summary>Gets the game scene.</summary>
    [Inject(SceneKeys.Game)]
    public required ISceneAsset GameScene { get; init; }

    /// <inheritdoc />
    public override async void _Ready()
    {
        Directory.CreateDirectory(folder);
        await Wait(1);
        await Shot("01-menu");
        Session.New(1234);
        await GameScene.Open();
        await Wait(1.5);
        await Shot("02-welcome");
        await Dismiss();
        await Wait(1);
        await Shot("03-start");
        await CheckClicks();

        await Page(PageKind.Missions, "04-missions");
        Board.Launch(MissionKind.Pamphlets, Session.Town.First(SiteKind.TownSquare).Id, -1, [0]);
        Attention.Close();
        Clock.Speed = 8;
        await Wait(8);
        await Dismiss();
        await Shot("05-pamphlets");
        Clock.Speed = 1;
        await Page(PageKind.Sanctum, "06-sanctum");
        await Page(PageKind.Town, "07-town");
        Attention.Close();
        Attention.PickSite(Session.Town.First(SiteKind.Diner).Id);
        await Wait(0.6);
        await Shot("08-site");
        Attention.PickPerson(5);
        Attention.Watch(5);
        await Wait(0.6);
        await Shot("09-person");
        Attention.Prepare(MissionKind.Pamphlets, Session.Town.First(SiteKind.Diner).Id, -1, [0]);
        await Wait(0.6);
        await Shot("10-plan");
        Attention.Close();

        Attention.Watch(Session.Town.First(SiteKind.TownSquare).Center);
        await Wheel(MouseButton.WheelDown, 3);
        await Shot("11-wide");
        await Wheel(MouseButton.WheelUp, 5);
        await Shot("12-close");
        await Wheel(MouseButton.WheelDown, 2);

        Session.State.Minutes = (Session.State.Day * 1440) - 100;
        await Wait(0.8);
        await Dismiss();
        await Shot("13-night");
        await Wheel(MouseButton.WheelDown, 3);
        await Shot("13-night-wide");
        await Wheel(MouseButton.WheelUp, 3);

        CultState cult = Session.State.Cult;
        cult.Stage = 14;
        cult.Money = 20000;
        cult.Supplies = 80;
        cult.Essence = 60;
        cult.Heat = 55;
        cult.Relics.Add(Relic.BlackCodex);
        cult.SanctumLevel = 2;
        Headquarters.Expand();
        foreach (Person person in Session.State.People.Where(person => !person.IsProphet && person.Role != Role.Officer).Take(24))
        {
            Flock.Sway(person, 500);
        }

        Session.State.Minutes = (Session.State.Day * 1440) + 780;
        await Wait(0.8);
        await Shot("13-patron");
        await Dismiss();
        Attention.Watch(Session.Town.First(SiteKind.Headquarters).Center);
        await Wait(1.5);
        await Shot("14-sanctum-grown");
        await Page(PageKind.Flock, "15-flock");
        await Page(PageKind.Spells, "16-spells");
        await Page(PageKind.Missions, "17-late-missions");
        await Page(PageKind.Journal, "18-journal");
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
        await Shot("19-battle");
        Sorcery.Cast(SpellKind.Hex);
        Sorcery.Cast(SpellKind.Shade);
        await Wait(0.3);
        await Shot("20-spells-in-battle");
        await Wait(4);
        await Dismiss();

        cult.Stage = 19;
        cult.Billboards.UnionWith(Session.Town.AllOf(SiteKind.Billboard).Select(site => site.Id));
        cult.Campaign = Campaign.Hope;
        cult.SanctumLevel = 3;
        Headquarters.Expand();
        await Wait(1);
        await Dismiss();
        Attention.Watch(Session.Town.First(SiteKind.Billboard).Center);
        await Wait(1.5);
        await Shot("21-billboard");
        Attention.Watch(Session.Town.First(SiteKind.Headquarters).Center);
        await Wait(1.5);
        await Shot("22-temple");
        await Page(PageKind.Town, "23-town-late");
        Attention.Close();
        Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.Escape, Keycode = Key.Escape, Pressed = true });
        await Wait(0.6);
        await Shot("24-pause");
        int stage = Session.State.Cult.Stage;
        await Press("Save and return to main menu");
        await Wait(1);
        await Shot("25-menu-again");
        await Press("Continue");
        await Wait(1.5);
        await Dismiss();
        Expect(Find<GameView>(GetTree().Root) is not null && Session.State.Cult.Stage == stage, "the saved game continues from the menu");
        await Shot("26-continued");
        GetTree().Quit();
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
        for (int i = 0; i < times; i++)
        {
            Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = button, Pressed = true, Position = new Vector2(500, 360) });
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
        Expect(Attention.Page == PageKind.Person && Attention.Person == 0, "clicking the prophet shows him");

        Attention.Close();
        await Click(middle + new Vector2(-200, 140), MouseButton.Right);
        Expect(Session.State.Prophet.IsMoving, "right-clicking the ground walks the prophet");

        Button tab = GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(button => button.TooltipText == "Missions (M)");
        await Click(GetViewport().GetScreenTransform() * (tab.GlobalPosition + (tab.Size / 2)), MouseButton.Left);
        Expect(Attention.Page == PageKind.Missions, "the missions button opens its page");
        Attention.Close();

        Attention.Watch(Session.Town.First(SiteKind.Diner).Center);
        await Wait(0.5);
        await Click(middle, MouseButton.Left);
        Expect(Attention.Site == Session.Town.First(SiteKind.Diner).Id, "clicking a building shows it");
        Attention.Close();
        Attention.Watch(0);
    }

    private async Task Press(string text)
    {
        Button button = GetTree().Root.FindChildren("*", nameof(Button), true, false).OfType<Button>().First(button => button.Text == text && button.IsVisibleInTree());
        Expect(!button.Disabled, $"\"{text}\" can be pressed");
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
