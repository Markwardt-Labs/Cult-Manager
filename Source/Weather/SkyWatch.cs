namespace Markwardt.CultManager;

/// <summary>
/// Says so when the sky turns or the Saturday market opens, since the top bar is easily missed.
/// </summary>
internal interface ISkyWatch
{
    /// <summary>
    /// Posts the change of sky, or the market opening, if either came with the hour that began.
    /// </summary>
    void Hour();
}

/// <inheritdoc />
internal sealed class SkyWatch(IGameSession session, IWeather weather, IAlmanac almanac, INewsFeed news) : ISkyWatch
{
    private readonly double hour = 60;
    private readonly int market = 10 * 60;

    /// <inheritdoc />
    public void Hour()
    {
        if (almanac.Market && session.State.Clock < market)
        {
            news.Post("The Saturday market opens in the square.", Tone.Plain);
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
