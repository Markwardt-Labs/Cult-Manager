namespace Markwardt.CultManager;

/// <summary>
/// The parts of the sheet of frames and ornaments, in the order the art generator draws them.
/// </summary>
internal enum UiPart
{
    /// <summary>The frame of a panel.</summary>
    Panel,

    /// <summary>The heavier frame of a screen that stands over everything else.</summary>
    Grimoire,

    /// <summary>A card within a panel.</summary>
    Card,

    /// <summary>A resting button.</summary>
    Button,

    /// <summary>A button pointed at.</summary>
    ButtonHover,

    /// <summary>A button held down.</summary>
    ButtonPressed,

    /// <summary>A button that cannot be pressed.</summary>
    ButtonDisabled,

    /// <summary>The button of what is chosen.</summary>
    ButtonChosen,

    /// <summary>The button of what is chosen but has to wait.</summary>
    ButtonWaiting,

    /// <summary>A long pointed button, for the answers of a screen.</summary>
    Rite,

    /// <summary>A long button pointed at.</summary>
    RiteHover,

    /// <summary>A long button held down.</summary>
    RitePressed,

    /// <summary>A long button that cannot be pressed.</summary>
    RiteDisabled,

    /// <summary>The arch of a button that opens a panel.</summary>
    Tab,

    /// <summary>An arch pointed at.</summary>
    TabHover,

    /// <summary>The arch of the panel that is open.</summary>
    TabChosen,

    /// <summary>The bar along the top.</summary>
    Bar,

    /// <summary>The frame of an explanation.</summary>
    Tooltip,

    /// <summary>The channel of a meter.</summary>
    Channel,

    /// <summary>What fills a meter.</summary>
    Fill,

    /// <summary>The plate a line of news lies on.</summary>
    Plate,

    /// <summary>A line of news pointed at.</summary>
    PlateHover,

    /// <summary>The rule under the title of a part of a page.</summary>
    Section,

    /// <summary>One side of a flourish.</summary>
    RuleLine,

    /// <summary>The stone at the middle of a flourish.</summary>
    RuleGem,

    /// <summary>The setting the cult's symbol is shown in.</summary>
    Medallion,

    /// <summary>A candle.</summary>
    Candle,

    /// <summary>A candle whose flame leans.</summary>
    CandleLeaning,

    /// <summary>A candle whose flame leans the other way.</summary>
    CandleGuttering,

    /// <summary>An empty box to tick.</summary>
    Box,

    /// <summary>A ticked box.</summary>
    BoxTicked,

    /// <summary>The knob of a slider.</summary>
    Knob,

    /// <summary>A resting compact button.</summary>
    Slim,

    /// <summary>A compact button pointed at.</summary>
    SlimHover,

    /// <summary>A compact button held down.</summary>
    SlimPressed,

    /// <summary>A compact button that cannot be pressed.</summary>
    SlimDisabled,

    /// <summary>The compact button of what is chosen.</summary>
    SlimChosen,

    /// <summary>The compact button of what is chosen but has to wait.</summary>
    SlimWaiting,
}

/// <summary>
/// Where each part lies.
/// </summary>
internal static class UiPartExtensions
{
    extension(UiPart part)
    {
        /// <summary>Gets where on the sheet the part is, in pixels.</summary>
        public Rect2 Region
        {
            get
            {
                // The sheet is cut into square cells, eight to a row, and everything is drawn at twice its size.
                (int width, int height) = part switch
                {
                    UiPart.Panel => (48, 48),
                    UiPart.Grimoire => (64, 64),
                    UiPart.Rite or UiPart.RiteHover or UiPart.RitePressed or UiPart.RiteDisabled => (40, 18),
                    UiPart.Tab or UiPart.TabHover or UiPart.TabChosen => (24, 21),
                    UiPart.Bar => (32, 25),
                    UiPart.Channel or UiPart.Fill => (12, 8),
                    UiPart.Plate or UiPart.PlateHover => (24, 12),
                    UiPart.Section => (24, 8),
                    UiPart.RuleLine => (32, 7),
                    UiPart.RuleGem => (17, 7),
                    UiPart.Medallion => (28, 28),
                    UiPart.Candle or UiPart.CandleLeaning or UiPart.CandleGuttering => (11, 24),
                    UiPart.Box or UiPart.BoxTicked or UiPart.Knob => (9, 9),
                    UiPart.Slim or UiPart.SlimHover or UiPart.SlimPressed or UiPart.SlimDisabled or UiPart.SlimChosen or UiPart.SlimWaiting => (12, 10),
                    _ => (16, 16),
                };
                return new Rect2((int)part % 8 * 128, (int)part / 8 * 128, width * 2, height * 2);
            }
        }
    }
}
