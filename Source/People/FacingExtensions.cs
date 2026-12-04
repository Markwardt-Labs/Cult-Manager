namespace Markwardt.CultManager;

/// <summary>
/// Turns movement into headings and headings into movement.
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

    extension(Facing facing)
    {
        /// <summary>Gets one cell's step the way of the heading.</summary>
        public Vector2 Step => facing switch
        {
            Facing.NorthEast => Vector2.Up,
            Facing.SouthEast => Vector2.Right,
            Facing.SouthWest => Vector2.Down,
            _ => Vector2.Left,
        };
    }
}
