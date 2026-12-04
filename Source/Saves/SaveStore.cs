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
            JsonNode? saved = JsonNode.Parse(await File.ReadAllTextAsync(options.Path, cancellation));
            if (saved is JsonObject game && game["Version"]?.GetValue<int>() == 2)
            {
                Upgrade(game);
            }

            GameState? state = saved.Deserialize<GameState>(format);
            return state is { Version: 3, People.Count: > 0 } ? state : null;
        }
        catch (Exception exception) when (exception is JsonException or IOException or NotSupportedException or InvalidOperationException or FormatException)
        {
            return null;
        }
    }

    // Games saved before duties ran continuously had errands among their missions, which no longer exist.
    private void Upgrade(JsonObject game)
    {
        game["Version"] = 3;
        HashSet<int> dropped = [];
        if (game["Missions"] is JsonArray missions)
        {
            foreach (JsonNode? mission in missions.Where(mission => !Known(mission?["Kind"]?.ToString())).ToList())
            {
                dropped.Add(mission?["Id"]?.GetValue<int>() ?? 0);
                missions.Remove(mission);
            }
        }

        if (game["Outings"] is JsonObject outings)
        {
            foreach (string kind in outings.Select(outing => outing.Key).Where(kind => !Known(kind)).ToList())
            {
                outings.Remove(kind);
            }
        }

        foreach (JsonNode? person in game["People"] as JsonArray ?? [])
        {
            if (person is JsonObject one && dropped.Contains(one["Mission"]?.GetValue<int>() ?? 0))
            {
                one["Mission"] = 0;
                one["Goal"] = -1;
            }
        }
    }

    private bool Known(string? kind)
        => Enum.TryParse(kind, out MissionKind parsed) && Enum.IsDefined(parsed);
}
