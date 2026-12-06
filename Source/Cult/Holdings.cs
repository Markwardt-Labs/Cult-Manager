namespace Markwardt.CultManager;

/// <summary>
/// The businesses and organizations whose heads follow the prophet, and what they do for the cult.
/// </summary>
internal interface IHoldings
{
    /// <summary>
    /// Gets the most that a bank in the cult's hands pays in a day.
    /// </summary>
    int BankLimit { get; }

    /// <summary>
    /// Gets the share of the funds held that a bank pays in a day, as one in so many.
    /// </summary>
    int BankShare { get; }

    /// <summary>
    /// Gets how much police attention the mayor's word cools.
    /// </summary>
    int Relief { get; }

    /// <summary>
    /// Gets the supplies a food drive brings in.
    /// </summary>
    int DriveSupplies { get; }

    /// <summary>
    /// Gets how many strangers the library's files reveal at a time.
    /// </summary>
    int RecordsFound { get; }

    /// <summary>
    /// Gets how much loyalty a blessing gives each follower.
    /// </summary>
    int Blessed { get; }

    /// <summary>
    /// Tells whether the cult controls a kind of place.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns>Whether it does.</returns>
    bool Controls(SiteKind kind);

    /// <summary>
    /// Describes what controlling a place gives, apart from its income.
    /// </summary>
    /// <param name="kind">The kind of place.</param>
    /// <returns>The description, or null if it gives nothing more.</returns>
    string? Gift(SiteKind kind);

    /// <summary>
    /// Gets the days that must pass before a favour can be asked again.
    /// </summary>
    /// <param name="power">The favour.</param>
    /// <returns>The days.</returns>
    int Days(PowerKind power);

    /// <summary>
    /// Gets who heads a place.
    /// </summary>
    /// <param name="site">The place.</param>
    /// <returns>The person, or null if nobody does.</returns>
    Person? Head(int site);

    /// <summary>
    /// Gets the favours the cult can ask for at all.
    /// </summary>
    /// <returns>The favours.</returns>
    IEnumerable<PowerKind> Favours();

    /// <summary>
    /// Tells why a favour cannot be asked now.
    /// </summary>
    /// <param name="power">The favour.</param>
    /// <returns>The reason, or null.</returns>
    string? Refusal(PowerKind power);

    /// <summary>
    /// Asks a favour.
    /// </summary>
    /// <param name="power">The favour.</param>
    /// <returns>Whether it was granted.</returns>
    bool Use(PowerKind power);
}

/// <inheritdoc />
internal sealed class Holdings(IGameSession session, INewsFeed news, ISignals signals) : IHoldings
{
    private readonly Dictionary<SiteKind, string> gifts = new()
    {
        [SiteKind.Diner] = "Coffee and hot meals to give away cost nothing.",
        [SiteKind.Motel] = "Spare rooms: 4 more followers.",
        [SiteKind.Convenience] = $"3{Icon.Supplies.Glyph} a day.",
        [SiteKind.GasStation] = "Fuel: your people travel much faster.",
        [SiteKind.Bar] = "Loose tongues: investigations go a quarter faster.",
        [SiteKind.Laundromat] = $"Laundered {Icon.Funds.Glyph}: {Icon.Heat.Glyph} cools 6 more a day.",
        [SiteKind.PawnShop] = "No questions: burglary and petty theft pay half as much again.",
        [SiteKind.Hardware] = "Homes and rooms cost a fifth less.",
        [SiteKind.PrintShop] = $"20{Icon.Pamphlets.Glyph} a day.",
        [SiteKind.AutoShop] = "Getaway cars: burglaries and the bank are safer.",
        [SiteKind.Nightclub] = "Open ears: trust is won faster.",
        [SiteKind.Warehouse] = "Loading dock: smuggling pays half as much again.",
        [SiteKind.Factory] = "Shift bosses: odd jobs pay a quarter more.",
        [SiteKind.Church] = "The pulpit: sermons and meetings are half as strong again, and a blessing for the faithful when you ask.",
        [SiteKind.Library] = "The records: investigations go a quarter faster, the Codex is easier to reach, and the files on a few strangers can be pulled when you ask.",
        [SiteKind.Clinic] = "House calls: heal everybody laid up.",
        [SiteKind.PostOffice] = "Opened letters: investigations go a third faster.",
        [SiteKind.PoliceStation] = $"Weapons for your fighters, jailed followers set free and less {Icon.Heat.Glyph}.",
        [SiteKind.TownHall] = "The mayor can make charges go away.",
        [SiteKind.RadioStation] = "A voice on the air for your campaigns, and a broadcast to the whole town when you ask.",
        [SiteKind.Newspaper] = "A voice in print for your campaigns, and a retraction when the police read too much.",
        [SiteKind.Cafe] = "A table that is yours: talk alone can win more trust.",
        [SiteKind.BurgerBar] = $"4{Icon.Supplies.Glyph} a day.",
        [SiteKind.Cinema] = "Slides before the picture: the town warms to you a little every day.",
        [SiteKind.Gym] = "Hard training: your fighters hit harder.",
        [SiteKind.School] = "A classroom after hours: your people learn their skills half as fast again.",
        [SiteKind.FireStation] = "The brigade's own medics: your hurt are back on their feet a third sooner.",
    };

    /// <inheritdoc />
    public int BankLimit { get; } = 50000;

    /// <inheritdoc />
    public int BankShare { get; } = 20;

    /// <inheritdoc />
    public int Relief { get; } = 40;

    /// <inheritdoc />
    public int DriveSupplies { get; } = 40;

    /// <inheritdoc />
    public int RecordsFound { get; } = 3;

    /// <inheritdoc />
    public int Blessed { get; } = 10;

    /// <inheritdoc />
    public bool Controls(SiteKind kind)
        => session.State.Controlled.Any(site => session.Town.Sites[site].Kind == kind);

    /// <inheritdoc />
    public string? Gift(SiteKind kind)
        => kind switch
        {
            SiteKind.Bank => $"Interest of {100 / BankShare}% a day, up to {BankLimit.AsFunds}.",
            SiteKind.Supermarket => $"6{Icon.Supplies.Glyph} a day, and a food drive of {DriveSupplies}{Icon.Supplies.Glyph} when you ask.",
            _ => gifts.GetValueOrDefault(kind),
        };

    /// <inheritdoc />
    public int Days(PowerKind power)
        => power switch
        {
            PowerKind.DropCharges => 3,
            PowerKind.HouseCalls => 1,
            PowerKind.Retraction => 3,
            _ => 2,
        };

    /// <inheritdoc />
    public Person? Head(int site)
        => session.State.People.FirstOrDefault(person => person.Owns == site);

    /// <inheritdoc />
    public IEnumerable<PowerKind> Favours()
        => Enum.GetValues<PowerKind>().Where(Offered);

    /// <inheritdoc />
    public string? Refusal(PowerKind power)
    {
        GameState state = session.State;
        if (!Offered(power))
        {
            return "Nobody of yours can arrange that.";
        }

        if (state.Cult.PowerReady.GetValueOrDefault(power.ToString()) > state.Minutes)
        {
            return $"Not again until day {(int)(state.Cult.PowerReady[power.ToString()] / 1440) + 1}.";
        }

        return power switch
        {
            PowerKind.ReleasePrisoners when !Jailed().Any() => "Nobody is behind bars.",
            // The chief's word holds from anywhere; an officer must be out of the cells to use theirs.
            PowerKind.ReleasePrisoners when !Controls(SiteKind.PoliceStation) && !state.Followers.Any(person => person.Role == Role.Officer && person.JailedUntil <= state.Minutes) => "Your officer is behind bars too.",
            PowerKind.DropCharges when state.Cult.Heat < 1 => "There are no charges to drop.",
            PowerKind.HouseCalls when !Hurt().Any() => "Nobody is laid up.",
            PowerKind.Retraction when state.Cult.Heat < 1 => "There is nothing to retract.",
            PowerKind.Records when !Unknown().Any() => "There is nobody left to find out about.",
            PowerKind.Blessing when !state.Followers.Any(person => person.Loyalty < 95) => "Everybody is sure already.",
            _ => null,
        };
    }

    /// <inheritdoc />
    public bool Use(PowerKind power)
    {
        if (Refusal(power) is not null)
        {
            return false;
        }

        GameState state = session.State;
        switch (power)
        {
            case PowerKind.ReleasePrisoners:
                // The chief empties the cells; an officer can only lose one set of paperwork.
                foreach (Person person in Jailed().Take(Controls(SiteKind.PoliceStation) ? int.MaxValue : 1).ToList())
                {
                    person.JailedUntil = 0;
                    person.Goal = -1;
                    news.Post($"{person.Name} walks out of the cells.", Tone.Good, person.Id);
                    signals.Show(person, Bubble.Heart);
                    signals.Float(person, "Freed", Tone.Good);
                }

                Site? station = session.Town.Sites.FirstOrDefault(site => site.Kind == SiteKind.PoliceStation);
                if (station is not null)
                {
                    signals.Show(EffectKind.Summon, station.Entrance.Center);
                }

                break;
            case PowerKind.DropCharges:
                state.Cult.Heat = Math.Max(0, state.Cult.Heat - Relief);
                news.Post("The mayor has a quiet word. Files go missing.", Tone.Good);
                Site? hall = session.Town.Sites.FirstOrDefault(site => site.Kind == SiteKind.TownHall);
                if (hall is not null)
                {
                    signals.Show(EffectKind.Smoke, hall.Entrance.Center);
                }

                signals.Show(EffectKind.Smoke, state.Prophet.Position);
                break;
            case PowerKind.Retraction:
                state.Cult.Heat = Math.Max(0, state.Cult.Heat - Relief);
                news.Post("The paper runs a retraction on page two. The police read it twice.", Tone.Good);
                Echo(SiteKind.Newspaper, EffectKind.Smoke, Bubble.Pamphlet);
                break;
            case PowerKind.Broadcast:
                foreach (Person listener in state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
                {
                    listener.Opinion = Math.Min(100, listener.Opinion + (6 * Math.Max(0.35, listener.Susceptibility)));
                }

                news.Post("The station airs your words at drive time. The town hums them all day.", Tone.Good);
                Echo(SiteKind.RadioStation, EffectKind.Whisper, Bubble.Speech);
                break;
            case PowerKind.FoodDrive:
                state.Cult.Supplies += DriveSupplies;
                foreach (Person neighbour in state.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone))
                {
                    neighbour.Opinion = Math.Min(100, neighbour.Opinion + 1);
                }

                news.Post($"The supermarket's shelves are emptied into boxes for the cult. {DriveSupplies}{Icon.Supplies.Glyph} come in.", Tone.Good);
                Echo(SiteKind.Supermarket, EffectKind.Mend, Bubble.Heart);
                break;
            case PowerKind.Records:
                foreach (Person stranger in Unknown().Take(RecordsFound).ToList())
                {
                    stranger.Known = true;
                    signals.Show(stranger, Bubble.Eye);
                }

                news.Post("The librarian slides a folder across the desk: names, addresses, habits.", Tone.Good);
                Echo(SiteKind.Library, EffectKind.Whisper, Bubble.Eye);
                break;
            case PowerKind.Blessing:
                foreach (Person follower in state.Followers)
                {
                    follower.Loyalty = Math.Min(100, follower.Loyalty + Blessed);
                    signals.Show(follower, Bubble.Heart);
                }

                news.Post("The priest lays a hand on every head. The faithful stand a little straighter.", Tone.Good);
                Echo(SiteKind.Church, EffectKind.Mend, Bubble.Heart);
                break;
            default:
                foreach (Person person in Hurt().ToList())
                {
                    person.HurtUntil = 0;
                    person.Goal = -1;
                    signals.Show(EffectKind.Mend, person.Position);
                    signals.Float(person, "Healed", Tone.Good);
                }

                news.Post("The clinic patches everybody up.", Tone.Good);
                break;
        }

        state.Cult.PowerReady[power.ToString()] = state.Minutes + (Days(power) * 1440);
        signals.Play(Cue.Success);
        return true;
    }

    private bool Offered(PowerKind power)
        => power switch
        {
            PowerKind.ReleasePrisoners => session.State.Followers.Any(person => person.Role == Role.Officer),
            // A mayor won at the ballot answers to the cult as well as one won by hand.
            PowerKind.DropCharges => Controls(SiteKind.TownHall) || session.State.Cult.ElectionWon,
            PowerKind.Retraction => Controls(SiteKind.Newspaper),
            PowerKind.Broadcast => Controls(SiteKind.RadioStation),
            PowerKind.FoodDrive => Controls(SiteKind.Supermarket),
            PowerKind.Records => Controls(SiteKind.Library),
            PowerKind.Blessing => Controls(SiteKind.Church),
            _ => Controls(SiteKind.Clinic),
        };

    private IEnumerable<Person> Unknown()
        => session.State.People.Where(person => !person.Known && !person.IsFollower && !person.IsProphet && !person.Gone);

    private IEnumerable<Person> Jailed()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes);

    private IEnumerable<Person> Hurt()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.HurtUntil > session.State.Minutes);

    private void Echo(SiteKind kind, EffectKind effect, Bubble bubble)
    {
        if (session.Town.Sites.FirstOrDefault(site => site.Kind == kind && session.State.Controlled.Contains(site.Id)) is Site place)
        {
            signals.Show(effect, place.Entrance.Center);
            if (Head(place.Id) is Person head)
            {
                signals.Show(head, bubble);
            }
        }

        signals.Show(effect, session.State.Prophet.Position);
    }
}

