namespace Markwardt.CultManager;

/// <summary>
/// One inhabitant of the town, including the prophet.
/// </summary>
internal sealed class Person
{
    /// <summary>Gets or sets the identifier, which is also the position in the list of people.</summary>
    public int Id { get; set; }

    /// <summary>Gets or sets the full name.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Gets or sets the appearance, a block of rows in the character sheet.</summary>
    public int Look { get; set; }

    /// <summary>Gets or sets the appearance they had before they were put into robes, or null.</summary>
    public int? Plain { get; set; }

    /// <summary>Gets or sets the role in town.</summary>
    public Role Role { get; set; }

    /// <summary>Gets or sets the place they sleep, or -1 for somebody with no roof, who sleeps on the ground.</summary>
    public int Home { get; set; }

    /// <summary>Gets or sets the place they work, or -1.</summary>
    public int Work { get; set; } = -1;

    /// <summary>Gets or sets the minute of the day they get up.</summary>
    public int Rises { get; set; } = 7 * 60;

    /// <summary>Gets or sets the minute of the day their shift begins.</summary>
    public int ShiftStart { get; set; }

    /// <summary>Gets or sets how long their shift lasts in minutes, or 0 without a job.</summary>
    public int ShiftMinutes { get; set; }

    /// <summary>Gets or sets the days they do not work, a bit for each <see cref="Weekday"/>.</summary>
    public int DaysOff { get; set; }

    /// <summary>Gets or sets how readily they are swayed; about 1 is ordinary.</summary>
    public double Susceptibility { get; set; } = 1;

    /// <summary>Gets or sets who they share a bed with, or -1. Both of a couple name each other.</summary>
    public int Spouse { get; set; } = -1;

    /// <summary>Gets or sets how well off they are, 1 to 5.</summary>
    public int Wealth { get; set; } = 2;

    /// <summary>Gets or sets their talents, indexed by <see cref="Skill"/>.</summary>
    public int[] Skills { get; set; } = [1, 1, 1, 1];

    /// <summary>
    /// Gets or sets how far the town talk has turned them toward the cult, 0 to 100.
    /// </summary>
    public double Opinion { get; set; }

    /// <summary>
    /// Gets or sets whether the cult knows who they are and what they need.
    /// </summary>
    public bool Known { get; set; }

    /// <summary>
    /// Gets or sets how much they trust the prophet, 0 to 100.
    /// </summary>
    public double Confidence { get; set; }

    /// <summary>
    /// Gets or sets how far the rites have taken hold, 0 to 100; at 100 they join.
    /// </summary>
    public double Brainwash { get; set; }

    /// <summary>
    /// Gets or sets the game minute from which they can keep another vigil.
    /// </summary>
    public double NextRitual { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the business or organization they run, or -1.
    /// </summary>
    public int Owns { get; set; } = -1;

    /// <summary>
    /// Gets or sets their standing within the cult.
    /// </summary>
    public Rank Rank { get; set; }

    /// <summary>
    /// Gets or sets the highest rank whose talents they already have, kept if they leave and come back.
    /// </summary>
    public Rank Rewarded { get; set; }

    /// <summary>
    /// Gets or sets whether they were given to the dark and are no longer anywhere.
    /// </summary>
    public bool Gone { get; set; }

    /// <summary>Gets or sets whether they belong to the cult.</summary>
    public bool IsFollower { get; set; }

    /// <summary>Gets or sets a follower's loyalty, 0 to 100.</summary>
    public double Loyalty { get; set; } = 60;

    /// <summary>Gets or sets the experience gained on missions.</summary>
    public int Experience { get; set; }

    /// <summary>Gets or sets the column position, in fractional cells.</summary>
    public float X { get; set; }

    /// <summary>Gets or sets the row position, in fractional cells.</summary>
    public float Y { get; set; }

    /// <summary>Gets or sets the place they are inside or standing at, or -1 while on the way.</summary>
    public int At { get; set; } = -1;

    /// <summary>Gets or sets the place they are heading for or staying at, or -1 for a bare spot.</summary>
    public int Goal { get; set; } = -1;

    /// <summary>Gets or sets the column and row the prophet is walking to, or null, so that a saved walk goes on.</summary>
    public float[]? Bound { get; set; }

    /// <summary>Gets or sets whether a loaded walk has yet to be taken up again.</summary>
    [JsonIgnore]
    public bool Resuming { get; set; }

    /// <summary>Gets or sets what they are doing.</summary>
    public Activity Activity { get; set; }

    /// <summary>Gets or sets the mission that holds them, or 0.</summary>
    public int Mission { get; set; }

    /// <summary>Gets or sets what the prophet or a follower keeps at until told otherwise, or null.</summary>
    public DutyKind? Doing { get; set; }

    /// <summary>Gets or sets who their duty is about, or -1.</summary>
    public int Subject { get; set; } = -1;

    /// <summary>Gets or sets how they are winning that person's trust.</summary>
    public Approach Approach { get; set; }

    /// <summary>Gets or sets the place they were told to do their duty at, or -1 to choose for themselves.</summary>
    public int Post { get; set; } = -1;

    /// <summary>Gets or sets whether they are working down the list of people to win over.</summary>
    public bool Rounds { get; set; }

    /// <summary>Gets or sets what fills their time between visits while they are on their rounds.</summary>
    public DutyKind? Fallback { get; set; }

    /// <summary>Gets or sets how far they have got with their duty.</summary>
    public Labor Labor { get; set; } = new();

    /// <summary>Gets or sets how many minutes they have spent winning people over, which teaches them.</summary>
    public double Studied { get; set; }

    /// <summary>Gets or sets whether the prophet has called them to his side, to go where he goes.</summary>
    public bool Entourage { get; set; }

    /// <summary>Gets or sets whether they went with the prophet to another place, leaving only this record of them behind.</summary>
    public bool Away { get; set; }

    /// <summary>Gets or sets who they are in the other place they have been to, or -1.</summary>
    public int Twin { get; set; } = -1;

    /// <summary>Gets or sets whether they are at the cult's home sitting through rites.</summary>
    public bool Attending { get; set; }

    /// <summary>Gets or sets the game minute they are released from jail.</summary>
    public double JailedUntil { get; set; }

    /// <summary>Gets or sets the game minute they are fit again.</summary>
    public double HurtUntil { get; set; }

    /// <summary>Gets or sets the heading.</summary>
    public Facing Facing { get; set; } = Facing.SouthEast;

    /// <summary>Gets or sets the spots still to walk through.</summary>
    [JsonIgnore]
    public Queue<Vector2> Path { get; set; } = new();

    /// <summary>Gets or sets the gesture they are making.</summary>
    [JsonIgnore]
    public Pose Pose { get; set; }

    /// <summary>Gets or sets whether they are sitting on a bench out of doors.</summary>
    [JsonIgnore]
    public bool Seated { get; set; }

    /// <summary>Gets or sets who they are face to face with, or null.</summary>
    [JsonIgnore]
    public int? Partner { get; set; }

    /// <summary>Gets or sets whether they are out of doors at a building rather than inside it.</summary>
    [JsonIgnore]
    public bool Outside { get; set; }

    /// <summary>Gets or sets whether somebody else's business holds them from their routine.</summary>
    [JsonIgnore]
    public bool Engaged { get; set; }

    /// <summary>Gets or sets whether their steps are those of a column they march in.</summary>
    [JsonIgnore]
    public bool Led { get; set; }

    /// <summary>Gets or sets the way to turn on arriving, or null to keep the way they came.</summary>
    [JsonIgnore]
    public Facing? Heading { get; set; }

    /// <summary>Gets whether this is the player's character.</summary>
    [JsonIgnore]
    public bool IsProphet => Role == Role.Prophet;

    /// <summary>
    /// Gets whether they are a man or a woman, which follows the body they are drawn with: the townsfolk's second
    /// eight and the prophet's last four sets of clothes are women's.
    /// </summary>
    [JsonIgnore]
    public Gender Gender => (IsProphet ? Look >= 32 : Face is >= 8 and < 16) ? Gender.Female : Gender.Male;

    /// <summary>Gets the appearance that is theirs, whatever they have been put into.</summary>
    [JsonIgnore]
    public int Face => Look is 19 or 20 ? Plain ?? 0 : Look;

    /// <summary>Gets or sets the position in fractional cells.</summary>
    [JsonIgnore]
    public Vector2 Position
    {
        get => new(X, Y);
        set => (X, Y) = (value.X, value.Y);
    }

    /// <summary>Gets whether they are walking somewhere.</summary>
    [JsonIgnore]
    public bool IsMoving => Path.Count > 0;

    /// <summary>
    /// Gets a talent.
    /// </summary>
    /// <param name="skill">Which one.</param>
    /// <returns>Its level.</returns>
    public int Level(Skill skill)
        => Skills[(int)skill];
}
