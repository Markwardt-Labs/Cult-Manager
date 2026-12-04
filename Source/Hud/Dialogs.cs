namespace Markwardt.CultManager;

/// <summary>
/// Modal dialogs, one at a time, holding time still while any is open.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Dialogs(ISimulation simulation) : Control
{
    private readonly Queue<(string Title, string Body, Choice[] Choices)> waiting = new();
    private bool open;

    /// <summary>Gets whether a dialog is showing.</summary>
    public bool Open => open;

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>
    /// Shows a dialog now, or after those already waiting.
    /// </summary>
    /// <param name="title">Its heading.</param>
    /// <param name="body">Its words.</param>
    /// <param name="choices">Its buttons; with none it has one to continue.</param>
    public void Ask(string title, string body, params Choice[] choices)
    {
        waiting.Enqueue((title, body, choices.Length > 0 ? choices : [new Choice("Continue", () => { })]));
        if (!open)
        {
            Next();
        }
    }

    private void Next()
    {
        if (!waiting.TryDequeue(out (string Title, string Body, Choice[] Choices) dialog))
        {
            return;
        }

        open = true;
        simulation.Hold();
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer center = new();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(540, 0) };
        center.AddChild(panel);
        VBoxContainer column = panel.Column(12);
        column.Heading(dialog.Title).HorizontalAlignment = HorizontalAlignment.Center;
        column.Text(dialog.Body);
        VBoxContainer buttons = column.Column(6);
        foreach (Choice choice in dialog.Choices)
        {
            Choice chosen = choice;
            buttons.Action(chosen.Text, () =>
            {
                shade.QueueFree();
                open = false;
                simulation.Release();
                chosen.Chosen();
                if (!open)
                {
                    Next();
                }
            }, chosen.Refusal);
        }
    }
}
