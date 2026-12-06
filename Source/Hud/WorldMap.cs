namespace Markwardt.CultManager;

/// <summary>
/// The world as a picture that fills the screen, with a large landmark for every place the cult knows of. Clicking the valley
/// or the city looks at it; clicking any other place opens a small card to act on it. The map starts as little more than
/// the two towns on a road and is filled in as the climb goes on, the rest of the land lying in fog until then.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class WorldMap : Control
{
    private readonly IGameSession session;
    private readonly IAtlas atlas;
    private readonly ITravel travel;
    private readonly IConquest conquest;
    private readonly IShelf shelf;
    private readonly Action closed;
    private readonly Vector2 landSize = new(640, 360);
    private readonly int landmarkSize = 64;
    private readonly List<Node> built = [];
    private ColorRect sea = null!;
    private TextureRect land = null!;
    private TextureRect fog = null!;
    private Control roads = null!;
    private Control marks = null!;
    private Button close = null!;
    private PanelContainer? card;
    private Destination? opened;
    private string drawn = string.Empty;
    private Rect2 area;
    private double time;

    /// <summary>
    /// Initializes a new instance of the <see cref="WorldMap"/> class.
    /// </summary>
    /// <param name="session">The game.</param>
    /// <param name="atlas">The places.</param>
    /// <param name="travel">Journeys and looking.</param>
    /// <param name="conquest">What can be done to a place.</param>
    /// <param name="shelf">The assets.</param>
    /// <param name="closed">What closing does.</param>
    public WorldMap(IGameSession session, IAtlas atlas, ITravel travel, IConquest conquest, IShelf shelf, Action closed)
    {
        this.session = session;
        this.atlas = atlas;
        this.travel = travel;
        this.conquest = conquest;
        this.shelf = shelf;
        this.closed = closed;
    }

    /// <inheritdoc />
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        sea = new ColorRect { Color = new Color(0.07f, 0.09f, 0.15f), MouseFilter = MouseFilterEnum.Stop };
        AddChild(sea);
        sea.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        sea.GuiInput += Background;
        land = new TextureRect { Texture = shelf.Get<Texture2D>(TextureKeys.Terrain), TextureFilter = TextureFilterEnum.Nearest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(land);
        fog = new TextureRect { TextureFilter = TextureFilterEnum.Linear, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(fog);
        roads = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(roads);
        roads.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        roads.Draw += Roads;
        marks = new Control { MouseFilter = MouseFilterEnum.Ignore };
        AddChild(marks);
        marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        marks.Draw += Marks;
        close = new() { Text = "X", TooltipText = "Close (O or Esc)", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(32, 28) };
        close.Pressed += closed;
        AddChild(close);
        close.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight, LayoutPresetMode.Minsize, 14);
        Resized += () => drawn = string.Empty;
    }

    /// <inheritdoc />
    public override void _Process(double delta)
    {
        time += delta;
        string signature = Signature();
        if (signature != drawn)
        {
            drawn = signature;
            Rebuild();
        }

        roads.QueueRedraw();
        marks.QueueRedraw();
    }

    private int Level
        => session.State.Level;

    private bool Shown(Waypoint place)
        => Level >= place.Reveal && (place.Kind != WaypointKind.RivalTown || session.State.Conquest.Rivals[place.Rival].HomeKnown);

    private IEnumerable<Waypoint> Places
        => atlas.All.Where(Shown);

    private string Signature()
    {
        ConquestState war = session.State.Conquest;
        string places = string.Join(',', Places.Select(place => $"{place.Destination}{travel.Present(place.Destination)}{travel.ViewRefusal(place.Destination)}{travel.Refusal(place.Destination)}"));
        string acts = opened is Destination open ? $"{open}|{conquest.OutpostRefusal(open)}|{AssaultRefusal(open)}|{travel.Party}" : string.Empty;
        return $"{Size}|{session.State.Locale}|{places}|{string.Join(',', war.Claimed)}|{string.Join(',', war.Rivals.Select(rival => $"{rival.HomeKnown}{rival.Destroyed}{rival.Strength}"))}|{acts}";
    }

    private string? AssaultRefusal(Destination destination)
        => atlas.Get(destination) is { Kind: WaypointKind.RivalTown } town ? conquest.AssaultRefusal(town.Rival) : null;

    private void Layout()
    {
        float scale = MathF.Min(Size.X / landSize.X, Size.Y / landSize.Y);
        Vector2 size = landSize * scale;
        area = new Rect2((Size - size) / 2, size);
        land.Position = area.Position;
        land.Size = area.Size;
        fog.Position = area.Position;
        fog.Size = area.Size;
    }

    private Vector2 At(Waypoint place)
        => area.Position + (place.Spot * area.Size);

    private float Zoom
        => area.Size.X / landSize.X;

    private void Rebuild()
    {
        Layout();
        foreach (Node node in built)
        {
            if (GodotObject.IsInstanceValid(node))
            {
                node.QueueFree();
            }
        }

        built.Clear();
        card = null;
        List<Waypoint> shown = [.. Places];
        fog.Texture = Fog(shown);
        foreach (Waypoint place in shown)
        {
            Landmark(place);
        }

        MoveChild(marks, -1);
        if (opened is Destination open && shown.Any(place => place.Destination == open))
        {
            Card(atlas.Get(open));
        }
        else
        {
            opened = null;
        }

        MoveChild(close, -1);
    }

    private ImageTexture Fog(List<Waypoint> shown)
    {
        int columns = 96;
        int rows = 54;
        Image image = Image.CreateEmpty(columns, rows, false, Image.Format.Rgba8);
        Waypoint valley = atlas.Get(Destination.PineValley);
        Waypoint city = atlas.Get(Destination.City);
        List<(Vector2 From, Vector2 To)> clear = [.. shown.Select(place => (place.Spot, Hub(place, valley, city).Spot))];
        float aspect = landSize.X / landSize.Y;
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < columns; x++)
            {
                Vector2 point = new((x + 0.5f) / columns, (y + 0.5f) / rows);
                float near = clear.Count == 0 ? 1f : clear.Min(segment => Distance(point, segment.From, segment.To, aspect));
                float thick = Math.Clamp((near - 0.13f) / 0.2f, 0f, 1f);
                thick = thick * thick * (3 - (2 * thick));
                image.SetPixel(x, y, new Color(0.04f, 0.05f, 0.1f, thick * 0.9f));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    private Waypoint Hub(Waypoint place, Waypoint valley, Waypoint city)
        => place.Kind == WaypointKind.RivalTown ? city : valley;

    private float Distance(Vector2 point, Vector2 from, Vector2 to, float aspect)
    {
        Vector2 stretch = new(aspect, 1);
        Vector2 a = from * stretch;
        Vector2 b = to * stretch;
        Vector2 p = point * stretch;
        Vector2 along = b - a;
        float length = along.LengthSquared();
        float t = length < 0.0001f ? 0f : Math.Clamp((p - a).Dot(along) / length, 0f, 1f);
        return p.DistanceTo(a + (along * t));
    }

    private void Landmark(Waypoint place)
    {
        float scale = Zoom;
        float size = landmarkSize * scale;
        Vector2 centre = At(place);
        int index = place.Destination switch
        {
            Destination.PineValley => 0,
            Destination.City => 1,
            Destination.HollowFarm => 2,
            Destination.BlackwaterLake => 3,
            Destination.OldQuarry => 4,
            Destination.RidgeLookout => 5,
            Destination.CrossroadsMarket => 6,
            Destination.Emberfall => 7,
            Destination.Saltmere => 8,
            _ => 9,
        };
        bool destroyed = place.Kind == WaypointKind.RivalTown && session.State.Conquest.Rivals[place.Rival].Destroyed;
        AtlasTexture picture = new() { Atlas = shelf.Get<Texture2D>(TextureKeys.Landmarks), Region = new Rect2((index % 5) * landmarkSize, (index / 5) * landmarkSize, landmarkSize, landmarkSize) };
        TextureRect sprite = new() { Texture = picture, TextureFilter = TextureFilterEnum.Nearest, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(size, size), Position = centre - new Vector2(size / 2, size * 0.78f), Modulate = destroyed ? new Color(0.5f, 0.5f, 0.55f) : Colors.White };
        AddChild(sprite);
        built.Add(sprite);
        Button hit = new() { Flat = true, FocusMode = FocusModeEnum.None, Size = new Vector2(size * 0.9f, size * 0.85f), Position = sprite.Position + new Vector2(size * 0.05f, size * 0.05f), MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = Tip(place) };
        hit.AddThemeStyleboxOverride("hover", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.1f), CornerRadiusBottomLeft = 8, CornerRadiusBottomRight = 8, CornerRadiusTopLeft = 8, CornerRadiusTopRight = 8 });
        hit.AddThemeStyleboxOverride("pressed", new StyleBoxFlat { BgColor = new Color(1, 1, 1, 0.18f) });
        hit.Pressed += () => Clicked(place);
        AddChild(hit);
        built.Add(hit);
        Label name = new() { Text = place.Name, HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, Size = new Vector2(220, 24), Position = new Vector2(centre.X - 110, centre.Y + (size * 0.22f)) };
        name.AddThemeFontSizeOverride("font_size", 18);
        name.AddThemeColorOverride("font_color", Palette.Bone);
        name.AddThemeColorOverride("font_outline_color", new Color(0.05f, 0.04f, 0.08f));
        name.AddThemeConstantOverride("outline_size", 6);
        AddChild(name);
        built.Add(name);
        if (place.Kind is WaypointKind.Home or WaypointKind.City && !travel.Present(place.Destination))
        {
            Button go = new() { Text = $"Go there ({place.Hours} hours)", FocusMode = FocusModeEnum.None, Disabled = travel.Refusal(place.Destination) is not null, TooltipText = travel.Refusal(place.Destination) ?? "You go yourself, with the Acolytes and High Priests at your side. The rest of the faithful stay where they are.", CustomMinimumSize = new Vector2(150, 0) };
            go.Pressed += () =>
            {
                travel.Go(place.Destination);
                closed();
            };
            AddChild(go);
            go.Position = new Vector2(centre.X + (size * 0.5f) + 6, centre.Y - (size * 0.4f));
            built.Add(go);
        }
    }

    private string Tip(Waypoint place)
    {
        string head = $"{place.Name}: {place.Blurb}";
        string how = place.Kind switch
        {
            WaypointKind.Home or WaypointKind.City when LocaleOf(place) == session.State.Locale => "You are looking at it. Click to close the map.",
            WaypointKind.Home or WaypointKind.City => travel.ViewRefusal(place.Destination) ?? "Click to look at it.",
            _ => "Click to see what can be done.",
        };
        return $"{head} {how}".Wrapped;
    }

    private void Clicked(Waypoint place)
    {
        if (place.Kind is WaypointKind.Home or WaypointKind.City)
        {
            if (travel.ViewRefusal(place.Destination) is null)
            {
                travel.View(place.Destination);
                closed();
            }
            else if (LocaleOf(place) == session.State.Locale)
            {
                closed();
            }

            return;
        }

        opened = opened == place.Destination ? null : place.Destination;
        drawn = string.Empty;
    }

    private Locale LocaleOf(Waypoint place)
        => place.Kind == WaypointKind.City ? Locale.City : Locale.Valley;

    private void Background(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true } && opened is not null)
        {
            opened = null;
            drawn = string.Empty;
        }
    }

    private void Card(Waypoint place)
    {
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(280, 0) };
        VBoxContainer column = panel.Column(6);
        HBoxContainer top = column.Row();
        top.Line(place.Name, "Section");
        ConquestState war = session.State.Conquest;
        if (place.Kind == WaypointKind.Outpost)
        {
            if (war.Claimed.Contains(place.Destination))
            {
                top.Tag("Yours", "Faint");
                column.Note($"It sends in {place.Yield} each day.", Palette.Good);
            }
            else
            {
                column.Note(place.Blurb);
                string price = $"{place.Funds.AsFunds} and {place.Supplies}{Icon.Supplies.Glyph}";
                column.Action($"Claim it: {price} ({place.Hours * 2} hours there and back)", () => conquest.Outpost(place.Destination), conquest.OutpostRefusal(place.Destination), $"You go yourself, put the place in order and leave it in the hands of somebody trusted. It then sends in {place.Yield} each day for good.").SizeFlagsHorizontal = SizeFlags.ExpandFill;
            }
        }
        else
        {
            RivalState rival = war.Rivals[place.Rival];
            RivalCult cult = atlas.Rivals[place.Rival];
            column.Note(place.Blurb);
            if (rival.Destroyed)
            {
                column.Note($"{cult.Name} are finished.", Palette.Good);
            }
            else
            {
                column.Note($"{cult.Name}: strength {rival.Strength}").Explain(cult.Blurb);
                ConquestPrice price = conquest.Price(ConquestAct.Assault);
                column.Action($"Storm it: {price.Words()}", () => conquest.Assault(place.Rival), conquest.AssaultRefusal(place.Rival), $"Your strongest, up to {price.Max} with you at their head, march on {place.Name} and meet their host on the road. Win, and the cult is destroyed and the districts it held in the city fall open. Needs {price.Team} free people.").SizeFlagsHorizontal = SizeFlags.ExpandFill;
            }
        }

        AddChild(panel);
        built.Add(panel);
        card = panel;
        Vector2 centre = At(place);
        float size = landmarkSize * Zoom;
        Vector2 want = new(centre.X + (size * 0.5f) + 8, centre.Y - (size * 0.5f));
        Vector2 extent = panel.GetCombinedMinimumSize();
        if (want.X + extent.X > Size.X - 8)
        {
            want.X = centre.X - (size * 0.5f) - 8 - extent.X;
        }

        panel.Position = new Vector2(Math.Clamp(want.X, 8, Math.Max(8, Size.X - extent.X - 8)), Math.Clamp(want.Y, 8, Math.Max(8, Size.Y - extent.Y - 8)));
    }

    private void Roads()
    {
        if (area.Size.X <= 0)
        {
            return;
        }

        Waypoint valley = atlas.Get(Destination.PineValley);
        Waypoint city = atlas.Get(Destination.City);
        List<Waypoint> shown = [.. Places];
        foreach (Waypoint place in shown.Where(place => place.Kind is not (WaypointKind.Home)))
        {
            Waypoint hub = Hub(place, valley, city);
            bool main = place.Kind == WaypointKind.City;
            Color road = main ? new Color(0.93f, 0.78f, 0.38f, 0.95f) : place.Kind == WaypointKind.RivalTown ? new Color(0.8f, 0.3f, 0.3f, 0.7f) : new Color(0.85f, 0.8f, 0.65f, 0.7f);
            roads.DrawDashedLine(At(hub), At(place), new Color(0.1f, 0.07f, 0.06f, 0.6f), (main ? 5 : 3) + 2, 10 * Zoom);
            roads.DrawDashedLine(At(hub), At(place), road, main ? 5 : 3, 10 * Zoom);
        }
    }

    private void Marks()
    {
        if (area.Size.X <= 0)
        {
            return;
        }

        float size = landmarkSize * Zoom;
        foreach (Waypoint place in Places)
        {
            Vector2 centre = At(place);
            bool viewed = place.Kind is WaypointKind.Home or WaypointKind.City && LocaleOf(place) == session.State.Locale;
            if (viewed)
            {
                float pulse = 0.55f + (0.25f * MathF.Sin((float)time * 3f));
                marks.DrawArc(centre + new Vector2(0, size * 0.04f), size * 0.5f, 0, Mathf.Tau, 48, new Color(0.95f, 0.8f, 0.4f, pulse), 3);
            }

            if (place.Kind is WaypointKind.Home or WaypointKind.City && travel.Present(place.Destination))
            {
                float bob = MathF.Sin((float)time * 4f) * 3;
                Vector2 above = centre - new Vector2(0, (size * 0.78f) + 10 + bob);
                marks.DrawColoredPolygon([above + new Vector2(-9, -12), above + new Vector2(9, -12), above], new Color(0.08f, 0.05f, 0.08f));
                marks.DrawColoredPolygon([above + new Vector2(-6, -10), above + new Vector2(6, -10), above + new Vector2(0, -2)], new Color(1f, 0.82f, 0.35f));
            }

            if (place.Kind == WaypointKind.Outpost && session.State.Conquest.Claimed.Contains(place.Destination))
            {
                Vector2 pole = centre - new Vector2(size * 0.3f, size * 0.72f);
                marks.DrawLine(pole, pole - new Vector2(0, 22), new Color(0.1f, 0.07f, 0.06f), 3);
                marks.DrawColoredPolygon([pole - new Vector2(0, 22), pole - new Vector2(0, 10), pole + new Vector2(14, -16)], Palette.Good);
            }

            if (place.Kind == WaypointKind.RivalTown && session.State.Conquest.Rivals[place.Rival].Destroyed)
            {
                Vector2 mark = centre - new Vector2(0, size * 0.4f);
                marks.DrawLine(mark - new Vector2(14, 14), mark + new Vector2(14, 14), Palette.Bad, 5);
                marks.DrawLine(mark - new Vector2(-14, 14), mark + new Vector2(-14, 14), Palette.Bad, 5);
            }
        }
    }
}
