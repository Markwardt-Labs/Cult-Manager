namespace Markwardt.CultManager;

/// <summary>
/// Writes sums of funds the same way everywhere.
/// </summary>
internal static class FundsExtensions
{
    extension(int amount)
    {
        /// <summary>Gets the bare sum with the thousands marked off, for places already headed as funds.</summary>
        public string Figure => string.Create(CultureInfo.InvariantCulture, $"{amount:N0}");

        /// <summary>Gets the sum named as funds.</summary>
        public string AsFunds => $"{amount.Figure} funds";
    }
}
