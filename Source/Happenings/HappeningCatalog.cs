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
}

/// <inheritdoc />
internal sealed class HappeningCatalog : IHappeningCatalog
{
    private readonly IGameSession session;
    private readonly IFlock flock;
    private readonly IRecruiting recruiting;
    private readonly IUnlocks unlocks;
    private readonly IDice dice;
    private readonly Dictionary<HappeningKind, Happening> byKind;

    /// <summary>
    /// Initializes a new instance of the <see cref="HappeningCatalog"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="flock">Followers.</param>
    /// <param name="recruiting">Winning people.</param>
    /// <param name="unlocks">What is in view.</param>
    /// <param name="dice">Chance.</param>
    public HappeningCatalog(IGameSession session, IFlock flock, IRecruiting recruiting, IUnlocks unlocks, IDice dice)
    {
        this.session = session;
        this.flock = flock;
        this.recruiting = recruiting;
        this.unlocks = unlocks;
        this.dice = dice;
        All =
        [
            new()
            {
                Kind = HappeningKind.LostWallet, Stage = 6, Title = "Lost Property",
                Story = "A fat wallet lies by the bus stop. The card inside says it belongs to {name}.",
                Subject = () => Anyone(person => Outsider(person)),
                Choices =
                [
                    new()
                    {
                        Text = "Keep the cash",
                        Outcome = owner =>
                        {
                            int found = dice.Range(40, 80);
                            Cult.Money += found;
                            Heat(3);
                            return ($"The wallet held ${found}.", Tone.Plain);
                        },
                    },
                    new()
                    {
                        Text = "Return it in person",
                        Outcome = owner =>
                        {
                            recruiting.Reveal(owner!);
                            recruiting.Warm(owner!, 30);
                            return ($"{owner!.Name} counts the notes twice, then asks your name.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.WorriedFamily, Stage = 6, Title = "A Worried Family",
                Story = "{name}'s family is at the door. They have come to take {name} home.",
                Subject = () => Anyone(Ordinary),
                Choices =
                [
                    new()
                    {
                        Text = "Let them talk it out",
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
                        Text = "Feed them and show them around", Money = 20,
                        Outcome = member =>
                        {
                            Devote(member!, 5);
                            Meet(1, 25);
                            return ("They leave reassured, and mention it to a friend.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Doubts, Stage = 6, Title = "Doubts",
                Story = "{name} has not slept. \"What if it is only the wind in the pipes?\"",
                Subject = () => Anyone(person => Ordinary(person) && person.Loyalty < 80),
                Choices =
                [
                    new()
                    {
                        Text = "Sit up with them over coffee", Money = 10,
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
                Kind = HappeningKind.RivalPreacher, Stage = 7, Title = "A Rival on the Corner",
                Story = "A preacher in a yellow raincoat has set up in the square, telling all who pass that {cult} is a swindle.",
                Choices =
                [
                    new()
                    {
                        Text = "Answer them in public (charm)",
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
                        Text = "Pay them to move along", Money = 60,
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
                Kind = HappeningKind.Misprints, Stage = 7, Title = "Misprints",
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
                            return ("25 pamphlets, more or less.", Tone.Good);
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
                                return ("15 pamphlets, handed over without a glance.", Tone.Plain);
                            }

                            recruiting.Reveal(printer);
                            recruiting.Warm(printer, 20);
                            return ($"{printer.Name} gives you 15 and lingers to chat.", Tone.Good);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.FoundersFair, Stage = 8, Title = "Founders' Day",
                Story = "The town is putting up stalls for its fair, and everyone will be there.",
                Choices =
                [
                    new()
                    {
                        Text = "Run a free coffee stall", Money = 30,
                        Outcome = _ =>
                        {
                            Meet(4, 12);
                            return ("Free coffee draws a queue, and the queue talks.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Sing and pass the hat",
                        Outcome = _ =>
                        {
                            int taken = 20 + (session.State.Prophet.Level(Skill.Charm) * 10) + dice.Range(0, 30);
                            Cult.Money += taken;
                            return ($"The hat comes back with ${taken}.", Tone.Good);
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
                Kind = HappeningKind.ChurchDrive, Stage = 8, Title = "The Church Drive",
                Story = "The church is collecting for its winter pantry. Somebody will notice who gave.",
                Choices =
                [
                    new()
                    {
                        Text = "Give generously", Supplies = 8,
                        Outcome = _ =>
                        {
                            Sway(4);
                            Heat(-6);
                            return ("Kind words are said about you from the steps.", Tone.Good);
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
                Kind = HappeningKind.Storm, Stage = 10, Title = "The Storm",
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
                        Text = "Hire it done", Money = 120,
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
                Kind = HappeningKind.Envelope, Stage = 11, Title = "An Envelope Under the Door",
                Story = "Three hundred dollars in worn notes. No letter, no name.",
                Choices =
                [
                    new()
                    {
                        Text = "Take the money",
                        Outcome = _ =>
                        {
                            Cult.Money += 300;
                            if (dice.Chance(0.35))
                            {
                                Heat(18);
                                return ("The notes were marked. The police know where they went.", Tone.Bad);
                            }

                            return ("$300, and nothing comes of it.", Tone.Good);
                        },
                    },
                    new()
                    {
                        Text = "Burn it before them all",
                        Outcome = _ =>
                        {
                            Devote(8);
                            return ("They watch the notes curl, and love you for it.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.Reporter, Stage = 12, Title = "Questions from the Paper",
                Story = "{name} is writing about {cult} and would like a word.",
                Subject = () => Anyone(person => Outsider(person) && person.Role == Role.Reporter),
                Choices =
                [
                    new()
                    {
                        Text = "Give the interview (charm)",
                        Outcome = writer =>
                        {
                            if (Persuades())
                            {
                                recruiting.Reveal(writer!);
                                recruiting.Warm(writer!, 20);
                                Sway(5);
                                return ("The piece is almost fond.", Tone.Good);
                            }

                            Heat(12);
                            return ("The headline uses the word \"compound\".", Tone.Bad);
                        },
                    },
                    new()
                    {
                        Text = "Buy the story", Money = 200,
                        Outcome = writer =>
                        {
                            recruiting.Reveal(writer!);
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
                Kind = HappeningKind.Inspector, Stage = 13, Title = "The Inspector",
                Story = "A county inspector counts the sleeping bags, then counts them again.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay the \"filing fee\"", Money = 150,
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
                Kind = HappeningKind.Detective, Stage = 16, Title = "A Reasonable Detective",
                Story = "A detective in an unmarked car offers to lose a file, for a consideration.",
                Choices =
                [
                    new()
                    {
                        Text = "Pay for the silence", Money = 400,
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
                Kind = HappeningKind.Lights, Stage = 18, Title = "Lights over the Reservoir",
                Story = "Half the town saw green lights turning slowly over the water.",
                Choices =
                [
                    new()
                    {
                        Text = "Claim them as a sign",
                        Outcome = _ =>
                        {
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
                            return ("Wet black stones, warm to hold. 10 essence.", Tone.Omen);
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
                Kind = HappeningKind.SharedDream, Stage = 19, Title = "The Same Dream",
                Story = "Seven of the faithful woke at the same minute, having walked the same drowned streets.",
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
                            return ("They wake pale. 8 essence.", Tone.Omen);
                        },
                    },
                ],
            },
            new()
            {
                Kind = HappeningKind.CandidatesEvening, Stage = 22, Title = "An Evening of Questions",
                Story = "The town hall opens its doors, and anyone may take the microphone.",
                Choices =
                [
                    new()
                    {
                        Text = "Take the microphone (charm)",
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
        ];
        byKind = All.ToDictionary(happening => happening.Kind);
    }

    /// <inheritdoc />
    public IReadOnlyList<Happening> All { get; }

    private CultState Cult => session.State.Cult;

    /// <inheritdoc />
    public Happening Get(HappeningKind kind)
        => byKind[kind];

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
            Cult.Heat = Math.Clamp(Cult.Heat + amount, 0, 100);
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

    private void Meet(int count, double warmth)
    {
        for (int i = 0; i < count; i++)
        {
            if (Anyone(person => Outsider(person) && !person.Known) is int stranger)
            {
                Person met = session.State.People[stranger];
                recruiting.Reveal(met);
                recruiting.Warm(met, warmth);
            }
        }
    }

    private bool Persuades()
        => dice.Chance(Math.Clamp(0.3 + (session.State.Prophet.Level(Skill.Charm) * 0.1), 0.3, 0.85));
}
