namespace Markwardt.CultManager;

/// <summary>
/// The pictures that wear the cult's colours and symbol. Each is one texture for as long as the game
/// runs and is repainted in place, so whatever already shows it changes with it. The shelf must be loaded.
/// </summary>
internal interface ILivery
{
    /// <summary>
    /// Gets the identity worn.
    /// </summary>
    CultIdentity Identity { get; }

    /// <summary>
    /// Gets the sheet of people.
    /// </summary>
    Texture2D People { get; }

    /// <summary>
    /// Gets the sheet of the interface's frames and ornaments.
    /// </summary>
    Texture2D Frames { get; }

    /// <summary>
    /// Gets where on the sheet of people one picture of somebody is.
    /// </summary>
    /// <param name="look">Their appearance.</param>
    /// <param name="facing">The way they face.</param>
    /// <param name="column">The step or gesture.</param>
    /// <returns>The part of the sheet.</returns>
    Rect2 Frame(int look, Facing facing, int column = 0);

    /// <summary>
    /// Gets the picture of the cult's own lot at a rung of the prophet's homes.
    /// </summary>
    /// <param name="level">The rung; below 3 the lot still stands empty.</param>
    /// <returns>The picture.</returns>
    Texture2D Sanctum(int level);

    /// <summary>
    /// Gets the picture of what an upgrade builds on the cult's land.
    /// </summary>
    /// <param name="upgrade">The upgrade.</param>
    /// <returns>The picture, in the cult's colours.</returns>
    Texture2D Annex(Upgrade upgrade);

    /// <summary>
    /// Gets the picture of a prop.
    /// </summary>
    /// <param name="kind">The prop.</param>
    /// <param name="look">Which of its pictures.</param>
    /// <returns>The picture, in the cult's colours if it is one of the cult's.</returns>
    Texture2D Prop(PropKind kind, int look = 0);

    /// <summary>
    /// Gets the cult's hanging banner.
    /// </summary>
    /// <returns>The picture.</returns>
    AtlasTexture Banner();

    /// <summary>
    /// Gets a symbol on its own, in the cult's colours.
    /// </summary>
    /// <param name="symbol">Which.</param>
    /// <returns>The picture.</returns>
    AtlasTexture Symbol(CultSymbol symbol);

    /// <summary>
    /// Puts on an identity, repainting every picture handed out so far.
    /// </summary>
    /// <param name="identity">The identity.</param>
    void Dress(CultIdentity identity);
}

/// <inheritdoc />
internal sealed class Livery(IShelf shelf, IDye dye) : ILivery
{
    // The sheet of people is cut into blocks side by side, read down and then across, as its generator does.
    private readonly int blocks = 3;
    private readonly Dictionary<string, ImageTexture> painted = [];
    private readonly Dictionary<string, Func<string>> sources = [];
    private AtlasTexture? banner;

    /// <inheritdoc />
    public CultIdentity Identity { get; private set; } = new();

    /// <inheritdoc />
    public Texture2D People => Worn(TextureKeys.People, () => TextureKeys.People);

    /// <inheritdoc />
    public Texture2D Frames => Worn(TextureKeys.Frames, () => TextureKeys.Frames);

    /// <inheritdoc />
    public Rect2 Frame(int look, Facing facing, int column = 0)
    {
        Texture2D sheet = People;
        int down = sheet.GetHeight() / 80;
        int block = sheet.GetWidth() / blocks;
        return new Rect2((look / down * block) + (column * 12), (look % down * 80) + ((int)facing * 20), 12, 20);
    }

    /// <inheritdoc />
    public Texture2D Sanctum(int level)
        => Math.Clamp(level, 2, 6) switch
        {
            2 => shelf.Get<Texture2D>(TextureKeys.Lot),
            3 => Marked("HqShack"),
            4 => Marked("HqHouse"),
            5 => Marked("HqCompound"),
            _ => Marked("HqTemple"),
        };

    /// <inheritdoc />
    public Texture2D Annex(Upgrade upgrade)
        => Marked($"Annex_{upgrade}");

    /// <inheritdoc />
    public Texture2D Prop(PropKind kind, int look = 0)
        => kind is PropKind.BillboardCult or PropKind.RitualCircle or PropKind.Soapbox
            ? Marked(kind.ToString())
            : shelf.Get<Texture2D>(TextureKeys.Prop(kind, look));

    /// <inheritdoc />
    public AtlasTexture Banner()
        => banner ??= new() { Atlas = Worn(TextureKeys.Banners, () => TextureKeys.Banners), Region = BannerRegion() };

    /// <inheritdoc />
    public AtlasTexture Symbol(CultSymbol symbol)
        => new() { Atlas = Worn(TextureKeys.Symbols, () => TextureKeys.Symbols), Region = new Rect2((int)symbol * 32, 0, 32, 32) };

    /// <inheritdoc />
    public void Dress(CultIdentity identity)
    {
        if (identity == Identity)
        {
            return;
        }

        Identity = identity;
        foreach ((string slot, ImageTexture texture) in painted)
        {
            using Image picture = Paint(sources[slot]());
            texture.Update(picture);
        }

        if (banner is not null)
        {
            banner.Region = BannerRegion();
        }
    }

    private Rect2 BannerRegion()
        => new((int)Identity.Symbol * 21, 0, 21, 32);

    private ImageTexture Marked(string name)
        => Worn(name, () => TextureKeys.Cult(Identity.Symbol, name));

    private ImageTexture Worn(string slot, Func<string> source)
    {
        if (!painted.TryGetValue(slot, out ImageTexture? texture))
        {
            using Image picture = Paint(source());
            texture = ImageTexture.CreateFromImage(picture);
            painted[slot] = texture;
            sources[slot] = source;
        }

        return texture;
    }

    private Image Paint(string key)
    {
        using Image image = shelf.Get<Texture2D>(key).GetImage();
        image.Convert(Image.Format.Rgba8);
        byte[] pixels = image.GetData();
        dye.Apply(pixels, Identity);
        return Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, pixels);
    }
}
