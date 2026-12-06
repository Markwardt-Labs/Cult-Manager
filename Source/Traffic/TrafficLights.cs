namespace Markwardt.CultManager;

/// <summary>
/// The timing of the lights where the streets cross.
/// </summary>
internal interface ITrafficLights
{
    /// <summary>
    /// Gets what the light shows to a street at one of its crossings.
    /// </summary>
    /// <param name="street">The street that is looking, an index into the planner's streets.</param>
    /// <param name="crossing">The street it meets there.</param>
    /// <param name="seconds">Seconds of driving since the town was first seen.</param>
    /// <returns>The lamp that is lit.</returns>
    Lamp At(int street, int crossing, double seconds);
}

/// <inheritdoc />
internal sealed class TrafficLights(IGameSession session) : ITrafficLights
{
    private readonly double green = 9;
    private readonly double amber = 2;

    // Long enough for a car that crossed the line on amber to be clear of the widest junction.
    private readonly double clear = 2.5;

    /// <inheritdoc />
    public Lamp At(int street, int crossing, double seconds)
    {
        bool alongX = session.Town.Streets[street].AlongX;
        (int east, int south) = alongX ? (street, crossing) : (crossing, street);
        double turn = green + amber + clear;
        // Junctions are out of step with each other, as in a real town.
        double phase = (seconds + (((east * 7) + (south * 11)) % (turn * 2)) + (alongX ? 0 : turn)) % (turn * 2);
        return phase < green ? Lamp.Green : phase < green + amber ? Lamp.Amber : Lamp.Red;
    }
}
