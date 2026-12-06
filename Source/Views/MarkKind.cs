namespace Markwardt.CultManager;

/// <summary>
/// How somebody stands with the cult, told by the shape of the small mark over their head as well as its colour.
/// </summary>
internal enum MarkKind
{
    /// <summary>Known, and not yet open to the cult.</summary>
    Plain,

    /// <summary>Open to persuasion.</summary>
    Open,

    /// <summary>Trusts the cult completely and is ready for a rite.</summary>
    Ready,

    /// <summary>One of the faithful.</summary>
    Faithful,
}
