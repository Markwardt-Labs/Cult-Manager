namespace Markwardt.CultManager;

/// <summary>
/// A spot to stand on and the way to face there.
/// </summary>
/// <param name="Position">Where the feet are, in fractional cells.</param>
/// <param name="Facing">The heading.</param>
internal readonly record struct Place(Vector2 Position, Facing Facing);
