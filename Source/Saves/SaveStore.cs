namespace Markwardt.CultManager;

/// <summary>
/// Keeps the saved game on disk.
/// </summary>
internal interface ISaveStore
{
    /// <summary>
    /// Gets whether there is a saved game.
    /// </summary>
    bool Exists { get; }

    /// <summary>
    /// Works out ahead of time, away from the game's own thread, how a game is written down. The first write would
    /// otherwise stop the game while it did.
    /// </summary>
    /// <param name="cancellation">Stops it before it starts.</param>
    /// <returns>Completes when ready.</returns>
    Task Prepare(CancellationToken cancellation = default);

    /// <summary>
    /// Writes a game.
    /// </summary>
    /// <param name="state">The game.</param>
    /// <param name="cancellation">Stops the write.</param>
    /// <returns>Completes when written.</returns>
    Task Write(GameState state, CancellationToken cancellation = default);

    /// <summary>
    /// Reads the saved game.
    /// </summary>
    /// <param name="cancellation">Stops the read.</param>
    /// <returns>The game, or null if there is none that can be used.</returns>
    Task<GameState?> Read(CancellationToken cancellation = default);
}

/// <inheritdoc />
internal sealed class SaveStore(SaveOptions options) : ISaveStore
{
    private readonly JsonSerializerOptions format = new() { Converters = { new JsonStringEnumConverter() } };
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <inheritdoc />
    public bool Exists => File.Exists(options.Path);

    /// <inheritdoc />
    public Task Prepare(CancellationToken cancellation = default)
        => Task.Run(
            () =>
            {
                // One of everything a game holds a list of, so that each kind is met.
                GameState sample = new()
                {
                    People = [new()],
                    Missions = [new()],
                    Skirmishes = [new() { Fighters = { new() } }],
                    Journal = [new() { Text = string.Empty, Minutes = 0, Tone = Tone.Plain }],
                    Outings = { [MissionKind.Rally] = new() { Site = 0, Members = [] } },
                    Happening = new() { Kind = default, Person = 0 },
                };
                JsonSerializer.Serialize(sample, format);
            },
            cancellation);

    /// <inheritdoc />
    public async Task Write(GameState state, CancellationToken cancellation = default)
    {
        // Serialized before anything is awaited, so the game cannot change halfway through.
        string text = JsonSerializer.Serialize(state, format);
        await gate.WaitAsync(cancellation);
        try
        {
            string draft = options.Path + ".new";
            await File.WriteAllTextAsync(draft, text, cancellation);
            File.Move(draft, options.Path, true);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<GameState?> Read(CancellationToken cancellation = default)
    {
        if (!Exists)
        {
            return null;
        }

        try
        {
            GameState? state = JsonSerializer.Deserialize<GameState>(await File.ReadAllTextAsync(options.Path, cancellation), format);
            // A game saved with other rules cannot be carried over, so only games saved with these open.
            return state is { Version: 5, People.Count: > 0 } ? state : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
