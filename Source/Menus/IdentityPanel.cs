namespace Markwardt.CultManager;

/// <summary>
/// The screen where the cult is named and the prophet is given a face. It covers whatever is behind it,
/// shows each choice at once, and puts the old looks back if it is left without confirming.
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
        PanelContainer panel = new();
        middle.AddChild(panel);
        VBoxContainer all = panel.Column(8);
        all.Heading(title).HorizontalAlignment = HorizontalAlignment.Center;
        HBoxContainer columns = all.Row(12);
        BuildCult(Part(columns, "The cult", 300));
        BuildProphet(Part(columns, "The prophet", 330));
        BuildPreview(Part(columns, "How you will be seen", 300));

        HBoxContainer buttons = all.Row(10);
        buttons.Action("Back", Leave);
        buttons.Action("Surprise me", Invent, tooltip: "Makes everything up");
        if (Wariness is not null)
        {
            BuildWariness(buttons);
        }

        buttons.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        buttons.Action(confirmation, Confirm).CustomMinimumSize = new Vector2(160, 36);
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

    private VBoxContainer Part(HBoxContainer columns, string title, int width)
    {
        PanelContainer card = new() { ThemeTypeVariation = "Card", CustomMinimumSize = new Vector2(width, 0) };
        columns.AddChild(card);
        VBoxContainer column = card.Column(5);
        column.Heading(title);
        return column;
    }

    private void BuildCult(VBoxContainer into)
    {
        into.Text("Name", "Faint");
        cultName = Field(into, draft.Name, text => draft = draft with { Name = text });
        into.Text("Symbol", "Faint");
        GridContainer symbols = new() { Columns = 4 };
        into.AddChild(symbols);
        foreach (CultSymbol symbol in Enum.GetValues<CultSymbol>())
        {
            CultSymbol choice = symbol;
            Button button = Choice(symbols, string.Empty, () => draft with { Symbol = choice }, () => draft.Symbol == choice);
            button.Icon = livery.Symbol(choice);
            button.ExpandIcon = true;
            button.TextureFilter = TextureFilterEnum.Nearest;
            button.IconAlignment = HorizontalAlignment.Center;
            button.CustomMinimumSize = new Vector2(66, 46);
            button.TooltipText = choice.ToString();
            button.Name = $"Symbol{choice}";
        }

        into.Text("Banners and sashes", "Faint");
        Swatches(into, Enum.GetValues<ClothColor>(), identities.Of, () => draft.Cloth, cloth => draft with { Cloth = cloth });
        into.Text("Trim", "Faint");
        Swatches(into, Enum.GetValues<TrimColor>(), identities.Of, () => draft.Trim, trim => draft with { Trim = trim });
        into.Text("Robes", "Faint");
        Swatches(into, Enum.GetValues<RobeColor>(), identities.Of, () => draft.Robe, robe => draft with { Robe = robe });
    }

    private void BuildProphet(VBoxContainer into)
    {
        into.Text("Name", "Faint");
        prophetName = Field(into, draft.Prophet, text => draft = draft with { Prophet = text });
        into.Text("Outfit", "Faint");
        Wardrobe(into);
        into.Text("Body", "Faint");
        HBoxContainer bodies = into.Row();
        foreach (ProphetBody body in Enum.GetValues<ProphetBody>())
        {
            ProphetBody choice = body;
            Choice(bodies, choice.ToString(), () => draft with { Body = choice }, () => draft.Body == choice).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }

        into.Text("Hair style", "Faint");
        GridContainer styles = new() { Columns = 2, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        into.AddChild(styles);
        for (int i = 0; i < 4; i++)
        {
            int style = i;
            Button button = Choice(styles, string.Empty, () => draft with { Style = style }, () => draft.Style == style);
            button.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            refreshes.Add(() => button.Text = identities.Styles(draft.Body)[style]);
        }

        into.Text("Hair color", "Faint");
        Swatches(into, Enum.GetValues<HairColor>(), identities.Of, () => draft.Hair, hair => draft with { Hair = hair });
        into.Text("Skin", "Faint");
        Swatches(into, Enum.GetValues<SkinTone>(), identities.Of, () => draft.Skin, skin => draft with { Skin = skin });
    }

    private void BuildPreview(VBoxContainer into)
    {
        AtlasTexture likeness = livery.Likeness(draft.Look(draft.Outfit!.Value));
        into.AddChild(UiExtensions.Picture(likeness, new Vector2(72, 120)));
        refreshes.Add(() => likeness.Region = livery.Frame(draft.Look(draft.Outfit!.Value), Facing.SouthEast));
        into.AddChild(UiExtensions.Picture(livery.Banner(), new Vector2(105, 160)));
        // The lot is wide and mostly ground, so the house in the middle of it is shown closer.
        AtlasTexture home = new() { Atlas = livery.Sanctum(5), Region = new Rect2(64, 30, 320, 200) };
        into.AddChild(UiExtensions.Picture(home, new Vector2(280, 130), "The compound you may one day raise"));
    }

    // Only what has been earned is shown, each as it would look on them.
    private void Wardrobe(VBoxContainer into)
    {
        HBoxContainer row = into.Row(3);
        foreach (ProphetOutfit outfit in outfits)
        {
            ProphetOutfit choice = outfit;
            AtlasTexture likeness = livery.Likeness(draft.Look(choice));
            Button button = Choice(row, string.Empty, () => draft with { Outfit = choice }, () => draft.Outfit == choice);
            button.Icon = likeness;
            button.ExpandIcon = true;
            button.IconAlignment = HorizontalAlignment.Center;
            button.TextureFilter = TextureFilterEnum.Nearest;
            button.CustomMinimumSize = new Vector2(46, 56);
            button.TooltipText = choice.ToString();
            button.Name = $"Outfit{choice}";
            refreshes.Add(() => likeness.Region = livery.Frame(draft.Look(choice), Facing.SouthEast));
        }
    }

    private LineEdit Field(VBoxContainer into, string text, Action<string> changed)
    {
        LineEdit field = new() { Text = text, MaxLength = identities.NameLength, SelectAllOnFocus = true };
        field.TextChanged += value => changed(value);
        field.TextSubmitted += _ => field.ReleaseFocus();
        into.AddChild(field);
        return field;
    }

    private Button Choice(Container into, string text, Func<CultIdentity> chosen, Func<bool> isChosen)
    {
        Button button = into.Action(text, () => Change(chosen()));
        refreshes.Add(() => button.ThemeTypeVariation = isChosen() ? "Chosen" : string.Empty);
        return button;
    }

    private void Swatches<T>(VBoxContainer into, T[] choices, Func<T, Color> colour, Func<T> current, Func<T, CultIdentity> chosen)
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
                box.SetCornerRadiusAll(3);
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
