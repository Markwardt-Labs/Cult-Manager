namespace Markwardt.CultManager;

/// <summary>
/// Arranges people on open ground: never in or against anything solid and never two on one spot.
/// </summary>
internal interface IFormations
{
    /// <summary>
    /// Takes the free spot nearest to the one wanted.
    /// </summary>
    /// <param name="wanted">Where they would stand.</param>
    /// <param name="taken">Spots already spoken for; the one given is added.</param>
    /// <returns>The spot.</returns>
    Vector2 Claim(Vector2 wanted, List<Vector2> taken);

    /// <summary>
    /// Stands people in a ring facing its middle, the first at the back where their face is seen.
    /// </summary>
    /// <param name="middle">The middle.</param>
    /// <param name="count">How many.</param>
    /// <param name="taken">Spots already spoken for.</param>
    /// <returns>Their places.</returns>
    List<Place> Ring(Vector2 middle, int count, List<Vector2> taken);

    /// <summary>
    /// Stands an audience in rows before a speaker, facing them.
    /// </summary>
    /// <param name="speaker">Where the speaker stands.</param>
    /// <param name="toward">The way the speaker faces.</param>
    /// <param name="count">How many.</param>
    /// <param name="taken">Spots already spoken for.</param>
    /// <returns>Their places.</returns>
    List<Place> Rows(Vector2 speaker, Facing toward, int count, List<Vector2> taken);

    /// <summary>
    /// Stands people side by side.
    /// </summary>
    /// <param name="middle">The middle of the line.</param>
    /// <param name="facing">The way all of them face.</param>
    /// <param name="count">How many.</param>
    /// <param name="taken">Spots already spoken for.</param>
    /// <returns>Their places.</returns>
    List<Place> Line(Vector2 middle, Facing facing, int count, List<Vector2> taken);
}

/// <inheritdoc />
internal sealed class Formations(IGameSession session) : IFormations
{
    private readonly float apart = 0.7f;
    private readonly float spacing = 1f;
    private readonly int widest = 8;
    // How far from anything solid somebody stands, so that they are not drawn into it.
    private readonly float clearance = 0.25f;
    private readonly Vector2[] sides = [Vector2.Right, Vector2.Left, Vector2.Down, Vector2.Up];

    /// <inheritdoc />
    public Vector2 Claim(Vector2 wanted, List<Vector2> taken)
    {
        Vector2? spot = null;
        for (int ring = 0; ring <= 12; ring++)
        {
            int steps = Math.Max(1, ring * 8);
            Vector2? open = Enumerable.Range(0, steps)
                .Select(step => wanted + (Vector2.FromAngle(step * Mathf.Tau / steps) * ring * 0.5f))
                .Where(candidate => Roomy(candidate) && taken.All(other => other.DistanceTo(candidate) >= apart))
                .Select(candidate => (Vector2?)candidate)
                .FirstOrDefault();
            if (open is not null)
            {
                spot = open;
                break;
            }
        }

        Vector2 claimed = spot ?? session.Town.Nearest(wanted);
        taken.Add(claimed);
        return claimed;
    }

    /// <inheritdoc />
    public List<Place> Ring(Vector2 middle, int count, List<Vector2> taken)
    {
        float radius = Math.Max(1.6f, count * 0.9f / Mathf.Tau);
        return [.. Enumerable.Range(0, count).Select(index =>
        {
            float angle = (Mathf.Tau * index / count) + (Mathf.Pi * 1.25f);
            Vector2 at = Claim(middle + (Vector2.FromAngle(angle) * radius), taken);
            return new Place(at, (middle - at).ToFacing());
        })];
    }

    /// <inheritdoc />
    public List<Place> Rows(Vector2 speaker, Facing toward, int count, List<Vector2> taken)
    {
        Vector2 forward = toward.Step;
        Vector2 aside = new(-forward.Y, forward.X);
        int width = Math.Clamp((int)MathF.Ceiling(MathF.Sqrt(count * 2)), 3, widest);
        return [.. Enumerable.Range(0, count).Select(index =>
        {
            int row = index / width;
            int inRow = Math.Min(width, count - (row * width));
            Vector2 wanted = speaker + (forward * (1.8f + (row * 1.1f))) + (aside * (((index % width) - ((inRow - 1) / 2f)) * spacing));
            Vector2 at = Claim(wanted, taken);
            return new Place(at, (speaker - at).ToFacing());
        })];
    }

    /// <inheritdoc />
    public List<Place> Line(Vector2 middle, Facing facing, int count, List<Vector2> taken)
    {
        Vector2 aside = new(-facing.Step.Y, facing.Step.X);
        return [.. Enumerable.Range(0, count).Select(index => new Place(Claim(middle + (aside * ((index - ((count - 1) / 2f)) * spacing)), taken), facing))];
    }

    private bool Roomy(Vector2 spot)
        => sides.All(side => session.Town.Walkable(GridCell.At(spot + (side * clearance))));
}
