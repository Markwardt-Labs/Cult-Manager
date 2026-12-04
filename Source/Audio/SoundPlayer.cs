namespace Markwardt.CultManager;

/// <summary>
/// Plays the sounds the rules ask for, and the music. It lives for the whole run.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class SoundPlayer(ISignals signals, IShelf shelf, ISoundSettings settings) : Node
{
    private readonly List<AudioStreamPlayer> voices = [];
    private readonly Dictionary<Cue, ulong> last = [];
    private AudioStreamPlayer music = null!;
    private int next;

    /// <inheritdoc />
    public override void _Ready()
    {
        for (int i = 0; i < 6; i++)
        {
            AudioStreamPlayer voice = new() { VolumeDb = -8 };
            AddChild(voice);
            voices.Add(voice);
        }

        music = new AudioStreamPlayer { VolumeDb = -16 };
        AddChild(music);
        signals.Cued += Play;
    }

    /// <inheritdoc />
    public override void _ExitTree()
        => signals.Cued -= Play;

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        if (settings.Muted)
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
        if (settings.Muted || (last.TryGetValue(cue, out ulong at) && now - at < 90))
        {
            return;
        }

        last[cue] = now;
        AudioStreamPlayer voice = voices[next++ % voices.Count];
        voice.Stream = shelf.Get<AudioStream>(OtherKeys.Sound(cue));
        voice.Play();
    }
}
