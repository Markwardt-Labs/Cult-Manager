namespace Markwardt.CultManager;

/// <summary>
/// One page of the side panel. It is rebuilt only when its signature changes, so hovering and
/// scrolling are not disturbed.
/// </summary>
internal interface ISidePage
{
    /// <summary>
    /// Gets which page this is.
    /// </summary>
    PageKind Kind { get; }

    /// <summary>
    /// Sums up everything the page shows.
    /// </summary>
    /// <returns>A text that changes when the page should.</returns>
    string Signature();

    /// <summary>
    /// Builds the page.
    /// </summary>
    /// <param name="into">An empty stack.</param>
    void Build(VBoxContainer into);
}
