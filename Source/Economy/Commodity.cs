namespace Markwardt.CultManager;

/// <summary>
/// Something the cult has more or less of from day to day.
/// </summary>
internal enum Commodity
{
    /// <summary>Dollars.</summary>
    Funds,

    /// <summary>Food and materials.</summary>
    Supplies,

    /// <summary>Paper to hand out.</summary>
    Pamphlets,

    /// <summary>Dark essence.</summary>
    Essence,

    /// <summary>Police attention, which is better kept low.</summary>
    Heat,
}

/// <summary>
/// Pictures the commodities.
/// </summary>
internal static class CommodityExtensions
{
    extension(Commodity commodity)
    {
        /// <summary>Gets its icon.</summary>
        public Icon Icon => commodity switch
        {
            Commodity.Funds => Icon.Funds,
            Commodity.Supplies => Icon.Supplies,
            Commodity.Pamphlets => Icon.Pamphlets,
            Commodity.Essence => Icon.Essence,
            _ => Icon.Heat,
        };
    }
}
