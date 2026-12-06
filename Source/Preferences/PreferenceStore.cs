namespace Markwardt.CultManager;

/// <summary>
/// Holds the player's preferences and keeps them on disk.
/// </summary>
internal interface IPreferenceStore
{
    /// <summary>
    /// Gets the preferences in force.
    /// </summary>
    Preferences Current { get; }

    /// <summary>
    /// Puts new preferences in force, without writing them yet.
    /// </summary>
    /// <param name="preferences">What is wanted; loudness and size are kept within bounds.</param>
    void Change(Preferences preferences);

    /// <summary>
    /// Takes up the preferences on disk, if there are any that can be read.
    /// </summary>
    /// <param name="cancellation">Stops the read.</param>
    /// <returns>Completes when taken up.</returns>
    Task Load(CancellationToken cancellation = default);

    /// <summary>
    /// Writes the preferences in force.
    /// </summary>
    /// <param name="cancellation">Stops the write.</param>
    /// <returns>Whether they were written. Losing a preference is no reason to interrupt play.</returns>
    Task<bool> Save(CancellationToken cancellation = default);
}

/// <inheritdoc />
internal sealed class PreferenceStore(PreferenceOptions options) : IPreferenceStore
{
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <inheritdoc />
    public Preferences Current { get; private set; } = new();

    /// <inheritdoc />
    public void Change(Preferences preferences)
        => Current = preferences with { Music = Math.Clamp(preferences.Music, 0, 1), Effects = Math.Clamp(preferences.Effects, 0, 1), UiScale = Math.Clamp(preferences.UiScale, 1, 1.5) };

    /// <inheritdoc />
    public async Task Load(CancellationToken cancellation = default)
    {
        if (!File.Exists(options.Path))
        {
            return;
        }

        try
        {
            if (JsonSerializer.Deserialize<Preferences>(await File.ReadAllTextAsync(options.Path, cancellation)) is Preferences read)
            {
                Change(read);
            }
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException)
        {
            Current = new();
        }
    }

    /// <inheritdoc />
    public async Task<bool> Save(CancellationToken cancellation = default)
    {
        string text = JsonSerializer.Serialize(Current);
        await gate.WaitAsync(cancellation);
        try
        {
            await File.WriteAllTextAsync(options.Path, text, cancellation);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
        finally
        {
            gate.Release();
        }
    }
}
