namespace Markwardt.CultManager;

/// <summary>
/// A flock of birds crossing the sky.
/// </summary>
/// <param name="Birds">Where each bird is, in the area it was asked for.</param>
/// <param name="Flap">How far the wings are lifted, from -1 to 1.</param>
internal readonly record struct Flight(IReadOnlyList<Vector2> Birds, float Flap);

/// <summary>
/// When birds cross the sky and where they are, worked out from the time alone so that none need be remembered.
/// </summary>
internal interface IFlights
{
    /// <summary>
    /// Gets the flock that is crossing at a moment, if any does.
    /// </summary>
    /// <param name="time">The seconds since the sky began to be drawn.</param>
    /// <param name="area">The size of the sky.</param>
    /// <returns>The flight, or null while the sky is empty.</returns>
    Flight? At(double time, Vector2 area);
}

/// <inheritdoc />
internal sealed class Flights : IFlights
{
    private readonly double crossing = 45;
    private readonly int birds = 5;

    /// <inheritdoc />
    public Flight? At(double time, Vector2 area)
    {
        long turn = (long)Math.Floor(time / crossing);
        if (Scatter(turn, 1) > 0.34f)
        {
            return null;
        }

        float progress = (float)((time / crossing) - turn);
        float height = 30f + (Scatter(turn, 2) * area.Y * 0.35f);
        float lead = -40f + (progress * (area.X + 120f));
        List<Vector2> flock = [];
        for (int i = 0; i < birds; i++)
        {
            flock.Add(new Vector2(lead - (i * 13f), height + ((i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * 7f)));
        }

        return new Flight(flock, MathF.Sin((float)time * 9f));
    }

    private float Scatter(long turn, int salt)
    {
        float value = MathF.Sin(((turn % 4096) * 12.9898f) + (salt * 78.233f)) * 43758.5453f;
        return value - MathF.Floor(value);
    }
}
