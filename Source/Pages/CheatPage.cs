namespace Markwardt.CultManager;

/// <summary>
/// The page of cheat mode's shortcuts.
/// </summary>
internal interface ICheatPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class CheatPage(ICheats cheats) : ICheatPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Cheats;

    /// <inheritdoc />
    public string Title => "Cheats";

    /// <inheritdoc />
    public string About => "Shortcuts for trying out the game. They are on while Cheat mode is on in Settings.";

    /// <inheritdoc />
    public string Signature()
        => string.Join('|', Enum.GetValues<Cheat>().Select(cheat => $"{cheats.Words(cheat)}{cheats.Refusal(cheat)}"));

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Section("Resources");
        Group(into, Cheat.Funds, Cheat.Supplies, Cheat.Pamphlets, Cheat.Essence);
        into.Section("People");
        Group(into, Cheat.Recruit, Cheat.Loyalty, Cheat.Opinion, Cheat.Heat);
        into.Section("Reputation");
        Group(into, Cheat.Level, Cheat.Conquer, Cheat.Reveal);
    }

    private void Group(VBoxContainer into, params Cheat[] group)
    {
        GridContainer grid = into.Grid(2);
        foreach (Cheat cheat in group)
        {
            Button button = grid.Action(cheats.Words(cheat), () => cheats.Use(cheat), cheats.Refusal(cheat), Tip(cheat));
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }
    }

    private string Tip(Cheat cheat)
        => cheat switch
        {
            Cheat.Heat => "Clears police attention.",
            Cheat.Opinion => "Everybody in the place thinks well of the cult, which fills town support.",
            Cheat.Recruit => "The next few people who are not already followers join, room permitting.",
            Cheat.Loyalty => "Every follower is wholly loyal.",
            Cheat.Level => "Fills the current level so that the next is reached.",
            Cheat.Conquer => "Climbs every level up to the taking of the town, or once it is taken, up to the taking of the city.",
            Cheat.Reveal => "Every rival cult, where it comes from and the secret order are found.",
            _ => "Added at once.",
        };
}
