namespace Markwardt.CultManager;

/// <summary>
/// A district of a large map, and the place that stands for it.
/// </summary>
/// <param name="Name">What it is called.</param>
/// <param name="Region">The cells it covers.</param>
/// <param name="Seat">The place that is the district's heart, or -1.</param>
internal sealed record Quarter(string Name, GridRegion Region, int Seat);
