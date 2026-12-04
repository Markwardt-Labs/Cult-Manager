namespace Markwardt.CultManager;

/// <summary>
/// The weather over the town. It follows from the town's seed and the time, so it is never saved
/// and a game always has the same sky at the same hour.
/// </summary>
internal interface IWeather
{
    /// <summary>
    /// Gets the sky at this moment.
    /// </summary>
    Sky Now { get; }

    /// <summary>
    /// Gets the game minute at which the sky next changes.
    /// </summary>
    double Changes { get; }

    /// <summary>
    /// Gets the sky at a time.
    /// </summary>
    /// <param name="minutes">The game minute.</param>
    /// <returns>The sky.</returns>
    Sky At(double minutes);
}

/// <inheritdoc />
internal sealed class Weather(IGameSession session) : IWeather
{
    private readonly int spell = 360;
    private readonly int rainChance = 18;
    private readonly int morningFogChance = 20;

    /// <inheritdoc />
    public Sky Now => At(session.State.Minutes);

    /// <inheritdoc />
    public double Changes
    {
        get
        {
            Sky sky = Now;
            double next = (Math.Floor(session.State.Minutes / spell) + 1) * spell;
            // Spells that bring more of the same run together; a week is far longer than any does.
            for (int i = 0; i < 28 && At(next) == sky; i++)
            {
                next += spell;
            }

            return next;
        }
    }

    /// <inheritdoc />
    public Sky At(double minutes)
    {
        int block = (int)(minutes / spell);
        // The first day stays clear, while there is still everything else to learn.
        if (block < 1440 / spell)
        {
            return Sky.Clear;
        }

        uint roll = Hash(session.State.Seed, block) % 100;
        if (roll < rainChance)
        {
            return Sky.Rain;
        }

        // Fog gathers only in the small hours and the morning.
        bool early = block % (1440 / spell) < 2;
        return early && roll < rainChance + morningFogChance ? Sky.Fog : Sky.Clear;
    }

    private uint Hash(int seed, int block)
    {
        unchecked
        {
            uint h = ((uint)seed * 374761393u) + ((uint)block * 668265263u) + 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }
}
