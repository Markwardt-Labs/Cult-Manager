namespace Markwardt.CultManager;

/// <summary>
/// Does the work of every duty, a little at a time.
/// </summary>
internal interface IDutyWork
{
    /// <summary>
    /// Carries duties on.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);
}

/// <inheritdoc />
internal sealed class DutyWork(IGameSession session, IDutyCatalog catalog, IDutyRules rules, IDuties duties, ITownLife life, IFlock flock, ICrowds crowds, IRecruiting recruiting, INeeds needs, IPreaching preaching, IHoldings holdings, IUnlocks unlocks, IJournal journal, ISignals signals, IDice dice) : IDutyWork
{
    private readonly double step = 5;
    private readonly double meeting = 20;
    private readonly double shown = 15;
    private readonly double rite = 9;
    private readonly int trainingHours = 8;
    private readonly float beside = 2.5f;
    private readonly string nobody = "Nobody is about just now.";

    /// <inheritdoc />
    public void Update(double minutes)
    {
        foreach (Person person in session.State.People.Where(person => person.Doing is not null).ToList())
        {
            if (!person.IsFollower && !person.IsProphet)
            {
                duties.Stop(person);
            }
            else if (!flock.Free(person))
            {
                continue;
            }
            else if (catalog.Get(person.Doing!.Value).ForPerson)
            {
                Attend(person, minutes);
            }
            else
            {
                Toil(person, minutes);
            }
        }

        Release();
    }

    // Whoever nobody is holding rites for any longer goes home.
    private void Release()
    {
        foreach (Person person in session.State.People.Where(person => person.Attending))
        {
            if (!session.State.People.Any(worker => worker.Doing == DutyKind.Rite && worker.Subject == person.Id && flock.Free(worker)))
            {
                Dismiss(person);
            }
        }
    }

    private void Dismiss(Person subject)
    {
        if (!subject.Attending)
        {
            return;
        }

        subject.Attending = false;
        if (subject.Mission == 0)
        {
            subject.Goal = -1;
            subject.Activity = Activity.Waiting;
        }
    }

    private void Toil(Person person, double minutes)
    {
        DutyDefinition duty = catalog.Get(person.Doing!.Value);
        if (rules.Obstacle(person) is not null || Pick(person, duty) is not Site site)
        {
            return;
        }

        person.Labor.Site = site.Id;
        if (person.Goal != site.Id)
        {
            life.Send(person, site.Id, Activity.Mission);
            return;
        }

        if (person.IsMoving || person.At != site.Id)
        {
            return;
        }

        person.Activity = Activity.Mission;
        if (duty.Crowded && Listeners(duty, site) == 0)
        {
            person.Labor.Idle = nobody;
            // Look again now and then for somewhere busier.
            if (dice.Chance(minutes / 60))
            {
                person.Labor.Site = -1;
            }

            return;
        }

        person.Labor.Idle = null;
        Chatter(person, minutes);
        foreach (double hours in Steps(person, minutes))
        {
            if (!Pay(person, rules.Uses(duty.Kind), hours))
            {
                return;
            }

            foreach ((Goods good, double amount) in rules.Yields(duty.Kind, person, site.Id))
            {
                Gain(person, good, amount * hours);
            }

            Reach(person, duty, site, hours);
            session.State.Cult.Heat = Math.Min(100, session.State.Cult.Heat + (duty.Heat * hours));
            bool hour = Advance(person);
            Tell(person, hour);
            if (hour && !Hourly(person, duty, site))
            {
                return;
            }
        }
    }

    private Site? Pick(Person person, DutyDefinition duty)
    {
        IReadOnlyList<Site> places = rules.Places(duty.Kind);
        if (places.FirstOrDefault(site => site.Id == person.Post) is Site post)
        {
            return post;
        }

        Site? current = places.FirstOrDefault(site => site.Id == person.Labor.Site);
        if (current is not null)
        {
            return current;
        }

        IEnumerable<Site> nearest = places.OrderBy(site => site.Entrance.Center.DistanceSquaredTo(person.Position));
        if (!duty.Crowded)
        {
            return nearest.FirstOrDefault();
        }

        // Paper, sermons and light fingers go where the people are.
        return nearest.OrderByDescending(site => Listeners(duty, site)).FirstOrDefault();
    }

    private int Listeners(DutyDefinition duty, Site site)
        => (duty.Indoors ? crowds.Inside(site.Id) : crowds.Near(site.Id)).Count(person => !person.IsFollower && !person.IsProphet);

    private void Reach(Person person, DutyDefinition duty, Site site, double hours)
    {
        double charm = 1 + ((person.Level(Skill.Charm) - 2) * 0.1);
        switch (duty.Kind)
        {
            case DutyKind.Pamphlets:
                preaching.Preach(preaching.Audience(site.Id, 7), 10 * charm * hours);
                break;
            case DutyKind.DoorKnocking:
                preaching.Preach(crowds.Inside(site.Id), 17 * charm * hours, null, 60);
                break;
            case DutyKind.Sermon:
                {
                    double pulpit = holdings.Controls(SiteKind.Church) ? 1.5 : 1;
                    int heard = preaching.Preach(preaching.Audience(site.Id, 30), 6 * charm * pulpit * hours);
                    Gain(person, Goods.Money, 0.15 * heard * hours);
                    break;
                }

            case DutyKind.BakeSale:
                preaching.Preach(preaching.Audience(site.Id, 6), 3 * charm * hours);
                break;
            case DutyKind.NightRecruiting:
                preaching.Preach(crowds.Inside(site.Id), 12 * charm * hours, null, 60);
                break;
            default:
                break;
        }
    }

    // Counts the whole hours, which is when lessons, tallies and the law come in. False once the duty is lost.
    private bool Hourly(Person person, DutyDefinition duty, Site site)
    {
        CultState cult = session.State.Cult;
        switch (duty.Kind)
        {
            case DutyKind.Beg:
                cult.Tally(Counter.Begs);
                break;
            case DutyKind.Pamphlets:
                cult.Tally(Counter.PamphletRuns);
                break;
            case DutyKind.Shoplift or DutyKind.Pickpocket:
                cult.Tally(Counter.PettyCrimes);
                break;
            default:
                break;
        }

        Lesson(person, duty);
        // Crowds move on, so those who follow them look again.
        if (duty.Crowded)
        {
            person.Labor.Site = -1;
        }

        double risk = rules.Risk(person, site.Id);
        if (risk > 0 && dice.Chance(risk))
        {
            duties.Stop(person);
            flock.Jail(person, person.IsProphet ? 0.4 : 1.5);
            signals.Complete();
            return false;
        }

        return true;
    }

    private void Attend(Person person, double minutes)
    {
        Person subject = session.State.People[person.Subject];
        if (subject.IsFollower)
        {
            duties.Stop(person);
            signals.Complete();
        }
        else if (subject.Gone)
        {
            Finish(person, $"{subject.Name} is gone.", Tone.Bad);
        }
        else if (subject.JailedUntil <= session.State.Minutes)
        {
            if (person.Doing == DutyKind.Rite)
            {
                Rite(person, subject, minutes);
            }
            else
            {
                Befriend(person, subject, minutes);
            }
        }
    }

    private void Befriend(Person person, Person subject, double minutes)
    {
        if (Spent(person, subject))
        {
            return;
        }

        bool near = (subject.At >= 0 && person.At == subject.At && !person.IsMoving) || person.Position.DistanceTo(subject.Position) <= beside;
        // Somebody who has wandered well away from where they are headed is headed for afresh.
        if (!near && (!person.IsMoving || person.Path.Last().Center.DistanceTo(subject.Position) > 3f))
        {
            Approach(person, subject);
        }

        if (!near || rules.Obstacle(person) is not null)
        {
            return;
        }

        person.Activity = Activity.Mission;
        Chatter(person, minutes);
        foreach (double hours in Steps(person, minutes))
        {
            if (!Pay(person, rules.Uses(DutyKind.Befriend, person.Approach), hours))
            {
                return;
            }

            bool hour = Advance(person);
            if (!subject.Known)
            {
                if (person.Labor.Worked >= meeting)
                {
                    Meet(person, subject);
                    if (catalog.Get(CultManager.Approach.Coffee).Stage > session.State.Cult.Stage)
                    {
                        Finish(person, null, Tone.Good);
                        return;
                    }
                }

                continue;
            }

            Win(person, subject, hours);
            Tell(person, hour);
            if (hour)
            {
                Lesson(person, catalog.Get(DutyKind.Befriend));
            }

            if (Spent(person, subject))
            {
                return;
            }
        }
    }

    private void Win(Person person, Person subject, double hours)
    {
        ApproachDefinition way = catalog.Get(person.Approach);
        double charm = 1 + ((person.Level(Skill.Charm) - 2) * 0.1);
        double before = subject.Confidence;
        double limit = person.Approach == CultManager.Approach.Talk ? needs.Chatter(subject) : 100;
        recruiting.Warm(subject, way.Strength * charm * needs.Boost(subject, person.Approach) * hours, limit);
        person.Labor.Won += subject.Confidence - before;
        if (way.Price > 0 && !person.Labor.Treated)
        {
            person.Labor.Treated = true;
            session.State.Cult.Tally(Counter.Gifts);
        }

        if (before < recruiting.Trust && subject.Confidence >= recruiting.Trust && catalog.Get(DutyKind.Rite).Stage <= session.State.Cult.Stage && !person.Labor.Told)
        {
            person.Labor.Told = true;
            journal.Write($"{subject.Name} trusts you enough to sit through rites.", Tone.Good, subject.Id);
            signals.Complete();
        }
    }

    // Finishes the work once it can go no further.
    private bool Spent(Person person, Person subject)
    {
        if (!subject.Known)
        {
            return false;
        }

        if (recruiting.Reluctance(subject) is string reluctance && subject.Confidence >= recruiting.Doubtful)
        {
            Finish(person, $"{subject.Name} holds back. {reluctance}", Tone.Plain);
        }
        else if (subject.Confidence >= 100)
        {
            Finish(person, $"{subject.Name} trusts you completely.", Tone.Good);
        }
        else if (person.Approach == CultManager.Approach.Talk && subject.Confidence >= needs.Chatter(subject))
        {
            Finish(person, $"Talk will take {subject.Name} no further ({(int)subject.Confidence}%).", Tone.Plain);
        }
        else
        {
            return false;
        }

        return true;
    }

    private void Meet(Person person, Person subject)
    {
        GameState state = session.State;
        recruiting.Reveal(subject);
        state.Cult.Tally(Counter.Talks);
        // The first whisper lets the prophet read a whole knot of people at once.
        if (state.Cult.DarkLevel >= 1)
        {
            foreach (Person other in state.People.Where(other => !other.IsProphet && crowds.Visible(other) && other.Position.DistanceTo(subject.Position) <= 6))
            {
                recruiting.Reveal(other);
            }
        }

        signals.Show(subject, Bubble.Question);
        Lesson(person, catalog.Get(DutyKind.Befriend));
        string openness = subject.Susceptibility >= 1.2 ? "lost and looking" : subject.Susceptibility >= 1 ? "open to it" : subject.Susceptibility >= 0.7 ? "wary" : "closed off";
        string lack = needs.Read(subject) is Lack read ? $" {read.Story}" : string.Empty;
        string held = recruiting.Reluctance(subject) is string reluctance ? $" {reluctance}" : string.Empty;
        journal.Write($"{subject.Name} seems {openness}.{lack}{held}", Tone.Good, subject.Id);
        signals.Play(Cue.Success);
    }

    private void Rite(Person person, Person subject, double minutes)
    {
        if (subject.Confidence < recruiting.Trust)
        {
            Finish(person, $"{subject.Name} no longer trusts you enough for rites.", Tone.Bad);
            return;
        }

        if (recruiting.Reluctance(subject) is string reluctance)
        {
            Finish(person, $"{subject.Name} holds back. {reluctance}", Tone.Bad);
            return;
        }

        if (flock.Count >= flock.Capacity)
        {
            Finish(person, $"The rites for {subject.Name} stop: you have no room. Find a bigger home, or cast somebody out.", Tone.Bad);
            return;
        }

        // Nobody is kept waiting at the door for candles that cannot be bought.
        if (rules.Obstacle(person) is not null)
        {
            Dismiss(subject);
            return;
        }

        if (!subject.Attending && subject.Mission != 0)
        {
            return;
        }

        subject.Attending = true;
        int home = session.Town.Base(session.State.Cult.SanctumLevel).Id;
        if (person.Goal != home)
        {
            life.Send(person, home, Activity.Mission);
        }

        if (subject.Goal != home)
        {
            life.Send(subject, home, Activity.Gathering);
        }

        if (person.IsMoving || subject.IsMoving || person.At != home || subject.At != home)
        {
            return;
        }

        person.Activity = Activity.Mission;
        Chatter(person, minutes);
        foreach (double hours in Steps(person, minutes))
        {
            if (!Pay(person, rules.Uses(DutyKind.Rite), hours))
            {
                return;
            }

            bool hour = Advance(person);
            double before = subject.Brainwash;
            recruiting.Wash(subject, rite * (session.State.IsNight ? 1.25 : 1) * needs.Devotion(subject) * hours);
            // Nobody is asked to a vigil the same day they have sat through rites.
            subject.NextRitual = session.State.Minutes + 360;
            if (subject.IsFollower)
            {
                subject.Attending = false;
                duties.Stop(person);
                signals.Complete();
                return;
            }

            person.Labor.Won += subject.Brainwash - before;
            Tell(person, hour);
            if (hour)
            {
                Lesson(person, catalog.Get(DutyKind.Rite));
            }
        }
    }

    private void Finish(Person person, string? words, Tone tone)
    {
        Person subject = session.State.People[person.Subject];
        Show(person);
        if (words is not null)
        {
            journal.Write(words, tone, subject.Id);
        }

        duties.Stop(person);
        signals.Complete();
    }

    private void Approach(Person person, Person subject)
    {
        if (subject.At >= 0 && !subject.IsMoving && !session.Town.Sites[subject.At].Type.Outdoor)
        {
            life.Send(person, subject.At, Activity.Mission);
        }
        else
        {
            life.Send(person, GridCell.At(subject.Position), Activity.Mission);
        }
    }

    // Splits time that passed into steps small enough that nothing overshoots.
    private IEnumerable<double> Steps(Person person, double minutes)
    {
        person.Labor.Minutes += minutes;
        while (person.Labor.Minutes >= step && person.Doing is not null)
        {
            person.Labor.Minutes -= step;
            yield return step / 60;
        }
    }

    private bool Advance(Person person)
    {
        double before = person.Labor.Worked;
        person.Labor.Worked += step;
        return Math.Floor(person.Labor.Worked / 60) > Math.Floor(before / 60);
    }

    // What is used up is bought a whole one at a time, as it is needed.
    private bool Pay(Person person, IReadOnlyDictionary<Goods, double> uses, double hours)
    {
        CultState cult = session.State.Cult;
        foreach ((Goods good, double rate) in uses)
        {
            double need = rate * hours;
            while (person.Labor.Prepaid.GetValueOrDefault(good) < need - 0.0001)
            {
                if (rules.Obstacle(person) is not null)
                {
                    return false;
                }

                Add(good, -1);
                person.Labor.Prepaid[good] = person.Labor.Prepaid.GetValueOrDefault(good) + 1;
            }

            person.Labor.Prepaid[good] -= need;
        }

        return true;
    }

    private void Gain(Person person, Goods good, double amount)
    {
        double held = person.Labor.Gathered.GetValueOrDefault(good) + amount;
        int whole = (int)Math.Floor(held + 0.0001);
        person.Labor.Gathered[good] = held - whole;
        if (whole <= 0)
        {
            return;
        }

        Add(good, whole);
        DutyTake take = session.State.DutyTake;
        switch (good)
        {
            case Goods.Money:
                take.Money += whole;
                break;
            case Goods.Supplies:
                take.Supplies += whole;
                break;
            case Goods.Pamphlets:
                take.Pamphlets += whole;
                break;
            default:
                take.Essence += whole;
                break;
        }

        person.Labor.Unshown[good] = person.Labor.Unshown.GetValueOrDefault(good) + whole;
    }

    private void Add(Goods good, int amount)
    {
        CultState cult = session.State.Cult;
        switch (good)
        {
            case Goods.Money:
                cult.Money += amount;
                break;
            case Goods.Supplies:
                cult.Supplies += amount;
                break;
            case Goods.Pamphlets:
                cult.Pamphlets += amount;
                break;
            default:
                cult.Essence += amount;
                break;
        }
    }

    private void Lesson(Person person, DutyDefinition duty)
    {
        if ((int)(person.Labor.Worked / 60) % trainingHours == 0 && person.Labor.Worked >= 60)
        {
            flock.Train(person, duty.Skill);
        }
    }

    // The prophet, whom the player watches, tells of their gains four times as often as the rest.
    private void Tell(Person person, bool hour)
    {
        if (hour || (person.IsProphet && person.Labor.Worked % shown < step))
        {
            Show(person);
        }
    }

    // Rises over them what the last stretch of work brought.
    private void Show(Person person)
    {
        foreach ((Goods good, int amount) in person.Labor.Unshown.Where(gain => gain.Value > 0))
        {
            signals.Float(person, good == Goods.Money ? $"+${amount}" : $"+{amount} {good.ToString().ToLowerInvariant()}", Tone.Good);
            if (good == Goods.Money && person.IsProphet && unlocks.Has(Feature.Speed))
            {
                signals.Play(Cue.Coin);
            }
        }

        person.Labor.Unshown.Clear();
        int won = (int)Math.Round(person.Labor.Won);
        if (won > 0 && person.Subject >= 0)
        {
            Person subject = session.State.People[person.Subject];
            signals.Float(subject, person.Doing == DutyKind.Rite ? $"+{won} brainwashed" : $"+{won} trust", person.Doing == DutyKind.Rite ? Tone.Omen : Tone.Good);
            person.Labor.Won = 0;
        }
    }

    // Now and then somebody at work shows what they are about.
    private void Chatter(Person person, double minutes)
    {
        if (!dice.Chance(minutes / 15) || !crowds.Visible(person))
        {
            return;
        }

        signals.Show(person, person.Doing switch
        {
            DutyKind.Pamphlets => Bubble.Pamphlet,
            DutyKind.Beg or DutyKind.BakeSale or DutyKind.OddJobs => Bubble.Money,
            DutyKind.Sermon => Bubble.Exclaim,
            DutyKind.Befriend => person.Approach == CultManager.Approach.Talk ? Bubble.Question : Bubble.Heart,
            _ => Bubble.Eye,
        });
    }
}
