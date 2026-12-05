namespace Markwardt.CultManager;

/// <summary>
/// Plays the sounds the rules ask for, and the music. It lives for the whole run.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class SoundPlayer(ISignals signals, IShelf shelf, IPreferenceStore preferences, IGameSession session, IWeather weather, IViewpoint viewpoint) : Node
{
    private readonly List<AudioStreamPlayer> voices = [];

    // The levels of the sounds as mixed, which the player's loudness turns down from.
    private readonly float effectsDb = -8f;
    private readonly float musicDb = -16f;
    private readonly Dictionary<Cue, ulong> last = [];
    private AudioStreamPlayer music = null!;
    private AudioStreamPlayer rain = null!;
    private double downpour;
    private double shelter = 1;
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

    // The rain is heard only in the game, rising and falling with it, and muffled from indoors.
    private void Shower(double delta)
    {
        bool falling = session.Active && GetTree().CurrentScene is GameView && weather.Now == Sky.Rain;
        downpour = Mathf.MoveToward(downpour, falling ? 1 : 0, delta / 3);
        shelter = Mathf.MoveToward(shelter, viewpoint.Inside >= 0 ? 0.35 : 1, delta * 1.5);
        double loudness = downpour * shelter * preferences.Current.Effects;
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

        // A free voice is taken, so that a siren is not cut short by the blows that follow it. With none free
        // another blow is not missed, and anything else takes the voices in turn.
        AudioStreamPlayer? free = voices.FirstOrDefault(candidate => !candidate.Playing);
        if (free is null && cue == Cue.Hit)
        {
            return;
        }

        last[cue] = now;
        AudioStreamPlayer voice = free ?? voices[next++ % voices.Count];
        voice.Stream = shelf.Get<AudioStream>(OtherKeys.Sound(cue));
        voice.VolumeDb = effectsDb + (float)Mathf.LinearToDb(loudness);
        voice.Play();
    }
}
