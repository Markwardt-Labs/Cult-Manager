namespace Markwardt.CultManager;

/// <summary>
/// The page of what has happened.
/// </summary>
internal interface IJournalPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class JournalPage(IGameSession session, IChronicle chronicle, IGlance glance) : IJournalPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Journal;

    /// <inheritdoc />
    public string Signature()
        => session.State.Journal.Count == 0 ? "empty" : $"{session.State.Journal.Count}|{session.State.Journal[^1].Minutes}|{session.State.Journal[^1].Text}|{chronicle.Words}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("Journal");
        VBoxContainer record = into.Card();
        record.Text("The record");
        record.Text(chronicle.Words, "Faint");
        foreach (JournalEntry entry in session.State.Journal.AsEnumerable().Reverse().Take(60))
        {
            int day = (int)(entry.Minutes / 1440) + 1;
            int clock = (int)(entry.Minutes % 1440);
            string line = $"Day {day}, {clock / 60:00}:{clock % 60:00}  {entry.Text}";
            if (glance.Leads(entry))
            {
                into.News(line, Palette.Of(entry.Tone), () => glance.Follow(entry)).Alignment = HorizontalAlignment.Left;
            }
            else
            {
                into.Text(line).AddThemeColorOverride("font_color", Palette.Of(entry.Tone));
            }
        }
    }
}
