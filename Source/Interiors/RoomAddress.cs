namespace Markwardt.CultManager;

/// <summary>
/// Which room of a building is meant.
/// </summary>
/// <param name="Floor">The floor, from the ground up.</param>
/// <param name="Room">The room's place in that floor's list.</param>
internal readonly record struct RoomAddress(int Floor, int Room);
