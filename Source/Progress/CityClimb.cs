namespace Markwardt.CultManager;

/// <summary>
/// The climb through the city, level by level: a foothold, a war with rival cults for its districts, the fight
/// for the valley and the rivals' own towns, and last the secret order that has the city's leaders.
/// </summary>
internal sealed class CityClimb
{
    private readonly Lead city = new() { Page = PageKind.City, Hint = "Click to open the city." };
    private readonly Lead world = new() { Page = PageKind.World, Hint = "Click to open the world map." };
    private readonly Lead prospects = new() { Page = PageKind.Prospects, Hint = "Click to see your prospects." };
    private readonly Lead prospect = new() { Prospect = true, Page = PageKind.Prospects, Hint = "Click to see about your likeliest prospect." };

    /// <summary>
    /// Initializes a new instance of the <see cref="CityClimb"/> class.
    /// </summary>
    public CityClimb()
    {
        All =
        [
            new()
            {
                Level = 1, Worth = 100, Needed = 60, Reaches = 2, Title = "Stranger in the City", Reveals = [Feature.Speed, Feature.Prospects, Feature.Followers, Feature.Faithful, Feature.Home, Feature.Accounts, Feature.Map, Feature.Missions, Feature.Skills, Feature.Pamphlets, Feature.Supplies, Feature.Duties, Feature.SupplyPanel, Feature.Heat, Feature.Town, Feature.DarkArts, Feature.Ranks, Feature.Support, Feature.World, Feature.City],
                Story = "A million lit windows, and not one of them has heard of {cult}. The bus leaves you at the edge of Southside Flats with the faithful you could bring.",
                Advice = "Nobody here knows you, so start as you did at home: find out who is worth knowing, win followers and hold meetings. The city page (Y) shows its nine districts; the one around your lot is already yours.",
                Sources = [new(Deed.Discovery, 4, "Find out about somebody") { Lead = prospects }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }, new(Deed.Meeting, 30, "Hold a meeting (3 people)") { Lead = city }],
            },
            new()
            {
                Level = 2, Worth = 100, Needed = 150, Reaches = 3, Title = "Foothold",
                Story = "A district is only a few streets with a habit of obeying somebody. Market Street and Greenfield obey nobody yet.",
                Advice = "Stake a claim on a district nobody holds from the city page: it costs funds and followers who are free, and a district's hold is yours to keep. Selling protection to businesses and winning more followers earns the rest.",
                Sources = [new(Deed.Claim, 60, "Stake a claim on a district") { Lead = city }, new(Deed.Racket, 40, "Sell a business protection") { Lead = city }, new(Deed.Convert, 20, "Win a follower") { Lead = prospect }],
            },
            new()
            {
                Level = 3, Worth = 100, Needed = 150, Reaches = 3, Title = "Whispers",
                Story = "Somebody else's candles burn in the windows of the east side. Somebody has been taking the names of your recruits.",
                Advice = "You are not the first cult in the city. Look into who else is here from the city page: it costs funds and a free follower with a talent for stealth, and a day apart for each look.",
                Sources = [new(Deed.Scout, 60, "Find out about a rival cult") { Lead = city }, new(Deed.Claim, 60, "Stake a claim on a district") { Lead = city }, new(Deed.Takeover, 80, "Win over a business owner") { Lead = prospects }],
            },
            new()
            {
                Level = 4, Worth = 100, Needed = 300, Reaches = 4, Title = "Turf War",
                Story = "The Ashen Choir, the Tide Brethren and the Gilded Hand each keep a district and a grudge. None of them will share.",
                Advice = "Take the fight to a rival's district from the city page, with as many of the faithful as can stand. Whoever wins breaks the rival's guard on it, and a district with its guard broken can be claimed.",
                Sources = [new(Deed.Turf, 100, "Beat a rival cult in its district") { Lead = city }, new(Deed.Claim, 80, "Stake a claim on a district") { Lead = city }, new(Deed.Scout, 60, "Find out about a rival cult") { Lead = city }],
            },
            new()
            {
                Level = 5, Worth = 100, Needed = 300, Reaches = 4, Title = "Roots",
                Story = "Every cult has a place it came from, and the rivals' strength comes back to it. The roads out of the city all lead somewhere.",
                Advice = "Find out where each rival comes from: their home towns will show on the world map (O). Keep breaking their hold on the city, and win over those who run it.",
                Sources = [new(Deed.Scout, 100, "Find out where a rival comes from") { Lead = city }, new(Deed.Turf, 100, "Beat a rival cult in its district") { Lead = city }, new(Deed.Takeover, 60, "Win over a business owner") { Lead = prospects }],
            },
            new()
            {
                Level = 6, Worth = 100, Needed = 500, Reaches = 4, Title = "Two Fronts",
                Story = "The rivals have noticed what you are, and what you left behind. Pine Valley is a long way from the city, and it is undefended in every way that counts.",
                Advice = "Storm a rival's home town from the world map (O), or the city will never be safe. Raids on the valley are announced days ahead: go home and stand with those you left there, or they will stand alone.",
                Sources = [new(Deed.Assault, 250, "Storm a rival's home town") { Lead = world }, new(Deed.Defence, 150, "Beat off a raid on the valley") { Lead = world }, new(Deed.Turf, 100, "Beat a rival cult in its district") { Lead = city }],
            },
            new()
            {
                Level = 7, Worth = 100, Needed = 500, Reaches = 4, Title = "Burning Bridges",
                Story = "One rival's hall is ash. The others have stopped sending messengers and started sending knives.",
                Advice = "Finish what you began: storm every rival's home town. A cult with no home town has nothing to come back to, and the districts it held in the city fall into nobody's hands.",
                Sources = [new(Deed.Assault, 250, "Storm a rival's home town") { Lead = world }, new(Deed.Defence, 150, "Beat off a raid on the valley") { Lead = world }, new(Deed.Claim, 100, "Stake a claim on a district") { Lead = city }],
            },
            new()
            {
                Level = 8, Worth = 100, Needed = 500, Reaches = 4, Title = "Spoils",
                Story = "The rivals are finished, and their streets are yours for the taking. Whoever still wears an armband in the east side wears it out of habit.",
                Advice = "Claim the districts the rivals held. The heads of the city are the next to fall: win them over or blackmail them, and ask why so many of them keep the same hours.",
                Sources = [new(Deed.Claim, 100, "Stake a claim on a district") { Lead = city }, new(Deed.Takeover, 100, "Win over the head of a business or office") { Lead = prospects }, new(Deed.Blackmail, 100, "Blackmail an official") { Lead = city }],
            },
            new()
            {
                Level = 9, Worth = 100, Needed = 600, Reaches = 4, Title = "The Hidden Hand",
                Story = "Every one of the city's leaders you turn says the same word before they do it, and the word is not a name you have heard. Under the cathedral, something has been awake far longer than you.",
                Advice = "Look into who holds the city's leaders: the secret order will show on the city page when it is found. Its hold on Central Square breaks only when its leaders are yours.",
                Sources = [new(Deed.Scout, 300, "Find out who holds the city's leaders") { Lead = city }, new(Deed.Takeover, 100, "Win over the head of a business or office") { Lead = prospects }, new(Deed.Blackmail, 100, "Blackmail an official") { Lead = city }, new(Deed.Claim, 100, "Stake a claim on a district") { Lead = city }],
            },
            new()
            {
                Level = 10, Worth = 100, Needed = 1000, Reaches = 4, Title = "Sovereign of the City",
                Story = "The order's knights wear black and kneel to nobody. Behind them the cathedral bells ring at an hour no clock has.",
                Advice = "Storm the cathedral from the city page with every fighter you can bring, and your spells. When its bells stop, nothing in the city will stand against you.",
                Sources = [new(Deed.Purge, 1000, "Storm the order's cathedral (8 people)") { Lead = city }, new(Deed.Claim, 100, "Stake a claim on a district") { Lead = city }],
            },
        ];
    }

    /// <summary>
    /// Gets every level in order.
    /// </summary>
    public IReadOnlyList<ReputationStep> All { get; }
}
