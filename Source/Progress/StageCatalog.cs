namespace Markwardt.CultManager;

/// <summary>
/// The twenty stages of the cult's rise, in four acts.
/// </summary>
internal interface IStageCatalog
{
    /// <summary>
    /// Gets the stages in order.
    /// </summary>
    IReadOnlyList<Stage> All { get; }

    /// <summary>
    /// Gets the names of the acts in order.
    /// </summary>
    IReadOnlyList<string> Acts { get; }

    /// <summary>
    /// Gets one stage.
    /// </summary>
    /// <param name="number">Its number, from 1.</param>
    /// <returns>The stage.</returns>
    Stage Get(int number);
}

/// <inheritdoc />
internal sealed class StageCatalog : IStageCatalog
{
    /// <summary>
    /// Initializes a new instance of the <see cref="StageCatalog"/> class.
    /// </summary>
    public StageCatalog()
    {
        All =
        [
            Make(1, "The Man on the Corner",
                "Nobody believes you. You have seen what sleeps beneath the valley, and all you have to show for it is a stack of pamphlets and a rented shack.",
                "Open Missions and hand out pamphlets where people gather. The town keeps its own hours, so go where the crowd is. Right-click the ground to walk.",
                Did("Hand out pamphlets", Counter.PamphletRuns, 2)),
            Make(2, "A Listening Ear",
                "A man alone is a lunatic. Two men are a congregation.",
                "Click somebody in town and Have a Word with them. Drifters and retirees listen most readily. You can now preach sermons and knock on doors.",
                Followers(1)),
            Make(3, "Basement Meetings",
                "Folding chairs, burnt coffee and the first questions you cannot answer in daylight.",
                "Hold an evening meeting: the curious come to your door if they are free. Followers hand over part of their wages each night.",
                Followers(3), Did("Hold a meeting", Counter.Meetings, 1)),
            Make(4, "The Collection Plate",
                "Revelation does not pay rent.",
                "Pass the collection plate, hold bake sales and fit out your sanctum.",
                Followers(5), new Objective("Have $250 in hand", 250, state => state.Cult.Money)),
            Make(5, "A Name and a Symbol",
                "They have started calling themselves the Open Eye. They need somewhere worthy of the name.",
                "Gather supplies and money, then expand your sanctum in the Sanctum panel.",
                new Objective("Move into the Meeting House", 2, state => state.Cult.SanctumLevel)),
            Make(6, "Petty Offerings",
                "The first sin is small, and it binds them closer than any sermon.",
                "Shoplift and pick pockets. Crime draws heat: if it climbs, lie low, or post bail for those they take.",
                Did("Commit petty crimes", Counter.PettyCrimes, 3)),
            Make(7, "Night Work",
                "The town sleeps behind cheap locks.",
                "Burgle houses after dark when nobody is home.",
                Did("Burgle houses", Counter.Burglaries, 2), Followers(10)),
            Make(8, "Protection",
                "Shopkeepers will pay to be left alone. Let them.",
                "Offer protection to businesses. Each pays you every night.",
                new Objective("Businesses paying protection or owned", 2, state => state.Cult.Protected.Count + state.Cult.Owned.Count)),
            Make(9, "A Legitimate Front",
                "Money that comes from somewhere is money nobody asks about.",
                "Take over a business that already pays you.",
                new Objective("Own a business", 1, state => state.Cult.Owned.Count)),
            Make(10, "The Syndicate",
                "The Open Eye does not beg any more. It directs.",
                "Own more of the town. Smuggling and the bank are now within reach.",
                new Objective("Own businesses", 3, state => state.Cult.Owned.Count), Followers(15), new Objective("Have $3000 in hand", 3000, state => state.Cult.Money)),
            Make(11, "The Black Codex",
                "In your dreams a librarian turns a key. The book under Carnegie Library is calling.",
                "Steal the Codex by night. A librarian among your followers would help enormously.",
                new Objective("Hold the Black Codex", 1, state => state.Cult.Relics.Count)),
            Make(12, "First Rites",
                "The words are older than the valley. When you say them, something says them back.",
                "Perform midnight rites for essence and expand to a compound. Whisper and Veil are yours to cast.",
                Did("Perform midnight rites", Counter.Rituals, 2), new Objective("Move into the Compound", 3, state => state.Cult.SanctumLevel)),
            Make(13, "Curses",
                "Those who mock you will find their milk sour and their teeth loose.",
                "Cast the Hex spell, or lay curses on your enemies.",
                Did("Hex or curse your enemies", Counter.Hexes, 3)),
            Make(14, "Blood and Badges",
                "The police have started asking questions in a very particular tone.",
                "Ambush patrols. In a fight, cast your spells from the bar at the bottom of the screen.",
                Did("Win fights with the police", Counter.PoliceFightsWon, 2)),
            Make(15, "Break the Precinct",
                "Their files hold every name you have. Burn them, and break the law in its own house.",
                "Gather a large, strong team and storm the police station. Bring plenty of essence.",
                Did("Storm the precinct", Counter.PrecinctStormed, 1), Followers(22)),
            Make(16, "Friends in High Places",
                "With the police cowed, the council is next.",
                "Blackmail officials at the town hall.",
                new Objective("Officials blackmailed or converted", 2, state => state.OfficialsHeld)),
            Make(17, "The Voice of the Town",
                "Whoever speaks on the radio and prints the paper decides what happened yesterday.",
                "Take the radio station and the newspaper, then put a campaign on air from the Town panel.",
                new Objective("Control radio and newspaper", 2, state => state.Cult.Voices)),
            Make(18, "The Ballot",
                "Democracy is a very old ritual. You know a few of those.",
                "Raise the town's support with propaganda and billboards, then win the election at the town hall.",
                new Objective("Win the election", 1, state => state.Cult.ElectionWon ? 1 : 0)),
            Make(19, "Hearts and Minds",
                "The mayor is yours. Now the town must want you.",
                "Keep your campaign on air, hold rallies and raise the Black Temple.",
                new Objective("Town support (%)", 65, state => (int)state.Support), new Objective("Raise the Black Temple", 4, state => state.Cult.SanctumLevel)),
            Make(20, "The Town Is Ours",
                "The stars stand where the book said they would. Beyond the valley the city lights are waiting.",
                "Gather essence and supplies, then lead the Final Rite in the town square after dark.",
                Did("Perform the Final Rite", Counter.FinalRites, 1)),
        ];
    }

    /// <inheritdoc />
    public IReadOnlyList<Stage> All { get; }

    /// <inheritdoc />
    public IReadOnlyList<string> Acts { get; } = ["The Street Prophet", "The Syndicate", "The Dark Awakening", "Dominion"];

    /// <inheritdoc />
    public Stage Get(int number)
        => All[Math.Clamp(number, 1, All.Count) - 1];

    private Stage Make(int number, string title, string story, string advice, params Objective[] objectives)
        => new() { Number = number, Title = title, Story = story, Advice = advice, Objectives = objectives };

    private Objective Did(string text, Counter counter, int target)
        => new(text, target, state => state.Cult.Count(counter));

    private Objective Followers(int target)
        => new("Followers", target, state => state.Followers.Count());
}
