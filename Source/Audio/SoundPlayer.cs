namespace Markwardt.CultManager;

/// <summary>
/// Plays the sounds the rules ask for, and the music. It lives for the whole run.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class SoundPlayer(ISignals signals, IShelf shelf, IPreferenceStore preferences) : Node
{
    private readonly List<AudioStreamPlayer> voices = [];

    // The levels of the sounds as mixed, which the player's loudness turns down from.
    private readonly float effectsDb = -8f;
    private readonly float musicDb = -16f;
    private readonly Dictionary<Cue, ulong> last = [];
    private AudioStreamPlayer music = null!;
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
        signals.Cued += Play;
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => signals.Cued -= Play;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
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
