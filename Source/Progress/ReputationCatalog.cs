namespace Markwardt.CultManager;

/// <summary>
/// The climb, level by level.
/// </summary>
internal interface IReputationCatalog
{
    /// <summary>
    /// Gets every level in order: the valley's, the one where it is taken, and the city's.
    /// </summary>
    IReadOnlyList<ReputationStep> All { get; }

    /// <summary>
    /// Gets how many levels the valley has to itself, so that the level after them is the one where it is taken.
    /// </summary>
    int Valley { get; }

    /// <summary>
    /// Gets how far into the city's levels a level is, which is what the war is fought at.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <returns>The standing, from 1.</returns>
    int Standing(int level);

    /// <summary>
    /// Gets a level, which is the last one if there are not so many.
    /// </summary>
    /// <param name="level">Its number, from 1.</param>
    /// <returns>The level.</returns>
    ReputationStep Step(int level);

    /// <summary>
    /// Gets a level.
    /// </summary>
    /// <param name="level">Its number, from 1.</param>
    /// <returns>The level.</returns>
    ReputationStep Get(int level);

    /// <summary>
    /// Gets the first level at which people of a standing hear the cult out.
    /// </summary>
    /// <param name="tier">The standing, 0 to 4.</param>
    /// <returns>The level.</returns>
    ReputationStep Hearing(int tier);
}

/// <inheritdoc />
internal sealed class ReputationCatalog : IReputationCatalog
{
    private readonly Lead world = new() { Page = PageKind.World, Hint = "Click to open the world map." };
    private readonly Lead prospects = new() { Page = PageKind.Prospects, Hint = "Click to see your prospects." };
    private readonly Lead prospect = new() { Prospect = true, Page = PageKind.Prospects, Hint = "Click to see about your likeliest prospect." };
    private readonly Lead found = new() { Page = PageKind.Prospects, Hint = "Search Trash from the buttons below. Click to see who you have found." };
    private readonly Lead dark = new() { Page = PageKind.Spells, Hint = "Click to open the dark arts." };
    private readonly Lead home = new() { Page = PageKind.Sanctum, Hint = "Click to see your home." };
    private readonly Lead town = new() { Page = PageKind.Town, Hint = "Click to see your hold on the town." };

    /// <summary>
    /// Initializes a new instance of the <see cref="ReputationCatalog"/> class.
    /// </summary>
    public ReputationCatalog()
    {
        List<ReputationStep> valley =
        [
            new()
            {
                Level = 1, Worth = 1, Needed = 16, Reaches = 0, Title = "Unheard Of", Reveals = [Feature.Speed, Feature.Prospects, Feature.Followers],
                Story = "You sleep on a bench in Willow Park. You have seen what turns over beneath this valley, you own the clothes you stand in, and nobody has heard of you.",
                Advice = "Reputation is how the cult rises. Each level asks for its own major tasks, listed at the top left; nothing smaller earns any. For now that is finding people out: press \"Search Trash\" at the bottom left, which turns up drifters and the retired. \"Beg\" pays by the hour for as long as you are up. Time runs slowly here; the buttons at the top right (or 2 and 3) hurry it along.",
                Sources = [new(Deed.Discovery, 4, "Find out about somebody") { Lead = found }],
            },
            new()
            {
                Level = 2, Worth = 1, Needed = 20, Reaches = 0, Title = "Cult of One", Reveals = [Feature.Faithful],
                Story = "A coffee. A hot meal. Nobody has done as much for them in months.",
                Advice = $"Win your first follower. Beg for {Icon.Funds.Glyph}, talk to somebody you have found out about, treat them to coffee and meals, and once they trust you completely, hold rites for them until they are yours. Only drifters and retirees take you seriously yet.",
                Sources = [new(Deed.Convert, 20, "Win a follower") { Lead = prospect }],
            },
            new()
            {
                Level = 3, Worth = 1, Needed = 70, Reaches = 1, Title = "Fledgling Circle", Reveals = [Feature.Home, Feature.Duties, Feature.SupplyPanel, Feature.Accounts, Feature.Map, Feature.Skills, Feature.Pamphlets],
                Story = "One conversation at a time will take for ever. Paper is patient, and ordinary folk have begun to listen.",
                Advice = $"A park bench holds one follower: rent a motel room from the Home panel and fill it. Ordinary folk need a Stake Out to find out about. {Icon.Pamphlets.Glyph} and knocking on doors warm people to you, and give followers duties from the Duties panel (U): they bring in nothing otherwise.",
                Sources = [new(Deed.MoveIn, 30, "Move into a motel room") { Lead = home }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }],
            },
            new()
            {
                Level = 4, Worth = 5, Needed = 150, Reaches = 1, Title = "Small Gathering", Reveals = [Feature.Supplies, Feature.Missions],
                Story = "A door that locks, a kettle and a sofa for the curious.",
                Advice = $"Take an apartment, win more followers and hold evening meetings from Missions (M) with two followers to help. Meetings take {Icon.Supplies.Glyph}, which searching trash and scavenging turn up. Baking sales and presents bring in {Icon.Funds.Glyph} and trust.",
                Sources = [new(Deed.MoveIn, 60, "Move into an apartment") { Lead = home }, new(Deed.Meeting, 30, $"Hold a meeting (3 people, {Icon.Supplies.Glyph})") { Lead = Planning(MissionKind.Meeting) }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }],
            },
            new()
            {
                Level = 5, Worth = 5, Needed = 240, Reaches = 2, Title = "Local Curiosity",
                Story = "You climb on a crate in the square, and this time they do not laugh. Teachers and nurses linger at the edge of the crowd.",
                Advice = "Move into the shack, which holds them all, and keep vigils with three helpers. With four followers behind you, you can preach in the square or the park; with six, you can work a bar. Asking Around now finds out about the respected.",
                Sources = [new(Deed.MoveIn, 60, "Move into the shack") { Lead = home }, new(Deed.Vigil, 50, "Keep a vigil (4 people)") { Lead = Planning(MissionKind.Vigil) }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }],
            },
            new()
            {
                Level = 6, Worth = 25, Needed = 200, Reaches = 2, Title = "Street Gang", Reveals = [Feature.Heat],
                Story = "The first sin is small, and it binds them closer than any sermon. Soon the town is whispering about {cult}.",
                Advice = $"Burgle houses from Missions (M), best after dark with a good crew. Followers can shoplift and pick pockets from Duties for {Icon.Funds.Glyph}. Crime draws {Icon.Heat.Glyph}: call them off to let it cool, and post bail for those they take.",
                Sources = [new(Deed.Burglary, 40, "Burgle a house") { Lead = Planning(MissionKind.Burglary) }],
            },
            new()
            {
                Level = 7, Worth = 25, Needed = 360, Reaches = 3, Title = "Racketeers", Reveals = [Feature.Town],
                Story = "Business owners will hear you out now. Those who will not join can still pay.",
                Advice = "Offer protection to businesses from Missions (M), move into the Meeting House and win over whoever heads a business. Pay informants to find them out, and turn their heads with lavish gifts, which are dear. A converted owner gives you the business and what it can do: see the Town panel.",
                Sources = [new(Deed.Racket, 60, "Sell a business protection") { Lead = Planning(MissionKind.Racket) }, new(Deed.MoveIn, 60, "Move into the Meeting House") { Lead = home }, new(Deed.Takeover, 120, "Win over a business owner") { Lead = prospects }],
            },
            new()
            {
                Level = 8, Worth = 100, Needed = 500, Reaches = 3, Title = "Crime Syndicate",
                Story = "{cult} does not beg any more. It directs.",
                Advice = $"Move contraband by night, and rob the bank when its vault is full. Both need a crew, and the bank needs {Icon.Funds.Glyph} laid out first.",
                Sources = [new(Deed.Smuggling, 100, "Move contraband (2 people, at night)") { Lead = Planning(MissionKind.Smuggling) }, new(Deed.BankJob, 200, "Rob the bank (3 people)") { Lead = Planning(MissionKind.BankJob) }],
            },
            new()
            {
                Level = 9, Worth = 100, Needed = 600, Reaches = 3, Title = "Occult Order", Reveals = [Feature.DarkArts, Feature.Ranks],
                Story = "In your dreams a librarian turns a key. The book under Carnegie Library is calling, and nothing comes up from below until something goes down.",
                Advice = $"Steal the Codex by night, then open Dark Arts and choose who to give to the dark. After the first offering the Midnight Rite answers, for {Icon.Supplies.Glyph}. Followers can gather reagents in the cemetery for {Icon.Essence.Glyph}. At the second depth you can raise a follower to Acolyte.",
                Sources = [new(Deed.MidnightRite, 80, "Midnight Rite (after an offering)") { Lead = Planning(MissionKind.MidnightRite) }, new(Deed.Codex, 100, "Steal the Black Codex") { Lead = Planning(MissionKind.StealCodex) }, new(Deed.Offering, 120, "Make an offering") { Lead = dark }],
            },
            new()
            {
                Level = 10, Worth = 100, Needed = 1500, Reaches = 4, Title = "Outlaw Sect",
                Story = "The police have started asking questions in a very particular tone. Even the mayor wants to know your name.",
                Advice = $"Tapping phones finds out even about the heads of the town. Ambush patrols, storm the precinct and lay curses, which cost {Icon.Supplies.Glyph} and {Icon.Essence.Glyph}. Bring many fighters and cast your spells from the bar at the top of a fight. The Compound holds thirty-two.",
                Sources = [new(Deed.Ambush, 120, "Beat a patrol in a fight") { Lead = Planning(MissionKind.Ambush) }, new(Deed.Curse, 60, $"Lay a curse (second depth, {Icon.Essence.Glyph})") { Lead = Planning(MissionKind.Curse) }, new(Deed.StormPrecinct, 300, "Storm the precinct (8 people)") { Lead = Planning(MissionKind.StormPrecinct) }],
            },
            new()
            {
                Level = 11, Worth = 100, Needed = 2000, Reaches = 4, Title = "Political Force", Reveals = [Feature.Support],
                Story = "With the police cowed, the council is next. Whoever speaks on the radio and prints the paper decides what happened yesterday.",
                Advice = "Blackmail officials, raise billboards and pay for good works from the Town panel. All of it is dear. Whoever heads a business or office counts when they join, and the heads of the radio station or the newspaper let you campaign on air.",
                Sources = [new(Deed.Blackmail, 150, "Blackmail an official") { Lead = Planning(MissionKind.Blackmail) }, new(Deed.Billboard, 120, "Raise a billboard") { Lead = Planning(MissionKind.RaiseBillboard) }, new(Deed.GoodWorks, 200, "Pay for a good work") { Lead = town }, new(Deed.Takeover, 150, "Win over the head of a business or office") { Lead = prospects }],
            },
            new()
            {
                Level = 12, Worth = 100, Needed = 2000, Reaches = 4, Title = "Ruling Power",
                Story = "The stars stand where the book said they would. Beyond the valley the city lights are waiting.",
                Advice = $"Hold great rallies and win the election. Or make the last offering, gather {Icon.Essence.Glyph} and lead the Final Rite in the town square after dark, with a circle of twelve, you among them: it alone is enough.",
                Sources = [new(Deed.Rally, 150, "Hold a great rally") { Lead = Planning(MissionKind.Rally) }, new(Deed.Election, 300, "Win the election") { Lead = Planning(MissionKind.Election) }, new(Deed.FinalRite, 2000, "Perform the Final Rite (fourth depth)") { Lead = Planning(MissionKind.FinalRite) }],
            },
        ];
        Valley = valley.Count;
        ReputationStep taken = new()
        {
            Level = Valley + 1,
            Worth = 100,
            Needed = 100,
            Reaches = 4,
            Title = "Lord of Pine Valley",
            Reveals = [Feature.World, Feature.City],
            Story = "The mayor kneels, the radio repeats your words, and nobody in Pine Valley is left to say no. Beyond the hills the city is still awake: a million souls who have never heard of {cult}.",
            Advice = "The roads out of the valley are open. Your home stays here and the faithful keep it, so only you and those you have made Acolytes or High Priests can go. Open the world map (O) and take the road to the city: the map lets you look at either place whenever you like, and sending anybody there is a separate matter.",
            Sources = [new(Deed.Journey, 60, "Take the road to the city") { Lead = world }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }, new(Deed.Meeting, 20, "Hold a meeting (3 people)") { Lead = prospects }],
        };
        All = [.. valley, taken, .. new CityClimb().All.Select(step => step with { Level = step.Level + Valley + 1 })];
    }

    /// <inheritdoc />
    public IReadOnlyList<ReputationStep> All { get; }

    /// <inheritdoc />
    public int Valley { get; }

    /// <inheritdoc />
    public int Standing(int level)
        => Math.Max(1, level - Valley - 1);

    /// <inheritdoc />
    public ReputationStep Step(int level)
        => All[Math.Clamp(level, 1, All.Count) - 1];

    /// <inheritdoc />
    public ReputationStep Get(int level)
        => Step(level);

    /// <inheritdoc />
    public ReputationStep Hearing(int tier)
        => All.FirstOrDefault(step => step.Reaches >= tier) ?? All[^1];

    private Lead Planning(MissionKind mission)
        => new() { Plan = mission, Hint = "Click to plan it." };

}
