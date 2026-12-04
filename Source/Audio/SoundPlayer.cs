namespace Markwardt.CultManager;

/// <summary>
/// Plays the sounds the rules ask for, and the music. It lives for the whole run.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class SoundPlayer(ISignals signals, IShelf shelf, IPreferenceStore preferences, IGameSession session, IWeather weather) : Node
{
    private readonly List<AudioStreamPlayer> voices = [];

    // The levels of the sounds as mixed, which the player's loudness turns down from.
    private readonly float effectsDb = -8f;
    private readonly float musicDb = -16f;
    private readonly Dictionary<Cue, ulong> last = [];
    private AudioStreamPlayer music = null!;
    private AudioStreamPlayer rain = null!;
    private double downpour;
    private int next;

    /// <inheritdoc />
    public override void _Ready()
    {
        for (int i = 0; i < 6; i++)
        {
            AudioStreamPlayer voice = new();
            AddChild(voice);
            voices.Add(voice);
        }

        music = new AudioStreamPlayer();
        AddChild(music);
        rain = new AudioStreamPlayer();
        AddChild(rain);
        signals.Cued += Play;
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => signals.Cued -= Play;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        Shower(delta);
        double loudness = preferences.Current.Music;
        music.VolumeDb = musicDb + (float)Mathf.LinearToDb(Math.Max(loudness, 0.001));
        if (loudness <= 0)
        {
            music.Stop();
        }
        else if (!music.Playing && GetTree().CurrentScene is GameView or MainMenu)
        {
            music.Stream ??= shelf.Get<AudioStream>(OtherKeys.Music);
            music.Play();
        }
    }

    // The rain is heard only over the town, rising and falling with it.
    private void Shower(double delta)
    {
        bool falling = session.Active && GetTree().CurrentScene is GameView && weather.Now == Sky.Rain;
        downpour = Mathf.MoveToward(downpour, falling ? 1 : 0, delta / 3);
        double loudness = downpour * preferences.Current.Effects;
        if (loudness <= 0)
        {
            rain.Stop();
            return;
        }

        rain.VolumeDb = effectsDb - 4 + (float)Mathf.LinearToDb(loudness);
        if (!rain.Playing)
        {
            rain.Stream ??= shelf.Get<AudioStream>(OtherKeys.Rain);
            rain.Play();
        }
    }

    private void Play(Cue cue)
    {
        ulong now = Time.GetTicksMsec();
        // Many of one sound at once is only noise.
        double loudness = preferences.Current.Effects;
        if (loudness <= 0 || (last.TryGetValue(cue, out ulong at) && now - at < 90))
        {
            return;
        }

        last[cue] = now;
        AudioStreamPlayer voice = voices[next++ % voices.Count];
        voice.Stream = shelf.Get<AudioStream>(OtherKeys.Sound(cue));
        voice.VolumeDb = effectsDb + (float)Mathf.LinearToDb(loudness);
        voice.Play();
    }
}
