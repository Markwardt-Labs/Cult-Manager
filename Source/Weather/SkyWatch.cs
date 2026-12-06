namespace Markwardt.CultManager;

/// <summary>
/// Says so when the sky turns, since the one in the top bar is easily missed.
/// </summary>
internal interface ISkyWatch
{
    /// <summary>
    /// Posts the change of sky, if one came with the hour that began.
    /// </summary>
    void Hour();
}

/// <inheritdoc />
internal sealed class SkyWatch(IGameSession session, IWeather weather, INewsFeed news) : ISkyWatch
{
    private readonly double hour = 60;

    /// <inheritdoc />
    public void Hour()
    {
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
