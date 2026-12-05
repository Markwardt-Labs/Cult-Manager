namespace Markwardt.CultManager;

/// <summary>
/// The whole town at a glance: where the cult's people are and what they are about. A click looks there and a right-click
/// walks there.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class MapPanel : Control
{
    private readonly IGameSession session;
    private readonly IMapProjection projection;
    private readonly IIdentityCatalog identities;
    private readonly ICrowds crowds;
    private readonly IHeadquarters headquarters;
    private readonly IUnlocks unlocks;
    private readonly Func<Vector2[]> view;
    private readonly Action<Vector2> picked;
    private readonly Action<Vector2> sent;
    private readonly Action closed;
    private readonly float scale = 3f;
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
    /// <param name="identities">The cult's colours.</param>
    /// <param name="crowds">Who is in view.</param>
    /// <param name="headquarters">The cult's home.</param>
    /// <param name="unlocks">What is in view.</param>
    /// <param name="view">Gets the corners of what the camera shows, in grid positions, going round.</param>
    /// <param name="picked">What a click on a grid position does.</param>
    /// <param name="sent">What a right-click on one does.</param>
    /// <param name="closed">What closing does.</param>
    public MapPanel(IGameSession session, IMapProjection projection, IIdentityCatalog identities, ICrowds crowds, IHeadquarters headquarters, IUnlocks unlocks, Func<Vector2[]> view, Action<Vector2> picked, Action<Vector2> sent, Action closed)
    {
        this.session = session;
        this.projection = projection;
        this.identities = identities;
        this.crowds = crowds;
        this.headquarters = headquarters;
        this.unlocks = unlocks;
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
        header.Heading("Pine Valley");
        header.Action("Close", closed, tooltip: "Close (N or Esc)");

        TownMap town = session.Town;
        canvas = new Control { CustomMinimumSize = (Vector2)projection.SizeOf(town) * scale, TextureFilter = TextureFilterEnum.Nearest, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand };
        canvas.Draw += Paint;
        canvas.GuiInput += Point;
        column.AddChild(canvas);

        HBoxContainer legend = column.Row(14);
        Key(legend, Colors.White, session.State.Prophet.Name);
        Key(legend, Colors.Gold, "Home and holdings");
        if (unlocks.Has(Feature.Prospects))
        {
            Key(legend, Palette.Good, "People you know");
        }

        if (unlocks.Has(Feature.Followers))
        {
            Key(legend, Palette.Omen, "Faithful");
        }

        if (unlocks.Has(Feature.Heat))
        {
            Key(legend, new Color(0.35f, 0.6f, 1f), "Police");
        }

        Key(legend, Palette.Bad, "Errands and fights");
        named = column.Text("Click to look there, right-click to walk there.", "Faint");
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
                Vector2 under = projection.ToGrid(town, motion.Position / scale);
                named.Text = town.SiteAt(GridCell.At(under)) is Site site ? headquarters.NameOf(site) : "Click to look there, right-click to walk there.";
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } click:
                Vector2 grid = projection.ToGrid(town, click.Position / scale);
                if (town.Has(GridCell.At(grid)))
                {
                    (click.ButtonIndex == MouseButton.Left ? picked : sent)(grid);
                }

                break;
            default:
                break;
        }
    }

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
                GridCell cell = GridCell.At(projection.ToGrid(town, new Vector2(x + 0.5f, y + 0.5f)));
                if (town.Has(cell))
                {
                    image.SetPixel(x, y, ColorOf(town, cell, cloth));
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private Color ColorOf(TownMap town, GridCell cell, Color cloth)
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
                return home ? edge ? Colors.Gold : cloth.Lightened(0.15f) : held ? Colors.Gold.Darkened(edge ? 0f : 0.25f) : new Color(0.72f, 0.45f, 0.2f);
            }

            if (!site.Type.Outdoor)
            {
                return new Color(0.56f, 0.43f, 0.36f);
            }
        }

        return town.GroundAt(cell) switch
        {
            Ground.Asphalt or Ground.YellowSouth or Ground.YellowEast or Ground.DashSouth or Ground.DashEast => new Color(0.2f, 0.19f, 0.21f),
            Ground.CrossingX or Ground.CrossingY => new Color(0.34f, 0.33f, 0.34f),
            Ground.Sidewalk or Ground.Plaza => new Color(0.52f, 0.5f, 0.46f),
            Ground.Water => new Color(0.2f, 0.36f, 0.5f),
            Ground.Dirt or Ground.Path or Ground.Soil => new Color(0.46f, 0.37f, 0.26f),
            Ground.Concrete or Ground.Parking or Ground.Aisle => new Color(0.38f, 0.37f, 0.38f),
            Ground.Lawn => new Color(0.29f, 0.4f, 0.22f),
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

        foreach (Person person in state.People.Where(person => !person.IsProphet && !person.Gone))
        {
            Color? color = person.IsFollower ? Palette.Omen
                : person.Role == Role.Officer && unlocks.Has(Feature.Heat) && crowds.Visible(person) ? new Color(0.35f, 0.6f, 1f)
                : person.Known && unlocks.Has(Feature.Prospects) ? Palette.Good
                : null;
            if (color is Color shown)
            {
                Dot(town, person.Position, shown, 3.5f);
            }
        }

        foreach (Mission mission in state.Missions)
        {
            Vector2 at = town.Sites[mission.Site].Entrance.Center;
            Diamond(town, at, Palette.Bad, 6f);
        }

        foreach (Skirmish skirmish in state.Skirmishes)
        {
            Diamond(town, town.Sites[skirmish.Site].Entrance.Center, Palette.Bad, 8f + (3f * MathF.Abs(MathF.Sin((float)time * 4f))));
        }

        Dot(town, state.Prophet.Position, Colors.White, 5.5f);

        Vector2[] corners = [.. view().Select(corner => (projection.ToMap(town, corner) * scale).Clamp(Vector2.Zero, canvas.CustomMinimumSize))];
        canvas.DrawPolyline([.. corners, corners[0]], new Color(1, 1, 1, 0.6f), 1f);
    }

    private void Dot(TownMap town, Vector2 grid, Color color, float radius)
    {
        Vector2 at = projection.ToMap(town, grid) * scale;
        canvas.DrawCircle(at, radius + 1.5f, new Color(0.05f, 0.03f, 0.07f));
        canvas.DrawCircle(at, radius, color);
    }

    private void Diamond(TownMap town, Vector2 grid, Color color, float size)
    {
        Vector2 at = projection.ToMap(town, grid) * scale;
        Vector2[] shape = [at + new Vector2(0, -size), at + new Vector2(size, 0), at + new Vector2(0, size), at + new Vector2(-size, 0), at + new Vector2(0, -size)];
        canvas.DrawPolyline(shape, new Color(0.05f, 0.03f, 0.07f), 4f);
        canvas.DrawPolyline(shape, color, 2f);
    }
}
