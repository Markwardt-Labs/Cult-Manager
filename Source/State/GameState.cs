namespace Markwardt.CultManager;

/// <summary>
/// Everything that is saved. The town itself is rebuilt from the seed.
/// </summary>
internal sealed class GameState
{
    /// <summary>Gets or sets the version of the save format.</summary>
    public int Version { get; set; } = 7;

    /// <summary>Gets or sets which cult this is, which names its saved game; empty until first saved.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets whether the prophet's opening has still to be shown.</summary>
    public bool Unwelcomed { get; set; }

    /// <summary>Gets or sets the seed the town was built from.</summary>
    public int Seed { get; set; }

    /// <summary>Gets or sets the game time in minutes since the first midnight.</summary>
    public double Minutes { get; set; } = 8 * 60;

    /// <summary>Gets or sets how readily the town grows suspicious.</summary>
    public Wariness Wariness { get; set; } = Wariness.Ordinary;

    /// <summary>Gets or sets what the cult is called and looks like.</summary>
    public CultIdentity Identity { get; set; } = new();

    /// <summary>Gets or sets the cult.</summary>
    public CultState Cult { get; set; } = new();

    /// <summary>Gets or sets everybody, indexed by identifier, the prophet first.</summary>
    public List<Person> People { get; set; } = [];

    /// <summary>Gets or sets the missions under way.</summary>
    public List<Mission> Missions { get; set; } = [];

    /// <summary>Gets or sets the fights under way.</summary>
    public List<Skirmish> Skirmishes { get; set; } = [];

    /// <summary>Gets or sets how each planned mission was last sent out, so it can be sent again.</summary>
    public Dictionary<MissionKind, Outing> Outings { get; set; } = [];

    /// <summary>Gets or sets the identifier of the next mission.</summary>
    public int NextMission { get; set; } = 1;

    /// <summary>Gets or sets what has happened and waits for an answer, or null.</summary>
    public PendingHappening? Happening { get; set; }

    /// <summary>Gets or sets the game minute from which something else may happen, or 0 before the first is due.</summary>
    public double NextHappening { get; set; }

    /// <summary>Gets or sets the last few things that happened, oldest first, so that they do not come round at once.</summary>
    public List<HappeningKind> RecentHappenings { get; set; } = [];

    /// <summary>Gets or sets what duties have brought in since the last report.</summary>
    public DutyTake DutyTake { get; set; } = new();


    /// <summary>Gets or sets which place this state is of: the others are kept in <see cref="Elsewhere"/>.</summary>
    public Locale Locale { get; set; }

    /// <summary>Gets or sets the states of the other places the cult has been to, while this one is in play.</summary>
    public List<GameState> Elsewhere { get; set; } = [];

    /// <summary>Gets or sets what the cult has done beyond the valley. It is kept with the place in play.</summary>
    public ConquestState Conquest { get; set; } = new();

    /// <summary>Gets or sets whether the cult has taken this place: the valley is taken by the Final Rite or the election, the city by the end of its own climb.</summary>
    public bool Finished { get; set; }

    /// <summary>Gets or sets the day on which the town was taken, 0 while it has not been or where that was not kept.</summary>
    public int FinishedDay { get; set; }

    /// <summary>Gets or sets how many were faithful when the town was taken, 0 while it has not been or where that was not kept.</summary>
    public int FinishedFaithful { get; set; }

    /// <summary>Gets the level of the climb in this place: the cult's reputation in the valley, its standing in the city.</summary>
    [JsonIgnore]
    public int Level
    {
        get => Locale == Locale.Valley ? Cult.ReputationLevel : Cult.CityLevel;
        set
        {
            if (Locale == Locale.Valley)
            {
                Cult.ReputationLevel = value;
            }
            else
            {
                Cult.CityLevel = value;
            }
        }
    }

    /// <summary>Gets the reputation earned towards the next level of the climb in this place.</summary>
    [JsonIgnore]
    public int Points
    {
        get => Locale == Locale.Valley ? Cult.Reputation : Cult.CityPoints;
        set
        {
            if (Locale == Locale.Valley)
            {
                Cult.Reputation = value;
            }
            else
            {
                Cult.CityPoints = value;
            }
        }
    }

    /// <summary>Gets the day, counted from 1.</summary>
    [JsonIgnore]
    public int Day => (int)(Minutes / 1440) + 1;

    /// <summary>Gets the minute of the day.</summary>
    [JsonIgnore]
    public int Clock => (int)(Minutes % 1440);

    /// <summary>Gets the day of the week.</summary>
    [JsonIgnore]
    public Weekday Weekday => (Weekday)((Day - 1) % 7);

    /// <summary>
    /// Gets the day whose evening this is: the small hours still belong to the night before.
    /// </summary>
    [JsonIgnore]
    public int Evening => (int)((Minutes - 120) / 1440) + 1;

    /// <summary>Gets whether it is dark.</summary>
    [JsonIgnore]
    public bool IsNight => Clock >= 20 * 60 || Clock < 6 * 60;

    /// <summary>Gets a line telling this game from another.</summary>
    [JsonIgnore]
    public string Summary => $"{Identity.Name}, day {Day}, {(Locale == Locale.City ? (Finished ? "city taken" : $"city standing {Cult.CityLevel}") : Finished ? "town taken" : $"reputation {Cult.ReputationLevel}")}, {Followers.Count()} faithful{(Wariness == Wariness.Ordinary ? string.Empty : $", {Wariness.ToString().ToLowerInvariant()} town")}";

    /// <summary>Gets the player's character.</summary>
    [JsonIgnore]
    public Person Prophet => People[0];

    /// <summary>Gets the members of the cult, not counting the prophet.</summary>
    [JsonIgnore]
    public IEnumerable<Person> Followers => People.Where(person => person.IsFollower);

    /// <summary>
    /// Gets how many officials do the cult's bidding, whether blackmailed or converted.
    /// </summary>
    [JsonIgnore]
    public int OfficialsHeld => People.Count(person => person.Role is Role.Mayor or Role.Councillor && (person.IsFollower || Cult.Blackmailed.Contains(person.Id)));

    /// <summary>
    /// Gets the official whom blackmail would reach next, or null once none is left. A mayor voted out is not worth it.
    /// </summary>
    [JsonIgnore]
    public Person? NextOfficial => People.FirstOrDefault(person => (person.Role == Role.Councillor || (person.Role == Role.Mayor && !Cult.ElectionWon)) && !Cult.Blackmailed.Contains(person.Id) && !person.IsFollower && !person.Gone);

    /// <summary>
    /// Gets the businesses and organizations whose heads have joined the cult.
    /// </summary>
    [JsonIgnore]
    public IEnumerable<int> Controlled => People.Where(person => person.IsFollower && person.Owns >= 0).Select(person => person.Owns);

    /// <summary>
    /// Gets how many of the town's two voices, the radio and the newspaper, are the cult's.
    /// </summary>
    [JsonIgnore]
    public int Voices => People.Count(person => person.IsFollower && person.Owns >= 0 && person.Role is Role.Host or Role.Reporter);

    /// <summary>
    /// Gets how far the whole town leans toward the cult, 0 to 100.
    /// </summary>
    [JsonIgnore]
    public double Support => People.Count <= 1 ? 0 : People.Skip(1).Where(person => !person.Gone).Average(person => person.IsFollower ? 100 : person.Opinion);
}
