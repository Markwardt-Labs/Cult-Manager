namespace Markwardt.CultManager;

/// <summary>
/// What a duty brings in or uses up.
/// </summary>
internal enum Goods
{
    /// <summary>Dollars.</summary>
    Funds,

    /// <summary>Supplies.</summary>
    Supplies,

    /// <summary>Pamphlets.</summary>
    Pamphlets,

    /// <summary>Dark essence.</summary>
    Essence,
}

/// <summary>
/// Pictures what duties bring and use.
/// </summary>
internal static class GoodsExtensions
{
    extension(Goods goods)
    {
        /// <summary>Gets its icon.</summary>
        public Icon Icon => goods switch
        {
            Goods.Funds => Icon.Funds,
            Goods.Supplies => Icon.Supplies,
            Goods.Pamphlets => Icon.Pamphlets,
            _ => Icon.Essence,
        };
    }
}
