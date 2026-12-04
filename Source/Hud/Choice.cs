namespace Markwardt.CultManager;

/// <summary>
/// One button of a dialog.
/// </summary>
/// <param name="Text">Its words.</param>
/// <param name="Chosen">What it does after the dialog closes.</param>
/// <param name="Refusal">Why it cannot be chosen, or null if it can.</param>
/// <param name="Escape">Whether the Escape key chooses it.</param>
internal readonly record struct Choice(string Text, Action Chosen, string? Refusal = null, bool Escape = false);
