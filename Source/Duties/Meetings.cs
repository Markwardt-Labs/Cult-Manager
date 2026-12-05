namespace Markwardt.CultManager;

/// <summary>
/// Brings somebody being won over and whoever is at work on them together somewhere fit for it: a public place
/// for talk and presents, somewhere that serves for coffee and meals. None of it is saved but the place.
/// </summary>
internal interface IMeetings
{
    /// <summary>
    /// Takes both to their meeting place. Asked every time the work goes on, or the one met is let go.
    /// </summary>
    /// <param name="worker">Who is at work on them.</param>
    /// <param name="subject">Who is being won over, who leaves their routine for it.</param>
    /// <returns>Whether the two are there and face to face.</returns>
    bool Gather(Person worker, Person subject);

    /// <summary>
    /// Tells whether anywhere is serving what an approach needs at this hour.
    /// </summary>
    /// <param name="approach">How trust is to be won.</param>
    /// <returns>Whether somewhere is.</returns>
    bool Serves(Approach approach);

    /// <summary>
    /// Lets whoever has not been asked for since the last call get back to their day.
    /// </summary>
    void Release();
}

/// <inheritdoc />
internal sealed class Meetings : IMeetings
{
    private readonly SiteKind[] coffee = [SiteKind.Diner, SiteKind.Cafe];
    private readonly SiteKind[] meals = [SiteKind.Diner, SiteKind.BurgerBar];
    private readonly SiteKind[] afterHours = [SiteKind.Bar];
    private readonly SiteKind[] gathering = [SiteKind.Diner, SiteKind.Cafe, SiteKind.BurgerBar, SiteKind.Library, SiteKind.Bar, SiteKind.Park, SiteKind.TownSquare];
    // Off the middle of the square, where the preaching is done.
    private readonly Vector2 aside = new(-5, 1);
    private readonly Facing[] ways = [Facing.SouthWest, Facing.SouthEast, Facing.NorthWest, Facing.NorthEast];
    private readonly string occupied = "They are occupied just now.";
    private readonly string shut = "Nowhere is serving at this hour.";
    private readonly HashSet<int> held = [];
    private readonly HashSet<int> asked = [];
    private readonly IGameSession session;
    private readonly ITownLife life;
    private readonly ISpots spots;
    private readonly IFormations formations;
    private readonly IWeather weather;
    private readonly ITimetable timetable;

    /// <summary>
    /// Initializes a new instance of the <see cref="Meetings"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="life">Walking.</param>
    /// <param name="spots">Where people stand.</param>
    /// <param name="formations">Room to stand.</param>
    /// <param name="weather">The sky, which drives talk indoors.</param>
    /// <param name="timetable">When people are free to be asked.</param>
    public Meetings(IGameSession session, ITownLife life, ISpots spots, IFormations formations, IWeather weather, ITimetable timetable)
    {
        this.session = session;
        this.life = life;
        this.spots = spots;
        this.formations = formations;
        this.weather = weather;
        this.timetable = timetable;
        session.Started += () =>
        {
            held.Clear();
            asked.Clear();
        };
    }

    /// <inheritdoc />
    public bool Gather(Person worker, Person subject)
    {
        if (subject.Mission != 0)
        {
            worker.Labor.Idle = occupied;
            return false;
        }

        if (timetable.Occupied(subject, session.State.Minutes) is string busy)
        {
            worker.Labor.Idle = busy;
            return false;
        }

        if (Venue(worker, subject) is not Site venue)
        {
            worker.Labor.Idle = shut;
            return false;
        }

        worker.Labor.Idle = null;
        worker.Labor.Site = venue.Id;
        asked.Add(subject.Id);
        held.Add(subject.Id);
        subject.Engaged = true;
        Activity pastime = worker.Approach switch
        {
            Approach.Coffee => Activity.Drinking,
            Approach.Meal => Activity.Eating,
            _ => Activity.Relaxing,
        };

        if (!venue.Type.Outdoor)
        {
            bool there = Attend(worker, venue, Activity.Mission);
            if (!Attend(subject, venue, pastime) || !there)
            {
                return false;
            }
        }
        else
        {
            (Place theirs, Place mine) = Places(worker, subject, venue);
            bool there = Attend(worker, venue, mine, Activity.Mission);
            if (!Attend(subject, venue, theirs, pastime) || !there)
            {
                return false;
            }

            (worker.Facing, subject.Facing) = (mine.Facing, theirs.Facing);
        }

        // Taking turns: one speaks while the other listens.
        (worker.Partner, subject.Partner) = (subject.Id, worker.Id);
        (worker.Pose, subject.Pose) = (Pose.Talk, Pose.Talk);
        (worker.Seated, subject.Seated) = (false, false);
        return true;
    }

    /// <inheritdoc />
    public bool Serves(Approach approach)
        => Fitting(approach).Count > 0;

    /// <inheritdoc />
    public void Release()
    {
        foreach (int id in held.Except(asked).ToList())
        {
            held.Remove(id);
            Person person = session.State.People[id];
            person.Engaged = false;
            // Whoever has been taken up by something else since is left to it.
            if (person.Mission == 0 && !person.Attending && person.JailedUntil <= session.State.Minutes)
            {
                person.Goal = -1;
                person.Path.Clear();
            }
        }

        asked.Clear();
    }

    // The place already chosen while it still serves; otherwise the nearest that does.
    private Site? Venue(Person worker, Person subject)
    {
        List<Site> open = Fitting(worker.Approach);
        if (open.FirstOrDefault(site => site.Id == worker.Labor.Site) is Site chosen)
        {
            return chosen;
        }

        if (weather.Now == Sky.Rain && open.Any(site => !site.Type.Outdoor))
        {
            open.RemoveAll(site => site.Type.Outdoor);
        }

        return open
            .OrderBy(site => subject.At == site.Id && !subject.IsMoving ? 0 : subject.Position.DistanceTo(site.Type.Outdoor ? spots.Grounds(site) : site.Entrance.Center))
            .FirstOrDefault();
    }

    private List<Site> Fitting(Approach approach)
    {
        List<Site> open = Open(approach switch
        {
            Approach.Coffee => coffee,
            Approach.Meal => meals,
            _ => gathering,
        });
        return open.Count == 0 && approach is Approach.Coffee or Approach.Meal ? Open(afterHours) : open;
    }

    private List<Site> Open(SiteKind[] kinds)
    {
        int hour = (int)(session.State.Minutes % 1440 / 60);
        return [.. session.Town.Sites.Where(site => kinds.Contains(site.Kind) && site.Type.OpenAt(hour))];
    }

    private bool Attend(Person person, Site venue, Activity activity)
    {
        if (person.Goal != venue.Id)
        {
            life.Send(person, venue.Id, activity);
        }

        person.Activity = activity;
        return !person.IsMoving && person.At == venue.Id;
    }

    private bool Attend(Person person, Site venue, Place place, Activity activity)
    {
        bool there = person.Position.DistanceTo(place.Position) <= 0.2f;
        if (person.Goal != venue.Id || (!there && (!person.IsMoving || person.Path.Last().DistanceTo(place.Position) > 0.2f)))
        {
            life.Send(person, venue.Id, place, activity);
        }

        person.Activity = activity;
        return !person.IsMoving && person.At == venue.Id && person.Position.DistanceTo(place.Position) <= 0.2f;
    }

    // Where the two stand out of doors, face to face. Chosen once and kept with the work.
    private (Place Theirs, Place Mine) Places(Person worker, Person subject, Site venue)
    {
        Labor labor = worker.Labor;
        if (labor.PostSite != venue.Id)
        {
            Vector2 wanted = spots.Grounds(venue) + (venue.Kind == SiteKind.TownSquare ? aside : Vector2.Zero);
            List<Vector2> taken = spots.Taken(venue.Id, subject);
            Vector2 spot = formations.Claim(wanted, taken);
            // Whichever side of them has room.
            Facing toward = ways.FirstOrDefault(way => session.Town.Walkable(GridCell.At(spot + way.Step)) && taken.All(other => other.DistanceTo(spot + way.Step) >= 0.6f), Facing.SouthWest);
            (labor.PostSite, labor.PostX, labor.PostY, labor.PostFacing) = (venue.Id, spot.X, spot.Y, toward);
        }

        Vector2 theirs = new(labor.PostX, labor.PostY);
        Vector2 mine = theirs + labor.PostFacing.Step;
        return (new Place(theirs, labor.PostFacing), new Place(mine, (theirs - mine).ToFacing()));
    }
}
