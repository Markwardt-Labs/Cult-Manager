namespace Markwardt.CultManager;

/// <summary>
/// One small thing standing in town.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Cell">Its footprint cell with the lowest column and row.</param>
/// <param name="Look">Which of its pictures it wears; for a parked car, its row of the car sheet plus eight times its facing.</param>
internal readonly record struct Prop(PropKind Kind, GridCell Cell, int Look = 0);
