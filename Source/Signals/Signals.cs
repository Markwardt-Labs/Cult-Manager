namespace Markwardt.CultManager;

/// <summary>
/// Things the rules want seen or heard. Views listen; no rule depends on anyone listening.
/// </summary>
internal interface ISignals
{
    /// <summary>
    /// Raised when somebody should show a balloon.
    /// </summary>
    event Action<Person, Bubble>? Bubbled;

    /// <summary>
    /// Raised when an effect should play at a grid position.
    /// </summary>
    event Action<EffectKind, Vector2>? Effected;

    /// <summary>
    /// Raised when a sound should play.
    /// </summary>
    event Action<Cue>? Cued;

    /// <summary>
    /// Raised when something has gone wrong that the player will want to see to.
    /// </summary>
    event Action? Alarmed;

    /// <summary>
    /// Raised when something the player ordered has been done.
    /// </summary>
    event Action? Completed;

    /// <summary>
    /// Raised when the player should be told something not worth writing down.
    /// </summary>
    event Action<string>? Said;

    /// <summary>
    /// Raised when something changed for somebody, to be shown where they are.
    /// </summary>
    event Action<Floater>? Floated;

    /// <summary>
    /// Asks for a balloon.
    /// </summary>
    /// <param name="person">Over whom.</param>
    /// <param name="bubble">What it shows.</param>
    void Show(Person person, Bubble bubble);

    /// <summary>
    /// Asks for an effect.
    /// </summary>
    /// <param name="kind">Which.</param>
    /// <param name="position">Where, in fractional cells.</param>
    void Show(EffectKind kind, Vector2 position);

    /// <summary>
    /// Asks for a sound.
    /// </summary>
    /// <param name="cue">Which.</param>
    void Play(Cue cue);

    /// <summary>
    /// Raises the alarm.
    /// </summary>
    void Alarm();

    /// <summary>
    /// Tells that something ordered has been done.
    /// </summary>
    void Complete();

    /// <summary>
    /// Tells the player something in passing.
    /// </summary>
    /// <param name="words">The words.</param>
    void Say(string words);

    /// <summary>
    /// Shows briefly what changed for somebody.
    /// </summary>
    /// <param name="over">Whom it happened to.</param>
    /// <param name="words">What changed.</param>
    /// <param name="tone">What kind of news it is.</param>
    void Float(Person over, string words, Tone tone);
}

/// <inheritdoc />
internal sealed class Signals : ISignals
{
    /// <inheritdoc />
    public event Action<Person, Bubble>? Bubbled;

    /// <inheritdoc />
    public event Action<EffectKind, Vector2>? Effected;

    /// <inheritdoc />
    public event Action<Cue>? Cued;

    /// <inheritdoc />
    public event Action? Alarmed;

    /// <inheritdoc />
    public event Action? Completed;

    /// <inheritdoc />
    public event Action<string>? Said;

    /// <inheritdoc />
    public event Action<Floater>? Floated;

    /// <inheritdoc />
    public void Show(Person person, Bubble bubble)
        => Bubbled?.Invoke(person, bubble);

    /// <inheritdoc />
    public void Show(EffectKind kind, Vector2 position)
        => Effected?.Invoke(kind, position);

    /// <inheritdoc />
    public void Play(Cue cue)
        => Cued?.Invoke(cue);

    /// <inheritdoc />
    public void Alarm()
        => Alarmed?.Invoke();

    /// <inheritdoc />
    public void Complete()
        => Completed?.Invoke();

    /// <inheritdoc />
    public void Say(string words)
        => Said?.Invoke(words);

    /// <inheritdoc />
    public void Float(Person over, string words, Tone tone)
        => Floated?.Invoke(new() { Over = over, Words = words, Tone = tone });
}
