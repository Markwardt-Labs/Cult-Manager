namespace Markwardt.CultManager;

/// <summary>
/// Writes sums of funds the same way everywhere.
/// </summary>
internal static class FundsExtensions
{
    extension(int amount)
    {
        /// <summary>Gets the bare sum with the thousands marked off, to be set before or without its icon.</summary>
        public string Figure => string.Create(CultureInfo.InvariantCulture, $"{amount:N0}");

        /// <summary>Gets the sum with the funds icon after it.</summary>
        public string AsFunds => $"{amount.Figure}{Icon.Funds.Glyph}";
    }
}
