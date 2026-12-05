namespace Markwardt.CultManager;

/// <summary>
/// The climb, level by level.
/// </summary>
internal interface IReputationCatalog
{
    /// <summary>
    /// Gets every level in order.
    /// </summary>
    IReadOnlyList<ReputationStep> All { get; }

    /// <summary>
    /// Gets the names of the acts.
    /// </summary>
    IReadOnlyList<string> Acts { get; }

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
    private readonly Lead prospects = new() { Page = PageKind.Prospects, Hint = "Click to see your prospects." };
    private readonly Lead prospect = new() { Prospect = true, Page = PageKind.Prospects, Hint = "Click to see about your likeliest prospect." };
    private readonly Lead found = new() { Page = PageKind.Prospects, Hint = "Search the trash from the buttons below. Click to see who you have found." };
    private readonly Lead dark = new() { Page = PageKind.Spells, Hint = "Click to open the dark arts." };
    private readonly Lead town = new() { Page = PageKind.Town, Hint = "Click to see your hold on the town." };

    /// <summary>
    /// Initializes a new instance of the <see cref="ReputationCatalog"/> class.
    /// </summary>
    public ReputationCatalog()
    {
        All =
        [
            new()
            {
                Level = 1, Act = 1, Worth = 1, Needed = 16, Reaches = 0, Title = "Rock Bottom", Reveals = [Feature.Speed, Feature.Prospects, Feature.Followers],
                Story = "You sleep on a bench in Willow Park. You have seen what turns over beneath this valley, you own the clothes you stand in, and nobody has heard of you.",
                Advice = "Reputation is how the cult rises. Each level has its own ways of earning it, listed at the top left, and when you rise past a level they earn no more. Press \"Beg\" at the bottom left: it pays by the hour, day and night. Nobody can be talked round until you know something about them: \"Search the Trash\" turns up drifters and the retired. Time runs slowly here; the buttons at the top right (or 2 and 3) hurry it along.",
                Sources = [new(Deed.Beg, 2, "An hour of begging"), new(Deed.Discovery, 4, "Find out about somebody") { Lead = found }],
            },
            new()
            {
                Level = 2, Act = 1, Worth = 1, Needed = 60, Reaches = 0, Title = "Small Kindnesses", Reveals = [Feature.Faithful],
                Story = "A coffee. A hot meal. Nobody has done as much for them in months.",
                Advice = "Kindness costs funds, so beg first: it no longer earns reputation, but it still pays. Talk to somebody you have found out about, treat them to coffee and meals, and once they trust you completely, hold rites for them until they are yours. Only drifters and retirees take you seriously yet.",
                Sources = [new(Deed.Treat, 4, "An hour over coffee or a meal") { Lead = prospect }, new(Deed.Rite, 4, "An hour of rites") { Lead = prospects }, new(Deed.Convert, 20, "Win a follower") { Lead = prospects }],
            },
            new()
            {
                Level = 3, Act = 1, Worth = 1, Needed = 70, Reaches = 1, Title = "Spreading the Word", Reveals = [Feature.Home, Feature.Duties, Feature.SupplyPanel, Feature.Accounts, Feature.Map, Feature.Skills, Feature.Pamphlets],
                Story = "One conversation at a time will take for ever. Paper is patient, and ordinary folk have begun to listen.",
                Advice = "Ordinary folk need a Stake Out to find out about. Pamphlets cost funds to print, and a park bench holds one follower: rent a motel room from the Home panel and win more. Give followers duties from the Duties panel (U), to print, earn and hand out pamphlets: they bring in nothing otherwise. With two followers behind you, you can knock on doors yourself.",
                Sources = [new(Deed.Pamphlets, 2, "An hour handing out pamphlets") { Lead = Doing(DutyKind.Pamphlets) }, new(Deed.DoorKnocking, 4, "An hour knocking on doors (2 followers)") { Lead = Doing(DutyKind.DoorKnocking) }],
            },
            new()
            {
                Level = 4, Act = 1, Worth = 5, Needed = 180, Reaches = 1, Title = "A Place of Our Own", Reveals = [Feature.Supplies, Feature.Missions],
                Story = "A door that locks, a kettle and a sofa for the curious.",
                Advice = "What earns reputation now takes supplies, which searching the trash and scavenging turn up, and funds for presents. Hold an evening meeting from Missions (M) with two followers to help, and have the others sell baking. An apartment holds six.",
                Sources = [new(Deed.Meeting, 30, "Hold a meeting (3 people, supplies)") { Lead = Planning(MissionKind.Meeting) }, new(Deed.BakeSale, 2, "An hour selling baking (supplies)") { Lead = Doing(DutyKind.BakeSale) }, new(Deed.Present, 6, "An hour giving presents") { Lead = prospect }],
            },
            new()
            {
                Level = 5, Act = 1, Worth = 5, Needed = 240, Reaches = 2, Title = "Raising Voices",
                Story = "You climb on a crate in the square, and this time they do not laugh. Teachers and nurses linger at the edge of the crowd.",
                Advice = "With four followers behind you, you can preach in the square or the park; with six, you can work a bar. Asking Around now finds out about the respected. Three helpers make a vigil. The shack holds them all.",
                Sources = [new(Deed.Vigil, 50, "Keep a vigil (4 people)") { Lead = Planning(MissionKind.Vigil) }, new(Deed.Sermon, 8, "An hour preaching (4 followers)") { Lead = Doing(DutyKind.Sermon) }, new(Deed.Bar, 8, "An hour working a bar (6 followers)") { Lead = Doing(DutyKind.NightRecruiting) }],
            },
            new()
            {
                Level = 6, Act = 2, Worth = 25, Needed = 300, Reaches = 2, Title = "Sticky Fingers", Reveals = [Feature.Heat],
                Story = "The first sin is small, and it binds them closer than any sermon. Soon the town is whispering about {cult}.",
                Advice = "Set followers to shoplift and pick pockets from Duties, and burgle houses from Missions (M), best after dark. It takes many hands. Crime draws police attention: call them off to let it cool, and post bail for those they take.",
                Sources = [new(Deed.PettyCrime, 3, "An hour of petty crime") { Lead = Doing(DutyKind.Shoplift) }, new(Deed.Burglary, 40, "Burgle a house") { Lead = Planning(MissionKind.Burglary) }],
            },
            new()
            {
                Level = 7, Act = 2, Worth = 25, Needed = 360, Reaches = 3, Title = "Respectable Company", Reveals = [Feature.Town],
                Story = "Business owners will hear you out now. Those who will not join can still pay.",
                Advice = "Pay informants to find out about owners and officials. Offer protection to businesses from Missions (M), or turn important heads with lavish gifts, which are dear. A converted owner gives you the business and what it can do: see the Town panel. The Meeting House holds twenty.",
                Sources = [new(Deed.Racket, 60, "Sell a business protection") { Lead = Planning(MissionKind.Racket) }, new(Deed.Lavish, 12, "An hour of lavish gifts") { Lead = prospect }],
            },
            new()
            {
                Level = 8, Act = 2, Worth = 100, Needed = 500, Reaches = 3, Title = "The Syndicate",
                Story = "{cult} does not beg any more. It directs.",
                Advice = "Move contraband by night, and rob the bank when its vault is full. Both need a crew, and the bank needs funds laid out first.",
                Sources = [new(Deed.Smuggling, 80, "Move contraband (2 people, at night)") { Lead = Planning(MissionKind.Smuggling) }, new(Deed.BankJob, 200, "Rob the bank (3 people)") { Lead = Planning(MissionKind.BankJob) }],
            },
            new()
            {
                Level = 9, Act = 3, Worth = 100, Needed = 900, Reaches = 3, Title = "The Black Codex", Reveals = [Feature.DarkArts, Feature.Ranks],
                Story = "In your dreams a librarian turns a key. The book under Carnegie Library is calling, and nothing comes up from below until something goes down.",
                Advice = "Steal the Codex by night, then open Dark Arts and choose who to give to the dark. After the first offering the Midnight Rite answers, for supplies. Followers can gather reagents in the cemetery. At the second depth you can raise a follower to Acolyte.",
                Sources = [new(Deed.Reagents, 3, "An hour gathering reagents") { Lead = Doing(DutyKind.Reagents) }, new(Deed.MidnightRite, 80, "Midnight Rite (after an offering)") { Lead = Planning(MissionKind.MidnightRite) }, new(Deed.Codex, 100, "Steal the Black Codex") { Lead = Planning(MissionKind.StealCodex) }, new(Deed.Offering, 120, "Make an offering") { Lead = dark }],
            },
            new()
            {
                Level = 10, Act = 3, Worth = 100, Needed = 1500, Reaches = 4, Title = "Blood and Badges",
                Story = "The police have started asking questions in a very particular tone. Even the mayor wants to know your name.",
                Advice = "Tapping phones finds out even about the heads of the town. Ambush patrols, storm the precinct and lay curses, which cost supplies and essence. Bring many fighters and cast your spells from the bar at the top of a fight. The Compound holds thirty-two.",
                Sources = [new(Deed.Ambush, 120, "Beat a patrol in a fight") { Lead = Planning(MissionKind.Ambush) }, new(Deed.Curse, 60, "Lay a curse (second depth, essence)") { Lead = Planning(MissionKind.Curse) }, new(Deed.StormPrecinct, 300, "Storm the precinct (8 people)") { Lead = Planning(MissionKind.StormPrecinct) }],
            },
            new()
            {
                Level = 11, Act = 4, Worth = 100, Needed = 1600, Reaches = 4, Title = "Friends in High Places", Reveals = [Feature.Support],
                Story = "With the police cowed, the council is next. Whoever speaks on the radio and prints the paper decides what happened yesterday.",
                Advice = "Blackmail officials, raise billboards and pay for good works from the Town panel. All of it is dear. Win over the head of the radio station or the newspaper, and every day's campaign on air counts too.",
                Sources = [new(Deed.Blackmail, 150, "Blackmail an official") { Lead = Planning(MissionKind.Blackmail) }, new(Deed.Billboard, 120, "Raise a billboard") { Lead = Planning(MissionKind.RaiseBillboard) }, new(Deed.GoodWorks, 200, "Pay for a good work") { Lead = town }, new(Deed.AirTime, 100, "A day's campaign on air") { Lead = town }],
            },
            new()
            {
                Level = 12, Act = 4, Worth = 100, Needed = 2000, Reaches = 4, Title = "The Town Is Ours",
                Story = "The stars stand where the book said they would. Beyond the valley the city lights are waiting.",
                Advice = "Hold great rallies and win the election. Or make the last offering, gather essence and lead the Final Rite in the town square after dark, with a circle of twelve, you among them: it alone is enough.",
                Sources = [new(Deed.Rally, 150, "Hold a great rally") { Lead = Planning(MissionKind.Rally) }, new(Deed.Election, 300, "Win the election") { Lead = Planning(MissionKind.Election) }, new(Deed.FinalRite, 2000, "Perform the Final Rite (fourth depth)") { Lead = Planning(MissionKind.FinalRite) }],
            },
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<ReputationStep> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Acts { get; } = ["The Street Prophet", "The Syndicate", "The Dark Awakening", "Dominion"];

    /// <inheritdoc />
    public ReputationStep Get(int level)
        => All[Math.Clamp(level, 1, All.Count) - 1];

    /// <inheritdoc />
    public ReputationStep Hearing(int tier)
        => All.FirstOrDefault(step => step.Reaches >= tier) ?? All[^1];

    private Lead Planning(MissionKind mission)
        => new() { Plan = mission, Hint = "Click to plan it." };

    private Lead Doing(DutyKind duty)
        => new() { Page = PageKind.Duties, Duty = duty, Hint = "Click to see the duties." };
}
