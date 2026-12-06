namespace Markwardt.CultManager;

/// <summary>
/// Keeps every cult's saved game on disk, a file each, so that a new cult never writes over an old one.
/// </summary>
internal interface ISaveStore
{
    /// <summary>
    /// Gets whether there is any saved game.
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
    /// Writes a game to the file of its own cult, giving it one if it has none yet.
    /// </summary>
    /// <param name="state">The game.</param>
    /// <param name="cancellation">Stops the write.</param>
    /// <returns>Completes when written.</returns>
    Task Write(GameState state, CancellationToken cancellation = default);

    /// <summary>
    /// Reads the game last written that can be used, or the one before it where the latest of a cult cannot be.
    /// </summary>
    /// <param name="cancellation">Stops the read.</param>
    /// <returns>The game, or null if there is none that can be used.</returns>
    Task<GameState?> Read(CancellationToken cancellation = default);

    /// <summary>
    /// Reads one cult's game, or the one before it where the latest cannot be used.
    /// </summary>
    /// <param name="id">Which cult.</param>
    /// <param name="cancellation">Stops the read.</param>
    /// <returns>The game, or null if it cannot be used.</returns>
    Task<GameState?> Open(string id, CancellationToken cancellation = default);

    /// <summary>
    /// Lists every cult that has been saved.
    /// </summary>
    /// <param name="cancellation">Stops the read.</param>
    /// <returns>The cults, the one played last first.</returns>
    Task<IReadOnlyList<SavedGame>> List(CancellationToken cancellation = default);

    /// <summary>
    /// Throws a cult's saved game away.
    /// </summary>
    /// <param name="id">Which cult.</param>
    /// <param name="cancellation">Stops it.</param>
    /// <returns>Completes when gone.</returns>
    Task Delete(string id, CancellationToken cancellation = default);
}

/// <inheritdoc />
internal sealed class SaveStore : ISaveStore
{
    private readonly SaveOptions options;
    private readonly JsonSerializerOptions format = new() { Converters = { new JsonStringEnumConverter() } };
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveStore"/> class.
    /// </summary>
    /// <param name="options">Where the games are kept.</param>
    public SaveStore(SaveOptions options)
    {
        this.options = options;
        if (options.Legacy is string old && (File.Exists(old) || File.Exists(old + ".bak")))
        {
            Directory.CreateDirectory(options.Folder);
            string target = Path.Combine(options.Folder, "first.json");
            if (!File.Exists(target) && File.Exists(old))
            {
                File.Move(old, target);
            }

            if (!File.Exists(target + ".bak") && File.Exists(old + ".bak"))
            {
                File.Move(old + ".bak", target + ".bak");
            }
        }
    }

    /// <inheritdoc />
    public bool Exists => Cults().Any();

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
        if (string.IsNullOrEmpty(state.Id))
        {
            state.Id = Guid.NewGuid().ToString("N");
        }

        string path = PathOf(state.Id);
        Directory.CreateDirectory(options.Folder);
        // Serialized before anything is awaited, so the game cannot change halfway through.
        ReadOnlyMemory<byte> text = JsonSerializer.SerializeToUtf8Bytes(state, format);
        await gate.WaitAsync(cancellation);
        try
        {
            string draft = path + ".new";
            await using (FileStream stream = new(draft, FileMode.Create, System.IO.FileAccess.Write, FileShare.None, 4096, true))
            {
                await stream.WriteAsync(text, cancellation);
                // Down on the disk before it takes the old one's place, or a power cut could leave neither. Away from
                // the game's own thread, which a slow disk would otherwise stop.
                await Task.Run(() => stream.Flush(true), cancellation);
            }

            if (File.Exists(path))
            {
                File.Replace(draft, path, path + ".bak");
            }
            else
            {
                File.Move(draft, path);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public async Task<GameState?> Read(CancellationToken cancellation = default)
    {
        foreach (string id in Cults())
        {
            if (await Open(id, cancellation) is GameState state)
            {
                return state;
            }
        }

        return null;
    }

    /// <inheritdoc />
    public async Task<GameState?> Open(string id, CancellationToken cancellation = default)
        => await Load(PathOf(id), id, cancellation) ?? await Load(PathOf(id) + ".bak", id, cancellation);

    /// <inheritdoc />
    public async Task<IReadOnlyList<SavedGame>> List(CancellationToken cancellation = default)
    {
        List<SavedGame> games = [];
        foreach (string id in Cults())
        {
            GameState? state = await Open(id, cancellation);
            games.Add(new SavedGame { Id = id, Summary = state?.Summary ?? "A saved game that cannot be read", Saved = Written(id), Readable = state is not null });
        }

        return games;
    }

    /// <inheritdoc />
    public async Task Delete(string id, CancellationToken cancellation = default)
    {
        await gate.WaitAsync(cancellation);
        try
        {
            File.Delete(PathOf(id));
            File.Delete(PathOf(id) + ".bak");
        }
        finally
        {
            gate.Release();
        }
    }

    private string PathOf(string id)
        => Path.Combine(options.Folder, id + ".json");

    private DateTime Written(string id)
        => new[] { PathOf(id), PathOf(id) + ".bak" }.Where(File.Exists).Select(File.GetLastWriteTimeUtc).DefaultIfEmpty(DateTime.MinValue).Max();

    // The cults that have a file, the one written last first.
    private IEnumerable<string> Cults()
        => !Directory.Exists(options.Folder)
            ? []
            : Directory.EnumerateFiles(options.Folder, "*.json").Concat(Directory.EnumerateFiles(options.Folder, "*.json.bak"))
                .Select(file => Path.GetFileName(file).Split(".json")[0])
                .Distinct()
                .OrderByDescending(Written);

    private async Task<GameState?> Load(string path, string id, CancellationToken cancellation = default)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            GameState? state = JsonSerializer.Deserialize<GameState>(await File.ReadAllTextAsync(path, cancellation), format);
            // The town being taken became a level of the climb, so a valley game saved before then carries over with the climb unfinished, and a game that had gone on to the city, with a ladder of its own, does not.
            if (state is { Version: 7, Locale: Locale.Valley, Elsewhere.Count: 0 })
            {
                (state.Version, state.Finished) = (8, false);
            }

            // A game saved with other rules cannot be carried over, so only games saved with these open.
            if (state is not { Version: 8, People.Count: > 0 })
            {
                return null;
            }

            state.Id = id;
            return state;
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }
}
