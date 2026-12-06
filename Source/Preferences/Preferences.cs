namespace Markwardt.CultManager;

/// <summary>
/// How the player likes the game to sound and sit on the screen. It is kept apart from the saved game.
/// </summary>
internal sealed record Preferences
{
    /// <summary>Gets how loud the music is, 0 to 1.</summary>
    public double Music { get; init; } = 1;

    /// <summary>Gets how loud the other sounds are, 0 to 1.</summary>
    public double Effects { get; init; } = 1;

    /// <summary>Gets whether the game fills the screen.</summary>
    public bool Fullscreen { get; init; }

    /// <summary>Gets whether fast forward drops back to normal speed on bad news.</summary>
    public bool SlowOnTrouble { get; init; } = true;

    /// <summary>Gets whether fast forward drops back to normal speed when something ordered is done.</summary>
    public bool SlowOnDone { get; init; }

    /// <summary>Gets whether the game stands still while its window is not the one in use.</summary>
    public bool PauseAway { get; init; }

    /// <summary>Gets whether a new player is told what to do when something stands idle.</summary>
    public bool Hints { get; init; } = true;

    /// <summary>Gets how much larger than usual the interface and town are drawn, 1 to 1.5.</summary>
    public double UiScale { get; init; } = 1;

    /// <summary>Gets whether news stays up longer before it fades.</summary>
    public bool LongNews { get; init; }

    /// <summary>Gets whether the weather is left plain, without rain rings, puddles, birds or cloud shadows.</summary>
    public bool PlainWeather { get; init; }

    /// <summary>Gets whether the walls between rooms stand full height when looking inside, not cut down to be seen over.</summary>
    public bool FullWalls { get; init; } = true;

    /// <summary>Gets whether cheat mode is on: shortcuts to resources, followers and reputation, for trying out the later game.</summary>
    public bool Cheats { get; init; }
}
