namespace Markwardt.CultManager;

/// <summary>
/// Draws everybody who is out of doors, strangers passing through included.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class ActorsView(IShelf shelf, IGameSession session, IIsometricProjection projection, ICrowds crowds, IBattlefield battlefield, IEncounters encounters, Node entities, ILivery livery)
{
    private readonly Dictionary<int, Sprite2D> sprites = [];
    private readonly Dictionary<int, (Vector2 At, float Walked)> strides = [];
    private readonly Dictionary<int, Vector2> asides = [];
    private double time;

    /// <summary>
    /// Gets where a person's feet are drawn.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The world pixel.</returns>
    public Vector2 Feet(Person person)
        => (projection.ToScreen(person.Position) + asides.GetValueOrDefault(person.Id)).Round();

    /// <summary>
    /// Finds who is drawn under a world pixel.
    /// </summary>
    /// <param name="point">The world pixel.</param>
    /// <returns>The identifier, or -1.</returns>
    public int Pick(Vector2 point)
        => sprites
            .Where(pair => pair.Key >= 0 && pair.Value.Visible && new Rect2(pair.Value.Position - new Vector2(8, 22), new Vector2(16, 25)).HasPoint(point))
            .OrderByDescending(pair => pair.Value.Position.Y)
            .Select(pair => pair.Key)
            .FirstOrDefault(-1);

    /// <summary>
    /// Moves the figures to match the town.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    public void Update(double seconds)
    {
        time += seconds;
        HashSet<int> fighting = [.. battlefield.Current?.Fighters.Select(fighter => fighter.Person) ?? []];
        foreach (int gone in sprites.Keys.Where(id => id < 0 && encounters.Passersby.All(passing => passing.Id != id)).ToList())
        {
            sprites[gone].QueueFree();
            sprites.Remove(gone);
            asides.Remove(gone);
            strides.Remove(gone);
        }

        foreach (Person person in session.State.People.Concat(encounters.Passersby))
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
            sprite.Position = Feet(person);
            float walked = Stride(person);
            int column = person.IsMoving ? 1 + ((int)(walked * 4.5f) % 4) : person.Pose.Column(time, person.Id, person.Partner);

            sprite.RegionRect = new Rect2(column * 12, ((person.Look * 4) + (int)person.Facing) * 20, 12, 20);
            sprite.GetNode<ColorRect>("Pip").Visible = person.IsFollower;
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
        Sprite2D sprite = new() { Texture = livery.People, RegionEnabled = true, Centered = false, Offset = new Vector2(-6, -19) };
        if (person.IsProphet)
        {
            sprite.AddChild(new Sprite2D { Texture = shelf.Get<Texture2D>(TextureKeys.Marker), ShowBehindParent = true, Scale = new Vector2(0.5f, 0.5f) });
        }

        sprite.AddChild(new ColorRect { Name = "Pip", Position = new Vector2(-1, -23), Size = new Vector2(2, 3), Color = new Color(0.95f, 0.2f, 0.25f), Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore });
        entities.AddChild(sprite);
        return sprite;
    }
}
