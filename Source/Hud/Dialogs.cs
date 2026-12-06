namespace Markwardt.CultManager;

/// <summary>
/// Modal dialogs, one at a time, holding time still while any is open. Answering one brings time back to normal speed.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Dialogs(ISimulation simulation, IGameClock clock) : Control
{
    private readonly Queue<(string Title, string Body, Choice[] Choices)> waiting = new();
    private bool open;
    private Action? escape;
    private Action? only;
    private readonly List<Action?> numbered = [];
    private readonly int longWords = 700;
    private readonly ulong settling = 500;
    private ulong raised;

    /// <summary>Gets whether a dialog is showing.</summary>
    public bool Open => open;

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <inheritdoc />
    public override void _Input(InputEvent @event)
    {
        // The second press of a double click on what stood here before must not answer what has only just appeared.
        if (open && @event is InputEventMouseButton { Pressed: true, DoubleClick: true } && Time.GetTicksMsec() - raised < settling)
        {
            GetViewport().SetInputAsHandled();
        }
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (!open || @event is not InputEventKey { Pressed: true, Echo: false } key)
        {
            return;
        }

        if (key.PhysicalKeycode == Key.Escape)
        {
            // Taken here even when nothing answers to it, so that nothing underneath acts on it.
            GetViewport().SetInputAsHandled();
            escape?.Invoke();
        }
        else if (key.PhysicalKeycode is >= Key.Key1 and <= Key.Key9 && key.PhysicalKeycode - Key.Key1 < numbered.Count && numbered[(int)(key.PhysicalKeycode - Key.Key1)] is Action answer)
        {
            GetViewport().SetInputAsHandled();
            answer();
        }
        else if (key.PhysicalKeycode is Key.Enter or Key.KpEnter && only is not null)
        {
            // Only where there is nothing to choose, so that no answer is ever given by accident.
            GetViewport().SetInputAsHandled();
            only();
        }
    }

    /// <summary>
    /// Shows a dialog now, or after those already waiting.
    /// </summary>
    /// <param name="title">Its heading.</param>
    /// <param name="body">Its words.</param>
    /// <param name="choices">Its buttons; with none it has one to continue.</param>
    public void Ask(string title, string body, params Choice[] choices)
    {
        waiting.Enqueue((title, body, choices.Length > 0 ? choices : [new Choice("Continue", () => { }, Escape: true)]));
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
        raised = Time.GetTicksMsec();
        simulation.Hold();
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.62f), MouseFilter = MouseFilterEnum.Stop };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer center = new();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(dialog.Body.Length > longWords ? 760 : 540, 0) };
        center.Enshrine(panel, true);
        VBoxContainer column = panel.Column(10);
        column.Heading(dialog.Title).HorizontalAlignment = HorizontalAlignment.Center;
        column.Rule();
        // Words too many for the window scroll, so that the buttons under them are never pushed off it.
        ScrollContainer reading = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        column.AddChild(reading);
        Label body = reading.Text(dialog.Body);
        float room = Math.Max(120, Size.Y - 230 - (dialog.Choices.Length * 42));
        body.MinimumSizeChanged += () => reading.CustomMinimumSize = new Vector2(0, Math.Min(body.GetCombinedMinimumSize().Y, room));
        VBoxContainer buttons = column.Column(6);
        escape = null;
        only = null;
        numbered.Clear();
        bool keyed = dialog.Choices.Length is > 1 and <= 9;
        foreach (Choice choice in dialog.Choices)
        {
            Choice chosen = choice;
            void Choose()
            {
                shade.QueueFree();
                open = false;
                escape = null;
                only = null;
                numbered.Clear();
                simulation.Release();
                // Never faster than normal after a popup, though whoever stopped time themselves finds it still stopped.
                clock.Speed = Math.Min(clock.Speed, 1);
                chosen.Chosen();
                if (!open)
                {
                    Next();
                }
            }

            buttons.Action(chosen.Text, Choose, chosen.Refusal, keyed ? $"Press {numbered.Count + 1}." : string.Empty).ThemeTypeVariation = "Rite";
            numbered.Add(keyed && chosen.Refusal is null ? Choose : null);
            if (chosen.Escape)
            {
                escape = Choose;
                only = dialog.Choices.Length == 1 ? Choose : null;
            }
        }
    }
}
