namespace Markwardt.CultManager;

/// <summary>
/// Where the preferences are kept.
/// </summary>
internal sealed record PreferenceOptions
{
    /// <summary>Gets the file path.</summary>
    public required string Path { get; init; }
}
