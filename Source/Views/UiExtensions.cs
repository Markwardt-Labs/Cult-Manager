namespace Markwardt.CultManager;

/// <summary>
/// Builds the small pieces the interface is made of.
/// </summary>
[ExcludeFromCodeCoverage]
internal static class UiExtensions
{
    // Words that wrap are given a width before they are shown, or they are first laid out a word to a line.
    private static readonly float wrapping = 280;
    private static readonly int tipped = 56;
    private static readonly string readingKey = "figures";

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
        /// Adds a title within a page, over the things it names.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <returns>The label.</returns>
        public Label Section(string text)
            => parent.Text(text, "Section");

        /// <summary>
        /// Adds a flourish that sets what is above it apart.
        /// </summary>
        public void Rule()
            => parent.AddChild(new Flourish());

        /// <summary>
        /// Stands a screen's panel on the altar: the cult's symbol over it and, if asked, candles beside it.
        /// </summary>
        /// <param name="panel">The panel, still empty.</param>
        /// <param name="lit">Whether candles burn beside it.</param>
        public void Enshrine(PanelContainer panel, bool lit)
        {
            panel.ThemeTypeVariation = "Grimoire";
            panel.AddChild(new Crest());
            if (!lit)
            {
                parent.AddChild(panel);
                return;
            }

            HBoxContainer altar = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
            altar.AddThemeConstantOverride("separation", 4);
            parent.AddChild(altar);
            altar.AddChild(new Candle(0));
            altar.AddChild(new Candle(2));
            altar.AddChild(panel);
            altar.AddChild(new Candle(1));
            altar.AddChild(new Candle(3));
        }

        /// <summary>
        /// Adds a faint line of text that wraps, in a color if it calls for one.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <param name="color">Their color, or null to stay faint.</param>
        /// <returns>The label.</returns>
        public Label Note(string text, Color? color = null)
        {
            Label label = parent.Text(text, "Faint");
            if (color is Color tint)
            {
                label.AddThemeColorOverride("font_color", tint);
            }

            return label;
        }

        /// <summary>
        /// Adds a line that takes the room left in its row and is cut short rather than wrapped.
        /// </summary>
        /// <param name="text">The words.</param>
        /// <param name="variation">The theme variation.</param>
        /// <returns>The label.</returns>
        public Label Line(string text, string variation = "")
        {
            Label label = new() { Text = text, ThemeTypeVariation = variation, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            parent.AddChild(label);
            return label;
        }

        /// <summary>
        /// Adds a compact button.
        /// </summary>
        /// <param name="text">Its words.</param>
        /// <param name="pressed">What it does.</param>
        /// <param name="refusal">Why it cannot be pressed, shown as its tooltip; null leaves it enabled.</param>
        /// <param name="tooltip">What it is for.</param>
        /// <returns>The button.</returns>
        public Button Small(string text, Action pressed, string? refusal = null, string tooltip = "")
        {
            Button button = parent.Action(text, pressed, refusal, tooltip);
            button.ThemeTypeVariation = "Small";
            // Kept to its own height beside words that run to more lines.
            button.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            return button;
        }

        /// <summary>
        /// Adds a compact button that asks to be pressed a second time, for what cannot be taken back. Moving the pointer
        /// off it drops the question.
        /// </summary>
        /// <param name="text">Its words.</param>
        /// <param name="pressed">What the second press does.</param>
        /// <param name="refusal">Why it cannot be pressed, shown as its tooltip; null leaves it enabled.</param>
        /// <param name="tooltip">What it is for.</param>
        /// <returns>The button.</returns>
        public Button Twice(string text, Action pressed, string? refusal = null, string tooltip = "")
        {
            // The second press of a double click is not a second thought.
            ulong settling = 400;
            ulong? asked = null;
            Button button = null!;
            button = parent.Small(text, () =>
            {
                if (asked is not ulong first)
                {
                    asked = Time.GetTicksMsec();
                    // No narrower, or it could shrink out from under the pointer.
                    button.CustomMinimumSize = new Vector2(button.Size.X, button.CustomMinimumSize.Y);
                    button.Text = "Sure?";
                }
                else if (Time.GetTicksMsec() - first >= settling)
                {
                    pressed();
                }
            }, refusal, tooltip);
            button.MouseExited += () =>
            {
                asked = null;
                button.Text = text;
            };
            return button;
        }

        /// <summary>
        /// Adds a name that is clicked, taking the room left in its row.
        /// </summary>
        /// <param name="text">Its words.</param>
        /// <param name="pressed">What it does.</param>
        /// <param name="tooltip">What it is for.</param>
        /// <returns>The button.</returns>
        public Button Link(string text, Action pressed, string tooltip = "")
        {
            Button button = parent.Action(text, pressed, null, tooltip);
            button.ThemeTypeVariation = "Link";
            button.Alignment = HorizontalAlignment.Left;
            button.ClipText = true;
            button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            return button;
        }

        /// <summary>
        /// Adds a mark that explains something when pointed at or clicked.
        /// </summary>
        /// <param name="words">The explanation.</param>
        /// <returns>The mark.</returns>
        public Button Help(string words)
        {
            Button mark = new() { Text = "?", ThemeTypeVariation = "Small", FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(22, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            mark.Explain(words);
            // A click does away with the tooltip that was about to show, so what it says is put up at once.
            mark.Pressed += () =>
            {
                // Last in the whole interface, so that it lies over all of it.
                Control top = mark;
                while (top.GetParent() is Control above)
                {
                    top = above;
                }

                top.AddChild(new Popover(mark, mark.TooltipText));
            };
            parent.AddChild(mark);
            return mark;
        }

        /// <summary>
        /// Adds a bar with what it measures written on it.
        /// </summary>
        /// <param name="value">How full, out of 100.</param>
        /// <param name="text">The words.</param>
        /// <returns>The bar and its words, to be brought up to date together.</returns>
        public (ProgressBar Bar, Label Words) Meter(double value, string text)
        {
            ProgressBar bar = new() { Value = value, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 16), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            parent.AddChild(bar);
            Label words = new() { Text = text, ThemeTypeVariation = "Meter", ClipText = true, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            bar.AddChild(words);
            words.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return (bar, words);
        }

        /// <summary>
        /// Adds a grid of equal columns.
        /// </summary>
        /// <param name="columns">How many.</param>
        /// <returns>The grid.</returns>
        public GridContainer Grid(int columns)
        {
            GridContainer grid = new() { Columns = columns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 4);
            grid.AddThemeConstantOverride("v_separation", 3);
            parent.AddChild(grid);
            return grid;
        }

        /// <summary>
        /// Adds a row that breaks onto more lines when its parts do not fit on one.
        /// </summary>
        /// <returns>The row.</returns>
        public HFlowContainer Flow()
        {
            HFlowContainer flow = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            flow.AddThemeConstantOverride("h_separation", 4);
            flow.AddThemeConstantOverride("v_separation", 3);
            parent.AddChild(flow);
            return flow;
        }

        /// <summary>
        /// Fills it with figures, each a small plate of a number and its icon, leaving it be while they read the same.
        /// </summary>
        /// <param name="figures">The figures.</param>
        /// <param name="tooltip">What each is, shown when it is pointed at.</param>
        /// <param name="otherwise">The words where there are no figures.</param>
        /// <param name="explanation">The tooltip of those words.</param>
        public void Rates(IReadOnlyList<RateFigure> figures, Func<RateFigure, string> tooltip, string otherwise = "", string explanation = "")
        {
            string reading = string.Join('|', figures.Select(figure => $"{figure.Text}{tooltip(figure)}").Append(otherwise));
            if (parent.HasMeta(readingKey) && parent.GetMeta(readingKey).AsString() == reading)
            {
                return;
            }

            parent.SetMeta(readingKey, reading);
            parent.Clear();
            foreach (RateFigure figure in figures)
            {
                string variation = figure.Tone switch
                {
                    Tone.Good => "Gain",
                    Tone.Bad => "Cost",
                    _ => "Found",
                };
                parent.Tag(figure.Text, variation).Explain(tooltip(figure));
            }

            if (figures.Count == 0 && otherwise.Length > 0)
            {
                parent.Tag(otherwise, "Faint").Explain(explanation);
            }
        }

        /// <summary>
        /// Adds room that pushes what follows to the far end of a row.
        /// </summary>
        public void Spring()
            => parent.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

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
            Button button = new() { Text = text, Disabled = refusal is not null, TooltipText = (refusal ?? tooltip).Wrapped, FocusMode = Control.FocusModeEnum.None };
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
        public HBoxContainer Row(int gap = 4)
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
        public VBoxContainer Column(int gap = 3)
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
            return card.Column(2);
        }

        /// <summary>
        /// Makes the card this stack was added to act when pressed anywhere but on a button of its own.
        /// </summary>
        /// <param name="find">What it does.</param>
        public void ClickToFind(Action find)
        {
            Control card = (Control)parent.GetParent();
            card.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
            card.TooltipText = "Find them.";
            card.GuiInput += input =>
            {
                if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
                {
                    card.AcceptEvent();
                    find();
                }
            };
            Passing(card);

            static void Passing(Node node)
            {
                foreach (Control child in node.GetChildren().OfType<Control>().Where(child => child is not BaseButton))
                {
                    child.MouseFilter = child.MouseFilter == Control.MouseFilterEnum.Ignore ? child.MouseFilter : Control.MouseFilterEnum.Pass;
                    child.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
                    Passing(child);
                }
            }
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

    extension(Control control)
    {
        /// <summary>
        /// Gives it an explanation that shows when it is pointed at.
        /// </summary>
        /// <param name="words">The explanation.</param>
        public void Explain(string words)
        {
            // Set only when it changes, as some are refreshed while being read.
            if (control.TooltipText != words.Wrapped)
            {
                control.TooltipText = words.Wrapped;
            }

            // Labels let the pointer by unless asked not to.
            control.MouseFilter = Control.MouseFilterEnum.Pass;
        }
    }

    extension(string words)
    {
        /// <summary>Gets the words broken into lines short enough for a tooltip, which does not wrap by itself.</summary>
        public string Wrapped
        {
            get
            {
                StringBuilder broken = new();
                int length = 0;
                foreach (string word in words.Split(' '))
                {
                    if (length > 0 && length + word.Length >= tipped)
                    {
                        broken.Append('\n');
                        length = 0;
                    }
                    else if (length > 0)
                    {
                        broken.Append(' ');
                        length++;
                    }

                    broken.Append(word);
                    length = word.Contains('\n') ? word.Length - word.LastIndexOf('\n') - 1 : length + word.Length;
                }

                return broken.ToString();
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
                SpellKind.Kindle => CultManager.Icon.Kindle,
                SpellKind.Bounty => CultManager.Icon.Bounty,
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
            => new() { Atlas = livery.People, Region = livery.Frame(look, Facing.SouthEast) };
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
