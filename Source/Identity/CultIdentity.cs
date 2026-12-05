namespace Markwardt.CultManager;

/// <summary>
/// What the player chose to call their cult and what it and its prophet look like. The defaults are
/// what a game saved without any of this had.
/// </summary>
internal sealed record CultIdentity
{
    /// <summary>Gets the cult's name.</summary>
    public string Name { get; init; } = "The Open Eye";

    /// <summary>Gets the prophet's name.</summary>
    public string Prophet { get; init; } = "The Prophet";

    /// <summary>Gets the cult's mark.</summary>
    public CultSymbol Symbol { get; init; } = CultSymbol.Eye;

    /// <summary>Gets the colour of banners and sashes.</summary>
    public ClothColor Cloth { get; init; } = ClothColor.Crimson;

    /// <summary>Gets the colour of trim.</summary>
    public TrimColor Trim { get; init; } = TrimColor.Gold;

    /// <summary>Gets the colour of robes.</summary>
    public RobeColor Robe { get; init; } = RobeColor.Dusk;

    /// <summary>Gets whether the prophet is a man or a woman.</summary>
    public ProphetBody Body { get; init; } = ProphetBody.Man;

    /// <summary>Gets which of the body's four styles of hair the prophet wears, 0 to 3.</summary>
    public int Style { get; init; }

    /// <summary>Gets the prophet's skin.</summary>
    public SkinTone Skin { get; init; } = SkinTone.Peach;

    /// <summary>Gets the prophet's hair.</summary>
    public HairColor Hair { get; init; } = HairColor.Chestnut;

    /// <summary>
    /// Gets the prophet's row of the people sheet for a stage of dress.
    /// </summary>
    /// <param name="dress">0 for the vagrant, 1 for the robed preacher, 2 for the high priest.</param>
    /// <returns>The appearance.</returns>
    public int Look(int dress)
    {
        // The first appearance sits among the townsfolk's rows; the other seven follow them all.
        int variant = ((int)Body * 4) + Math.Clamp(Style, 0, 3);
        return variant == 0 ? 16 + dress : 23 + ((variant - 1) * 3) + dress;
    }

    /// <summary>
    /// Gets the prophet's appearance as far as the cult has come.
    /// </summary>
    /// <param name="cult">The cult.</param>
    /// <returns>The appearance.</returns>
    public int Look(CultState cult)
        => Look(cult.DarkLevel >= 1 ? 2 : cult.ReputationLevel >= 5 ? 1 : 0);

    /// <summary>
    /// Puts the cult's and the prophet's names into a text written with <c>{cult}</c> and <c>{prophet}</c>.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The words to show.</returns>
    public string Speak(string text)
        => text.Replace("{cult}", Name).Replace("{prophet}", Prophet);
}
