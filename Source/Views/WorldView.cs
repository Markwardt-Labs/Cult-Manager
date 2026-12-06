namespace Markwardt.CultManager;

/// <summary>
/// The pixel-art world, the town or the inside of one of its buildings: rendered into its own viewport at a
/// whole-number zoom and the window's resolution, with the camera and the clicks upon it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class WorldView : TextureRect
{
    private readonly float panSpeed = 360f;
    // The country drawn past the town, and the most of the world a window may show at once, which keeps within it.
    private readonly int margin = 96;
    private readonly Vector2 widest = new(2560, 1440);
    private readonly float ceiling = 125f;
    private readonly float covered = 348f;
    private SubViewport world = null!;
    private Camera2D camera = null!;
    private CanvasModulate tint = null!;
    private SceneryView scenery = null!;
    private CeremonyView ceremonial = null!;
    private ActorsView actors = null!;
    private TrafficView traffic = null!;
    private OverlayView overlay = null!;
    private WeatherView weather = null!;
    private PuddlesView puddles = null!;
    private Pigeons pigeons = null!;
    private Vector2 focus;
    // The pixels of the art that are shown.
    private Vector2I view;
    private Vector2I lastWindow;
    private int zoom;
    private float closeness = 1;
    private bool dragging;
    private Node2D town = null!;
    private CanvasLayer air = null!;
    private CanvasLayer backdrop = null!;
    private ColorRect dark = null!;
    private ColorRect veil = null!;
    private InteriorView room = null!;
    private int shown = -1;
    private int shownSanctum;
    private int shownRooms;
    private readonly Dictionary<int, Task> warming = [];
    private (int Level, int Rooms) warmedHome = (-1, -1);
    private int warmedHover = -1;
    private double warmClock;
    private int lamplit = -1;
    private float lamps;
    private int roomZoom = 1;
    private Vector2 roomPan;
    private (int Building, Vector2 At) clicked = (-1, default);
    private (int Person, Vector2 At) clickedPerson = (-1, default);

    /// <summary>Gets what everybody is kept at.</summary>
    [Inject]
    public required IDuties Duties { get; init; }

    /// <summary>Gets the assets.</summary>
    [Inject]
    public required IShelf Shelf { get; init; }

    /// <summary>Gets how outlines on the ground are cut.</summary>
    [Inject]
    public required IFootprintOutline Footprints { get; init; }

    /// <summary>Gets the pictures in the cult's colours.</summary>
    [Inject]
    public required ILivery Livery { get; init; }

    /// <summary>Gets how the player likes things to look.</summary>
    [Inject]
    public required IPreferenceStore Preferences { get; init; }

    /// <summary>Gets what people have on.</summary>
    [Inject]
    public required IWardrobe Wardrobe { get; init; }

    /// <summary>Gets the choices of colour.</summary>
    [Inject]
    public required IIdentityCatalog Identities { get; init; }

    /// <summary>Gets the game.</summary>
    [Inject]
    public required IGameSession Session { get; init; }

    /// <summary>Gets the projection.</summary>
    [Inject]
    public required IIsometricProjection Projection { get; init; }

    /// <summary>Gets where water ends.</summary>
    [Inject]
    public required IShoreline Shoreline { get; init; }

    /// <summary>Gets who is in view.</summary>
    [Inject]
    public required ICrowds Crowds { get; init; }

    /// <summary>Gets the fights.</summary>
    [Inject]
    public required IBattlefield Battlefield { get; init; }

    /// <summary>Gets the traffic.</summary>
    [Inject]
    public required IRoadway Roadway { get; init; }

    /// <summary>Gets what the player is looking at.</summary>
    [Inject]
    public required IAttention Attention { get; init; }

    /// <summary>Gets the sights asked for.</summary>
    [Inject]
    public required ISignals Signals { get; init; }

    /// <summary>Gets the light of the day.</summary>
    [Inject]
    public required IDayLight Light { get; init; }

    /// <summary>Gets which buildings have their lights on.</summary>
    [Inject]
    public required IBuildingLights Lights { get; init; }

    /// <summary>Gets what the cult has paid for.</summary>
    [Inject]
    public required IPublicWorks PublicWorks { get; init; }

    /// <summary>Gets the spells.</summary>
    [Inject]
    public required ISorcery Sorcery { get; init; }

    /// <summary>Gets movement.</summary>
    [Inject]
    public required ITownLife Life { get; init; }

    /// <summary>Gets the followers.</summary>
    [Inject]
    public required IFlock Flock { get; init; }

    /// <summary>Gets the cult's home.</summary>
    [Inject]
    public required IHeadquarters Headquarters { get; init; }

    /// <summary>Gets what is known of people.</summary>
    [Inject]
    public required IRecruiting Recruiting { get; init; }

    /// <summary>Gets the passing of time, which is held while something covers the game.</summary>
    [Inject]
    public required ISimulation Simulation { get; init; }

    /// <summary>Gets the sky.</summary>
    [Inject]
    public required IWeather Weather { get; init; }

    /// <summary>Gets the calendar.</summary>
    [Inject]
    public required IAlmanac Almanac { get; init; }

    /// <summary>Gets where the player is looking from.</summary>
    [Inject]
    public required IViewpoint Viewpoint { get; init; }

    /// <summary>Gets who is in which building.</summary>
    [Inject]
    public required IInteriors Interiors { get; init; }

    /// <summary>Gets where the people of a building are.</summary>
    [Inject]
    public required IRoomStage Stage { get; init; }

    /// <summary>Gets the clock, whose speed indoor walking follows.</summary>
    [Inject]
    public required IGameClock Clock { get; init; }

    /// <summary>Gets where something is being observed.</summary>
    [Inject]
    public required ICeremonies Ceremonies { get; init; }

    /// <summary>Gets what is drawn over what indoors.</summary>
    [Inject]
    public required IDepthOrder Depths { get; init; }

    /// <summary>Gets where people stand and sit.</summary>
    [Inject]
    public required ISpots Spots { get; init; }

    /// <summary>Gets how the view keeps with whoever is followed.</summary>
    [Inject]
    public required ITracking Tracking { get; init; }

    /// <inheritdoc />
    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        // Everything is reckoned in pixels of the art but drawn at the window's, so that movement can be finer than
        // the art. The engine's own snapping would round it back, and so would that of controls.
        world = new SubViewport { Disable3D = true, GuiDisableInput = true, Size2DOverrideStretch = true, GuiSnapControlsToPixels = false, CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(world);
        Texture = world.GetTexture();
        tint = new CanvasModulate();
        world.AddChild(tint);
        // Behind the canvas, so that the tint of the day leaves it alone.
        backdrop = new CanvasLayer { Layer = -1, Visible = false };
        world.AddChild(backdrop);
        dark = new ColorRect { Color = new Color(0.07f, 0.05f, 0.08f), MouseFilter = MouseFilterEnum.Ignore };
        backdrop.AddChild(dark);
        town = new Node2D { Name = "Town" };
        world.AddChild(town);
        Node2D ground = new() { Name = "Ground" };
        town.AddChild(ground);
        Node2D floor = new() { Name = "Floor" };
        town.AddChild(floor);
        // Woods too far out for anybody to pass behind, drawn once under everything that moves.
        Node2D far = new() { Name = "Far" };
        town.AddChild(far);
        Node2D entities = new() { Name = "Entities", YSortEnabled = true };
        town.AddChild(entities);

        TownMap map = Session.Town;
        for (int y = -margin; y < map.Height + margin; y += 16)
        {
            for (int x = -margin; x < map.Width + margin; x += 16)
            {
                ground.AddChild(new GroundView(Shelf.Get<Texture2D>(TextureKeys.Ground), Shelf.Get<Texture2D>(TextureKeys.Decals), map.Quarters.Count > 0 ? Shelf.Get<Texture2D>(TextureKeys.Grime) : null, map, map.Streets, Projection, new Rect2I(x, y, 16, 16)));
            }
        }

        ground.AddChild(new WaterView(Shelf.Get<Texture2D>(TextureKeys.Shore), map, Shoreline, Projection));
        puddles = new PuddlesView(map, new Puddles(), Projection) { Modulate = Colors.Transparent };
        ground.AddChild(puddles);
        pigeons = new Pigeons(Session, Projection, Crowds);
        floor.AddChild(pigeons);
        Livery.Dress(Session.State.Identity);
        scenery = new SceneryView(Shelf, Session, Projection, floor, entities, Livery, Lights, Almanac);
        if (map.Quarters.Count == 0)
        {
            _ = new Outskirts(map, map.Streets, Session.State.Seed, margin, Projection, scenery, far);
        }

        actors = new ActorsView(Shelf, Session, Projection, Crowds, Battlefield, entities, Livery, Wardrobe, Tracking);
        traffic = new TrafficView(Shelf, Projection, Roadway, Battlefield, map, map.Streets, floor, entities, Tracking);
        overlay = new OverlayView(Shelf, Session, Projection, Battlefield, Attention, Signals, Crowds, Recruiting, actors, Livery, Identities, new GroundMarksView(Shelf, Projection, Footprints, entities), Sorcery, PublicWorks, Tracking);
        // Under the marks of the interface but over whatever stands.
        Node2D rising = new() { Name = "Rising" };
        town.AddChild(rising);
        ceremonial = new CeremonyView(Ceremonies, Session, Spots, Projection, Livery, floor, entities, rising);
        town.AddChild(overlay);
        room = new InteriorView(Shelf, Livery, Session, Attention, Signals, overlay.Standing, Interiors, Stage, Viewpoint, Wardrobe, Ceremonies, Depths, Tracking, Preferences, world);
        // A layer of its own keeps the weather still as the camera moves.
        air = new CanvasLayer();
        world.AddChild(air);
        weather = new WeatherView(Weather.Now);
        air.AddChild(weather);
        CanvasLayer front = new() { Layer = 5 };
        world.AddChild(front);
        veil = new ColorRect { Color = new Color(0, 0, 0, 0), MouseFilter = MouseFilterEnum.Ignore };
        front.AddChild(veil);
        camera = new Camera2D();
        world.AddChild(camera);
        camera.MakeCurrent();

        zoom = Clamped(Fitting(GetWindow().Size));
        Tracking.Rest();
        focus = Within(Projection.ToScreen(Session.State.Prophet.Position));
        Viewpoint.Reset();
        Attention.Looked += Look;
        Attention.Homed += GoHome;
        Battlefield.Began += Watch;
        Headquarters.Rebuilt += Moved;
        Layout();
        Roadway.Update(0);
        // A game saved in the middle of a fight opens looking at it.
        if (Battlefield.Current is Skirmish fight)
        {
            Watch(fight);
        }
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Attention.Looked -= Look;
        Attention.Homed -= GoHome;
        Battlefield.Began -= Watch;
        Headquarters.Rebuilt -= Moved;
        room.Close();
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (GetWindow().Size != lastWindow)
        {
            // The pixels keep step with the interface, and with what the wheel chose.
            zoom = Clamped((int)MathF.Round(closeness * Fitting(GetWindow().Size)));
            roomZoom = FittingRoom();
            Layout();
        }

        Viewpoint.Update();
        Warm(delta);
        if (Viewpoint.Inside != shown || (shown >= 0 && (Session.State.Cult.SanctumLevel != shownSanctum || Session.State.Cult.Upgrades.Count != shownRooms)))
        {
            Switch();
        }

        veil.Color = veil.Color with { A = Math.Max(0, veil.Color.A - ((float)delta * 4f)) };
        Pan((float)delta);

        GameState state = Session.State;
        if (shown >= 0)
        {
            focus = Within(focus);
            Indoors(delta);
            return;
        }

        Color daylight = Light.Tint(state.Clock);
        weather.Update(delta, Weather.Now, daylight);
        Color light = weather.Shade(daylight);
        weather.Plain = Preferences.Current.PlainWeather;
        puddles.Modulate = Colors.White with { A = Preferences.Current.PlainWeather ? 0f : weather.Wet };
        tint.Color = light;
        float darkness = Math.Max(Light.Darkness(state.Clock), weather.Gloom * 0.5f);
        scenery.Update(darkness, light, delta);
        // Marks are there to find people by, so the night does not dim them.
        overlay.SelfModulate = new Color(1f / Math.Max(light.R, 0.25f), 1f / Math.Max(light.G, 0.25f), 1f / Math.Max(light.B, 0.25f));
        actors.Update(delta, Weather.Now);
        pigeons.Update(delta, weather.Wet < 0.05f && darkness < 0.35f && !Preferences.Current.PlainWeather);
        // Only once everybody has been moved on, or the view would be a frame behind whoever it follows.
        Track(delta);
        ceremonial.Update(delta, light);
        // Lamps, lit windows and headlights come on in rain and fog as well as after dark.
        traffic.Update(delta, light, darkness);
        List<Vector2> keepSeen = [];
        if (Crowds.Visible(state.Prophet))
        {
            keepSeen.Add(actors.Feet(state.Prophet));
        }

        if (Attention.Person > 0 && Crowds.Visible(state.People[Attention.Person]))
        {
            keepSeen.Add(actors.Feet(state.People[Attention.Person]));
        }

        // Nor may anything stand in the way of the building picked, or the one whoever is picked is inside.
        Person? picked = Attention.Person >= 0 ? state.People[Attention.Person] : null;
        int seen = picked is null ? Attention.Site : picked.At >= 0 && !Crowds.Visible(picked) ? picked.At : -1;
        scenery.Reveal(keepSeen, seen);
        overlay.Pointer = ToWorld(GetViewport().GetMousePosition());
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // Caught before the interface, since the page the first click opened may now lie under the pointer.
        if (@event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } press)
        {
            return;
        }

        if (press.DoubleClick && shown < 0 && !Simulation.Held && clicked.Building >= 0 && press.Position.DistanceTo(clicked.At) < 8 && Interiors.Enterable(clicked.Building))
        {
            Enter(clicked.Building);
            // A mission being planned is not thrown away for a look inside.
            if (Attention.Page != PageKind.Plan)
            {
                Attention.Close();
            }

            Signals.Play(Cue.Click);
            GetViewport().SetInputAsHandled();
        }
        else if (press.DoubleClick && clickedPerson.Person >= 0 && press.Position.DistanceTo(clickedPerson.At) < 8 && Attention.Aiming is null)
        {
            Attention.Watch(clickedPerson.Person);
            Signals.Play(Cue.Click);
            GetViewport().SetInputAsHandled();
        }

        (clicked, clickedPerson) = ((-1, default), (-1, default));
    }

    /// <inheritdoc />
    public override void _UnhandledInput(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp } when !Covered():
                Zoom(1);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown } when !Covered():
                Zoom(-1);
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Middle } middle:
                dragging = middle.Pressed;
                break;
            case InputEventMouseMotion motion when dragging:
                Slide(-motion.Relative * Stretch() / Closeness());
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } left when shown >= 0:
                // The person behind this click, in case another follows it.
                clickedPerson = (room.Pick(ToWorld(left.Position)), left.Position);
                ClickIndoors(ToWorld(left.Position));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } left:
                // The building behind this click, in case another follows it.
                clicked = (Attention.Aiming is null ? Behind(ToWorld(left.Position)) : -1, left.Position);
                clickedPerson = (Under(ToWorld(left.Position)).Person, left.Position);
                Click(ToWorld(left.Position));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } when shown >= 0:
                if (Attention.Aiming is null)
                {
                    Signals.Say("Leave the building first.");
                }

                Attention.Aim(null);
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } right:
                Order(ToWorld(right.Position));
                break;
            default:
                break;
        }
    }

    // The building a point leads into: the one drawn there, or the one whose door somebody there is waiting at.
    private int Behind(Vector2 point)
    {
        (int person, int site) = Under(point);
        if (person >= 0)
        {
            return Interiors.Containing(Session.State.People[person]);
        }

        return Interiors.Enterable(site) ? site : -1;
    }

    private void ClickIndoors(Vector2 point)
    {
        if (Attention.Aiming is not null)
        {
            Signals.Play(Cue.Failure);
            Signals.Say("Step outside to cast that.");
            return;
        }

        int person = room.Pick(point);
        if (person >= 0)
        {
            Signals.Play(Cue.Click);
            Attention.PickPerson(person);
        }
        else if (room.Stairs(point) is int way and not 0)
        {
            if (Viewpoint.Climb(way))
            {
                Signals.Play(Cue.Click);
            }
        }
        else if (Attention.Page != PageKind.Plan)
        {
            Attention.Close();
        }
    }

    // Takes down one view and puts up the other.
    private void Switch()
    {
        shown = Viewpoint.Inside;
        Tracking.Rest();
        shownSanctum = Session.State.Cult.SanctumLevel;
        shownRooms = Session.State.Cult.Upgrades.Count;
        dragging = false;
        roomPan = Vector2.Zero;
        town.Visible = shown < 0;
        air.Visible = shown < 0;
        backdrop.Visible = shown >= 0;
        room.Visible = shown >= 0;
        (overlay.HoveredPerson, overlay.HoveredSite) = (-1, -1);
        lamplit = -1;
        if (shown >= 0)
        {
            room.Open(shown, Viewpoint.Arriving);
            roomZoom = FittingRoom();
            // Home too large to be seen whole opens on the cult's own room.
            BuildingPlan plan = Interiors.Plan(shown);
            if (plan.Seat && !Whole())
            {
                roomPan = room.Middle(plan.Heart) - room.Extent.GetCenter();
            }
            // The town's camera waits at the building, to be there on the way out.
            focus = Projection.ToScreen(Session.Town.Sites[shown].Center);
        }
        else if (Viewpoint.Following >= 0)
        {
            focus = Projection.ToScreen(Session.State.People[Viewpoint.Following].Position);
        }

        veil.Color = Colors.Black;
        Layout();
    }

    private void Indoors(double delta)
    {
        // Daylight comes in at the windows, and whatever lamps are lit take over as it fails.
        Site inside = Session.Town.Sites[shown];
        float want = Lights.IsLit(inside) ? 1f : 0f;
        lamps = lamplit == shown ? Mathf.MoveToward(lamps, want, (float)delta * 0.8f) : want;
        lamplit = shown;
        bool partying = Lights.Partying(inside);
        Color lamplight = partying ? new Color(0.66f, 0.6f, 0.82f) : new Color(0.94f, 0.84f, 0.7f);
        tint.Color = Light.Tint(Session.State.Clock).Lerp(Colors.White, 0.4f).Lerp(lamplight, lamps * Light.Darkness(Session.State.Clock));
        room.Party(partying && lamps > 0.5f, tint.Color);
        room.Update(delta, Simulation.Held ? 0 : delta * Math.Min(Clock.Speed, 3));
        // Where the whole floor does not fit the window, the view goes along with whoever is followed.
        if (Viewpoint.Following >= 0 && !Whole() && room.Ground(Viewpoint.Following) is Vector2 ground)
        {
            Vector2 middle = room.Extent.GetCenter();
            roomPan = Tracking.Follow(Viewpoint.Following, middle + roomPan, ground, delta) - middle;
        }
        else
        {
            Tracking.Rest();
        }

        // While a page covers the right, the room is centred in what is left of the window.
        Vector2 aside = Attention.Page == PageKind.None ? Vector2.Zero : new Vector2(covered / 2, 0) * Stretch() / roomZoom;
        // A tall building stands a little lower, out from under the ways out at the top.
        float top = (lastWindow.Y - (room.Extent.Size.Y * roomZoom)) / 2f;
        Vector2 below = new(0, Math.Clamp((ceiling * Stretch().Y) - top, 0, Math.Max(0, top)) / roomZoom);
        // Rounded apart, so that the view steps exactly when whoever it follows does.
        camera.Position = Tracking.Snap(room.Extent.GetCenter() + roomPan) + Tracking.Snap(aside - below);
    }

    private void Track(double delta)
    {
        if (Viewpoint.Following >= 0)
        {
            focus = Tracking.Follow(Viewpoint.Following, focus, Within(actors.Ground(Session.State.People[Viewpoint.Following])), delta);
        }
        else
        {
            Tracking.Rest();
            focus = Within(focus);
        }

        camera.Position = Tracking.Snap(focus);
    }

    // Moving the view by hand leaves off following.
    private void Slide(Vector2 by)
    {
        Viewpoint.Release();
        if (shown >= 0)
        {
            Vector2 half = room.Extent.Size / 2f;
            roomPan = (roomPan + by).Clamp(-half, half);
        }
        else
        {
            focus += by;
        }
    }

    /// <summary>
    /// Marks what is under the pointer, so that it can be seen to be clickable, and names it.
    /// </summary>
    /// <param name="pointer">The pointer in the interface's coordinates, or null while it is over the interface.</param>
    /// <returns>The name, or nothing.</returns>
    public string Point(Vector2? pointer)
    {
        if (shown >= 0)
        {
            room.HoveredPerson = pointer is Vector2 within ? room.Pick(ToWorld(within)) : -1;
            if (room.HoveredPerson >= 0)
            {
                return Describe(Session.State.People[room.HoveredPerson]);
            }

            return (pointer is Vector2 over ? room.Stairs(ToWorld(over)) : 0) switch
            {
                > 0 => "Stairs up (click)",
                < 0 => "Stairs down (click)",
                _ => string.Empty,
            };
        }

        (overlay.HoveredPerson, overlay.HoveredSite) = pointer is Vector2 at ? Under(ToWorld(at)) : (-1, -1);
        if (overlay.HoveredPerson >= 0)
        {
            return Describe(Session.State.People[overlay.HoveredPerson]);
        }

        if (overlay.HoveredSite < 0)
        {
            return string.Empty;
        }

        string name = Headquarters.NameOf(Session.Town.Sites[overlay.HoveredSite]);
        return Interiors.Enterable(overlay.HoveredSite) ? $"{name} (double click to look inside)" : name;
    }

    /// <summary>
    /// Gets what is said of somebody under the pointer.
    /// </summary>
    /// <param name="found">Who.</param>
    /// <returns>Their name, what they are and how they stand with the cult.</returns>
    public string Describe(Person found)
    {
        string state = overlay.Kind(found) switch
        {
            MarkKind.Ready => ", ready for a rite",
            MarkKind.Open => ", open to the cult",
            _ => string.Empty,
        };
        string standing = found.IsFollower ? " (faithful)" : found.Known ? $" (trust {(int)found.Confidence}%{state})" : string.Empty;
        return found.IsProphet ? found.Name : $"{found.Name}, {found.Title.ToLowerInvariant()}{standing}";
    }

    // A person stands in front of whatever is behind them. Open ground has no picture: its cell names it.
    private (int Person, int Site) Under(Vector2 point)
    {
        int person = actors.Pick(point);
        if (person >= 0)
        {
            return (person, -1);
        }

        int site = scenery.Pick(point);
        if (site < 0)
        {
            site = Session.Town.SiteAt(GridCell.At(Projection.ToGrid(point))) is { Type.Outdoor: true } open ? open.Id : -1;
        }

        return (-1, site);
    }

    private void Click(Vector2 point)
    {
        if (Attention.Aiming is SpellKind spell)
        {
            if (Sorcery.Cast(spell, Projection.ToGrid(point)))
            {
                Attention.Aim(null);
            }
            else
            {
                Signals.Play(Cue.Failure);
                Signals.Say(Sorcery.Refusal(spell) ?? "There is nobody there.");
            }

            return;
        }

        (int person, int site) = Under(point);
        if (person >= 0)
        {
            Signals.Play(Cue.Click);
            Attention.PickPerson(person);
            return;
        }

        if (site >= 0)
        {
            Signals.Play(Cue.Click);
            Attention.PickSite(site);
        }
        else if (Attention.Page != PageKind.Plan)
        {
            Attention.Close();
        }
    }

    private void Order(Vector2 point)
    {
        if (Attention.Aiming is not null)
        {
            Attention.Aim(null);
            return;
        }

        Person prophet = Session.State.Prophet;
        GridCell cell = GridCell.At(Projection.ToGrid(point));
        if (!Session.Town.Has(cell))
        {
            return;
        }

        if (!Able(prophet))
        {
            return;
        }

        Walk(prophet, cell, scenery.Pick(point));
    }

    /// <summary>
    /// Sends the prophet to a spot picked on the town map.
    /// </summary>
    /// <param name="grid">The grid position.</param>
    /// <returns>Whether they set off.</returns>
    public bool Walk(Vector2 grid)
    {
        GridCell cell = GridCell.At(grid);
        Person prophet = Session.State.Prophet;
        return Session.Town.Has(cell) && Able(prophet) && Walk(prophet, cell, Session.Town.SiteAt(cell)?.Id ?? -1);
    }

    // Tells why not, if the prophet cannot be ordered anywhere.
    private bool Able(Person prophet)
    {
        if (Flock.Free(prophet))
        {
            return true;
        }

        Signals.Play(Cue.Failure);
        Signals.Say(prophet.JailedUntil > Session.State.Minutes ? "You are in jail."
            : prophet.HurtUntil > Session.State.Minutes ? "You are laid up."
            : prophet.Mission != 0 ? "You are away on a mission."
            : "You are in a fight.");
        return false;
    }

    private bool Walk(Person prophet, GridCell cell, int site)
    {
        bool inside = site >= 0 && !Session.Town.Sites[site].Type.Outdoor;
        // A click where nobody can go is no order, and leaves them at what they were doing. A bench is solid but sat on.
        if (!inside && !Session.Town.Walkable(cell) && Spots.Seat(cell.Center) is null)
        {
            return false;
        }

        // Walking off is leaving off, the list too.
        Duties.Stop(prophet);
        if (inside)
        {
            Life.Send(prophet, site, Activity.Waiting);
        }
        else
        {
            Life.Send(prophet, cell.Center, Activity.Waiting);
        }

        return true;
    }

    private bool Covered()
        => GetViewport().GuiGetHoveredControl() is { MouseFilter: not MouseFilterEnum.Ignore };

    /// <summary>
    /// Brings the view a step closer or takes it a step further off.
    /// </summary>
    /// <param name="step">1 for closer, -1 for further.</param>
    public void Zoom(int step)
    {
        if (shown >= 0)
        {
            roomZoom = Math.Clamp(roomZoom + step, 1, FittingRoom() + 3);
        }
        else
        {
            zoom = Clamped(zoom + step);
            closeness = zoom / (float)Fitting(GetWindow().Size);
        }

        Layout();
    }

    private int Closeness()
        => shown >= 0 ? roomZoom : zoom;

    // A building is never first looked at from so far off that people are hard to make out, however large its floor.
    private int FittingRoom()
    {
        if (shown < 0)
        {
            return roomZoom;
        }

        Vector2 window = GetWindow().Size;
        int clear = (int)Math.Min(window.X * 0.62f / room.Extent.Size.X, window.Y * 0.7f / room.Extent.Size.Y);
        return Math.Max(clear, Math.Max(2, Fitting(GetWindow().Size)));
    }

    private bool Whole()
        => room.Extent.Size.X * roomZoom <= lastWindow.X * 0.9f && room.Extent.Size.Y * roomZoom <= lastWindow.Y * 0.9f;

    private int Fitting(Vector2I window)
        => Math.Max(1, (int)MathF.Round(window.Y / 360f));

    // Tall windows start further in, so they may go further in too.
    private int Clamped(int wanted)
        => Math.Clamp(wanted, Furthest(GetWindow().Size), Math.Max(5, Fitting(GetWindow().Size) * 5 / 2));

    private int Furthest(Vector2I window)
        => Math.Max(1, (int)MathF.Ceiling(Math.Max(window.X / widest.X, window.Y / widest.Y)));

    private void Layout()
    {
        lastWindow = GetWindow().Size;
        int closer = Closeness();
        view = new Vector2I(Even(lastWindow.X / (float)closer), Even(lastWindow.Y / (float)closer));
        world.Size = view * closer;
        world.Size2DOverride = view;
        Tracking.Fineness = closer;
        Position = Vector2.Zero;
        Size = new Vector2(world.Size.X, world.Size.Y) / Stretch();
        dark.Size = view;
        veil.Size = view;
    }

    // An even number of pixels has its middle on a whole one, as the camera needs.
    private int Even(float pixels)
        => ((int)MathF.Ceiling(pixels) + 1) / 2 * 2;

    // The interface is stretched to the window; the world is not, so window pixels are converted by hand.
    private Vector2 Stretch()
        => GetViewport().GetFinalTransform().Scale;

    private Vector2 ToWorld(Vector2 pointer)
        => camera.Position + (pointer * Stretch() / Closeness()) - ((Vector2)view / 2f);

    // The town is a diamond on screen, so the camera is held to it on the grid rather than in a box about it.
    private Vector2 Within(Vector2 point)
        => Projection.ToScreen(Session.Town.Playable.Clamp(Projection.ToGrid(point)));

    private void Pan(float delta)
    {
        // Letters typed into a name must not move the camera.
        // Nor while a dialog or a screen over the game holds time.
        Vector2 direction = Simulation.Held || GetViewport().GuiGetFocusOwner() is LineEdit ? Vector2.Zero : new(
            (Held(Key.D, Key.Right) ? 1 : 0) - (Held(Key.A, Key.Left) ? 1 : 0),
            (Held(Key.S, Key.Down) ? 1 : 0) - (Held(Key.W, Key.Up) ? 1 : 0));
        if (direction != Vector2.Zero)
        {
            Slide(direction.Normalized() * panSpeed * delta * 2f / Closeness());
        }
    }

    private bool Held(Key first, Key second)
        => Input.IsPhysicalKeyPressed(first) || Input.IsPhysicalKeyPressed(second);

    /// <summary>
    /// Gets the point of the world where words clear somebody's head and any bubble over it, or the door of the place they are inside.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The point, in the world's pixels.</returns>
    public Vector2 Above(Person person)
        => Crowds.Visible(person) || person.At < 0 ? actors.Feet(person) - new Vector2(0, 35) : Projection.ToScreen(Session.Town.Sites[person.At].Entrance.Center) - new Vector2(0, 34);

    /// <summary>
    /// Gets where on screen words over somebody are seen just now.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="town">Where in the town the words belong, from <see cref="Above"/>.</param>
    /// <returns>The point in the interface's coordinates, or null while a room they are not in is shown.</returns>
    public Vector2? Seen(Person person, Vector2 town)
    {
        Vector2? point = shown < 0 ? town : room.Above(person.Id);
        return point is Vector2 at ? (at - camera.Position + ((Vector2)view / 2f)) * Closeness() / Stretch() : null;
    }

    /// <summary>
    /// Gets the corners of the room looked into as it stands on screen before any panning, going round.
    /// </summary>
    /// <returns>The corners in the interface's coordinates, or null out of doors.</returns>
    public Vector2[]? Room()
    {
        if (shown < 0)
        {
            return null;
        }

        Vector2 middle = camera.Position - Tracking.Snap(roomPan) - ((Vector2)view / 2f);
        return [.. room.Outline.Select(corner => (corner - middle) * Closeness() / Stretch())];
    }

    /// <summary>
    /// Gets the corners of what the town's camera shows, or would show on leaving a building, going round.
    /// </summary>
    /// <returns>The corners, as grid positions.</returns>
    public Vector2[] Corners()
    {
        Vector2 half = (new Vector2(GetWindow().Size.X, GetWindow().Size.Y) / zoom).Ceil() / 2f;
        Vector2 middle = focus.Round();
        return [.. new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }.Select(corner => Projection.ToGrid(middle + (half * corner)))];
    }

    /// <summary>
    /// Follows a change of the cult's name or looks made during play.
    /// </summary>
    public void Restyle()
    {
        Livery.Dress(Session.State.Identity);
        scenery.Restyle();
    }

    // Somebody is followed wherever they are; a place is looked at from the street.
    private void Look(int person, Vector2 position)
    {
        if (person >= 0)
        {
            Viewpoint.Follow(person);
        }
        else
        {
            Viewpoint.Leave();
        }

        roomPan = Vector2.Zero;
        Tracking.Rest();
        focus = Projection.ToScreen(person >= 0 ? Session.State.People[person].Position : position);
    }

    // The insides of the places most likely to be looked into next are laid out in the background, the cult's own home first.
    private void Warm(double delta)
    {
        warmClock -= delta;
        (int, int) home = (Session.State.Cult.SanctumLevel, Session.State.Cult.Upgrades.Count);
        if (home != warmedHome || warmClock <= 0)
        {
            (warmedHome, warmClock) = (home, 3);
            Prepare(Session.Town.Base(home.Item1).Id);
        }

        if (overlay.HoveredSite != warmedHover)
        {
            warmedHover = overlay.HoveredSite;
            Prepare(warmedHover);
        }
    }

    private void Prepare(int site)
    {
        if (site < 0 || !Interiors.Enterable(site) || Interiors.Ready(site) || (warming.TryGetValue(site, out Task? running) && !running.IsCompleted))
        {
            return;
        }

        warming[site] = Interiors.Prepare(site);
    }

    // Whatever is not laid out yet is waited for with the screen dimmed, while the game goes on.
    private async void Enter(int building)
    {
        if (!Interiors.Ready(building))
        {
            veil.Color = new Color(0, 0, 0, 0.5f);
            await Interiors.Prepare(building);
        }

        Viewpoint.Enter(building);
    }

    // Home is looked into at the cult's own room; out of doors it is only looked at.
    private async void GoHome()
    {
        Site home = Session.Town.Base(Session.State.Cult.SanctumLevel);
        if (Interiors.Enterable(home.Id) && !Interiors.Ready(home.Id))
        {
            veil.Color = new Color(0, 0, 0, 0.5f);
            await Interiors.Prepare(home.Id);
        }

        if (!Viewpoint.Home())
        {
            Look(-1, Session.Town.Base(Session.State.Cult.SanctumLevel).Entrance.Center);
            return;
        }

        if (Viewpoint.Inside != shown)
        {
            Switch();
        }

        roomZoom = FittingRoom();
        roomPan = room.Middle(Interiors.Plan(Viewpoint.Inside).Heart) - room.Extent.GetCenter();
        Layout();
    }

    // Moving house is shown: the new home is looked at, from the street, with something to mark it.
    private void Moved()
    {
        Site home = Session.Town.Base(Session.State.Cult.SanctumLevel);
        Signals.Show(EffectKind.Summon, home.Entrance.Center);
        if (Viewpoint.Inside < 0)
        {
            Look(-1, home.Entrance.Center);
        }
    }

    private void Watch(Skirmish skirmish)
        => Look(-1, Session.Town.Sites[skirmish.Site].Entrance.Center + new Vector2(0, 3));
}
