namespace Markwardt.CultManager;

/// <summary>
/// Rain and fog over the world, drawn in screen space and eased in and out as the sky changes.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class WeatherView : Node2D
{
    private readonly float easing = 4f;
    private readonly int area = 600;
    private readonly int banks = 12;
    private readonly int shadows = 4;
    private readonly int ripplesPerArea = 9000;
    private readonly Texture2D bank;
    private readonly IRipples ripples = new Ripples();
    private readonly IFlights flights = new Flights();
    private float rain;
    private float fog;
    private double time;
    private Color light = Colors.White;

    /// <summary>
    /// Initializes a new instance of the <see cref="WeatherView"/> class.
    /// </summary>
    /// <param name="sky">The sky as the world is first shown, which is not eased into.</param>
    public WeatherView(Sky sky)
    {
        rain = sky == Sky.Rain ? 1f : 0f;
        fog = sky == Sky.Fog ? 1f : 0f;
        bank = Bank();
    }

    /// <summary>
    /// Gets or sets whether the weather is left plain: rain and fog only, with no rings, birds or cloud shadows.
    /// </summary>
    public bool Plain { get; set; }

    /// <summary>
    /// Gets how wet the ground is, 0 to 1.
    /// </summary>
    public float Wet => rain;

    /// <summary>
    /// Gets how much the weather has dimmed the day, 0 to 1.
    /// </summary>
    public float Gloom => Math.Max(rain, fog);

    /// <summary>
    /// Moves the weather on.
    /// </summary>
    /// <param name="seconds">Real seconds that passed.</param>
    /// <param name="sky">The sky now.</param>
    /// <param name="daylight">The tint of the hour, which fog takes on.</param>
    public void Update(double seconds, Sky sky, Color daylight)
    {
        time += seconds;
        light = daylight;
        rain = Mathf.MoveToward(rain, sky == Sky.Rain ? 1f : 0f, (float)seconds / easing);
        fog = Mathf.MoveToward(fog, sky == Sky.Fog ? 1f : 0f, (float)seconds / easing);
        QueueRedraw();
    }

    /// <summary>
    /// Dims the light of the hour for the weather.
    /// </summary>
    /// <param name="daylight">The tint of the hour.</param>
    /// <returns>The tint of the world.</returns>
    public Color Shade(Color daylight)
        => daylight * Colors.White.Lerp(new Color(0.74f, 0.78f, 0.88f), rain) * Colors.White.Lerp(new Color(0.9f, 0.91f, 0.94f), fog);

    /// <inheritdoc />
    public override void _Draw()
    {
        Vector2 size = GetViewportRect().Size;
        float sun = Math.Clamp((light.R - 0.42f) / 0.58f, 0f, 1f) * (1f - Gloom);
        if (sun > 0.05f && !Plain)
        {
            Vector2 stretch = new(3f, 3f);
            Vector2 span = size + (bank.GetSize() * stretch);
            DrawSetTransform(Vector2.Zero, 0f, stretch);
            for (int i = 0; i < shadows; i++)
            {
                float x = ((Scatter(i + 40, 1) * span.X) + ((float)time * (2f + (Scatter(i + 40, 3) * 3f)))) % span.X;
                DrawTexture(bank, (new Vector2(x, Scatter(i + 40, 2) * span.Y) - (bank.GetSize() * stretch)) / stretch, new Color(0f, 0f, 0.1f, 0.09f * sun));
            }

            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }

        if (sun > 0.7f && !Plain && flights.At(time, size) is Flight flight)
        {
            Color wing = new(0.1f, 0.1f, 0.14f, 0.55f * sun);
            foreach (Vector2 bird in flight.Birds)
            {
                float lift = (flight.Flap * 2f) - 1f;
                DrawLine(bird, bird + new Vector2(-4f, lift), wing, 1f);
                DrawLine(bird, bird + new Vector2(4f, lift), wing, 1f);
            }
        }

        if (fog > 0f)
        {
            Color mist = new(0.74f * light.R, 0.77f * light.G, 0.82f * light.B);
            DrawRect(new Rect2(Vector2.Zero, size), mist with { A = 0.2f * fog });
            for (int i = 0; i < banks; i++)
            {
                Vector2 span = size + bank.GetSize();
                float x = ((Scatter(i, 1) * span.X) + ((float)time * (4f + (Scatter(i, 3) * 6f)))) % span.X;
                DrawTexture(bank, new Vector2(x, Scatter(i, 2) * span.Y) - bank.GetSize(), mist with { A = 0.35f * fog });
            }
        }

        if (rain > 0f)
        {
            Color water = new(0.72f, 0.8f, 0.95f, (0.2f + (0.2f * light.R)) * rain);
            int drops = (int)(size.X * size.Y / area);
            for (int i = 0; i < drops; i++)
            {
                float fall = 240f + (Scatter(i, 3) * 90f);
                Vector2 from = new(
                    ((Scatter(i, 1) * size.X) + ((float)time * 45f)) % size.X,
                    ((Scatter(i, 2) * size.Y) + ((float)time * fall)) % size.Y);
                DrawLine(from, from + new Vector2(1.2f, 6f), water, 1f);
            }

            int rings = Plain ? 0 : (int)(size.X * size.Y / ripplesPerArea);
            for (int i = 0; i < rings; i++)
            {
                Ripple ring = ripples.At(i, time, size);
                DrawSetTransform(ring.Position, 0f, new Vector2(1f, 0.5f));
                DrawArc(Vector2.Zero, ring.Radius, 0f, Mathf.Tau, 10, water with { A = water.A * ring.Fade }, 1f);
            }

            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
    }

    private float Scatter(int index, int salt)
        => ripples.Scatter(index, salt);

    private Texture2D Bank()
    {
        Image image = Image.CreateEmpty(192, 80, false, Image.Format.Rgba8);
        for (int y = 0; y < image.GetHeight(); y++)
        {
            for (int x = 0; x < image.GetWidth(); x++)
            {
                float distance = new Vector2((x - 95.5f) / 96f, (y - 39.5f) / 40f).Length();
                // Stepped bands keep the fog in keeping with the pixel art.
                image.SetPixel(x, y, new Color(1, 1, 1, MathF.Ceiling(Math.Max(0f, 1f - distance) * 6f) / 6f * 0.7f));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
