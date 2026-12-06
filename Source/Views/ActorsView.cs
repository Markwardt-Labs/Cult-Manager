namespace Markwardt.CultManager;

/// <summary>
/// Draws everybody who is out of doors, strangers passing through included.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class ActorsView(IShelf shelf, IGameSession session, IIsometricProjection projection, ICrowds crowds, IBattlefield battlefield, Node entities, ILivery livery, IWardrobe wardrobe, ITracking tracking)
{
    private readonly Dictionary<int, Sprite2D> sprites = [];
    // Looking a child up by name costs a new string for the engine each time, for everybody on every frame.
    private readonly Dictionary<Sprite2D, (ColorRect Pip, Sprite2D? Marker)> badges = [];
    private readonly Dictionary<int, (Vector2 At, float Walked)> strides = [];
    private readonly Dictionary<int, Vector2> asides = [];
    private readonly Dictionary<Sprite2D, Node2D> umbrellas = [];
    private readonly Color[] canopies = [new(0.75f, 0.18f, 0.2f), new(0.2f, 0.3f, 0.6f), new(0.15f, 0.15f, 0.18f), new(0.85f, 0.7f, 0.2f), new(0.2f, 0.5f, 0.35f)];
    private Sky sky;
    private double time;
    // How far a bench lifts whoever sits on it, past the height the sheet draws a seat at.
    private readonly int benched = 3;

    /// <summary>
    /// Gets where a person's feet are drawn.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The world pixel.</returns>
    public Vector2 Feet(Person person)
        => tracking.Snap(Ground(person));

    /// <summary>
    /// Gets exactly where a person stands, which falls between the pixels they are drawn on.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The point, in pixels of the art.</returns>
    public Vector2 Ground(Person person)
        => projection.ToScreen(person.Position) + asides.GetValueOrDefault(person.Id);

    /// <summary>
    /// Finds who is drawn under a world pixel.
    /// </summary>
    /// <param name="point">The world pixel.</param>
    /// <returns>The identifier, or -1.</returns>
    public int Pick(Vector2 point)
        => sprites
            .Where(pair => pair.Key >= 0 && pair.Value.Visible && new Rect2(pair.Value.Position + pair.Value.Offset - new Vector2(2, 3), new Vector2(16, 25)).HasPoint(point))
            .OrderByDescending(pair => pair.Value.Position.Y)
            .Select(pair => pair.Key)
            .FirstOrDefault(-1);

    /// <summary>
    /// Moves the figures to match the town.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    /// <param name="weather">The sky, under which some put up umbrellas.</param>
    public void Update(double seconds, Sky weather = Sky.Clear)
    {
        time += seconds;
        sky = weather;
        HashSet<int> fighting = [.. battlefield.Current?.Fighters.Select(fighter => fighter.Person) ?? []];
        foreach (Person person in session.State.People)
        {
            bool visible = crowds.Visible(person) && !fighting.Contains(person.Id);
            if (!sprites.TryGetValue(person.Id, out Sprite2D? sprite))
            {
                if (!visible)
                {
                    continue;
                }

                sprite = Make(person);
                sprites[person.Id] = sprite;
            }

            sprite.Visible = visible;
            if (!visible)
            {
                continue;
            }

            Aside(person, (float)seconds);
            Place(sprite, person);
            float walked = Stride(person);
            int column = person.IsMoving ? Pose.Walking(walked, 4.5f) : person.Pose.Column(time, person.Id, person.Partner, person.Seated);

            sprite.RegionRect = livery.Frame(wardrobe.Look(person), person.Facing, column);
            badges[sprite].Pip.Visible = person.IsFollower;
        }
    }

    // Sorted by their feet, except on a bench, which they must be drawn in front of.
    private void Place(Sprite2D sprite, Person person)
    {
        Vector2 feet = Feet(person);
        float depth = feet.Y;
        float lift = 0;
        if (person.Seated)
        {
            GridCell cell = GridCell.At(person.Position);
            // A bench's own strips sort four pixels below the middle of its cell.
            depth = ((cell.X + cell.Y) * 8) + 5;
            lift = benched;
        }

        float drop = feet.Y - lift - depth;
        sprite.Position = new Vector2(feet.X, depth);
        sprite.Offset = new Vector2(-6, drop - 19);
        (ColorRect pip, Sprite2D? marker) = badges[sprite];
        pip.Position = new Vector2(-1, drop - 23);
        Node2D umbrella = umbrellas[sprite];
        umbrella.Visible = sky == Sky.Rain && !person.Seated && person.Id % 5 < 3 && person.Pose is not (Pose.Sleep or Pose.Dance);
        umbrella.Position = new Vector2(0, drop - 20);
        if (marker is not null)
        {
            marker.Position = new Vector2(0, feet.Y - depth);
        }
    }

    // Walkers sharing a way keep a little apart, each always on the same side. Whoever stands, or keeps station
    // in a column, is drawn exactly where they are.
    private void Aside(Person person, float seconds)
    {
        int id = Math.Abs(person.Id);
        Vector2 wanted = person.IsProphet || !person.IsMoving || person.Led ? Vector2.Zero : new Vector2((id * 7 % 11) - 5, (id * 5 % 7) - 3);
        asides[person.Id] = asides.GetValueOrDefault(person.Id).MoveToward(wanted, 14f * seconds);
    }

    // The legs follow the ground covered, in whatever direction.
    private float Stride(Person person)
    {
        (Vector2 at, float walked) = strides.GetValueOrDefault(person.Id, (person.Position, 0f));
        walked = (walked + at.DistanceTo(person.Position)) % 64f;
        strides[person.Id] = (person.Position, walked);
        return walked;
    }

    private Sprite2D Make(Person person)
    {
        Sprite2D sprite = new() { Texture = livery.People, RegionEnabled = true, Centered = false, SelfModulate = wardrobe.Tint(person) };
        Sprite2D? marker = person.IsProphet ? new Sprite2D { Name = "Marker", Texture = shelf.Get<Texture2D>(TextureKeys.Marker), ShowBehindParent = true, Scale = new Vector2(0.5f, 0.5f) } : null;
        if (marker is not null)
        {
            sprite.AddChild(marker);
        }

        ColorRect pip = new() { Name = "Pip", Size = new Vector2(2, 3), Color = new Color(0.95f, 0.2f, 0.25f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        sprite.AddChild(pip);
        badges[sprite] = (pip, marker);
        Color canopy = canopies[Math.Abs(person.Id) % canopies.Length];
        Node2D umbrella = new() { Visible = false };
        umbrella.AddChild(new Line2D { Points = [new Vector2(0, -1), new Vector2(0, 9)], Width = 1, DefaultColor = new Color(0.12f, 0.1f, 0.12f) });
        umbrella.AddChild(new Polygon2D { Polygon = [new Vector2(-7, 0), new Vector2(-5, -3), new Vector2(-2, -4), new Vector2(2, -4), new Vector2(5, -3), new Vector2(7, 0), new Vector2(3.5f, -1), new Vector2(0, 0), new Vector2(-3.5f, -1)], Color = canopy });
        sprite.AddChild(umbrella);
        umbrellas[sprite] = umbrella;
        entities.AddChild(sprite);
        return sprite;
    }
}
