namespace Markwardt.CultManager;

/// <summary>
/// Holds every loaded asset, so that views can take them by key without waiting.
/// </summary>
internal interface IShelf
{
    /// <summary>
    /// Loads everything, once.
    /// </summary>
    /// <returns>Completes when loaded.</returns>
    Task Load();

    /// <summary>
    /// Gets a loaded asset.
    /// </summary>
    /// <typeparam name="T">Its type.</typeparam>
    /// <param name="key">Its key.</param>
    /// <returns>The asset.</returns>
    T Get<T>(string key)
        where T : Resource;
}

/// <summary>
/// Not found by convention: <c>GameServices</c> registers it with the keys it knows.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class Shelf(IReadOnlyList<Func<Task<(string Key, Resource Asset)>>> loaders) : IShelf
{
    private readonly Dictionary<string, Resource> loaded = [];
    private Task? loading;

    /// <inheritdoc />
    public Task Load()
        => loading ??= LoadAll();

    /// <inheritdoc />
    public T Get<T>(string key)
        where T : Resource
        => (T)loaded[key];

    private async Task LoadAll()
    {
        foreach (Func<Task<(string Key, Resource Asset)>> loader in loaders)
        {
            (string key, Resource asset) = await loader();
            loaded[key] = asset;
        }
    }
}
