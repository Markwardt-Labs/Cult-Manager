namespace Markwardt.CultManager;

/// <summary>
/// Says so when the sky turns, the Saturday market opens or the church bell calls the town on a Sunday, since the top bar is easily missed.
/// </summary>
internal interface ISkyWatch
{
    /// <summary>
    /// Posts the change of sky, the market opening or the Sunday bell, if any came with the hour that began.
    /// </summary>
    void Hour();
}

/// <inheritdoc />
internal sealed class SkyWatch(IGameSession session, IWeather weather, IAlmanac almanac, INewsFeed news, ISignals signals) : ISkyWatch
{
    private readonly double hour = 60;
    private readonly int market = 10 * 60;
    private readonly int bell = 9 * 60;

    /// <inheritdoc />
    public void Hour()
    {
        if (almanac.Market && session.State.Clock < market)
        {
            news.Post("The Saturday market opens in the square.", Tone.Plain);
        }

        if (session.State.Weekday == Weekday.Sunday && session.State.Clock >= bell && session.State.Clock < bell + hour)
        {
            news.Post("The church bell rings for Sunday service.", Tone.Plain);
            if (session.Town.Sites.FirstOrDefault(site => site.Kind == SiteKind.Church) is Site church)
            {
                signals.Show(EffectKind.Whisper, church.Entrance.Center);
                signals.Play(Cue.Bell);
            }
        }

        double now = session.State.Minutes;
        Sky sky = weather.At(now);
        if (sky == weather.At(now - hour))
        {
            return;
        }

        news.Post(sky switch
        {
            Sky.Rain => "Rain begins to fall.",
            Sky.Fog => "Fog rolls in.",
            _ => "The sky clears.",
        }, Tone.Plain);
    }
}
