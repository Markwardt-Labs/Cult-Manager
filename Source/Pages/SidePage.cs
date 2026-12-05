namespace Markwardt.CultManager;

/// <summary>
/// One page of the side panel. It is rebuilt only when its signature changes, so hovering and
/// scrolling are not disturbed. What changes by the minute is left out of the signature and updated in place.
/// </summary>
internal interface ISidePage
{
    /// <summary>Gets the group of a part that is scrolled into sight whenever the page is built.</summary>
    static StringName Reveal { get; } = "reveal";

    /// <summary>
    /// Gets which page this is.
    /// </summary>
    PageKind Kind { get; }

    /// <summary>
    /// Gets what heads the panel, above whatever scrolls.
    /// </summary>
    string Title { get; }

    /// <summary>
    /// Gets a count or state shown beside the title, short enough to share its line.
    /// </summary>
    string Aside => string.Empty;

    /// <summary>
    /// Gets what the page is about, shown on hover over a mark beside the title.
    /// </summary>
    string About => string.Empty;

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

    /// <summary>
    /// Brings up to date what the page changes in place. Called while the signature holds.
    /// </summary>
    void Update()
    {
    }
}
