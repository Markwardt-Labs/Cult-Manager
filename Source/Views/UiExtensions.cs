namespace Markwardt.CultManager;

/// <summary>
/// Builds the small pieces the interface is made of.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class UiExtensions
{
    // Words that wrap are given a width before they are shown, or they are first laid out a word to a line.
    private static readonly float wrapping = 280;

    extension(Node parent)
    {
        /// <summary>
        /// Adds a line of text that wraps.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <param name="variation">The theme variation.</param>
        /// <returns>The label.</returns>
        public Label Text(string text, string variation = "")
        {
            Label label = new() { Text = text, Size = new Vector2(wrapping, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ThemeTypeVariation = variation };
            parent.AddChild(label);
            return label;
        }

        /// <summary>
        /// Adds a short label that does not wrap.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <param name="variation">The theme variation.</param>
        /// <returns>The label.</returns>
        public Label Tag(string text, string variation = "")
        {
            Label label = new() { Text = text, ThemeTypeVariation = variation, VerticalAlignment = VerticalAlignment.Center };
            parent.AddChild(label);
            return label;
        }

        /// <summary>
        /// Adds a heading.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <returns>The label.</returns>
        public Label Heading(string text)
            => parent.Text(text, "Heading");

        /// <summary>
        /// Adds a button.
        /// </summary>
        /// <param name="text">Its words.</param>
        /// <param name="pressed">What it does.</param>
        /// <param name="refusal">Why it cannot be pressed, shown as its tooltip; null leaves it enabled.</param>
        /// <param name="tooltip">What it is for.</param>
        /// <returns>The button.</returns>
        public Button Action(string text, Action pressed, string? refusal = null, string tooltip = "")
        {
            Button button = new() { Text = text, Disabled = refusal is not null, TooltipText = refusal ?? tooltip, FocusMode = Control.FocusModeEnum.None };
            button.Pressed += pressed;
            parent.AddChild(button);
            return button;
        }

        /// <summary>
        /// Adds a line of news that is clicked to look at what it speaks of.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <param name="color">Their color.</param>
        /// <param name="pressed">What a click does.</param>
        /// <returns>The line.</returns>
        public Button News(string text, Color color, Action pressed)
        {
            Button button = new() { Text = $"{text}  \u00bb", Size = new Vector2(wrapping, 0), ThemeTypeVariation = "News", AutowrapMode = TextServer.AutowrapMode.WordSmart, TooltipText = "Click to look.", FocusMode = Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            button.AddThemeColorOverride("font_color", color);
            button.AddThemeColorOverride("font_hover_color", Colors.White);
            button.AddThemeColorOverride("font_pressed_color", Colors.White);
            button.Pressed += pressed;
            parent.AddChild(button);
            return button;
        }

        /// <summary>
        /// Adds a horizontal row.
        /// </summary>
        /// <param name="gap">The space between its parts.</param>
        /// <returns>The row.</returns>
        public HBoxContainer Row(int gap = 6)
        {
            HBoxContainer row = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            row.AddThemeConstantOverride("separation", gap);
            parent.AddChild(row);
            return row;
        }

        /// <summary>
        /// Adds a vertical stack.
        /// </summary>
        /// <param name="gap">The space between its parts.</param>
        /// <returns>The stack.</returns>
        public VBoxContainer Column(int gap = 4)
        {
            VBoxContainer column = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            column.AddThemeConstantOverride("separation", gap);
            parent.AddChild(column);
            return column;
        }

        /// <summary>
        /// Adds a card and returns the stack inside it.
        /// </summary>
        /// <returns>The stack.</returns>
        public VBoxContainer Card()
        {
            PanelContainer card = new() { ThemeTypeVariation = "Card", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            parent.AddChild(card);
            return card.Column(3);
        }

        /// <summary>
        /// Removes every child.
        /// </summary>
        public void Clear()
        {
            foreach (Node child in parent.GetChildren())
            {
                parent.RemoveChild(child);
                child.QueueFree();
            }
        }
    }

    extension(IShelf shelf)
    {
        /// <summary>
        /// Gets one icon of the icon sheet.
        /// </summary>
        /// <param name="icon">Which.</param>
        /// <returns>The picture.</returns>
        public AtlasTexture Icon(Icon icon)
            => new() { Atlas = shelf.Get<Texture2D>(TextureKeys.Icons), Region = new Rect2((int)icon * 32, 0, 32, 32) };

        /// <summary>
        /// Gets the icon of a spell.
        /// </summary>
        /// <param name="spell">The spell.</param>
        /// <returns>The picture.</returns>
        public AtlasTexture Icon(SpellKind spell)
            => shelf.Icon(spell switch
            {
                SpellKind.Whisper => CultManager.Icon.Whisper,
                SpellKind.Veil => CultManager.Icon.Veil,
                SpellKind.Hex => CultManager.Icon.Hex,
                SpellKind.Mend => CultManager.Icon.Mend,
                SpellKind.Dread => CultManager.Icon.Dread,
                _ => CultManager.Icon.Shade,
            });

    }

    extension(ILivery livery)
    {
        /// <summary>
        /// Gets a person's likeness.
        /// </summary>
        /// <param name="look">Their appearance.</param>
        /// <returns>The picture.</returns>
        public AtlasTexture Likeness(int look)
            => new() { Atlas = livery.People, Region = new Rect2(0, ((look * 4) + (int)Facing.SouthEast) * 20, 12, 20) };
    }

    /// <summary>
    /// Makes a picture control of a fixed size.
    /// </summary>
    /// <param name="texture">The picture.</param>
    /// <param name="size">The size.</param>
    /// <param name="tooltip">What it is.</param>
    /// <returns>The control.</returns>
    public static TextureRect Picture(Texture2D texture, Vector2 size, string tooltip = "")
        => new()
        {
            Texture = texture,
            CustomMinimumSize = size,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            TooltipText = tooltip,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
}
