namespace Markwardt.CultManager;

/// <summary>
/// Draws the inside of the building being looked into: its floor, back walls, furniture and the people in it.
/// The room's back corner is the origin.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class InteriorView
{
    private readonly IShelf shelf;
    private readonly ILivery livery;
    private readonly IGameSession session;
    private readonly IAttention attention;
    private readonly ISignals signals;
    private readonly Func<Person, Color> standing;
    private readonly IInteriors interiors;
    private readonly IInteriorPlanner planner;
    private readonly IRoomStage stage;
    private readonly Node2D root = new() { Name = "Interior", Visible = false };
    private readonly Node2D floor = new();
    private readonly Node2D underfoot = new();
    private readonly Node2D things = new() { YSortEnabled = true };
    private readonly Node2D above = new() { ZIndex = 100 };
    private readonly Dictionary<int, Sprite2D> sprites = [];
    private readonly Dictionary<int, Vector2> feet = [];
    private readonly List<Burst> bursts = [];
    private readonly List<(Vector2I Cell, Vector2I Size, float Depth)> pieces = [];
    private readonly Sprite2D hoverRing;
    private readonly Sprite2D pickRing;
    private readonly List<ColorRect> dots = [];
    private readonly Polygon2D arrow = new() { Polygon = [new(-4, -5), new(4, -5), Vector2.Zero], Color = new Color(1f, 0.82f, 0.35f), Visible = false };
    private RoomPlan? room;
    private int site = -1;
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="InteriorView"/> class.
    /// </summary>
    /// <param name="shelf">Assets.</param>
    /// <param name="livery">The pictures in the cult's colours.</param>
    /// <param name="session">The game.</param>
    /// <param name="attention">What is picked.</param>
    /// <param name="signals">Sights asked for.</param>
    /// <param name="standing">The colour of the mark over somebody the cult is working on.</param>
    /// <param name="interiors">Who is in which building.</param>
    /// <param name="planner">How rooms are laid out.</param>
    /// <param name="stage">Where the people of the room are.</param>
    /// <param name="world">Where to draw.</param>
    public InteriorView(IShelf shelf, ILivery livery, IGameSession session, IAttention attention, ISignals signals, Func<Person, Color> standing, IInteriors interiors, IInteriorPlanner planner, IRoomStage stage, Node world)
    {
        this.shelf = shelf;
        this.livery = livery;
        this.session = session;
        this.attention = attention;
        this.signals = signals;
        this.standing = standing;
        this.interiors = interiors;
        this.planner = planner;
        this.stage = stage;
        world.AddChild(root);
        root.AddChild(floor);
        root.AddChild(underfoot);
        root.AddChild(things);
        root.AddChild(above);
        above.AddChild(arrow);
        hoverRing = Ring(new Color(1, 1, 1, 0.55f));
        pickRing = Ring(Colors.White);
        signals.Bubbled += Balloon;
    }

    /// <summary>Gets or sets who is under the pointer, or -1.</summary>
    public int HoveredPerson { get; set; } = -1;

    /// <summary>Gets the pixels the room takes up, walls and doorstep included.</summary>
    public Rect2 Extent { get; private set; }

    /// <summary>Gets or sets whether the room is shown.</summary>
    public bool Visible
    {
        get => root.Visible;
        set => root.Visible = value;
    }

    /// <summary>
    /// Lays out the room of a building and begins showing it.
    /// </summary>
    /// <param name="building">The building.</param>
    /// <param name="walkingIn">Somebody who is only now coming through the door, or -1.</param>
    public void Open(int building, int walkingIn)
    {
        site = building;
        room = planner.Plan(session.Town.Sites[building].Type, session.State.Cult.SanctumLevel);
        stage.Open(room, walkingIn);
        foreach (Node child in floor.GetChildren().Concat(things.GetChildren()))
        {
            child.QueueFree();
        }

        foreach (Burst burst in bursts)
        {
            burst.Sprite.QueueFree();
        }

        bursts.Clear();
        sprites.Clear();
        feet.Clear();
        pieces.Clear();
        HoveredPerson = -1;
        Shell(room);
        Furnish(room);
        Vector2 corner = new(-room.Depth * 16, -42);
        Extent = new Rect2(corner, new Vector2((room.Width + room.Depth) * 16, ((room.Width + room.Depth) * 8) + 52));
    }

    /// <summary>
    /// Stops listening for sights, when the world is taken down.
    /// </summary>
    public void Close()
        => signals.Bubbled -= Balloon;

    /// <summary>
    /// Moves the figures to match those inside.
    /// </summary>
    /// <param name="delta">Real seconds that passed.</param>
    /// <param name="walking">Seconds of walking, none while time is stopped.</param>
    public void Update(double delta, double walking)
    {
        if (room is null)
        {
            return;
        }

        time += delta;
        stage.Update([.. interiors.Occupants(site)], walking);
        feet.Clear();
        HashSet<int> present = [];
        foreach (RoomActor actor in stage.Actors)
        {
            present.Add(actor.Person);
            Draw(session.State.People[actor.Person], actor);
        }

        foreach (int gone in sprites.Keys.Where(id => !present.Contains(id)).ToList())
        {
            sprites[gone].QueueFree();
            sprites.Remove(gone);
        }

        Place(hoverRing, HoveredPerson == attention.Person ? -1 : HoveredPerson);
        Place(pickRing, attention.Person);
        Mark();
        Burst(delta);
    }

    /// <summary>
    /// Finds who is drawn under a point of the room.
    /// </summary>
    /// <param name="point">The point, in pixels.</param>
    /// <returns>The identifier, or -1.</returns>
    public int Pick(Vector2 point)
        => feet
            .Where(pair => new Rect2(pair.Value - new Vector2(8, 22), new Vector2(16, 25)).HasPoint(point))
            .OrderByDescending(pair => pair.Value.Y)
            .Select(pair => pair.Key)
            .FirstOrDefault(-1);

    /// <summary>
    /// Gets the point where words clear somebody's head.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The point in pixels, or null if they are not in the room.</returns>
    public Vector2? Above(int person)
        => feet.TryGetValue(person, out Vector2 at) ? at - new Vector2(0, 35) : null;

    private Vector2 Screen(Vector2 cells)
        => new((cells.X - cells.Y) * 16, (cells.X + cells.Y) * 8);

    private void Shell(RoomPlan room)
    {
        // The floor has a little thickness along its open edges.
        Vector2 left = Screen(new(0, room.Depth));
        Vector2 bottom = Screen(new(room.Width, room.Depth));
        Vector2 right = Screen(new(room.Width, 0));
        Vector2 down = new(0, 5);
        floor.AddChild(new Polygon2D { Polygon = [left, bottom, bottom + down, left + down], Color = new Color(0.27f, 0.2f, 0.18f) });
        floor.AddChild(new Polygon2D { Polygon = [bottom, right, right + down, bottom + down], Color = new Color(0.19f, 0.14f, 0.14f) });
        for (int y = 0; y < room.Depth; y++)
        {
            for (int x = 0; x < room.Width; x++)
            {
                int variant = ((x * 7) + (y * 13) + (x * y)) % 4;
                Sheet(floor, TextureKeys.Floors, new Rect2(variant * 32, (int)room.Floor * 16, 32, 16), Screen(new(x, y)) - new Vector2(16, 0));
            }
        }

        for (int x = 0; x < room.Width; x++)
        {
            Sheet(floor, TextureKeys.Walls, new Rect2(Look(x) * 16, (int)room.Walls * 46, 16, 46), Screen(new(x, 0)) - new Vector2(0, 38));
        }

        for (int y = 0; y < room.Depth; y++)
        {
            Sheet(floor, TextureKeys.Walls, new Rect2((3 + Look(y)) * 16, (int)room.Walls * 46, 16, 46), Screen(new(0, y)) - new Vector2(16, 38));
        }

        if (session.Town.Sites[site].Kind == SiteKind.Headquarters)
        {
            foreach (float x in new[] { 3.5f, 8.5f })
            {
                floor.AddChild(new Sprite2D { Texture = livery.Banner(), Centered = false, Position = (Screen(new(x, 0)) - new Vector2(10, 34)).Round() });
            }
        }

        // Windows and pictures take turns along each wall.
        int Look(int cell)
            => (cell % 4) switch { 1 => 1, 3 => room.Walls is WallStyle.Concrete or WallStyle.Brick ? 0 : 2, _ => 0 };
    }

    private void Furnish(RoomPlan room)
    {
        if (room.Circle is Vector2I circle)
        {
            Texture2D drawn = livery.Prop(PropKind.RitualCircle);
            floor.AddChild(new Sprite2D { Texture = drawn, Centered = false, Position = Screen(new(circle.X + 4, circle.Y + 4)) - new Vector2(drawn.GetWidth() / 2, drawn.GetHeight()) });
        }

        foreach (Furnishing piece in room.Furnishings)
        {
            int index = (int)piece.Kind;
            Vector2I size = piece.Size;
            // Where the footprint's back corner lies within the piece's box on the sheet.
            Vector2 anchor = new(32 + ((size.Y - size.X) * 8), 76 - ((size.X + size.Y) * 8));
            Vector2 corner = Screen(new(piece.Cell.X, piece.Cell.Y)) - anchor;
            Vector2 middle = Screen(new(piece.Cell.X + (size.X / 2f), piece.Cell.Y + (size.Y / 2f)));
            Sprite2D sprite = Sheet(piece.Kind.Flat ? floor : things, TextureKeys.Furniture, new Rect2((index % 8) * 64, (index / 8) * 80, 64, 80), corner);
            sprite.FlipH = piece.Turned;
            if (!piece.Kind.Flat)
            {
                // Placed at its middle, which is what it is sorted by.
                sprite.Position = middle;
                sprite.Offset = corner - middle;
                pieces.Add((piece.Cell, size, middle.Y));
            }
        }
    }

    private Sprite2D Sheet(Node parent, string key, Rect2 region, Vector2 position)
    {
        Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(key), Centered = false, RegionEnabled = true, RegionRect = region, Position = position };
        parent.AddChild(sprite);
        return sprite;
    }

    private void Draw(Person person, RoomActor actor)
    {
        if (!sprites.TryGetValue(person.Id, out Sprite2D? sprite))
        {
            sprite = new() { Texture = livery.People, RegionEnabled = true, Centered = false };
            things.AddChild(sprite);
            sprites[person.Id] = sprite;
        }

        Spot? spot = actor.Walking ? null : actor.Spot;
        bool seated = spot?.Use == SpotUse.Seat;
        bool lying = spot?.Use == SpotUse.Bed;
        int column = 0;
        if (actor.Walking)
        {
            column = 1 + ((int)(actor.Walked * 3f) % 4);
        }
        else if (lying)
        {
            column = 6;
        }
        else if (person.Pose != Pose.None && !(seated && person.Pose == Pose.Pray))
        {
            column = person.Pose.Column(time, person.Id, person.Partner);
        }
        else if (spot?.Use == SpotUse.Work && person.Activity == Activity.Working)
        {
            column = Pose.Work.Column(time, person.Id, null);
        }

        Vector2 ground = Screen(actor.Position).Round();
        Vector2 stood = ground - new Vector2(0, spot?.Raise ?? 0);
        float depth = ground.Y;
        // On a chair or a bed they are drawn over it.
        Vector2I cell = new((int)actor.Position.X, (int)actor.Position.Y);
        foreach ((Vector2I at, Vector2I size, float piece) in pieces)
        {
            if (cell.X >= at.X && cell.Y >= at.Y && cell.X < at.X + size.X && cell.Y < at.Y + size.Y)
            {
                depth = Math.Max(depth, piece + 0.5f);
            }
        }

        // Sitting hides the legs.
        int height = seated ? 15 : 20;
        sprite.RegionRect = new Rect2(column * 12, ((person.Look * 4) + (int)actor.Facing) * 20, 12, height);
        sprite.Position = new Vector2(ground.X, depth);
        sprite.Offset = new Vector2(-6, stood.Y - depth - (seated ? 14 : 19));
        feet[person.Id] = stood;
    }

    private Sprite2D Ring(Color color)
    {
        Sprite2D ring = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Marker), Modulate = color, Visible = false };
        underfoot.AddChild(ring);
        return ring;
    }

    private void Place(Sprite2D ring, int person)
    {
        ring.Visible = feet.TryGetValue(person, out Vector2 at);
        ring.Position = at;
    }

    // The same small marks as in the street: a dot over those being worked on, an arrow over the prophet.
    private void Mark()
    {
        int used = 0;
        arrow.Visible = false;
        foreach ((int id, Vector2 at) in feet)
        {
            Person person = session.State.People[id];
            if (person.IsProphet)
            {
                arrow.Visible = true;
                arrow.Position = at - new Vector2(0, 25 + (MathF.Sin((float)time * 3f) > 0 ? 1 : 0));
            }
            else if (person.Known || person.IsFollower)
            {
                if (used == dots.Count)
                {
                    ColorRect dot = new() { Size = new Vector2(4, 4), Color = new Color(0.08f, 0.05f, 0.08f), MouseFilter = Control.MouseFilterEnum.Ignore };
                    dot.AddChild(new ColorRect { Position = Vector2.One, Size = new Vector2(2, 2), MouseFilter = Control.MouseFilterEnum.Ignore });
                    above.AddChild(dot);
                    dots.Add(dot);
                }

                dots[used].Position = at - new Vector2(2, 25);
                dots[used].GetChild<ColorRect>(0).Color = standing(person);
                dots[used].Visible = true;
                used++;
            }
        }

        foreach (ColorRect dot in dots.Skip(used))
        {
            dot.Visible = false;
        }
    }

    private void Balloon(Person person, Bubble bubble)
    {
        if (!Visible || !feet.ContainsKey(person.Id))
        {
            return;
        }

        Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Bubbles), RegionEnabled = true, RegionRect = new Rect2((int)bubble * 11, 0, 11, 11), Visible = false };
        above.AddChild(sprite);
        bursts.Add(new Burst { Sprite = sprite, Over = person, Life = 1.8 });
    }

    private void Burst(double delta)
    {
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            Burst burst = bursts[i];
            burst.Age += delta;
            if (burst.Age >= burst.Life)
            {
                burst.Sprite.QueueFree();
                bursts.RemoveAt(i);
                continue;
            }

            burst.Sprite.Visible = burst.Over is Person person && feet.ContainsKey(person.Id);
            if (burst.Sprite.Visible)
            {
                burst.Sprite.Position = feet[burst.Over!.Id] - new Vector2(0, 28);
            }
        }
    }
}
