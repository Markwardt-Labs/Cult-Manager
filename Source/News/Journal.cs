namespace Markwardt.CultManager;

/// <summary>
/// The record of what has happened to the cult.
/// </summary>
internal interface IJournal
{
    /// <summary>
    /// Raised when a line is written.
    /// </summary>
    event Action<JournalEntry>? Written;

    /// <summary>
    /// Writes a line.
    /// </summary>
    /// <param name="text">The words.</param>
    /// <param name="tone">How it reads.</param>
    /// <param name="person">Who it is about, or -1.</param>
    /// <param name="site">Where it happened, or -1.</param>
    void Write(string text, Tone tone = Tone.Plain, int person = -1, int site = -1);
}

/// <inheritdoc />
internal sealed class Journal(IGameSession session) : IJournal
{
    private readonly int limit = 150;

    /// <inheritdoc />
    public event Action<JournalEntry>? Written;

    /// <inheritdoc />
    public void Write(string text, Tone tone = Tone.Plain, int person = -1, int site = -1)
    {
        JournalEntry entry = new() { Minutes = session.State.Minutes, Text = text, Tone = tone, Person = person, Site = site };
        List<JournalEntry> lines = session.State.Journal;
        lines.Add(entry);
        if (lines.Count > limit)
        {
            lines.RemoveRange(0, lines.Count - limit);
        }

        Written?.Invoke(entry);
    }
}
