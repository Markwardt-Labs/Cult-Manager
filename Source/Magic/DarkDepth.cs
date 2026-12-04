namespace Markwardt.CultManager;

/// <summary>
/// A depth of the dark magic: what must be given for it, and what it gives back.
/// </summary>
internal sealed record DarkDepth
{
    /// <summary>Gets the depth, from 1.</summary>
    public required int Level { get; init; }

    /// <summary>Gets its name.</summary>
    public required string Name { get; init; }

    /// <summary>Gets what the prophet gains.</summary>
    public required string Boon { get; init; }

    /// <summary>Gets how many followers must be given.</summary>
    public required int Offerings { get; init; }

    /// <summary>Gets how many of those must be Acolytes or higher.</summary>
    public int Acolytes { get; init; }

    /// <summary>Gets the demand in words.</summary>
    public string Price => Acolytes switch
    {
        0 => Offerings == 1 ? "1 follower" : $"{Offerings} followers",
        1 => $"{Offerings} followers, 1 of them an Acolyte or higher",
        _ => $"{Offerings} followers, {Acolytes} of them Acolytes or higher",
    };
}
