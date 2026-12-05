namespace Markwardt.CultManager;

/// <summary>
/// The page of what has happened.
/// </summary>
internal interface IJournalPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class JournalPage(IGameSession session, IChronicle chronicle, IGlance glance) : IJournalPage
{
    private readonly int listed = 60;
    private readonly int filterable = 10;
    private Tone? only;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Journal;

    /// <inheritdoc />
    public string Signature()
        => session.State.Journal.Count == 0 ? "empty" : $"{only}|{session.State.Journal.Count}|{session.State.Journal[^1].Minutes}|{session.State.Journal[^1].Text}|{chronicle.Words}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("Journal");
        VBoxContainer record = into.Card();
        record.Text("The record");
        record.Text(chronicle.Words, "Faint");
        if (session.State.Journal.Count >= filterable)
        {
            HBoxContainer filters = into.Row();
            Filter(filters, "Everything", null);
            Filter(filters, "Trouble", Tone.Bad);
            Filter(filters, "Good news", Tone.Good);
        }

        List<JournalEntry> lines = [.. session.State.Journal.AsEnumerable().Reverse().Where(entry => only is not Tone tone || entry.Tone == tone).Take(listed)];
        if (lines.Count == 0 && only is not null)
        {
            into.Text("Nothing of the kind lately.", "Faint");
        }

        foreach (JournalEntry entry in lines)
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

    private void Filter(HBoxContainer into, string words, Tone? tone)
    {
        Button button = into.Action(words, () => only = tone);
        button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        button.ThemeTypeVariation = only == tone ? "Chosen" : string.Empty;
    }
}
