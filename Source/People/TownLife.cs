namespace Markwardt.CultManager;

/// <summary>
/// Moves everybody about town: their daily routines, their walking and their confinement.
/// </summary>
internal interface ITownLife
{
    /// <summary>
    /// Moves everybody on.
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
    /// Sends somebody to a bare spot.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <param name="cell">Where.</param>
    /// <param name="activity">What for.</param>
    void Send(Person person, GridCell cell, Activity activity);
}

/// <inheritdoc />
internal sealed class TownLife(IGameSession session, IRoutine routine, IPathFinder paths, IHoldings holdings, IGameClock clock, IWeather weather) : ITownLife
{
    // Cells a real second at normal speed, so that walking looks like walking however long a day is.
    private readonly float walk = 0.9f;
    private readonly float hurry = 1.4f;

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
        float fuelled = holdings.Controls(SiteKind.GasStation) ? 1.6f : 1f;
        Sky sky = weather.Now;
        foreach (Person person in state.People)
        {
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
            }

            if (person.Mission == 0)
            {
                if (person.HurtUntil > state.Minutes)
                {
                    if (person.Goal != person.Home)
                    {
                        Send(person, person.Home, Activity.Recovering);
                    }
                }
                else if (!person.IsProphet && person.Doing is null && !person.Attending)
                {
                    ScheduleStep step = routine.Next(person, town, state.Minutes, gathering, sky);
                    if (step.Site != person.Goal)
                    {
                        Send(person, step.Site, step.Activity);
                    }
                    else
                    {
                        person.Activity = step.Activity;
                    }
                }
                else if (person.Activity is Activity.Jailed or Activity.Recovering)
                {
                    // Whoever keeps no routine needs taking out of it.
                    person.Activity = Activity.Waiting;
                }
            }

            Walk(person, seconds * (person.Mission != 0 || person.Doing is not null || person.IsProphet ? hurry : walk) * (person.IsFollower || person.IsProphet ? fuelled : 1f));
        }
    }

    /// <inheritdoc />
    public void Send(Person person, int site, Activity activity)
    {
        person.Activity = activity;
        Route(person, Spot(session.Town.Sites[site], person, activity));
        person.Goal = site;
        person.At = person.Path.Count == 0 ? site : -1;
    }

    /// <inheritdoc />
    public void Send(Person person, GridCell cell, Activity activity)
    {
        person.Activity = activity;
        Route(person, cell);
        person.Goal = -1;
        person.At = -1;
    }

    private void Route(Person person, GridCell to)
        => person.Path = new Queue<GridCell>(paths.Find(session.Town, GridCell.At(person.Position), to));

    private GridCell Spot(Site site, Person person, Activity activity)
    {
        if (site.Type.Outdoor)
        {
            Random random = new((person.Id * 7919) + site.Id);
            for (int attempt = 0; attempt < 30; attempt++)
            {
                GridCell cell = site.Origin.Offset(random.Next(site.Type.Width), random.Next(site.Type.Depth));
                if (session.Town.Walkable(cell))
                {
                    return cell;
                }
            }

            return site.Entrance;
        }

        // A patrol stands about outside rather than going in.
        if (activity == Activity.Patrolling)
        {
            GridCell beside = site.Entrance.Offset((person.Id % 5) - 2, person.Id % 2);
            return session.Town.Walkable(beside) ? beside : site.Entrance;
        }

        return site.Entrance;
    }

    private void Walk(Person person, float distance)
    {
        while (distance > 0f && person.Path.TryPeek(out GridCell next))
        {
            Vector2 step = next.Center - person.Position;
            float length = step.Length();
            if (length > 0.01f)
            {
                person.Facing = step.ToFacing();
            }

            if (length <= distance)
            {
                person.Position = next.Center;
                distance -= length;
                person.Path.Dequeue();
                if (person.Path.Count == 0)
                {
                    person.At = person.Goal;
                }
            }
            else
            {
                person.Position += step / length * distance;
                distance = 0f;
            }
        }
    }

    private void Confine(Person person)
    {
        Site jail = session.Town.First(SiteKind.PoliceStation);
        person.Path.Clear();
        person.At = jail.Id;
        person.Goal = jail.Id;
        person.Position = jail.Entrance.Center;
        person.Activity = Activity.Jailed;
    }
}
