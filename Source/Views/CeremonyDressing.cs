namespace Markwardt.CultManager;

/// <summary>
/// The decorations of one ceremony: candles with flickering flames, the cult's banners, a lit circle and sparks
/// rising from it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class CeremonyDressing
{
    private readonly List<Node> nodes = [];
    private readonly List<Sprite2D> flames = [];
    private readonly List<ColorRect> sparks = [];
    private readonly Sprite2D? pool;
    private readonly Vector2 center;
    private readonly float spread;
    private readonly Color color;
    private readonly float strength;
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="CeremonyDressing"/> class and puts everything out.
    /// </summary>
    /// <param name="livery">The pictures in the cult's colours.</param>
    /// <param name="ceremony">What is held, which sets the color and how much of it there is.</param>
    /// <param name="floor">The layer for flat things.</param>
    /// <param name="things">The y-sorted layer.</param>
    /// <param name="above">The layer over everything.</param>
    /// <param name="center">The middle of it, in pixels.</param>
    /// <param name="candles">Where candles stand, in pixels.</param>
    /// <param name="banners">Where banners are planted, in pixels.</param>
    /// <param name="spread">Half the width of the lit ground, in pixels.</param>
    /// <param name="circle">Whether a ritual circle is laid down.</param>
    public CeremonyDressing(ILivery livery, Ceremony ceremony, Node floor, Node things, Node above, Vector2 center, IReadOnlyList<Vector2> candles, IReadOnlyList<Vector2> banners, float spread, bool circle)
    {
        this.center = center;
        this.spread = spread;
        (color, strength) = ceremony switch
        {
            Ceremony.Dark => (new Color(0.7f, 0.35f, 1f), 1f),
            Ceremony.Rite => (new Color(1f, 0.3f, 0.3f), 0.8f),
            Ceremony.Meeting => (new Color(1f, 0.82f, 0.4f), 0.55f),
            _ => (new Color(1f, 0.65f, 0.3f), 0.45f),
        };
        Texture2D glow = Glow();
        if (circle)
        {
            // The painted circle is 128 pixels across, laid with its middle on the middle.
            Texture2D drawn = livery.Prop(PropKind.RitualCircle);
            float scale = Math.Min(1f, spread * 2 / drawn.GetWidth());
            Add(floor, new Sprite2D { Texture = drawn, Centered = false, Scale = new(scale, scale), Position = center + (new Vector2(-drawn.GetWidth() / 2f, 32 - drawn.GetHeight()) * scale) });
        }

        pool = Add(floor, new Sprite2D { Texture = glow, Position = center, Scale = new(spread / 24f, spread / 24f), Material = Additive() });
        Texture2D candle = livery.Prop(PropKind.Candles);
        foreach (Vector2 at in candles)
        {
            Add(things, new Sprite2D { Texture = candle, Centered = false, Position = at, Offset = new(-16, 8 - candle.GetHeight()) });
            flames.Add(Add(above, new Sprite2D { Texture = glow, Position = at - new Vector2(0, 9), Scale = new(0.45f, 0.45f), Material = Additive() }));
        }

        foreach (Vector2 at in banners)
        {
            Add(things, new Line2D { Points = [at, at - new Vector2(0, 40)], Width = 2, DefaultColor = new Color(0.25f, 0.17f, 0.12f) });
            Add(things, new Sprite2D { Texture = livery.Banner(), Centered = false, Position = at - new Vector2(10, 40) });
        }

        int count = (int)(24 * strength);
        for (int i = 0; i < count; i++)
        {
            sparks.Add(Add(above, new ColorRect { Size = new Vector2(2, 2), Color = color, MouseFilter = Control.MouseFilterEnum.Ignore }));
        }
    }

    /// <summary>
    /// Takes everything away.
    /// </summary>
    public void Remove()
    {
        foreach (Node node in nodes.Where(GodotObject.IsInstanceValid))
        {
            node.QueueFree();
        }

        nodes.Clear();
    }

    /// <summary>
    /// Flickers the flames, breathes the light and carries the sparks up.
    /// </summary>
    /// <param name="delta">Real seconds that passed.</param>
    /// <param name="tint">The tint of the world, which the light must not be darkened by.</param>
    public void Update(double delta, Color tint)
    {
        time += delta;
        Color bright = new(1f / Math.Max(tint.R, 0.25f), 1f / Math.Max(tint.G, 0.25f), 1f / Math.Max(tint.B, 0.25f));
        if (pool is not null)
        {
            float breath = 0.75f + (0.25f * (float)Math.Sin(time * 2.2));
            pool.Modulate = new Color(color.R * bright.R, color.G * bright.G, color.B * bright.B, strength * breath * 0.55f);
        }

        for (int i = 0; i < flames.Count; i++)
        {
            float flicker = 0.7f + (0.2f * (float)Math.Sin((time * 11) + (i * 1.7))) + (0.1f * (float)Math.Sin((time * 23) + i));
            flames[i].Modulate = new Color(1f * bright.R, 0.7f * bright.G, 0.3f * bright.B, flicker);
        }

        for (int i = 0; i < sparks.Count; i++)
        {
            float rise = (float)(((time * 0.3) + (i * 0.618)) % 1.0);
            float angle = (i * 2.4f) + ((float)time * 0.4f);
            float reach = spread * (0.25f + (0.65f * ((i * 0.37f) % 1f))) * (1f - (rise * 0.5f));
            sparks[i].Position = (center + new Vector2(MathF.Cos(angle) * reach, (MathF.Sin(angle) * reach / 2) - (rise * 52 * (0.5f + strength)))).Round();
            sparks[i].Modulate = new Color(bright.R, bright.G, bright.B, (1f - rise) * Math.Min(1f, rise * 6));
        }
    }

    private T Add<T>(Node parent, T node)
        where T : Node
    {
        parent.AddChild(node);
        nodes.Add(node);
        return node;
    }

    private CanvasItemMaterial Additive()
        => new() { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };

    // A round pool of light in stepped bands, in keeping with the pixel art.
    private Texture2D Glow()
    {
        Image image = Image.CreateEmpty(48, 24, false, Image.Format.Rgba8);
        for (int y = 0; y < 24; y++)
        {
            for (int x = 0; x < 48; x++)
            {
                float distance = new Vector2((x - 23.5f) / 24f, (y - 11.5f) / 12f).Length();
                image.SetPixel(x, y, new Color(1, 1, 1, MathF.Ceiling(Math.Max(0f, 1f - distance) * 4f) / 4f * 0.7f));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
