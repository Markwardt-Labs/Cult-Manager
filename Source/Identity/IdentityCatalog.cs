namespace Markwardt.CultManager;

/// <summary>
/// The choices a cult's identity is made from.
/// </summary>
internal interface IIdentityCatalog
{
    /// <summary>
    /// Gets how long a name may be.
    /// </summary>
    int NameLength { get; }

    /// <summary>
    /// Gets the reputation level the preacher's robe is earned at.
    /// </summary>
    int PreachingLevel { get; }

    /// <summary>
    /// Gets the depth of the dark arts the vestments are earned at.
    /// </summary>
    int VestmentDepth { get; }

    /// <summary>
    /// Gets the names of the four styles of hair, in order.
    /// </summary>
    /// <param name="body">Whose.</param>
    /// <returns>The names.</returns>
    IReadOnlyList<string> Styles(ProphetBody body);

    /// <summary>
    /// Gets the colour of a cloth.
    /// </summary>
    /// <param name="cloth">The cloth.</param>
    /// <returns>The colour.</returns>
    Color Of(ClothColor cloth);

    /// <summary>
    /// Gets the colour of a trim.
    /// </summary>
    /// <param name="trim">The trim.</param>
    /// <returns>The colour.</returns>
    Color Of(TrimColor trim);

    /// <summary>
    /// Gets the colour of a robe.
    /// </summary>
    /// <param name="robe">The robe.</param>
    /// <returns>The colour.</returns>
    Color Of(RobeColor robe);

    /// <summary>
    /// Gets the colour of a skin.
    /// </summary>
    /// <param name="skin">The skin.</param>
    /// <returns>The colour.</returns>
    Color Of(SkinTone skin);

    /// <summary>
    /// Gets the colour of hair.
    /// </summary>
    /// <param name="hair">The hair.</param>
    /// <returns>The colour.</returns>
    Color Of(HairColor hair);

    /// <summary>
    /// Gets the outfits a cult has earned for its prophet, the best last.
    /// </summary>
    /// <param name="cult">The cult.</param>
    /// <returns>The outfits.</returns>
    IReadOnlyList<ProphetOutfit> Outfits(CultState cult);

    /// <summary>
    /// Makes an identity fit for use: names trimmed, shortened and never empty, choices that exist.
    /// </summary>
    /// <param name="identity">What was asked for.</param>
    /// <returns>What can be used.</returns>
    CultIdentity Settle(CultIdentity identity);

    /// <summary>
    /// Makes up an identity.
    /// </summary>
    /// <returns>The identity.</returns>
    CultIdentity Invent();
}

/// <inheritdoc />
internal sealed class IdentityCatalog(IDice dice) : IIdentityCatalog
{
    private readonly List<string> men = ["Wild beard", "Short", "Long", "Shaved"];
    private readonly List<string> women = ["Long", "Bob", "Tied back", "Wild"];
    private readonly List<string> cults = ["The Open Eye", "The Pale Moon", "Children of the Deep", "The Quiet Door", "Order of the Last Lamp", "The Hollow Choir", "Daughters of Ash", "The Ninth Tide"];
    private readonly List<string> hisNames = ["The Prophet", "Brother Amos", "Father Silas", "Elias Crane", "The Shepherd", "Mister Vane"];
    private readonly List<string> herNames = ["The Prophet", "Sister Agnes", "Mother Ruth", "Delia Crane", "The Seer", "Missus Vane"];

    /// <inheritdoc />
    public int NameLength => 24;

    /// <inheritdoc />
    public int PreachingLevel => 5;

    /// <inheritdoc />
    public int VestmentDepth => 1;

    /// <inheritdoc />
    public IReadOnlyList<string> Styles(ProphetBody body)
        => body == ProphetBody.Woman ? women : men;

    /// <inheritdoc />
    public Color Of(ClothColor cloth)
        => cloth switch
        {
            ClothColor.Violet => Color.Color8(104, 48, 150),
            ClothColor.Sapphire => Color.Color8(38, 72, 156),
            ClothColor.Teal => Color.Color8(22, 110, 112),
            ClothColor.Emerald => Color.Color8(40, 114, 54),
            ClothColor.Amber => Color.Color8(188, 106, 24),
            ClothColor.Rose => Color.Color8(174, 58, 112),
            ClothColor.Ash => Color.Color8(94, 92, 102),
            ClothColor.Bone => Color.Color8(190, 176, 148),
            _ => Color.Color8(146, 34, 40),
        };

    /// <inheritdoc />
    public Color Of(TrimColor trim)
        => trim switch
        {
            TrimColor.Silver => Color.Color8(190, 200, 214),
            TrimColor.Ivory => Color.Color8(236, 228, 204),
            TrimColor.Copper => Color.Color8(208, 118, 74),
            TrimColor.Jade => Color.Color8(112, 198, 152),
            TrimColor.Amethyst => Color.Color8(186, 142, 232),
            _ => Color.Color8(220, 176, 84),
        };

    /// <inheritdoc />
    public Color Of(RobeColor robe)
        => robe switch
        {
            RobeColor.Midnight => Color.Color8(32, 44, 82),
            RobeColor.Pitch => Color.Color8(32, 29, 34),
            RobeColor.Blood => Color.Color8(90, 26, 32),
            RobeColor.Moss => Color.Color8(42, 68, 46),
            RobeColor.Earth => Color.Color8(96, 70, 48),
            RobeColor.Ash => Color.Color8(112, 108, 114),
            RobeColor.Linen => Color.Color8(200, 192, 172),
            _ => Color.Color8(58, 48, 62),
        };

    /// <inheritdoc />
    public Color Of(SkinTone skin)
        => skin switch
        {
            SkinTone.Fair => Color.Color8(238, 196, 158),
            SkinTone.Tan => Color.Color8(196, 142, 100),
            SkinTone.Brown => Color.Color8(150, 102, 72),
            SkinTone.Deep => Color.Color8(112, 74, 56),
            _ => Color.Color8(226, 178, 136),
        };

    /// <inheritdoc />
    public Color Of(HairColor hair)
        => hair switch
        {
            HairColor.Black => Color.Color8(46, 36, 38),
            HairColor.Blonde => Color.Color8(214, 174, 98),
            HairColor.Ginger => Color.Color8(180, 96, 48),
            HairColor.Grey => Color.Color8(160, 154, 148),
            HairColor.White => Color.Color8(226, 224, 218),
            HairColor.Violet => Color.Color8(122, 72, 156),
            _ => Color.Color8(100, 64, 42),
        };

    /// <inheritdoc />
    public IReadOnlyList<ProphetOutfit> Outfits(CultState cult)
    {
        List<ProphetOutfit> earned = [ProphetOutfit.Rags];
        if (cult.ReputationLevel >= PreachingLevel)
        {
            earned.Add(ProphetOutfit.Preacher);
        }

        if (cult.DarkLevel >= VestmentDepth)
        {
            earned.Add(ProphetOutfit.Vestments);
        }

        return earned;
    }

    /// <inheritdoc />
    public CultIdentity Settle(CultIdentity identity)
    {
        CultIdentity plain = new();
        return identity with
        {
            Name = Tidy(identity.Name, plain.Name),
            Prophet = Tidy(identity.Prophet, plain.Prophet),
            Symbol = Enum.IsDefined(identity.Symbol) ? identity.Symbol : plain.Symbol,
            Cloth = Enum.IsDefined(identity.Cloth) ? identity.Cloth : plain.Cloth,
            Trim = Enum.IsDefined(identity.Trim) ? identity.Trim : plain.Trim,
            Robe = Enum.IsDefined(identity.Robe) ? identity.Robe : plain.Robe,
            Body = Enum.IsDefined(identity.Body) ? identity.Body : plain.Body,
            Style = Math.Clamp(identity.Style, 0, 3),
            Skin = Enum.IsDefined(identity.Skin) ? identity.Skin : plain.Skin,
            Hair = Enum.IsDefined(identity.Hair) ? identity.Hair : plain.Hair,
            Outfit = identity.Outfit is ProphetOutfit outfit && Enum.IsDefined(outfit) ? outfit : null,
        };
    }

    /// <inheritdoc />
    public CultIdentity Invent()
    {
        ProphetBody body = Pick<ProphetBody>();
        List<string> names = body == ProphetBody.Woman ? herNames : hisNames;
        return new()
        {
            Name = cults[dice.Range(0, cults.Count - 1)],
            Prophet = names[dice.Range(0, names.Count - 1)],
            Symbol = Pick<CultSymbol>(),
            Cloth = Pick<ClothColor>(),
            Trim = Pick<TrimColor>(),
            Robe = Pick<RobeColor>(),
            Body = body,
            Style = dice.Range(0, 3),
            Skin = Pick<SkinTone>(),
            Hair = Pick<HairColor>(),
        };
    }

    private T Pick<T>()
        where T : struct, Enum
    {
        T[] all = Enum.GetValues<T>();
        return all[dice.Range(0, all.Length - 1)];
    }

    private string Tidy(string? name, string otherwise)
    {
        // Braces would be read as places for names in the stories.
        string tidy = new string([.. (name ?? string.Empty).Where(letter => !char.IsControl(letter) && letter is not ('{' or '}'))]).Trim();
        tidy = tidy.Length > NameLength ? tidy[..NameLength].TrimEnd() : tidy;
        return tidy.Length > 0 ? tidy : otherwise;
    }
}
