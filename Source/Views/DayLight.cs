namespace Markwardt.CultManager;

/// <summary>
/// The color of the light through the day.
/// </summary>
internal interface IDayLight
{
    /// <summary>
    /// Gets the tint of the world at a time of day.
    /// </summary>
    /// <param name="clock">The minute of the day.</param>
    /// <returns>The tint.</returns>
    Color Tint(double clock);

    /// <summary>
    /// Gets how dark it is, 0 by day to 1 at night.
    /// </summary>
    /// <param name="clock">The minute of the day.</param>
    /// <returns>The darkness.</returns>
    float Darkness(double clock);
}

/// <inheritdoc />
internal sealed class DayLight : IDayLight
{
    private readonly Color night = new(0.42f, 0.43f, 0.68f);
    private readonly (double Hour, Color Color)[] keys;

    /// <summary>
    /// Initializes a new instance of the <see cref="DayLight"/> class.
    /// </summary>
    public DayLight()
        => keys =
        [
            (0, night), (5, night), (6.5, new Color(0.92f, 0.76f, 0.72f)), (8, Colors.White), (17, Colors.White),
            (19, new Color(1f, 0.78f, 0.62f)), (21, night), (24, night),
        ];

    /// <inheritdoc />
    public Color Tint(double clock)
    {
        double hour = Math.Clamp(clock / 60, 0, 24);
        for (int i = 1; i < keys.Length; i++)
        {
            if (hour <= keys[i].Hour)
            {
                return keys[i - 1].Color.Lerp(keys[i].Color, (float)((hour - keys[i - 1].Hour) / (keys[i].Hour - keys[i - 1].Hour)));
            }
        }

        return night;
    }

    /// <inheritdoc />
    public float Darkness(double clock)
        => Math.Clamp((1f - Tint(clock).R) / (1f - night.R), 0f, 1f);
}
