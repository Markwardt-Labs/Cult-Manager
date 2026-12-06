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
            Role.Officer => person.Owns >= 0 ? "Police chief" : "Police officer",
            Role.Worker => "Plant worker",
            Role.Clerk => "Clerk",
            _ => person.Role.ToString(),
        };

        /// <summary>Gets how open they are to the cult.</summary>
        public string Mind => person.Susceptibility switch
        {
            >= 1.2 => "Searching for something",
            >= 1 => "Open-minded",
            >= 0.7 => "Ordinary",
            >= 0.25 => "Skeptical",
            _ => "Deeply opposed",
        };

        /// <summary>Gets what calling off their duty does, for the button that does it.</summary>
        public string Stopping => person.Rounds ? "Calls it off, and they stop working the list." : "Calls it off.";

        /// <summary>
        /// Says what keeps them busy.
        /// </summary>
        /// <param name="minutes">The game time.</param>
        /// <param name="duty">Their duty in words, or null if they have none.</param>
        /// <returns>The words.</returns>
        public string Status(double minutes, string? duty = null)
        {
            if (person.JailedUntil > minutes)
            {
                return $"In jail, {Math.Ceiling((person.JailedUntil - minutes) / 60)} h to go";
            }

            if (person.HurtUntil > minutes)
            {
                return $"Laid up, {Math.Ceiling((person.HurtUntil - minutes) / 60)} h to go";
            }

            if (person.Mission != 0)
            {
                return "On a mission";
            }

            if (duty is not null)
            {
                return person.Activity == Activity.Sleeping ? "Asleep" : duty;
            }

            if (person.Attending)
            {
                return "Sitting through rites";
            }

            string activity = person.Activity switch
            {
                Activity.AtHome => "At home",
                Activity.Waiting => "Idle",
                Activity.Chores => "Doing chores",
                _ => person.Activity.ToString(),
            };
            // Somebody on the way with nothing to do there is just walking.
            return !person.IsMoving ? activity : person.Activity == Activity.Waiting ? "Walking" : $"Walking ({activity.ToLowerInvariant()})";
        }
    }
}
