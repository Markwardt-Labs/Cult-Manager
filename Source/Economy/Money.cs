namespace Markwardt.CultManager;

/// <summary>
/// Writes sums of money the same way everywhere.
/// </summary>
internal static class MoneyExtensions
{
    extension(int amount)
    {
        /// <summary>Gets the sum with its sign and the thousands marked off.</summary>
        public string Dollars => string.Create(CultureInfo.InvariantCulture, $"${amount:N0}");
    }
}
