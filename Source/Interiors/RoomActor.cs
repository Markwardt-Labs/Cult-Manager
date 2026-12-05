namespace Markwardt.CultManager;

/// <summary>
/// One person as they appear in the building being looked into.
/// </summary>
internal sealed class RoomActor
{
    /// <summary>Gets who they are.</summary>
    public required int Person { get; init; }

    /// <summary>Gets or sets which floor they are on.</summary>
    public int Floor { get; set; }

    /// <summary>Gets or sets where their feet are, in cells.</summary>
    public Vector2 Position { get; set; }

    /// <summary>Gets or sets the heading.</summary>
    public Facing Facing { get; set; }

    /// <summary>Gets or sets the place they have or are walking to, or null while leaving.</summary>
    public Spot? Spot { get; set; }

    /// <summary>Gets or sets what they were doing when the place was chosen.</summary>
    public Activity Activity { get; set; }

    /// <summary>Gets or sets who they have gone to stand before, or null.</summary>
    public int? Partner { get; set; }

    /// <summary>Gets or sets what they are seen doing.</summary>
    public Pose Pose { get; set; }

    /// <summary>Gets or sets whether they are sitting.</summary>
    public bool Seated { get; set; }

    /// <summary>Gets or sets whether they are lying down.</summary>
    public bool Lying { get; set; }

    /// <summary>Gets or sets who sits beside them to chat with, or null.</summary>
    public int? Companion { get; set; }

    /// <summary>Gets the positions still to walk through, each with its floor; a change of floor is made at once.</summary>
    public Queue<(int Floor, Vector2 At)> Path { get; } = new();

    /// <summary>Gets or sets the cells walked, for the swing of the legs.</summary>
    public float Walked { get; set; }

    /// <summary>Gets whether they are walking.</summary>
    public bool Walking => Path.Count > 0;

    /// <summary>Gets whether they are on the way out.</summary>
    public bool Leaving => Spot is null;
}
