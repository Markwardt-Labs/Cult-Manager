namespace Markwardt.CultManager;

/// <summary>
/// Builds the one theme of the interface: dark plates trimmed and buttoned in the cult's colours.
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
internal sealed class ThemeBuilder(IShelf shelf, IIdentityCatalog identities) : IThemeBuilder
{
    private Theme? theme;
    private CultIdentity worn = new();

    /// <inheritdoc />
    public Theme Build()
    {
        if (theme is not null)
        {
            return theme;
        }

        Font body = shelf.Get<Font>(OtherKeys.BodyFont);
        Font heading = shelf.Get<Font>(OtherKeys.HeadingFont);
        theme = new Theme { DefaultFont = body, DefaultFontSize = 15 };

        theme.SetColor("font_color", "Label", Palette.Bone);
        theme.SetTypeVariation("Card", "PanelContainer");
        theme.SetTypeVariation("Side", "PanelContainer");
        theme.SetTypeVariation("Heading", "Label");
        theme.SetFont("font", "Heading", heading);
        theme.SetFontSize("font_size", "Heading", 17);
        theme.SetTypeVariation("Title", "Label");
        theme.SetFont("font", "Title", heading);
        theme.SetFontSize("font_size", "Title", 52);
        theme.SetColor("font_outline_color", "Title", new Color(0.12f, 0.02f, 0.05f));
        theme.SetConstant("outline_size", "Title", 12);
        theme.SetTypeVariation("Faint", "Label");
        theme.SetColor("font_color", "Faint", Palette.Faint);
        theme.SetFontSize("font_size", "Faint", 13);
        theme.SetTypeVariation("Toast", "Label");
        theme.SetColor("font_outline_color", "Toast", new Color(0.03f, 0.01f, 0.05f));
        theme.SetConstant("outline_size", "Toast", 10);

        // Lines said over the town sit on a dark plate, so that no ground or roof swallows them.
        StyleBoxFlat plate = Plate(new Color(0.045f, 0.025f, 0.07f, 0.82f), Colors.Transparent, 10, 4);
        theme.SetTypeVariation("Line", "Label");
        theme.SetStylebox("normal", "Line", plate);

        // A line of news that can be clicked looks like the others until it is pointed at.
        theme.SetTypeVariation("News", "Button");
        theme.SetStylebox("normal", "News", plate);
        theme.SetStylebox("hover", "News", Plate(new Color(0.1f, 0.06f, 0.14f, 0.95f), Palette.Bone with { A = 0.7f }, 10, 4));
        theme.SetStylebox("pressed", "News", plate);
        theme.SetStylebox("focus", "News", new StyleBoxEmpty());

        // A way of earning reputation reads as a line of the list until it is pointed at.
        theme.SetTypeVariation("Goal", "Button");
        foreach (string state in new[] { "normal", "pressed", "focus" })
        {
            theme.SetStylebox(state, "Goal", new StyleBoxEmpty { ContentMarginLeft = 4, ContentMarginRight = 4 });
        }

        theme.SetStylebox("hover", "Goal", Plate(Palette.Bone with { A = 0.12f }, Palette.Bone with { A = 0.4f }, 4, 4));

        theme.SetTypeVariation("Chosen", "Button");
        theme.SetStylebox("disabled", "Button", Plate(new Color(0.13f, 0.11f, 0.14f), Palette.Faint with { A = 0.3f }, 10, 4));
        theme.SetStylebox("focus", "Button", new StyleBoxEmpty());
        theme.SetColor("font_color", "Button", Palette.Bone);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_disabled_color", "Button", Palette.Faint with { A = 0.7f });
        theme.SetColor("icon_disabled_color", "Button", new Color(1, 1, 1, 0.35f));

        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, Palette.Bone);
            theme.SetColor("font_hover_color", type, Colors.White);
        }

        // The stock empty box is a dark square, hard to make out on a dark button.
        ImageTexture empty = EmptyBox();
        theme.SetIcon("unchecked", "CheckBox", empty);

        theme.SetColor("font_color", "TooltipLabel", Palette.Bone);
        Paint(theme);
        return theme;
    }

    /// <inheritdoc />
    public void Tint(CultIdentity identity)
    {
        bool same = identity.Cloth == worn.Cloth && identity.Trim == worn.Trim;
        worn = identity;
        if (!same && theme is not null)
        {
            Paint(theme);
        }
    }

    private void Paint(Theme painted)
    {
        Color trim = identities.Of(worn.Trim);
        Color cloth = identities.Of(worn.Cloth);
        bool plain = worn.Cloth == ClothColor.Crimson;
        // Buttons keep one depth of colour whatever the hue, so the words on them stay readable.
        Color button = plain ? Palette.Button : Color.FromHsv(cloth.H, cloth.S * 0.8f, 0.27f);
        Color hover = plain ? Palette.Hover : Color.FromHsv(cloth.H, cloth.S * 0.8f, 0.42f);
        Color fill = plain ? new Color(0.55f, 0.14f, 0.2f) : Color.FromHsv(cloth.H, cloth.S, 0.55f);

        painted.SetStylebox("panel", "PanelContainer", Plate(Palette.Panel, trim with { A = 0.75f }, 10, 6));
        painted.SetStylebox("panel", "Card", Plate(Palette.Card, trim with { A = 0.28f }, 8, 4));
        painted.SetStylebox("panel", "Side", Plate(Palette.Panel with { A = 1 }, trim with { A = 0.75f }, 10, 6));
        painted.SetColor("font_color", "Heading", trim);
        painted.SetColor("font_color", "Title", trim);

        painted.SetStylebox("normal", "Button", Plate(button, trim with { A = 0.55f }, 10, 4));
        painted.SetStylebox("hover", "Button", Plate(hover, trim, 10, 4));
        painted.SetStylebox("pressed", "Button", Plate(hover.Darkened(0.25f), trim, 10, 4));
        painted.SetColor("font_pressed_color", "Button", trim);
        foreach (string state in new[] { "normal", "hover", "pressed" })
        {
            StyleBoxFlat chosen = Plate(hover, Colors.White, 10, 4);
            chosen.SetBorderWidthAll(2);
            painted.SetStylebox(state, "Chosen", chosen);
        }

        // Still marked out while it has to wait.
        StyleBoxFlat waiting = Plate(new Color(0.13f, 0.11f, 0.14f), Colors.White with { A = 0.55f }, 10, 4);
        waiting.SetBorderWidthAll(2);
        painted.SetStylebox("disabled", "Chosen", waiting);

        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            painted.SetColor("font_pressed_color", type, trim);
        }

        painted.SetStylebox("background", "ProgressBar", Plate(new Color(0.05f, 0.03f, 0.07f), trim with { A = 0.35f }, 0, 3));
        painted.SetStylebox("fill", "ProgressBar", Plate(fill, Colors.Transparent, 0, 3));
        painted.SetStylebox("panel", "TooltipPanel", Plate(Palette.Panel, trim with { A = 0.6f }, 8, 4));
    }

    private ImageTexture EmptyBox()
    {
        Image image = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
        image.FillRect(new Rect2I(1, 1, 14, 14), Palette.Bone with { A = 0.75f });
        image.FillRect(new Rect2I(3, 3, 10, 10), new Color(0.05f, 0.03f, 0.07f));
        return ImageTexture.CreateFromImage(image);
    }

    private StyleBoxFlat Plate(Color fill, Color border, int padding, int radius)
    {
        StyleBoxFlat box = new() { BgColor = fill, BorderColor = border, ContentMarginLeft = padding, ContentMarginRight = padding, ContentMarginTop = padding * 0.6f, ContentMarginBottom = padding * 0.6f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(radius);
        return box;
    }
}
