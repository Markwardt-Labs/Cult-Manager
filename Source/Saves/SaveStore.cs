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
    /// Reads the saved game, or the one before it where the latest cannot be used.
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
    public bool Exists => File.Exists(options.Path) || File.Exists(Backup);

    private string Backup => options.Path + ".bak";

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
        ReadOnlyMemory<byte> text = JsonSerializer.SerializeToUtf8Bytes(state, format);
        await gate.WaitAsync(cancellation);
        try
        {
            string draft = options.Path + ".new";
            await using (FileStream stream = new(draft, FileMode.Create, System.IO.FileAccess.Write, FileShare.None, 4096, true))
            {
                await stream.WriteAsync(text, cancellation);
                // Down on the disk before it takes the old one's place, or a power cut could leave neither. Away from
                // the game's own thread, which a slow disk would otherwise stop.
                await Task.Run(() => stream.Flush(true), cancellation);
            }

            if (File.Exists(options.Path))
            {
                File.Replace(draft, options.Path, Backup);
            }
            else
            {
                File.Move(draft, options.Path);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<GameState?> Read(CancellationToken cancellation = default)
        => await Open(options.Path, cancellation) ?? await Open(Backup, cancellation);

    private async Task<GameState?> Open(string path, CancellationToken cancellation = default)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            GameState? state = JsonSerializer.Deserialize<GameState>(await File.ReadAllTextAsync(path, cancellation), format);
            // A game saved with other rules cannot be carried over, so only games saved with these open.
            return state is { Version: 7, People.Count: > 0 } ? state : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
