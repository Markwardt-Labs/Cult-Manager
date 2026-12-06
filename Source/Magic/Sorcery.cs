namespace Markwardt.CultManager;

/// <summary>
/// Casting the dark arts.
/// </summary>
internal interface ISorcery
{
    /// <summary>
    /// Gets every spell.
    /// </summary>
    IReadOnlyList<SpellDefinition> All { get; }

    /// <summary>
    /// Tells why a spell cannot be cast now.
    /// </summary>
    /// <param name="kind">The spell.</param>
    /// <returns>The reason, or null if it can.</returns>
    string? Refusal(SpellKind kind);

    /// <summary>
    /// Casts a spell.
    /// </summary>
    /// <param name="kind">The spell.</param>
    /// <param name="aim">The spot it is aimed at, for spells that need one outside a fight.</param>
    /// <returns>Whether it took.</returns>
    bool Cast(SpellKind kind, Vector2 aim = default);
}

/// <inheritdoc />
internal sealed class Sorcery(IGameSession session, IBattlefield battlefield, IFlock flock, ICrowds crowds, INewsFeed news, ISignals signals, IRecruiting recruiting) : ISorcery
{
    /// <inheritdoc />
    public IReadOnlyList<SpellDefinition> All { get; } =
    [
        new() { Kind = SpellKind.Whisper, Name = "Whisper", Effect = "Everyone near the spot you choose thinks better of you, and those you have found out about trust you more.", Level = 1, Cost = 12, Cooldown = 120, Aimed = true, Reach = 10 },
        new() { Kind = SpellKind.Veil, Name = "Veil", Effect = $"Witnesses forget. {Icon.Heat.Glyph} falls by 20.", Level = 1, Cost = 15, Cooldown = 360 },
        new() { Kind = SpellKind.Hex, Name = "Hex", Effect = "In a fight, wracks the sturdiest officer. Outside one, lays a chosen soul up for two days.", Level = 2, Cost = 8, Cooldown = 0.8, Aimed = true, Reach = 3 },
        new() { Kind = SpellKind.Mend, Name = "Mend", Effect = "Heals your fighters, or every hurt follower outside a fight.", Level = 2, Cost = 10, Cooldown = 1.6 },
        new() { Kind = SpellKind.Kindle, Name = "Kindle", Effect = "Every follower's loyalty rises by 12, and those who were wavering the most are warmed first.", Level = 2, Cost = 18, Cooldown = 720 },
        new() { Kind = SpellKind.Bounty, Name = "Bounty", Effect = $"The larder fills: 2{Icon.Supplies.Glyph} for every follower, and never fewer than 10.", Level = 3, Cost = 25, Cooldown = 1440 },
        new() { Kind = SpellKind.Dread, Name = "Dread", Effect = "Officers freeze in terror for six seconds.", Level = 3, Cost = 15, Cooldown = 3, CombatOnly = true },
        new() { Kind = SpellKind.Shade, Name = "Call the Shade", Effect = "Something from below fights beside you.", Level = 4, Cost = 25, Cooldown = 4, CombatOnly = true },
    ];

    /// <inheritdoc />
    public string? Refusal(SpellKind kind)
    {
        SpellDefinition spell = All.First(candidate => candidate.Kind == kind);
        GameState state = session.State;
        if (state.Cult.DarkLevel < spell.Level)
        {
            return $"Needs depth {spell.Level} of dark magic.";
        }

        if (state.Cult.Essence < spell.Cost)
        {
            return $"Needs {spell.Cost}{Icon.Essence.Glyph}.";
        }

        double left = state.Cult.SpellReady.GetValueOrDefault(kind.ToString()) - state.Minutes;
        if (left > 0)
        {
            // Told in whole hours, so that the page it stands on is not forever being rebuilt.
            return left < 60 ? "Still gathering." : $"Still gathering: {Math.Ceiling(left / 60)} h to go.";
        }

        if (kind == SpellKind.Dread && battlefield.Frozen)
        {
            return "They are already frozen with dread.";
        }

        if (kind == SpellKind.Veil && state.Cult.Heat < 1)
        {
            return "Nobody is looking your way.";
        }

        if (kind == SpellKind.Kindle && !session.State.Followers.Any(person => person.Loyalty < 95))
        {
            return "Every heart is already warm.";
        }

        if (kind == SpellKind.Mend && battlefield.Current is null && !Hurt().Any())
        {
            return "Nobody is laid up.";
        }

        if (kind == SpellKind.Mend && battlefield.Current is Skirmish fight && fight.Fighters.All(fighter => fighter.Police || fighter.Health >= fighter.MaxHealth))
        {
            return "Nobody is hurt.";
        }

        return spell.CombatOnly && battlefield.Current is null ? "Only in a fight." : null;
    }

    /// <inheritdoc />
    public bool Cast(SpellKind kind, Vector2 aim = default)
    {
        if (Refusal(kind) is not null)
        {
            return false;
        }

        GameState state = session.State;
        bool took = kind switch
        {
            SpellKind.Whisper => Whisper(aim),
            SpellKind.Veil => Veil(),
            SpellKind.Hex => Hex(aim),
            SpellKind.Mend => Mend(),
            SpellKind.Dread => Dread(),
            SpellKind.Shade => Shade(),
            SpellKind.Kindle => Kindle(),
            SpellKind.Bounty => Bounty(),
            _ => false,
        };
        if (!took)
        {
            return false;
        }

        SpellDefinition spell = All.First(candidate => candidate.Kind == kind);
        state.Cult.Essence -= spell.Cost;
        state.Cult.SpellReady[kind.ToString()] = state.Minutes + spell.Cooldown;
        signals.Play(Cue.Spell);
        return true;
    }

    private float Reach(SpellKind kind)
        => All.First(spell => spell.Kind == kind).Reach;

    private bool Whisper(Vector2 aim)
    {
        List<Person> heard =
        [
            .. session.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone
                && (crowds.Visible(person) ? person.Position : session.Town.Sites[Math.Max(0, person.At)].Entrance.Center).DistanceTo(aim) <= Reach(SpellKind.Whisper)),
        ];
        if (heard.Count == 0)
        {
            return false;
        }

        signals.Show(EffectKind.Whisper, aim);
        foreach (Person person in heard)
        {
            recruiting.Warm(person, 20);
            person.Opinion = Math.Min(100, person.Opinion + (20 * Math.Max(0.35, person.Susceptibility)));
            signals.Show(person, Bubble.Eye);
        }

        news.Post(heard.Count == 1 ? "Whispers coil around 1 soul." : $"Whispers coil around {heard.Count} souls.", Tone.Omen);
        return true;
    }

    private bool Veil()
    {
        session.State.Cult.Heat = Math.Max(0, session.State.Cult.Heat - 20);
        signals.Show(EffectKind.Smoke, session.State.Prophet.Position);
        foreach (Person witness in session.State.People.Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && crowds.Visible(person) && person.Position.DistanceTo(session.State.Prophet.Position) <= 8))
        {
            signals.Show(EffectKind.Smoke, witness.Position);
            signals.Show(witness, Bubble.Question);
        }

        news.Post("A veil falls. Witnesses cannot recall what they saw.", Tone.Omen);
        return true;
    }

    private bool Hex(Vector2 aim)
    {
        if (battlefield.Current is not null)
        {
            if (battlefield.Strike(38) is not Vector2 struck)
            {
                return false;
            }

            signals.Show(EffectKind.Hex, struck);
            session.State.Cult.Tally(Counter.Hexes);
            return true;
        }

        Person? victim = session.State.People
            .Where(person => !person.IsFollower && !person.IsProphet && !person.Gone && crowds.Visible(person) && person.HurtUntil <= session.State.Minutes && person.Position.DistanceTo(aim) <= Reach(SpellKind.Hex))
            .MinBy(person => person.Position.DistanceSquaredTo(aim));
        if (victim is null)
        {
            return false;
        }

        flock.Hurt(victim, 48);
        signals.Show(EffectKind.Hex, victim.Position);
        session.State.Cult.Tally(Counter.Hexes);
        if (victim.Role == Role.Officer)
        {
            session.State.Cult.Heat = Math.Max(0, session.State.Cult.Heat - 6);
        }

        news.Post($"{victim.Name} is struck by a wasting hex.", Tone.Omen, victim.Id);
        return true;
    }

    private bool Mend()
    {
        if (battlefield.Current is not null)
        {
            battlefield.Mend(28);
            return true;
        }

        List<Person> hurt = [.. Hurt()];
        foreach (Person person in hurt)
        {
            person.HurtUntil = 0;
            person.Goal = -1;
        }

        if (hurt.Count > 0)
        {
            news.Post(hurt.Count == 1 ? "1 of the faithful rises, whole again." : $"{hurt.Count} of the faithful rise, whole again.", Tone.Omen);
        }

        return hurt.Count > 0;
    }

    private IEnumerable<Person> Hurt()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.HurtUntil > session.State.Minutes);

    private bool Kindle()
    {
        List<Person> warmed = [.. session.State.Followers.Where(person => person.Loyalty < 95)];
        signals.Show(EffectKind.Whisper, session.State.Prophet.Position);
        foreach (Person person in warmed)
        {
            person.Loyalty = Math.Min(100, person.Loyalty + 12);
            if (crowds.Visible(person))
            {
                signals.Show(EffectKind.Whisper, person.Position);
                signals.Show(person, Bubble.Heart);
            }
        }

        news.Post(warmed.Count == 1 ? "A warmth passes through 1 of the faithful." : $"A warmth passes through {warmed.Count} of the faithful.", Tone.Omen);
        return true;
    }

    private bool Bounty()
    {
        int plenty = Math.Max(10, session.State.Followers.Count() * 2);
        session.State.Cult.Supplies += plenty;
        signals.Show(EffectKind.Whisper, session.State.Prophet.Position);
        signals.Float(session.State.Prophet, $"+{plenty}{Icon.Supplies.Glyph}", Tone.Good);
        news.Post($"Loaves multiply in the larder: {plenty}{Icon.Supplies.Glyph}.", Tone.Omen);
        return true;
    }

    private bool Dread()
    {
        battlefield.Terrify(6);
        return true;
    }

    private bool Shade()
    {
        battlefield.Summon();
        return true;
    }
}
