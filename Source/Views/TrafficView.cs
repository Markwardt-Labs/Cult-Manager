namespace Markwardt.CultManager;

/// <summary>
/// Draws the cars, and lights the lamps they obey.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class TrafficView
{
    private readonly IShelf shelf;
    private readonly IIsometricProjection projection;
    private readonly IRoadway roadway;
    private readonly IBattlefield battlefield;
    private readonly Node entities;
    private readonly List<Sprite2D> sprites = [];
    private readonly List<(Sprite2D Sprite, int Street, int Crossing, int Left)> lamps = [];
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="TrafficView"/> class. The poles must already stand, so
    /// that the lamps are drawn over them.
    /// </summary>
    /// <param name="shelf">Assets.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="roadway">The traffic.</param>
    /// <param name="battlefield">Fights.</param>
    /// <param name="town">The town, for its traffic lights.</param>
    /// <param name="streets">The town's streets.</param>
    /// <param name="entities">The y-sorted layer.</param>
    public TrafficView(IShelf shelf, IIsometricProjection projection, IRoadway roadway, IBattlefield battlefield, TownMap town, IReadOnlyList<Street> streets, Node entities)
    {
        this.shelf = shelf;
        this.projection = projection;
        this.roadway = roadway;
        this.battlefield = battlefield;
        this.entities = entities;
        Texture2D pole = shelf.Get<Texture2D>(TextureKeys.Prop(PropKind.TrafficLight));
        foreach (Prop prop in town.Props.Where(prop => prop.Kind == PropKind.TrafficLight))
        {
            int east = Enumerable.Range(0, streets.Count).First(i => streets[i].AlongX && prop.Cell.Y >= streets[i].Start && prop.Cell.Y < streets[i].End);
            int south = Enumerable.Range(0, streets.Count).First(i => !streets[i].AlongX && prop.Cell.X >= streets[i].Start && prop.Cell.X < streets[i].End);
            List<Sprite2D> faces = Strips.Add(entities, pole, projection.FootprintAnchor(prop.Cell, 1, 1), 1);
            foreach (Sprite2D face in faces)
            {
                face.Texture = shelf.Get<Texture2D>(TextureKeys.Lamps);
            }

            // The left face of the head looks at the street along Y, the right face at the street along X.
            lamps.Add((faces[0], south, east, 0));
            lamps.Add((faces[1], east, south, 16));
        }
    }

    /// <summary>
    /// Moves the cars to match the traffic.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    /// <param name="tint">The tint of the world, which lit lamps shine through.</param>
    public void Update(double seconds, Color tint)
    {
        time += seconds;
        Color bright = new(1f / Math.Max(tint.R, 0.25f), 1f / Math.Max(tint.G, 0.25f), 1f / Math.Max(tint.B, 0.25f));
        foreach ((Sprite2D sprite, int street, int crossing, int left) in lamps)
        {
            sprite.RegionRect = sprite.RegionRect with { Position = new Vector2(((int)roadway.LampFor(street, crossing) * 32) + left, 0) };
            sprite.Modulate = bright;
        }

        while (sprites.Count < roadway.Cars.Count)
        {
            Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Cars), RegionEnabled = true, Centered = false, Offset = new Vector2(-32, -34) };
            entities.AddChild(sprite);
            sprites.Add(sprite);
        }

        for (int i = 0; i < sprites.Count; i++)
        {
            sprites[i].Visible = i < roadway.Cars.Count;
            if (!sprites[i].Visible)
            {
                continue;
            }

            Car car = roadway.Cars[i];
            // The cruisers flash their lights while there is trouble.
            int row = car.Kind == 7 && battlefield.Current is not null ? 7 + ((int)(time * 6) % 2) : car.Kind;
            sprites[i].RegionRect = new Rect2((int)roadway.FacingOf(car) * 64, row * 48, 64, 48);
            sprites[i].Position = projection.ToScreen(roadway.PositionOf(car)).Round();
        }
    }
}
