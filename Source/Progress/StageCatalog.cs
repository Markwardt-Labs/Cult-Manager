namespace Markwardt.CultManager;

/// <summary>
/// The campaign, stage by stage.
/// </summary>
internal interface IStageCatalog
{
    /// <summary>
    /// Gets every stage in order.
    /// </summary>
    IReadOnlyList<Stage> All { get; }

    /// <summary>
    /// Gets the names of the acts.
    /// </summary>
    IReadOnlyList<string> Acts { get; }

    /// <summary>
    /// Gets a stage.
    /// </summary>
    /// <param name="number">Its number, from 1.</param>
    /// <returns>The stage.</returns>
    Stage Get(int number);
}

/// <inheritdoc />
internal sealed class StageCatalog : IStageCatalog
{
    private readonly Lead prospects = new() { Page = PageKind.Prospects, Hint = "Click to see your prospects." };
    private readonly Lead prospect = new() { Prospect = true, Page = PageKind.Prospects, Hint = "Click to see about your likeliest prospect." };
    private readonly Lead faithful = new() { Page = PageKind.Flock, Hint = "Click to see the faithful." };
    private readonly Lead home = new() { Page = PageKind.Sanctum, Hint = "Click to see about your home." };
    private readonly Lead duties = new() { Page = PageKind.Duties, Hint = "Click to see the duties." };
    private readonly Lead town = new() { Page = PageKind.Town, Hint = "Click to see your hold on the town." };
    private readonly Lead dark = new() { Page = PageKind.Spells, Hint = "Click to open the dark arts." };
    private readonly Lead owners = new() { Heads = [SiteKind.Laundromat, SiteKind.Diner, SiteKind.Convenience, SiteKind.PrintShop, SiteKind.Hardware, SiteKind.GasStation, SiteKind.PawnShop, SiteKind.AutoShop, SiteKind.Motel, SiteKind.Bar, SiteKind.Nightclub, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Cinema, SiteKind.Gym], Page = PageKind.Town, Hint = "Click to find an owner to win over." };
    private readonly Lead voices = new() { Heads = [SiteKind.RadioStation, SiteKind.Newspaper], Page = PageKind.Town, Hint = "Click to find who runs the radio or the paper." };

    /// <summary>
    /// Initializes a new instance of the <see cref="StageCatalog"/> class.
    /// </summary>
    public StageCatalog()
    {
        All =
        [
            Make(1, 1, "Rock Bottom",
                "You sleep on a bench in Willow Park. You have seen what turns over beneath this valley, and you own the clothes you stand in.",
                "Press \"Beg\" at the bottom left. You keep at it, earning as you go, until you stop or take up something else. It pays while people are out and about, and very little in the small hours. Time runs slowly here; the buttons at the top right (or 2 and 3) hurry it along. Click anybody or anything in town to learn about it.",
                [Feature.Speed], Did("Hours spent begging", Counter.Begs, 2), new Objective("Have $8", 8, state => state.Cult.Money)),
            Make(2, 1, "Faces in the Crowd",
                "You cannot do this alone. Somewhere in this town is somebody lonely enough to listen.",
                "Click a person, then Talk. You stay with them until you learn how open they are. Winning people over is your work alone. Look for the ones who are searching or open-minded. Everybody has hours of work and sleep: catch them in their own time. Someone with no roof is only taken seriously by drifters and retirees.",
                [Feature.Prospects], new Objective("Find someone vulnerable", 1, state => state.People.Count(person => person.IsFollower || (person.Known && person.Susceptibility >= 1))) with { Lead = new() { Stranger = true, Page = PageKind.Prospects, Hint = "Click to find somebody to talk to." } }),
            Make(3, 1, "Small Kindnesses",
                "A coffee. A hot meal. Nobody has done as much for them in months.",
                "Earn money by begging, best where people pass, then treat your prospect: coffee and meals build trust for as long as you can pay. Talk is free but only takes you so far. Everybody lacks something, and giving them that goes much further. Searching the trash turns up who else is worth treating.",
                [], Did("Treat somebody", Counter.Gifts, 1) with { Lead = prospect }, new Objective("Win somebody's trust", 100, state => (int)state.People.Skip(1).Select(person => person.Confidence).DefaultIfEmpty(0).Max()) with { Lead = prospect, Unit = "%" }),
            Make(4, 1, "The First Rite",
                "Candles under the bandstand. Words you do not remember learning. They listen without blinking.",
                "Hold rites for somebody who trusts you completely. You bring them home and keep at it until they are yours. Candles cost money, so beg first: you cannot do both at once. Trust short of complete fades a little each night for those you are not seeing to.",
                [Feature.Faithful], Followers(1) with { Lead = prospects }),
            Make(5, 1, "A Roof Overhead",
                "A prophet who smells of the park bench keeps few friends.",
                "Save up and rent a room at the motel from the Home panel. Give followers duties from the Duties panel (U): they will beg and search for you until told otherwise. Winning people over is still yours alone.",
                [Feature.Home, Feature.Followers, Feature.Duties], Home("Rent a motel room", 1) with { Lead = home }),
            Make(6, 1, "Many Hands",
                "They bring what they earn and lay it at your feet.",
                "Followers hand over part of their wages each night. Keep them busy and win more: a motel room holds three. Put the likely ones on your list (Prospects) and work down it, and you see to them one after another. The map (N) shows where everyone has got to.",
                [Feature.Journal, Feature.Map], Followers(3) with { Lead = prospects }),
            Make(7, 1, "Spreading the Word",
                "One conversation at a time will take for ever. Paper is patient.",
                "Open Duties. Followers handing out pamphlets find many open minds at once, and odd jobs pay the same at any hour, and better than begging on a quiet street. Somebody will have to print more. With two followers behind you, you can knock on doors yourself and win trust a street at a time.",
                [Feature.Skills, Feature.Pamphlets],
                Did("Hours handing out pamphlets", Counter.PamphletRuns, 1) with { Lead = duties with { Duty = DutyKind.Pamphlets } }, new Objective("People you know", 10, state => state.People.Skip(1).Count(person => person.Known || person.IsFollower)) with { Lead = duties }),
            Make(8, 1, "A Place of Our Own",
                "A door that locks, a kettle and a sofa for the curious.",
                "Move into an apartment, then open Missions (M) and hold an evening meeting with two followers to help: those you know who trust you most come at once. It uses supplies, which Search the Trash (Duties) turns up.",
                [Feature.Supplies, Feature.Missions], Home("Rent an apartment", 2) with { Lead = home }, Did("Hold a Meeting", Counter.Meetings, 1) with { Lead = Planning(MissionKind.Meeting) }),
            Make(9, 1, "Raising Voices",
                "You climb on a crate in the square, and this time they do not laugh.",
                "With four followers behind you, you can preach in the square or the park (Duties). Followers can sell baking, made from the same supplies the faithful eat. Pass the collection plate from Missions of an evening.",
                [], Followers(6) with { Lead = prospects }),
            Make(10, 1, "The Shack",
                "A rotting house on a weed-choked lot at the south edge of town. To them it is holy ground.",
                "Send followers to scavenge materials (Duties), then move into the shack. There, with three followers to help, you can hold a vigil, a rite for several who trust you completely at once.",
                [], Home("Move into the shack", 3) with { Lead = home }, Did("Hold a Vigil", Counter.Vigils, 1) with { Lead = Planning(MissionKind.Vigil) }),
            Make(11, 2, "Sticky Fingers",
                "The first sin is small, and it binds them closer than any sermon.",
                "Set followers to shoplift and pick pockets from Duties. Crime draws police attention for as long as they are at it: call them off to let it cool, and post bail from Missions (M) for those they take.",
                [Feature.Heat], Did("Hours of petty crime", Counter.PettyCrimes, 3) with { Lead = duties with { Duty = DutyKind.Shoplift } }),
            Make(12, 2, "Night Work",
                "The town sleeps behind cheap locks.",
                "Burgle houses from Missions (M), best after dark when nobody is home, and keep recruiting.",
                [], Did("Burgle houses", Counter.Burglaries, 2) with { Lead = Planning(MissionKind.Burglary) }, Followers(10) with { Lead = prospects }),
            Make(13, 2, "Respectable Company",
                "From a meeting house with a painted sign, even business owners will hear you out.",
                "Move into the Meeting House, then win over the owner of a business. A converted owner gives you the business and what it can do: see the Town panel.",
                [Feature.Town], Home("Move into the Meeting House", 4) with { Lead = home }, new Objective("Control a business", 1, state => state.Controlled.Count()) with { Lead = owners }),
            Make(14, 2, "Protection",
                "Those who will not join can still pay.",
                "Offer protection to businesses, or convert their owners.",
                [], new Objective("Businesses paying or controlled", 4, state => state.Cult.Protected.Union(state.Controlled).Count()) with { Lead = Planning(MissionKind.Racket) }),
            Make(15, 2, "The Syndicate",
                "{cult} does not beg any more. It directs.",
                "Win over the owners of three businesses: protection money does not count towards them. Smuggling and the bank are now within reach, and pay well.",
                [], new Objective("Control businesses", 3, state => state.Controlled.Count()) with { Lead = owners }, new Objective("Have $3,000", 3000, state => state.Cult.Money)),
            Make(16, 2, "Friends in Blue",
                "One officer with doubts is worth twenty without.",
                "Win over a police officer. An officer on your side can free jailed followers and find you weapons.",
                [], new Objective("Convert a police officer", 1, state => state.People.Count(person => person.IsFollower && person.Role == Role.Officer)) with { Lead = new() { Role = Role.Officer, Hint = "Click to find an officer." } }),
            Make(17, 3, "The Black Codex",
                "In your dreams a librarian turns a key. The book under Carnegie Library is calling.",
                "Steal the Codex by night. A librarian on the team would help enormously: one of them runs Carnegie Library.",
                [Feature.DarkArts], new Objective("Hold the Black Codex", 1, state => state.Cult.Relics.Count) with { Lead = Planning(MissionKind.StealCodex) }),
            Make(18, 3, "The First Offering",
                "The book is clear. Nothing comes up from below until something goes down.",
                "Open Dark Arts and choose who to give to the dark. You lead them down after dark. They are gone for good, and the town will notice.",
                [], new Objective("Reach the first depth of dark magic", 1, state => state.Cult.DarkLevel) with { Lead = dark }),
            Make(19, 3, "Chosen Ones",
                "Some of them hear it too. Raise them up.",
                "Make a second offering, then raise a follower to Acolyte. At last somebody else can talk, treat, preach and hold rites as you do.",
                [Feature.Ranks], new Objective("Reach the second depth", 2, state => state.Cult.DarkLevel) with { Lead = dark }, new Objective("Raise an Acolyte", 1, state => state.Followers.Count(person => person.Rank >= Rank.Acolyte)) with { Lead = faithful }),
            Make(20, 3, "Blood and Badges",
                "The police have started asking questions in a very particular tone.",
                "Build the Compound and ambush patrols. In a fight, cast your spells from the bar at the top.",
                [], Home("Build the Compound", 5) with { Lead = home }, Did("Win fights with the police", Counter.PoliceFightsWon, 2) with { Lead = Planning(MissionKind.Ambush) }),
            Make(21, 3, "Break the Precinct",
                "Their files hold every name you have. Burn them, or own whoever guards them.",
                "Make the third offering, which takes an Acolyte among others. Then storm the police station, or win over the police chief, who runs the Police Department (click it to find them).",
                [], new Objective("Reach the third depth", 3, state => state.Cult.DarkLevel) with { Lead = dark },
                new Objective("Storm the precinct or turn the chief", 1, state => state.Cult.Count(Counter.PrecinctStormed) + state.People.Count(person => person.IsFollower && person.Role == Role.Officer && person.Owns >= 0)) with { Lead = Planning(MissionKind.StormPrecinct) }),
            Make(22, 4, "Friends in High Places",
                "With the police cowed, the council is next.",
                "Blackmail officials at the town hall, or convert them.",
                [Feature.Support], new Objective("Officials blackmailed or converted", 2, state => state.OfficialsHeld) with { Lead = Planning(MissionKind.Blackmail) }),
            Make(23, 4, "The Voice of the Town",
                "Whoever speaks on the radio and prints the paper decides what happened yesterday.",
                "Win over the heads of the radio station and the newspaper, then put a campaign on air from the Town panel.",
                [], new Objective("Control radio and newspaper", 2, state => state.Voices) with { Lead = voices }),
            Make(24, 4, "The Ballot",
                "Democracy is a very old ritual. You know a few of those.",
                "Raise the town's support with propaganda and billboards, then win the election at the town hall.",
                [], new Objective("Win the election", 1, state => state.Cult.ElectionWon ? 1 : 0) with { Lead = Planning(MissionKind.Election) }),
            Make(25, 4, "Hearts and Minds",
                "The mayor is yours. Now the town must want you.",
                "Keep your campaign on air from the Town panel, pay for good works there, hold rallies and raise billboards from Missions (M), and build the Black Temple.",
                [], new Objective("Town support", 60, state => (int)state.Support) with { Lead = town, Unit = "%" }, Home("Raise the Black Temple", 6) with { Lead = home }),
            Make(26, 4, "The Town Is Ours",
                "The stars stand where the book said they would. Beyond the valley the city lights are waiting.",
                "Make the last offering: five of the faithful, two of them Acolytes. Gather essence (the Midnight Rite, Gather Reagents) and supplies, then lead the Final Rite in the town square after dark. It needs a circle of twelve, you among them, so keep your numbers up.",
                [], new Objective("Reach the fourth depth", 4, state => state.Cult.DarkLevel) with { Lead = dark }, Did("Perform the Final Rite", Counter.FinalRites, 1) with { Lead = Planning(MissionKind.FinalRite) }),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<Stage> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Acts { get; } = ["The Street Prophet", "The Syndicate", "The Dark Awakening", "Dominion"];

    /// <inheritdoc />
    public Stage Get(int number)
        => All[Math.Clamp(number, 1, All.Count) - 1];

    private Stage Make(int number, int act, string title, string story, string advice, Feature[] reveals, params Objective[] objectives)
        => new() { Number = number, Act = act, Title = title, Story = story, Advice = advice, Reveals = reveals, Objectives = objectives };

    private Lead Planning(MissionKind mission)
        => new() { Plan = mission, Hint = "Click to plan it." };

    private Objective Did(string text, Counter counter, int target)
        => new(text, target, state => state.Cult.Count(counter));

    // Done or not done: the number of the home itself means nothing to the player.
    private Objective Home(string text, int level)
        => new(text, 1, state => state.Cult.SanctumLevel >= level ? 1 : 0);

    private Objective Followers(int target)
        => new(target == 1 ? "Win your first follower" : "Followers", target, state => state.Followers.Count());
}
