namespace Markwardt.CultManager;

/// <summary>
/// Fights the skirmishes between the faithful and the police.
/// </summary>
internal interface IBattlefield
{
    /// <summary>
    /// Raised when a fight is over, with whether the cult won.
    /// </summary>
    event Action<Skirmish, bool>? Ended;

    /// <summary>
    /// Raised when a fight begins.
    /// </summary>
    event Action<Skirmish>? Began;

    /// <summary>
    /// Gets the fight under way, or null.
    /// </summary>
    Skirmish? Current { get; }

    /// <summary>
    /// Gets the real seconds left before the law arrives in numbers and the fight is lost, or 0 without one.
    /// </summary>
    double Remaining { get; }

    /// <summary>
    /// Gets whether every officer still standing is frozen with dread, so that another casting would be wasted.
    /// </summary>
    bool Frozen { get; }

    /// <summary>
    /// Gets where one of the cult's fighters stands when a fight begins.
    /// </summary>
    /// <param name="site">Where the fight is.</param>
    /// <param name="index">Which of them, from 0.</param>
    /// <returns>The spot, in fractional cells.</returns>
    Vector2 Line(int site, int index);

    /// <summary>
    /// Starts a fight.
    /// </summary>
    /// <param name="mission">The mission behind it, or 0.</param>
    /// <param name="site">Where.</param>
    /// <param name="members">The cult members taking part.</param>
    /// <param name="officers">How many officers answer.</param>
    /// <param name="riot">How many riot police join them.</param>
    /// <param name="cause">Who is fought.</param>
    /// <param name="subject">The rival fought, or -1.</param>
    void Start(int mission, int site, IReadOnlyList<int> members, int officers, int riot, SkirmishCause cause = SkirmishCause.Police, int subject = -1);

    /// <summary>
    /// Fights on.
    /// </summary>
    /// <param name="seconds">Seconds of fighting.</param>
    void Update(double seconds);

    /// <summary>
    /// Harms the sturdiest officer standing.
    /// </summary>
    /// <param name="damage">The harm.</param>
    /// <returns>Where it struck, or null if there is no fight.</returns>
    Vector2? Strike(double damage);

    /// <summary>
    /// Freezes every officer in fear.
    /// </summary>
    /// <param name="seconds">For how long.</param>
    void Terrify(double seconds);

    /// <summary>
    /// Heals every cult fighter, raising the fallen.
    /// </summary>
    /// <param name="health">The health restored.</param>
    void Mend(double health);

    /// <summary>
    /// Calls a shade to fight for the cult.
    /// </summary>
    void Summon();
}

/// <inheritdoc />
internal sealed class Battlefield(IGameSession session, IFlock flock, INewsFeed news, ISignals signals, IDice dice, IWardrobe wardrobe, IPathFinder paths) : IBattlefield
{
    private readonly float reach = 1.3f;
    private readonly float pace = 2.4f;
    private readonly float room = 0.8f;
    private readonly double limit = 150;
    // How often a straight line is tried for anything solid, in cells.
    private readonly float stride = 0.2f;

    /// <inheritdoc />
    public event Action<Skirmish, bool>? Ended;

    /// <inheritdoc />
    public event Action<Skirmish>? Began;

    /// <inheritdoc />
    public Skirmish? Current => session.State.Skirmishes.Count > 0 ? session.State.Skirmishes[0] : null;

    /// <inheritdoc />
    public double Remaining => Current is Skirmish skirmish ? Math.Max(0, limit - skirmish.Elapsed) : 0;

    /// <inheritdoc />
    public bool Frozen => Current is Skirmish skirmish && skirmish.Fighters.Any(fighter => fighter.Police && !fighter.Down)
        && skirmish.Fighters.Where(fighter => fighter.Police && !fighter.Down).All(fighter => fighter.Stunned > 0);

    /// <inheritdoc />
    public Vector2 Line(int site, int index)
    {
        TownMap town = session.Town;
        Vector2 spot = town.Sites[site].Entrance.Center + new Vector2(((index % 7) - 3) * 1.1f, 6f + (index / 7));
        // A place in the line that falls inside a neighbour's walls steps down out of them, or nobody could get there.
        for (int step = 0; step < 8 && !town.Walkable(GridCell.At(spot)); step++)
        {
            spot += Vector2.Down;
        }

        return town.Nearest(spot);
    }

    /// <inheritdoc />
    public void Start(int mission, int site, IReadOnlyList<int> members, int officers, int riot, SkirmishCause cause = SkirmishCause.Police, int subject = -1)
    {
        Site place = session.Town.Sites[site];
        Vector2 front = place.Entrance.Center;
        Skirmish skirmish = new() { Mission = mission, Site = site, Cause = cause, Subject = subject };
        for (int i = 0; i < members.Count; i++)
        {
            skirmish.Fighters.Add(Faithful(session.State.People[members[i]], Line(site, i)));
        }

        // Fear that has done its work is paid for, however soon it is taken off the air.
        session.State.Cult.CampaignOwed |= session.State.Cult.Campaign == Campaign.Fear;
        for (int i = 0; i < officers + riot; i++)
        {
            bool armoured = i >= officers;
            double weaken = session.State.Cult.Campaign == Campaign.Fear ? 0.8 : 1;
            skirmish.Fighters.Add(new Fighter
            {
                Police = true,
                Look = armoured && cause == SkirmishCause.Police ? 21 : wardrobe.Foe(cause, subject, i),
                Health = armoured ? 95 : 55,
                MaxHealth = armoured ? 95 : 55,
                Power = (armoured ? 10 : 7) * weaken,
                Position = session.Town.Nearest(front + new Vector2(((i % 6) - 2.5f) * 1.2f, i / 6)),
                Facing = Facing.SouthWest,
            });
        }

        session.State.Skirmishes.Add(skirmish);
        signals.Play(Cue.Siren);
        news.Post(cause == SkirmishCause.Police ? $"A fight breaks out at {place.Name}!" : $"The faithful meet {skirmish.Foes} at {place.Name}!", Tone.Bad, site: place.Id);
        signals.Alarm();
        Began?.Invoke(skirmish);
    }

    /// <inheritdoc />
    public void Update(double seconds)
    {
        if (Current is not Skirmish skirmish || seconds <= 0)
        {
            return;
        }

        skirmish.Elapsed += seconds;
        foreach (Fighter fighter in skirmish.Fighters)
        {
            Act(skirmish, fighter, seconds);
        }

        Spread(skirmish);

        bool policeStanding = skirmish.Fighters.Any(fighter => fighter.Police && !fighter.Down);
        bool cultStanding = skirmish.Fighters.Any(fighter => !fighter.Police && !fighter.Down);
        if (!policeStanding)
        {
            Finish(skirmish, true);
        }
        else if (!cultStanding || skirmish.Elapsed >= limit)
        {
            Finish(skirmish, false, cultStanding);
        }
    }

    /// <inheritdoc />
    public Vector2? Strike(double damage)
    {
        Fighter? target = Current?.Fighters.Where(fighter => fighter.Police && !fighter.Down).MaxBy(fighter => fighter.Health);
        if (target is null)
        {
            return null;
        }

        target.Health -= damage;
        return target.Position;
    }

    /// <inheritdoc />
    public void Terrify(double seconds)
    {
        foreach (Fighter fighter in Current?.Fighters.Where(fighter => fighter.Police && !fighter.Down) ?? [])
        {
            fighter.Stunned = seconds;
            signals.Show(EffectKind.Dread, fighter.Position);
        }
    }

    /// <inheritdoc />
    public void Mend(double health)
    {
        foreach (Fighter fighter in Current?.Fighters.Where(fighter => !fighter.Police) ?? [])
        {
            fighter.Health = Math.Min(fighter.MaxHealth, Math.Max(0, fighter.Health) + health);
            signals.Show(EffectKind.Mend, fighter.Position);
        }
    }

    /// <inheritdoc />
    public void Summon()
    {
        if (Current is not Skirmish skirmish)
        {
            return;
        }

        Vector2 spot = session.Town.Nearest(session.Town.Sites[skirmish.Site].Entrance.Center + new Vector2((float)(dice.Roll() * 4) - 2, 3));
        skirmish.Fighters.Add(new Fighter { Look = 22, Health = 100, MaxHealth = 100, Power = 13, Position = spot, Facing = Facing.NorthEast });
        signals.Show(EffectKind.Summon, spot);
    }

    // Nobody fights from the same spot as another: those crowding in are eased apart.
    private void Spread(Skirmish skirmish)
    {
        List<Fighter> standing = [.. skirmish.Fighters.Where(fighter => !fighter.Down)];
        for (int i = 0; i < standing.Count; i++)
        {
            for (int j = i + 1; j < standing.Count; j++)
            {
                Vector2 between = standing[j].Position - standing[i].Position;
                float length = between.Length();
                if (length >= room)
                {
                    continue;
                }

                // Two on the very same spot part along a line of their own.
                Vector2 push = (length > 0.01f ? between / length : Vector2.FromAngle(j)) * ((room - length) / 2);
                Shove(standing[i], -push);
                Shove(standing[j], push);
            }
        }
    }

    private void Shove(Fighter fighter, Vector2 push)
    {
        if (session.Town.Walkable(GridCell.At(fighter.Position + push)))
        {
            fighter.Position += push;
        }
    }

    private Fighter Faithful(Person person, Vector2 position)
    {
        CultState cult = session.State.Cult;
        double rank = 1 + ((int)person.Rank * 0.35);
        double health = person.IsProphet ? 100 + (cult.DarkLevel * 25) : (35 + (person.Level(Skill.Muscle) * 10)) * rank;
        double power = person.IsProphet ? 8 + (cult.DarkLevel * 2.5) : (3 + (person.Level(Skill.Muscle) * 1.4)) * rank;
        // Guns from the evidence room: a few from a friendly officer, plenty from the chief.
        if (session.State.Followers.Any(follower => follower.Role == Role.Officer))
        {
            power *= session.State.Controlled.Any(site => session.Town.Sites[site].Kind == SiteKind.PoliceStation) ? 1.5 : 1.25;
        }

        if (cult.Upgrades.Contains(Upgrade.TrainingYard))
        {
            health *= 1.15;
            power *= 1.15;
        }

        if (cult.Upgrades.Contains(Upgrade.Armory))
        {
            power *= 1.33;
        }

        power *= session.State.Controlled.Any(site => session.Town.Sites[site].Kind == SiteKind.Gym) ? 1.15 : 1;
        power *= cult.Patron == Patron.HollowKing ? 1.2 : 1;
        health *= cult.Patron == Patron.DrownedMother ? 1.2 : 1;
        return new Fighter { Person = person.Id, Look = wardrobe.Fighting(person), Health = health, MaxHealth = health, Power = power, Position = position, Facing = Facing.NorthEast };
    }

    private void Act(Skirmish skirmish, Fighter fighter, double seconds)
    {
        fighter.Advancing = false;
        if (fighter.Down)
        {
            return;
        }

        if (fighter.Stunned > 0)
        {
            fighter.Stunned -= seconds;
            return;
        }

        Fighter? foe = skirmish.Fighters.Where(other => other.Police != fighter.Police && !other.Down).MinBy(other => other.Position.DistanceSquaredTo(fighter.Position));
        if (foe is null)
        {
            return;
        }

        Vector2 toward = foe.Position - fighter.Position;
        fighter.Facing = toward.ToFacing();
        fighter.Cooldown -= seconds;
        if (toward.Length() > reach)
        {
            fighter.Advancing = true;
            Advance(fighter, foe.Position, (float)(pace * seconds));
        }
        else if (fighter.Cooldown <= 0)
        {
            fighter.Cooldown = 0.8 + (dice.Roll() * 0.4);
            foe.Health -= fighter.Power * (0.6 + (dice.Roll() * 0.8));
            signals.Show(EffectKind.Hit, foe.Position);
            signals.Play(Cue.Hit);
        }
    }

    // Straight at the foe where nothing stands between, and otherwise round it.
    private void Advance(Fighter fighter, Vector2 foe, float distance)
    {
        while (distance > 0.001f)
        {
            Vector2 aim = foe;
            float most = fighter.Position.DistanceTo(foe) - reach;
            // The step itself is tried too, since a corner can slip between the places along the line.
            Vector2 ahead = fighter.Position.MoveToward(foe, Math.Clamp(most, 0, distance));
            if (!session.Town.Walkable(GridCell.At(ahead)) || !Clear(fighter.Position, foe))
            {
                IReadOnlyList<GridCell> way = paths.Find(session.Town, GridCell.At(fighter.Position), GridCell.At(foe));
                if (way.Count > 0)
                {
                    aim = way[0].Center;
                    most = fighter.Position.DistanceTo(aim);
                }
            }

            float step = Math.Min(distance, most);
            if (step <= 0.001f)
            {
                return;
            }

            fighter.Position = fighter.Position.MoveToward(aim, step);
            distance -= step;
        }
    }

    private bool Clear(Vector2 from, Vector2 to)
    {
        GridCell goal = GridCell.At(to);
        int samples = (int)MathF.Ceiling(from.DistanceTo(to) / stride);
        return Enumerable.Range(1, samples)
            .Select(sample => GridCell.At(from.Lerp(to, (float)sample / samples)))
            .All(cell => cell == goal || session.Town.Walkable(cell));
    }

    private void Finish(Skirmish skirmish, bool won, bool late = false)
    {
        session.State.Skirmishes.Remove(skirmish);
        foreach (Fighter fighter in skirmish.Fighters.Where(fighter => fighter.Person >= 0))
        {
            Person person = session.State.People[fighter.Person];
            person.Position = fighter.Position;
            person.At = -1;
            person.Goal = -1;
            // Whoever left the cult while it was being fought is not punished as one of its own.
            if (!person.IsFollower && !person.IsProphet)
            {
                continue;
            }

            if (!won)
            {
                if (person.IsProphet)
                {
                    flock.Jail(person, 0.4);
                }
                else if (dice.Chance(0.4))
                {
                    flock.Jail(person, 2);
                }
                else
                {
                    flock.Hurt(person, 12);
                }
            }
            else if (fighter.Down)
            {
                flock.Hurt(person, 6);
            }
        }

        if (won)
        {
            if (skirmish.Cause == SkirmishCause.Police)
            {
                session.State.Cult.Tally(Counter.PoliceFightsWon);
            }

            news.Post(skirmish.Cause == SkirmishCause.Police ? "The officers break and run. The faithful hold the ground." : $"{skirmish.Foes} break and run. The faithful hold the ground.", Tone.Good);
            signals.Play(Cue.Success);
        }
        else
        {
            news.Post(late ? (skirmish.Cause == SkirmishCause.Police ? "Time runs out and the law arrives in numbers." : "Time runs out and more of them arrive.") : "Your people are beaten down.", Tone.Bad);
            signals.Play(Cue.Failure);
        }

        // Arrests are each told of as they happen; the hurt are named here, the prophet first.
        List<Person> hurt = [.. skirmish.Fighters.Where(fighter => fighter.Person >= 0).Select(fighter => session.State.People[fighter.Person]).Where(person => person.HurtUntil > session.State.Minutes).OrderByDescending(person => person.IsProphet)];
        if (hurt.Count > 0)
        {
            string names = string.Join(", ", hurt.Take(3).Select(person => person.IsProphet ? "You" : person.Name));
            news.Post($"Laid up after the fight: {names}{(hurt.Count > 3 ? $" and {hurt.Count - 3} more" : string.Empty)}.", Tone.Bad);
        }

        Ended?.Invoke(skirmish, won);
    }
}
