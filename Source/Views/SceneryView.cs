namespace Markwardt.CultManager;

/// <summary>
/// Everything that stands still: buildings, props, lamp glow, and the changes the cult makes to them.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class SceneryView
{
    private readonly IShelf shelf;
    private readonly ILivery livery;
    private readonly IGameSession session;
    private readonly IIsometricProjection projection;
    private readonly IBuildingLights building;
    private readonly Node entities;
    private readonly List<StandingThing> things = [];
    private readonly Dictionary<int, StandingThing> billboards = [];
    private readonly HashSet<StandingThing> faded = [];
    private readonly List<Sprite2D> glows = [];
    private readonly Dictionary<int, ShaderMaterial> panes = [];
    private readonly Dictionary<int, float> lights = [];
    // Asking a texture for its pixels copies them, and most things standing share a handful of pictures.
    private readonly Dictionary<Texture2D, Image> pixels = [];
    private readonly Texture2D glow;
    private readonly Node floor;
    private readonly Dictionary<int, StandingThing> buildings = [];
    private readonly List<StandingThing> hiding = [];
    private int hidden = -1;
    private StandingThing sanctum = null!;
    private readonly Dictionary<Upgrade, StandingThing> annexes = [];
    private readonly Dictionary<PublicWork, StandingThing> works = [];
    private readonly Dictionary<int, StandingThing> stalls = [];
    private readonly IAlmanac almanac;
    private readonly HeldDecor decor;
    private int sanctumLevel;
    private int sanctumRooms;

    /// <summary>
    /// Initializes a new instance of the <see cref="SceneryView"/> class and stands the town up.
    /// </summary>
    /// <param name="shelf">Assets.</param>
    /// <param name="session">The game.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="floor">The layer for flat things.</param>
    /// <param name="entities">The y-sorted layer.</param>
    /// <param name="livery">The pictures in the cult's colours.</param>
    /// <param name="building">Which buildings have their lights on.</param>
    /// <param name="almanac">The calendar, which says when the market is on.</param>
    public SceneryView(IShelf shelf, IGameSession session, IIsometricProjection projection, Node floor, Node entities, ILivery livery, IBuildingLights building, IAlmanac almanac)
    {
        this.almanac = almanac;
        this.building = building;
        this.shelf = shelf;
        this.livery = livery;
        this.session = session;
        this.projection = projection;
        this.entities = entities;
        this.floor = floor;
        glow = new Glare().Texture;
        decor = new HeldDecor(session, projection, livery, entities);
        Sheet = new PropSheet(livery);
        Glass = new ShaderMaterial { Shader = shelf.Get<Shader>(OtherKeys.Windows) };
        foreach (Site site in session.Town.Sites.Where(site => !site.Type.Outdoor))
        {
            Texture2D picture = site.Kind == SiteKind.Headquarters ? Home() : shelf.Get<Texture2D>(TextureKeys.Site(site.Kind, site.Look, site.Type.Metropolitan));
            StandingThing thing = Stand(site.Id, picture, site.Origin, site.Type.Width, site.Type.Depth, shaded: site.Kind != SiteKind.Headquarters);
            buildings[site.Id] = thing;
            if (site.Kind == SiteKind.Headquarters)
            {
                sanctum = thing;
                sanctumLevel = session.State.Cult.SanctumLevel;
                sanctumRooms = session.State.Cult.Upgrades.Count;
            }
        }

        Build();
        foreach (Backdrop backdrop in session.Town.Backdrops)
        {
            Stand(-1, shelf.Get<Texture2D>(TextureKeys.Site(backdrop.Type.Kind, backdrop.Look, backdrop.Type.Metropolitan)), backdrop.Origin, backdrop.Type.Width, backdrop.Type.Depth, shaded: true);
        }

        foreach (Prop prop in session.Town.Props)
        {
            Place(prop);
        }

        foreach (GridRegion pitch in session.Town.Pitches)
        {
            Mark(pitch);
        }
    }

    /// <summary>Gets the sheet the plain props are drawn from.</summary>
    public PropSheet Sheet { get; }

    /// <summary>Gets the material that lights windows.</summary>
    public ShaderMaterial Glass { get; }

    /// <summary>
    /// Stands a street lamp, which lights up after dark.
    /// </summary>
    /// <param name="cell">Where.</param>
    public void Light(GridCell cell)
    {
        Vector2 anchor = projection.FootprintAnchor(cell, 1, 1);
        Single(PropKind.StreetLight, anchor);
        Sprite2D light = new() { Texture = glow, Position = anchor - new Vector2(0, 8), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }, Visible = false };
        floor.AddChild(light);
        glows.Add(light);
    }

    /// <summary>
    /// Keeps the town up to date with the cult and the hour.
    /// </summary>
    /// <param name="darkness">How dark it is.</param>
    /// <param name="tint">The tint of the world.</param>
    /// <param name="delta">The seconds since the last call.</param>
    public void Update(float darkness, Color tint, double delta)
    {
        Glass.SetShaderParameter("night", darkness);
        Glass.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
        IReadOnlySet<int> lit = building.Lit();
        foreach ((int site, ShaderMaterial pane) in panes)
        {
            // Lights go on and off over a moment rather than in a single frame.
            float share = Mathf.MoveToward(lights.GetValueOrDefault(site, lit.Contains(site) ? 1f : 0f), lit.Contains(site) ? 1f : 0f, (float)delta * 0.8f);
            lights[site] = share;
            pane.SetShaderParameter("night", darkness);
            pane.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
            pane.SetShaderParameter("lit_share", share);
        }
        // The night tint darkens everything drawn, lamplight included, so the light is divided by it.
        Color lamplight = new(1f / Math.Max(tint.R, 0.25f), 0.82f / Math.Max(tint.G, 0.25f), 0.45f / Math.Max(tint.B, 0.25f), darkness * 0.45f);
        foreach (Sprite2D light in glows)
        {
            light.Visible = darkness > 0.05f;
            light.Modulate = lamplight;
        }

        decor.Update(delta);
        Build();
        Market();
        if (session.State.Cult.SanctumLevel != sanctumLevel || session.State.Cult.Upgrades.Count != sanctumRooms)
        {
            sanctumLevel = session.State.Cult.SanctumLevel;
            sanctumRooms = session.State.Cult.Upgrades.Count;
            Redress(sanctum, Home());
            hidden = -1;
        }

        foreach (int site in session.State.Cult.Billboards.Where(billboards.ContainsKey).ToList())
        {
            Redress(billboards[site], livery.Prop(PropKind.BillboardCult));
            billboards.Remove(site);
        }
    }

    /// <summary>
    /// Takes up a new symbol: the cult's buildings are other pictures then, in the same places.
    /// </summary>
    public void Restyle()
    {
        if (sanctum is not null && session.State.Cult.Upgrades.Count > 0)
        {
            Redress(sanctum, Home());
        }

        foreach (StandingThing thing in things.Where(thing => thing.Strips.Count > 0 && thing.Strips[0].Texture is ImageTexture && thing.Strips[0].Texture != Sheet.Texture))
        {
            thing.Pixels = thing.Strips[0].Texture.GetImage();
            pixels[thing.Strips[0].Texture] = thing.Pixels;
        }
    }

    /// <summary>
    /// Sees through whatever stands in front of the given points and building.
    /// </summary>
    /// <param name="feet">World pixels of walkers that must stay visible.</param>
    /// <param name="site">The place whose building must stay visible, or -1.</param>
    public void Reveal(IReadOnlyList<Vector2> feet, int site = -1)
    {
        // Buildings do not move, so what stands in the way is only worked out when another is asked about.
        if (site != hidden)
        {
            hidden = site;
            hiding.Clear();
            if (buildings.TryGetValue(site, out StandingThing? wanted))
            {
                hiding.AddRange(Before(wanted));
            }
        }

        HashSet<StandingThing> now = [.. hiding];
        foreach (Vector2 point in feet)
        {
            Vector2 chest = point - new Vector2(0, 10);
            now.UnionWith(things.Where(thing => thing.Front > point.Y && thing.Covers(chest) && thing.Strips.Any(strip => strip.Position.Y > point.Y && chest.X >= strip.Position.X && chest.X < strip.Position.X + strip.RegionRect.Size.X)));
        }

        foreach (StandingThing thing in faded.Except(now))
        {
            Fade(thing, 1f);
        }

        foreach (StandingThing thing in now.Except(faded))
        {
            Fade(thing, 0.4f);
        }

        faded.Clear();
        faded.UnionWith(now);
    }

    /// <summary>
    /// Finds the place whose building is under a world pixel.
    /// </summary>
    /// <param name="point">The world pixel.</param>
    /// <returns>The place identifier, or -1.</returns>
    public int Pick(Vector2 point)
        => things.Where(thing => thing.Site >= 0 && thing.Covers(point)).OrderByDescending(thing => thing.Front).Select(thing => thing.Site).FirstOrDefault(-1);

    // Whatever takes a fifth or more of a building out of sight.
    private IEnumerable<StandingThing> Before(StandingThing wanted)
    {
        List<Vector2> seen = [];
        for (float y = wanted.Bounds.Position.Y; y < wanted.Bounds.End.Y; y += 4)
        {
            for (float x = wanted.Bounds.Position.X; x < wanted.Bounds.End.X; x += 4)
            {
                Vector2 point = new(x, y);
                if (wanted.Covers(point))
                {
                    seen.Add(point);
                }
            }
        }

        return things.Where(thing => thing.Site >= 0 && thing.Front > wanted.Front && thing.Bounds.Intersects(wanted.Bounds) && seen.Count(thing.Covers) * 5 >= seen.Count);
    }

    private void Place(Prop prop)
    {
        if (prop.Kind.Parked)
        {
            Park(prop);
            return;
        }

        Texture2D texture = livery.Prop(prop.Kind, prop.Look);
        Vector2 anchor = projection.FootprintAnchor(prop.Cell, prop.Kind.Width, prop.Kind.Depth);
        Rect2? area = Sheet.Area(prop.Kind, prop.Look);
        if (prop.Kind == PropKind.RitualCircle || prop.Kind.Low)
        {
            floor.AddChild(new Sprite2D
            {
                Texture = area is null ? texture : Sheet.Texture,
                RegionEnabled = area is not null,
                RegionRect = area ?? default,
                Centered = false,
                Position = anchor - new Vector2(prop.Kind.Width * 16, texture.GetHeight()),
                Material = Glass,
            });
            return;
        }

        if (prop.Kind == PropKind.StreetLight)
        {
            Light(prop.Cell);
            return;
        }

        int owner = prop.Kind == PropKind.Billboard ? session.Town.SiteAt(prop.Cell)?.Id ?? -1 : -1;
        bool small = prop.Kind.Width == 1 && prop.Kind.Depth == 1;
        // Only what is tall enough to hide somebody is ever seen through.
        if (small && area is not null && texture.GetHeight() <= 28)
        {
            Single(prop.Kind, anchor, prop.Look);
            return;
        }

        StandingThing thing = Stand(owner, texture, prop.Cell, prop.Kind.Width, prop.Kind.Depth, area);
        if (owner >= 0)
        {
            billboards[owner] = thing;
        }
        else
        {
            Settle(prop, thing);
        }
    }

    /// <summary>
    /// Makes the sprite of a plain prop on one cell, which needs no strips: one sorts as both halves would.
    /// </summary>
    /// <param name="kind">The prop.</param>
    /// <param name="anchor">The world pixel of its cell's bottom vertex.</param>
    /// <param name="look">Which of its pictures.</param>
    public void Single(PropKind kind, Vector2 anchor, int look = 0)
    {
        Rect2 area = Sheet.Area(kind, look) ?? default;
        entities.AddChild(new Sprite2D { Texture = Sheet.Texture, RegionEnabled = true, RegionRect = area, Centered = false, Position = anchor - new Vector2(16, 4), Offset = new Vector2(0, 4 - area.Size.Y), Material = Glass });
    }

    private void Park(Prop prop)
    {
        Vector2 middle = prop.Cell.Center + (new Vector2(prop.Kind.Width - 1, prop.Kind.Depth - 1) / 2f);
        entities.AddChild(new Sprite2D
        {
            Texture = shelf.Get<Texture2D>(TextureKeys.Cars),
            RegionEnabled = true,
            RegionRect = new Rect2((prop.Look / 16) * 64, (prop.Look % 16) * 48, 64, 48),
            Centered = false,
            Offset = new Vector2(-32, -34),
            Position = projection.ToScreen(middle).Round(),
        });
    }

    // A prop sorts by its own front edge, which is wrong beside a building it does not overlap along one of the two
    // axes: one standing behind the back wall but reaching out past a corner would be drawn over the roof. Wherever
    // it lies wholly behind or wholly in front of a building, its strips are kept clear of that building's on the
    // right side.
    private void Settle(Prop prop, StandingThing thing)
    {
        (int x0, int y0, int x1, int y1) = (prop.Cell.X, prop.Cell.Y, prop.Cell.X + prop.Kind.Width, prop.Cell.Y + prop.Kind.Depth);
        foreach (Site building in session.Town.Sites.Where(site => !site.Type.Outdoor))
        {
            (int bx0, int by0, int bx1, int by1) = (building.Origin.X, building.Origin.Y, building.Origin.X + building.Type.Width, building.Origin.Y + building.Type.Depth);
            bool front = y0 >= by1 || x0 >= bx1;
            bool behind = y1 <= by0 || x1 <= bx0;
            if (front == behind)
            {
                continue;
            }

            Vector2 anchor = projection.FootprintAnchor(building.Origin, building.Type.Width, building.Type.Depth);
            int apex = building.Type.Width * 16;
            int count = (building.Type.Width + building.Type.Depth);
            foreach (Sprite2D strip in thing.Strips)
            {
                List<float> sorts = [];
                for (int index = 0; index < count; index++)
                {
                    float left = anchor.X - apex + (index * 16);
                    if (left < strip.Position.X + 16 && left + 16 > strip.Position.X)
                    {
                        sorts.Add(MathF.Round(anchor.Y - (MathF.Abs((index * 16) + 8 - apex) / 2f)));
                    }
                }

                if (sorts.Count == 0)
                {
                    continue;
                }

                float sort = strip.Position.Y;
                float wanted = behind ? Math.Min(sort, sorts.Min() - 1) : Math.Max(sort, sorts.Max() + 1);
                if (wanted != sort)
                {
                    strip.Offset += new Vector2(0, sort - wanted);
                    strip.Position = new Vector2(strip.Position.X, wanted);
                }
            }
        }
    }

    // A building has windows of its own, lit or dark by itself; anything else shares the one set.
    private ShaderMaterial Panes(int site)
    {
        if (site < 0 || session.Town.Sites[site].Kind == SiteKind.Billboard || session.Town.Sites[site].Type.Outdoor)
        {
            return Glass;
        }

        if (!panes.TryGetValue(site, out ShaderMaterial? own))
        {
            own = new ShaderMaterial { Shader = Glass.Shader };
            panes[site] = own;
        }

        return own;
    }

    private Texture2D Home()
        => livery.Sanctum(session.State.Cult.SanctumLevel);

    // What the cult has built on its land stands on the plot that goes with it, and new work goes up as it is paid for.
    private void Build()
    {
        foreach (WorkPlot plot in session.Town.Works.Where(plot => session.State.Cult.Works.Contains(plot.Work) && !works.ContainsKey(plot.Work)))
        {
            works[plot.Work] = Stand(-1, livery.Prop(plot.Work.Structure), plot.Origin, plot.Width, plot.Depth);
        }

        foreach (Annex annex in session.Town.Annexes.Where(annex => session.State.Cult.Upgrades.Contains(annex.Upgrade) && !annexes.ContainsKey(annex.Upgrade)))
        {
            annexes[annex.Upgrade] = Stand(-1, livery.Annex(annex.Upgrade), annex.Origin, annex.Width, annex.Depth);
        }
    }

    // The market's stalls go up on their bays when it opens and come down when it closes.
    private void Market()
    {
        for (int pitch = 0; pitch < session.Town.Pitches.Count; pitch++)
        {
            bool open = almanac.Market;
            if (open && !stalls.ContainsKey(pitch))
            {
                GridRegion bay = session.Town.Pitches[pitch];
                stalls[pitch] = Stand(-1, livery.Prop(PropKind.MarketStall, pitch % PropKind.MarketStall.Looks), new GridCell(bay.X, bay.Y), bay.Width, bay.Height);
            }
            else if (!open && stalls.Remove(pitch, out StandingThing? down))
            {
                foreach (Sprite2D strip in down.Strips)
                {
                    strip.QueueFree();
                }

                things.Remove(down);
            }
        }
    }

    // Each bay is painted on the paving, so that a bare one is not an unexplained gap.
    private void Mark(GridRegion bay)
    {
        Vector2[] corners = [projection.ToScreen(new Vector2(bay.X, bay.Y)), projection.ToScreen(new Vector2(bay.X + bay.Width, bay.Y)), projection.ToScreen(new Vector2(bay.X + bay.Width, bay.Y + bay.Height)), projection.ToScreen(new Vector2(bay.X, bay.Y + bay.Height))];
        floor.AddChild(new Line2D { Points = [.. corners.Select(corner => corner.Round()), corners[0].Round()], Width = 1, DefaultColor = new Color(0.93f, 0.9f, 0.8f, 0.45f) });
    }

    private Image PixelsOf(Texture2D texture)
        => pixels.TryGetValue(texture, out Image? known) ? known : pixels[texture] = texture.GetImage();

    private StandingThing Stand(int site, Texture2D texture, GridCell origin, int width, int depth, Rect2? area = null, bool shaded = false)
    {
        Vector2 anchor = projection.FootprintAnchor(origin, width, depth);
        StandingThing thing = new()
        {
            Site = site,
            Bounds = new Rect2(anchor - new Vector2(width * 16, texture.GetHeight()), texture.GetSize()),
            Pixels = PixelsOf(texture),
            Strips = Strips.Add(entities, area is null ? texture : Sheet.Texture, anchor, width, Panes(site), area),
            Front = anchor.Y,
        };
        if (shaded)
        {
            thing.Shade = Shade(origin);
            Fade(thing, 1f);
        }

        things.Add(thing);
        return thing;
    }

    // Towers cut from the same drawing are not all quite alike: each is darkened a little, warmer or cooler, by where it stands.
    private Color Shade(GridCell origin)
    {
        uint hash = unchecked(((uint)origin.X * 73856093u) ^ ((uint)origin.Y * 19349663u));
        hash ^= hash >> 13;
        hash *= 1274126177u;
        float depth = 0.14f * ((hash & 255) / 255f);
        bool warm = ((hash >> 8) & 1) == 0;
        return new Color(1 - (depth * (warm ? 0.5f : 1f)), 1 - (depth * 0.75f), 1 - (depth * (warm ? 1f : 0.5f)));
    }

    private void Redress(StandingThing thing, Texture2D texture)
    {
        Vector2 anchor = new(thing.Bounds.Position.X, thing.Front);
        Site site = session.Town.Sites[thing.Site];
        bool billboard = site.Kind == SiteKind.Billboard;
        int width = billboard ? PropKind.Billboard.Width : site.Type.Width;
        anchor.X += width * 16;
        foreach (Sprite2D strip in thing.Strips)
        {
            strip.QueueFree();
        }

        thing.Strips = Strips.Add(entities, texture, anchor, width, Panes(thing.Site));
        Fade(thing, 1f);
        thing.Bounds = new Rect2(anchor - new Vector2(width * 16, texture.GetHeight()), texture.GetSize());
        thing.Pixels = PixelsOf(texture);
    }

    private void Fade(StandingThing thing, float alpha)
    {
        foreach (Sprite2D strip in thing.Strips.Where(GodotObject.IsInstanceValid))
        {
            strip.Modulate = new Color(thing.Shade.R, thing.Shade.G, thing.Shade.B, alpha);
        }
    }
}
