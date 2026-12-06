namespace Markwardt.CultManager;

/// <summary>
/// The whole town at a glance: where the cult's people are and what they are about. A click looks there, picking whoever or
/// whatever is under it, and a right-click walks there.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class MapPanel : Control
{
    private readonly IGameSession session;
    private readonly IMapProjection projection;
    private readonly IShoreline shore;
    private readonly IIdentityCatalog identities;
    private readonly ICrowds crowds;
    private readonly IHeadquarters headquarters;
    private readonly IUnlocks unlocks;
    private readonly IMissionCatalog missions;
    private readonly Func<Person, string> described;
    private readonly Func<Vector2[]> view;
    private readonly Func<int> chosen;
    private readonly Action<Vector2, Person?, Site?> picked;
    private readonly Action<Vector2> sent;
    private readonly Action closed;
    private readonly float scale;
    private readonly float reach = 8f;
    private readonly Color police = new(0.35f, 0.6f, 1f);
    private readonly Color tribute = new(0.95f, 0.5f, 0.1f);
    private readonly Color pond = new(0.2f, 0.36f, 0.5f);
    private Control canvas = null!;
    private Label named = null!;
    private ImageTexture picture = null!;
    private string drawn = string.Empty;
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="MapPanel"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="projection">The map's projection.</param>
    /// <param name="shore">Where water ends.</param>
    /// <param name="identities">The cult's colours.</param>
    /// <param name="crowds">Who is in view.</param>
    /// <param name="headquarters">The cult's home.</param>
    /// <param name="unlocks">What is in view.</param>
    /// <param name="missions">What missions are called.</param>
    /// <param name="described">Gets what is said of somebody under the pointer.</param>
    /// <param name="view">Gets the corners of what the camera shows, in grid positions, going round.</param>
    /// <param name="chosen">Gets whose page is open, or -1.</param>
    /// <param name="picked">What a click on a grid position does, given whoever or whatever place is under it.</param>
    /// <param name="sent">What a right-click on one does.</param>
    /// <param name="closed">What closing does.</param>
    public MapPanel(IGameSession session, IMapProjection projection, IShoreline shore, IIdentityCatalog identities, ICrowds crowds, IHeadquarters headquarters, IUnlocks unlocks, IMissionCatalog missions, Func<Person, string> described, Func<Vector2[]> view, Func<int> chosen, Action<Vector2, Person?, Site?> picked, Action<Vector2> sent, Action closed)
    {
        this.session = session;
        scale = session.Town.Quarters.Count > 0 ? 2f : 3f;
        this.projection = projection;
        this.shore = shore;
        this.identities = identities;
        this.crowds = crowds;
        this.headquarters = headquarters;
        this.unlocks = unlocks;
        this.missions = missions;
        this.described = described;
        this.chosen = chosen;
        this.view = view;
        this.picked = picked;
        this.sent = sent;
        this.closed = closed;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        ColorRect shade = new() { Color = new Color(0.02f, 0.01f, 0.04f, 0.55f), MouseFilter = MouseFilterEnum.Stop };
        AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        CenterContainer center = new();
        shade.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        PanelContainer panel = new();
        center.AddChild(panel);
        VBoxContainer column = panel.Column(8);

        HBoxContainer header = column.Row();
        header.Heading(session.State.Locale == Locale.City ? "The City" : "Pine Valley");
        header.Help("Click to look there and open who or what is under the pointer, right-click to walk there.");
        header.Action("Close", closed, tooltip: "Close (N or Esc)");
        column.Rule();

        TownMap town = session.Town;
        canvas = new Control { CustomMinimumSize = (Vector2)projection.SizeOf(town) * scale, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        canvas.Draw += Paint;
        canvas.GuiInput += Point;
        column.AddChild(canvas);

        HBoxContainer legend = column.Row(14);
        Key(legend, Colors.White, session.State.Prophet.Name);
        Key(legend, Colors.Gold, "Home and holdings");
        if (session.State.Cult.Protected.Count > 0)
        {
            Key(legend, tribute, "Paying protection");
        }

        if (unlocks.Has(Feature.Prospects))
        {
            Key(legend, Palette.Good, "People you know");
        }

        if (unlocks.Has(Feature.Followers))
        {
            Key(legend, Palette.Omen, "Faithful");
            if (session.State.Followers.Any(Laid))
            {
                Key(legend, Palette.Omen.Darkened(0.55f), "Jailed or hurt");
            }
        }

        if (unlocks.Has(Feature.Heat))
        {
            Key(legend, police, "Police");
        }

        Key(legend, Palette.Bad, "Errands and fights");
        named = column.Text(string.Empty, "Faint");
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        // The ground is only painted again when the cult's holdings change.
        string holdings = $"{session.State.Cult.SanctumLevel}|{string.Join(',', session.State.Controlled)}|{string.Join(',', session.State.Cult.Protected)}|{session.State.Cult.Billboards.Count}";
        if (holdings != drawn)
        {
            drawn = holdings;
            picture = Render();
        }

        canvas.QueueRedraw();
    }

    private void Key(Container legend, Color color, string words)
    {
        HBoxContainer entry = legend.Row(5);
        entry.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        entry.AddChild(new ColorRect { Color = color, CustomMinimumSize = new Vector2(9, 9), SizeFlagsVertical = SizeFlags.ShrinkCenter });
        entry.Tag(words, "Faint");
    }

    private void Point(InputEvent @event)
    {
        TownMap town = session.Town;
        switch (@event)
        {
            case InputEventMouseMotion motion:
                named.Text = Under(town, motion.Position) ?? string.Empty;
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click:
                Vector2 grid = projection.ToGrid(town, click.Position / scale);
                if (!town.Playable.Contains(GridCell.At(grid)))
                {
                    break;
                }

                if (click.ButtonIndex == MouseButton.Right)
                {
                    sent(grid);
                }
                else
                {
                    (Person? person, Site? site) = Chosen(town, click.Position);
                    picked(grid, person, site);
                }

                break;
            default:
                break;
        }
    }

    // Marks lie over the ground, so whichever is drawn on top is named first.
    private string? Under(TownMap town, Vector2 pointer)
    {
        GameState state = session.State;
        bool Near(Vector2 grid)
            => At(town, grid).DistanceTo(pointer) <= reach;

        if (state.Skirmishes.FirstOrDefault(skirmish => Near(town.Sites[skirmish.Site].Entrance.Center)) is Skirmish fight)
        {
            return $"Fight at {headquarters.NameOf(town.Sites[fight.Site])}";
        }

        if (state.Missions.FirstOrDefault(mission => Near(town.Sites[mission.Site].Entrance.Center)) is Mission errand)
        {
            string here = Near(state.Prophet.Position) ? $", {state.Prophet.Name}" : string.Empty;
            return $"{missions.Get(errand.Kind).Name} at {headquarters.NameOf(town.Sites[errand.Site])}{here}";
        }

        if (Near(state.Prophet.Position))
        {
            return described(state.Prophet);
        }

        if (Marked(town, pointer) is Person marked)
        {
            return described(marked);
        }

        return town.SiteAt(GridCell.At(projection.ToGrid(town, pointer / scale))) is Site site ? headquarters.NameOf(site) : null;
    }

    // Whoever or whatever a click picks, in the order they are named: where a fight or errand is, then a person, then a place.
    private (Person? Person, Site? Site) Chosen(TownMap town, Vector2 pointer)
    {
        GameState state = session.State;
        bool Near(Vector2 grid)
            => At(town, grid).DistanceTo(pointer) <= reach;

        int busy = state.Skirmishes.Select(skirmish => skirmish.Site)
            .Concat(state.Missions.Select(mission => mission.Site))
            .Where(site => Near(town.Sites[site].Entrance.Center))
            .DefaultIfEmpty(-1)
            .First();
        if (busy >= 0)
        {
            return (null, town.Sites[busy]);
        }

        Person? person = Near(state.Prophet.Position) ? state.Prophet : Marked(town, pointer);
        return person is not null ? (person, null) : (null, town.SiteAt(GridCell.At(projection.ToGrid(town, pointer / scale))));
    }

    private Person? Marked(TownMap town, Vector2 pointer)
        => session.State.People
            .Where(person => Shade(person) is not null && At(town, person.Position).DistanceTo(pointer) <= reach)
            .MinBy(person => At(town, person.Position).DistanceSquaredTo(pointer));

    private bool Laid(Person person)
        => person.JailedUntil > session.State.Minutes || person.HurtUntil > session.State.Minutes;

    // The colour of somebody's mark, or null for those the map leaves out.
    private Color? Shade(Person person)
        => person.IsProphet || person.Gone ? null
            : person.IsFollower ? Laid(person) ? Palette.Omen.Darkened(0.55f) : Palette.Omen
            : person.Role == Role.Officer && unlocks.Has(Feature.Heat) && crowds.Visible(person) ? police
            : person.Known && unlocks.Has(Feature.Prospects) ? Palette.Good
            : null;

    private Vector2 At(TownMap town, Vector2 grid)
        => projection.ToMap(town, grid) * scale;

    private ImageTexture Render()
    {
        TownMap town = session.Town;
        Vector2I size = projection.SizeOf(town);
        Image image = Image.CreateEmpty(size.X, size.Y, false, Image.Format.Rgba8);
        Color cloth = identities.Of(session.State.Identity.Cloth);
        for (int y = 0; y < size.Y; y++)
        {
            for (int x = 0; x < size.X; x++)
            {
                Vector2 point = projection.ToGrid(town, new Vector2(x + 0.5f, y + 0.5f));
                GridCell cell = GridCell.At(point);
                if (town.Playable.Contains(cell))
                {
                    // Water has the same rounded edge here as in the world.
                    image.SetPixel(x, y, ColorOf(town, cell, cloth, shore.Depth(town, point) > 0));
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private Color ColorOf(TownMap town, GridCell cell, Color cloth, bool wet)
    {
        if (town.SiteAt(cell) is Site site)
        {
            bool home = site.Id == town.Base(session.State.Cult.SanctumLevel).Id;
            bool held = session.State.Controlled.Contains(site.Id) || session.State.Cult.Billboards.Contains(site.Id);
            bool paying = session.State.Cult.Protected.Contains(site.Id);
            if (home || held || paying)
            {
                // The home wears the cult's colour inside a gold edge, so it can be told from what it holds.
                bool edge = town.SiteAt(cell.Offset(1, 0)) != site || town.SiteAt(cell.Offset(-1, 0)) != site || town.SiteAt(cell.Offset(0, 1)) != site || town.SiteAt(cell.Offset(0, -1)) != site;
                return home ? edge ? Colors.Gold : cloth.Lightened(0.15f) : held ? Colors.Gold.Darkened(edge ? 0f : 0.25f) : tribute;
            }

            if (!site.Type.Outdoor)
            {
                return new Color(0.56f, 0.43f, 0.36f);
            }
        }

        if (wet)
        {
            return pond;
        }

        return town.GroundAt(cell) switch
        {
            Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast => new Color(0.2f, 0.19f, 0.21f),
            Ground.CrossingX or Ground.CrossingY => new Color(0.34f, 0.33f, 0.34f),
            Ground.Sidewalk or Ground.Plaza => new Color(0.52f, 0.5f, 0.46f),
            Ground.Dirt or Ground.Path or Ground.Soil => new Color(0.46f, 0.37f, 0.26f),
            Ground.Concrete or Ground.Parking or Ground.Aisle => new Color(0.38f, 0.37f, 0.38f),
            // What the water leaves dry of its cells is grass.
            Ground.Lawn or Ground.Water => new Color(0.29f, 0.4f, 0.22f),
            _ => new Color(0.23f, 0.33f, 0.2f),
        };
    }

    private void Paint()
    {
        TownMap town = session.Town;
        GameState state = session.State;
        if (picture is null)
        {
            return;
        }

        canvas.DrawTextureRect(picture, new Rect2(Vector2.Zero, canvas.CustomMinimumSize), false);

        foreach (Person person in state.People)
        {
            if (Shade(person) is Color shown)
            {
                Dot(town, person.Position, shown, 3.5f);
            }
        }

        Dot(town, state.Prophet.Position, Colors.White, 5.5f);
        if (chosen() is int id and >= 0 && state.People[id] is Person marked && (Shade(marked) is not null || marked.IsProphet))
        {
            canvas.DrawArc(At(town, marked.Position), 8f, 0f, Mathf.Tau, 20, Colors.White, 1.5f);
        }

        // Over the prophet, and wide enough there to ring their dot, since they often go along.
        foreach (Mission mission in state.Missions)
        {
            Vector2 door = town.Sites[mission.Site].Entrance.Center;
            Diamond(town, door, Palette.Bad, At(town, door).DistanceTo(At(town, state.Prophet.Position)) <= reach ? 11f : 6f);
        }

        foreach (Skirmish skirmish in state.Skirmishes)
        {
            Diamond(town, town.Sites[skirmish.Site].Entrance.Center, Palette.Bad, 8f + (3f * MathF.Abs(MathF.Sin((float)time * 4f))));
        }

        Vector2[] corners = [.. view().Select(corner => (projection.ToMap(town, corner) * scale).Clamp(Vector2.Zero, canvas.CustomMinimumSize))];
        canvas.DrawPolyline([.. corners, corners[0]], new Color(1, 1, 1, 0.6f), 1f);
    }

    private void Dot(TownMap town, Vector2 grid, Color color, float radius)
    {
        Vector2 at = At(town, grid);
        canvas.DrawCircle(at, radius + 1.5f, new Color(0.05f, 0.03f, 0.07f));
        canvas.DrawCircle(at, radius, color);
    }

    private void Diamond(TownMap town, Vector2 grid, Color color, float size)
    {
        Vector2 at = At(town, grid);
        Vector2[] shape = [at + new Vector2(0, -size), at + new Vector2(size, 0), at + new Vector2(0, size), at + new Vector2(-size, 0), at + new Vector2(0, -size)];
        canvas.DrawPolyline(shape, new Color(0.05f, 0.03f, 0.07f), 4f);
        canvas.DrawPolyline(shape, color, 2f);
    }
}
