namespace Markwardt.CultManager;

internal sealed class WordingTests(Node testScene) : TestClass(testScene)
{
    [Test]
    public void TheDaysDutiesReadAsASentence()
    {
        GameRig rig = new();
        rig.Cult.ReputationLevel = 4;
        rig.State.DutyTake.Funds = 4;
        rig.State.DutyTake.Supplies = 1;

        rig.Get<IDuties>().Hour(22);

        rig.News[^1].Text.ShouldBe($"The day's duties brought 4{Icon.Funds.Glyph}, 1{Icon.Supplies.Glyph}.");
    }

    [Test]
    public void ADutyIsFiguredByTheHourWithNoUnit()
    {
        GameRig rig = new();
        IDutyRules rules = rig.Get<IDutyRules>();
        double printed = 12 * rules.Pace;

        IReadOnlyList<RateFigure> figures = rules.Figures(DutyKind.Print);

        figures.Select(figure => (figure.Icon, figure.Tone)).ShouldBe([(Icon.Pamphlets, Tone.Good), (Icon.Funds, Tone.Bad)]);
        figures[0].Text.ShouldBe($"{printed.ToString("#,0.#", CultureInfo.InvariantCulture)}{Icon.Pamphlets.Glyph}");
        figures[1].Text.ShouldStartWith("-");
    }

    [Test]
    public void EveryIconCanBeWrittenInALine()
    {
        // Fails where an icon has been added without running the art generator again.
        Font icons = GD.Load<Font>("res://Assets/Ui/Fonts/Icons.ttf");

        Enum.GetValues<Icon>().Where(icon => !icons.HasChar(char.ConvertToUtf32(icon.Glyph, 0))).ShouldBeEmpty();
    }
}
