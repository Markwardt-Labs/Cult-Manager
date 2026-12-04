namespace Markwardt.CultManager;

/// <summary>
/// A shelf where every picture is a single marked pixel. Written by hand because the mock generator
/// cannot stand in for a generic method returning engine resources.
/// </summary>
internal sealed class FakeShelf : IShelf, IDisposable
{
    private readonly Dictionary<string, Resource> loaded = [];

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Resource asset in loaded.Values)
        {
            asset.Dispose();
        }
    }

    /// <inheritdoc />
    public Task Load()
        => Task.CompletedTask;

    /// <inheritdoc />
    public T Get<T>(string key)
        where T : Resource
    {
        if (!loaded.TryGetValue(key, out Resource? asset))
        {
            using Image pixel = Image.CreateFromData(1, 1, false, Image.Format.Rgba8, [146, 34, 40, 254]);
            asset = ImageTexture.CreateFromImage(pixel);
            loaded[key] = asset;
        }

        return (T)asset;
    }
}
