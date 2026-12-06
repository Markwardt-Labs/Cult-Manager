namespace Markwardt.CultManager;

/// <summary>
/// Draws one floor of the building being looked into: its rooms, walls, furniture and the people on it. The
/// floor's back corner is the origin.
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
    private readonly IRoomStage stage;
    private readonly IViewpoint viewpoint;
    private readonly IWardrobe wardrobe;
    private readonly ICeremonies ceremonies;
    private readonly IDepthOrder depths;
    private readonly ITracking tracking;
    private readonly IPreferenceStore preferences;
    private readonly Dictionary<int, Polygon2D> bedrolls = [];
    private CeremonyDressing? dressing;
    private Ceremony dressed;
    private readonly int seatHeight = 3;
    private readonly int partition = 9;
    private readonly double loadBudget = 4;
    private readonly int bars = 20;
    private readonly int ceiling = 38;
    private readonly Node2D root = new() { Name = "Interior", Visible = false };
    private readonly Node2D floor = new();
    private readonly Node2D underfoot = new();
    private readonly Node2D things = new();
    private readonly Dictionary<Node, Footing> footings = [];
    private Footing[] arranged = [];
    private readonly Queue<Action> laying = [];
    private int generation;
    private bool ordering;
    private readonly Node2D above = new() { ZIndex = 100 };
    private readonly Dictionary<int, Sprite2D> sprites = [];
    private readonly Dictionary<int, Vector2> feet = [];
    private readonly Dictionary<int, Vector2> grounds = [];
    private readonly List<Burst> bursts = [];
    private readonly Sprite2D hoverRing;
    private readonly Sprite2D pickRing;
    private readonly List<ColorRect> dots = [];
    private readonly Polygon2D arrow = new() { Polygon = [new(-4, -5), new(4, -5), Vector2.Zero], Color = new Color(1f, 0.82f, 0.35f), Visible = false };
    private BuildingPlan? building;
    private int site = -1;
    private int level = -1;
    private bool full;
    private float[] hung = [];
    private bool held;
    private double time;
    private bool partying;
    private Color washed = Colors.White;
    private readonly Texture2D glare = new Glare().Texture;
    private readonly Node2D beams = new() { ZIndex = 90, Visible = false };
    private readonly List<(Sprite2D Sprite, Vector2 Centre, float Phase, float Reach)> lamps = [];
    private readonly Node2D hearths = new() { ZIndex = 90 };
    private readonly List<(Node2D Open, Node2D Shut, Vector2 Gap)> doors = [];
    private readonly List<(Sprite2D Sprite, Furnishing Piece, int Seed)> moving = [];
    private readonly List<(Sprite2D Glow, Furnishing Piece, int Seed)> fires = [];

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
    /// <param name="stage">Where the people of the building are.</param>
    /// <param name="viewpoint">Which floor is looked at.</param>
    /// <param name="wardrobe">What people have on.</param>
    /// <param name="ceremonies">Where something is being observed.</param>
    /// <param name="depths">What is drawn over what.</param>
    /// <param name="tracking">The grid moving things are placed on.</param>
    /// <param name="preferences">How high the walls between rooms are wanted.</param>
    /// <param name="world">Where to draw.</param>
    public InteriorView(IShelf shelf, ILivery livery, IGameSession session, IAttention attention, ISignals signals, Func<Person, Color> standing, IInteriors interiors, IRoomStage stage, IViewpoint viewpoint, IWardrobe wardrobe, ICeremonies ceremonies, IDepthOrder depths, ITracking tracking, IPreferenceStore preferences, Node world)
    {
        this.shelf = shelf;
        this.livery = livery;
        this.session = session;
        this.attention = attention;
        this.signals = signals;
        this.standing = standing;
        this.interiors = interiors;
        this.stage = stage;
        this.viewpoint = viewpoint;
        this.wardrobe = wardrobe;
        this.ceremonies = ceremonies;
        this.depths = depths;
        this.tracking = tracking;
        this.preferences = preferences;
        world.AddChild(root);
        root.AddChild(floor);
        root.AddChild(underfoot);
        root.AddChild(things);
        root.AddChild(beams);
        root.AddChild(hearths);
        root.AddChild(above);
        above.AddChild(arrow);
        hoverRing = Ring(new Color(1, 1, 1, 0.55f));
        pickRing = Ring(Colors.White);
        signals.Bubbled += Balloon;
    }

    /// <summary>Gets or sets who is under the pointer, or -1.</summary>
    public int HoveredPerson { get; set; } = -1;

    /// <summary>Gets the pixels a floor takes up, walls and doorstep included.</summary>
    public Rect2 Extent { get; private set; }

    /// <summary>Gets the corners of what a floor draws, going round, which is less than the box around it.</summary>
    public IReadOnlyList<Vector2> Outline { get; private set; } = [];

    /// <summary>Gets or sets whether the inside is shown.</summary>
    public bool Visible
    {
        get => root.Visible;
        set => root.Visible = value;
    }

    /// <summary>
    /// Puts the party lights on or off. They are only anywhere there is a dance floor.
    /// </summary>
    /// <param name="on">Whether a party is going.</param>
    /// <param name="tint">The tint the world is drawn in, which the lights shine through.</param>
    public void Party(bool on, Color tint)
        => (partying, washed) = (on, tint);

    /// <summary>
    /// Lays out a building and begins showing it.
    /// </summary>
    /// <param name="shown">The building.</param>
    /// <param name="walkingIn">Somebody who is only now coming through the door, or -1.</param>
    public void Open(int shown, int walkingIn)
    {
        site = shown;
        building = interiors.Plan(shown);
        stage.Open(building, walkingIn);
        foreach (Burst burst in bursts)
        {
            burst.Sprite.QueueFree();
        }

        bursts.Clear();
        HoveredPerson = -1;
        Lay(building, Math.Clamp(viewpoint.Floor, 0, building.Floors.Count - 1));
        Vector2 corner = new(-building.Depth * 16, -42);
        Extent = new Rect2(corner, new Vector2((building.Width + building.Depth) * 16, ((building.Width + building.Depth) * 8) + 52));
        // Walls stand above the two far edges and the floor has its thickness below the two near ones.
        Vector2 right = Screen(new(building.Width, 0));
        Vector2 left = Screen(new(0, building.Depth));
        Vector2 near = Screen(new(building.Width, building.Depth));
        Vector2 up = new(0, -38);
        Vector2 under = new(0, 5);
        Outline = [up, right + up, right + under, near + under, left + under, left + up];
    }

    // Takes down whatever floor is up and puts up another.
    private void Lay(BuildingPlan building, int storey)
    {
        level = storey;
        full = preferences.Current.FullWalls;
        held = session.State.Controlled.Contains(site);
        dressing?.Remove();
        dressing = null;
        dressed = Ceremony.None;
        bedrolls.Clear();
        foreach (Node child in underfoot.GetChildren().Where(child => child is Polygon2D))
        {
            child.QueueFree();
        }

        foreach (Node child in floor.GetChildren().Concat(things.GetChildren()))
        {
            child.QueueFree();
        }

        foreach (Node child in beams.GetChildren().Concat(hearths.GetChildren()))
        {
            child.QueueFree();
        }

        lamps.Clear();
        moving.Clear();
        fires.Clear();
        doors.Clear();
        sprites.Clear();
        feet.Clear();
        footings.Clear();
        arranged = [];
        FloorPlan plan = building.Floors[storey];
        laying.Clear();
        generation++;
        ordering = false;
        // The floor goes up a piece at a time over the frames that follow, and the things on it show once they are in their order.
        things.Visible = false;
        laying.Enqueue(() => Shell(building, plan));
        laying.Enqueue(() => Furnish(plan));
        laying.Enqueue(() => Partitions(plan));
        laying.Enqueue(() => Spotlights(plan));
    }

    // Puts up as much of the floor as there is time for in a frame, but always a piece.
    private void Load()
    {
        long started = System.Diagnostics.Stopwatch.GetTimestamp();
        while (laying.Count > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds < loadBudget)
        {
            laying.Dequeue()();
        }
    }

    // A coloured light wheels over every piece of dance floor, each its own colour.
    private void Spotlights(FloorPlan plan)
    {
        foreach (Furnishing piece in plan.Furnishings.Where(piece => piece.Kind == FurnitureKind.DanceFloor))
        {
            Vector2 middle = Screen(new Vector2(piece.Cell.X + (piece.Size.X / 2f), piece.Cell.Y + (piece.Size.Y / 2f)));
            Sprite2D sprite = new() { Texture = glare, Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
            beams.AddChild(sprite);
            lamps.Add((sprite, middle, ((piece.Cell.X * 0.19f) + (piece.Cell.Y * 0.31f)) % 1f, 6));
        }
    }

    // What can move does, a few frames at a time, each piece out of step with the next.
    private void Animate()
    {
        foreach ((Sprite2D sprite, Furnishing piece, int seed) in moving)
        {
            int frame = Used(piece) ? Frame(piece.Kind, seed) : 6;
            sprite.RegionRect = new Rect2(frame * 64, piece.Kind.Animation * 80, 64, 80);
        }

        foreach ((Sprite2D glow, Furnishing piece, int seed) in fires)
        {
            glow.Visible = Used(piece);
            float flare = 0.5f + (0.5f * Frame(FurnitureKind.Fireplace, seed) / 5f);
            Color tint = new(1f / Math.Max(washed.R, 0.25f), 0.55f / Math.Max(washed.G, 0.25f), 0.2f / Math.Max(washed.B, 0.25f), 0.07f + (0.09f * flare));
            glow.Modulate = tint;
        }
    }

    // Whatever has a switch is on only while somebody is at it, awake and not passing through.
    private bool Used(Furnishing piece)
    {
        if (!piece.Kind.Switched)
        {
            return true;
        }

        Vector2 middle = new(piece.Cell.X + (piece.Size.X / 2f), piece.Cell.Y + (piece.Size.Y / 2f));
        return stage.Actors.Any(actor => actor.Floor == level && !actor.Walking && !actor.Leaving && !actor.Lying && actor.Position.DistanceTo(middle) <= piece.Kind.Reach);
    }

    private int Frame(FurnitureKind kind, int seed)
    {
        int tick = (int)((time * kind.Tempo) + (seed % 7));
        if (!kind.Flickers)
        {
            return tick % 6;
        }

        uint mixed = unchecked(((uint)tick * 2654435761u) ^ ((uint)seed * 40503u));
        return (int)((mixed >> 13) % 6);
    }

    private void Flash()
    {
        beams.Visible = partying && lamps.Count > 0;
        if (!beams.Visible)
        {
            return;
        }

        float cast = (float)time;
        foreach ((Sprite2D sprite, Vector2 centre, float phase, float reach) in lamps)
        {
            float turn = (cast * 0.9f) + (phase * Mathf.Tau);
            sprite.Position = centre + new Vector2(MathF.Cos(turn) * reach * 1.6f, MathF.Sin(turn) * reach * 0.8f);
            Color colour = Color.FromHsv((cast * 0.12f + phase) % 1f, 0.85f, 1f);
            float beat = 0.2f + (0.1f * MathF.Sin((cast * 7f) + (phase * 9f)));
            // The tint of the world darkens the light too, so it is divided by it.
            sprite.Modulate = new Color(colour.R / Math.Max(washed.R, 0.25f), colour.G / Math.Max(washed.G, 0.25f), colour.B / Math.Max(washed.B, 0.25f), beat);
        }
    }

    /// <summary>
    /// Gets the point to look at to see one room.
    /// </summary>
    /// <param name="address">The room.</param>
    /// <returns>The point, in pixels.</returns>
    public Vector2 Middle(RoomAddress address)
        => building is null ? Vector2.Zero : Screen(building.At(address).Middle) - new Vector2(0, 10);

    /// <summary>
    /// Gets exactly where somebody is on the floor, which falls between the pixels they are drawn on.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The point in pixels, or null if they are not on the floor shown.</returns>
    public Vector2? Ground(int person)
        => grounds.TryGetValue(person, out Vector2 at) ? at : null;

    /// <summary>
    /// Tells which way the stairs drawn under a point lead.
    /// </summary>
    /// <param name="point">The point, in pixels.</param>
    /// <returns>One for up, minus one for down, or zero where there are none.</returns>
    public int Stairs(Vector2 point)
    {
        if (building is null)
        {
            return 0;
        }

        foreach (Furnishing piece in building.Floors[level].Furnishings.Where(piece => piece.Kind is FurnitureKind.StairsUp or FurnitureKind.StairsDown))
        {
            bool up = piece.Kind == FurnitureKind.StairsUp;
            // A flight going up stands well above its footprint; a well hardly at all.
            for (int raised = 0; raised <= (up ? 28 : 8); raised += 4)
            {
                Vector2 below = point + new Vector2(0, raised);
                Vector2I cell = new((int)MathF.Floor(((below.X / 16) + (below.Y / 8)) / 2), (int)MathF.Floor(((below.Y / 8) - (below.X / 16)) / 2));
                if (piece.Covers(cell))
                {
                    return up ? 1 : -1;
                }
            }
        }

        return 0;
    }

    /// <summary>
    /// Stops listening for sights, when the world is taken down.
    /// </summary>
    public void Close()
        => signals.Bubbled -= Balloon;

    /// <summary>
    /// Moves the figures to match those inside, and shows the floor looked at.
    /// </summary>
    /// <param name="delta">Real seconds that passed.</param>
    /// <param name="walking">Seconds of walking, none while time is stopped.</param>
    public void Update(double delta, double walking)
    {
        if (building is null)
        {
            return;
        }

        time += delta;
        Load();
        Flash();
        Animate();
        stage.Update([.. interiors.Occupants(site)], walking);
        Swing();
        if (stage.Actors.FirstOrDefault(actor => actor.Person == viewpoint.Following) is RoomActor followed)
        {
            viewpoint.Keep(followed.Floor);
        }

        int looked = Math.Clamp(viewpoint.Floor, 0, building.Floors.Count - 1);
        if (looked != level || preferences.Current.FullWalls != full || session.State.Controlled.Contains(site) != held)
        {
            Lay(building, looked);
        }

        feet.Clear();
        grounds.Clear();
        HashSet<int> present = [];
        foreach (RoomActor actor in stage.Actors.Where(actor => actor.Floor == level))
        {
            present.Add(actor.Person);
            Draw(session.State.People[actor.Person], actor);
        }

        foreach (int gone in sprites.Keys.Where(id => !present.Contains(id)).ToList())
        {
            sprites[gone].QueueFree();
            sprites.Remove(gone);
        }

        foreach (int risen in bedrolls.Keys.Where(id => !stage.Actors.Any(actor => actor.Person == id && actor.Floor == level && actor.Lying)).ToList())
        {
            bedrolls[risen].QueueFree();
            bedrolls.Remove(risen);
        }

        Solemnize(building, delta);
        Arrange();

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

    private Vector2 Cells(Vector2 screen)
        => new(((screen.X / 16) + (screen.Y / 8)) / 2, ((screen.Y / 8) - (screen.X / 16)) / 2);

    private void Shell(BuildingPlan building, FloorPlan plan)
    {
        // The floor has a little thickness along its open edges.
        Vector2 left = Screen(new(0, plan.Depth));
        Vector2 bottom = Screen(new(plan.Width, plan.Depth));
        Vector2 right = Screen(new(plan.Width, 0));
        Vector2 down = new(0, 5);
        floor.AddChild(new Polygon2D { Polygon = [left, bottom, bottom + down, left + down], Color = new Color(0.27f, 0.2f, 0.18f) });
        floor.AddChild(new Polygon2D { Polygon = [bottom, right, right + down, bottom + down], Color = new Color(0.19f, 0.14f, 0.14f) });
        for (int y = 0; y < plan.Depth; y++)
        {
            for (int x = 0; x < plan.Width; x++)
            {
                int variant = ((x * 7) + (y * 13) + (x * y)) % 4;
                Sheet(floor, TextureKeys.Floors, new Rect2(variant * 32, (int)Of(x, y).Floor * 16, 32, 16), Screen(new(x, y)) - new Vector2(16, 0));
            }
        }

        // The cult's colours hang on the back wall of its own room, or of the main room of a place it holds, with the wall left bare behind them.
        Rect2I own = building.At(building.Heart).Area;
        hung = (building.Seat || held) && building.Heart.Floor == level ? Hangings(plan, own) : [];
        int looks = Enum.GetValues<WallLook>().Length;
        for (int x = 0; x < plan.Width; x++)
        {
            Room room = Of(x, 0);
            WallLook look = hung.Any(middle => Math.Abs(x + 0.5f - middle) < 1.15f) ? WallLook.Plain : Suited(plan, Look(x - room.Area.Position.X, room), new Vector2I(x, 0), true);
            Sheet(floor, TextureKeys.Walls, new Rect2((int)look * 16, (int)room.Walls * 46, 16, 46), Screen(new(x, 0)) - new Vector2(0, 38));
        }

        for (int y = 0; y < plan.Depth; y++)
        {
            Room room = Of(0, y);
            Sheet(floor, TextureKeys.Walls, new Rect2((looks + (int)Suited(plan, Look(y - room.Area.Position.Y, room), new Vector2I(0, y), false)) * 16, (int)room.Walls * 46, 16, 46), Screen(new(0, y)) - new Vector2(16, 38));
        }

        foreach (float middle in hung)
        {
            Vector2 foot = Screen(new(middle, own.Position.Y)).Round();
            // A wall between rooms stands among the furniture, so a banner on it must too, just before the wall.
            if (own.Position.Y > 0)
            {
                Node2D cloth = new() { Position = foot };
                things.AddChild(cloth);
                footings[cloth] = new Footing { Ground = new Rect2(middle - 0.65f, own.Position.Y + 0.01f, 1.3f, 0) };
                Hang(cloth, Vector2.Zero);
            }
            else
            {
                Hang(floor, foot);
            }
        }

        Room Of(int x, int y)
            => plan.Rooms[plan.RoomAt(new Vector2I(x, y))];

    }

    // What takes turns along a wall tells what the room is for.
    private WallLook Look(int cell, Room room)
    {
        WallLook[] turns = room.Use switch
        {
            RoomUse.Classroom => [WallLook.Window, WallLook.Board, WallLook.Board, WallLook.Clock],
            RoomUse.Kitchen or RoomUse.Mess => [WallLook.Shelf, WallLook.Window, WallLook.Plain, WallLook.Clock],
            RoomUse.Washroom or RoomUse.Restroom => [WallLook.Plain, WallLook.Mirror, WallLook.Window, WallLook.Mirror],
            RoomUse.Office or RoomUse.Counters or RoomUse.Waiting or RoomUse.Council => [WallLook.Plain, WallLook.Window, WallLook.Clock, WallLook.Plain, WallLook.Board, WallLook.Window],
            RoomUse.Store or RoomUse.Racks or RoomUse.Workshop or RoomUse.Garage or RoomUse.Loading or RoomUse.Utility => [WallLook.Plain, WallLook.Shelf, WallLook.Window, WallLook.Plain],
            RoomUse.Barroom or RoomUse.Dance or RoomUse.Foyer or RoomUse.Weights or RoomUse.Cardio or RoomUse.Dining => [WallLook.Poster, WallLook.Window, WallLook.Plain, WallLook.Clock, WallLook.Window, WallLook.Poster],
            RoomUse.Screen => [WallLook.Plain, WallLook.Plain, WallLook.Poster],
            RoomUse.Cells or RoomUse.Vault or RoomUse.Bay or RoomUse.Machines => [WallLook.Plain, WallLook.Plain, WallLook.Window, WallLook.Plain],
            RoomUse.Shrine or RoomUse.Sanctum or RoomUse.Ritual or RoomUse.Sanctuary => [WallLook.Plain, WallLook.Window, WallLook.Plain, WallLook.Picture],
            _ => [WallLook.Plain, WallLook.Window, WallLook.Picture, WallLook.Plain, WallLook.Window, WallLook.Clock],
        };
        // Homes hang their walls each their own way.
        if (room.Decor > 0 && room.Use is RoomUse.Living or RoomUse.Bedroom or RoomUse.Unit or RoomUse.DiningRoom or RoomUse.Study or RoomUse.Lounge)
        {
            WallLook[][] homely =
            [
                [WallLook.Plain, WallLook.Window, WallLook.Picture, WallLook.Plain, WallLook.Window, WallLook.Clock],
                [WallLook.Window, WallLook.Plain, WallLook.Poster, WallLook.Window, WallLook.Plain],
                [WallLook.Picture, WallLook.Window, WallLook.Shelf, WallLook.Plain, WallLook.Window],
                [WallLook.Plain, WallLook.Window, WallLook.Mirror, WallLook.Plain, WallLook.Picture],
                [WallLook.Picture, WallLook.Picture, WallLook.Window, WallLook.Plain, WallLook.Clock, WallLook.Window],
                [WallLook.Plain, WallLook.Window, WallLook.Plain, WallLook.Shelf, WallLook.Shelf, WallLook.Window],
            ];
            turns = homely[(room.Decor + room.Area.Position.X + room.Area.Position.Y) % homely.Length];
        }

        return turns[cell % turns.Length];
    }

    // A large piece shows only what goes with it on the wall behind it, which from this viewpoint begins a cell before where it stands.
    private WallLook Suited(FloorPlan plan, WallLook look, Vector2I cell, bool across)
        => plan.Furnishings.Any(piece => !piece.Kind.Flat && (across
            ? piece.Cell.Y == cell.Y && cell.X >= piece.Cell.X - 1 && cell.X < piece.Cell.X + piece.Size.X
            : piece.Cell.X == cell.X && cell.Y >= piece.Cell.Y - 1 && cell.Y < piece.Cell.Y + piece.Size.Y) && !piece.Kind.Suits(look))
            ? WallLook.Plain
            : look;

    // Toward either end of the back wall, but clear of whatever stands tall enough before it to hide them; one in the
    // middle of the clear stretch where two would crowd each other.
    private float[] Hangings(FloorPlan plan, Rect2I room)
    {
        float left = room.Position.X + 0.75f;
        float right = room.End.X - 0.75f;
        // The wall each hides, which from this viewpoint begins a cell before where it stands.
        List<(float From, float To)> hidden = [.. plan.Furnishings
            .Where(piece => piece.Kind.Tall && piece.Cell.Y == room.Position.Y)
            .Select(piece => ((float)piece.Cell.X - 1, (float)(piece.Cell.X + piece.Size.X)))];
        // Nor can one hang across a doorway.
        if (room.Position.Y > 0)
        {
            hidden.AddRange(Enumerable.Range(room.Position.X, room.Size.X)
                .Where(x => plan.Joined(new(x, room.Position.Y - 1), new(x, room.Position.Y)))
                .Select(x => ((float)x, x + 1f)));
        }

        List<float> clear = [.. Enumerable.Range(0, (int)((right - left) * 4) + 1)
            .Select(step => left + (step * 0.25f))
            .Where(middle => hidden.All(span => Math.Min(middle + 0.65f, span.To) - Math.Max(middle - 0.65f, span.From) <= 0.2f))];
        return clear.Count == 0 ? [left, right]
            : clear[^1] - clear[0] >= 1.4f ? [clear[0], clear[^1]]
            : [(clear[0] + clear[^1]) / 2];
    }

    // A banner lies flat against the wall that falls away to the right, one pixel down for every two across, so it
    // is put up a column at a time.
    private void Hang(Node2D wall, Vector2 foot)
    {
        AtlasTexture banner = livery.Banner();
        Rect2 cloth = banner.Region;
        int half = (int)cloth.Size.X / 2;
        for (int column = 0; column < (int)cloth.Size.X; column++)
        {
            wall.AddChild(new Sprite2D
            {
                Texture = banner.Atlas,
                Centered = false,
                RegionEnabled = true,
                RegionRect = new Rect2(cloth.Position.X + column, cloth.Position.Y, 1, cloth.Size.Y),
                Position = foot + new Vector2(column - half, MathF.Floor((column - half) / 2f) - 34),
            });
        }
    }

    // Walls part the rooms: cut low so that every one can be seen into, or raised to the height of the back walls.
    private void Partitions(FloorPlan plan)
    {
        for (int y = 0; y < plan.Depth; y++)
        {
            for (int x = 0; x < plan.Width; x++)
            {
                Vector2I cell = new(x, y);
                // The face turned to the room in front is the one seen.
                if (x + 1 < plan.Width && !plan.Joined(cell, cell + Vector2I.Right))
                {
                    Partition(plan, cell, cell + Vector2I.Right, Screen(new(x + 1, y)), Screen(new(x + 1, y + 1)), 0.72f);
                }
                else if (x + 1 < plan.Width && plan.Doors.Contains((cell, cell + Vector2I.Right)))
                {
                    Door(plan, cell, cell + Vector2I.Right, Screen(new(x + 1, y)), Screen(new(x + 1, y + 1)));
                }

                if (y + 1 < plan.Depth && !plan.Joined(cell, cell + Vector2I.Down))
                {
                    Partition(plan, cell, cell + Vector2I.Down, Screen(new(x, y + 1)), Screen(new(x + 1, y + 1)), 0.9f);
                }
                else if (y + 1 < plan.Depth && plan.Doors.Contains((cell, cell + Vector2I.Down)))
                {
                    Door(plan, cell, cell + Vector2I.Down, Screen(new(x, y + 1)), Screen(new(x + 1, y + 1)));
                }
            }
        }
    }

    private void Partition(FloorPlan plan, Vector2I behind, Vector2I before, Vector2 from, Vector2 to, float shade)
    {
        Vector2 middle = (from + to) / 2;
        Node2D wall = new() { Position = middle };
        things.AddChild(wall);
        // It stands on the line between the two cells.
        footings[wall] = new Footing { Ground = new Rect2(before, new Vector2I(before.Y - behind.Y, before.X - behind.X)) };
        (Vector2 a, Vector2 b) = (from - middle, to - middle);
        if (plan.Rooms[plan.RoomAt(behind)].Use == RoomUse.Cells || plan.Rooms[plan.RoomAt(before)].Use == RoomUse.Cells)
        {
            Color iron = new(0.6f, 0.62f, 0.68f);
            int tall = full ? ceiling : bars;
            foreach (float along in new[] { 0.17f, 0.5f, 0.83f })
            {
                Vector2 foot = a.Lerp(b, along).Round();
                wall.AddChild(new Line2D { Points = [foot, foot - new Vector2(0, tall)], Width = 1, DefaultColor = iron });
            }

            wall.AddChild(new Line2D { Points = [a - new Vector2(0, tall), b - new Vector2(0, tall)], Width = 2, DefaultColor = iron });
            return;
        }

        if (full)
        {
            Raise(wall, plan, behind, before);
            return;
        }

        Color paint = Paint(plan.Rooms[plan.RoomAt(before)].Walls);
        Vector2 up = new(0, -partition);
        wall.AddChild(new Polygon2D { Polygon = [a, b, b + up, a + up], Color = new Color(paint.R * shade, paint.G * shade, paint.B * shade) });
        wall.AddChild(new Line2D { Points = [a + up, b + up], Width = 2, DefaultColor = paint.Lightened(0.25f) });
    }

    // A frame in the gap of a wall with a door in it, shut until somebody walks through, and where the walls are full the
    // wall carried on above it in the very pixels of the wall to either side. The barred cells keep their open gaps.
    private void Door(FloorPlan plan, Vector2I behind, Vector2I before, Vector2 from, Vector2 to)
    {
        Room room = plan.Rooms[plan.RoomAt(before)];
        if (room.Use == RoomUse.Cells || plan.Rooms[plan.RoomAt(behind)].Use == RoomUse.Cells)
        {
            return;
        }

        Vector2 middle = (from + to) / 2;
        Node2D door = new() { Position = middle };
        things.AddChild(door);
        footings[door] = new Footing { Ground = new Rect2(before, new Vector2I(before.Y - behind.Y, before.X - behind.X)) };
        (Vector2 a, Vector2 b) = (from - middle, to - middle);
        bool across = before.Y > behind.Y;
        int tall = full ? ceiling - 8 : partition;
        Vector2 up = new(0, -tall);
        if (full)
        {
            int column = (int)WallLook.Plain + (across ? 0 : Enum.GetValues<WallLook>().Length);
            Vector2 corner = Screen(before) - new Vector2(across ? 0 : 16, ceiling) - middle;
            Texture2D walls = shelf.Get<Texture2D>(TextureKeys.Walls);
            for (int i = 0; i < 16; i++)
            {
                int rows = ((across ? i : 15 - i) / 2) + 1 + 8;
                door.AddChild(new Sprite2D { Texture = walls, Centered = false, RegionEnabled = true, RegionRect = new Rect2((column * 16) + i, (int)room.Walls * 46, 1, rows), Position = corner + new Vector2(i, 0) });
            }
        }

        Color frame = new(0.3f, 0.18f, 0.1f);
        door.AddChild(new Line2D { Points = [a, a + up], Width = 2, DefaultColor = frame });
        door.AddChild(new Line2D { Points = [b, b + up], Width = 2, DefaultColor = frame });
        door.AddChild(new Line2D { Points = [a + up, b + up], Width = 2, DefaultColor = frame });

        Vector2 leafUp = new(0, -(tall - 1));
        Color wood = new(0.52f, 0.34f, 0.19f);
        Color brass = new(0.95f, 0.8f, 0.35f);
        Node2D shut = new();
        door.AddChild(shut);
        shut.AddChild(new Polygon2D { Polygon = [a, b, b + leafUp, a + leafUp], Color = across ? wood : wood.Darkened(0.2f) });
        Vector2 inset = (b - a) * 0.18f;
        Vector2 rise = leafUp * 0.12f;
        shut.AddChild(new Line2D { Points = [a + inset + rise, b - inset + rise, b - inset + leafUp - rise, a + inset + leafUp - rise, a + inset + rise], Width = 1, DefaultColor = wood.Darkened(0.3f) });
        shut.AddChild(new ColorRect { Position = (a + ((b - a) * 0.8f) + (leafUp * 0.45f)).Round(), Size = new Vector2(1, 1), Color = brass });

        // Hung at the end nearest the back and swung open flat along the line between cells of the room in front.
        Node2D open = new() { Visible = false };
        door.AddChild(open);
        Vector2 swing = (across ? Screen(new(0, 1)) : Screen(new(1, 0))) * 0.8f;
        open.AddChild(new Polygon2D { Polygon = [a, a + swing, a + swing + leafUp, a + leafUp], Color = wood });
        open.AddChild(new Line2D { Points = [a + swing, a + swing + leafUp], Width = 1, DefaultColor = frame });
        open.AddChild(new Line2D { Points = [a + leafUp, a + swing + leafUp], Width = 1, DefaultColor = wood.Lightened(0.25f) });
        open.AddChild(new ColorRect { Position = (a + (swing * 0.85f) + (leafUp * 0.45f)).Round(), Size = new Vector2(1, 1), Color = brass });
        doors.Add((open, shut, across ? new Vector2(before.X + 0.5f, before.Y) : new Vector2(before.X, before.Y + 0.5f)));
    }

    // A door stands open only while somebody walks through the doorway.
    private void Swing()
    {
        foreach ((Node2D open, Node2D shut, Vector2 gap) in doors)
        {
            bool through = stage.Actors.Any(actor => actor.Floor == level && actor.Walking && actor.Position.DistanceTo(gap) < 0.9f);
            open.Visible = through;
            shut.Visible = !through;
        }
    }

    // A piece of full wall, painted like the back walls on the side that faces the viewer.
    private void Raise(Node2D wall, FloorPlan plan, Vector2I behind, Vector2I before)
    {
        Room room = plan.Rooms[plan.RoomAt(before)];
        bool across = before.Y > behind.Y;
        WallLook look = Suited(plan, Look(across ? before.X - room.Area.Position.X : before.Y - room.Area.Position.Y, room), before, across);
        bool bannered = across && before.Y == room.Area.Position.Y && hung.Any(middle => Math.Abs(before.X + 0.5f - middle) < 1.15f);
        // There is no sky behind a wall between two rooms to put a window in.
        if (look == WallLook.Window || bannered)
        {
            look = WallLook.Plain;
        }

        int column = (int)look + (across ? 0 : Enum.GetValues<WallLook>().Length);
        Vector2 corner = Screen(before) - new Vector2(across ? 0 : 16, ceiling);
        Sheet(wall, TextureKeys.Walls, new Rect2(column * 16, (int)room.Walls * 46, 16, 46), corner - wall.Position);
    }

    private Color Paint(WallStyle style)
        => style switch
        {
            WallStyle.Cream => new(0.8f, 0.7f, 0.55f),
            WallStyle.Striped => new(0.52f, 0.6f, 0.47f),
            WallStyle.Blue => new(0.45f, 0.58f, 0.7f),
            WallStyle.Brick => new(0.6f, 0.32f, 0.26f),
            WallStyle.Panelled => new(0.5f, 0.34f, 0.23f),
            WallStyle.Tiled => new(0.72f, 0.77f, 0.76f),
            WallStyle.Concrete => new(0.52f, 0.52f, 0.52f),
            WallStyle.Stone => new(0.48f, 0.47f, 0.52f),
            _ => new(0.36f, 0.12f, 0.17f),
        };

    private void Furnish(FloorPlan plan)
    {
        if (plan.Circle is Vector2I circle)
        {
            Texture2D drawn = livery.Prop(PropKind.RitualCircle);
            floor.AddChild(new Sprite2D { Texture = drawn, Centered = false, Position = Screen(new(circle.X + 4, circle.Y + 4)) - new Vector2(drawn.GetWidth() / 2, drawn.GetHeight()) });
        }

        foreach (Furnishing piece in plan.Furnishings)
        {
            int index = (int)piece.Kind;
            Vector2I size = piece.Size;
            // Where the footprint's back corner lies within the piece's box on the sheet.
            Vector2 anchor = new(32 + ((size.Y - size.X) * 8), 76 - ((size.X + size.Y) * 8));
            Vector2 corner = Screen(new(piece.Cell.X, piece.Cell.Y)) - anchor;
            int moves = piece.Kind.Animation;
            Sprite2D sprite = moves >= 0
                ? Sheet(things, TextureKeys.Animations, new Rect2(0, moves * 80, 64, 80), corner)
                : Sheet(piece.Kind.Flat ? floor : things, TextureKeys.Furniture, new Rect2((index % 8) * 64, (index / 8) * 80, 64, 80), corner);
            sprite.FlipH = piece.Turned;
            if (moves >= 0)
            {
                int seed = (piece.Cell.X * 31) + (piece.Cell.Y * 17) + 1;
                moving.Add((sprite, piece, seed));
                if (piece.Kind == FurnitureKind.Fireplace)
                {
                    Vector2 front = piece.Turned ? Screen(new(piece.Cell.X + 0.8f, piece.Cell.Y + 1f)) : Screen(new(piece.Cell.X + 1f, piece.Cell.Y + 0.8f));
                    Sprite2D glow = new() { Texture = glare, Position = front - new Vector2(0, 8), Scale = new Vector2(0.8f, 0.8f), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add } };
                    hearths.AddChild(glow);
                    fires.Add((glow, piece, seed));
                }
            }

            if (piece.Kind.Back is FurnitureKind back)
            {
                int behind = (int)back;
                Sprite2D rest = Sheet(things, TextureKeys.Furniture, new Rect2((behind % 8) * 64, (behind / 8) * 80, 64, 80), corner);
                rest.FlipH = piece.Turned;
                footings[sprite] = new Footing { Ground = piece.Turned ? new Rect2(piece.Cell.X, piece.Cell.Y, size.X * 0.65f, size.Y) : new Rect2(piece.Cell.X, piece.Cell.Y, size.X, size.Y * 0.65f) };
                footings[rest] = new Footing { Ground = piece.Turned ? new Rect2(piece.Cell.X + (size.X * 0.7f), piece.Cell.Y, 0, size.Y) : new Rect2(piece.Cell.X, piece.Cell.Y + (size.Y * 0.7f), size.X, 0) };
            }
            else if (!piece.Kind.Flat)
            {
                footings[sprite] = new Footing { Ground = new Rect2(piece.Cell, size) };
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
            sprite = new() { Texture = livery.People, RegionEnabled = true, Centered = false, SelfModulate = wardrobe.Tint(person) };
            things.AddChild(sprite);
            sprites[person.Id] = sprite;
        }

        Spot? spot = actor.Walking ? null : actor.Spot;
        if (actor.Lying && spot is { Rolled: true } && !bedrolls.ContainsKey(person.Id))
        {
            bedrolls[person.Id] = Bedroll(spot.Position);
        }

        int column = actor.Walking ? Pose.Walking(actor.Walked, 3)
            : actor.Lying ? Pose.Lying(time, person.Id)
            : actor.Pose.Column(time, person.Id, actor.Companion, actor.Seated);

        grounds[person.Id] = Screen(actor.Position);
        Vector2 ground = tracking.Snap(grounds[person.Id]);
        Vector2 stood = ground - new Vector2(0, spot?.Raise ?? 0);
        sprite.RegionRect = livery.Frame(wardrobe.Look(person), actor.Facing, column);
        sprite.Position = ground;
        // The sheet draws a seat a little above the floor already, so a chair lifts by the rest.
        sprite.Offset = new Vector2(-6, stood.Y - ground.Y - 19 + (actor.Seated ? seatHeight : 0));
        // The picture is twelve pixels wide, and a cell is sixteen across the screen.
        footings[sprite] = new Footing { Ground = new Rect2(actor.Position, Vector2.Zero), Girth = 6 / 16f };
        feet[person.Id] = stood;
    }

    // Walls, furniture, people and candles are drawn from the back to the front.
    private void Arrange()
    {
        if (laying.Count > 0 || ordering)
        {
            return;
        }

        List<Node2D> standing = [.. things.GetChildren().OfType<Node2D>().Where(node => !node.IsQueuedForDeletion())];
        Footing[] stood = [.. standing.Select(Stood)];
        if (stood.AsSpan().SequenceEqual(arranged))
        {
            things.Visible = true;
            return;
        }

        bool fresh = arranged.Length == 0;
        arranged = stood;
        if (fresh)
        {
            // A whole floor takes a while to sort, so it is done on another thread and shown once it is.
            Ordered(standing, stood, generation);
            return;
        }

        Place(standing, depths.Arrange(stood));
    }

    private async void Ordered(List<Node2D> standing, Footing[] stood, int laid)
    {
        ordering = true;
        IReadOnlyList<int> order = await Task.Run(() => depths.Arrange(stood));
        if (laid != generation)
        {
            return;
        }

        ordering = false;
        Place(standing, order);
        things.Visible = true;
    }

    private void Place(List<Node2D> standing, IReadOnlyList<int> order)
    {
        for (int place = 0; place < order.Count; place++)
        {
            Node2D node = standing[order[place]];
            if (GodotObject.IsInstanceValid(node) && node.GetParent() == things && node.GetIndex() != place)
            {
                things.MoveChild(node, place);
            }
        }
    }

    // What a ceremony puts out stands on the spot it is placed at.
    private Footing Stood(Node2D node)
        => footings.TryGetValue(node, out Footing known) ? known
            : new Footing { Ground = new Rect2(Cells(node.Position), Vector2.Zero), Girth = 6 / 16f };

    private Polygon2D Bedroll(Vector2 at)
    {
        Polygon2D roll = new()
        {
            Polygon = [Screen(at + new Vector2(-0.45f, -1f)), Screen(at + new Vector2(0.45f, -1f)), Screen(at + new Vector2(0.45f, 0.7f)), Screen(at + new Vector2(-0.45f, 0.7f))],
            Color = new Color(0.42f, 0.2f, 0.24f),
        };
        underfoot.AddChild(roll);
        underfoot.MoveChild(roll, 0);
        return roll;
    }

    // The cult's room is dressed while something is held there.
    private void Solemnize(BuildingPlan building, double delta)
    {
        Ceremony held = building.Seat && building.Heart.Floor == level ? ceremonies.Current().GetValueOrDefault(site) : Ceremony.None;
        if (held != dressed)
        {
            dressing?.Remove();
            dressing = held == Ceremony.None ? null : Dress(building, held);
            dressed = held;
        }

        dressing?.Update(delta, Colors.White);
    }

    private CeremonyDressing Dress(BuildingPlan building, Ceremony held)
    {
        FloorPlan plan = building.Floors[level];
        Rect2I room = building.At(building.Heart).Area;
        bool painted = plan.Circle is Vector2I circle && room.HasPoint(circle);
        Vector2 middle = painted ? plan.Circle!.Value + new Vector2(2, 2) : building.At(building.Heart).Middle;
        float reach = Math.Min(2.8f, Math.Min(room.Size.X, room.Size.Y) / 2f);
        // About the circle wherever the floor is clear, and in the room's corners.
        List<Vector2> candles = [.. Enumerable.Range(0, 8)
            .Select(place => middle + (Vector2.FromAngle(place * Mathf.Tau / 8) * reach))
            .Concat([room.Position + new Vector2(0.5f, 0.5f), new Vector2(room.End.X - 0.5f, room.Position.Y + 0.5f), new Vector2(room.Position.X + 0.5f, room.End.Y - 0.5f), (Vector2)room.End - new Vector2(0.5f, 0.5f)])
            .Where(at => room.HasPoint((Vector2I)at.Floor()) && plan.Free((Vector2I)at.Floor()))
            .Select(Screen)];
        return new CeremonyDressing(livery, held, floor, things, above, Screen(middle), candles, [], reach * 18, !painted && held >= Ceremony.Rite);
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

        Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Bubbles), RegionEnabled = true, RegionRect = new Rect2((int)bubble * 11, 0, 11, 11), Offset = new Vector2(0.5f, 0.5f), Visible = false };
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
