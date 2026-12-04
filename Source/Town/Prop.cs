namespace Markwardt.CultManager;

/// <summary>
/// One small thing standing in town.
/// </summary>
/// <param name="Kind">What it is.</param>
/// <param name="Cell">Its footprint cell with the lowest column and row.</param>
internal readonly record struct Prop(PropKind Kind, GridCell Cell);
