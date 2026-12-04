namespace Markwardt.CultManager;

/// <summary>
/// Draws the cars.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class TrafficView(IShelf shelf, IIsometricProjection projection, IRoadway roadway, IBattlefield battlefield, Node entities)
{
    private readonly List<Sprite2D> sprites = [];
    private double time;

    /// <summary>
    /// Moves the cars to match the traffic.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    public void Update(double seconds)
    {
        time += seconds;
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
