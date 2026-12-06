namespace Markwardt.CultManager;

/// <summary>
/// A few pigeons on the town square: they strut and peck about the paving, take off when somebody walks close,
/// and come back a while later. They are only for the eye, so nothing in the rules knows of them.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Pigeons : Node2D
{
    private readonly List<Bird> birds = [];
    private readonly List<Vector2> plaza = [];
    private readonly List<Vector2> walkers = [];
    private readonly IGameSession session;
    private readonly IIsometricProjection projection;
    private readonly ICrowds crowds;
    private readonly Random random;
    private readonly float scare = 2.4f;
    private float looked;
    private bool about;

    /// <summary>
    /// Initializes a new instance of the <see cref="Pigeons"/> class and puts the flock down on the square.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="crowds">Who can be seen out of doors.</param>
    public Pigeons(IGameSession session, IIsometricProjection projection, ICrowds crowds)
    {
        this.session = session;
        this.projection = projection;
        this.crowds = crowds;
        random = new Random(session.State.Seed + 11);
        TownMap town = session.Town;
        foreach (Site square in town.AllOf(SiteKind.TownSquare).Take(1))
        {
            for (int y = 0; y < square.Type.Depth; y++)
            {
                for (int x = 0; x < square.Type.Width; x++)
                {
                    GridCell cell = square.Origin.Offset(x, y);
                    if (town.Has(cell) && town.Walkable(cell) && town.GroundAt(cell) == Ground.Plaza)
                    {
                        plaza.Add(cell.Center);
                    }
                }
            }
        }

        for (int i = 0; plaza.Count > 0 && i < 7; i++)
        {
            Bird bird = new() { Position = plaza[random.Next(plaza.Count)], Wait = (float)random.NextDouble() };
            bird.Target = bird.Position;
            birds.Add(bird);
        }
    }

    /// <summary>
    /// Moves the flock on and draws it.
    /// </summary>
    /// <param name="delta">The seconds since the last call.</param>
    /// <param name="outdoors">Whether it is a day on which pigeons are about: dry and not at night.</param>
    public void Update(double delta, bool outdoors)
    {
        about = outdoors;
        if (!outdoors || birds.Count == 0)
        {
            QueueRedraw();
            return;
        }

        float step = (float)delta;
        looked -= step;
        if (looked <= 0)
        {
            looked = 0.2f;
            walkers.Clear();
            walkers.AddRange(session.State.People.Where(crowds.Visible).Select(person => person.Position));
        }

        foreach (Bird bird in birds)
        {
            Move(bird, step);
        }

        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        if (!about)
        {
            return;
        }

        foreach (Bird bird in birds.Where(bird => bird.Away <= 0))
        {
            Vector2 foot = projection.ToScreen(bird.Position).Round();
            if (bird.Flying > 0)
            {
                Fly(bird, foot);
            }
            else
            {
                Stand(bird, foot);
            }
        }
    }

    private void Move(Bird bird, float step)
    {
        if (bird.Away > 0)
        {
            bird.Away -= step;
            if (bird.Away <= 0)
            {
                bird.Position = plaza[random.Next(plaza.Count)];
                bird.Target = bird.Position;
                bird.Flying = 0;
                bird.Rise = 0;
            }

            return;
        }

        if (bird.Flying > 0)
        {
            bird.Flying -= step;
            bird.Rise += step * 70f;
            bird.Position += bird.Heading * step * 3f;
            if (bird.Flying <= 0)
            {
                bird.Away = 8f + (float)(random.NextDouble() * 10);
            }

            return;
        }

        if (walkers.Any(spot => spot.DistanceSquaredTo(bird.Position) < scare * scare))
        {
            Vector2 from = walkers.OrderBy(spot => spot.DistanceSquaredTo(bird.Position)).First();
            Vector2 away = bird.Position - from;
            bird.Heading = away.LengthSquared() < 0.01f ? new Vector2(1, -1).Normalized() : away.Normalized();
            bird.Flying = 1.8f;
            bird.Rise = 0;
            return;
        }

        bird.Wait -= step;
        if (bird.Wait <= 0)
        {
            bird.Wait = 0.4f + (float)(random.NextDouble() * 1.1);
            Vector2 next = bird.Position + new Vector2((float)((random.NextDouble() * 2.4) - 1.2), (float)((random.NextDouble() * 2.4) - 1.2));
            bird.Pecking = random.NextDouble() < 0.55;
            bird.Target = !bird.Pecking && plaza.Any(spot => spot.DistanceSquaredTo(next) < 0.3f) ? next : bird.Position;
        }

        if (bird.Position.DistanceSquaredTo(bird.Target) > 0.01f)
        {
            Vector2 way = (bird.Target - bird.Position).Normalized();
            bird.Heading = way;
            bird.Position += way * step * 1.1f;
        }
    }

    private void Stand(Bird bird, Vector2 foot)
    {
        bool right = bird.Heading.X - bird.Heading.Y >= 0;
        float bob = bird.Pecking && bird.Position.DistanceSquaredTo(bird.Target) <= 0.01f && (int)(Time.GetTicksMsec() / 180 % 2) == 0 ? 1 : 0;
        Color grey = new(0.56f, 0.58f, 0.64f);
        Color dark = new(0.34f, 0.35f, 0.42f);
        int face = right ? 1 : -1;
        DrawRect(new Rect2(foot + new Vector2(-3, -1), new Vector2(6, 1)), new Color(0, 0, 0, 0.18f));
        DrawRect(new Rect2(foot + new Vector2(-2, -4), new Vector2(4, 2)), grey);
        DrawRect(new Rect2(foot + new Vector2(-1, -3), new Vector2(2, 1)), dark);
        DrawRect(new Rect2(foot + new Vector2(right ? 2 : -4, -5 + bob), new Vector2(2, 2)), dark);
        DrawRect(new Rect2(foot + new Vector2((right ? 3 : -4) + (face > 0 ? 1 : 0), -4 + bob), new Vector2(1, 1)), new Color(0.9f, 0.7f, 0.3f));
        DrawRect(new Rect2(foot + new Vector2(right ? -3 : 2, -3), new Vector2(1, 1)), dark);
        DrawRect(new Rect2(foot + new Vector2(-1, -2), new Vector2(1, 1)), new Color(0.8f, 0.45f, 0.45f));
        DrawRect(new Rect2(foot + new Vector2(1, -2), new Vector2(1, 1)), new Color(0.8f, 0.45f, 0.45f));
    }

    private void Fly(Bird bird, Vector2 foot)
    {
        Vector2 up = foot - new Vector2(0, 6 + bird.Rise);
        float fade = Math.Clamp(bird.Flying / 0.8f, 0f, 1f);
        Color grey = new(0.6f, 0.62f, 0.68f, fade);
        float flap = MathF.Sin((float)(Time.GetTicksMsec() / 1000.0 * 22f) + (bird.Position.X * 3f));
        DrawRect(new Rect2(up + new Vector2(-1, 0), new Vector2(3, 1)), grey);
        DrawRect(new Rect2(up + new Vector2(-3, flap > 0 ? -2 : 1), new Vector2(2, 1)), grey);
        DrawRect(new Rect2(up + new Vector2(2, flap > 0 ? -2 : 1), new Vector2(2, 1)), grey);
    }

    private sealed class Bird
    {
        public Vector2 Position { get; set; }

        public Vector2 Target { get; set; }

        public Vector2 Heading { get; set; } = new(1, 0);

        public float Wait { get; set; }

        public float Flying { get; set; }

        public float Rise { get; set; }

        public float Away { get; set; }

        public bool Pecking { get; set; }
    }
}
