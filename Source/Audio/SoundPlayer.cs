namespace Markwardt.CultManager;

/// <summary>
/// Plays the sounds the rules ask for, the music and what is heard of the town. It lives for the whole run.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class SoundPlayer(ISignals signals, IShelf shelf, IPreferenceStore preferences, IGameSession session, IWeather weather, IViewpoint viewpoint, IBattlefield battlefield) : Node
{
    private readonly List<AudioStreamPlayer> voices = [];

    // The levels of the sounds as mixed, which the player's loudness turns down from.
    private readonly float effectsDb = -8f;
    private readonly float musicDb = -16f;
    private readonly Dictionary<Cue, ulong> last = [];
    private AudioStreamPlayer music = null!;
    private AudioStreamPlayer rain = null!;
    private AudioStreamPlayer crickets = null!;
    private AudioStreamPlayer birds = null!;
    private AudioStreamPlayer drums = null!;
    private double downpour;
    private double stillness;
    private double morning;
    private double fray;
    private double shelter = 1;
    private int next;

    /// <inheritdoc />
    public override void _Ready()
    {
        for (int i = 0; i < 6; i++)
        {
            voices.Add(Player());
        }

        music = Player();
        rain = Player();
        crickets = Player();
        birds = Player();
        drums = Player();
        signals.Cued += Play;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        signals.Cued -= Play;
        // A sound still going as the game closes would be left behind.
        foreach (AudioStreamPlayer player in GetChildren().OfType<AudioStreamPlayer>())
        {
            player.Stop();
            player.Stream = null;
        }
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        bool playing = session.Active && GetTree().CurrentScene is GameView;
        shelter = Mathf.MoveToward(shelter, viewpoint.Inside >= 0 ? 0.35 : 1, delta * 1.5);
        // The rain rises and falls with the sky, crickets come out on dry nights, birds sing on clear days and all are muffled indoors.
        downpour = Mathf.MoveToward(downpour, playing && weather.Now == Sky.Rain ? 1 : 0, delta / 3);
        stillness = Mathf.MoveToward(stillness, playing && session.State.IsNight && weather.Now != Sky.Rain ? 1 : 0, delta / 4);
        morning = Mathf.MoveToward(morning, playing && !session.State.IsNight && weather.Now == Sky.Clear ? 1 : 0, delta / 4);
        // The drums take over from the music for as long as a fight lasts.
        fray = Mathf.MoveToward(fray, playing && battlefield.Current is not null ? 1 : 0, delta);
        double effects = preferences.Current.Effects;
        double loudness = preferences.Current.Music;
        Loop(rain, OtherKeys.Rain, downpour * shelter * effects, effectsDb - 4);
        Loop(crickets, OtherKeys.Crickets, stillness * shelter * effects, effectsDb - 6);
        Loop(birds, OtherKeys.Birdsong, morning * shelter * effects, effectsDb - 8);
        Loop(drums, OtherKeys.Battle, fray * loudness, musicDb + 6);

        // The music carries on unheard under the drums, to come back where it has got to.
        music.VolumeDb = musicDb + (float)Mathf.LinearToDb(Math.Max(loudness * (1 - fray), 0.001));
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

    private AudioStreamPlayer Player()
    {
        AudioStreamPlayer player = new();
        AddChild(player);
        return player;
    }

    // A sound that goes round for as long as there is any of it to hear.
    private void Loop(AudioStreamPlayer player, string key, double loudness, float level)
    {
        if (loudness <= 0)
        {
            player.Stop();
            return;
        }

        player.VolumeDb = level + (float)Mathf.LinearToDb(loudness);
        if (!player.Playing)
        {
            player.Stream ??= shelf.Get<AudioStream>(key);
            player.Play();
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
