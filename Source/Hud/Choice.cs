namespace Markwardt.CultManager;

/// <summary>
/// One button of a dialog.
/// </summary>
/// <param name="Text">Its words.</param>
/// <param name="Chosen">What it does after the dialog closes.</param>
internal readonly record struct Choice(string Text, Action Chosen);
