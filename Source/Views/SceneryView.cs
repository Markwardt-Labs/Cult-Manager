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
    private readonly Node entities;
    private readonly List<StandingThing> things = [];
    private readonly Dictionary<int, StandingThing> billboards = [];
    private readonly HashSet<StandingThing> faded = [];
    private readonly List<Sprite2D> glows = [];
    private readonly Dictionary<int, StandingThing> buildings = [];
    private readonly List<StandingThing> hiding = [];
    private int hidden = -1;
    private StandingThing sanctum = null!;
    private int sanctumLevel;

    /// <summary>
    /// Initializes a new instance of the <see cref="SceneryView"/> class and stands the town up.
    /// </summary>
    /// <param name="shelf">Assets.</param>
    /// <param name="session">The game.</param>
    /// <param name="projection">The projection.</param>
    /// <param name="floor">The layer for flat things.</param>
    /// <param name="entities">The y-sorted layer.</param>
    /// <param name="livery">The pictures in the cult's colours.</param>
    public SceneryView(IShelf shelf, IGameSession session, IIsometricProjection projection, Node floor, Node entities, ILivery livery)
    {
        this.shelf = shelf;
        this.livery = livery;
        this.session = session;
        this.projection = projection;
        this.entities = entities;
        Glass = new ShaderMaterial { Shader = shelf.Get<Shader>(OtherKeys.Windows) };
        foreach (Site site in session.Town.Sites.Where(site => !site.Type.Outdoor))
        {
            Texture2D picture = site.Kind == SiteKind.Headquarters ? livery.Sanctum(session.State.Cult.SanctumLevel) : shelf.Get<Texture2D>(TextureKeys.Site(site.Kind));
            StandingThing thing = Stand(site.Id, picture, site.Origin, site.Type.Width, site.Type.Depth);
            buildings[site.Id] = thing;
            if (site.Kind == SiteKind.Headquarters)
            {
                sanctum = thing;
                sanctumLevel = session.State.Cult.SanctumLevel;
            }
        }

        Texture2D glow = Glow();
        foreach (Prop prop in session.Town.Props)
        {
            Texture2D texture = livery.Prop(prop.Kind);
            Vector2 anchor = projection.FootprintAnchor(prop.Cell, prop.Kind.Width, prop.Kind.Depth);
            if (prop.Kind == PropKind.RitualCircle)
            {
                floor.AddChild(new Sprite2D { Texture = texture, Centered = false, Position = anchor - new Vector2(prop.Kind.Width * 16, texture.GetHeight()) });
                continue;
            }

            int owner = prop.Kind == PropKind.Billboard ? session.Town.SiteAt(prop.Cell)?.Id ?? -1 : -1;
            StandingThing thing = Stand(owner, texture, prop.Cell, prop.Kind.Width, prop.Kind.Depth);
            if (owner >= 0)
            {
                billboards[owner] = thing;
            }

            if (prop.Kind == PropKind.StreetLight)
            {
                Sprite2D light = new() { Texture = glow, Position = anchor - new Vector2(0, 8), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add }, Visible = false };
                floor.AddChild(light);
                glows.Add(light);
            }
        }
    }

    /// <summary>Gets the material that lights windows.</summary>
    public ShaderMaterial Glass { get; }

    /// <summary>
    /// Keeps the town up to date with the cult and the hour.
    /// </summary>
    /// <param name="darkness">How dark it is.</param>
    /// <param name="tint">The tint of the world.</param>
    public void Update(float darkness, Color tint)
    {
        Glass.SetShaderParameter("night", darkness);
        Glass.SetShaderParameter("tint", new Vector3(tint.R, tint.G, tint.B));
        // The night tint darkens everything drawn, lamplight included, so the light is divided by it.
        Color lamplight = new(1f / Math.Max(tint.R, 0.25f), 0.82f / Math.Max(tint.G, 0.25f), 0.45f / Math.Max(tint.B, 0.25f), darkness * 0.45f);
        foreach (Sprite2D glow in glows)
        {
            glow.Visible = darkness > 0.05f;
            glow.Modulate = lamplight;
        }

        if (session.State.Cult.SanctumLevel != sanctumLevel)
        {
            sanctumLevel = session.State.Cult.SanctumLevel;
            Redress(sanctum, livery.Sanctum(sanctumLevel));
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
        foreach (StandingThing thing in things.Where(thing => thing.Strips.Count > 0 && thing.Strips[0].Texture is ImageTexture))
        {
            thing.Pixels = thing.Strips[0].Texture.GetImage();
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
            now.UnionWith(things.Where(thing => thing.Front > point.Y && thing.Covers(chest) && thing.Strips.Any(strip => strip.Position.Y > point.Y && chest.X >= strip.Position.X && chest.X < strip.Position.X + 16)));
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

    private StandingThing Stand(int site, Texture2D texture, GridCell origin, int width, int depth)
    {
        Vector2 anchor = projection.FootprintAnchor(origin, width, depth);
        StandingThing thing = new()
        {
            Site = site,
            Bounds = new Rect2(anchor - new Vector2(width * 16, texture.GetHeight()), texture.GetSize()),
            Pixels = texture.GetImage(),
            Strips = Strips.Add(entities, texture, anchor, width, Glass),
            Front = anchor.Y,
        };
        things.Add(thing);
        return thing;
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

        thing.Strips = Strips.Add(entities, texture, anchor, width, Glass);
        thing.Bounds = new Rect2(anchor - new Vector2(width * 16, texture.GetHeight()), texture.GetSize());
        thing.Pixels = texture.GetImage();
    }

    private void Fade(StandingThing thing, float alpha)
    {
        foreach (Sprite2D strip in thing.Strips.Where(GodotObject.IsInstanceValid))
        {
            strip.Modulate = new Color(1, 1, 1, alpha);
        }
    }

    private Texture2D Glow()
    {
        Image image = Image.CreateEmpty(128, 64, false, Image.Format.Rgba8);
        for (int y = 0; y < 64; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float distance = new Vector2((x - 63.5f) / 64f, (y - 31.5f) / 32f).Length();
                // Stepped bands keep the light in keeping with the pixel art.
                float strength = MathF.Ceiling(Math.Max(0f, 1f - distance) * 5f) / 5f;
                image.SetPixel(x, y, new Color(1, 1, 1, strength * 0.6f));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
