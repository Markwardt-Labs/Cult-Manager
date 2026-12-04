namespace Markwardt.CultManager;

/// <summary>
/// The scene of play: the world with the interface over it. Time only passes while it is showing.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class GameView : Node
{
    /// <summary>Gets time.</summary>
    [Inject]
    public required IGameClock Clock { get; init; }

    /// <summary>Gets the simulation.</summary>
    [Inject]
    public required ISimulation Simulation { get; init; }

    /// <summary>Gets what the player is looking at.</summary>
    [Inject]
    public required IAttention Attention { get; init; }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        // Tidied on the way out: on the way in the children, which may already hold time, are ready first.
        Simulation.Reset();
        Attention.Close();
        Clock.Speed = 1;
    }
}
