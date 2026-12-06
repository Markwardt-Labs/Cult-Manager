namespace Markwardt.CultManager;

/// <summary>
/// Builds the one theme of the interface: a grimoire of velvet and gilt, stoned and buttoned in the cult's colours.
/// </summary>
internal interface IThemeBuilder
{
    /// <summary>
    /// Gets the theme, building it on first use. The shelf must be loaded.
    /// </summary>
    /// <returns>The theme.</returns>
    Theme Build();

    /// <summary>
    /// Recolours the theme for a cult. Everything already using the theme changes with it.
    /// </summary>
    /// <param name="identity">The cult.</param>
    void Tint(CultIdentity identity);
}

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ThemeBuilder(IShelf shelf, IIdentityCatalog identities, ILivery livery) : IThemeBuilder
{
    private readonly Color ink = new(0.055f, 0.03f, 0.075f);
    private Theme? theme;
    private AtlasTexture? symbol;
    private CultIdentity worn = new();

    /// <inheritdoc />
    public Theme Build()
    {
        if (theme is not null)
        {
            return theme;
        }

        // Any line of text may carry icons, which neither lettering has characters for.
        Font icons = shelf.Get<Font>(OtherKeys.IconFont);
        FontVariation body = new() { BaseFont = shelf.Get<Font>(OtherKeys.BodyFont), Fallbacks = [icons] };
        FontVariation heading = new() { BaseFont = shelf.Get<Font>(OtherKeys.HeadingFont), Fallbacks = [icons] };
        theme = new Theme { DefaultFont = body, DefaultFontSize = 15 };

        Words(theme, heading);
        Frames(theme);
        Buttons(theme, heading);
        Controls(theme);
        Ornaments(theme);
        Paint(theme);
        return theme;
    }

    /// <inheritdoc />
    public void Tint(CultIdentity identity)
    {
        bool same = identity.Cloth == worn.Cloth && identity.Trim == worn.Trim && identity.Symbol == worn.Symbol;
        worn = identity;
        if (!same && theme is not null)
        {
            Paint(theme);
        }
    }

    private void Words(Theme built, Font heading)
    {
        built.SetColor("font_color", "Label", Palette.Bone);
        built.SetTypeVariation("Heading", "Label");
        built.SetFont("font", "Heading", heading);
        built.SetFontSize("font_size", "Heading", 17);
        built.SetColor("font_outline_color", "Heading", ink);
        built.SetConstant("outline_size", "Heading", 4);
        built.SetTypeVariation("Title", "Label");
        built.SetFont("font", "Title", heading);
        built.SetFontSize("font_size", "Title", 52);
        built.SetColor("font_outline_color", "Title", new Color(0.12f, 0.02f, 0.05f));
        built.SetConstant("outline_size", "Title", 12);
        built.SetTypeVariation("Faint", "Label");
        built.SetColor("font_color", "Faint", Palette.Faint);
        built.SetFontSize("font_size", "Faint", 13);
        built.SetTypeVariation("Section", "Label");
        built.SetFont("font", "Section", heading);
        built.SetFontSize("font_size", "Section", 15);
        StyleBoxTexture rule = Part(UiPart.Section, 2, 2);
        (rule.TextureMarginLeft, rule.TextureMarginRight, rule.TextureMarginTop, rule.TextureMarginBottom) = (10, 2, 4, 12);
        rule.ContentMarginBottom = 7;
        built.SetStylebox("normal", "Section", rule);
        built.SetTypeVariation("Value", "Label");
        built.SetFontSize("font_size", "Value", 13);
        // The figures of what comes in and goes out, each a small tag edged in its own colour.
        foreach ((string type, Color color) in new[] { ("Gain", Palette.Good), ("Cost", Palette.Bad), ("Found", Palette.Bone) })
        {
            StyleBoxFlat chip = Flat(ink with { A = 0.92f }, color with { A = 0.45f }, 6, 5);
            chip.ContentMarginTop = 1;
            chip.ContentMarginBottom = 1;
            built.SetTypeVariation(type, "Label");
            built.SetStylebox("normal", type, chip);
            built.SetColor("font_color", type, color);
            built.SetFontSize("font_size", type, 13);
        }

        built.SetTypeVariation("Meter", "Label");
        built.SetFontSize("font_size", "Meter", 12);
        built.SetColor("font_outline_color", "Meter", ink);
        built.SetConstant("outline_size", "Meter", 5);
        built.SetTypeVariation("Toast", "Label");
        built.SetColor("font_outline_color", "Toast", ink);
        built.SetConstant("outline_size", "Toast", 10);
        // Lines said over the town sit on a dark plate, so that no ground or roof swallows them.
        built.SetTypeVariation("Line", "Label");
        built.SetStylebox("normal", "Line", Ribbon(UiPart.Plate));
        built.SetColor("font_color", "TooltipLabel", Palette.Bone);
    }

    private void Frames(Theme built)
    {
        built.SetStylebox("panel", "PanelContainer", Framed(UiPart.Panel, 24, 12, 10));
        built.SetTypeVariation("Side", "PanelContainer");
        built.SetStylebox("panel", "Side", Framed(UiPart.Panel, 24, 12, 10));
        built.SetTypeVariation("Grimoire", "PanelContainer");
        StyleBoxTexture grimoire = Framed(UiPart.Grimoire, 40, 24, 20);
        grimoire.ContentMarginTop = 26;
        built.SetStylebox("panel", "Grimoire", grimoire);
        built.SetTypeVariation("Card", "PanelContainer");
        built.SetStylebox("panel", "Card", Part(UiPart.Card, 6, 4, 6));
        // The bar's pennants hang below the room it takes.
        StyleBoxTexture bar = Part(UiPart.Bar, 10, 6);
        (bar.TextureMarginTop, bar.TextureMarginBottom, bar.ExpandMarginBottom) = (2, 14, 8);
        bar.AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Tile;
        built.SetTypeVariation("Bar", "PanelContainer");
        built.SetStylebox("panel", "Bar", bar);
        // No frame of an explanation reaches past its room, which a popup would cut off.
        built.SetStylebox("panel", "TooltipPanel", Part(UiPart.Tooltip, 9, 5, 8));
    }

    private void Buttons(Theme built, Font heading)
    {
        // The compact buttons of the side panel.
        foreach (string type in new[] { "Small", "SmallChosen", "Link" })
        {
            built.SetTypeVariation(type, "Button");
            built.SetFontSize("font_size", type, 13);
        }

        built.SetTypeVariation("Chosen", "Button");
        Faces(built, "Button", 10, 6, UiPart.Button, UiPart.ButtonHover, UiPart.ButtonPressed, UiPart.ButtonDisabled);
        // Still marked out while it has to wait.
        Faces(built, "Chosen", 10, 6, UiPart.ButtonChosen, UiPart.ButtonChosen, UiPart.ButtonChosen, UiPart.ButtonWaiting);
        Faces(built, "Small", 6, 1, UiPart.Slim, UiPart.SlimHover, UiPart.SlimPressed, UiPart.SlimDisabled, 6);
        Faces(built, "SmallChosen", 6, 1, UiPart.SlimChosen, UiPart.SlimChosen, UiPart.SlimChosen, UiPart.SlimWaiting, 6);
        // Buttons that bear only a picture leave it more of their room.
        built.SetTypeVariation("Glyph", "Button");
        Faces(built, "Glyph", 6, 3, UiPart.Button, UiPart.ButtonHover, UiPart.ButtonPressed, UiPart.ButtonDisabled);
        built.SetTypeVariation("GlyphChosen", "Button");
        Faces(built, "GlyphChosen", 6, 3, UiPart.ButtonChosen, UiPart.ButtonChosen, UiPart.ButtonChosen, UiPart.ButtonWaiting);
        foreach ((string type, UiPart rest, UiPart hover) in new[] { ("Tab", UiPart.Tab, UiPart.TabHover), ("TabChosen", UiPart.TabChosen, UiPart.TabChosen) })
        {
            built.SetTypeVariation(type, "Button");
            foreach ((string state, UiPart part) in new[] { ("normal", rest), ("hover", hover), ("pressed", UiPart.TabChosen) })
            {
                built.SetStylebox(state, type, Part(part, 8, 5));
            }
        }

        // The answers of a screen, long and pointed.
        built.SetTypeVariation("Rite", "Button");
        built.SetFont("font", "Rite", heading);
        built.SetFontSize("font_size", "Rite", 15);
        foreach ((string state, UiPart part) in new[] { ("normal", UiPart.Rite), ("hover", UiPart.RiteHover), ("pressed", UiPart.RitePressed), ("disabled", UiPart.RiteDisabled) })
        {
            StyleBoxTexture pointed = Part(part, 28, 7);
            (pointed.TextureMarginLeft, pointed.TextureMarginRight, pointed.TextureMarginTop, pointed.TextureMarginBottom) = (24, 24, 12, 12);
            built.SetStylebox(state, "Rite", pointed);
        }

        // A name or a place that can be clicked reads as a line of its list until it is pointed at.
        foreach (string state in new[] { "normal", "pressed", "disabled" })
        {
            built.SetStylebox(state, "Link", new StyleBoxEmpty { ContentMarginLeft = 3, ContentMarginRight = 3 });
        }

        built.SetStylebox("hover", "Link", Flat(Palette.Bone with { A = 0.12f }, Palette.Bone with { A = 0.4f }, 3, 4));

        // A line of news that can be clicked looks like the others until it is pointed at.
        built.SetTypeVariation("News", "Button");
        built.SetStylebox("normal", "News", Ribbon(UiPart.Plate));
        built.SetStylebox("hover", "News", Ribbon(UiPart.PlateHover));
        built.SetStylebox("pressed", "News", Ribbon(UiPart.Plate));
        built.SetStylebox("focus", "News", new StyleBoxEmpty());

        // A way of earning reputation reads as a line of the list until it is pointed at.
        built.SetTypeVariation("Goal", "Button");
        foreach (string state in new[] { "normal", "pressed", "focus" })
        {
            built.SetStylebox(state, "Goal", new StyleBoxEmpty { ContentMarginLeft = 4, ContentMarginRight = 4 });
        }

        built.SetStylebox("hover", "Goal", Flat(Palette.Bone with { A = 0.12f }, Palette.Bone with { A = 0.4f }, 4, 4));

        built.SetStylebox("focus", "Button", new StyleBoxEmpty());
        built.SetColor("font_color", "Button", Palette.Bone);
        built.SetColor("font_hover_color", "Button", Colors.White);
        built.SetColor("font_disabled_color", "Button", Palette.Faint with { A = 0.7f });
        built.SetColor("icon_disabled_color", "Button", new Color(1, 1, 1, 0.35f));
    }

    private void Controls(Theme built)
    {
        // Long lists of people to tick are kept close and quiet.
        built.SetTypeVariation("Tick", "CheckBox");
        built.SetFontSize("font_size", "Tick", 13);
        foreach (string state in new[] { "normal", "pressed", "disabled", "hover_pressed" })
        {
            built.SetStylebox(state, "Tick", new StyleBoxEmpty { ContentMarginLeft = 2, ContentMarginRight = 2 });
        }

        built.SetStylebox("hover", "Tick", Flat(Palette.Bone with { A = 0.12f }, Palette.Bone with { A = 0.4f }, 2, 4));
        // A setting that is switched on or off reads as a line, not as one more button.
        foreach (string state in new[] { "normal", "pressed", "disabled" })
        {
            built.SetStylebox(state, "CheckButton", new StyleBoxEmpty { ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 3, ContentMarginBottom = 3 });
        }

        foreach (string state in new[] { "hover", "hover_pressed" })
        {
            built.SetStylebox(state, "CheckButton", Flat(Palette.Bone with { A = 0.12f }, Palette.Bone with { A = 0.4f }, 4, 4));
        }

        AtlasTexture empty = Picture(UiPart.Box);
        AtlasTexture ticked = Picture(UiPart.BoxTicked);
        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            built.SetStylebox("focus", type, new StyleBoxEmpty());
            built.SetColor("font_color", type, Palette.Bone);
            built.SetColor("font_hover_color", type, Colors.White);
            foreach (string suffix in new[] { string.Empty, "_disabled" })
            {
                built.SetIcon($"checked{suffix}", type, ticked);
                built.SetIcon($"unchecked{suffix}", type, empty);
            }
        }

        foreach (string suffix in new[] { "_mirrored", "_disabled_mirrored" })
        {
            built.SetIcon($"checked{suffix}", "CheckButton", ticked);
            built.SetIcon($"unchecked{suffix}", "CheckButton", empty);
        }

        StyleBoxTexture channel = Part(UiPart.Channel, 0, 0, 4);
        built.SetStylebox("background", "ProgressBar", channel);
        StyleBoxTexture fill = Part(UiPart.Fill, 0, 0, 4);
        (fill.TextureMarginLeft, fill.TextureMarginRight) = (6, 6);
        built.SetStylebox("fill", "ProgressBar", fill);

        AtlasTexture knob = Picture(UiPart.Knob);
        foreach (string state in new[] { "grabber", "grabber_highlight", "grabber_disabled" })
        {
            built.SetIcon(state, "HSlider", knob);
        }

        StyleBoxFlat groove = Flat(ink, Palette.Gold with { A = 0.4f }, 0, 0);
        (groove.ContentMarginTop, groove.ContentMarginBottom) = (3, 3);
        built.SetStylebox("slider", "HSlider", groove);
        StyleBoxFlat track = Flat(ink with { A = 0.7f }, Colors.Transparent, 3, 0);
        built.SetStylebox("scroll", "VScrollBar", track);
        built.SetStylebox("scroll_focus", "VScrollBar", track);
        built.SetColor("font_color", "LineEdit", Palette.Bone);
        built.SetColor("caret_color", "LineEdit", Palette.Bone);
        built.SetStylebox("focus", "LineEdit", new StyleBoxEmpty());
    }

    // What the ornaments draw themselves with, so that none of them has to be handed any pictures.
    private void Ornaments(Theme built)
    {
        built.SetIcon("line", nameof(Flourish), Picture(UiPart.RuleLine));
        built.SetIcon("gem", nameof(Flourish), Picture(UiPart.RuleGem));
        built.SetIcon("flame0", nameof(Candle), Picture(UiPart.Candle));
        built.SetIcon("flame1", nameof(Candle), Picture(UiPart.CandleLeaning));
        built.SetIcon("flame2", nameof(Candle), Picture(UiPart.CandleGuttering));
        built.SetIcon("medallion", nameof(Crest), Picture(UiPart.Medallion));
        symbol = livery.Symbol(worn.Symbol);
        built.SetIcon("symbol", nameof(Crest), symbol);
    }

    // The frames and pictures are repainted by the livery; what is left is the colour of words and plain boxes.
    private void Paint(Theme painted)
    {
        Color trim = identities.Of(worn.Trim);
        Color cloth = identities.Of(worn.Cloth);
        foreach (string type in new[] { "Heading", "Title", "Section" })
        {
            painted.SetColor("font_color", type, trim);
        }

        foreach (string type in new[] { "Button", "CheckBox", "CheckButton" })
        {
            painted.SetColor("font_pressed_color", type, trim);
        }

        painted.SetStylebox("grabber_area", "HSlider", Flat(cloth, Colors.Transparent, 0, 0));
        painted.SetStylebox("grabber_area_highlight", "HSlider", Flat(cloth.Lightened(0.2f), Colors.Transparent, 0, 0));
        foreach ((string state, float alpha) in new[] { ("grabber", 0.55f), ("grabber_highlight", 0.85f), ("grabber_pressed", 1f) })
        {
            painted.SetStylebox(state, "VScrollBar", Flat(trim with { A = alpha }, ink, 3, 3));
        }

        StyleBoxFlat field = Flat(ink, trim with { A = 0.5f }, 8, 3);
        (field.ContentMarginTop, field.ContentMarginBottom) = (4, 4);
        field.BorderWidthBottom = 2;
        painted.SetStylebox("normal", "LineEdit", field);
        symbol!.Region = livery.Symbol(worn.Symbol).Region;
    }

    private void Faces(Theme built, string type, float across, float down, UiPart rest, UiPart hover, UiPart pressed, UiPart disabled, float edge = 8)
    {
        foreach ((string state, UiPart part) in new[] { ("normal", rest), ("hover", hover), ("pressed", pressed), ("disabled", disabled) })
        {
            built.SetStylebox(state, type, Part(part, across, down, edge));
        }
    }

    private AtlasTexture Picture(UiPart part)
        => new() { Atlas = livery.Frames, Region = part.Region };

    // One part of the sheet as a box, its edges kept as drawn and the rest tiled or stretched to fit.
    private StyleBoxTexture Part(UiPart part, float across, float down, float edge = 0)
        => new()
        {
            Texture = livery.Frames,
            RegionRect = part.Region,
            TextureMarginLeft = edge,
            TextureMarginRight = edge,
            TextureMarginTop = edge,
            TextureMarginBottom = edge,
            ContentMarginLeft = across,
            ContentMarginRight = across,
            ContentMarginTop = down,
            ContentMarginBottom = down,
        };

    // A frame whose corners stand a little proud of the room it takes.
    private StyleBoxTexture Framed(UiPart part, float edge, float across, float down)
    {
        StyleBoxTexture box = Part(part, across, down, edge);
        box.AxisStretchHorizontal = StyleBoxTexture.AxisStretchMode.Tile;
        box.AxisStretchVertical = StyleBoxTexture.AxisStretchMode.Tile;
        box.SetExpandMarginAll(4);
        return box;
    }

    private StyleBoxTexture Ribbon(UiPart part)
    {
        StyleBoxTexture box = Part(part, 10, 6, 8);
        (box.TextureMarginLeft, box.TextureMarginRight) = (12, 12);
        return box;
    }

    // A plain box with its corners cut off.
    private StyleBoxFlat Flat(Color fill, Color border, int padding, int corner)
    {
        StyleBoxFlat box = new() { BgColor = fill, BorderColor = border, CornerDetail = 1, ContentMarginLeft = padding, ContentMarginRight = padding, ContentMarginTop = padding * 0.6f, ContentMarginBottom = padding * 0.6f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(corner);
        return box;
    }
}
