namespace Markwardt.CultManager;

/// <summary>
/// One ring spreading on a wet surface.
/// </summary>
/// <param name="Position">Where it is, in the area it was asked for.</param>
/// <param name="Radius">How far it has spread.</param>
/// <param name="Fade">How much of it is left to see, 1 at first and 0 when it is gone.</param>
internal readonly record struct Ripple(Vector2 Position, float Radius, float Fade);

/// <summary>
/// Where the rain's rings are and how far along, worked out from the time alone so that none need be remembered.
/// </summary>
internal interface IRipples
{
    /// <summary>
    /// Gets a repeatable number from 0 to 1 for something numbered, such as a drop or a bank of fog.
    /// </summary>
    /// <param name="index">The number of the thing.</param>
    /// <param name="salt">Tells one use of the same number from another.</param>
    /// <returns>The number.</returns>
    float Scatter(int index, int salt);

    /// <summary>
    /// Gets how a ring is at a moment. Each ring lives out its life and then starts again somewhere else.
    /// </summary>
    /// <param name="index">The number of the ring.</param>
    /// <param name="time">The seconds since the rain began to be drawn.</param>
    /// <param name="area">The size of the area the rings fall in.</param>
    /// <returns>The ring.</returns>
    Ripple At(int index, double time, Vector2 area);
}

/// <inheritdoc />
internal sealed class Ripples : IRipples
{
    private readonly double rate = 1.8;
    private readonly float reach = 5f;

    /// <inheritdoc />
    public float Scatter(int index, int salt)
    {
        float value = MathF.Sin((index * 12.9898f) + (salt * 78.233f)) * 43758.5453f;
        return value - MathF.Floor(value);
    }

    /// <inheritdoc />
    public Ripple At(int index, double time, Vector2 area)
    {
        double cycle = (time * rate) + Scatter(index, 4);
        double round = Math.Floor(cycle);
        float phase = (float)(cycle - round);
        int salt = 10 + (int)(round % 500 * 2);
        return new Ripple(new Vector2(Scatter(index, salt) * area.X, Scatter(index, salt + 1) * area.Y), 1f + ((reach - 1f) * phase), 1f - phase);
    }
}
