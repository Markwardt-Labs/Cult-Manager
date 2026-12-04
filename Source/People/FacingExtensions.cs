namespace Markwardt.CultManager;

/// <summary>
/// Finds headings from movement.
/// </summary>
internal static class FacingExtensions
{
    extension(Vector2 step)
    {
        /// <summary>
        /// Gets the heading that best shows a step in grid units.
        /// </summary>
        /// <returns>The heading.</returns>
        public Facing ToFacing()
        {
            if (MathF.Abs(step.X) >= MathF.Abs(step.Y))
            {
                return step.X >= 0f ? Facing.SouthEast : Facing.NorthWest;
            }

            return step.Y >= 0f ? Facing.SouthWest : Facing.NorthEast;
        }
    }
}
