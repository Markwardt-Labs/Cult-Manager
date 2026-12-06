namespace Markwardt.CultManager;

/// <summary>
/// The screen where the cult is named and the prophet is given a face. It covers whatever is behind it,
/// shows each choice at once on the banner and the prophet, and puts the old looks back if it is left without
/// confirming.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class IdentityPanel : Control
{
    private readonly List<Action> refreshes = [];
    private readonly ILivery livery;
    private readonly IThemeBuilder themes;
    private readonly IIdentityCatalog identities;
    private readonly IReadOnlyList<ProphetOutfit> outfits;
    private readonly CultIdentity before;
    private readonly Action<CultIdentity> confirmed;
    private readonly Action closed;
    private readonly string title;
    private readonly string confirmation;
    private CultIdentity draft;
    private LineEdit cultName = null!;
    private LineEdit prophetName = null!;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentityPanel"/> class.
    /// </summary>
    /// <param name="livery">The pictures in the cult's colours.</param>
    /// <param name="themes">The theme.</param>
    /// <param name="identities">The choices.</param>
    /// <param name="outfits">The outfits earned so far, the only ones shown.</param>
    /// <param name="initial">What is chosen to begin with.</param>
    /// <param name="title">The heading.</param>
    /// <param name="confirm">The words of the confirming button.</param>
    /// <param name="confirmed">What takes the choice.</param>
    /// <param name="closed">What happens once the screen has gone, confirmed or not.</param>
    public IdentityPanel(ILivery livery, IThemeBuilder themes, IIdentityCatalog identities, IReadOnlyList<ProphetOutfit> outfits, CultIdentity initial, string title, string confirm, Action<CultIdentity> confirmed, Action closed)
    {
        this.livery = livery;
        this.themes = themes;
        this.identities = identities;
        this.outfits = outfits;
        this.confirmed = confirmed;
        this.closed = closed;
        before = livery.Identity;
        draft = initial with { Outfit = initial.Outfit ?? outfits[^1] };
        this.title = title;
        confirmation = confirm;
        Name = nameof(IdentityPanel);
    }

    /// <summary>
    /// Gets how wary the town is to be, offered only where this is set, as when a cult is founded.
    /// </summary>
    public Wariness? Wariness { get; set; }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        TextureFilter = TextureFilterEnum.Linear;
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.8f), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer middle = new() { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(middle);
        middle.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new() { ThemeTypeVariation = "Grimoire" };
        middle.AddChild(panel);
        VBoxContainer all = panel.Column(8);
        all.Heading(title).HorizontalAlignment = HorizontalAlignment.Center;
        all.Rule();
        HBoxContainer columns = all.Row(10);
        BuildCult(Part(columns, "The cult"));
        BuildProphet(Part(columns, "The prophet"));

        HBoxContainer buttons = all.Row(10);
        buttons.Action("Back", Leave);
        buttons.Action("Surprise me", Invent, tooltip: "Makes everything up");
        if (Wariness is not null)
        {
            BuildWariness(buttons);
        }

        buttons.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        Button settled = buttons.Action(confirmation, Confirm);
        settled.ThemeTypeVariation = "Rite";
        settled.CustomMinimumSize = new Vector2(160, 36);
        Change(draft);
    }

    /// <inheritdoc />
    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.Escape })
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    private void BuildWariness(HBoxContainer into)
    {
        into.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        into.Tag("The town is", "Faint");
        foreach (Wariness wariness in Enum.GetValues<Wariness>())
        {
            Wariness choice = wariness;
            Button button = into.Action(choice.ToString(), () =>
            {
                Wariness = choice;
                Change(draft);
            }, tooltip: choice.Meaning);
            refreshes.Add(() => button.ThemeTypeVariation = Wariness == choice ? "Chosen" : string.Empty);
        }
    }

    private VBoxContainer Part(HBoxContainer columns, string title)
    {
        PanelContainer card = new() { ThemeTypeVariation = "Card", CustomMinimumSize = new Vector2(340, 0) };
        columns.AddChild(card);
        VBoxContainer column = card.Column(8);
        column.Heading(title).HorizontalAlignment = HorizontalAlignment.Center;
        return column;
    }

    private void BuildCult(VBoxContainer into)
    {
        CultSymbol[] symbols = Enum.GetValues<CultSymbol>();
        TextureRect banner = Showcase(into, "Symbol", livery.Banner(), new Vector2(84, 128), step => draft with { Symbol = Beside(symbols, draft.Symbol, step) });
        refreshes.Add(() => banner.TooltipText = draft.Symbol.ToString());

        GridContainer rows = Rows(into);
        cultName = Field(Line(rows, "Name"), draft.Name, new CultIdentity().Name, text => draft = draft with { Name = text });
        Swatches(Line(rows, "Cloth", "Banners and sashes"), Enum.GetValues<ClothColor>(), identities.Of, () => draft.Cloth, cloth => draft with { Cloth = cloth });
        Swatches(Line(rows, "Trim"), Enum.GetValues<TrimColor>(), identities.Of, () => draft.Trim, trim => draft with { Trim = trim });
        Swatches(Line(rows, "Robes"), Enum.GetValues<RobeColor>(), identities.Of, () => draft.Robe, robe => draft with { Robe = robe });
    }

    private void BuildProphet(VBoxContainer into)
    {
        // Only what has been earned is gone through.
        ProphetOutfit[] earned = [.. outfits];
        AtlasTexture likeness = livery.Likeness(draft.Look(draft.Outfit!.Value));
        TextureRect prophet = Showcase(into, "Outfit", likeness, new Vector2(72, 120), step => draft with { Outfit = Beside(earned, draft.Outfit!.Value, step) }, earned.Length > 1 ? null : "No other outfit has been earned yet.");
        refreshes.Add(() =>
        {
            likeness.Region = livery.Frame(draft.Look(draft.Outfit!.Value), Facing.SouthEast);
            prophet.TooltipText = draft.Outfit.Value.ToString();
        });

        GridContainer rows = Rows(into);
        prophetName = Field(Line(rows, "Name"), draft.Prophet, new CultIdentity().Prophet, text => draft = draft with { Prophet = text });
        HBoxContainer bodies = Line(rows, "Body").Row(3);
        foreach (ProphetBody body in Enum.GetValues<ProphetBody>())
        {
            ProphetBody choice = body;
            Choice(bodies, choice.ToString(), () => draft with { Body = choice }, () => draft.Body == choice);
        }

        HBoxContainer styles = Line(rows, "Style").Row(3);
        for (int i = 0; i < 4; i++)
        {
            int style = i;
            Button button = Choice(styles, string.Empty, () => draft with { Style = style }, () => draft.Style == style);
            refreshes.Add(() => button.Text = identities.Styles(draft.Body)[style]);
        }

        Swatches(Line(rows, "Hair"), Enum.GetValues<HairColor>(), identities.Of, () => draft.Hair, hair => draft with { Hair = hair });
        Swatches(Line(rows, "Skin"), Enum.GetValues<SkinTone>(), identities.Of, () => draft.Skin, skin => draft with { Skin = skin });
    }

    // A picture of what is being chosen, with an arrow to either side to go through the choices.
    private TextureRect Showcase(VBoxContainer into, string name, Texture2D picture, Vector2 size, Func<int, CultIdentity> turned, string? refusal = null)
    {
        HBoxContainer row = into.Row(16);
        row.Alignment = BoxContainer.AlignmentMode.Center;
        Arrow(row, $"{name}Previous", "\u2039", () => turned(-1), refusal, $"Previous {name.ToLowerInvariant()}");
        CenterContainer stage = new() { CustomMinimumSize = new Vector2(100, 128) };
        row.AddChild(stage);
        TextureRect shown = UiExtensions.Picture(picture, size);
        stage.AddChild(shown);
        Arrow(row, $"{name}Next", "\u203a", () => turned(1), refusal, $"Next {name.ToLowerInvariant()}");
        return shown;
    }

    private void Arrow(HBoxContainer into, string name, string glyph, Func<CultIdentity> chosen, string? refusal, string tooltip)
    {
        Button button = into.Action(glyph, () => Change(chosen()), refusal, tooltip);
        button.Name = name;
        button.CustomMinimumSize = new Vector2(32, 56);
        button.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        button.AddThemeFontSizeOverride("font_size", 28);
    }

    // Round and round, so that either arrow reaches everything.
    private T Beside<T>(T[] choices, T current, int step)
        => choices[(Array.IndexOf(choices, current) + step + choices.Length) % choices.Length];

    private GridContainer Rows(VBoxContainer into)
    {
        GridContainer rows = new() { Columns = 2 };
        rows.AddThemeConstantOverride("h_separation", 8);
        rows.AddThemeConstantOverride("v_separation", 6);
        into.AddChild(rows);
        return rows;
    }

    // The words that say what a line chooses, and the room beside them.
    private HBoxContainer Line(GridContainer rows, string words, string tooltip = "")
    {
        Label label = rows.Tag(words, "Faint");
        if (tooltip.Length > 0)
        {
            label.Explain(tooltip);
        }

        return rows.Row(0);
    }

    private LineEdit Field(Container into, string text, string placeholder, Action<string> changed)
    {
        LineEdit field = new() { Text = text, PlaceholderText = placeholder, MaxLength = identities.NameLength, SelectAllOnFocus = true, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        field.TextChanged += value =>
        {
            // Braces would be read as places for names in the stories, so they are never kept.
            if (value.Contains('{') || value.Contains('}'))
            {
                int caret = field.CaretColumn;
                field.Text = value.Replace("{", string.Empty).Replace("}", string.Empty);
                field.CaretColumn = Math.Min(caret, field.Text.Length);
                value = field.Text;
            }

            changed(value);
        };
        field.TextSubmitted += _ => field.ReleaseFocus();
        into.AddChild(field);
        return field;
    }

    private Button Choice(Container into, string text, Func<CultIdentity> chosen, Func<bool> isChosen)
    {
        Button button = into.Action(text, () => Change(chosen()));
        button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        refreshes.Add(() => button.ThemeTypeVariation = isChosen() ? "Chosen" : string.Empty);
        return button;
    }

    private void Swatches<T>(Container into, T[] choices, Func<T, Color> colour, Func<T> current, Func<T, CultIdentity> chosen)
        where T : struct, Enum
    {
        HBoxContainer row = into.Row(3);
        foreach (T choice in choices)
        {
            T value = choice;
            Button button = new() { CustomMinimumSize = new Vector2(29, 24), FocusMode = FocusModeEnum.None, TooltipText = value.ToString(), Name = $"{typeof(T).Name}{value}" };
            button.Pressed += () => Change(chosen(value));
            row.AddChild(button);
            refreshes.Add(() =>
            {
                bool picked = EqualityComparer<T>.Default.Equals(current(), value);
                StyleBoxFlat box = new() { BgColor = colour(value), BorderColor = picked ? Colors.White : new Color(0, 0, 0, 0.6f) };
                box.SetBorderWidthAll(picked ? 3 : 1);
                box.CornerDetail = 1;
                box.SetCornerRadiusAll(5);
                foreach (string state in new[] { "normal", "hover", "pressed" })
                {
                    button.AddThemeStyleboxOverride(state, box);
                }
            });
        }
    }

    private void Change(CultIdentity next)
    {
        draft = next;
        livery.Dress(draft);
        themes.Tint(draft);
        foreach (Action refresh in refreshes)
        {
            refresh();
        }
    }

    private void Invent()
    {
        CultIdentity invented = identities.Invent() with { Outfit = draft.Outfit };
        cultName.Text = invented.Name;
        prophetName.Text = invented.Prophet;
        Change(invented);
    }

    private void Confirm()
    {
        CultIdentity settled = identities.Settle(draft);
        livery.Dress(settled);
        themes.Tint(settled);
        Dismiss();
        confirmed(settled);
        closed();
    }

    private void Leave()
    {
        livery.Dress(before);
        themes.Tint(before);
        Dismiss();
        closed();
    }

    private void Dismiss()
    {
        GetParent().RemoveChild(this);
        QueueFree();
    }
}
