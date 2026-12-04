namespace Markwardt.CultManager;

/// <summary>
/// What a traffic light shows. The order is the order of the frames of the lamp sheet.
/// </summary>
internal enum Lamp
{
    /// <summary>Wait at the line.</summary>
    Red,

    /// <summary>Stop if there is room to.</summary>
    Amber,

    /// <summary>Go.</summary>
    Green,
}
