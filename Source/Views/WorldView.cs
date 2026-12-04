namespace Markwardt.CultManager;

/// <summary>
/// The pixel-art world: rendered into its own viewport at a whole-number zoom, with the camera and the
/// clicks upon it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class WorldView : TextureRect
{
    private readonly float panSpeed = 360f;
    private SubViewport world = null!;
    private Camera2D camera = null!;
    private CanvasModulate tint = null!;
    private SceneryView scenery = null!;
    private ActorsView actors = null!;
    private TrafficView traffic = null!;
    private OverlayView overlay = null!;
    private WeatherView weather = null!;
    private Vector2 focus;
    private Vector2I lastWindow;
    private int zoom;
    private float closeness = 1;
    private int follow = -1;
    private bool dragging;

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

    /// <summary>Gets the choices of colour.</summary>
    [Inject]
    public required IIdentityCatalog Identities { get; init; }

    /// <summary>Gets the game.</summary>
    [Inject]
    public required IGameSession Session { get; init; }

    /// <summary>Gets the projection.</summary>
    [Inject]
    public required IIsometricProjection Projection { get; init; }

    /// <summary>Gets the town planner, for its streets.</summary>
    [Inject]
    public required ITownPlanner Planner { get; init; }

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

    /// <inheritdoc />
    public override void _Ready()
    {
        TextureFilter = TextureFilterEnum.Nearest;
        MouseFilter = MouseFilterEnum.Ignore;
        ExpandMode = ExpandModeEnum.IgnoreSize;
        world = new SubViewport { Disable3D = true, GuiDisableInput = true, Snap2DTransformsToPixel = true, Snap2DVerticesToPixel = true, CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest, RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(world);
        Texture = world.GetTexture();
        tint = new CanvasModulate();
        world.AddChild(tint);
        Node2D ground = new() { Name = "Ground" };
        world.AddChild(ground);
        Node2D floor = new() { Name = "Floor" };
        world.AddChild(floor);
        Node2D entities = new() { Name = "Entities", YSortEnabled = true };
        world.AddChild(entities);

        TownMap town = Session.Town;
        int margin = 32;
        for (int y = -margin; y < town.Height + margin; y += 16)
        {
            for (int x = -margin; x < town.Width + margin; x += 16)
            {
                ground.AddChild(new GroundView(Shelf.Get<Texture2D>(TextureKeys.Ground), town, Planner.Streets, Projection, new Rect2I(x, y, 16, 16)));
            }
        }

        Livery.Dress(Session.State.Identity);
        scenery = new SceneryView(Shelf, Session, Projection, floor, entities, Livery);
        Surround(entities, margin);
        actors = new ActorsView(Shelf, Session, Projection, Crowds, Battlefield, entities, Livery);
        traffic = new TrafficView(Shelf, Projection, Roadway, Battlefield, town, Planner.Streets, floor, entities);
        overlay = new OverlayView(Shelf, Session, Projection, Battlefield, Attention, Signals, Crowds, Recruiting, actors, Livery, Identities, new GroundMarksView(Shelf, Projection, Footprints, entities));
        world.AddChild(overlay);
        // A layer of its own keeps the weather still as the camera moves.
        CanvasLayer air = new();
        world.AddChild(air);
        weather = new WeatherView(Weather.Now);
        air.AddChild(weather);
        camera = new Camera2D();
        world.AddChild(camera);
        camera.MakeCurrent();

        zoom = Fitting(GetWindow().Size);
        focus = Projection.ToScreen(Session.State.Prophet.Position);
        Attention.Looked += Look;
        Battlefield.Began += Watch;
        Layout();
        Roadway.Update(0);
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        Attention.Looked -= Look;
        Battlefield.Began -= Watch;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (GetWindow().Size != lastWindow)
        {
            // The pixels keep step with the interface, and with what the wheel chose.
            zoom = Clamped((int)MathF.Round(closeness * Fitting(GetWindow().Size)));
            Layout();
        }

        Pan((float)delta);
        Rect2 bounds = Bounds();
        focus = focus.Clamp(bounds.Position, bounds.End);
        camera.Position = focus.Round();

        GameState state = Session.State;
        Color daylight = Light.Tint(state.Clock);
        weather.Update(delta, Weather.Now, daylight);
        Color light = weather.Shade(daylight);
        tint.Color = light;
        scenery.Update(Light.Darkness(state.Clock), light);
        actors.Update(delta);
        // Drivers put their headlights on in rain and fog as well as after dark.
        traffic.Update(delta, light, Math.Max(Light.Darkness(state.Clock), weather.Gloom * 0.5f));
        List<Vector2> keepSeen = [];
        if (Crowds.Visible(state.Prophet))
        {
            keepSeen.Add(actors.Feet(state.Prophet));
        }

        if (Attention.Person > 0 && Crowds.Visible(state.People[Attention.Person]))
        {
            keepSeen.Add(actors.Feet(state.People[Attention.Person]));
        }

        scenery.Reveal(keepSeen);
        overlay.Pointer = ToWorld(GetViewport().GetMousePosition());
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
                focus -= motion.Relative * Stretch() / zoom;
                follow = -1;
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } left:
                Click(ToWorld(left.Position));
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } right:
                Order(ToWorld(right.Position));
                break;
            default:
                break;
        }
    }

    /// <summary>
    /// Marks what is under the pointer, so that it can be seen to be clickable, and names it.
    /// </summary>
    /// <param name="pointer">The pointer in the interface's coordinates, or null while it is over the interface.</param>
    /// <returns>The name, or nothing.</returns>
    public string Point(Vector2? pointer)
    {
        (overlay.HoveredPerson, overlay.HoveredSite) = pointer is Vector2 at ? Under(ToWorld(at)) : (-1, -1);
        if (overlay.HoveredPerson >= 0)
        {
            Person found = Session.State.People[overlay.HoveredPerson];
            string standing = found.IsFollower ? " (faithful)" : found.Known ? $" (trust {(int)found.Confidence}%)" : string.Empty;
            return found.IsProphet ? found.Name : $"{found.Name}, {found.Title.ToLowerInvariant()}{standing}";
        }

        return overlay.HoveredSite >= 0 ? Headquarters.NameOf(Session.Town.Sites[overlay.HoveredSite]) : string.Empty;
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

        if (!Flock.Free(prophet))
        {
            Signals.Play(Cue.Failure);
            string why = prophet.JailedUntil > Session.State.Minutes ? "You are in jail."
                : prophet.HurtUntil > Session.State.Minutes ? "You are laid up."
                : prophet.Mission != 0 ? "You are away on a mission."
                : "You are in a fight.";
            Signals.Say(why);
            return;
        }

        // Walking off is leaving off.
        if (prophet.Doing is not null)
        {
            Duties.Stop(prophet);
        }

        int site = scenery.Pick(point);
        if (site >= 0 && !Session.Town.Sites[site].Type.Outdoor)
        {
            Life.Send(prophet, site, Activity.Waiting);
        }
        else if (Session.Town.Walkable(cell))
        {
            Life.Send(prophet, cell, Activity.Waiting);
        }
    }

    private bool Covered()
        => GetViewport().GuiGetHoveredControl() is { MouseFilter: not MouseFilterEnum.Ignore };

    private void Zoom(int step)
    {
        zoom = Clamped(zoom + step);
        closeness = zoom / (float)Fitting(GetWindow().Size);
        Layout();
    }

    private int Fitting(Vector2I window)
        => Math.Max(1, (int)MathF.Round(window.Y / 360f));

    // Tall windows start further in, so they may go further in too.
    private int Clamped(int wanted)
        => Math.Clamp(wanted, 1, Math.Max(5, Fitting(GetWindow().Size) * 5 / 2));

    private void Layout()
    {
        lastWindow = GetWindow().Size;
        world.Size = new Vector2I((int)MathF.Ceiling(lastWindow.X / (float)zoom), (int)MathF.Ceiling(lastWindow.Y / (float)zoom));
        Position = Vector2.Zero;
        Size = new Vector2(world.Size.X, world.Size.Y) * zoom / Stretch();
    }

    // The interface is stretched to the window; the world is not, so window pixels are converted by hand.
    private Vector2 Stretch()
        => GetViewport().GetFinalTransform().Scale;

    private Vector2 ToWorld(Vector2 pointer)
        => camera.Position + (pointer * Stretch() / zoom) - (new Vector2(world.Size.X, world.Size.Y) / 2f);

    private Rect2 Bounds()
    {
        TownMap town = Session.Town;
        return new Rect2(-town.Height * 14, 0, (town.Width + town.Height) * 14, (town.Width + town.Height) * 8);
    }

    private void Pan(float delta)
    {
        // Letters typed into a name must not move the camera.
        // Nor while a dialog or a screen over the game holds time.
        Vector2 direction = Simulation.Held || GetViewport().GuiGetFocusOwner() is LineEdit ? Vector2.Zero : new(
            (Held(Key.D, Key.Right) ? 1 : 0) - (Held(Key.A, Key.Left) ? 1 : 0),
            (Held(Key.S, Key.Down) ? 1 : 0) - (Held(Key.W, Key.Up) ? 1 : 0));
        if (direction != Vector2.Zero)
        {
            focus += direction.Normalized() * panSpeed * delta * 2f / zoom;
            follow = -1;
        }
        else if (follow >= 0)
        {
            Person person = Session.State.People[follow];
            focus = focus.Lerp(Projection.ToScreen(person.Position), Math.Min(1f, delta * 8f));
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
    /// Gets where on screen a point of the world is seen just now.
    /// </summary>
    /// <param name="point">The point, in the world's pixels.</param>
    /// <returns>The point, in the interface's coordinates.</returns>
    public Vector2 Seen(Vector2 point)
        => (point - camera.Position + (new Vector2(world.Size.X, world.Size.Y) / 2f)) * zoom / Stretch();

    /// <summary>
    /// Gets the corners of what the camera shows, going round.
    /// </summary>
    /// <returns>The corners, as grid positions.</returns>
    public Vector2[] Corners()
    {
        Vector2 half = new Vector2(world.Size.X, world.Size.Y) / 2f;
        return [.. new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(1, 1), new Vector2(-1, 1) }.Select(corner => Projection.ToGrid(camera.Position + (half * corner)))];
    }

    /// <summary>
    /// Follows a change of the cult's name or looks made during play.
    /// </summary>
    public void Restyle()
    {
        Livery.Dress(Session.State.Identity);
        scenery.Restyle();
    }

    private void Look(int person, Vector2 position)
    {
        follow = person;
        focus = Projection.ToScreen(person >= 0 ? Session.State.People[person].Position : position);
    }

    private void Watch(Skirmish skirmish)
        => Look(-1, Session.Town.Sites[skirmish.Site].Entrance.Center + new Vector2(0, 3));

    private void Surround(Node entities, int margin)
    {
        // Woods past the edge of town, so the world does not simply stop.
        Random random = new(Session.State.Seed + 9);
        PropKind[] kinds = [PropKind.TreePine, PropKind.TreePine, PropKind.TreeOak, PropKind.TreeBirch, PropKind.TreeAutumn];
        TownMap town = Session.Town;
        for (int i = 0; i < 2600; i++)
        {
            GridCell cell = new(random.Next(-margin, town.Width + margin), random.Next(-margin, town.Height + margin));
            if (town.Has(cell) || Planner.Streets.Any(street => (street.AlongX ? cell.Y : cell.X) >= street.Start - 1 && (street.AlongX ? cell.Y : cell.X) <= street.End))
            {
                continue;
            }

            Texture2D texture = Shelf.Get<Texture2D>(TextureKeys.Prop(kinds[random.Next(kinds.Length)]));
            Strips.Add(entities, texture, Projection.FootprintAnchor(cell, 1, 1), 1);
        }
    }
}
