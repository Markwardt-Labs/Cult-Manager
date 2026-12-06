namespace Markwardt.CultManager;

/// <summary>
/// The dark god the cult is sworn to.
/// </summary>
internal enum Patron
{
    /// <summary>None chosen yet.</summary>
    None,

    /// <summary>The Drowned Mother: devotion.</summary>
    DrownedMother,

    /// <summary>The Hollow King: strength in battle.</summary>
    HollowKing,

    /// <summary>The Many-Eyed: secrets and shadows.</summary>
    ManyEyed,
}

/// <summary>
/// Words for the patrons.
/// </summary>
internal static class PatronExtensions
{
    extension(Patron patron)
    {
        /// <summary>Gets the name the patron is sworn to by.</summary>
        public string Title
            => patron switch
            {
                Patron.DrownedMother => "Drowned Mother",
                Patron.HollowKing => "Hollow King",
                Patron.ManyEyed => "Many-Eyed",
                _ => string.Empty,
            };

        /// <summary>Gets what being sworn to the patron gives.</summary>
        public string Effect
            => patron switch
            {
                Patron.DrownedMother => "Followers join at 75% loyalty, gain 2 a night, recruit a tenth better and bear a fifth more in a fight.",
                Patron.HollowKing => "Your followers hit a fifth harder.",
                Patron.ManyEyed => $"Fewer are caught at their duties, and {Icon.Heat.Glyph} fades 4 faster.",
                _ => string.Empty,
            };
    }
}
