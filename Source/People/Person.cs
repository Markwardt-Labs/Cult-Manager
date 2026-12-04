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

    /// <summary>Gets or sets the role in town.</summary>
    public Role Role { get; set; }

    /// <summary>Gets or sets the place they sleep.</summary>
    public int Home { get; set; }

    /// <summary>Gets or sets the place they work, or -1.</summary>
    public int Work { get; set; } = -1;

    /// <summary>Gets or sets how readily they are swayed; about 1 is ordinary.</summary>
    public double Susceptibility { get; set; } = 1;

    /// <summary>Gets or sets how well off they are, 1 to 5.</summary>
    public int Wealth { get; set; } = 2;

    /// <summary>Gets or sets their talents, indexed by <see cref="Skill"/>.</summary>
    public int[] Skills { get; set; } = [1, 1, 1, 1];

    /// <summary>Gets or sets how far they have been drawn in, 0 to 100.</summary>
    public double Conviction { get; set; }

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

    /// <summary>Gets or sets what they are doing.</summary>
    public Activity Activity { get; set; }

    /// <summary>Gets or sets the mission that holds them, or 0.</summary>
    public int Mission { get; set; }

    /// <summary>Gets or sets the game minute they are released from jail.</summary>
    public double JailedUntil { get; set; }

    /// <summary>Gets or sets the game minute they are fit again.</summary>
    public double HurtUntil { get; set; }

    /// <summary>Gets or sets the heading.</summary>
    public Facing Facing { get; set; } = Facing.SouthEast;

    /// <summary>Gets or sets the cells still to walk through.</summary>
    [JsonIgnore]
    public Queue<GridCell> Path { get; set; } = new();

    /// <summary>Gets whether this is the player's character.</summary>
    [JsonIgnore]
    public bool IsProphet => Role == Role.Prophet;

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
