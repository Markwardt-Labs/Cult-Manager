namespace Markwardt.CultManager;

/// <summary>
/// What the day of the week and the sky mean for the cult.
/// </summary>
internal interface IAlmanac
{
    /// <summary>
    /// Gets whether the Saturday market is filling the square.
    /// </summary>
    bool Market { get; }

    /// <summary>
    /// Gets words about today: the day, the sky and what they change.
    /// </summary>
    string Words { get; }

    /// <summary>
    /// Gets how much more or less people hand over at a place, 1 being the usual.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>The share.</returns>
    double Generosity(int site);
}

/// <inheritdoc />
internal sealed class Almanac(IGameSession session, IWeather weather, IDutyCatalog catalog) : IAlmanac
{
    private readonly int opens = 9 * 60;
    private readonly int closes = 15 * 60;
    private readonly double busy = 1.5;
    private readonly double wet = 2.0 / 3;

    /// <inheritdoc />
    public bool Market => session.State.Weekday == Weekday.Saturday && session.State.Clock >= opens && session.State.Clock < closes && weather.Now != Sky.Rain;

    /// <inheritdoc />
    public string Words
    {
        get
        {
            GameState state = session.State;
            Sky sky = weather.Now;
            double until = weather.Changes % 1440;
            string clear = $"{(int)until / 60:00}:{(int)until % 60:00}";
            bool baking = catalog.Get(DutyKind.BakeSale).ReputationLevel <= state.Cult.ReputationLevel;
            bool thieving = catalog.Get(DutyKind.Shoplift).ReputationLevel <= state.Cult.ReputationLevel;
            string takings = baking ? "begging and bake sales" : "begging";
            List<string> lines = [$"{state.Weekday}. {sky switch { Sky.Rain => $"Rain until {clear}.", Sky.Fog => $"Fog until {clear}.", _ => "Clear." }}"];
            if (sky == Sky.Rain)
            {
                lines.Add($"Open places are nearly empty, and those who pass give a third less to {takings}.{(thieving ? " Theft is easier." : string.Empty)}");
            }
            else if (sky == Sky.Fog && thieving)
            {
                lines.Add("Theft is easier.");
            }

            if (Market)
            {
                lines.Add($"Market in the square until {closes / 60}:00: {takings} there until then {(baking ? "bring" : "brings")} half as much again.");
            }
            else if (state.Weekday == Weekday.Saturday && state.Clock < opens)
            {
                lines.Add($"Market in the square from {opens / 60}:00, if it stays dry.");
            }

            return string.Join('\n', lines);
        }
    }

    /// <inheritdoc />
    public double Generosity(int site)
        => weather.Now == Sky.Rain ? wet : Market && session.Town.Sites[site].Kind == SiteKind.TownSquare ? busy : 1;
}
