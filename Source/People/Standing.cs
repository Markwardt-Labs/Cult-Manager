namespace Markwardt.CultManager;

/// <summary>
/// How much weight a person carries in town, which decides how hard they are to win and when they
/// will take a prophet seriously at all.
/// </summary>
internal static class Standing
{
    extension(Person person)
    {
        /// <summary>Gets the tier: 0 outcasts, 1 ordinary folk, 2 professionals, 3 owners and officials, 4 the heads of the town.</summary>
        public int Tier => person.Role switch
        {
            Role.Mayor => 4,
            Role.Officer when person.Owns >= 0 => 4,
            _ when person.Owns >= 0 => 3,
            Role.Banker or Role.Councillor or Role.Officer or Role.Priest => 3,
            Role.Teacher or Role.Doctor or Role.Nurse or Role.Librarian or Role.Host or Role.Reporter => 2,
            Role.Drifter or Role.Retiree => 0,
            _ => 1,
        };

        /// <summary>Gets the words for the tier.</summary>
        public string Importance => person.Tier switch
        {
            0 => "Overlooked",
            1 => "Ordinary",
            2 => "Respected",
            3 => "Influential",
            _ => "Powerful",
        };
    }
}
