namespace Markwardt.CultManager;

/// <summary>
/// The fixed facts of one kind of mission.
/// </summary>
internal sealed record MissionDefinition
{
    /// <summary>Gets what it still waits for on the day it is learned, or an empty string.</summary>
    public string Awaits { get; init; } = string.Empty;

    /// <summary>Gets the kind.</summary>
    public required MissionKind Kind { get; init; }

    /// <summary>Gets the name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what the player is told it does.</summary>
    public required string Description { get; init; }

    /// <summary>Gets the stage that unlocks it.</summary>
    public required int Stage { get; init; }

    /// <summary>Gets the kinds of place it can be aimed at; empty when aimed at a person.</summary>
    public IReadOnlyList<SiteKind> Targets { get; init; } = [];

    /// <summary>Gets whether it is aimed at a person.</summary>
    public bool AtPerson { get; init; }

    /// <summary>Gets the fewest who can go.</summary>
    public int MinTeam { get; init; } = 1;

    /// <summary>Gets the most who can go.</summary>
    public int MaxTeam { get; init; } = 1;

    /// <summary>Gets the game minutes of work once there.</summary>
    public required int Duration { get; init; }

    /// <summary>Gets the money it costs.</summary>
    public int Money { get; init; }

    /// <summary>Gets the supplies it costs.</summary>
    public int Supplies { get; init; }

    /// <summary>Gets the pamphlets it costs.</summary>
    public int Pamphlets { get; init; }

    /// <summary>Gets the essence it costs.</summary>
    public int Essence { get; init; }

    /// <summary>Gets the talent that matters.</summary>
    public Skill Skill { get; init; } = Skill.Charm;

    /// <summary>Gets how much talent it asks; higher is harder.</summary>
    public int Difficulty { get; init; } = 2;

    /// <summary>Gets the police attention success draws; failure draws twice as much.</summary>
    public int Heat { get; init; }

    /// <summary>Gets when it may start.</summary>
    public Timing Timing { get; init; }

    /// <summary>Gets whether it cannot fail.</summary>
    public bool Certain { get; init; }

    /// <summary>Gets whether it is a fight.</summary>
    public bool Fight { get; init; }

    /// <summary>Gets whether it breaks the law.</summary>
    public bool Crime => Heat > 0;

    /// <summary>Gets what it is for.</summary>
    public required MissionGroup Group { get; init; }

    /// <summary>Gets who must take part.</summary>
    public Leader Leader { get; init; }

    /// <summary>Gets whether it can be done where the cult lives.</summary>
    public bool AtHome { get; init; }

    /// <summary>Gets whether the chosen person comes home with the cult for it.</summary>
    public bool Visits { get; init; }

    /// <summary>Gets whether it is ordered with one click, sending whoever is best placed.</summary>
    public bool Direct { get; init; }

    /// <summary>Gets whether it is ordered from somewhere other than the list of missions.</summary>
    public bool Hidden { get; init; }

    /// <summary>Gets how strongly it works on a person, where it does.</summary>
    public int Strength { get; init; }

    /// <summary>Gets whether it is aimed at a person.</summary>
    public bool ForPerson => AtPerson || Visits;
}

/// <summary>
/// Words about a mission.
/// </summary>
internal static class MissionDefinitionExtensions
{
    extension(MissionDefinition mission)
    {
        /// <summary>
        /// Spells out what a mission uses up.
        /// </summary>
        /// <param name="money">The money it costs now, which what the cult controls may change.</param>
        /// <returns>The words, or an empty string if it is free.</returns>
        public string Price(int money)
        {
            List<string> parts = [];
            if (money > 0)
            {
                parts.Add($"${money}");
            }

            if (mission.Supplies > 0)
            {
                parts.Add($"{mission.Supplies} supplies");
            }

            if (mission.Pamphlets > 0)
            {
                parts.Add($"{mission.Pamphlets} pamphlets");
            }

            if (mission.Essence > 0)
            {
                parts.Add($"{mission.Essence} essence");
            }

            return parts.Count == 0 ? string.Empty : "Costs " + string.Join(", ", parts);
        }

        /// <summary>
        /// Gets the police attention it draws, or an empty string if none.
        /// </summary>
        public string Notice => !mission.Crime ? string.Empty
            : mission.Fight || mission.Certain ? $"Draws {mission.Heat} police attention."
            : $"Draws {mission.Heat} police attention, twice that if it fails.";
    }
}
