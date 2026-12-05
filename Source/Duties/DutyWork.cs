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
internal sealed class DutyWork(IGameSession session, IDutyCatalog catalog, IDutyRules rules, IDuties duties, ITownLife life, IFlock flock, ICrowds crowds, IRecruiting recruiting, INeeds needs, IPreaching preaching, IHoldings holdings, IUnlocks unlocks, IJournal journal, ISignals signals, IDice dice, IDutyPosts posts, IMeetings meetings, IFormations formations, IInteriors interiors, ITimetable timetable, IReputation reputation) : IDutyWork
{
    private readonly double step = 5;
    private readonly double meeting = 20;
    private readonly double shown = 15;
    private readonly double rite = 9;
    private readonly double lead = 30;
    private readonly double quiet = 360;
    private readonly int trainingHours = 8;
    private readonly Dictionary<DutyKind, Deed> deeds = new()
    {
        [DutyKind.Beg] = Deed.Beg,
        [DutyKind.Pamphlets] = Deed.Pamphlets,
        [DutyKind.DoorKnocking] = Deed.DoorKnocking,
        [DutyKind.BakeSale] = Deed.BakeSale,
        [DutyKind.Sermon] = Deed.Sermon,
        [DutyKind.NightRecruiting] = Deed.Bar,
        [DutyKind.Shoplift] = Deed.PettyCrime,
        [DutyKind.Pickpocket] = Deed.PettyCrime,
        [DutyKind.Reagents] = Deed.Reagents,
    };

    // Talk costs nothing, so an hour of it builds no name for anybody.
    private readonly Dictionary<Approach, Deed> treats = new()
    {
        [CultManager.Approach.Coffee] = Deed.Treat,
        [CultManager.Approach.Meal] = Deed.Treat,
        [CultManager.Approach.Present] = Deed.Present,
        [CultManager.Approach.Lavish] = Deed.Lavish,
    };
    private readonly string nobody = "Nobody is about just now.";
    private readonly string shut = "It is shut at this hour.";
    private readonly string laidUp = "They are laid up.";

    /// <inheritdoc />
    public void Update(double minutes)
    {
        foreach (Person person in session.State.People.Where(person => person.Doing is not null).ToList())
        {
            // Winning people is dropped by anybody who is no longer fit to, however they came by it.
            if ((!person.IsFollower && !person.IsProphet) || (catalog.Get(person.Doing!.Value).Leader == Leader.Trusted && !rules.Trusted(person)))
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
        meetings.Release();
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

    // A follower whose walk was lost, as by a load, and who has nothing to go on to does not stand in the street.
    private void Withdraw(Person worker)
    {
        if (!worker.IsProphet && worker.At < 0 && !worker.IsMoving && !worker.Led)
        {
            worker.Outside = false;
            life.Send(worker, worker.Home, Activity.Waiting);
        }
    }

    private void Toil(Person person, double minutes)
    {
        DutyDefinition duty = catalog.Get(person.Doing!.Value);
        if (rules.Obstacle(person) is not null || Pick(person, duty) is not Site site)
        {
            Withdraw(person);
            return;
        }

        person.Labor.Site = site.Id;
        Place post = posts.Of(person, duty, site);
        // Out of doors they keep to the very spot, which somebody who was already there must still walk to.
        bool shown = duty.Outside || site.Type.Outdoor;
        if (person.Goal != site.Id || (shown && !person.IsMoving && person.At == site.Id && person.Position.DistanceTo(post.Position) > 0.2f))
        {
            life.Send(person, site.Id, post, Activity.Mission);
        }

        person.Outside = duty.Outside && !site.Type.Outdoor;
        if (person.IsMoving || person.At != site.Id)
        {
            return;
        }

        person.Activity = Activity.Mission;
        if (shown)
        {
            person.Facing = post.Facing;
        }

        bool closed = duty.WhenOpen && !Open(site);
        if (closed || (duty.Crowded && Listeners(duty, site) == 0) || (duty.Passers && !crowds.Passing(site.Id).Any()))
        {
            person.Labor.Idle = closed ? shut : nobody;
            // Look again now and then for somewhere busier.
            if (dice.Chance(minutes / 60))
            {
                person.Labor.Site = -1;
            }

            return;
        }

        person.Labor.Idle = null;
        person.Pose = duty.Pose;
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
            session.State.Cult.Heat = Math.Min(100, session.State.Cult.Heat + (duty.Heat * hours * session.State.Wariness.Notice));
            bool hour = Advance(person);
            Tell(person, hour);
            if (duty.Kind == DutyKind.Dig && person.Labor.Worked % lead < step)
            {
                Uncover(person, site);
            }

            if (hour)
            {
                Hourly(person, duty);
            }

            if (Caught(person, duty, site, hours))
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
        if (current is not null && (!duty.WhenOpen || Open(current)))
        {
            return current;
        }

        IEnumerable<Site> nearest = places.Where(site => !duty.WhenOpen || Open(site)).OrderBy(site => site.Entrance.Center.DistanceSquaredTo(person.Position));
        // Bins are worth going through where there is still somebody to learn about.
        if (duty.Kind == DutyKind.Dig)
        {
            return nearest.OrderByDescending(site => Strangers(site).Count > 0).FirstOrDefault();
        }

        if (!duty.Crowded)
        {
            return duty.Passers ? nearest.OrderByDescending(site => crowds.Passing(site.Id).Any()).FirstOrDefault() : nearest.FirstOrDefault();
        }

        // Paper, sermons and light fingers go where the people are.
        return nearest.OrderByDescending(site => Listeners(duty, site)).FirstOrDefault();
    }

    private List<Person> Strangers(Site site)
        => [.. session.State.People.Where(person => (person.Home == site.Id || person.Work == site.Id) && !person.Known && !person.IsFollower && !person.IsProphet && !person.Gone)];

    // What is thrown away tells on whoever lives or works there, whether or not they are about.
    private void Uncover(Person person, Site site)
    {
        List<Person> strangers = Strangers(site);
        if (strangers.Count > 0)
        {
            Person found = strangers[dice.Range(0, strangers.Count - 1)];
            recruiting.Reveal(found);
            signals.Float(person, $"Learned of {found.Name}", Tone.Good);
            journal.Write($"From the bins: {Impression(found)}", Tone.Good, found.Id);
        }

        // They move on only where there is somewhere to go, or they would wander for ever once all are known.
        if (strangers.Count <= 1 && rules.Places(DutyKind.Dig).Any(other => other != site && Strangers(other).Count > 0))
        {
            person.Labor.Site = -1;
        }
    }

    private string Impression(Person subject)
    {
        string openness = subject.Susceptibility >= 1.2 ? "lost and looking" : subject.Susceptibility >= 1 ? "open to it" : subject.Susceptibility >= 0.7 ? "wary" : "closed off";
        string lack = needs.Read(subject) is Lack read ? $" {read.Story}" : string.Empty;
        string held = recruiting.Reluctance(subject) is string reluctance ? $" {reluctance}" : string.Empty;
        return $"{subject.Name} seems {openness}.{lack}{held}";
    }

    private bool Open(Site site)
        => site.Type.OpenAt(session.State.Clock / 60);

    private int Listeners(DutyDefinition duty, Site site)
        => (duty.Indoors ? crowds.Inside(site.Id) : crowds.Near(site.Id)).Count(person => !person.IsFollower && !person.IsProphet && person.Activity != Activity.Sleeping);

    private void Reach(Person person, DutyDefinition duty, Site site, double hours)
    {
        double charm = 1 + ((person.Level(Skill.Charm) - 2) * 0.1);
        // A follower's paper and baking get the cult noticed, but win nobody's trust.
        double? kept = rules.Trusted(person) ? null : 0;
        switch (duty.Kind)
        {
            case DutyKind.Pamphlets:
                preaching.Preach(preaching.Audience(site.Id, 7), 10 * charm * hours, null, kept);
                break;
            case DutyKind.DoorKnocking:
                preaching.Preach(crowds.Inside(site.Id).Where(resident => resident.Activity != Activity.Sleeping), 17 * charm * hours, null, 60);
                break;
            case DutyKind.Sermon:
                {
                    double pulpit = holdings.Controls(SiteKind.Church) ? 1.5 : 1;
                    int heard = preaching.Preach(preaching.Audience(site.Id, 30), 6 * charm * pulpit * hours);
                    Gain(person, Goods.Money, 0.15 * heard * hours);
                    break;
                }

            case DutyKind.BakeSale:
                preaching.Preach(preaching.Audience(site.Id, 6), 3 * charm * hours, null, kept);
                break;
            case DutyKind.NightRecruiting:
                preaching.Preach(crowds.Inside(site.Id), 12 * charm * hours, null, 80);
                break;
            default:
                break;
        }
    }

    // Counts the whole hours, which is when lessons and tallies come in.
    private void Hourly(Person person, DutyDefinition duty)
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

        if (deeds.TryGetValue(duty.Kind, out Deed deed))
        {
            reputation.Earn(deed, person);
        }

        Lesson(person, duty);
        // Crowds move on, so those who follow them look again.
        if (duty.Crowded)
        {
            person.Labor.Site = -1;
        }
    }

    // The law is chanced a step at a time, so that calling a thief off before the hour is up saves them nothing.
    private bool Caught(Person person, DutyDefinition duty, Site site, double hours)
    {
        double risk = rules.Risk(person, site.Id) * hours;
        if (risk <= 0 || !dice.Chance(risk))
        {
            return false;
        }

        // Whoever was on their rounds goes back to them once out, but not to the same crime.
        if (person.Fallback == duty.Kind)
        {
            person.Fallback = DutyKind.Beg;
        }

        duties.Conclude(person);
        flock.Jail(person, person.IsProphet ? 0.4 : 1.5);
        signals.Complete();
        return true;
    }

    private void Attend(Person person, double minutes)
    {
        Person subject = session.State.People[person.Subject];
        if (subject.IsFollower)
        {
            Done(person);
        }
        else if (subject.Gone)
        {
            Finish(person, $"{subject.Name} is gone.", Tone.Bad);
        }
        else if (subject.HurtUntil > session.State.Minutes)
        {
            // Nobody is dragged from their sickbed.
            person.Labor.Idle = laidUp;
            Dismiss(subject);
            Withdraw(person);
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

        // Nobody is asked out to what cannot be paid for.
        if (rules.Obstacle(person) is not null)
        {
            Stall(person, $"The treats for {subject.Name}");
            Withdraw(person);
            return;
        }

        if (!meetings.Gather(person, subject))
        {
            // With a reason given there is nothing to walk to; without one they are on their way.
            if (person.Labor.Idle is not null)
            {
                Withdraw(person);
            }

            return;
        }

        person.Activity = Activity.Mission;
        Share(person, subject);
        Converse(person, subject, minutes);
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
                    if (catalog.Get(CultManager.Approach.Coffee).ReputationLevel > session.State.Cult.ReputationLevel)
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
                if (treats.TryGetValue(person.Approach, out Deed deed))
                {
                    reputation.Earn(deed, person);
                }

                Lesson(person, catalog.Get(DutyKind.Befriend));
            }

            if (Spent(person, subject))
            {
                return;
            }
        }
    }

    // Talk takes turns with whatever has been brought, a couple of game minutes each.
    private void Share(Person person, Person subject)
    {
        if ((int)(session.State.Minutes / 2) % 2 != 0)
        {
            return;
        }

        switch (person.Approach)
        {
            case CultManager.Approach.Coffee:
                (person.Pose, subject.Pose) = (Pose.Drink, Pose.Drink);
                break;
            case CultManager.Approach.Meal:
                (person.Pose, subject.Pose) = (Pose.Eat, Pose.Eat);
                break;
            case CultManager.Approach.Present or CultManager.Approach.Lavish:
                person.Pose = Pose.Offer;
                break;
            default:
                break;
        }
    }

    // Said, or whoever is at it would stand idle with nothing to show why.
    private void Stall(Person person, string what)
    {
        // Those on their rounds find something else to do by themselves, and closing time passes by itself.
        double now = session.State.Minutes;
        bool said = person.Labor.Stalled is double when && now - when < quiet;
        if (!person.Rounds && !said && person.Doing is DutyKind kind && rules.Short(kind, person.Approach) is string lack)
        {
            person.Labor.Stalled = now;
            journal.Write($"{what} are held up. {lack}", Tone.Bad, person.Subject);
            signals.Complete();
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
        else if (subject.Confidence >= recruiting.Trust)
        {
            string rites = catalog.Get(DutyKind.Rite).ReputationLevel <= session.State.Cult.ReputationLevel ? " and will sit through rites" : string.Empty;
            Finish(person, $"{subject.Name} trusts you completely{rites}.", Tone.Good);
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
        reputation.Earn(Deed.Introduction, person);
        // The first whisper lets the prophet read a whole knot of people at once.
        if (state.Cult.DarkLevel >= 1)
        {
            // Under a roof nobody is in view, so those beside them are whoever else is in the building.
            IEnumerable<Person> within = crowds.Visible(subject) || subject.At < 0 ? [] : crowds.Inside(subject.At);
            foreach (Person other in state.People.Where(other => crowds.Visible(other) && other.Position.DistanceTo(subject.Position) <= 6).Concat(within).Where(other => !other.IsProphet))
            {
                recruiting.Reveal(other);
            }
        }

        signals.Show(subject, Bubble.Question);
        Lesson(person, catalog.Get(DutyKind.Befriend));
        journal.Write(Impression(subject), Tone.Good, subject.Id);
        signals.Play(Cue.Success);
    }

    private void Rite(Person person, Person subject, double minutes)
    {
        if (subject.Confidence < recruiting.Trust)
        {
            Finish(person, $"{subject.Name} does not trust you completely, so the rites stop.", Tone.Bad);
            return;
        }

        if (recruiting.Reluctance(subject) is string reluctance)
        {
            Finish(person, $"{subject.Name} holds back. {reluctance}", Tone.Bad);
            return;
        }

        if (flock.Count >= flock.Capacity)
        {
            Finish(person, $"The rites for {subject.Name} stop: you have no room. {flock.Remedy}", Tone.Bad);
            return;
        }

        // Nobody is kept waiting at the door for candles that cannot be bought.
        if (rules.Obstacle(person) is not null)
        {
            Stall(person, $"The rites for {subject.Name}");
            Dismiss(subject);
            Withdraw(person);
            return;
        }

        if (!subject.Attending)
        {
            // Nobody is fetched from their bed or their work.
            person.Labor.Idle = timetable.Occupied(subject, session.State.Minutes);
            if (subject.Mission != 0 || person.Labor.Idle is not null)
            {
                Withdraw(person);
                return;
            }
        }

        person.Labor.Idle = null;
        subject.Attending = true;
        int home = session.Town.Base(session.State.Cult.SanctumLevel).Id;
        if (subject.Goal != home)
        {
            life.Send(subject, home, Activity.Gathering);
        }

        // Out of doors the one holding the rites stands before them, and goes there once they have arrived.
        bool open = session.Town.Sites[home].Type.Outdoor;
        if (person.Goal != home)
        {
            life.Send(person, home, Activity.Mission);
        }

        if (person.IsMoving || subject.IsMoving || person.At != home || subject.At != home)
        {
            return;
        }

        if (open)
        {
            Vector2 before = formations.Claim(subject.Position + Facing.SouthWest.Step, [subject.Position]);
            if (person.Position.DistanceTo(before) > 0.2f)
            {
                life.Send(person, home, new Place(before, (subject.Position - before).ToFacing()), Activity.Mission);
                return;
            }

            person.Facing = (subject.Position - person.Position).ToFacing();
            subject.Facing = (person.Position - subject.Position).ToFacing();
        }

        person.Activity = Activity.Mission;
        (person.Partner, subject.Partner) = (subject.Id, person.Id);
        person.Pose = Pose.Cheer;
        subject.Pose = Pose.Pray;
        (person.Seated, subject.Seated) = (false, false);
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
                Done(person);
                return;
            }

            person.Labor.Won += subject.Brainwash - before;
            Tell(person, hour);
            if (hour)
            {
                reputation.Earn(Deed.Rite, person);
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

        Done(person);
    }

    // Whoever is working down the list goes on by themselves, so there is nothing to call the player back for.
    private void Done(Person person)
    {
        duties.Conclude(person);
        if (!person.Rounds)
        {
            signals.Complete();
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
                // The last scrap of one is used up before another is bought, so that having none is plain to the rules.
                need -= person.Labor.Prepaid.GetValueOrDefault(good);
                person.Labor.Prepaid[good] = 0;
                if (rules.Obstacle(person) is not null)
                {
                    return false;
                }

                Add(good, -1);
                person.Labor.Prepaid[good] = 1;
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
        // Money given in the street comes in only when somebody walks up and hands it over.
        if (good == Goods.Money && catalog.Get(person.Doing!.Value).ByHand && crowds.Visible(person))
        {
            person.Labor.Pledged += Math.Max(0, whole);
            return;
        }

        if (good == Goods.Money)
        {
            // Out of sight, there is nobody to wait for.
            whole += person.Labor.Pledged;
            person.Labor.Pledged = 0;
        }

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

    // The two take turns, and the one spoken to shows how they are taking it.
    private void Converse(Person person, Person subject, double minutes)
    {
        if (!dice.Chance(minutes / 6))
        {
            return;
        }

        bool speaking = (int)(person.Labor.Worked / step) % 2 == 0;
        Person shown = speaking ? person : subject;
        if (!crowds.Visible(shown) && interiors.Containing(shown) < 0)
        {
            return;
        }

        Bubble bubble = speaking ? (person.Approach == CultManager.Approach.Talk ? Bubble.Speech : Bubble.Heart)
            : subject.Confidence >= recruiting.Fondness ? Bubble.Heart
            : !subject.Known ? Bubble.Question
            : subject.Susceptibility < 0.7 ? Bubble.Anger
            : Bubble.Speech;
        signals.Show(shown, bubble);
    }

    // Now and then somebody at work shows what they are about.
    private void Chatter(Person person, double minutes)
    {
        // Where others come up to them, the bubbles are those of whoever comes, or of the talk itself.
        if (person.Doing is DutyKind.Beg or DutyKind.BakeSale or DutyKind.Pamphlets or DutyKind.DoorKnocking or DutyKind.Befriend
            || !dice.Chance(minutes / 15) || !crowds.Visible(person))
        {
            return;
        }

        signals.Show(person, person.Doing switch
        {
            DutyKind.OddJobs => Bubble.Money,
            DutyKind.Sermon => Bubble.Exclaim,
            _ => Bubble.Eye,
        });
    }
}
