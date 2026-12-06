namespace Markwardt.CultManager;

/// <summary>
/// Every happening, with what its answers bring.
/// </summary>
internal interface IHappeningCatalog
{
    /// <summary>
    /// Gets all happenings.
    /// </summary>
    IReadOnlyList<Happening> All { get; }

    /// <summary>
    /// Gets one happening.
    /// </summary>
    /// <param name="kind">Which.</param>
    /// <returns>It.</returns>
    Happening Get(HappeningKind kind);

    /// <summary>
    /// Gets what a sum of funds written for the first days comes to at the level the cult stands at now.
    /// </summary>
    /// <param name="funds">The sum of the first days.</param>
    /// <returns>The sum today.</returns>
    int Scaled(int funds);
}

/// <inheritdoc />
internal sealed class HappeningCatalog : IHappeningCatalog
{
    private readonly IGameSession session;
    private readonly IFlock flock;
    private readonly IRecruiting recruiting;
    private readonly IUnlocks unlocks;
    private readonly IDice dice;
    private readonly IReputationCatalog reputations;
    private readonly int compound = 5;
    private readonly int gathering = 4;
    private readonly Dictionary<HappeningKind, Happening> byKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="HappeningCatalog"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="flock">Followers.</param>
    /// <param name="recruiting">Winning people.</param>
    /// <param name="unlocks">What is in view.</param>
    /// <param name="dice">Chance.</param>
    /// <param name="reputations">What each level is worth.</param>
    public HappeningCatalog(IGameSession session, IFlock flock, IRecruiting recruiting, IUnlocks unlocks, IDice dice, IReputationCatalog reputations)
    {
        this.session = session;
        this.flock = flock;
        this.recruiting = recruiting;
        this.unlocks = unlocks;
        this.dice = dice;
        this.reputations = reputations;
        All =
        [
            new()
            {
                Kind = HappeningKind.LostWallet, ReputationLevel = 3, Title = "Lost Property",
                Story = "A fat wallet lies by the bus stop. The card inside says it belongs to {name}.",
                Subject = () => Anyone(person => Outsider(person)),
                Choices =
                [
                    new()
                    {
                        Text = "Keep what is in it",
                        Outcome = owner =>
                        {
                            int found = Scaled(dice.Range(40, 80));
                            Cult.Funds += found;
                            Heat(3);
                            return ($"The wallet held {found.AsFunds}.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Return it in person",
                        Outcome = owner =>
                        {
                            Impress(owner!, 30);
                            return ($"{owner!.Name} counts it all twice, then asks your name.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.WorriedFamily, ReputationLevel = 3, Title = "A Worried Family",
                Story = "{name}'s family is at the door. They have come to take {name} home.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Let them talk it out",
                        Chance = member => member!.Loyalty / 100,
                        Outcome = member =>
                        {
                            if (dice.Chance(member!.Loyalty / 100))
                            {
                                Devote(member, 10);
                                return ($"{member.Name} sends the family home alone.", Tone.Good);
                            }

                            flock.Lose(member, $"{member.Name} went home with the family.");
                            return ("A bed is empty tonight.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Turn them away at the door",
                        Outcome = member =>
                        {
                            Devote(member!, 5);
                            Sway(-2);
                            Heat(8);
                            return ("They shout from the street, and the neighbors listen.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Feed them and show them around", Funds = 20,
                        Outcome = member =>
                        {
                            Devote(member!, 5);
                            Mingle(1, 25);
                            return ("They leave reassured, and mention it to a friend.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Doubts, ReputationLevel = 3, Title = "Doubts",
                Story = "{name} has not slept. \"What if it is only the wind in the pipes?\"",
                Subject = () => Anyone(person => Ordinary(person) && person.Loyalty < 80),
                Choices =
                [
                    new()
                    {
                        Text = "Sit up with them over coffee", Funds = 10,
                        Outcome = member =>
                        {
                            Devote(member!, 25);
                            return ($"By dawn {member!.Name} hears it too.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Have them confess before everyone",
                        Outcome = member =>
                        {
                            foreach (Person other in session.State.Followers)
                            {
                                Devote(other, other == member ? -12 : 4);
                            }

                            return ("The others will think twice before doubting aloud.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Let it pass",
                        Outcome = member =>
                        {
                            Devote(member!, -10);
                            return ($"{member!.Name} says no more, which is worse.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.RivalPreacher, ReputationLevel = 3, Title = "A Rival on the Corner",
                Story = "A preacher in a yellow raincoat has set up in the square, telling all who pass that {cult} is a swindle.",
                Choices =
                [
                    new()
                    {
                        Text = "Answer them in public (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Encourage(10);
                                Sway(3);
                                return ("The crowd drifts to your side of the square.", Tone.Good);
                            }

                            Discourage(8);
                            return ("You lose your thread, and they laugh.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Pay them to move along", Funds = 60,
                        Outcome = _ => ("The corner is quiet again.", Tone.Plain),
                    },
                    new()
                    {
                        Text = "Ignore them",
                        Outcome = _ =>
                        {
                            Discourage(5);
                            return ("Some of the people you know have started to wonder.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Misprints, ReputationLevel = 3, Title = "Misprints",
                Story = "The print shop has left a box of spoiled flyers by its back door. Most are legible from one side.",
                Subject = () => Anyone(person => Outsider(person) && Runs(person, SiteKind.PrintShop)) ?? -1,
                Choices =
                [
                    new()
                    {
                        Text = "Take the whole box",
                        Outcome = _ =>
                        {
                            Cult.Pamphlets += 25;
                            return ($"25{Icon.Pamphlets.Glyph}, more or less.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Go in and ask for them",
                        Outcome = printer =>
                        {
                            Cult.Pamphlets += 15;
                            if (printer is null)
                            {
                                return ($"15{Icon.Pamphlets.Glyph}, handed over without a glance.", Tone.Plain);
                            }

                            Impress(printer, 20);
                            return ($"{printer.Name} gives you 15 and lingers to chat.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.FoundersFair, ReputationLevel = 4, Title = "Founders' Day",
                Story = "The town is putting up stalls for its fair, and everyone will be there.",
                Choices =
                [
                    new()
                    {
                        Text = "Run a free coffee stall", Funds = 30,
                        Outcome = _ =>
                        {
                            Mingle(4, 12);
                            return ("Free coffee draws a queue, and the queue talks.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Sing and pass the hat",
                        Outcome = _ =>
                        {
                            int taken = Scaled(20 + (session.State.Prophet.Level(Skill.Charm) * 10) + dice.Range(0, 30));
                            Cult.Funds += taken;
                            return ($"The hat comes back with {taken.AsFunds}.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Keep the faithful at home",
                        Outcome = _ =>
                        {
                            Devote(3);
                            return ("A quiet evening among your own.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ChurchDrive, ReputationLevel = 4, Title = "The Church Drive",
                Story = "The church is collecting for its winter pantry. Somebody will notice who gave.",
                Choices =
                [
                    new()
                    {
                        Text = "Give generously", Supplies = 8,
                        Outcome = _ =>
                        {
                            Encourage(6);
                            Sway(4);
                            Heat(-6);
                            return ("Kind words are said about you from the steps, and those who know you hear them.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Send the collectors away",
                        Outcome = _ =>
                        {
                            Sway(-1);
                            return ("They write something on their clipboard.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Storm, ReputationLevel = 5, Title = "The Storm",
                Story = "A night of wind has stripped half the roof from over the faithful.",
                Choices =
                [
                    new()
                    {
                        Text = "Patch it yourselves", Supplies = 8,
                        Outcome = _ =>
                        {
                            Devote(3);
                            return ("Many hands, and it holds.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Hire it done", Funds = 120,
                        Outcome = _ => ("The roofer asks no questions.", Tone.Plain),
                    },
                    new()
                    {
                        Text = "Sleep under the holes",
                        Outcome = _ =>
                        {
                            Devote(-6);
                            return ("The faithful are cold and say so.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Envelope, ReputationLevel = 6, Title = "An Envelope Under the Door",
                Story = $"A thick envelope, stuffed with {Icon.Funds.Glyph}. No letter, no name.",
                Choices =
                [
                    new()
                    {
                        Text = $"Take the {Icon.Funds.Glyph}",
                        Outcome = _ =>
                        {
                            int enclosed = Scaled(300);
                            Cult.Funds += enclosed;
                            if (dice.Chance(0.35))
                            {
                                Heat(18);
                                return ($"The {Icon.Funds.Glyph} were marked. The police know where they went.", Tone.Bad);
                            }

                            return ($"{enclosed.AsFunds}, and nothing comes of it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Burn it before them all",
                        Outcome = _ =>
                        {
                            Devote(8);
                            return ("They watch it burn, and love you for it.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Reporter, ReputationLevel = 6, Title = "Questions from the Paper",
                Story = "{name} is writing about {cult} and would like a word.",
                Subject = () => Anyone(person => Outsider(person) && person.Role == Role.Reporter),
                Choices =
                [
                    new()
                    {
                        Text = "Give the interview (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = writer =>
                        {
                            if (Persuades())
                            {
                                Impress(writer!, 20);
                                Sway(5);
                                return ("The piece is almost fond.", Tone.Good);
                            }

                            Heat(12);
                            return ("The headline uses the word \"compound\".", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Buy the story", Funds = 200,
                        Outcome = writer =>
                        {
                            return ("No story runs.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Shut the door",
                        Outcome = _ =>
                        {
                            Heat(6);
                            return ("\"Declined to comment.\"", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Inspector, ReputationLevel = 7, Title = "The Inspector",
                Story = "A county inspector counts the sleeping bags, then counts them again.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay the \"filing fee\"", Funds = 150,
                        Outcome = _ => ("Everything turns out to be in order.", Tone.Plain),
                    },
                    new()
                    {
                        Text = "Show them every room",
                        Outcome = _ =>
                        {
                            if (dice.Chance(0.5))
                            {
                                return ("The right doors stay shut. Nothing to report.", Tone.Good);
                            }

                            Heat(14);
                            return ("One door too many. The inspector leaves quickly.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Detective, ReputationLevel = 8, Title = "A Reasonable Detective",
                Story = "A detective in an unmarked car offers to lose a file, for a consideration.",
                // There is no file worth losing on somebody nobody is watching.
                Subject = () => Cult.Heat >= 30 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Pay for the silence", Funds = 400,
                        Outcome = _ =>
                        {
                            Heat(-30);
                            return ("The file is never seen again.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Record the offer",
                        Outcome = _ =>
                        {
                            if (dice.Chance(0.55))
                            {
                                Heat(-15);
                                return ("The detective now has reasons to be gentle.", Tone.Good);
                            }

                            Heat(15);
                            return ("The detective spots the camera.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Walk away",
                        Outcome = _ => ("The car idles a while, then leaves.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Lights, ReputationLevel = 9, Title = "Lights over the Reservoir",
                Story = "Half the town saw green lights turning slowly over the water.",
                Choices =
                [
                    new()
                    {
                        Text = "Claim them as a sign",
                        Outcome = _ =>
                        {
                            Encourage(6);
                            Sway(6);
                            Heat(8);
                            return ("People you have never met nod to you in the street.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Gather what fell",
                        Outcome = _ =>
                        {
                            Cult.Essence += 10;
                            return ($"Wet black stones, warm to hold. 10{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Say nothing",
                        Outcome = _ =>
                        {
                            Devote(2);
                            return ("The faithful exchange a look and keep it.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.SharedDream, ReputationLevel = 9, Title = "The Same Dream",
                Story = "Those of the faithful who slept last night woke at the same minute, having walked the same drowned streets.",
                Choices =
                [
                    new()
                    {
                        Text = "Tell them what it means",
                        Outcome = _ =>
                        {
                            Devote(6);
                            return ("It means they were chosen. They like that.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Draw it out of them",
                        Outcome = _ =>
                        {
                            Cult.Essence += 8;
                            Devote(-3);
                            return ($"They wake pale. 8{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.CandidatesEvening, ReputationLevel = 11, Title = "An Evening of Questions",
                Story = "The town hall opens its doors, and anyone may take the microphone.",
                Choices =
                [
                    new()
                    {
                        Text = "Take the microphone (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(7);
                                return ("The hall is on its feet.", Tone.Good);
                            }

                            Sway(-4);
                            return ("Somebody switches the microphone off.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Fill the seats with the faithful",
                        Outcome = _ =>
                        {
                            Sway(2);
                            return ("Every question asked is a friendly one.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Stay away",
                        Outcome = _ => ("They talk about parking all night.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.StrayDog, ReputationLevel = 3, Title = "A Three-Legged Dog",
                Story = "A dog with three legs has followed you for two days. This morning it is still there.",
                Choices =
                [
                    new()
                    {
                        Text = "Feed it and keep it", Funds = 8,
                        Outcome = _ =>
                        {
                            Devote(4);
                            return ("It has decided that it belongs here, and the faithful agree.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Buy it a lead and walk it out", Funds = 5,
                        Outcome = _ =>
                        {
                            Mingle(2, 10);
                            return ("Everybody stops for a three-legged dog, and you are the one holding it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Shoo it away",
                        Outcome = _ => ("It looks back twice.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ShutShelter, ReputationLevel = 4, Title = "The Shelter Is Shut",
                Story = "The county shelter has locked its doors for repairs, and its people are out on the sidewalk.",
                Subject = () => Anyone(person => Outsider(person) && person.Role == Role.Drifter) is null ? null : -1,
                Choices =
                [
                    new()
                    {
                        Text = "Feed them from your stores", Supplies = 6,
                        Outcome = _ =>
                        {
                            Sway(2);
                            foreach (Person guest in session.State.People.Where(person => Outsider(person) && !person.Gone && person.Role == Role.Drifter).OrderByDescending(person => person.Known).Take(3))
                            {
                                Impress(guest, 20);
                            }

                            return ("They eat, and they will remember who fed them.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Sell soup by the bowl", Supplies = 3,
                        Outcome = _ =>
                        {
                            int taken = Scaled(dice.Range(30, 60));
                            Cult.Funds += taken;
                            Sway(-2);
                            return ($"{taken.AsFunds}, and some hard looks.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Draw the curtains",
                        Outcome = _ => ("Somebody else will see to it. Perhaps.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Birthday, ReputationLevel = 4, Title = "A Birthday",
                Story = "It is {name}'s birthday, and nobody outside has remembered.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Throw a party", Funds = 25,
                        Outcome = member =>
                        {
                            Devote(3);
                            Devote(member!, 17);
                            return ($"{member!.Name} cries into the cake.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Say a few words at supper",
                        Outcome = member =>
                        {
                            Devote(member!, 6);
                            return ($"{member!.Name} sits a little straighter.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Birthdays belong to the old life",
                        Outcome = member =>
                        {
                            Devote(2);
                            Devote(member!, -10);
                            return ($"The others nod gravely. {member!.Name} goes to bed early.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LightTin, ReputationLevel = 5, Title = "A Light Tin",
                Story = "The tin that holds the week's takings weighs less than it should.",
                Choices =
                [
                    new()
                    {
                        Text = "Make up the difference quietly", Funds = 40,
                        Outcome = _ =>
                        {
                            Devote(4);
                            return ("Nobody need ever wonder about anybody.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Turn out every pocket",
                        Outcome = _ =>
                        {
                            Devote(-5);
                            return ("All of it turns up. The good mood does not.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Let it go",
                        Outcome = _ =>
                        {
                            Cult.Funds -= Math.Min(Cult.Funds, Scaled(30));
                            return ("Whoever it was now knows that it can be done.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.FieldWork, ReputationLevel = 5, Title = "Work in the Fields",
                Story = "A farmer past the county line will pay by the head for a long day's picking.",
                Subject = () => session.State.Followers.Count(flock.Free) >= 3 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Send every free hand",
                        Outcome = _ =>
                        {
                            int earned = Scaled(session.State.Followers.Count(flock.Free) * 10);
                            Cult.Funds += earned;
                            Devote(-5);
                            return ($"They come home after dark with {earned.AsFunds} and sore backs.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send only the willing",
                        Outcome = _ =>
                        {
                            int earned = Scaled(session.State.Followers.Count(flock.Free) * 4);
                            Cult.Funds += earned;
                            return ($"Those who wanted to go bring back {earned.AsFunds}.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Keep them close",
                        Outcome = _ =>
                        {
                            Devote(3);
                            return ("A slow day, spent together.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ParkedCar, ReputationLevel = 6, Title = "The Parked Car",
                Story = "{name} has been sitting in a parked car, photographing your door.",
                Subject = () => Anyone(person => Outsider(person) && person.Role != Role.Officer && person.Owns < 0),
                Choices =
                [
                    new()
                    {
                        Text = "Invite them in (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = watcher =>
                        {
                            if (Persuades())
                            {
                                Impress(watcher!, 25);
                                return ($"{watcher!.Name} stays for tea and forgets the camera.", Tone.Good);
                            }

                            Heat(8);
                            return ($"{watcher!.Name} drives straight to the police.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Buy the camera", Funds = 80,
                        Outcome = _ =>
                        {
                            Heat(-5);
                            return ("The pictures burn well.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Wave for the picture",
                        Outcome = _ =>
                        {
                            Sway(1);
                            Heat(4);
                            return ("It is a very friendly photograph. Somebody files it anyway.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.BreakIn, ReputationLevel = 7, Title = "The Open Strongbox",
                Story = "Somebody went through your home in the night, and the strongbox is much lighter than it was.",
                Subject = () => Cult.Funds >= Scaled(120) && session.State.Followers.Any(flock.Free) ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Report it to the police",
                        Outcome = _ =>
                        {
                            Cult.Funds -= Math.Min(Cult.Funds, Scaled(60));
                            Heat(6);
                            return ($"Officers look into everything, and half the {Icon.Funds.Glyph} turn up.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send the faithful after them (muscle)",
                        Chance = _ => Might(),
                        Outcome = _ =>
                        {
                            if (Overpowers())
                            {
                                Devote(3);
                                return ("They come back with all of it and somebody's tooth.", Tone.Good);
                            }

                            Cult.Funds -= Math.Min(Cult.Funds, Scaled(120));
                            Heat(8);
                            return ($"They break down the wrong door, and the {Icon.Funds.Glyph} are gone.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Bear the loss",
                        Outcome = _ =>
                        {
                            Cult.Funds -= Math.Min(Cult.Funds, Scaled(120));
                            Devote(-3);
                            return ("It is gone, and the faithful sleep badly.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.SaltTaps, ReputationLevel = 9, Title = "Salt in the Pipes",
                Story = "Every tap in your home runs warm and salt, and smells of low tide.",
                Choices =
                [
                    new()
                    {
                        Text = "Let the faithful drink",
                        Outcome = _ =>
                        {
                            Cult.Essence += 6;
                            Devote(-3);
                            return ($"They drink, and speak in their sleep. 6{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Bottle it and sell it",
                        Outcome = _ =>
                        {
                            int sold = Scaled(150);
                            Cult.Funds += sold;
                            Sway(-2);
                            return ($"{sold.AsFunds} of blessed water. Some of the buyers ask for it to stop talking.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Call a plumber", Funds = 60,
                        Outcome = _ => ("The plumber leaves without saying what was in the pipe.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.PatronsDue, ReputationLevel = 9, Title = "What Is Owed",
                Story = "The one you swore to wishes to be reminded that you meant it.",
                Subject = () => Cult.Patron == Patron.None ? null : -1,
                Choices =
                [
                    new()
                    {
                        Text = $"Burn {Icon.Funds.Glyph} at the altar", Funds = 300,
                        Outcome = _ =>
                        {
                            Cult.Essence += 15;
                            Devote(4);
                            return ($"The smoke goes down instead of up. 15{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Keep a night without sleep",
                        Outcome = _ =>
                        {
                            Cult.Essence += 6;
                            Devote(-5);
                            return ($"By dawn something is satisfied. 6{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Make it wait",
                        Outcome = _ =>
                        {
                            int taken = Math.Min(Cult.Essence, 8);
                            Cult.Essence -= taken;
                            return (taken > 0 ? $"It helps itself to {taken}{Icon.Essence.Glyph}." : "It waits, and remembers.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.PaintedSign, ReputationLevel = 11, Title = "The Mustache",
                Story = "Somebody has painted an enormous mustache across your billboard.",
                Subject = () => Cult.Billboards.Count > 0 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Have it painted out", Funds = 80,
                        Outcome = _ =>
                        {
                            Sway(2);
                            return ("The sign is clean again, and looks grave once more.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Call it a sign (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(5);
                                return ("\"Even their mockery serves.\" People repeat it all week.", Tone.Omen);
                            }

                            Sway(-3);
                            return ("The town likes the mustache better than your explanation.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Leave it",
                        Outcome = _ =>
                        {
                            Sway(-3);
                            return ("It is still the funniest thing on the highway.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.GateCrowd, ReputationLevel = 10, Title = "At the Gate",
                Story = "A dozen strangers stand outside the compound. Some want in. Some only want to look.",
                Subject = () => Cult.SanctumLevel >= compound ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Feed them all", Supplies = 15,
                        Outcome = _ =>
                        {
                            Mingle(3, 20);
                            Sway(2);
                            return ("They eat, and several ask when they may come back.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Preach through the bars (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Encourage(6);
                                Devote(4);
                                return ("The ones inside weep, and some outside do too.", Tone.Omen);
                            }

                            Heat(8);
                            return ("Somebody throws a bottle, and a neighbor calls it in.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Lock the gate",
                        Outcome = _ =>
                        {
                            Sway(-2);
                            return ("They stay an hour, then take their questions home.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.HurtSergeant, ReputationLevel = 10, Title = "The Sergeant",
                Story = "A sergeant who met your people on a back road is still in the county hospital. The whole precinct is taking it personally.",
                Subject = () => Cult.Count(Counter.PoliceFightsWon) > 0 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Pay the hospital, quietly", Funds = 600,
                        Outcome = _ =>
                        {
                            Heat(-20);
                            Sway(2);
                            return ("Word gets round who paid. Some of the blue anger goes out of them.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Send the faithful to sing under the window",
                        Outcome = _ =>
                        {
                            Devote(5);
                            Heat(10);
                            return ("The sergeant begs a nurse to shut the window. Your people have never felt braver.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Admit nothing",
                        Outcome = _ => ("There is nothing to say that would not be written down.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.BudgetVote, ReputationLevel = 11, Title = "The Budget Vote",
                Story = $"The council cannot pay to mend the college roof, and somebody has noticed that {{cult}} has {Icon.Funds.Glyph}.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay for the roof", Funds = 1500,
                        Outcome = _ =>
                        {
                            Sway(8);
                            Heat(-8);
                            return ("Your name goes up on a brass plate beside the door.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Send the faithful to mend it", Supplies = 12,
                        Outcome = _ =>
                        {
                            Sway(4);
                            Devote(-3);
                            return ("The roof holds. Your people ache, and the students remember.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Let it leak",
                        Outcome = _ =>
                        {
                            Sway(-2);
                            return ($"Buckets in the lecture rooms, and talk about where the {Icon.Funds.Glyph} are.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Transmitter, ReputationLevel = 11, Title = "Dead Air",
                Story = "The transmitter on the hill has burned out in the night. The smell is not entirely electrical.",
                Subject = () => Cult.Campaign != Campaign.None ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Buy new parts", Funds = 700,
                        Outcome = _ =>
                        {
                            Sway(3);
                            return ("By evening the town hears you again, louder than before.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Broadcast through the faithful",
                        Outcome = _ =>
                        {
                            Cult.Essence += 5;
                            Devote(-6);
                            return ($"They hum all night with their eyes open. 5{Icon.Essence.Glyph} gathers in the wires.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Leave it silent",
                        Outcome = _ =>
                        {
                            Cult.Campaign = Campaign.None;
                            Sway(-4);
                            return ("The campaign is off the air, and people find they can think about other things.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.CityPress, ReputationLevel = 11, Title = "Somebody from the City",
                Story = "A writer from a city paper has taken a room at the motel and is asking who really runs this town.",
                Choices =
                [
                    new()
                    {
                        Text = "Give them the tour (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(6);
                                return ("\"A town that has found itself.\" It is framed in the diner by noon.", Tone.Good);
                            }

                            Sway(-4);
                            Heat(15);
                            return ("The piece runs with a photograph of the cellar door.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Pay for a kinder story", Funds = 1200,
                        Outcome = _ =>
                        {
                            Sway(3);
                            return ("The story is about the apple harvest.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Let nobody speak to them",
                        Outcome = _ =>
                        {
                            Heat(6);
                            return ("A whole town saying nothing is a story too.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.RisingWater, ReputationLevel = 12, Title = "The Water Rises",
                Story = "No rain could account for it, but the reservoir is over the lake road.",
                Choices =
                [
                    new()
                    {
                        Text = "Hold a service at the edge",
                        Outcome = _ =>
                        {
                            Cult.Essence += 12;
                            Heat(8);
                            return ($"Something under the surface keeps time with the singing. 12{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Hand out sandbags", Supplies = 10,
                        Outcome = _ =>
                        {
                            Sway(5);
                            return ("The houses stay dry, and the town knows whom to thank.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Watch it come",
                        Outcome = _ =>
                        {
                            Devote(3);
                            Sway(-2);
                            return ("The faithful say it is early. The neighbors ask what for.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LetterFromAway, ReputationLevel = 12, Title = "A Letter from Down the Valley",
                Story = "People in the next town have heard about the lights. They ask whether somebody could come.",
                Choices =
                [
                    new()
                    {
                        Text = "Send somebody down to preach", Funds = 500,
                        Outcome = _ =>
                        {
                            Cult.Funds += Scaled(dice.Range(400, 1100));
                            Devote(3);
                            return ("Back they come with a full bag and a longer list.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Invite them here instead",
                        Outcome = _ =>
                        {
                            Devote(4);
                            Heat(6);
                            return ("Two buses. The faithful find them places to sleep and are proud to.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Put it with the others",
                        Outcome = _ => ("The drawer is getting full.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Splinter, ReputationLevel = 9, Title = "A Second Circle",
                Story = "{name} has been holding meetings of their own once yours are over. The chairs are filling.",
                Subject = () => flock.Count >= gathering ? Anyone(Ordinary) : null,
                Choices =
                [
                    new()
                    {
                        Text = "Answer them before everyone (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = rival =>
                        {
                            if (Persuades())
                            {
                                Devote(5);
                                Devote(rival!, -20);
                                return ($"The chairs empty, and {rival!.Name} is left to put them away.", Tone.Good);
                            }

                            Devote(-14);
                            return ($"{rival!.Name} answers you better than you answered them. Faces are turned both ways.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Make them your steward", Funds = 800,
                        Outcome = rival =>
                        {
                            Devote(-3);
                            Devote(rival!, 28);
                            return ($"{rival!.Name} now keeps your circle instead of theirs. Some think it a poor reward for their own patience.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Let them go, and whoever follows",
                        Outcome = rival =>
                        {
                            List<Person> taken = [.. session.State.Followers.Where(person => person != rival && Ordinary(person)).OrderBy(person => person.Loyalty).Take(2)];
                            flock.Lose(rival!, $"{rival!.Name} has gone to start a circle of their own.");
                            foreach (Person person in taken)
                            {
                                flock.Lose(person, $"{person.Name} went with {rival.Name}.");
                            }

                            Devote(3);
                            return ("Those who stay are the ones who meant it.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Murmurs, ReputationLevel = 10, Title = "Murmurs at Supper",
                Story = "Someone has been adding up what they all gave to be here: houses, trades, the people who used to call.",
                Subject = () => flock.Count >= gathering ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Lay on a feast", Supplies = 15, Funds = 300,
                        Outcome = _ =>
                        {
                            Devote(8);
                            return ("Nobody adds up anything with a full plate.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Remind them what is coming (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Devote(6);
                                return ("By the end they are ashamed to have counted.", Tone.Omen);
                            }

                            Devote(-12);
                            return ("They have heard it before, and now they notice that they have.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Let them talk",
                        Outcome = _ =>
                        {
                            Devote(-7);
                            return ("The sums go round the table for a week.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.WhereTheyWent, ReputationLevel = 9, Title = "Where They Went",
                Story = "{name} has been asking after the ones who went down the stairs and did not come up.",
                Subject = () => session.State.People.Any(person => person.Gone) ? Anyone(Ordinary) : null,
                Choices =
                [
                    new()
                    {
                        Text = "Tell them the truth",
                        Chance = member => member!.Loyalty / 100,
                        Outcome = member =>
                        {
                            if (dice.Chance(member!.Loyalty / 100))
                            {
                                Devote(member, 20);
                                Cult.Essence += 4;
                                return ($"{member.Name} weeps, then asks to be considered. 4{Icon.Essence.Glyph}.", Tone.Omen);
                            }

                            Heat(10);
                            flock.Lose(member, $"{member.Name} ran in the night.");
                            return ("Somebody is telling this story somewhere.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Say they were sent ahead",
                        Outcome = member =>
                        {
                            Devote(-4);
                            Devote(member!, 14);
                            return ($"{member!.Name} is comforted. The others have heard a different story, and compare them.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Forbid the question",
                        Outcome = member =>
                        {
                            Devote(member!, -25);
                            return ($"{member!.Name} does not ask again.", Tone.Bad);
                        },
                    },
                ],
            },
                    new()
            {
                Kind = HappeningKind.OtherHalf, ReputationLevel = 3, Title = "The Other Half",
                Story = "{name} is married to somebody outside the flock, who has begun asking where the evenings and the savings go.",
                Subject = () => Anyone(person => Ordinary(person) && Partner(person) is Person spouse && Outsider(spouse)),
                Choices =
                [
                    new()
                    {
                        Text = "Ask them both to supper", Funds = 15,
                        Outcome = member =>
                        {
                            Impress(Partner(member!)!, 25);
                            Devote(member!, 8);
                            return ($"{Partner(member!)!.Name} stays for a second helping, and asks fewer questions.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Make them choose",
                        Chance = member => member!.Loyalty / 100,
                        Outcome = member =>
                        {
                            Person spouse = Partner(member!)!;
                            spouse.Opinion = Math.Max(0, spouse.Opinion - 20);
                            if (dice.Chance(member!.Loyalty / 100))
                            {
                                Devote(member, 12);
                                return ($"{member.Name} chooses you, and does not speak of it again.", Tone.Omen);
                            }

                            flock.Lose(member, $"{member.Name} chose the one at home.");
                            return ("Some vows are older than yours.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Keep out of it",
                        Outcome = member =>
                        {
                            Devote(member!, -8);
                            return ($"{member!.Name} argues late into the night, and looks it.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Vows, ReputationLevel = 5, Title = "Vows",
                Story = "{name} and the one they married ask to be wed again, properly this time, before the whole flock.",
                Subject = () => Anyone(person => Ordinary(person) && Partner(person) is Person spouse && spouse.IsFollower && flock.Free(spouse)),
                Choices =
                [
                    new()
                    {
                        Text = "Hold a wedding", Funds = 30, Supplies = 2,
                        Outcome = member =>
                        {
                            Devote(4);
                            Devote(member!, 14);
                            Devote(Partner(member!)!, 14);
                            return ($"{member!.Name} and {Partner(member)!.Name} are wed again by candlelight.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Say a few words over them",
                        Outcome = member =>
                        {
                            Devote(member!, 5);
                            Devote(Partner(member!)!, 5);
                            return ("It is short, and they hold hands through all of it.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "There is only one vow now",
                        Outcome = member =>
                        {
                            Devote(3);
                            Devote(member!, -11);
                            Devote(Partner(member!)!, -11);
                            return ("The others approve. The two of them sit apart at supper.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.CellLetter, ReputationLevel = 6, Title = "A Letter from the Cells",
                Story = "A letter from {name} comes, stamped by the jail. It asks whether anybody still thinks of them.",
                Subject = () => Anyone(person => person.IsFollower && person.JailedUntil > session.State.Minutes),
                Choices =
                [
                    new()
                    {
                        Text = "Send a parcel", Supplies = 2,
                        Outcome = member =>
                        {
                            Devote(member!, 18);
                            return ($"{member!.Name} shares it round the cell, and says who it came from.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Read it out at supper",
                        Outcome = member =>
                        {
                            Devote(3);
                            Devote(member!, 5);
                            Heat(4);
                            return ($"{member!.Name} is a martyr by dessert, and the guards read the reply.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Leave it unanswered",
                        Outcome = member =>
                        {
                            Devote(member!, -12);
                            return ("No second letter comes.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Jeered, ReputationLevel = 3, Title = "Jeered in the Street",
                Story = "{name} comes in with egg down their front. Some drunks followed them half the way home.",
                Subject = () => Anyone(person => Ordinary(person) && person.Doing is DutyKind.Beg or DutyKind.Pamphlets or DutyKind.BakeSale),
                Choices =
                [
                    new()
                    {
                        Text = "Go and have words with them (muscle)",
                        Chance = _ => Might(),
                        Outcome = member =>
                        {
                            if (Overpowers())
                            {
                                Devote(member!, 12);
                                return ("The drunks remember somewhere else they have to be.", Tone.Good);
                            }

                            Heat(7);
                            return ("It comes to shoving, and a patrol car slows to watch.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Clean them up and feed them", Supplies = 1,
                        Outcome = member =>
                        {
                            Devote(member!, 9);
                            return ($"{member!.Name} will go out again tomorrow.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Call it a blessing",
                        Outcome = member =>
                        {
                            Devote(member!, -7);
                            return ($"{member!.Name} does not feel blessed.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Complaints, ReputationLevel = 4, Title = "The Neighbors",
                Story = "The neighbors are on the step in their dressing gowns. It is about the chanting.",
                Subject = () => Cult.SanctumLevel > 0 && flock.Count > 0 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Send them home with casseroles", Supplies = 4,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Heat(-4);
                            return ("They bring the dishes back washed.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Chant more quietly",
                        Outcome = _ =>
                        {
                            Devote(-3);
                            return ("It is not the same in a whisper, and the faithful say so.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Chant louder",
                        Outcome = _ =>
                        {
                            Devote(4);
                            Sway(-2);
                            Heat(6);
                            return ("It has never sounded better. Somebody telephones.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Blackout, ReputationLevel = 5, Title = "The Lights Go Out",
                Story = "The power has failed on this street and no other. The faithful are looking at you.",
                Subject = () => Cult.SanctumLevel > 0 && flock.Count > 0 ? -1 : null,
                Choices =
                [
                    new()
                    {
                        Text = "Candles in every room", Funds = 12,
                        Outcome = _ =>
                        {
                            Devote(5);
                            return ("By candlelight it feels more like a temple than ever.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Tell them it is a sign (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Devote(7);
                                return ("They sit in the dark until morning, waiting for more.", Tone.Omen);
                            }

                            Devote(-4);
                            return ("Somebody finds the fuse box while you are still talking.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Send everybody to bed",
                        Outcome = _ => ("The lights are back by morning.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LastWill, ReputationLevel = 7, Title = "A Last Will",
                Story = "{name} has nobody to leave it to, and asks whether {cult} would take their savings now, while they can still see them put to use.",
                Subject = () => Anyone(person => Outsider(person) && person.Known && person.Role == Role.Retiree),
                Choices =
                [
                    new()
                    {
                        Text = "Take all of it",
                        Outcome = giver =>
                        {
                            int given = Scaled(dice.Range(90, 150));
                            Cult.Funds += given;
                            Heat(8);
                            Sway(-3);
                            return ($"{giver!.Name} signs over {given.AsFunds}. People are talking.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Take only a keepsake",
                        Outcome = giver =>
                        {
                            Impress(giver!, 35);
                            Sway(2);
                            return ($"{giver!.Name} presses a pocket watch into your hand, and stays to talk.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.FilmCrew, ReputationLevel = 10, Title = "Rolling",
                Story = "A film crew from the city wants a week inside {cult}, for what they call a sympathetic portrait.",
                Choices =
                [
                    new()
                    {
                        Text = "Let them film everything (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(8);
                                Encourage(10);
                                return ("The film is shown twice, and people ask where to sign.", Tone.Good);
                            }

                            Sway(-7);
                            Heat(12);
                            return ("The editing is unkind, and the music is worse.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Dress one room for them", Funds = 120,
                        Outcome = _ =>
                        {
                            Sway(3);
                            return ("They film a very tasteful room and nothing else.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Pull out their cables",
                        Outcome = _ =>
                        {
                            Devote(3);
                            Heat(5);
                            return ("The faithful enjoy it enormously.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.HarvestFair, ReputationLevel = 8, Title = "The Harvest Fair",
                Story = "The valley's harvest fair is on, and the organizers have a spare table for anyone who asks.",
                Choices =
                [
                    new()
                    {
                        Text = "Take a stall and give out bread", Funds = 300,
                        Outcome = _ =>
                        {
                            Sway(6);
                            Encourage(4);
                            return ("The bread goes in an hour, and people stay to talk.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Walk the fair and listen",
                        Outcome = _ =>
                        {
                            Sway(2);
                            return ("A few good conversations, and nobody the wiser.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Stay away",
                        Outcome = _ => ("The fair goes on without you.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LettersPage, ReputationLevel = 8, Title = "The Letters Page",
                Story = "The valley paper has given a whole column to letters about {cult}. Most of them are unkind.",
                Choices =
                [
                    new()
                    {
                        Text = "Write a reply (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(5);
                                return ("Your reply is read aloud in the bar, and not unkindly.", Tone.Good);
                            }

                            Sway(-4);
                            Heat(3);
                            return ("The reply is quoted back as proof.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Buy the space beside it", Funds = 500,
                        Outcome = _ =>
                        {
                            Sway(4);
                            return ("An advertisement sits quietly beside the complaints.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Say nothing",
                        Outcome = _ =>
                        {
                            Sway(-2);
                            return ("The letters keep coming for a week.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.HungryCaller, ReputationLevel = 6, Title = "A Meal Asked For",
                Story = "A stranger in a thin coat asks at the door whether the faithful have a meal to spare.",
                Choices =
                [
                    new()
                    {
                        Text = "Feed them and hear them out", Supplies = 3,
                        Outcome = _ =>
                        {
                            Sway(4);
                            Encourage(3);
                            return ("They eat slowly, and tell the street about it after.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Point them to the shelter",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("They thank you and go.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Shut the door",
                        Outcome = _ =>
                        {
                            Sway(-2);
                            return ("Somebody on the street saw.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Anniversary, ReputationLevel = 7, Title = "An Anniversary",
                Story = "{name}'s grandmother died a year ago tonight. They ask whether the faithful might sit up for her.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Sit up with them all night", Supplies = 2,
                        Outcome = member =>
                        {
                            Devote(member!, 20);
                            Devote(2);
                            return ($"{member!.Name} says it is the first night they have felt at home.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Give them an hour of silence",
                        Outcome = member =>
                        {
                            Devote(member!, 8);
                            return ($"{member!.Name} is grateful, and a little disappointed.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Say the rites come first",
                        Outcome = member =>
                        {
                            Devote(member!, -12);
                            return ($"{member!.Name} goes to bed without a word.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Pilgrim, ReputationLevel = 10, Title = "A Pilgrim",
                Story = "A woman with a staff has walked three days to the door, having heard that {cult} keeps a book of the dark.",
                Choices =
                [
                    new()
                    {
                        Text = "Let her read a page",
                        Outcome = _ =>
                        {
                            Cult.Essence += 6;
                            Heat(2);
                            return ($"She leaves shaken, and the page seems lighter. 6{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Ask for a donation first",
                        Outcome = _ =>
                        {
                            int gift = Scaled(dice.Range(60, 120));
                            Cult.Funds += gift;
                            Sway(-2);
                            return ($"She pays {gift.AsFunds}, and remembers it.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send her on her way",
                        Outcome = _ => ("She bows and walks back the way she came.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Holdout, ReputationLevel = 12, Title = "The Last Shop",
                Story = "Nearly every window on the main street carries the sign of {cult}. One shopkeeper still takes theirs down each morning.",
                Choices =
                [
                    new()
                    {
                        Text = "Persuade them in person (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(4);
                                return ("The sign goes up, crooked, and stays.", Tone.Good);
                            }

                            Sway(-3);
                            Heat(3);
                            return ("They call the police to complain.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Buy their lease", Funds = 2000,
                        Outcome = _ =>
                        {
                            Sway(6);
                            return ("The shop changes hands before the week is out.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Leave them be",
                        Outcome = _ => ("One bare window, and everybody knows whose.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ColdSnap, ReputationLevel = 8, Title = "A Cold Snap",
                Story = "The frost came a month early, and the faithful are sleeping in their coats.",
                Choices =
                [
                    new()
                    {
                        Text = "Buy blankets for the whole flock", Funds = 400,
                        Outcome = _ =>
                        {
                            Devote(6);
                            return ("Nobody complains of the cold again.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Share what you have", Supplies = 4,
                        Outcome = _ =>
                        {
                            Devote(3);
                            return ("The faithful pile their coats and sit close.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Tell them the dark keeps them warm",
                        Outcome = _ =>
                        {
                            Devote(-5);
                            return ("They believe you less than the thermometer.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ShortPlate, ReputationLevel = 5, Title = "The Short Plate",
                Story = "The collection plate is lighter than the count. {name} was the last to hold it.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Ask them before everyone",
                        Outcome = member =>
                        {
                            foreach (Person other in session.State.Followers)
                            {
                                Devote(other, other == member ? -15 : 3);
                            }

                            return ($"{member!.Name} says nothing, and the plate is never short again.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Forgive them quietly",
                        Outcome = member =>
                        {
                            Cult.Funds = Math.Max(0, Cult.Funds - Scaled(30));
                            Devote(member!, 12);
                            return ($"The loss is {member!.Name}'s secret and yours.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Say nothing",
                        Outcome = _ =>
                        {
                            Cult.Funds = Math.Max(0, Cult.Funds - Scaled(30));
                            return ("The plate is short again next week.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Choir, ReputationLevel = 7, Title = "A Visiting Choir",
                Story = "A choir on its way through the valley asks whether it may sing for {cult}.",
                Choices =
                [
                    new()
                    {
                        Text = "Feed them and have them sing", Funds = 200,
                        Outcome = _ =>
                        {
                            Sway(5);
                            Devote(3);
                            return ("The sound carries down the street, and doors open.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Let them sing outside",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("A handful of passers-by stop to listen.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send them on",
                        Outcome = _ => ("They sing somewhere else.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Busker, ReputationLevel = 2, Title = "A Man with a Guitar",
                Story = "A busker has set up outside and a small crowd has formed around his open case.",
                Choices =
                [
                    new()
                    {
                        Text = "Drop a coin in the case", Funds = 3,
                        Outcome = _ =>
                        {
                            Mingle(1, 8);
                            return ("He plays the cult's name into a song, badly, and the crowd laughs along.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Hand out pamphlets to the crowd",
                        Outcome = _ =>
                        {
                            int given = Math.Min(Cult.Pamphlets, 8);
                            Cult.Pamphlets -= given;
                            Encourage(given);
                            return given > 0 ? ($"{given}{Icon.Pamphlets.Glyph} go in a minute, to people with nowhere to be.", Tone.Good) : ("You have nothing to hand out, and say so loudly.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Walk on",
                        Outcome = _ => ("The tune follows you down the street.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Heatwave, ReputationLevel = 5, Title = "The Heat",
                Story = "Four days above forty. The faithful are wilting in the shade and the pavement shimmers.",
                Choices =
                [
                    new()
                    {
                        Text = "Hand out cold water in the street", Supplies = 4,
                        Outcome = _ =>
                        {
                            Devote(4);
                            Sway(2);
                            return ("Jugs of water and a line to the corner. Everybody remembers who stood there.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Open the doors to anyone who needs shade",
                        Outcome = _ =>
                        {
                            Devote(1);
                            Sway(1);
                            return ("The cool rooms fill with strangers, who sit and say nothing.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Carry on as usual",
                        Outcome = _ =>
                        {
                            Devote(-3);
                            return ("Two of the faithful faint, and the rest hold it against you.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LostHiker, ReputationLevel = 3, Title = "Off the Trail",
                Story = "{name} has walked in from the old road with a map that no longer matches anything.",
                Subject = () => Anyone(person => Outsider(person) && person.Role == Role.Drifter),
                Choices =
                [
                    new()
                    {
                        Text = "Walk them back to the road",
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Impress(person, 15);
                            }

                            return ("They wave twice from the bend.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Offer a bed and a hot meal", Supplies = 2,
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Impress(person, 35);
                            }

                            return ("They sleep like the dead and ask a great many questions over breakfast.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Point and leave",
                        Outcome = _ => ("They go the wrong way.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ChimneyFire, ReputationLevel = 6, Title = "Smoke on Elm Street",
                Story = "Smoke is pouring out of a chimney down the street, and {name} is standing in the road, shouting for a bucket.",
                Subject = () => Anyone(person => Outsider(person) && person.Role is Role.Retiree or Role.Clerk or Role.Worker),
                Choices =
                [
                    new()
                    {
                        Text = "Haul buckets with the flock (muscle)",
                        Chance = _ => Might(),
                        Outcome = person =>
                        {
                            if (Overpowers())
                            {
                                if (person is not null)
                                {
                                    Impress(person, 30);
                                }

                                Sway(5);
                                return ("The fire is out before the brigade arrives, and the whole street has seen who did it.", Tone.Good);
                            }

                            Devote(-2);
                            return ("The roof goes anyway. Your people stand in the ash, soaked and unthanked.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Call the fire brigade",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("They come with the siren on. Nobody blames you.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Watch from the corner",
                        Outcome = _ =>
                        {
                            Sway(-2);
                            return ("Somebody notices who was standing there with their hands in their pockets.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Raffle, ReputationLevel = 4, Title = "The Church Raffle",
                Story = "The church raffle is short of prizes, and the drawing is tonight.",
                Choices =
                [
                    new()
                    {
                        Text = "Donate a prize from your stores", Supplies = 3,
                        Outcome = _ =>
                        {
                            Sway(3);
                            Mingle(2, 10);
                            return ("Your name is read aloud before the winning ticket.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Buy a handful of tickets", Funds = 30,
                        Outcome = _ =>
                        {
                            if (dice.Chance(0.2))
                            {
                                int prize = Scaled(dice.Range(90, 150));
                                Cult.Funds += prize;
                                return ($"Your number comes up: {prize.AsFunds}.", Tone.Good);
                            }

                            Mingle(1, 6);
                            return ("Nothing, but the people at the next table want to talk about it.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Stay away",
                        Outcome = _ => ("The prizes are mostly casseroles.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Sleepwalker, ReputationLevel = 9, Title = "Walking in Their Sleep",
                Story = "{name} was found at the reservoir wall before dawn, barefoot, facing the water and humming.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Wake them gently",
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Devote(person, 4);
                            }

                            return ("They remember nothing, and are grateful for the blanket.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Follow them and see where they go",
                        Outcome = person =>
                        {
                            Cult.Essence += 6;
                            if (person is not null)
                            {
                                Devote(person, -4);
                            }

                            return ($"They stop at a place you did not know was there. 6{Icon.Essence.Glyph}.", Tone.Omen);
                        },
                    },
                    new()
                    {
                        Text = "Lock the doors at night",
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Devote(person, -2);
                            }

                            return ("They resent it, and still wake at the water.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.StreetTheatre, ReputationLevel = 4, Title = "Players in the Square",
                Story = "A troupe of travelling players has set up a painted cart in the square and a crowd is gathering.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay for the front row and lead the applause", Funds = 20,
                        Outcome = _ =>
                        {
                            Mingle(2, 8);
                            return ("People laugh when you laugh. By the interval half the crowd has asked your name.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Work the crowd with pamphlets",
                        Outcome = _ =>
                        {
                            int given = Math.Min(Cult.Pamphlets, 10);
                            Cult.Pamphlets -= given;
                            Encourage(given * 0.8);
                            return given > 0 ? ($"{given}{Icon.Pamphlets.Glyph} go before the second act.", Tone.Good) : ("You have nothing to hand out, and watch the second act instead.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Watch from the back",
                        Outcome = _ => ("A good play, and nobody notices you.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.BurstMain, ReputationLevel = 6, Title = "A Burst Main",
                Story = "A water main has burst on the corner and half the street is without water.",
                Choices =
                [
                    new()
                    {
                        Text = "Truck in water for the street", Funds = 150, Supplies = 2,
                        Outcome = _ =>
                        {
                            Sway(4);
                            Devote(2);
                            return ("Buckets, jugs and a long line. The whole street remembers.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Help the repair crew dig (muscle)",
                        Chance = _ => Might(),
                        Outcome = _ =>
                        {
                            if (Overpowers())
                            {
                                Sway(3);
                                return ("The pipe is mended by dusk and the crew shake every hand.", Tone.Good);
                            }

                            Devote(-2);
                            return ("You dig in the wrong place. The crew pretend not to notice.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Stay clear",
                        Outcome = _ => ("The water is back in a day.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.NewNeighbor, ReputationLevel = 3, Title = "A New Neighbor",
                Story = "{name} has moved onto the street and is carrying boxes up the steps alone.",
                Subject = () => Anyone(person => Outsider(person) && person.Role is Role.Clerk or Role.Worker or Role.Teacher),
                Choices =
                [
                    new()
                    {
                        Text = "Carry the heavy ones up",
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Impress(person, 20);
                            }

                            return ("They offer coffee, and then ask what you do.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Leave a basket on the step", Supplies = 2,
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Impress(person, 30);
                            }

                            Sway(1);
                            return ("A note comes back the next morning, in careful handwriting.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Nod and walk on",
                        Outcome = _ => ("They finish alone.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LostCat, ReputationLevel = 2, Title = "Missing: Biscuit",
                Story = "{name} has stuck a photograph of a ginger cat to every lamp post on the street.",
                Subject = () => Anyone(person => Outsider(person) && person.Role is Role.Retiree or Role.Clerk),
                Choices =
                [
                    new()
                    {
                        Text = "Search the alleys with the faithful",
                        Outcome = person =>
                        {
                            if (person is not null && dice.Chance(0.5))
                            {
                                Impress(person, 40);
                                Sway(2);
                                return ("Biscuit is in a bin, furious. The tears are real.", Tone.Good);
                            }

                            Devote(1);
                            return ("No cat, but a long evening, and the faithful talked.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Print your own posters", Funds = 10,
                        Outcome = person =>
                        {
                            if (person is not null)
                            {
                                Impress(person, 15);
                            }

                            Sway(1);
                            return ("Your name is in small print at the bottom of every one.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Leave it to them",
                        Outcome = _ => ("The posters fade in the rain.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Funeral, ReputationLevel = 7, Title = "A Funeral Passes",
                Story = "A hearse and a long line of mourners are crossing the square on foot, hats in their hands.",
                Choices =
                [
                    new()
                    {
                        Text = "Join the procession with the faithful",
                        Outcome = _ =>
                        {
                            Sway(3);
                            Devote(1);
                            return ("You walk at the back in silence. Several of the mourners remember you.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Speak at the graveside (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Mingle(3, 15);
                                return ("The family thank you in tears, and strangers ask what you believe.", Tone.Good);
                            }

                            Sway(-3);
                            return ("You speak of the dark. It is the wrong day for it.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Stand aside",
                        Outcome = _ => ("A hat is lifted to you as they pass.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Graffiti, ReputationLevel = 5, Title = "Your Mark on a Wall",
                Story = "Somebody has sprayed the symbol of {cult} on the side of the hardware store, badly.",
                Choices =
                [
                    new()
                    {
                        Text = "Scrub it off before anyone sees", Supplies = 1,
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("The shopkeeper brings you a coffee.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Paint it properly, with permission", Funds = 40,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Encourage(4);
                            Heat(1);
                            return ("It looks better than most of the town's murals.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Let it stand",
                        Outcome = _ =>
                        {
                            Heat(3);
                            Sway(-2);
                            return ("The police take a photograph. So do the neighbors.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.BakeSale, ReputationLevel = 3, Title = "The Bake Sale",
                Story = "The school's bake sale stands on the green with a table of cakes and almost no buyers.",
                Choices =
                [
                    new()
                    {
                        Text = "Buy up the lot", Funds = 30,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Encourage(3);
                            return ("The children count the coins twice. The cakes go to your followers.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Run the table for an hour (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Mingle(2, 10);
                                return ("A queue forms, and some of it stays to talk.", Tone.Good);
                            }

                            Sway(-1);
                            return ("You sell three buns and drop the tray.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Walk past",
                        Outcome = _ => ("The cakes go stale on the table.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.FlatTyre, ReputationLevel = 4, Title = "A Flat Tyre",
                Story = "A woman in a good coat stands beside a car with a flat tyre on the valley road, checking her watch.",
                Choices =
                [
                    new()
                    {
                        Text = "Change it yourselves (muscle)",
                        Chance = _ => Might(),
                        Outcome = _ =>
                        {
                            if (Overpowers())
                            {
                                Sway(2);
                                Mingle(1, 12);
                                return ("She drives off waving, and asks the garage about you the next day.", Tone.Good);
                            }

                            Sway(-1);
                            return ("The jack slips. She calls a tow after all.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Call her a tow", Funds = 20,
                        Outcome = _ =>
                        {
                            Sway(1);
                            Encourage(2);
                            return ("She takes your name. The tow takes twenty minutes.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Drive on",
                        Outcome = _ => ("She watches the car go by.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.MarchingBand, ReputationLevel = 6, Title = "The Marching Band",
                Story = "A marching band comes down the main street with a crowd walking behind it, all the way to the square.",
                Choices =
                [
                    new()
                    {
                        Text = "Fall in behind it",
                        Outcome = _ =>
                        {
                            Sway(3);
                            Devote(1);
                            return ("You march a mile with the faithful. Windows open as you pass.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Hand out pamphlets along the route", Supplies = 2,
                        Outcome = _ =>
                        {
                            Mingle(3, 8);
                            return ("Every hand takes one. A few are read.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Stand in the road and preach (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Mingle(4, 12);
                                return ("The drums falter, and the crowd turns to listen.", Tone.Good);
                            }

                            Sway(-3);
                            Heat(2);
                            return ("The drum major takes it badly. So does the sergeant.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.StuckLift, ReputationLevel = 14, Title = "Stuck Between Floors",
                Story = "A lift in a glass tower has stopped between floors with a man in a very good suit inside, and he is talking to himself.",
                Choices =
                [
                    new()
                    {
                        Text = "Talk him through it (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Mingle(3, 14);
                                Sway(3);
                                return ("He steps out calm and hands you a card. His office has a lot of floors.", Tone.Good);
                            }

                            Sway(-2);
                            return ("He tells you exactly what he thinks of you, and the whole lobby hears.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Fetch the building's engineer", Funds = 60,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Encourage(3);
                            return ("The doors open in ten minutes. He remembers who called.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Take the stairs",
                        Outcome = _ => ("The lift hums behind you, then stops humming.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Layoffs, ReputationLevel = 17, Title = "Boxes on the Pavement",
                Story = "A whole floor of a firm has been let go at once. They stand on the pavement with their desks in cardboard boxes, looking up.",
                Choices =
                [
                    new()
                    {
                        Text = "Feed them and listen", Supplies = 3,
                        Outcome = _ =>
                        {
                            Mingle(4, 12);
                            Devote(1);
                            return ("Strangers talk until dark. Some of them will not go home to an empty flat.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Offer them work with the cult (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Mingle(5, 16);
                                return ("A dozen take your pamphlet and read it standing up.", Tone.Good);
                            }

                            Sway(-3);
                            return ("They have had enough of promises for one day.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Cross the street",
                        Outcome = _ => ("Somebody sees you do it.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.WindowCleaner, ReputationLevel = 20, Title = "The Man on the Rope",
                Story = "A window cleaner hangs forty floors up, scrubbing, and shouts down to ask whether you are the people from the pamphlets.",
                Choices =
                [
                    new()
                    {
                        Text = "Shout up your best answer (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(4);
                                Mingle(3, 10);
                                return ("He tells everybody on the scaffolding. By evening the whole street has heard.", Tone.Good);
                            }

                            Sway(-2);
                            return ("The wind takes the words. He hears only the last one.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send a pamphlet up on a string", Supplies = 1,
                        Outcome = _ =>
                        {
                            Mingle(2, 8);
                            Sway(1);
                            return ("It comes down again with a thumbs up and a coffee ring on it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Wave and walk on",
                        Outcome = _ => ("He goes back to his window.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.GutterPamphlet, ReputationLevel = 2, Title = "In the Gutter",
                Story = "One of your pamphlets lies face up in a gutter, wet through, with a shoeprint across the first line.",
                Choices =
                [
                    new()
                    {
                        Text = "Pin it to the board outside the library", Supplies = 1,
                        Outcome = _ =>
                        {
                            Mingle(1, 6);
                            Sway(1);
                            return ("It is read twice before the rain takes it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Pick it up and move on",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("Somebody watches you tidy the street.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Leave it",
                        Outcome = _ => ("It floats off down the street.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Auditor, ReputationLevel = 10, Title = "The Mild Man from the Tax Office",
                Story = "A mild man with a briefcase asks, very politely, to see the cult's books. He has a lot of pencils.",
                Choices =
                [
                    new()
                    {
                        Text = "Show him everything, with tea", Funds = 80,
                        Outcome = _ =>
                        {
                            Heat(-3);
                            Sway(2);
                            return ("He finds one error, in your favor, and says so in writing.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Explain the sacraments (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(1);
                                return ("He writes \"charitable\" and leaves, a little lost.", Tone.Good);
                            }

                            Heat(4);
                            return ("He writes something longer, and takes it with him.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Say the treasurer is away",
                        Outcome = _ =>
                        {
                            Heat(2);
                            return ("He will come back on Thursday. He has a lot of Thursdays.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.ChildsQuestion, ReputationLevel = 4, Title = "A Child's Question",
                Story = "A child in a yellow raincoat stops before your banner and asks, loudly, what the picture on it is meant to be.",
                Choices =
                [
                    new()
                    {
                        Text = "Tell the truth, gently (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(3);
                                Mingle(2, 8);
                                return ("The child explains it to the whole queue at the bakery.", Tone.Good);
                            }

                            Sway(-2);
                            return ("The child cries. The parents come out of the bakery.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Say it is a very old eye",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("\"Does it see me?\" \"Not yet.\" Both of you are satisfied.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send the child to its mother",
                        Outcome = _ => ("A hand takes the small hand. Nobody thanks you.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Motorcade, ReputationLevel = 22, Title = "Black Cars",
                Story = "Three black cars stop in a line outside your door, engines running. Nobody gets out, and every window on the street has a face in it.",
                Choices =
                [
                    new()
                    {
                        Text = "Walk out and knock on the glass (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(4);
                                Mingle(5, 14);
                                return ("The window comes down two inches. Whatever is said, the cars leave and the street talks of nothing else.", Tone.Good);
                            }

                            Heat(5);
                            return ("The window stays up. You are photographed from three directions.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Send out coffee and wait", Funds = 120,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Heat(-2);
                            return ("Three cups come back empty and clean, one with a card under it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Draw the curtains",
                        Outcome = _ =>
                        {
                            Heat(2);
                            return ("They are gone by morning. You are not sure they ever left.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.LostTourist, ReputationLevel = 5, Title = "Lost in Pine Valley",
                Story = "A tourist with a folded map turns it over twice and asks you where the valley's famous sight is. There is not one.",
                Choices =
                [
                    new()
                    {
                        Text = "Walk them to the park and tell the story of the valley (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(2);
                                Mingle(2, 10);
                                return ("They leave promising to tell everybody back home about the strange, friendly little place.", Tone.Good);
                            }

                            Sway(1);
                            return ("They are polite, and look at their watch a good deal.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Sell them a hand drawn map", Funds = 0,
                        Outcome = _ =>
                        {
                            int paid = Scaled(dice.Range(8, 20));
                            Cult.Funds += paid;
                            Sway(-1);
                            return ($"They pay {paid.AsFunds} for a drawing of the church with an arrow and the word SIGHT.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Point vaguely east",
                        Outcome = _ => ("They set off east with great confidence.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.StreetBrawl, ReputationLevel = 6, Title = "Closing Time",
                Story = "Two men spill out of a bar and begin to hit each other under a streetlight. A small crowd has formed, and a phone is held up.",
                Choices =
                [
                    new()
                    {
                        Text = "Step between them (muscle)",
                        Chance = _ => Might(),
                        Outcome = _ =>
                        {
                            if (Overpowers())
                            {
                                Sway(3);
                                Mingle(1, 8);
                                return ("Both men sit down on the kerb, ashamed. The crowd claps and the phone is lowered.", Tone.Good);
                            }

                            Heat(4);
                            Sway(-1);
                            return ("You take an elbow and are in the video, in the middle of the scrum.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Call it in and keep the crowd back",
                        Outcome = _ =>
                        {
                            Heat(2);
                            Sway(1);
                            return ("The police come, and look at you a moment too long.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Watch from across the street",
                        Outcome = _ => ("It ends on its own, with one man crying.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Eviction, ReputationLevel = 8, Title = "Put Out",
                Story = "A bailiff and two men are carrying a family's sofa onto the pavement while the children hold the lamp. Rent, says the bailiff.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay what is owed", Funds = 150,
                        Outcome = _ =>
                        {
                            Sway(4);
                            Mingle(4, 14);
                            Devote(2);
                            return ("The sofa goes back up the steps. The mother says nothing, and holds your hand a long time.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Offer the family a cot at your door", Supplies = 6,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Encourage(10);
                            return ("They sleep in a row on the floor. The children ask if the lamp can stay.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Stand with them and say nothing",
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("Somebody brings a blanket. The bailiff does not look at you.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Counterfeit, ReputationLevel = 9, Title = "Funny Money",
                Story = "The grocer you pay calls you into the back, shows you a banknote under the lamp, and tells you it came from your own takings.",
                Choices =
                [
                    new()
                    {
                        Text = "Replace it and take the blame", Funds = 60,
                        Outcome = _ =>
                        {
                            Sway(2);
                            return ("He tears the note in two and tells nobody. He is yours at the counter from now on.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Find out who passed it (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Heat(-3);
                                Mingle(2, 8);
                                return ("It was a fence three streets over. Word of how you dealt with it gets round.", Tone.Good);
                            }

                            Heat(4);
                            return ("Your questions travel faster than you do.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Deny it was yours",
                        Outcome = _ =>
                        {
                            Heat(3);
                            Sway(-2);
                            return ("He nods slowly, and starts counting the till again.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.RushHour, ReputationLevel = 13, Title = "Held at the Platform",
                Story = "A signal fault has stopped every train. The platform is packed shoulder to shoulder, and a voice somewhere is beginning to shout.",
                Choices =
                [
                    new()
                    {
                        Text = "Climb a bench and speak to them (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(4);
                                Mingle(4, 12);
                                return ("A few hundred people hear you out, and ask where you will be on Sunday.", Tone.Good);
                            }

                            Sway(-1);
                            Heat(2);
                            return ("A man films you and a woman tells you to get down.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Hand out water", Supplies = 4,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Mingle(2, 8);
                            return ("The shouting stops. Somebody takes a leaflet along with the bottle.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Take the stairs and walk",
                        Outcome = _ => ("Fourteen blocks in the rain, and nobody notices you.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Cabbie, ReputationLevel = 15, Title = "The Cabbie",
                Story = "The driver's eyes find yours in the mirror. \"I know you. You were on the news.\" He turns the radio down.",
                Choices =
                [
                    new()
                    {
                        Text = "Tell him the true version (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Encourage(10);
                                Sway(2);
                                return ("He drives you the long way round to finish listening, and will not take the fare.", Tone.Good);
                            }

                            Heat(2);
                            return ("He is quiet for six blocks, and then he is on the radio to his dispatcher.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Tip him well", Funds = 40,
                        Outcome = _ =>
                        {
                            Sway(1);
                            return ("He tells every fare for a week that he once drove somebody important.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Pretend to be somebody else",
                        Outcome = _ =>
                        {
                            Heat(-1);
                            return ("He nods, unconvinced, and turns the radio back up.", Tone.Plain);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.NightCourt, ReputationLevel = 16, Title = "Night Court",
                Story = "{name}'s cousin has been picked up for something small and is up before the night magistrate. {name} stands at the back, wringing a hat.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Pay the fine", Funds = 100,
                        Outcome = member =>
                        {
                            Devote(member!, 15);
                            return ($"{member!.Name} says nothing at all, and does not need to.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Speak for the cousin (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = member =>
                        {
                            if (Persuades())
                            {
                                Devote(member!, 12);
                                Sway(2);
                                return ("The magistrate, tired, takes your word. The cousin is out by midnight.", Tone.Good);
                            }

                            Heat(3);
                            Devote(member!, -4);
                            return ("The magistrate asks, kindly, who you are. You do not have a good answer.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Leave it to the court",
                        Outcome = member =>
                        {
                            Devote(member!, -8);
                            return ($"{member!.Name} sits on the steps until the sun comes up.", Tone.Bad);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.RooftopParty, ReputationLevel = 18, Title = "Up on the Roof",
                Story = "A stranger in a very good jacket is holding a door to a party that can be heard four floors up. \"You're the one with the temple. Come tell them.\"",
                Choices =
                [
                    new()
                    {
                        Text = "Go up and speak (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(3);
                                Mingle(5, 12);
                                int gifts = Scaled(dice.Range(30, 80));
                                Cult.Funds += gifts;
                                return ($"The roof falls quiet, and a hat goes round: {gifts.AsFunds}.", Tone.Good);
                            }

                            Sway(-1);
                            return ("They are very polite, and the music is turned back up before you reach the stairs.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Send a follower with a pamphlet", Supplies = 1,
                        Outcome = _ =>
                        {
                            Mingle(2, 8);
                            return ("It is read aloud as a joke, and then as something else.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Decline",
                        Outcome = _ => ("The door closes on the noise.", Tone.Plain),
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Gala, ReputationLevel = 21, Title = "An Engraved Card",
                Story = "A card on thick paper invites the prophet to a gala for the city's donors. It says black tie, and underneath, in another hand, \"Do come.\"",
                Choices =
                [
                    new()
                    {
                        Text = "Go, and give a speech (charm)",
                        Chance = _ => Persuasion(),
                        Outcome = _ =>
                        {
                            if (Persuades())
                            {
                                Sway(4);
                                int pledged = Scaled(dice.Range(150, 300));
                                Cult.Funds += pledged;
                                Heat(-2);
                                return ($"By dessert there are pledges of {pledged.AsFunds}, and a card of your own to hand round.", Tone.Good);
                            }

                            Heat(4);
                            return ("Half the room wants your name, and the other half wants your coat.", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Send a donation instead", Funds = 200,
                        Outcome = _ =>
                        {
                            Sway(2);
                            Heat(-2);
                            return ("Your name is on page nine of the programme, in very small type.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Tear it up",
                        Outcome = _ =>
                        {
                            Sway(-1);
                            return ("The card is easy to tear. The handwriting stays with you.", Tone.Plain);
                        },
                    },
                ],
            },
        ];
        byKind = All.ToDictionary(happening => happening.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<Happening> All { get; }

    private CultState Cult => session.State.Cult;

    /// <inheritdoc />
    public Happening Get(HappeningKind kind)
        => byKind[kind];

    /// <inheritdoc />
    public int Scaled(int funds)
        => funds * reputations.Get(Cult.ReputationLevel).Worth;

    // Whom somebody is married to, if that one is still about.
    private Person? Partner(Person person)
        => person.Spouse >= 0 && !session.State.People[person.Spouse].Gone ? session.State.People[person.Spouse] : null;

    private int? Anyone(Func<Person, bool> wanted)
    {
        List<Person> found = [.. session.State.People.Where(person => !person.IsProphet && !person.Gone && wanted(person))];
        return found.Count == 0 ? null : found[dice.Range(0, found.Count - 1)].Id;
    }

    private bool Outsider(Person person)
        => !person.IsFollower && person.JailedUntil <= session.State.Minutes;

    // A follower whose going would not undo the campaign.
    private bool Ordinary(Person person)
        => person.IsFollower && person.Owns < 0 && person.Rank == Rank.Follower && flock.Free(person);

    private bool Runs(Person person, SiteKind kind)
        => person.Owns >= 0 && session.Town.Sites[person.Owns].Kind == kind;

    // Police attention means nothing to a player who has not yet met it.
    private void Heat(double amount)
    {
        if (unlocks.Has(Feature.Heat))
        {
            Cult.Heat = Math.Clamp(Cult.Heat + (amount > 0 ? amount * session.State.Wariness.Notice : amount), 0, 100);
        }
    }

    private void Devote(Person person, double amount)
        => person.Loyalty = Math.Clamp(person.Loyalty + amount, 0, 100);

    private void Devote(double amount)
    {
        foreach (Person person in session.State.Followers)
        {
            Devote(person, amount);
        }
    }

    // The whole town thinks a little better or worse of the cult.
    private void Sway(double amount)
    {
        foreach (Person person in session.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
        {
            person.Opinion = Math.Clamp(person.Opinion + amount, 0, 100);
        }
    }

    private void Encourage(double amount)
    {
        foreach (Person person in Acquaintances())
        {
            recruiting.Warm(person, amount);
        }
    }

    private void Discourage(double amount)
    {
        foreach (Person person in Acquaintances())
        {
            person.Confidence = Math.Max(0, person.Confidence - amount);
        }
    }

    private IEnumerable<Person> Acquaintances()
        => session.State.People.Where(person => person.Known && !person.IsFollower && !person.IsProphet && !person.Gone);

    // Only an investigation finds anybody: goodwill warms those already found, and the town thinks a little better of the cult.
    private void Mingle(int count, double warmth)
    {
        List<Person> found = [.. Acquaintances()];
        for (int i = 0; i < count && found.Count > 0; i++)
        {
            int picked = dice.Range(0, found.Count - 1);
            recruiting.Warm(found[picked], warmth);
            found.RemoveAt(picked);
        }

        Sway(count);
    }

    // A good turn is remembered even by a stranger, who gives no trust until they have been found out about.
    private void Impress(Person person, double amount)
    {
        person.Opinion = Math.Min(100, person.Opinion + amount);
        recruiting.Warm(person, amount);
    }

    // The strongest free hand decides how a rough errand goes.
    private bool Overpowers()
        => dice.Chance(Might());

    private double Might()
        => Math.Clamp(0.3 + (session.State.Followers.Where(flock.Free).Select(person => person.Level(Skill.Muscle)).DefaultIfEmpty(0).Max() * 0.1), 0.3, 0.85);

    private bool Persuades()
        => dice.Chance(Persuasion());

    private double Persuasion()
        => Math.Clamp(0.3 + (session.State.Prophet.Level(Skill.Charm) * 0.1), 0.3, 0.85);
}
