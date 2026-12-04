namespace Markwardt.CultManager;

/// <summary>
/// Builds the one theme of the interface: dark violet plates trimmed in old gold.
/// </summary>
internal interface IThemeBuilder
{
    /// <summary>
    /// Gets the theme, building it on first use. The shelf must be loaded.
    /// </summary>
    /// <returns>The theme.</returns>
    Theme Build();
}

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class ThemeBuilder(IShelf shelf) : IThemeBuilder
{
    private Theme? theme;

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

        theme.SetStylebox("panel", "PanelContainer", Plate(Palette.Panel, Palette.Gold with { A = 0.75f }, 10, 6));
        theme.SetTypeVariation("Card", "PanelContainer");
        theme.SetStylebox("panel", "Card", Plate(Palette.Card, Palette.Gold with { A = 0.28f }, 8, 4));

        theme.SetColor("font_color", "Label", Palette.Bone);
        theme.SetTypeVariation("Heading", "Label");
        theme.SetFont("font", "Heading", heading);
        theme.SetFontSize("font_size", "Heading", 17);
        theme.SetColor("font_color", "Heading", Palette.Gold);
        theme.SetTypeVariation("Title", "Label");
        theme.SetFont("font", "Title", heading);
        theme.SetFontSize("font_size", "Title", 52);
        theme.SetColor("font_color", "Title", Palette.Gold);
        theme.SetColor("font_outline_color", "Title", new Color(0.12f, 0.02f, 0.05f));
        theme.SetConstant("outline_size", "Title", 12);
        theme.SetTypeVariation("Faint", "Label");
        theme.SetColor("font_color", "Faint", Palette.Faint);
        theme.SetFontSize("font_size", "Faint", 13);
        theme.SetTypeVariation("Toast", "Label");
        theme.SetColor("font_outline_color", "Toast", new Color(0.03f, 0.01f, 0.05f));
        theme.SetConstant("outline_size", "Toast", 10);

        theme.SetStylebox("normal", "Button", Plate(Palette.Button, Palette.Gold with { A = 0.55f }, 10, 4));
        theme.SetStylebox("hover", "Button", Plate(Palette.Hover, Palette.Gold, 10, 4));
        theme.SetStylebox("pressed", "Button", Plate(Palette.Hover.Darkened(0.25f), Palette.Gold, 10, 4));
        theme.SetStylebox("disabled", "Button", Plate(new Color(0.13f, 0.11f, 0.14f), Palette.Faint with { A = 0.3f }, 10, 4));
        theme.SetStylebox("focus", "Button", new StyleBoxEmpty());
        theme.SetColor("font_color", "Button", Palette.Bone);
        theme.SetColor("font_hover_color", "Button", Colors.White);
        theme.SetColor("font_pressed_color", "Button", Palette.Gold);
        theme.SetColor("font_disabled_color", "Button", Palette.Faint with { A = 0.7f });
        theme.SetColor("icon_disabled_color", "Button", new Color(1, 1, 1, 0.35f));

        foreach (string type in new[] { "CheckBox", "CheckButton" })
        {
            theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, Palette.Bone);
            theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_pressed_color", type, Palette.Gold);
        }

        theme.SetStylebox("background", "ProgressBar", Plate(new Color(0.05f, 0.03f, 0.07f), Palette.Gold with { A = 0.35f }, 0, 3));
        theme.SetStylebox("fill", "ProgressBar", Plate(new Color(0.55f, 0.14f, 0.2f), Colors.Transparent, 0, 3));
        theme.SetStylebox("panel", "TooltipPanel", Plate(Palette.Panel, Palette.Gold with { A = 0.6f }, 8, 4));
        theme.SetColor("font_color", "TooltipLabel", Palette.Bone);
        return theme;
    }

    private StyleBoxFlat Plate(Color fill, Color border, int padding, int radius)
    {
        StyleBoxFlat box = new() { BgColor = fill, BorderColor = border, ContentMarginLeft = padding, ContentMarginRight = padding, ContentMarginTop = padding * 0.6f, ContentMarginBottom = padding * 0.6f };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(radius);
        return box;
    }
}
