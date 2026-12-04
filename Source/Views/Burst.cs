namespace Markwardt.CultManager;

/// <summary>
/// A short lived effect or balloon in the world view.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class Burst
{
    /// <summary>Gets the sprite.</summary>
    public required Sprite2D Sprite { get; init; }

    /// <summary>Gets the person it follows, or null.</summary>
    public Person? Over { get; init; }

    /// <summary>Gets how long it lasts in seconds.</summary>
    public required double Life { get; init; }

    /// <summary>Gets or sets how long it has shown.</summary>
    public double Age { get; set; }
}
