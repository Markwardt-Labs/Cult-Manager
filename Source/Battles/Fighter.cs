namespace Markwardt.CultManager;

/// <summary>
/// One combatant in a fight.
/// </summary>
internal sealed class Fighter
{
    /// <summary>Gets or sets the person fighting, or -1 for one who is only part of this fight.</summary>
    public int Person { get; set; } = -1;

    /// <summary>Gets or sets whether they fight for the law.</summary>
    public bool Police { get; set; }

    /// <summary>Gets or sets the appearance.</summary>
    public int Look { get; set; }

    /// <summary>Gets or sets the health left.</summary>
    public double Health { get; set; }

    /// <summary>Gets or sets the full health.</summary>
    public double MaxHealth { get; set; }

    /// <summary>Gets or sets the harm of a blow.</summary>
    public double Power { get; set; }

    /// <summary>Gets or sets the column position.</summary>
    public float X { get; set; }

    /// <summary>Gets or sets the row position.</summary>
    public float Y { get; set; }

    /// <summary>Gets or sets the seconds left frozen in fear.</summary>
    public double Stunned { get; set; }

    /// <summary>Gets or sets the seconds until the next blow.</summary>
    public double Cooldown { get; set; }

    /// <summary>Gets or sets the heading.</summary>
    public Facing Facing { get; set; }

    /// <summary>Gets or sets whether they are walking toward a foe.</summary>
    [JsonIgnore]
    public bool Advancing { get; set; }

    /// <summary>Gets whether they are out of the fight.</summary>
    [JsonIgnore]
    public bool Down => Health <= 0;

    /// <summary>Gets or sets the position.</summary>
    [JsonIgnore]
    public Vector2 Position
    {
        get => new(X, Y);
        set => (X, Y) = (value.X, value.Y);
    }
}
