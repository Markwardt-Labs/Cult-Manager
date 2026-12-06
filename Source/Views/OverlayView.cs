namespace Markwardt.CultManager;

/// <summary>
/// What is drawn over the world: balloons, effects, fights, mission pins and the marks over heads. It also places
/// the highlights on the ground, which stand among the sorted things instead.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class OverlayView : Node2D
{
    private readonly List<Burst> bursts = [];
    private readonly List<Sprite2D> fighters = [];
    private readonly IShelf shelf;
    private readonly IGameSession session;
    private readonly IIsometricProjection projection;
    private readonly IBattlefield battlefield;
    private readonly IAttention attention;
    private readonly ISignals signals;
    private readonly ICrowds crowds;
    private readonly IRecruiting recruiting;
    private readonly ActorsView actors;
    private readonly ILivery livery;
    private readonly IIdentityCatalog identities;
    private readonly GroundMarksView marks;
    private readonly ISorcery sorcery;
    private readonly ITracking tracking;
    private readonly IPublicWorks publicWorks;
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="OverlayView"/> class.
    /// </summary>
    /// <param name="shelf">Assets.</param>
    /// <param name="session">The game.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="battlefield">Fights.</param>
    /// <param name="attention">What is picked.</param>
    /// <param name="signals">Sights asked for.</param>
    /// <param name="crowds">Who is in view.</param>
    /// <param name="recruiting">Who is ready for a rite.</param>
    /// <param name="actors">Where people are drawn.</param>
    /// <param name="livery">The pictures in the cult's colours.</param>
    /// <param name="identities">The cult's colours.</param>
    /// <param name="marks">The highlights on the ground.</param>
    /// <param name="sorcery">How far the spells reach.</param>
    /// <param name="publicWorks">What the cult has paid for.</param>
    /// <param name="tracking">The grid moving things are placed on.</param>
    public OverlayView(IShelf shelf, IGameSession session, IIsometricProjection projection, IBattlefield battlefield, IAttention attention, ISignals signals, ICrowds crowds, IRecruiting recruiting, ActorsView actors, ILivery livery, IIdentityCatalog identities, GroundMarksView marks, ISorcery sorcery, IPublicWorks publicWorks, ITracking tracking)
    {
        this.tracking = tracking;
        this.marks = marks;
        this.sorcery = sorcery;
        this.publicWorks = publicWorks;
        this.livery = livery;
        this.identities = identities;
        this.shelf = shelf;
        this.session = session;
        this.projection = projection;
        this.battlefield = battlefield;
        this.attention = attention;
        this.signals = signals;
        this.crowds = crowds;
        this.recruiting = recruiting;
        this.actors = actors;
        ZIndex = 100;
    }

    /// <summary>Gets or sets the world pixel under the pointer, for aiming.</summary>
    public Vector2 Pointer { get; set; }

    /// <summary>Gets or sets who is under the pointer, or -1.</summary>
    public int HoveredPerson { get; set; } = -1;

    /// <summary>Gets or sets which place is under the pointer, or -1.</summary>
    public int HoveredSite { get; set; } = -1;

    /// <inheritdoc />
    public override void _EnterTree()
    {
        signals.Bubbled += Balloon;
        signals.Effected += Effect;
    }

    /// <inheritdoc />
    public override void _ExitTree()
    {
        signals.Bubbled -= Balloon;
        signals.Effected -= Effect;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        for (int i = bursts.Count - 1; i >= 0; i--)
        {
            Burst burst = bursts[i];
            burst.Age += delta;
            if (burst.Age >= burst.Life)
            {
                burst.Sprite.QueueFree();
                bursts.RemoveAt(i);
                continue;
            }

            if (burst.Over is Person person)
            {
                burst.Sprite.Position = actors.Feet(person) - new Vector2(0, 28);
                burst.Sprite.Visible = crowds.Visible(person);
            }
            else
            {
                burst.Sprite.RegionRect = burst.Sprite.RegionRect with { Position = new Vector2((int)(burst.Age / burst.Life * 4) * 32, burst.Sprite.RegionRect.Position.Y) };
            }
        }

        Fight();
        Mark();
        QueueRedraw();
    }

    /// <inheritdoc />
    public override void _Draw()
    {
        GameState state = session.State;
        foreach (Mission mission in state.Missions)
        {
            if (mission.Site >= 0)
            {
                Site site = session.Town.Sites[mission.Site];
                Vector2 pin = projection.ToScreen(site.Entrance.Center) - new Vector2(5, 40 + (MathF.Sin((float)time * 4f) > 0 ? 1 : 0));
                DrawTextureRectRegion(shelf.Get<Texture2D>(TextureKeys.Bubbles), new Rect2(pin.Round(), new Vector2(11, 11)), new Rect2((int)Bubble.Eye * 11, 0, 11, 11));
            }
        }

        // A square flag marks what the cult has paid for.
        foreach (PublicWorkDefinition work in publicWorks.All.Where(work => state.Cult.Works.Contains(work.Kind)))
        {
            Vector2 pole = (projection.ToScreen(session.Town.First(work.At).Entrance.Center) - new Vector2(0, 30)).Round();
            DrawRect(new Rect2(pole - new Vector2(1, 14), new Vector2(1, 14)), new Color(0.08f, 0.05f, 0.08f));
            DrawRect(new Rect2(pole + new Vector2(0, -14), new Vector2(9, 8)), identities.Of(livery.Identity.Cloth).Lightened(0.25f));
            Mark(work.Kind, pole + new Vector2(1, -13));
        }

        // A pennant marks where the cult lives.
        Site home = session.Town.Base(state.Cult.SanctumLevel);
        Vector2 foot = (projection.ToScreen(home.Entrance.Center) - new Vector2(0, 30)).Round();
        DrawRect(new Rect2(foot - new Vector2(1, 14), new Vector2(1, 14)), new Color(0.08f, 0.05f, 0.08f));
        DrawColoredPolygon([foot + new Vector2(0, -14), foot + new Vector2(9, -11), foot + new Vector2(0, -8)], identities.Of(livery.Identity.Cloth).Lightened(0.25f));

        foreach (int id in state.Cult.Protected.Except(state.Controlled))
        {
            Vector2 plaque = (projection.ToScreen(session.Town.Sites[id].Entrance.Center) - new Vector2(11, 16)).Round();
            DrawRect(new Rect2(plaque, new Vector2(7, 8)), new Color(0.08f, 0.05f, 0.08f));
            DrawRect(new Rect2(plaque + new Vector2(1, 1), new Vector2(5, 6)), identities.Of(livery.Identity.Cloth).Lightened(0.25f));
            DrawRect(new Rect2(plaque + new Vector2(2, 2), new Vector2(3, 3)), new Color(0.95f, 0.8f, 0.25f));
        }

        if (state.Cult.Campaign != Campaign.None && session.Town.Sites.FirstOrDefault(site => site.Kind == SiteKind.TownSquare) is Site square)
        {
            Vector2 left = (projection.ToScreen(square.Entrance.Center) - new Vector2(24, 34)).Round();
            Color tint = state.Cult.Campaign switch
            {
                Campaign.Hope => new Color(0.98f, 0.85f, 0.35f),
                Campaign.Fear => new Color(0.6f, 0.08f, 0.1f),
                _ => new Color(0.25f, 0.4f, 0.8f),
            };
            DrawRect(new Rect2(left, new Vector2(48, 1)), new Color(0.08f, 0.05f, 0.08f));
            for (int flag = 0; flag < 8; flag++)
            {
                Vector2 hang = left + new Vector2(2 + (flag * 6), 1);
                if (state.Cult.Campaign == Campaign.Order)
                {
                    DrawRect(new Rect2(hang, new Vector2(4, 7)), tint);
                }
                else
                {
                    DrawColoredPolygon([hang, hang + new Vector2(5, 0), hang + new Vector2(2.5f, state.Cult.Campaign == Campaign.Fear ? 8 : 5)], flag % 2 == 0 ? tint : tint.Lightened(0.3f));
                }
            }
        }

        if (state.Cult.Patron != Patron.None || state.Cult.DarkLevel > 0)
        {
            Vector2 sign = (foot + new Vector2(12, -8)).Round();
            Color glow = state.Cult.Patron switch
            {
                Patron.DrownedMother => new Color(0.3f, 0.7f, 0.9f),
                Patron.HollowKing => new Color(0.95f, 0.8f, 0.25f),
                Patron.ManyEyed => new Color(0.8f, 0.3f, 0.85f),
                _ => new Color(0.6f, 0.4f, 0.8f),
            };
            if (state.Cult.Patron != Patron.None)
            {
                DrawRect(new Rect2(sign, new Vector2(1, 8)), new Color(0.08f, 0.05f, 0.08f));
                DrawCircle(sign + new Vector2(0, -2), MathF.Sin((float)time * 3f) > 0 ? 3.5f : 3f, glow);
                DrawCircle(sign + new Vector2(0, -2), 1.2f, new Color(0.08f, 0.05f, 0.08f));
            }

            for (int candle = 0; candle < state.Cult.DarkLevel; candle++)
            {
                Vector2 wick = sign + new Vector2(4 + (candle * 3), 5);
                DrawRect(new Rect2(wick, new Vector2(1, 3)), new Color(0.9f, 0.88f, 0.8f));
                DrawRect(new Rect2(wick + new Vector2(0, -1), new Vector2(1, 1)), new Color(0.75f, 0.45f, 1f));
            }
        }

        if (state.Cult.Heat >= 25 && session.Town.Sites.FirstOrDefault(site => site.Kind == SiteKind.PoliceStation) is Site station)
        {
            Vector2 beacon = (projection.ToScreen(station.Entrance.Center) - new Vector2(0, 38)).Round();
            bool flip = MathF.Sin((float)time * (state.Cult.Heat >= 60 ? 9f : 5f)) > 0;
            DrawRect(new Rect2(beacon + new Vector2(-4, 0), new Vector2(8, 3)), new Color(0.12f, 0.12f, 0.15f));
            DrawRect(new Rect2(beacon + new Vector2(-4, -2), new Vector2(4, 2)), flip ? new Color(1f, 0.2f, 0.2f) : new Color(0.35f, 0.08f, 0.08f));
            DrawRect(new Rect2(beacon + new Vector2(0, -2), new Vector2(4, 2)), flip ? new Color(0.1f, 0.15f, 0.4f) : new Color(0.3f, 0.55f, 1f));
        }

        int relic = 0;
        foreach (Relic held in state.Cult.Relics)
        {
            Vector2 gem = (foot + new Vector2(-8 - (relic * 5), 4)).Round();
            DrawColoredPolygon([gem + new Vector2(2, 0), gem + new Vector2(4, 2), gem + new Vector2(2, 4), gem + new Vector2(0, 2)], new Color(0.95f, 0.8f, 0.25f));
            relic++;
        }

        // Whoever is picked and out of sight indoors is still shown to be somewhere.
        if (Sheltering() is Site shelter)
        {
            Vector2 door = (projection.ToScreen(shelter.Entrance.Center) - new Vector2(0, 34 + (MathF.Sin((float)time * 3f) > 0 ? 1 : 0))).Round();
            DrawColoredPolygon([door + new Vector2(-5, -6), door + new Vector2(5, -6), door + new Vector2(0, 1)], new Color(0.08f, 0.05f, 0.08f));
            DrawColoredPolygon([door + new Vector2(-3, -5), door + new Vector2(3, -5), door + new Vector2(0, -1)], Colors.White);
        }

        // A small mark over everybody the cult is working on, so they can be found in a crowd.
        // Fighters wear a health bar instead.
        HashSet<int> fighting = [.. battlefield.Current?.Fighters.Select(fighter => fighter.Person) ?? []];
        foreach (Person person in state.People.Where(person => (person.Known || person.IsFollower) && !person.IsProphet && !fighting.Contains(person.Id) && crowds.Visible(person)))
        {
            Color color = Standing(person);
            Vector2 head = actors.Feet(person) - new Vector2(0, 23);
            Color dark = new(0.08f, 0.05f, 0.08f);
            switch (Kind(person))
            {
                case MarkKind.Faithful:
                    DrawRect(new Rect2(head - new Vector2(2, 2), new Vector2(5, 5)), dark);
                    DrawRect(new Rect2(head - new Vector2(1, 1), new Vector2(3, 3)), color);
                    break;
                case MarkKind.Ready:
                    DrawColoredPolygon([head + new Vector2(0, -4), head + new Vector2(4, 0), head + new Vector2(0, 4), head + new Vector2(-4, 0)], dark);
                    DrawColoredPolygon([head + new Vector2(0, -3), head + new Vector2(3, 0), head + new Vector2(0, 3), head + new Vector2(-3, 0)], color);
                    break;
                case MarkKind.Open:
                    DrawRect(new Rect2(head - new Vector2(2, 2), new Vector2(5, 5)), dark);
                    DrawRect(new Rect2(head - new Vector2(2, 0), new Vector2(5, 1)), color);
                    DrawRect(new Rect2(head - new Vector2(0, 2), new Vector2(1, 5)), color);
                    break;
                default:
                    DrawRect(new Rect2(head - new Vector2(2, 2), new Vector2(4, 4)), dark);
                    DrawRect(new Rect2(head - new Vector2(1, 1), new Vector2(2, 2)), color);
                    break;
            }
        }

        if (crowds.Visible(state.Prophet) && battlefield.Current?.Fighters.Any(fighter => fighter.Person == 0) != true)
        {
            // A small golden arrow marks the player's own figure.
            Vector2 above = actors.Feet(state.Prophet) - new Vector2(0, 25 + (MathF.Sin((float)time * 3f) > 0 ? 1 : 0));
            DrawColoredPolygon([above + new Vector2(-4, -5), above + new Vector2(4, -5), above], new Color(1f, 0.82f, 0.35f));
        }
        else if (!state.Prophet.Gone && state.Prophet.At >= 0 && !state.Prophet.IsMoving && !crowds.Visible(state.Prophet))
        {
            Vector2 door = (projection.ToScreen(session.Town.Sites[state.Prophet.At].Entrance.Center) - new Vector2(0, 36 + (MathF.Sin((float)time * 3f) > 0 ? 1 : 0))).Round();
            DrawColoredPolygon([door + new Vector2(-4, -5), door + new Vector2(4, -5), door], new Color(1f, 0.82f, 0.35f));
        }

        foreach (Fighter fighter in battlefield.Current?.Fighters.Where(fighter => !fighter.Down) ?? [])
        {
            // Short and framed, so that a crowd of them does not run together into one stripe.
            Vector2 at = tracking.Snap(projection.ToScreen(fighter.Position) - new Vector2(4, 24));
            DrawRect(new Rect2(at - Vector2.One, new Vector2(10, 4)), new Color(0.08f, 0.05f, 0.08f));
            DrawRect(new Rect2(at, new Vector2(MathF.Ceiling(8 * (float)(fighter.Health / fighter.MaxHealth)), 2)), fighter.Police ? new Color(0.35f, 0.6f, 1f) : new Color(0.9f, 0.25f, 0.3f));
        }

        if (attention.Aiming is SpellKind spell)
        {
            // A circle on the ground, as wide as the spell reaches.
            float reach = sorcery.All.First(definition => definition.Kind == spell).Reach;
            Vector2[] ring = [.. Enumerable.Range(0, 33).Select(i => Pointer + projection.ToScreen(Vector2.FromAngle(i / 32f * MathF.Tau) * reach))];
            DrawPolyline(ring, new Color(0.75f, 0.45f, 1f), 1f);
        }
    }

    /// <summary>
    /// Gets how somebody the cult is working on stands: faithful, ready for a rite, open to persuasion or neither.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The kind of mark they wear.</returns>
    public MarkKind Kind(Person person)
        => person.IsFollower ? MarkKind.Faithful
            : person.Confidence >= recruiting.Trust && recruiting.Reluctance(person) is null && !person.Attending ? MarkKind.Ready
            : person.Susceptibility >= 1 ? MarkKind.Open
            : MarkKind.Plain;

    /// <summary>
    /// Gets the colour of the small mark over somebody the cult is working on, which goes with its shape.
    /// </summary>
    /// <param name="person">Who.</param>
    /// <returns>The colour.</returns>
    public Color Standing(Person person)
        => Kind(person) switch
        {
            MarkKind.Faithful => new Color(0.72f, 0.42f, 0.95f),
            MarkKind.Ready => new Color(1f, 0.4f, 0.5f),
            MarkKind.Open => new Color(0.5f, 0.9f, 0.6f),
            _ => new Color(0.75f, 0.75f, 0.8f),
        };

    private void Mark()
    {
        GameState state = session.State;
        marks.Begin();
        // Where the prophet is walking to.
        if (state.Prophet.IsMoving)
        {
            Vector2 goal = projection.ToScreen(state.Prophet.Path.Last()).Round();
            marks.Diamond(goal, 4 + (MathF.Sin((float)time * 5f) > 0 ? 1 : 0), new Color(1f, 0.82f, 0.35f));
        }

        if (HoveredPerson >= 0 && HoveredPerson != attention.Person && crowds.Visible(state.People[HoveredPerson]))
        {
            marks.Stand(actors.Feet(state.People[HoveredPerson]), new Color(1, 1, 1, 0.55f));
        }

        if (HoveredSite >= 0 && HoveredSite != attention.Site)
        {
            marks.Outline(session.Town.Sites[HoveredSite], new Color(1f, 1f, 1f, 0.55f));
        }

        if (attention.Person >= 0 && crowds.Visible(state.People[attention.Person]))
        {
            marks.Stand(actors.Feet(state.People[attention.Person]), Colors.White);
        }
        else if (Sheltering() is Site shelter && shelter.Id != attention.Site)
        {
            marks.Outline(shelter, new Color(1f, 1f, 1f, 0.8f));
        }

        if (attention.Site >= 0)
        {
            marks.Outline(session.Town.Sites[attention.Site], new Color(1f, 0.85f, 0.4f));
        }

        marks.End();
    }

    private Site? Sheltering()
    {
        if (attention.Person < 0)
        {
            return null;
        }

        Person picked = session.State.People[attention.Person];
        return picked.Gone || picked.At < 0 || picked.IsMoving || crowds.Visible(picked) ? null : session.Town.Sites[picked.At];
    }

    private void Balloon(Person person, Bubble bubble)
    {
        Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Bubbles), RegionEnabled = true, RegionRect = new Rect2((int)bubble * 11, 0, 11, 11), Offset = new Vector2(0.5f, 0.5f), Visible = false };
        AddChild(sprite);
        bursts.Add(new Burst { Sprite = sprite, Over = person, Life = 1.8 });
    }

    private void Effect(EffectKind kind, Vector2 position)
    {
        Sprite2D sprite = new() { Texture = shelf.Get<Texture2D>(TextureKeys.Effects), RegionEnabled = true, RegionRect = new Rect2(0, (int)kind * 32, 32, 32), Position = (projection.ToScreen(position) - new Vector2(0, 10)).Round() };
        if (kind is EffectKind.Whisper or EffectKind.Summon)
        {
            sprite.Scale = new Vector2(2, 2);
        }

        AddChild(sprite);
        bursts.Add(new Burst { Sprite = sprite, Life = kind == EffectKind.Hit ? 0.3 : 0.9 });
    }

    private void Fight()
    {
        IReadOnlyList<Fighter> now = battlefield.Current?.Fighters ?? [];
        while (fighters.Count < now.Count)
        {
            Sprite2D sprite = new() { Texture = livery.People, RegionEnabled = true, Centered = false, Offset = new Vector2(-6, -19) };
            AddChild(sprite);
            fighters.Add(sprite);
        }

        for (int i = 0; i < fighters.Count; i++)
        {
            fighters[i].Visible = i < now.Count;
            if (!fighters[i].Visible)
            {
                continue;
            }

            Fighter fighter = now[i];
            // On guard between blows, and a blow lands as the wait for the next begins.
            int column = fighter.Down ? Pose.Lying(time, i) : fighter.Advancing ? Pose.Walking((float)time, 7) : Pose.Striking(fighter.Cooldown > 0.7);
            fighters[i].RegionRect = livery.Frame(fighter.Look, fighter.Facing, column);
            fighters[i].Position = tracking.Snap(projection.ToScreen(fighter.Position));
            fighters[i].Modulate = fighter.Stunned > 0 ? new Color(0.7f, 0.6f, 1f) : Colors.White;
        }
    }

    private void Mark(PublicWork work, Vector2 corner)
    {
        Color white = new(0.96f, 0.95f, 0.9f);
        switch (work)
        {
            case PublicWork.SoupKitchen:
                DrawRect(new Rect2(corner + new Vector2(2, 3), new Vector2(5, 3)), new Color(0.22f, 0.2f, 0.22f));
                DrawRect(new Rect2(corner + new Vector2(3, 0), new Vector2(1, 2)), white);
                DrawRect(new Rect2(corner + new Vector2(5, 1), new Vector2(1, 2)), white);
                break;
            case PublicWork.ClinicWing:
                DrawRect(new Rect2(corner + new Vector2(0, 0), new Vector2(7, 6)), white);
                DrawRect(new Rect2(corner + new Vector2(3, 1), new Vector2(1, 4)), new Color(0.8f, 0.1f, 0.12f));
                DrawRect(new Rect2(corner + new Vector2(2, 2), new Vector2(3, 1)), new Color(0.8f, 0.1f, 0.12f));
                break;
            case PublicWork.Playground:
                DrawRect(new Rect2(corner + new Vector2(0, 0), new Vector2(7, 1)), new Color(0.2f, 0.45f, 0.2f));
                DrawRect(new Rect2(corner + new Vector2(1, 1), new Vector2(1, 5)), white);
                DrawRect(new Rect2(corner + new Vector2(5, 1), new Vector2(1, 5)), white);
                DrawRect(new Rect2(corner + new Vector2(2, 5), new Vector2(3, 1)), new Color(0.9f, 0.55f, 0.15f));
                break;
            case PublicWork.ReadingRoom:
                DrawRect(new Rect2(corner + new Vector2(0, 1), new Vector2(3, 5)), new Color(0.35f, 0.15f, 0.12f));
                DrawRect(new Rect2(corner + new Vector2(4, 1), new Vector2(3, 5)), white);
                DrawRect(new Rect2(corner + new Vector2(3, 0), new Vector2(1, 6)), new Color(0.08f, 0.05f, 0.08f));
                break;
            case PublicWork.CommunityGarden:
                DrawRect(new Rect2(corner + new Vector2(0, 3), new Vector2(7, 3)), new Color(0.4f, 0.26f, 0.16f));
                DrawRect(new Rect2(corner + new Vector2(1, 1), new Vector2(1, 3)), new Color(0.3f, 0.65f, 0.25f));
                DrawRect(new Rect2(corner + new Vector2(3, 0), new Vector2(1, 4)), new Color(0.3f, 0.65f, 0.25f));
                DrawRect(new Rect2(corner + new Vector2(5, 1), new Vector2(1, 3)), new Color(0.85f, 0.3f, 0.2f));
                break;
            default:
                DrawRect(new Rect2(corner + new Vector2(1, 0), new Vector2(5, 6)), new Color(0.12f, 0.2f, 0.5f));
                DrawRect(new Rect2(corner + new Vector2(3, 1), new Vector2(1, 4)), new Color(0.95f, 0.8f, 0.25f));
                DrawRect(new Rect2(corner + new Vector2(2, 2), new Vector2(3, 1)), new Color(0.95f, 0.8f, 0.25f));
                break;
        }
    }
}
