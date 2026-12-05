namespace Markwardt.CultManager;

/// <summary>
/// Carries what happens to the cult to whoever shows it. Nothing is kept.
/// </summary>
internal interface INewsFeed
{
    /// <summary>
    /// Raised when there is news.
    /// </summary>
    event Action<NewsItem>? Posted;

    /// <summary>
    /// Gives out a piece of news.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <param name="tone">How it reads.</param>
    /// <param name="person">Who it is about, or -1.</param>
    /// <param name="site">Where it happened, or -1.</param>
    void Post(string text, Tone tone = Tone.Plain, int person = -1, int site = -1);
}

/// <inheritdoc />
internal sealed class NewsFeed : INewsFeed
{
    /// <inheritdoc />
    public event Action<NewsItem>? Posted;

    /// <inheritdoc />
    public void Post(string text, Tone tone = Tone.Plain, int person = -1, int site = -1)
        => Posted?.Invoke(new() { Text = text, Tone = tone, Person = person, Site = site });
}
