namespace Markwardt.CultManager;

/// <summary>
/// Puts people into words for the interface.
/// </summary>
internal static class PersonWords
{
    extension(Person person)
    {
        /// <summary>Gets their role as shown.</summary>
        public string Title => person.Role switch
        {
            Role.Host => "Radio host",
            Role.Postal => "Mail carrier",
            Role.Officer => "Police officer",
            Role.Worker => "Plant worker",
            Role.Clerk => "Shop clerk",
            _ => person.Role.ToString(),
        };

        /// <summary>Gets how open they are to the cult.</summary>
        public string Mind => person.Susceptibility switch
        {
            >= 1.25 => "Searching for something",
            >= 0.9 => "Open-minded",
            >= 0.6 => "Ordinary",
            >= 0.25 => "Skeptical",
            _ => "Deeply opposed",
        };

        /// <summary>
        /// Says what keeps them busy.
        /// </summary>
        /// <param name="minutes">The game time.</param>
        /// <returns>The words.</returns>
        public string Status(double minutes)
        {
            if (person.JailedUntil > minutes)
            {
                return "In jail";
            }

            if (person.HurtUntil > minutes)
            {
                return "Laid up";
            }

            if (person.Mission != 0)
            {
                return "On a mission";
            }

            string activity = person.Activity switch
            {
                Activity.AtHome => "At home",
                Activity.Waiting => "Idle",
                _ => person.Activity.ToString(),
            };
            return person.IsMoving ? $"Walking ({activity.ToLowerInvariant()})" : activity;
        }
    }
}
