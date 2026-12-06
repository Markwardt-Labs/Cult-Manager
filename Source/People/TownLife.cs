namespace Markwardt.CultManager;

/// <summary>
/// Moves everybody about town: their daily routines, their walking and their confinement.
/// </summary>
internal interface ITownLife
{
    /// <summary>
    /// Moves everybody on, and puts down whatever gesture they were making: whoever has them busy takes it
    /// up again each time.
    /// </summary>
    /// <param name="minutes">Game minutes that passed.</param>
    void Update(double minutes);

    /// <summary>
    /// Sends somebody to a place.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="site">Where.</param>
    /// <param name="activity">What for.</param>
    void Send(Person person, int site, Activity activity);

    /// <summary>
    /// Sends somebody to a chosen spot at a place.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="site">The place they count as being at once there.</param>
    /// <param name="spot">Where to stand and which way to face.</param>
    /// <param name="activity">What for.</param>
    void Send(Person person, int site, Place spot, Activity activity);

    /// <summary>
    /// Sends somebody to a bare spot.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="spot">Where, in fractional cells.</param>
    /// <param name="activity">What for.</param>
    void Send(Person person, Vector2 spot, Activity activity);

    /// <summary>
    /// Gets how fast somebody walks.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>Cells a real second at normal speed.</returns>
    float Pace(Person person);

    /// <summary>
    /// Walks somebody on along their way.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="seconds">Real seconds at normal speed.</param>
    void Step(Person person, float seconds);
}

/// <inheritdoc />
internal sealed class TownLife(IGameSession session, IRoutine routine, IPathFinder paths, IHoldings holdings, IGameClock clock, IWeather weather, ISpots spots, INewsFeed news) : ITownLife
{
    // Cells a real second at normal speed, so that walking looks like walking however long a day is.
    private readonly float walk = 0.9f;
    private readonly float hurry = 1.4f;
    private readonly float arm = 1.3f;
    // How many may set out on their daily round at once, and how many more for each game minute a step covers.
    private readonly int setting = 6;
    private readonly double settingPerMinute = 30;

    /// <inheritdoc />
    public void Update(double minutes)
    {
        if (minutes <= 0)
        {
            return;
        }

        GameState state = session.State;
        TownMap town = session.Town;
        float seconds = (float)(minutes / clock.Rate);
        int gathering = town.Base(state.Cult.SanctumLevel).Id;
        Sky sky = weather.Now;
        // Hours of work, opening and rest turn for many at once, and each new walk needs its way found. The rest
        // set out in the frames after, which nobody can tell, where all at once would be a stutter.
        int departures = Math.Max(setting, (int)(minutes * settingPerMinute));
        foreach (Person person in state.People)
        {
            person.Pose = Pose.None;
            person.Partner = null;
            person.Seated = false;
            bool outside = person.Outside;
            person.Outside = false;
            if (person.Gone)
            {
                continue;
            }

            if (person.JailedUntil > 0)
            {
                if (person.JailedUntil > state.Minutes)
                {
                    Confine(person);
                    continue;
                }

                person.JailedUntil = 0;
                person.Goal = -1;
                Back(person, "You are out of the cells.", "is out of the cells.");
            }

            if (person.HurtUntil > 0 && person.HurtUntil <= state.Minutes)
            {
                // One long over, as an older save may carry, is not news.
                if (person.HurtUntil > state.Minutes - minutes)
                {
                    Back(person, "You are on your feet again.", "is on their feet again.");
                }

                person.HurtUntil = 0;
            }

            if (person.Resuming)
            {
                person.Resuming = false;
                if (person.At < 0 && person.Bound is [float column, float row])
                {
                    Route(person, new Vector2(column, row));
                }
            }

            // A walk broken off, as a raid breaks one off, is not taken up again after a load.
            if (!person.IsMoving)
            {
                person.Bound = null;
            }

            if (person.Mission == 0)
            {
                if (person.HurtUntil > state.Minutes)
                {
                    int bed = town.Lodging(person, state.Cult.SanctumLevel);
                    if (person.Goal != bed)
                    {
                        Send(person, bed, Activity.Recovering);
                    }
                }
                else if (!person.IsProphet && person.Doing is null && !person.Attending && !person.Engaged && !person.Entourage)
                {
                    ScheduleStep step = routine.Next(person, town, state.Minutes, gathering, sky);
                    // Stepping out, going back in or moving to another job outside takes a walk as going elsewhere does.
                    if (step.Site == person.Goal && step.Outside == outside && (!step.Outside || step.Activity == person.Activity))
                    {
                        person.Activity = step.Activity;
                        person.Outside = step.Outside;
                    }
                    else if (departures > 0)
                    {
                        departures--;
                        if (step.Outside)
                        {
                            Send(person, step.Site, spots.Yard(person, town.Sites[step.Site], step.Activity), step.Activity);
                        }
                        else
                        {
                            Send(person, step.Site, step.Activity);
                        }

                        person.Outside = step.Outside;
                    }
                    else
                    {
                        person.Outside = outside;
                    }
                }
                else if (person.Activity is Activity.Jailed or Activity.Recovering)
                {
                    // Whoever keeps no routine needs taking out of it.
                    person.Activity = Activity.Waiting;
                }
            }

            Step(person, seconds);
        }

        PassTheTime();
        SitDown();
    }

    /// <inheritdoc />
    public void Send(Person person, int site, Activity activity)
        => Send(person, site, spots.Arrive(person, session.Town.Sites[site], activity), activity);

    /// <inheritdoc />
    public void Send(Person person, int site, Place spot, Activity activity)
    {
        person.Activity = activity;
        Route(person, spot.Position);
        Remember(person, spot.Position);
        person.Goal = site;
        person.At = person.Path.Count == 0 ? site : -1;
        person.Heading = spot.Facing;
        Turn(person);
    }

    /// <inheritdoc />
    public void Send(Person person, Vector2 spot, Activity activity)
    {
        person.Activity = activity;
        Route(person, spot);
        Remember(person, spot);
        person.Goal = -1;
        person.At = -1;
        person.Heading = null;
    }

    /// <inheritdoc />
    public float Pace(Person person)
    {
        float fuelled = (person.IsFollower || person.IsProphet) && holdings.Controls(SiteKind.GasStation) ? 1.6f : 1f;
        // Whoever keeps the prophet's company must keep up with him.
        float pace = person.Entourage ? hurry * 1.3f : person.Mission != 0 || person.Doing is not null || person.IsProphet ? hurry : walk;
        return pace * fuelled;
    }

    /// <inheritdoc />
    public void Step(Person person, float seconds)
    {
        // Somebody walking in a column is not walking on their own.
        if (person.Led)
        {
            return;
        }

        float distance = seconds * Pace(person);
        while (distance > 0f && person.Path.TryPeek(out Vector2 next))
        {
            Vector2 step = next - person.Position;
            float length = step.Length();
            if (length > 0.01f)
            {
                person.Facing = step.ToFacing();
            }

            if (length <= distance)
            {
                person.Position = next;
                distance -= length;
                person.Path.Dequeue();
                if (person.Path.Count == 0)
                {
                    person.At = person.Goal;
                    person.Bound = null;
                    Turn(person);
                }
            }
            else
            {
                person.Position += step / length * distance;
                distance = 0f;
            }
        }
    }

    // Only the cult's own are waited for, so only their return is news.
    private void Back(Person person, string yours, string theirs)
    {
        if (person.IsProphet || person.IsFollower)
        {
            news.Post(person.IsProphet ? yours : $"{person.Name} {theirs}", Tone.Good, person.Id);
        }
    }

    // Routes are not saved, and the prophet, who keeps no routine, would otherwise stop short after a load.
    private void Remember(Person person, Vector2 spot)
        => person.Bound = person.IsProphet && person.Path.Count > 0 ? [spot.X, spot.Y] : null;

    private void Turn(Person person)
    {
        if (person.Path.Count == 0 && person.Heading is Facing heading)
        {
            person.Facing = heading;
            person.Heading = null;
        }
    }

    private void Route(Person person, Vector2 to)
    {
        person.Led = false;
        List<Vector2> way = [.. paths.Find(session.Town, GridCell.At(person.Position), GridCell.At(to)).Select(cell => cell.Center)];
        // The last stretch ends on the very spot, not the middle of its cell.
        if (way.Count > 0)
        {
            way[^1] = to;
        }
        else if (person.Position.DistanceTo(to) > 0.05f)
        {
            way.Add(to);
        }

        person.Path = new Queue<Vector2>(way);
    }

    // Townsfolk with time on their hands chat face to face, and worshippers kneel.
    private void PassTheTime()
    {
        List<Person> still = [.. session.State.People.Where(person => !person.Gone && !person.IsProphet && person.Mission == 0 && person.Doing is null && !person.Engaged && !person.Entourage
            && !person.IsMoving && person.At >= 0 && person.JailedUntil <= session.State.Minutes && (person.Outside || session.Town.Sites[person.At].Type.Outdoor))];
        HashSet<int> sought = [.. session.State.People.Select(person => person.Subject)];
        foreach (Person person in still.Where(person => person.Activity is Activity.Praying or Activity.Gathering))
        {
            person.Pose = Pose.Pray;
        }

        List<Person> idle = [.. still.Where(person => person.Activity is Activity.Relaxing or Activity.Eating or Activity.Shopping && !sought.Contains(person.Id))];
        foreach (Person person in idle.Where(person => person.Partner is null))
        {
            if (idle.FirstOrDefault(other => other != person && other.Partner is null && other.At == person.At && other.Position.DistanceTo(person.Position) <= arm) is not Person other)
            {
                continue;
            }

            Pair(person, other);
            Pair(other, person);
        }

        // Whoever is left to themselves finds something to do.
        foreach (Person person in still.Where(person => person.Partner is null && person.Pose == Pose.None))
        {
            person.Pose = Pastime(person);
        }

        void Pair(Person one, Person two)
        {
            one.Partner = two.Id;
            one.Pose = Pose.Talk;
            one.Facing = (two.Position - one.Position).ToFacing();
        }
    }

    // The same person keeps to the same pastime.
    private Pose Pastime(Person person)
        => person.Activity switch
        {
            Activity.Sleeping => Pose.Sleep,
            Activity.Eating => Pose.Eat,
            Activity.Drinking => Pose.Drink,
            Activity.Studying => Pose.Read,
            Activity.Working => Pose.Work,
            // Sweeping, weeding or mending.
            Activity.Chores => (person.Id % 3) switch
            {
                0 => Pose.Sweep,
                1 => Pose.Search,
                _ => Pose.Hammer,
            },
            Activity.Shopping => person.Id % 4 == 0 ? Pose.Phone : Pose.None,
            Activity.Relaxing => (person.Id % 5) switch
            {
                0 => Pose.Read,
                1 => Pose.Phone,
                2 => Pose.Drink,
                _ => Pose.None,
            },
            _ => Pose.None,
        };

    // Anybody with nothing on hand who has stopped at a bench sits on it, one to a bench; a bench is solid, so
    // whoever else stopped there stands beside it.
    private void SitDown()
    {
        HashSet<Vector2> occupied = [];
        foreach (Person person in session.State.People)
        {
            if (person.Gone || person.IsMoving || person.Mission != 0 || person.Doing is not null || person.Engaged || person.Entourage || person.Attending
                || person.JailedUntil > session.State.Minutes || person.HurtUntil > session.State.Minutes
                || (person.At >= 0 && !session.Town.Sites[person.At].Type.Outdoor)
                || spots.Seat(person.Position) is not Vector2 seat)
            {
                continue;
            }

            if (!occupied.Add(seat))
            {
                person.Position = session.Town.Nearest(person.Position);
                continue;
            }

            person.Position = seat;
            person.Facing = Facing.SouthWest;
            person.Seated = true;
        }
    }

    private void Confine(Person person)
    {
        Site jail = session.Town.First(SiteKind.PoliceStation);
        person.Path.Clear();
        person.Led = false;
        person.At = jail.Id;
        person.Goal = jail.Id;
        person.Position = jail.Entrance.Center;
        person.Activity = Activity.Jailed;
    }
}
