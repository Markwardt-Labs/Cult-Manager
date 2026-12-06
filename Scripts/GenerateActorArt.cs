#:property TreatWarningsAsErrors=true

// Procedural isometric pixel art for what moves in Cult Manager and what frames it: people, cars, effects,
// speech bubbles, the selection marker, interface icons (as a sheet and as a colour font), the interface's frames and ornaments and the menu backdrop. The town itself is drawn by
// GenerateTownArt.cs. The drawing toolkit is adapted from City-Builder (same author, MIT).
// Run from anywhere in the repo: dotnet run --file Scripts/GenerateActorArt.cs
// Optional: dotnet run --file Scripts/GenerateActorArt.cs -- --preview <dir> writes enlarged previews.
// Everything is drawn from code (seeded hashes, no external images), output is deterministic.

using System.Buffers.Binary;
using System.IO.Compression;

string? entryPoint = AppContext.GetData("EntryPointFilePath") as string;
string repoRoot = entryPoint is null
    ? Directory.GetCurrentDirectory()
    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(entryPoint)!, ".."));
string assets = Path.Combine(repoRoot, "Assets");
string? previewDir = args.Length >= 2 && args[0] == "--preview" ? Path.GetFullPath(args[1]) : null;

(string Path, Canvas Image, int PreviewScale)[] outputs =
[
    ("Characters/People.png", PeopleArt.Sheet(), 5),
    ("Vehicles/Cars.png", CarArt.Sheet(), 4),
    ("Effects/Effects.png", EffectArt.Sheet(), 5),
    ("Effects/Bubbles.png", BubbleArt.Sheet(), 10),
    ("Effects/Marker.png", BubbleArt.Marker(), 10),
    ("Ui/Icons.png", IconArt.Sheet(), 3),
    ("Ui/Frames.png", UiArt.Sheet(), 2),
    ("Ui/MenuBackdrop.png", BackdropArt.Paint(), 2),
];

int totalClipped = 0;
foreach ((string relative, Canvas image, int scale) in outputs)
{
    string full = Path.Combine(assets, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    File.WriteAllBytes(full, image.ToPng());
    totalClipped += image.Clipped;
    string warning = image.Clipped > 0 ? $"  WARNING: {image.Clipped} pixels were clipped" : string.Empty;
    Console.WriteLine($"Assets/{relative}: {image.Width}x{image.Height}{warning}");
    if (previewDir is not null)
    {
        Directory.CreateDirectory(previewDir);
        string name = Path.GetFileNameWithoutExtension(relative).ToLowerInvariant();
        if (name == "people")
        {
            // The sheet is very tall, so its preview shows the appearances side by side in two columns.
            File.WriteAllBytes(Path.Combine(previewDir, "people.png"), PeopleArt.Preview(image).ToPng());
            File.WriteAllBytes(Path.Combine(previewDir, "outfits.png"), PeopleArt.Lineup(image).ToPng());
        }
        else
        {
            File.WriteAllBytes(Path.Combine(previewDir, name + ".png"), Zoom.Of(image, scale).ToPng());
        }
    }
}

File.WriteAllBytes(Path.Combine(assets, "Ui/Fonts/Icons.ttf"), IconFont.Build());
Console.WriteLine("Assets/Ui/Fonts/Icons.ttf");

Console.WriteLine($"Done. Clipped pixels: {totalClipped}");
return totalClipped == 0 ? 0 : 1;

static class Pal
{
    // The two colours a shader lights at night by exact match; nothing here may use them.
    public static readonly Rgb Window = Rgb.Of(45, 41, 47);
    public static readonly Rgb Glow = Rgb.Of(46, 41, 48);
    public static readonly Rgb Dark = Rgb.Of(44, 36, 40);
    public static readonly Rgb Light = Rgb.Of(246, 236, 208);
    public static readonly Rgb Outline = Rgb.Of(52, 40, 38);
}

/// <summary>A colour. A tag other than zero marks a pixel the game may recolour; it is stored as alpha 255 - tag.</summary>
readonly record struct Rgb(byte R, byte G, byte B, byte Tag = 0)
{
    public static Rgb Of(int r, int g, int b) => new((byte)Math.Clamp(r, 0, 255), (byte)Math.Clamp(g, 0, 255), (byte)Math.Clamp(b, 0, 255));

    public static Rgb Hex(int hex) => new((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF));

    public bool Reserved => this == Pal.Window || this == Pal.Glow;

    /// <summary>Blends toward another colour, never landing on one of the two colours the night shader looks for.</summary>
    public Rgb Mix(Rgb other, double t)
    {
        Rgb mixed = Of(
            (int)Math.Round(R + ((other.R - R) * t)),
            (int)Math.Round(G + ((other.G - G) * t)),
            (int)Math.Round(B + ((other.B - B) * t)));
        mixed = mixed.Reserved ? Of(mixed.R, mixed.G + 1, mixed.B) : mixed;
        return mixed with { Tag = t < 0.7 ? Tag : other.Tag };
    }

    public Rgb Darker(double t) => Mix(Pal.Dark, t);

    public Rgb Lighter(double t) => Mix(Pal.Light, t);
}

readonly record struct Pt(double X, double Y);

sealed class Canvas
{
    private readonly byte[] data;

    public Canvas(int width, int height)
    {
        Width = width;
        Height = height;
        data = new byte[width * height * 4];
    }

    public int Width { get; }

    public int Height { get; }

    public int Clipped { get; private set; }

    public bool IsOpaque(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height && data[(((y * Width) + x) * 4) + 3] != 0;

    public Rgb Get(int x, int y)
    {
        int i = ((y * Width) + x) * 4;
        return new Rgb(data[i], data[i + 1], data[i + 2], data[i + 3] == 0 ? (byte)0 : (byte)(255 - data[i + 3]));
    }

    public void Set(int x, int y, Rgb color)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height)
        {
            Clipped++;
            return;
        }

        int i = ((y * Width) + x) * 4;
        data[i] = color.R;
        data[i + 1] = color.G;
        data[i + 2] = color.B;
        data[i + 3] = (byte)(255 - color.Tag);
    }

    public void Erase(int x, int y)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height)
        {
            data[(((y * Width) + x) * 4) + 3] = 0;
        }
    }

    public void Lose(int pixels) => Clipped += pixels;

    /// <summary>Fills every pixel whose centre is inside the polygon (even-odd rule), so edges are hard and never anti-aliased.</summary>
    public void FillPolygon(Pt[] poly, Func<int, int, Rgb?> shader)
    {
        double minX = poly.Min(p => p.X);
        double maxX = poly.Max(p => p.X);
        double minY = poly.Min(p => p.Y);
        double maxY = poly.Max(p => p.Y);
        for (int y = (int)Math.Floor(minY); y <= (int)Math.Ceiling(maxY); y++)
        {
            for (int x = (int)Math.Floor(minX); x <= (int)Math.Ceiling(maxX); x++)
            {
                if (Contains(poly, x + 0.5, y + 0.5) && shader(x, y) is Rgb color)
                {
                    Set(x, y, color);
                }
            }
        }
    }

    /// <summary>A hard one pixel line.</summary>
    public void Line(Pt a, Pt b, Rgb color)
    {
        int x0 = (int)Math.Floor(a.X);
        int y0 = (int)Math.Floor(a.Y);
        int x1 = (int)Math.Floor(b.X);
        int y1 = (int)Math.Floor(b.Y);
        int dx = Math.Abs(x1 - x0);
        int dy = -Math.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1;
        int sy = y0 < y1 ? 1 : -1;
        int error = dx + dy;
        while (true)
        {
            Set(x0, y0, color);
            if (x0 == x1 && y0 == y1)
            {
                return;
            }

            int twice = 2 * error;
            if (twice >= dy)
            {
                error += dy;
                x0 += sx;
            }

            if (twice <= dx)
            {
                error += dx;
                y0 += sy;
            }
        }
    }

    public void Blit(Canvas source, int dx, int dy)
    {
        for (int y = 0; y < source.Height; y++)
        {
            for (int x = 0; x < source.Width; x++)
            {
                if (source.IsOpaque(x, y))
                {
                    Set(dx + x, dy + y, source.Get(x, y));
                }
            }
        }
    }

    /// <summary>Darkens silhouette pixels (selective outline) so sprites read against any terrain without a black line.</summary>
    public void SelectiveOutline(Rgb tint, double amount)
    {
        List<(int X, int Y)> edge = [];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                // Things one pixel thick (rails, pickets, wires) would vanish into the outline, so they are left alone.
                bool thin = (!IsOpaque(x - 1, y) && !IsOpaque(x + 1, y)) || (!IsOpaque(x, y - 1) && !IsOpaque(x, y + 1));
                if (IsOpaque(x, y) && !thin && (!IsOpaque(x - 1, y) || !IsOpaque(x + 1, y) || !IsOpaque(x, y - 1) || (y < Height - 1 && !IsOpaque(x, y + 1))))
                {
                    edge.Add((x, y));
                }
            }
        }

        foreach ((int x, int y) in edge)
        {
            if (!Get(x, y).Reserved)
            {
                Set(x, y, Get(x, y).Mix(tint, amount));
            }
        }
    }

    public byte[] ToPng() => Png.Encode(Width, Height, data);

    private static bool Contains(Pt[] poly, double px, double py)
    {
        bool inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
        {
            Pt a = poly[i];
            Pt b = poly[j];
            if ((a.Y > py) != (b.Y > py) && px < ((b.X - a.X) * (py - a.Y) / (b.Y - a.Y)) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }
}

static class Png
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    public static byte[] Encode(int width, int height, byte[] rgba)
    {
        using MemoryStream output = new();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);

        byte[] header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4), (uint)height);
        header[8] = 8; // bit depth
        header[9] = 6; // RGBA
        WriteChunk(output, "IHDR", header);

        int stride = (width * 4) + 1;
        byte[] raw = new byte[stride * height];
        for (int y = 0; y < height; y++)
        {
            raw[y * stride] = 0; // filter type none
            Buffer.BlockCopy(rgba, y * width * 4, raw, (y * stride) + 1, width * 4);
        }

        using MemoryStream compressed = new();
        using (ZLibStream zlib = new(compressed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            zlib.Write(raw);
        }

        WriteChunk(output, "IDAT", compressed.ToArray());
        WriteChunk(output, "IEND", []);
        return output.ToArray();
    }

    private static void WriteChunk(Stream output, string type, byte[] payload)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)payload.Length);
        output.Write(length);

        byte[] typeBytes = [(byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3]];
        output.Write(typeBytes);
        output.Write(payload);

        uint crc = 0xFFFFFFFFu;
        crc = UpdateCrc(crc, typeBytes);
        crc = UpdateCrc(crc, payload);
        byte[] crcBytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc ^ 0xFFFFFFFFu);
        output.Write(crcBytes);
    }

    private static uint UpdateCrc(uint crc, byte[] bytes)
    {
        foreach (byte b in bytes)
        {
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        uint[] table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            }

            table[n] = c;
        }

        return table;
    }
}

static class Dither
{
    private static readonly int[] Blue = [143, 15, 159, 103, 67, 7, 237, 172, 125, 196, 253, 140, 208, 4, 41, 247, 202, 113, 217, 35, 198, 151, 80, 48, 96, 161, 17, 86, 222, 115, 163, 79, 21, 66, 177, 138, 240, 116, 219, 29, 242, 60, 183, 44, 155, 57, 231, 184, 100, 254, 3, 84, 51, 19, 182, 129, 203, 107, 227, 132, 194, 94, 25, 134, 207, 154, 121, 221, 192, 97, 158, 69, 0, 146, 32, 78, 8, 244, 175, 50, 235, 38, 173, 68, 145, 30, 251, 216, 88, 174, 249, 123, 213, 148, 110, 75, 142, 93, 18, 243, 106, 204, 55, 120, 40, 195, 64, 166, 37, 58, 199, 14, 118, 188, 214, 45, 133, 6, 170, 141, 234, 98, 20, 108, 238, 85, 169, 226, 56, 152, 77, 165, 233, 91, 190, 73, 11, 160, 209, 137, 185, 2, 130, 33, 89, 241, 24, 114, 63, 215, 34, 246, 112, 223, 46, 71, 220, 101, 252, 206, 10, 136, 200, 179, 16, 127, 150, 53, 168, 82, 144, 27, 156, 42, 65, 162, 105, 228, 39, 95, 255, 186, 99, 205, 22, 189, 250, 111, 201, 180, 124, 191, 49, 72, 167, 147, 47, 76, 9, 239, 122, 62, 5, 90, 236, 23, 81, 245, 117, 211, 1, 218, 119, 225, 164, 139, 87, 178, 210, 131, 54, 149, 12, 157, 31, 176, 128, 83, 26, 193, 59, 36, 232, 153, 43, 229, 171, 102, 224, 197, 92, 230, 52, 248, 181, 135, 104, 212, 13, 70, 109, 28, 74, 187, 126, 61];

    public static double Threshold(int x, int y) => (Blue[((y & 15) * 16) + (x & 15)] + 0.5) / 256.0;

    /// <summary>Picks from a dark-to-light ramp using a fractional index; the fraction is resolved with a blue noise dither.</summary>
    public static Rgb Pick(Rgb[] ramp, double index, int x, int y)
    {
        double s = Math.Clamp(index, 0, ramp.Length - 1);
        int lo = (int)Math.Floor(s);
        if (lo >= ramp.Length - 1)
        {
            return ramp[^1];
        }

        return s - lo > Threshold(x, y) ? ramp[lo + 1] : ramp[lo];
    }

    public static uint Hash(int a, int b, int c)
    {
        unchecked
        {
            uint h = ((uint)a * 374761393u) + ((uint)b * 668265263u) + ((uint)c * 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return h ^ (h >> 16);
        }
    }

    public static double Hash01(int a, int b, int c) => Hash(a, b, c) / 4294967296.0;
}

static class Zoom
{
    public static readonly Rgb Backdrop = Rgb.Of(106, 125, 74);

    public static Canvas Of(Canvas source, int scale, Rgb? background = null)
    {
        Canvas result = new(source.Width * scale, source.Height * scale);
        for (int y = 0; y < result.Height; y++)
        {
            for (int x = 0; x < result.Width; x++)
            {
                result.Set(x, y, source.IsOpaque(x / scale, y / scale) ? source.Get(x / scale, y / scale) : background ?? Backdrop);
            }
        }

        return result;
    }
}

/// <summary>People of the town, 12x20 to a cell, feet on the bottom row, centred.</summary>
static class PeopleArt
{
    private const int CellW = 12;
    private const int CellH = 20;
    // The appearances of the sheet's first block: the townsfolk, the prophet, the robed and the enemies.
    private const int Appearances = 44;
    // The sheet is cut into blocks side by side, read down and then across, to keep it within a texture.
    private const int Blocks = 3;

    private enum Extra
    {
        None,
        Cane,
        Backpack,
        Apron,
        Police,
        Collar,
        Suit,
        Coat,
        Vest,
        Trench,
        Sash,
        Priest,
        Cultist,
        Armband,
        Riot,
        Shade,
        Pyjamas,
        Sport,
        Jumpsuit,
    }

    // How the legs are set.
    private enum Stance
    {
        Stand,
        Walk1,
        Walk2,
        Walk3,
        Walk4,
        Kneel,
        Crouch,
        Sit,
        Lie,
    }

    // What the arms are about.
    private enum Hands
    {
        Down,
        ReachHigh,
        ReachLow,
        Talk,
        TalkLow,
        Offer,
        OfferHigh,
        Up,
        HalfUp,
        Together,
        Book,
        BookTurn,
        Food,
        Bite,
        Cup,
        Sip,
        Phone,
        PhoneTap,
        Shelf,
        ShelfLow,
        Ground,
        GroundLift,
        Raise,
        Strike,
        SweepOut,
        SweepIn,
        DanceLeft,
        DanceRight,
        Guard,
        Punch,
        Keys,
        KeysAlternate,
        Lap,
    }

    // One column of the sheet. Nod lowers the head alone; Open draws the mouth open.
    private sealed record Pose(Stance Stance, Hands Hands = Hands.Down, int Nod = 0, bool Open = false);

    // The order must match PoseExtensions in the game: each action is a pair that the game plays in turn.
    private static readonly Pose[] Columns =
    [
        new(Stance.Stand),
        new(Stance.Walk1), new(Stance.Walk2), new(Stance.Walk3), new(Stance.Walk4),
        new(Stance.Stand, Nod: 1),
        new(Stance.Lie), new(Stance.Lie, Nod: 1),
        new(Stance.Stand, Hands.ReachHigh), new(Stance.Stand, Hands.ReachLow),
        new(Stance.Stand, Hands.Talk, Open: true), new(Stance.Stand, Hands.TalkLow),
        new(Stance.Stand, Hands.Offer), new(Stance.Stand, Hands.OfferHigh),
        new(Stance.Stand, Hands.Up, Open: true), new(Stance.Stand, Hands.HalfUp),
        new(Stance.Kneel, Hands.Together), new(Stance.Kneel, Hands.Together, Nod: 1),
        new(Stance.Stand, Hands.Book, Nod: 1), new(Stance.Stand, Hands.BookTurn, Nod: 1),
        new(Stance.Stand, Hands.Food), new(Stance.Stand, Hands.Bite, Open: true),
        new(Stance.Stand, Hands.Cup), new(Stance.Stand, Hands.Sip),
        new(Stance.Stand, Hands.Phone, Nod: 1), new(Stance.Stand, Hands.PhoneTap, Nod: 1),
        new(Stance.Stand, Hands.Shelf), new(Stance.Stand, Hands.ShelfLow),
        new(Stance.Crouch, Hands.Ground, Nod: 1), new(Stance.Crouch, Hands.GroundLift),
        new(Stance.Stand, Hands.Raise), new(Stance.Stand, Hands.Strike, Nod: 1),
        new(Stance.Stand, Hands.SweepOut, Nod: 1), new(Stance.Stand, Hands.SweepIn, Nod: 1),
        new(Stance.Walk1, Hands.DanceLeft), new(Stance.Walk3, Hands.DanceRight),
        new(Stance.Walk2, Hands.Guard), new(Stance.Walk1, Hands.Punch, Open: true),
        new(Stance.Sit, Hands.Lap), new(Stance.Sit, Hands.Lap, Nod: 1),
        new(Stance.Sit, Hands.Talk, Open: true), new(Stance.Sit, Hands.TalkLow),
        new(Stance.Sit, Hands.Food), new(Stance.Sit, Hands.Bite, Open: true),
        new(Stance.Sit, Hands.Cup), new(Stance.Sit, Hands.Sip),
        new(Stance.Sit, Hands.Book, Nod: 1), new(Stance.Sit, Hands.BookTurn, Nod: 1),
        new(Stance.Sit, Hands.Keys), new(Stance.Sit, Hands.KeysAlternate),
        new(Stance.Sit, Hands.Together, Nod: 1), new(Stance.Sit, Hands.Together, Nod: 2),
    ];

    private sealed record Look(Rgb Skin, Rgb Hair, Rgb Shirt, Rgb Legs, Rgb Shoes, string Head)
    {
        public Extra Extra { get; init; }

        public Rgb Accent { get; init; } = Rgb.Of(170, 50, 46);

        public bool Skirt { get; init; }

        public bool Short { get; init; }

        public bool Female { get; init; }

        // The cult's band about the arm, over whatever else is worn.
        public bool Band { get; init; }

        // Long hair that shows below a hood.
        public bool Locks { get; init; }
    }

    private static readonly Rgb Fair = Rgb.Of(238, 196, 158);
    private static readonly Rgb Peach = Rgb.Of(226, 178, 136);
    private static readonly Rgb Tan = Rgb.Of(196, 142, 100);
    private static readonly Rgb Brown = Rgb.Of(150, 102, 72);
    private static readonly Rgb Deep = Rgb.Of(112, 74, 56);
    private static readonly Rgb Black = Rgb.Of(52, 40, 40);
    private static readonly Rgb Chestnut = Rgb.Of(100, 64, 42);
    private static readonly Rgb Blonde = Rgb.Of(214, 174, 98);
    private static readonly Rgb Ginger = Rgb.Of(180, 96, 48);
    private static readonly Rgb Grey = Rgb.Of(178, 172, 164);
    private static readonly Rgb Jeans = Rgb.Of(74, 94, 128);
    private static readonly Rgb Khaki = Rgb.Of(160, 136, 94);
    private static readonly Rgb Charcoal = Rgb.Of(70, 66, 72);
    private static readonly Rgb Boot = Rgb.Of(58, 42, 36);
    private static readonly Rgb Gold = Rgb.Of(220, 176, 84);

    // The colours the player may change. Their tags and their default values must match Dye in the game.
    private static readonly Rgb Crimson = Rgb.Of(146, 34, 40) with { Tag = 1 };
    private static readonly Rgb CultGold = Rgb.Of(220, 176, 84) with { Tag = 2 };
    private static readonly Rgb Robe = Rgb.Of(58, 48, 62) with { Tag = 3 };
    private static readonly Rgb HighRobe = Rgb.Of(44, 32, 42) with { Tag = 3 };
    private static readonly Rgb ProphetSkin = Rgb.Of(226, 178, 136) with { Tag = 4 };
    private static readonly Rgb ProphetHair = Rgb.Of(100, 64, 42) with { Tag = 5 };
    private static readonly Rgb Coat = Rgb.Of(122, 90, 60);
    private static readonly Rgb CoatLegs = Rgb.Of(86, 74, 62);

    // The bodies of the townsfolk, eight men then eight women. Each is also a face, in the first outfit of its
    // first set of clothes, and every other outfit below is drawn on one of them.
    private static readonly Look[] Bodies =
    [
        new(Fair, Chestnut, Jeans, Jeans, Boot, "short"),
        new(Deep, Black, Jeans, Jeans, Boot, "short"),
        new(Peach, Chestnut, Jeans, Jeans, Boot, "bald"),
        new(Fair, Ginger, Jeans, Jeans, Boot, "beard"),
        new(Brown, Black, Jeans, Jeans, Boot, "long"),
        new(Tan, Blonde, Jeans, Jeans, Boot, "short"),
        new(Peach, Grey, Jeans, Jeans, Boot, "elder") { Extra = Extra.Cane },
        new(Brown, Chestnut, Jeans, Jeans, Boot, "beard"),
        new(Fair, Blonde, Jeans, Jeans, Boot, "herlong") { Female = true },
        new(Tan, Chestnut, Jeans, Jeans, Boot, "herbob") { Female = true },
        new(Brown, Black, Jeans, Jeans, Boot, "hertail") { Female = true },
        new(Peach, Ginger, Jeans, Jeans, Boot, "herlong") { Female = true },
        new(Deep, Black, Jeans, Jeans, Boot, "herbob") { Female = true },
        new(Fair, Chestnut, Jeans, Jeans, Boot, "hertail") { Female = true },
        new(Peach, Grey, Jeans, Jeans, Boot, "herbob") { Female = true, Extra = Extra.Cane },
        new(Tan, Black, Jeans, Jeans, Boot, "herlong") { Female = true },
    ];

    // How many sets of everyday clothes each body has, and the colours they come in.
    private const int Palettes = 3;
    private const int Trades = 11;
    private static readonly Rgb[] Shirts =
    [
        Rgb.Of(176, 70, 52), Rgb.Of(66, 134, 130), Rgb.Of(86, 124, 74), Rgb.Of(214, 164, 64), Rgb.Of(76, 112, 168), Rgb.Of(140, 70, 110),
        Rgb.Of(222, 214, 196), Rgb.Of(206, 112, 56), Rgb.Of(134, 104, 80), Rgb.Of(124, 90, 156), Rgb.Of(190, 96, 70), Rgb.Of(96, 128, 84),
        Rgb.Of(150, 122, 92), Rgb.Of(178, 150, 84), Rgb.Of(84, 110, 160), Rgb.Of(160, 60, 56), Rgb.Of(104, 132, 150), Rgb.Of(188, 150, 170),
    ];

    private static readonly Rgb[] Trousers =
    [
        Jeans, Khaki, Rgb.Of(64, 60, 84), Rgb.Of(120, 112, 104), Rgb.Of(58, 70, 98), Charcoal, Rgb.Of(104, 100, 100), Rgb.Of(86, 78, 62),
    ];

    private static Look Street(int body, int palette)
    {
        Look of = Bodies[body];
        Rgb shirt = Shirts[((body * 5) + (palette * 7)) % Shirts.Length];
        Rgb legs = Trousers[((body * 3) + (palette * 2)) % Trousers.Length];
        bool skirt = of.Female && (body + palette) % 2 == 0;
        return of with { Shirt = shirt, Legs = skirt ? legs.Mix(shirt, 0.35) : legs, Shoes = body % 3 == 0 ? Boot : Rgb.Of(120, 60, 46), Skirt = skirt, Short = false };
    }

    private static readonly Look[] Townsfolk = [.. Enumerable.Range(0, Bodies.Length).Select(body => Street(body, 0))];

    private static readonly Look[] Wardrobe =
    [
        .. Townsfolk,
        new(ProphetSkin, ProphetHair, Coat, CoatLegs, Boot, "wild") { Extra = Extra.Trench, Accent = Rgb.Of(216, 192, 144) },
        new(ProphetSkin, ProphetHair, Robe, Robe, Boot, "beard") { Extra = Extra.Sash },
        new(ProphetSkin, ProphetHair, HighRobe, HighRobe, Boot, "highhood") { Extra = Extra.Priest, Accent = Crimson },
        new(Tan, Black, Robe, Robe, Boot, "hood") { Extra = Extra.Cultist, Accent = Crimson },
        new(Fair, Black, Rgb.Of(124, 108, 140), Rgb.Of(92, 82, 108), Boot, "bob") { Extra = Extra.Armband },
        new(Peach, Black, Rgb.Of(56, 62, 76), Rgb.Of(46, 50, 62), Rgb.Of(30, 28, 34), "helmet") { Extra = Extra.Riot, Accent = Rgb.Of(50, 56, 70) },
        new(Deep, Black, Black, Black, Black, "short") { Extra = Extra.Shade },
        .. Prophets(),
        .. Outfits(),
    ];

    // What the townsfolk change into, one body after another within each kind. The order must match Wardrobe
    // in the game: the second and third sets of everyday clothes, then home, bed, the gym, robes, the armband
    // over each set of everyday clothes, the cells, and last the work clothes of each trade.
    private static IEnumerable<Look> Outfits()
    {
        for (int palette = 1; palette < Palettes; palette++)
        {
            for (int body = 0; body < Bodies.Length; body++)
            {
                yield return Street(body, palette);
            }
        }

        Rgb[] lounge = [Rgb.Of(170, 128, 112), Rgb.Of(126, 142, 160), Rgb.Of(150, 160, 120), Rgb.Of(180, 150, 100), Rgb.Of(140, 120, 150), Rgb.Of(112, 146, 140)];
        Rgb[] night = [Rgb.Of(156, 182, 220), Rgb.Of(214, 170, 184), Rgb.Of(172, 204, 174), Rgb.Of(214, 204, 164)];
        Rgb[] gym = [Rgb.Of(224, 70, 60), Rgb.Of(56, 160, 200), Rgb.Of(240, 190, 50), Rgb.Of(90, 190, 110)];
        Rgb orange = Rgb.Of(230, 122, 40);

        // At home.
        for (int body = 0; body < Bodies.Length; body++)
        {
            yield return Face(Bodies[body], lounge[body % lounge.Length], Rgb.Of(96, 96, 112), Rgb.Of(150, 100, 90));
        }

        // In bed, barefoot.
        for (int body = 0; body < Bodies.Length; body++)
        {
            Rgb cloth = night[body % night.Length];
            yield return Face(Bodies[body], cloth, cloth.Darker(0.12), Bodies[body].Skin.Darker(0.1)) with { Extra = Extra.Pyjamas };
        }

        // At the gym.
        for (int body = 0; body < Bodies.Length; body++)
        {
            yield return Face(Bodies[body], gym[body % gym.Length], Rgb.Of(44, 44, 58), Rgb.Of(232, 232, 232)) with { Extra = Extra.Sport };
        }

        // On cult business.
        for (int body = 0; body < Bodies.Length; body++)
        {
            yield return Face(Bodies[body], Robe, Robe, Boot) with { Head = "hood", Extra = Extra.Cultist, Accent = Crimson };
        }

        // Their own clothes, marked as the cult's.
        for (int palette = 0; palette < Palettes; palette++)
        {
            for (int body = 0; body < Bodies.Length; body++)
            {
                yield return Street(body, palette) with { Band = true };
            }
        }

        // In the cells.
        for (int body = 0; body < Bodies.Length; body++)
        {
            yield return Face(Bodies[body], orange, orange.Darker(0.08), Rgb.Of(60, 60, 66)) with { Extra = Extra.Jumpsuit };
        }

        // Work clothes, in the order of the game's Trade: the student, the clerk, the cook, the officer, the priest,
        // the suit, the medic, the labourer, the office, the post and the fire station.
        Rgb[] jackets = [Rgb.Of(104, 74, 60), Rgb.Of(60, 96, 100), Rgb.Of(112, 78, 114), Rgb.Of(82, 98, 70)];
        Rgb white = Rgb.Of(238, 236, 228);
        for (int trade = 0; trade < Trades; trade++)
        {
            for (int body = 0; body < Bodies.Length; body++)
            {
                Look of = Bodies[body];
                bool her = of.Female;
                Look worn = trade switch
                {
                    0 => Face(of, Shirts[(body * 5) % Shirts.Length], Rgb.Of(60, 72, 108), Rgb.Of(220, 212, 200)) with { Extra = Extra.Backpack, Short = true, Accent = body % 2 == 0 ? Rgb.Of(188, 66, 52) : Rgb.Of(60, 100, 170) },
                    1 => Face(of, Rgb.Of(214, 208, 192), Charcoal, Boot) with { Extra = Extra.Apron, Accent = Rgb.Of(78, 122, 80), Skirt = her },
                    2 => Face(of, white, Rgb.Of(70, 66, 74), Boot) with { Extra = Extra.Apron, Accent = Rgb.Of(244, 242, 236) },
                    3 => Face(of, Rgb.Of(52, 68, 112), Rgb.Of(42, 52, 86), Rgb.Of(34, 28, 34)) with { Head = "cap", Extra = Extra.Police, Accent = Rgb.Of(46, 60, 102) },
                    4 => Face(of, Rgb.Of(48, 44, 52), Rgb.Of(42, 38, 46), Rgb.Of(32, 28, 32)) with { Extra = Extra.Collar, Skirt = her },
                    5 => Face(of, her ? Rgb.Of(102, 74, 96) : Rgb.Of(80, 86, 108), her ? Rgb.Of(88, 62, 82) : Rgb.Of(66, 70, 90), Rgb.Of(40, 32, 34)) with { Extra = Extra.Suit, Skirt = her, Accent = Rgb.Of(170, 60, 60) },
                    6 => Face(of, white, Rgb.Of(86, 150, 146), Rgb.Of(224, 220, 210)) with { Extra = Extra.Coat },
                    7 => Face(of, Rgb.Of(116, 124, 138), Jeans, Rgb.Of(128, 90, 52)) with { Head = "hardhat", Extra = Extra.Vest, Accent = Rgb.Of(232, 146, 42) },
                    8 => Face(of, jackets[body % jackets.Length], Charcoal, Boot) with { Extra = Extra.Suit, Skirt = her, Accent = Rgb.Of(170, 60, 60) },
                    9 => Face(of, Rgb.Of(108, 150, 200), Rgb.Of(46, 60, 100), Boot) with { Head = "cap", Extra = Extra.Backpack, Accent = Rgb.Of(56, 74, 124) },
                    _ => Face(of, Rgb.Of(110, 94, 60), Rgb.Of(92, 80, 54), Rgb.Of(34, 28, 30)) with { Head = "helmet", Extra = Extra.Vest, Accent = Rgb.Of(196, 52, 40) },
                };
                yield return worn;
            }
        }
    }

    // Somebody's skin, hair and build in other clothes, without their hat.
    private static Look Face(Look of, Rgb shirt, Rgb legs, Rgb shoes)
        => new(of.Skin, of.Hair, shirt, legs, shoes, of.Head) { Female = of.Female };

    // The prophet's other appearances, three to each: the vagrant, the robed preacher, the high priest.
    // The first appearance of all, the man with the wild beard, is the three rows already above. The order
    // must match CultIdentity in the game: men (wild beard, short, long, shaved), then women (long, bob,
    // tail, wild).
    private static IEnumerable<Look> Prophets()
    {
        (string Head, bool Female, bool Locks)[] others =
        [
            ("short", false, false), ("long", false, true), ("bald", false, false),
            ("herlong", true, true), ("herbob", true, false), ("hertail", true, true), ("mane", true, true),
        ];
        foreach ((string head, bool female, bool locks) in others)
        {
            yield return new(ProphetSkin, ProphetHair, Coat, CoatLegs, Boot, head) { Extra = Extra.Trench, Accent = Rgb.Of(216, 192, 144), Female = female };
            yield return new(ProphetSkin, ProphetHair, Robe, Robe, Boot, head) { Extra = Extra.Sash, Female = female };
            yield return new(ProphetSkin, ProphetHair, HighRobe, HighRobe, Boot, female ? "herhood" : "highhood") { Extra = Extra.Priest, Accent = Crimson, Female = female, Locks = locks };
        }
    }

    // Heads are 8 wide and 7 tall, columns 2 to 9. H hair, L its light, D its shade, S skin, s its shade, e eye,
    // B beard, b beard shade, C hat, c hat shade, g badge, R hood, r hood shade, F the dark within a hood,
    // G gold trim, V glowing eye, X visor.
    private static readonly Dictionary<string, (string[] Front, string[] Back)> Heads = new()
    {
        ["short"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHSSSS.", ".HDSeSe.", "..sSSSS.", "...sSS.."],
            ["........", "..LHHH..", ".LHHHHH.", ".HHHHHD.", ".HHHHDD.", "..sHHD..", "...sSs.."]),
        ["bob"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHHSSS.", ".HHSeSe.", ".HHSSSS.", ".HD.sS.."],
            ["........", "..LHHH..", ".LHHHHH.", ".LHHHHD.", ".HHHHDD.", ".HHHHDD.", ".DD.sS.."]),
        ["long"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHHSSSH", ".HHSeSeD", ".HHSSSSD", ".HD.sS.."],
            ["........", "..LHHH..", ".LHHHHH.", ".LHHHHD.", ".LHHHDD.", ".HHHHDD.", ".HHHHDD."]),
        ["tail"] = (
            [".LH.....", ".HHHHH..", ".LHHHHH.", "..HSSSS.", "..SSeSe.", "..sSSSS.", "...sSS.."],
            ["..LH....", "..HHHH..", ".LHHHHD.", ".HHHHHD.", ".HHHHDD.", "..sHHs..", "...HDs.."]),
        ["bald"] = (
            ["........", "........", "..SSSS..", ".SSSSSS.", ".HSSeSe.", "..sSSSS.", "...sSS.."],
            ["........", "........", "..SSSS..", ".SSSSSs.", ".HHSSss.", "..HHHs..", "...sSs.."]),
        ["elder"] = (
            ["........", "........", "..SSSS..", ".HSSSSS.", ".HHSeSe.", "..sSSSS.", "...sHH.."],
            ["........", "........", "..SSSS..", ".HSSSSs.", ".HHHHHD.", "..HHHD..", "...sSs.."]),
        ["beard"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHSSSS.", ".HHSeSe.", ".HBBsBB.", "..bBBBB."],
            ["........", "..LHHH..", ".LHHHHH.", ".HHHHHD.", ".HHHHDD.", "..HHHD..", "...sSs.."]),
        ["wild"] = (
            [".H..H..H", ".HLHHHH.", "HLHHHHHH", "HHHSSSSH", "HHDSeSeH", ".HBBsBBB", "HbBBBBBB"],
            ["..H..H..", ".HLHHHH.", "HLHHHHHH", "HLHHDHHD", "HHHHHDHD", ".HHDHHD.", "H.HDsDH."]),
        ["cap"] = (
            ["........", "..CCCC..", ".CCCgCC.", ".ccccccc", ".HSSeSe.", "..sSSSS.", "...sSS.."],
            ["........", "..CCCC..", ".CCCCCc.", ".cccccc.", ".HHHHHD.", "..sHHs..", "...sSs.."]),
        ["hardhat"] = (
            ["........", "..CCCC..", ".CgCCCc.", "cccccccc", ".HSSeSe.", "..sSSSS.", "...sSS.."],
            ["........", "..CCCC..", ".CgCCCc.", "cccccccc", ".HHHHHD.", "..sHHs..", "...sSs.."]),
        ["helmet"] = (
            ["..CCCC..", ".CgCCCC.", ".CCCCCCc", ".CXXXXXX", ".cXSeSeX", "..cSSSc.", "...ccc.."],
            ["..CCCC..", ".CgCCCC.", ".CCCCCCc", ".CCCCCcc", ".cCCCcc.", "..cccc..", "...ssS.."]),
        ["hood"] = (
            ["...RR...", "..RRRR..", ".RRRRRRr", ".RRFFFFr", ".RrFeFer", ".rrFSSFr", "..rrFFr."],
            ["...RR...", "..RRRR..", ".RRRRRr.", ".RRRRRrr", ".RRRRrrr", ".RRRrrr.", "..RRrr.."]),
        // The women's heads: the same shapes as the townsfolk's, with a touch of colour at the lips (m).
        ["herlong"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHHSSSH", ".HHSeSeD", ".HHSSmSD", ".HD.sS.."],
            ["........", "..LHHH..", ".LHHHHH.", ".LHHHHD.", ".LHHHDD.", ".HHHHDD.", ".HHHHDD."]),
        ["herbob"] = (
            ["........", "..LHHH..", ".LHHHHH.", ".HHHSSSH", ".HHSeSeH", ".HHSSmSD", ".HD.sS.."],
            ["........", "..LHHH..", ".LHHHHH.", ".LHHHHD.", ".HHHHDD.", ".HHHHDD.", ".DD.sS.."]),
        ["hertail"] = (
            [".LH.....", ".HHHHH..", ".LHHHHH.", "HHHSSSS.", "H.SSeSe.", "H.sSSmS.", "D..sSS.."],
            ["..LH....", "..HHHH..", ".LHHHHD.", ".HHHHHD.", ".HHHHDD.", "..sHHs..", "...HDs.."]),
        ["mane"] = (
            [".H..H..H", ".HLHHHH.", "HLHHHHHH", "HHHSSSSH", "HHDSeSeH", "HHDSSmSH", "HD.DsS.D"],
            ["..H..H..", ".HLHHHH.", "HLHHHHHH", "HLHHDHHD", "HHHHHDHD", "HHHDHHDD", "H.HDHDHD"]),
        ["herhood"] = (
            ["...GG...", "..RRRR..", ".RRGGGGr", ".RGFFFFG", ".RGFVFVG", ".rGSSmSG", "..rGSSG."],
            ["...GG...", "..RRRR..", ".RRGRRr.", ".RRGRRrr", ".RRGRrrr", ".RRGrrr.", "..GGGG.."]),
        ["highhood"] = (
            ["...GG...", "..RRRR..", ".RRGGGGr", ".RGFFFFG", ".RGFVFVG", ".rGFFFFG", "..rGFFG."],
            ["...GG...", "..RRRR..", ".RRGRRr.", ".RRGRRrr", ".RRGRrrr", ".RRGrrr.", "..GGGG.."]),
    };

    private sealed class Cell
    {
        private readonly Rgb?[,] pixels = new Rgb?[CellW, CellH];

        public void Set(int x, int y, Rgb color)
        {
            if (x >= 0 && y >= 0 && x < CellW && y < CellH)
            {
                pixels[x, y] = color;
            }
            else
            {
                Lost++;
            }
        }

        public int Lost { get; private set; }

        public bool Has(int x, int y) => x >= 0 && y >= 0 && x < CellW && y < CellH && pixels[x, y] is not null;

        public void Line(int x0, int y0, int x1, int y1, Rgb color)
        {
            int steps = Math.Max(1, Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)));
            for (int i = 0; i <= steps; i++)
            {
                Set(x0 + (int)Math.Round((x1 - x0) * i / (double)steps), y0 + (int)Math.Round((y1 - y0) * i / (double)steps), color);
            }
        }

        public void Rect(int x, int y, int w, int h, Rgb color)
        {
            for (int j = y; j < y + h; j++)
            {
                for (int i = x; i < x + w; i++)
                {
                    Set(i, j, color);
                }
            }
        }

        public void Stamp(Canvas target, int ox, int oy, bool mirror, bool outline)
        {
            for (int y = 0; y < CellH; y++)
            {
                for (int x = 0; x < CellW; x++)
                {
                    if (pixels[x, y] is not Rgb color)
                    {
                        continue;
                    }

                    // Selective outline: the silhouette is darkened, more on the shaded side than the lit one.
                    if (outline)
                    {
                        bool shaded = !Has(x + 1, y) || (y < CellH - 1 && !Has(x, y + 1));
                        bool lit = !Has(x - 1, y) || !Has(x, y - 1);
                        color = shaded ? color.Mix(Pal.Outline, 0.38) : lit ? color.Mix(Pal.Outline, 0.16) : color;
                    }

                    target.Set(ox + (mirror ? CellW - 1 - x : x), oy + y, color);
                }
            }

            target.Lose(Lost);
        }
    }

    public static Canvas Sheet()
    {
        int down = (Wardrobe.Length + Blocks - 1) / Blocks;
        Canvas sheet = new(Blocks * Columns.Length * CellW, down * 4 * CellH);
        for (int look = 0; look < Wardrobe.Length; look++)
        {
            // Directions: NE (from behind), SE (front), SW (front, mirrored), NW (behind, mirrored).
            for (int direction = 0; direction < 4; direction++)
            {
                bool front = direction is 1 or 2;
                bool mirror = direction >= 2;
                for (int frame = 0; frame < Columns.Length; frame++)
                {
                    Cell cell = new();
                    Draw(cell, Wardrobe[look], front, frame);
                    cell.Stamp(sheet, ((look / down * Columns.Length) + frame) * CellW, (((look % down) * 4) + direction) * CellH, mirror, Wardrobe[look].Extra != Extra.Shade);
                }
            }
        }

        return sheet;
    }

    public static Canvas Preview(Canvas sheet)
    {
        // Two columns of appearances, the front (SE) and back (NE) rows of each.
        const int perColumn = 22;
        int columns = (Appearances + perColumn - 1) / perColumn;
        int frames = Columns.Length;
        Canvas page = new(((frames * CellW) + 12) * columns, perColumn * CellH * 2);
        for (int look = 0; look < Appearances; look++)
        {
            int column = look / perColumn;
            int row = look % perColumn;
            int left = column * ((frames * CellW) + 12);
            foreach ((int direction, int at) in new[] { (1, 0), (0, 1) })
            {
                for (int y = 0; y < CellH; y++)
                {
                    for (int x = 0; x < frames * CellW; x++)
                    {
                        int sy = (((look * 4) + direction) * CellH) + y;
                        if (sheet.IsOpaque(x, sy))
                        {
                            page.Set(left + x, (((row * 2) + at) * CellH) + y, sheet.Get(x, sy));
                        }
                    }
                }
            }
        }

        return Zoom.Of(page, 3);
    }

    // The townsfolk down the page, and across it everything each of them can be seen in, standing and from
    // the front: three sets of everyday clothes, home, bed, gym, robes, armband, cells, then the work clothes of
    // each trade.
    public static Canvas Lineup(Canvas sheet)
    {
        int down = sheet.Height / (CellH * 4);
        int blockWidth = sheet.Width / Blocks;
        int across = 9 + Trades;
        Canvas page = new(across * CellW, 16 * CellH);
        for (int face = 0; face < 16; face++)
        {
            int[] trades = [.. Enumerable.Range(0, Trades).Select(trade => 204 + (trade * 16) + face)];
            int[] looks = [face, 44 + face, 60 + face, 76 + face, 92 + face, 108 + face, 124 + face, 140 + face, 188 + face, .. trades];
            for (int column = 0; column < looks.Length; column++)
            {
                for (int y = 0; y < CellH; y++)
                {
                    for (int x = 0; x < CellW; x++)
                    {
                        int sx = (looks[column] / down * blockWidth) + x;
                        int sy = (((looks[column] % down) * 4) + 1) * CellH + y;
                        if (sheet.IsOpaque(sx, sy))
                        {
                            page.Set((column * CellW) + x, (face * CellH) + y, sheet.Get(sx, sy));
                        }
                    }
                }
            }
        }

        return Zoom.Of(page, 6);
    }

    private static void Draw(Cell c, Look look, bool front, int frame)
    {
        Pose pose = Columns[frame];
        if (look.Extra == Extra.Shade)
        {
            Shade(c, front, frame, pose.Stance == Stance.Lie, pose.Hands is Hands.ReachHigh or Hands.ReachLow or Hands.Punch);
            return;
        }

        if (pose.Stance == Stance.Lie)
        {
            Lying(c, look, pose.Nod);
            return;
        }

        int walk = pose.Stance is >= Stance.Walk1 and <= Stance.Walk4 ? pose.Stance - Stance.Walk1 + 1 : 0;
        bool contact = walk is 1 or 3;
        int bob = contact ? 1 : 0;
        int small = look.Short ? 2 : 0;
        // How far the body is lowered by bending the knees.
        int low = pose.Stance switch
        {
            Stance.Kneel => 3,
            Stance.Crouch => 3,
            Stance.Sit => 2,
            _ => 0,
        };
        int top = Math.Min(8, 1 + bob + small + low + pose.Nod);
        int torso = 8 + bob + small + low;
        int hips = Math.Min(16, 14 + small + low);
        bool robed = look.Extra is Extra.Sash or Extra.Priest or Extra.Cultist;

        Rgb shirt = look.Shirt;
        Rgb shirtLit = shirt.Lighter(0.14);
        Rgb shirtDim = shirt.Darker(0.25);
        Rgb legs = look.Legs;
        Rgb legsDim = legs.Darker(0.28);

        // Legs and feet.
        if (!robed)
        {
            switch (pose.Stance)
            {
                case Stance.Kneel:
                    // Knees on the ground, feet tucked behind.
                    c.Rect(3, hips, 6, CellH - 1 - hips, legs);
                    c.Rect(8, hips, 1, CellH - 1 - hips, legsDim);
                    c.Rect(4, CellH - 1, 6, 1, legs.Darker(0.15));
                    c.Rect(2, CellH - 1, 2, 1, look.Shoes);
                    break;
                case Stance.Crouch:
                    // Squatting, knees forward.
                    c.Rect(3, hips, 7, 2, legs);
                    c.Rect(9, hips, 1, 2, legsDim);
                    c.Rect(3, hips + 2, 2, CellH - 1 - (hips + 2), legsDim);
                    c.Rect(7, hips + 2, 2, CellH - 1 - (hips + 2), legs);
                    c.Rect(3, CellH - 1, 3, 1, look.Shoes);
                    c.Rect(7, CellH - 1, 3, 1, look.Shoes);
                    break;
                case Stance.Sit:
                    SittingLegs(c, look, front, hips, legs, legsDim);
                    break;
                default:
                    Legs(c, look, hips + bob, walk, legs, legsDim);
                    break;
            }
        }

        // Torso.
        c.Rect(3, torso, 6, hips - torso + bob, shirt);
        c.Rect(3, torso, 1, hips - torso + bob, shirtLit);
        c.Rect(8, torso, 1, hips - torso + bob, shirtDim);
        // Neither pyjamas nor gym kit is belted.
        if (!robed && look.Extra is not (Extra.Pyjamas or Extra.Sport))
        {
            c.Rect(3, hips - 1 + bob, 6, 1, legs.Darker(0.45));
            if (front)
            {
                c.Set(6, hips - 1 + bob, Gold.Darker(0.2));
            }
        }

        if (look.Skirt && pose.Stance != Stance.Sit)
        {
            c.Rect(3, hips + bob, 6, 2, legs);
            c.Rect(2, hips + bob + 2, 8, 1, legs);
            c.Rect(8, hips + bob, 1, 2, legsDim);
            c.Set(9, hips + bob + 2, legsDim);
        }

        if (robed)
        {
            if (pose.Stance == Stance.Sit)
            {
                SittingRobes(c, look, front, torso, hips);
            }
            else
            {
                Robes(c, look, torso, walk, front);
            }
        }

        if (look.Extra == Extra.Trench)
        {
            // A ragged coat hanging to the knees, or lying across the lap.
            int hem = pose.Stance == Stance.Sit ? hips + 1 : low > 0 ? CellH - 1 : 16 + bob;
            c.Rect(3, torso, 6, hem - torso, shirt);
            c.Rect(3, torso, 1, hem - torso, shirtLit);
            c.Rect(8, torso, 1, hem - torso, shirtDim);
            c.Rect(2, hem - 3, 1, 3, shirt);
            c.Rect(9, hem - 3, 1, 3, shirtDim);
            foreach (int x in new[] { 2, 4, 7, 9 })
            {
                c.Set(x, hem, shirtDim);
            }

            c.Set(4, torso + 5, Rgb.Of(86, 66, 50));
            c.Set(7, torso + 2, Rgb.Of(150, 126, 90));
            if (front)
            {
                c.Rect(5, torso, 2, 2, Rgb.Of(150, 140, 120));
            }
        }

        // Arms: at rest they swing against the legs; the near arm is the one that acts.
        // Arms are bare at the gym.
        Rgb sleeve = look.Extra == Extra.Vest ? look.Shirt.Darker(0.1) : look.Extra == Extra.Sport ? look.Skin.Darker(0.05) : shirt.Darker(0.14);
        Rgb sleeveFar = look.Extra == Extra.Sport ? look.Skin.Darker(0.22) : shirt.Darker(0.32);
        int swing = walk == 1 ? 1 : walk == 3 ? -1 : 0;
        bool idle = pose.Hands == Hands.Down;
        bool free = pose.Hands is Hands.Down or Hands.Talk or Hands.TalkLow or Hands.Offer or Hands.OfferHigh or Hands.ReachHigh or Hands.ReachLow
            or Hands.Food or Hands.Bite or Hands.Cup or Hands.Sip or Hands.Shelf or Hands.ShelfLow or Hands.Raise or Hands.Strike or Hands.Phone or Hands.PhoneTap;
        if (free)
        {
            Arm(c, 2, torso, swing, sleeve.Lighter(0.06), look.Skin, -1);
        }

        if (idle)
        {
            Arm(c, 9, torso, -swing, sleeveFar, look.Skin.Darker(0.12), 1);
        }

        Details(c, look, front, torso, hips + bob, idle);
        if (look.Band)
        {
            Armband(c, front, torso, idle);
        }

        if (look.Female)
        {
            // A waist drawn in by shade, so the outline of the figure stays whole.
            Rgb waist = (look.Extra == Extra.Trench ? look.Shirt : shirt).Darker(0.5);
            c.Rect(3, torso + 3, 1, 2, waist);
            c.Rect(8, torso + 3, 1, 2, waist);
        }

        Head(c, look, front, top);
        if (pose.Open && front)
        {
            c.Set(6, top + 5, Rgb.Of(96, 40, 44));
            c.Set(7, top + 5, Rgb.Of(96, 40, 44));
        }

        Gesture(c, look, front, pose.Hands, torso, sleeve, sleeveFar);

        if (look.Extra == Extra.Cane && idle && pose.Stance != Stance.Sit)
        {
            int hand = torso + 5;
            c.Set(10, hand - 1, look.Skin);
            c.Set(10, hand - 2, Rgb.Of(120, 84, 52));
            for (int y = hand; y < CellH; y++)
            {
                c.Set(10, y, Rgb.Of(140, 100, 62));
            }
        }

        if (look.Extra == Extra.Riot)
        {
            Shield(c, front, torso);
        }
    }

    // Seen from the front the thighs come forward and the shins drop from the knees; from behind, only the
    // seat and the heels show.
    private static void SittingLegs(Cell c, Look look, bool front, int hips, Rgb legs, Rgb legsDim)
    {
        Rgb shin = look.Skirt ? look.Skin : legs;
        c.Rect(3, hips, 6, 2, legs);
        c.Rect(8, hips, 1, 2, legsDim);
        if (front)
        {
            c.Rect(7, hips, 4, 2, legs);
            c.Rect(7, hips + 1, 4, 1, legsDim);
            c.Rect(7, hips + 2, 1, CellH - 1 - (hips + 2), shin.Darker(0.2));
            c.Rect(9, hips + 2, 2, CellH - 1 - (hips + 2), shin);
            c.Rect(7, CellH - 1, 1, 1, look.Shoes.Darker(0.2));
            c.Rect(9, CellH - 1, 3, 1, look.Shoes);
        }
        else
        {
            c.Rect(4, hips + 2, 1, CellH - 1 - (hips + 2), shin.Darker(0.25));
            c.Rect(7, hips + 2, 1, CellH - 1 - (hips + 2), shin.Darker(0.35));
            c.Rect(4, CellH - 1, 2, 1, look.Shoes.Darker(0.2));
            c.Rect(7, CellH - 1, 2, 1, look.Shoes.Darker(0.3));
        }
    }

    private static void SittingRobes(Cell c, Look look, bool front, int torso, int hips)
    {
        Rgb cloth = look.Shirt;
        Rgb lit = cloth.Lighter(0.13);
        Rgb dim = cloth.Darker(0.3);
        c.Rect(3, torso + 4, 6, hips + 2 - (torso + 4), cloth);
        if (front)
        {
            c.Rect(3, hips, 8, 2, cloth);
            c.Rect(7, hips + 2, 4, CellH - 1 - (hips + 2), cloth);
            c.Rect(10, hips, 1, CellH - 1 - hips, dim);
            c.Rect(3, hips, 1, 2, lit);
            c.Rect(8, CellH - 1, 3, 1, look.Shoes);
        }
        else
        {
            c.Rect(3, hips + 2, 6, CellH - (hips + 2), cloth);
            c.Rect(3, hips + 2, 1, CellH - (hips + 2), lit);
            c.Rect(8, hips + 2, 1, CellH - (hips + 2), dim);
        }

        if (look.Extra is Extra.Priest or Extra.Cultist)
        {
            Rgb trim = look.Extra == Extra.Priest ? CultGold : look.Accent;
            if (front)
            {
                c.Rect(7, CellH - 2, 4, 1, trim);
                c.Rect(6, torso + 1, 1, hips - torso - 1, trim);
            }
            else
            {
                c.Rect(3, CellH - 2, 6, 1, trim);
            }
        }

        if (look.Extra == Extra.Sash)
        {
            for (int n = 0; n < Math.Min(6, hips - torso); n++)
            {
                c.Set(front ? 3 + n : 8 - n, torso + n, Crimson);
            }

            c.Rect(3, hips, 6, 1, Crimson.Darker(0.1));
        }
    }

    // What the near arm, or both, are doing, and whatever is held. Seen from behind, things held before the
    // body only show where they stick out past it.
    private static void Gesture(Cell c, Look look, bool front, Hands hands, int torso, Rgb sleeve, Rgb sleeveFar)
    {
        Rgb skin = look.Skin;
        Rgb far = skin.Darker(0.12);
        Rgb paper = Rgb.Of(236, 230, 212);
        Rgb cover = Rgb.Of(150, 52, 48);
        Rgb china = Rgb.Of(232, 232, 236);
        Rgb bread = Rgb.Of(214, 158, 84);
        Rgb wood = Rgb.Of(140, 100, 62);
        Rgb iron = Rgb.Of(150, 154, 166);
        Rgb straw = Rgb.Of(222, 188, 98);
        Rgb dark = Rgb.Of(40, 38, 48);
        Rgb screen = Rgb.Of(150, 208, 232);

        void Dot(int x, int y, Rgb color) => c.Set(x, y, color);

        // The near arm bent, its elbow out and the hand brought in before the chest.
        void Bent(int hand, int height)
        {
            c.Rect(9, torso, 1, 4, sleeve);
            Dot(8, torso + 3, sleeve);
            Dot(hand + 1, height + 1, sleeveFar);
            Dot(hand, height, skin);
        }

        switch (hands)
        {
            case Hands.ReachHigh:
            case Hands.ReachLow:
                {
                    // Raised and reaching forward, then brought down onto the work.
                    int lift = hands == Hands.ReachHigh ? 0 : 2;
                    Dot(9, torso + 1, sleeve);
                    Dot(9, torso + lift, sleeve);
                    Dot(10, torso + lift, sleeve);
                    Dot(10, torso - 1 + lift, sleeve.Darker(0.1));
                    Dot(10, torso + 1 + lift, sleeveFar);
                    Dot(11, torso - 1 + lift, sleeveFar);
                    Dot(11, torso - 2 + lift, skin);
                    Dot(10, torso - 2 + lift, skin);
                    Dot(11, torso - 3 + lift, far);
                    if (look.Extra == Extra.Priest)
                    {
                        Dot(11, torso - 4 + lift, Rgb.Of(214, 156, 246));
                        Dot(10, torso - 3 + lift, Rgb.Of(168, 98, 220));
                        Dot(11, torso - 5 + lift, Rgb.Of(168, 98, 220));
                    }

                    break;
                }

            case Hands.Talk:
                // One hand up beside the chest.
                c.Rect(9, torso, 1, 3, sleeveFar);
                Dot(10, torso + 2, sleeveFar);
                Dot(10, torso + 1, sleeveFar);
                Dot(10, torso, skin);
                Dot(11, torso - 1, far);
                break;
            case Hands.TalkLow:
                c.Rect(9, torso, 1, 4, sleeveFar);
                Dot(10, torso + 3, sleeveFar);
                Dot(11, torso + 2, skin);
                break;
            case Hands.Offer:
            case Hands.OfferHigh:
                {
                    // The near arm held straight out, with the open hand at its end.
                    int row = torso + (hands == Hands.Offer ? 2 : 1);
                    c.Rect(9, torso, 1, row - torso + 1, sleeve);
                    Dot(10, row, sleeve);
                    Dot(10, row + 1, sleeveFar);
                    Dot(11, row, skin);
                    Dot(11, row - 1, far);
                    break;
                }

            case Hands.Up:
                foreach ((int x, int hand, Rgb cloth) in new[] { (2, 1, sleeve), (9, 10, sleeveFar) })
                {
                    c.Rect(x, torso - 1, 1, 3, cloth);
                    c.Rect(hand, torso - 4, 1, 3, cloth);
                    Dot(hand, torso - 5, skin);
                    Dot(hand, torso - 6, far);
                }

                break;
            case Hands.HalfUp:
                foreach ((int x, int hand, Rgb cloth) in new[] { (2, 1, sleeve), (9, 10, sleeveFar) })
                {
                    c.Rect(x, torso, 1, 3, cloth);
                    c.Rect(hand, torso, 1, 2, cloth);
                    Dot(hand, torso - 1, skin);
                    Dot(hand, torso - 2, far);
                }

                break;
            case Hands.Together:
                c.Rect(2, torso, 1, 3, sleeve);
                c.Rect(9, torso, 1, 3, sleeveFar);
                if (front)
                {
                    c.Rect(3, torso + 3, 2, 1, sleeve);
                    c.Rect(7, torso + 3, 2, 1, sleeveFar);
                    c.Rect(5, torso + 2, 2, 2, skin);
                    Dot(5, torso + 1, far);
                }

                break;
            case Hands.Book:
            case Hands.BookTurn:
                c.Rect(2, torso, 1, 4, sleeve);
                c.Rect(9, torso, 1, 4, sleeveFar);
                if (front)
                {
                    // Open before the chest, both covers showing around the pages.
                    c.Rect(3, torso + 1, 7, 4, cover);
                    c.Rect(3, torso + 1, 3, 3, paper);
                    c.Rect(7, torso + 1, 3, 3, paper.Darker(0.08));
                    c.Rect(4, torso + 2, 2, 1, dark.Lighter(0.4));
                    c.Rect(7, torso + 3, 2, 1, dark.Lighter(0.4));
                    Dot(3, torso + 4, skin);
                    Dot(9, torso + 4, far);
                    if (hands == Hands.BookTurn)
                    {
                        Dot(6, torso, paper);
                        Dot(6, torso + 1, paper);
                        Dot(7, torso, paper);
                        Dot(8, torso, skin);
                    }
                }
                else
                {
                    c.Rect(10, torso + 1, 1, 4, cover);
                    Dot(1, torso + 3, cover);
                    Dot(10, torso + (hands == Hands.BookTurn ? 0 : 1), paper);
                }

                break;
            case Hands.Food:
                Bent(front ? 6 : 10, torso + 2);
                c.Rect(front ? 5 : 10, torso + 1, 2, 1, bread);
                break;
            case Hands.Bite:
                Bent(front ? 8 : 10, torso - 1);
                c.Rect(front ? 7 : 10, torso - 2, 2, 1, bread);
                break;
            case Hands.Cup:
                Bent(front ? 7 : 10, torso + 2);
                c.Rect(front ? 5 : 10, torso + 1, 2, 2, china);
                Dot(front ? 6 : 11, torso + 1, china.Darker(0.3));
                break;
            case Hands.Sip:
                Bent(front ? 9 : 10, torso - 1);
                c.Rect(front ? 7 : 10, torso - 3, 2, 2, china);
                break;
            case Hands.Phone:
            case Hands.PhoneTap:
                Bent(front ? 8 : 10, torso + 2);
                if (front)
                {
                    c.Rect(6, torso, 2, 3, dark);
                    Dot(6, torso, screen);
                    Dot(hands == Hands.Phone ? 7 : 6, torso + 1, screen.Lighter(0.4));
                }
                else
                {
                    c.Rect(10, torso, 1, 3, dark);
                    Dot(10, hands == Hands.Phone ? torso : torso + 1, screen);
                }

                break;
            case Hands.Shelf:
                // Up to the top shelf.
                c.Rect(9, torso - 2, 1, 4, sleeve);
                c.Rect(10, torso - 4, 1, 3, sleeve);
                Dot(10, torso - 5, skin);
                Dot(11, torso - 5, far);
                break;
            case Hands.ShelfLow:
                c.Rect(9, torso, 1, 2, sleeve);
                c.Rect(10, torso - 1, 1, 2, sleeve);
                c.Rect(10, torso - 3, 2, 2, cover);
                Dot(10, torso - 1, skin);
                break;
            case Hands.Ground:
            case Hands.GroundLift:
                {
                    // Down among what lies on the floor, or lifting something out of it.
                    int hand = hands == Hands.Ground ? CellH - 2 : torso + 2;
                    c.Rect(9, torso, 1, 3, sleeve);
                    c.Rect(10, torso + 2, 1, Math.Max(1, hand - torso - 2), sleeve);
                    Dot(10, hand, skin);
                    Dot(11, hand, far);
                    c.Rect(2, torso, 1, 4, sleeve.Darker(0.1));
                    Dot(2, torso + 4, skin);
                    if (hands == Hands.GroundLift)
                    {
                        c.Rect(10, hand - 2, 2, 2, bread.Darker(0.25));
                    }

                    break;
                }

            case Hands.Raise:
                // A tool swung back above the shoulder.
                c.Rect(9, torso - 1, 1, 4, sleeve);
                Dot(10, torso - 2, skin);
                c.Rect(10, torso - 5, 1, 3, wood);
                c.Rect(9, torso - 6, 3, 2, iron);
                break;
            case Hands.Strike:
                c.Rect(9, torso, 1, 3, sleeve);
                Dot(9, torso + 3, sleeve);
                Dot(10, torso + 3, skin);
                Dot(10, torso + 4, wood);
                Dot(11, torso + 5, wood);
                c.Rect(10, torso + 6, 2, 2, iron);
                break;
            case Hands.SweepOut:
            case Hands.SweepIn:
                {
                    // Both hands on a broom, its head swept out and drawn back.
                    int foot = hands == Hands.SweepOut ? 10 : 7;
                    c.Rect(9, torso, 1, 3, sleeve);
                    c.Rect(2, torso, 1, 3, sleeve);
                    c.Rect(3, torso + 3, 3, 1, sleeve);
                    c.Line(7, torso + 1, foot, CellH - 3, wood);
                    Dot(7, torso + 2, skin);
                    Dot(6, torso + 3, skin);
                    c.Rect(foot - 1, CellH - 2, 3, 2, straw);
                    Dot(foot - 1, CellH - 1, straw.Darker(0.25));
                    break;
                }

            case Hands.DanceLeft:
            case Hands.DanceRight:
                {
                    bool left = hands == Hands.DanceLeft;
                    (int high, int out_, int hand) = left ? (2, 9, 11) : (9, 2, 0);
                    int step = left ? -1 : 1;
                    c.Rect(high, torso - 3, 1, 5, sleeve);
                    Dot(high + step, torso - 4, skin);
                    c.Rect(out_, torso, 1, 3, sleeveFar);
                    Dot(out_ - step, torso + 2, sleeveFar);
                    Dot(hand == 11 ? 11 : 0, torso + 1, skin);
                    break;
                }

            case Hands.Guard:
                c.Rect(9, torso, 1, 3, sleeve);
                Dot(10, torso + 2, sleeve);
                Dot(10, torso + 1, skin);
                c.Rect(2, torso, 1, 3, sleeve);
                Dot(2, torso + 3, skin);
                break;
            case Hands.Punch:
                c.Rect(9, torso, 1, 2, sleeve);
                c.Rect(9, torso + 1, 2, 1, sleeve);
                c.Rect(10, torso + 1, 2, 2, skin);
                c.Rect(2, torso, 1, 3, sleeve);
                Dot(3, torso + 2, skin);
                break;
            case Hands.Keys:
            case Hands.KeysAlternate:
                {
                    // Both forearms out over the desk, the fingers rising and falling.
                    bool other = hands == Hands.KeysAlternate;
                    c.Rect(2, torso, 1, 3, sleeve);
                    c.Rect(9, torso, 1, 3, sleeve);
                    Dot(10, torso + 2, sleeve);
                    Dot(11, torso + (other ? 2 : 3), skin);
                    Dot(3, torso + 3, sleeve);
                    Dot(front ? 6 : 1, torso + (other ? 4 : 3), skin);
                    if (front)
                    {
                        c.Rect(4, torso + 3, 2, 1, sleeve);
                    }

                    break;
                }

            case Hands.Lap:
                c.Rect(2, torso, 1, 4, sleeve);
                c.Rect(9, torso, 1, 4, sleeveFar);
                if (front)
                {
                    Dot(3, torso + 4, sleeve);
                    Dot(4, torso + 5, skin);
                    Dot(8, torso + 4, sleeveFar);
                    Dot(7, torso + 5, far);
                }

                break;
            default:
                break;
        }
    }

    private static void Legs(Cell c, Look look, int hips, int frame, Rgb legs, Rgb legsDim)
    {
        Rgb shoe = look.Shoes;
        c.Rect(3, hips, 6, 1, legs);
        c.Rect(8, hips, 1, 1, legsDim);
        if (look.Skirt)
        {
            legs = look.Skin;
            legsDim = look.Skin.Darker(0.18);
        }

        void Leg(int x, int shift, int lift, Rgb color)
        {
            int foot = CellH - 1 - lift;
            for (int y = hips + 1; y < foot; y++)
            {
                int dx = y >= hips + 3 ? shift : y >= hips + 2 ? shift / Math.Max(1, Math.Abs(shift)) : 0;
                c.Set(x + dx, y, color);
                c.Set(x + dx + 1, y, color.Darker(0.1));
            }

            c.Set(x + shift, foot, shoe);
            c.Set(x + shift + 1, foot, shoe);
        }

        switch (frame)
        {
            case 1:
                Leg(3, -1, 0, legsDim);
                Leg(6, 1, 0, legs);
                c.Set(10, CellH - 1, shoe);
                break;
            case 3:
                Leg(6, 1, 0, legsDim);
                Leg(3, -1, 0, legs);
                c.Set(4, CellH - 1, shoe);
                break;
            case 2:
                Leg(3, 1, 1, legsDim);
                Leg(6, -1, 0, legs);
                break;
            case 4:
                Leg(6, 0, 1, legsDim);
                Leg(4, 0, 0, legs);
                break;
            default:
                Leg(3, 0, 0, legs);
                Leg(7, 0, 0, legsDim);
                c.Set(5, CellH - 1, shoe);
                c.Set(9, CellH - 1, shoe);
                c.Set(5, hips + 1, legsDim);
                c.Set(6, hips + 1, legsDim);
                break;
        }
    }

    private static void Arm(Cell c, int x, int torso, int swing, Rgb sleeve, Rgb skin, int side)
    {
        c.Rect(x, torso, 1, 3, sleeve);
        int lower = x + (swing != 0 ? swing * side * -1 : 0);
        lower = Math.Clamp(lower, 1, 10);
        c.Rect(lower, torso + 3, 1, 2, sleeve);
        c.Set(lower, torso + 5, skin);
    }

    private static void Robes(Cell c, Look look, int torso, int frame, bool front)
    {
        Rgb cloth = look.Shirt;
        Rgb lit = cloth.Lighter(0.13);
        Rgb dim = cloth.Darker(0.3);
        int sway = frame == 1 ? 1 : frame == 3 ? -1 : 0;
        for (int y = torso + 4; y < CellH - 1; y++)
        {
            int flare = y >= (look.Female ? 14 : 16) ? 1 : 0;
            int shift = y >= 16 ? sway : 0;
            for (int x = 3 - flare + shift; x <= 8 + flare + shift; x++)
            {
                c.Set(x, y, x <= 3 - flare + shift ? lit : x >= 7 + flare + shift ? dim : (x == 5 + shift && y > torso + 6) ? cloth.Darker(0.16) : cloth);
            }
        }

        int lift = frame is 2 or 4 ? 1 : 0;
        c.Rect(3 + sway, CellH - 1, 2, 1, look.Shoes);
        c.Rect(7 + sway - lift, CellH - 1, 2, 1, look.Shoes.Darker(0.2));

        if (look.Extra == Extra.Cultist)
        {
            for (int x = 2 + sway; x <= 9 + sway; x++)
            {
                c.Set(x, CellH - 2, look.Accent);
            }

            if (front)
            {
                c.Rect(6, torso + 1, 1, 10 - (torso - 8), look.Accent);
            }

            c.Rect(3, torso + 5, 6, 1, look.Accent.Darker(0.2));
        }

        if (look.Extra == Extra.Priest)
        {
            for (int x = 2 + sway; x <= 9 + sway; x++)
            {
                c.Set(x, CellH - 2, CultGold);
            }

            if (front)
            {
                for (int y = torso; y < CellH - 2; y++)
                {
                    c.Set(5, y, Crimson);
                    c.Set(6, y, Crimson.Darker(0.15));
                    c.Set(4, y, y % 2 == 0 ? CultGold : CultGold.Darker(0.15));
                    c.Set(7, y, CultGold.Darker(0.3));
                }

                c.Set(5, torso + 2, CultGold.Lighter(0.4));
                c.Set(6, torso + 2, CultGold);
            }
            else
            {
                c.Rect(3, torso, 6, 10 - (torso - 8), Crimson.Darker(0.1));
                c.Rect(3, torso, 1, 10 - (torso - 8), CultGold.Darker(0.2));
                c.Rect(8, torso, 1, 10 - (torso - 8), CultGold.Darker(0.35));
                c.Rect(5, torso + 3, 2, 3, CultGold);
                c.Rect(4, torso + 4, 4, 1, CultGold);
            }
        }

        if (look.Extra == Extra.Sash)
        {
            // A red sash from shoulder to hip and tied at the waist.
            for (int n = 0; n < 6; n++)
            {
                int x = front ? 3 + n : 8 - n;
                c.Set(x, torso + n, Crimson);
                c.Set(x, torso + n + 1, Crimson.Darker(0.2));
            }

            c.Rect(3, torso + 6, 6, 1, Crimson);
            c.Rect(front ? 7 : 4, torso + 7, 1, Math.Min(3, CellH - torso - 7), Crimson.Darker(0.1));
        }
    }

    private static void Details(Cell c, Look look, bool front, int torso, int hips, bool idle)
    {
        switch (look.Extra)
        {
            case Extra.Backpack:
                if (front)
                {
                    c.Rect(4, torso, 1, 4, look.Accent);
                    c.Rect(1, torso + 1, 1, 4, look.Accent.Darker(0.2));
                }
                else
                {
                    c.Rect(3, torso, 6, 5, look.Accent);
                    c.Rect(3, torso, 6, 1, look.Accent.Lighter(0.18));
                    c.Rect(4, torso + 3, 4, 2, look.Accent.Darker(0.22));
                    c.Rect(8, torso + 1, 1, 4, look.Accent.Darker(0.3));
                }

                break;
            case Extra.Apron:
                if (front)
                {
                    c.Rect(5, torso + 1, 3, 2, look.Accent);
                    c.Rect(4, torso + 3, 5, 6, look.Accent);
                    c.Rect(8, torso + 3, 1, 6, look.Accent.Darker(0.25));
                    c.Set(4, torso, look.Accent);
                    c.Set(8, torso, look.Accent.Darker(0.2));
                    c.Rect(5, torso + 5, 3, 1, look.Accent.Darker(0.2));
                }
                else
                {
                    c.Rect(3, torso + 4, 6, 1, look.Accent);
                    c.Set(5, torso + 5, look.Accent);
                    c.Set(6, torso + 5, look.Accent.Darker(0.2));
                }

                break;
            case Extra.Police:
                if (front)
                {
                    c.Set(7, torso + 1, Gold);
                    c.Set(5, torso, Rgb.Of(120, 140, 190));
                    c.Set(6, torso, Rgb.Of(34, 30, 46));
                    c.Rect(6, torso + 1, 1, 3, Rgb.Of(34, 30, 46));
                }

                c.Rect(3, hips - 1, 6, 1, Rgb.Of(34, 28, 34));
                c.Set(3, hips, Rgb.Of(34, 28, 34));
                c.Set(2, torso, Rgb.Of(110, 130, 180));
                break;
            case Extra.Collar:
                if (front)
                {
                    c.Rect(5, torso, 3, 1, Rgb.Of(238, 234, 224));
                    c.Set(6, torso + 3, Gold);
                    c.Rect(5, torso + 4, 3, 1, Gold);
                    c.Set(6, torso + 5, Gold.Darker(0.2));
                }
                else
                {
                    c.Rect(5, torso, 2, 1, Rgb.Of(200, 196, 190));
                }

                break;
            case Extra.Suit:
                if (front)
                {
                    c.Rect(5, torso, 3, 2, Rgb.Of(232, 228, 216));
                    c.Set(6, torso + 2, Rgb.Of(232, 228, 216));
                    c.Rect(6, torso, 1, 4, look.Accent);
                    c.Set(4, torso + 1, look.Shirt.Darker(0.3));
                    c.Set(8, torso + 1, look.Shirt.Darker(0.4));
                    c.Set(6, torso + 4, Rgb.Of(200, 196, 180));
                }
                else
                {
                    c.Rect(5, torso, 2, 1, Rgb.Of(232, 228, 216));
                    c.Rect(6, torso + 3, 1, 3, look.Shirt.Darker(0.25));
                }

                break;
            case Extra.Coat:
                {
                    Rgb coat = look.Shirt;
                    c.Rect(3, hips, 6, 2, coat);
                    c.Rect(8, hips, 1, 2, coat.Darker(0.25));
                    if (front)
                    {
                        c.Rect(6, torso, 1, 3, look.Legs);
                        c.Set(5, torso, look.Legs);
                        c.Rect(6, torso + 3, 1, hips + 2 - torso - 3, coat.Darker(0.22));
                        c.Set(4, torso + 1, Rgb.Of(70, 70, 80));
                        c.Set(4, torso + 2, Rgb.Of(70, 70, 80));
                        c.Set(5, torso + 3, Rgb.Of(160, 170, 180));
                        c.Set(7, torso + 1, Rgb.Of(190, 60, 50));
                    }

                    break;
                }

            case Extra.Vest:
                c.Rect(3, torso, 6, 5, look.Accent);
                c.Rect(3, torso, 1, 5, look.Accent.Lighter(0.2));
                c.Rect(8, torso, 1, 5, look.Accent.Darker(0.22));
                c.Rect(3, torso + 3, 6, 1, Rgb.Of(236, 232, 190));
                if (front)
                {
                    c.Rect(6, torso, 1, 3, look.Shirt);
                    c.Rect(5, torso, 1, 1, look.Shirt);
                }

                break;
            case Extra.Trench:
                {
                    // The cardboard board hung about his neck, scrawled in red.
                    Rgb card = look.Accent;
                    c.Set(4, torso, Rgb.Of(80, 60, 44));
                    c.Set(8, torso, Rgb.Of(80, 60, 44));
                    c.Rect(3, torso + 2, 6, 6, card);
                    c.Rect(8, torso + 2, 1, 6, card.Darker(0.2));
                    if (front)
                    {
                        c.Rect(4, torso + 3, 4, 1, Crimson);
                        c.Rect(5, torso + 5, 2, 1, Crimson);
                        c.Set(4, torso + 5, Crimson.Lighter(0.3));
                        c.Set(7, torso + 5, Crimson.Lighter(0.3));
                        c.Set(4, torso + 7, Crimson.Darker(0.2));
                        c.Set(6, torso + 7, Crimson.Darker(0.2));
                        c.Set(7, torso + 7, Crimson.Darker(0.2));
                    }
                    else
                    {
                        c.Rect(4, torso + 3, 3, 1, Rgb.Of(80, 60, 50));
                        c.Rect(4, torso + 5, 4, 1, Rgb.Of(80, 60, 50));
                    }

                    break;
                }

            case Extra.Armband:
                Armband(c, front, torso, idle);
                break;
            case Extra.Pyjamas:
                // Broad pale stripes, and buttons down the front.
                c.Rect(4, torso, 1, hips - torso, look.Shirt.Lighter(0.45));
                c.Rect(7, torso, 1, hips - torso, look.Shirt.Lighter(0.35));
                if (front)
                {
                    for (int y = torso + 1; y < hips - 1; y += 2)
                    {
                        c.Set(6, y, Rgb.Of(250, 246, 232));
                    }
                }

                break;
            case Extra.Sport:
                c.Rect(3, torso + 2, 6, 1, Rgb.Of(240, 240, 236));
                if (front)
                {
                    c.Rect(5, torso, 3, 1, look.Skin.Darker(0.1));
                }

                break;
            case Extra.Jumpsuit:
                if (front)
                {
                    c.Rect(7, torso + 1, 2, 2, Rgb.Of(236, 232, 216));
                    c.Set(7, torso + 2, Rgb.Of(60, 50, 50));
                    c.Rect(6, torso, 1, hips - torso - 1, look.Shirt.Darker(0.3));
                }
                else
                {
                    c.Rect(4, torso + 2, 4, 2, Rgb.Of(236, 232, 216));
                }

                break;
            case Extra.Riot:
                c.Rect(3, torso + 1, 6, 3, Rgb.Of(78, 86, 102));
                c.Rect(3, torso + 1, 6, 1, Rgb.Of(108, 118, 134));
                if (front)
                {
                    c.Rect(5, torso + 2, 3, 1, Rgb.Of(210, 208, 196));
                }
                else
                {
                    c.Rect(4, torso + 2, 4, 1, Rgb.Of(210, 208, 196));
                }

                break;
            default:
                if (front && look.Extra == Extra.None && !look.Skirt)
                {
                    c.Rect(5, torso, 2, 1, look.Skin.Darker(0.1));
                }

                break;
        }
    }

    private static void Armband(Cell c, bool front, int torso, bool idle)
    {
        c.Set(2, torso + 1, Crimson.Lighter(0.15));
        c.Set(2, torso + 2, Crimson);
        if (idle)
        {
            c.Set(9, torso + 1, Crimson);
            c.Set(9, torso + 2, Crimson.Darker(0.2));
        }

        if (front)
        {
            c.Set(5, torso + 1, Crimson);
        }
    }

    private static void Head(Cell c, Look look, bool front, int top)
    {
        string[] rows = front ? Heads[look.Head].Front : Heads[look.Head].Back;
        Rgb hair = look.Hair;
        Rgb hat = look.Head switch
        {
            "hardhat" => Rgb.Of(232, 190, 62),
            "cap" or "helmet" => look.Accent,
            _ => hair,
        };
        Rgb hood = look.Extra == Extra.Priest ? Crimson.Darker(0.26) : look.Shirt.Lighter(0.04);
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < 8; x++)
            {
                Rgb? color = rows[y][x] switch
                {
                    'H' => hair,
                    'L' => hair.Lighter(0.22),
                    'D' => hair.Darker(0.3),
                    'S' => look.Skin,
                    's' => look.Skin.Darker(0.2),
                    'e' => Rgb.Of(48, 34, 34),
                    'B' => look.Head == "wild" ? hair.Lighter(0.22) : hair,
                    'b' => look.Head == "wild" ? hair : hair.Darker(0.22),
                    'C' => hat,
                    'c' => hat.Darker(0.28),
                    'g' => look.Head == "hardhat" ? hat.Lighter(0.4) : Gold,
                    'X' => Rgb.Of(128, 166, 190),
                    'R' => hood,
                    'r' => hood.Darker(0.28),
                    'F' => Rgb.Of(34, 24, 32),
                    'G' => CultGold,
                    'm' => Rgb.Of(176, 66, 78),
                    'V' => Rgb.Of(206, 130, 255),
                    _ => null,
                };
                if (color is Rgb set)
                {
                    c.Set(x + 2, top + y, set);
                }
            }
        }

        // Long hair and beards fall over the shoulders.
        if (look.Locks)
        {
            if (front)
            {
                c.Rect(3, top + 6, 1, 5, hair);
                c.Rect(8, top + 6, 1, 4, hair.Darker(0.3));
                c.Set(4, top + 7, hair.Lighter(0.22));
            }
            else
            {
                c.Rect(4, top + 7, 4, 3, hair);
                c.Rect(7, top + 7, 1, 3, hair.Darker(0.3));
            }
        }
        else if (look.Head == "herlong" && front)
        {
            c.Rect(3, top + 7, 1, 4, hair);
            c.Rect(8, top + 7, 1, 3, hair.Darker(0.3));
        }
        else if (look.Head is "herlong" or "mane" && !front)
        {
            c.Rect(3, top + 7, 6, 3, hair);
            c.Rect(7, top + 7, 2, 3, hair.Darker(0.3));
            c.Rect(4, top + 10, 3, 1, hair.Darker(0.15));
        }
        else if (look.Head == "mane")
        {
            c.Rect(2, top + 7, 2, 3, hair);
            c.Rect(8, top + 7, 2, 2, hair.Darker(0.3));
        }
        else if (look.Head == "long" && front)
        {
            c.Rect(3, top + 7, 1, 3, hair);
        }
        else if (look.Head == "long")
        {
            c.Rect(4, top + 7, 4, 2, hair);
            c.Rect(7, top + 7, 1, 2, hair.Darker(0.3));
        }
        else if (look.Head == "wild" && front)
        {
            c.Rect(5, top + 7, 4, 1, hair.Lighter(0.22));
            c.Rect(6, top + 8, 2, 1, hair);
        }
        else if (look.Head == "beard" && front)
        {
            c.Rect(5, top + 7, 3, 1, hair.Darker(0.15));
        }
    }

    private static void Shield(Cell c, bool front, int torso)
    {
        Rgb rim = Rgb.Of(60, 68, 84);
        Rgb face = Rgb.Of(112, 130, 148);
        if (front)
        {
            // Carried before the body on the left of the picture.
            c.Rect(0, torso, 5, 10 - (torso - 8), rim);
            c.Rect(1, torso + 1, 3, 8 - (torso - 8), face);
            c.Rect(1, torso + 1, 1, 4, face.Lighter(0.35));
            c.Rect(1, torso + 4, 3, 2, Rgb.Of(214, 210, 198));
        }
        else
        {
            c.Rect(0, torso, 2, 9 - (torso - 8), rim);
            c.Rect(1, torso + 1, 1, 7 - (torso - 8), face);
        }
    }

    private static void Lying(Cell c, Look look, int breath)
    {
        bool robed = look.Extra is Extra.Sash or Extra.Priest or Extra.Cultist;
        Rgb shirt = look.Extra == Extra.Vest ? look.Accent : look.Shirt;
        Rgb legs = robed || look.Extra == Extra.Trench ? look.Shirt.Darker(0.12) : look.Legs;

        // Head to the left, on its back.
        c.Rect(0, 15, 4, 4, look.Skin);
        c.Rect(0, 15, 2, 4, look.Hair);
        c.Rect(1, 14, 2, 1, look.Hair);
        c.Set(3, 16, Rgb.Of(48, 34, 34));
        c.Set(3, 15, look.Skin.Lighter(0.1));
        switch (look.Head)
        {
            case "cap":
            case "helmet":
                c.Rect(0, 15, 2, 4, look.Accent);
                c.Rect(0, 14, 3, 1, look.Accent);
                break;
            case "hardhat":
                c.Set(0, 19, Rgb.Of(232, 190, 62));
                c.Rect(0, 14, 3, 2, Rgb.Of(232, 190, 62));
                break;
            case "hood":
            case "highhood":
                Rgb hood = look.Extra == Extra.Priest ? Crimson.Darker(0.26) : look.Shirt;
                c.Rect(0, 14, 3, 5, hood);
                break;
            case "beard":
            case "wild":
                c.Rect(3, 17, 2, 2, look.Hair);
                break;
            default:
                break;
        }

        // Torso and legs along the ground, one arm flung out; the chest rises with each breath.
        c.Rect(4, 15 - breath, 4, 4 + breath, shirt);
        c.Rect(4, 15 - breath, 4, 1, shirt.Lighter(0.15));
        c.Rect(4, 18, 4, 1, shirt.Darker(0.25));
        c.Rect(8, 16, 3, 3, legs);
        c.Rect(8, 18, 3, 1, legs.Darker(0.3));
        c.Rect(11, 16, 1, 3, look.Shoes);
        c.Set(9, 17, legs.Darker(0.3));
        c.Set(10, 17, legs.Darker(0.3));
        c.Rect(5, 18, 3, 1, shirt.Darker(0.38));
        c.Set(8, 18, look.Skin);
        c.Rect(2, 19, 9, 1, Rgb.Of(62, 52, 50));
        if (look.Extra is Extra.Cultist or Extra.Sash or Extra.Priest)
        {
            c.Rect(7, 15, 1, 4, Crimson);
        }
        else if (look.Extra == Extra.Armband || look.Band)
        {
            c.Rect(5, 17, 1, 2, Crimson);
        }
        else if (look.Extra == Extra.Riot)
        {
            c.Rect(6, 13, 5, 3, Rgb.Of(112, 130, 148));
            c.Rect(6, 13, 5, 1, Rgb.Of(60, 68, 84));
        }
    }

    /// <summary>A summoned thing of smoke with burning eyes; it has no feet, only a trailing tail.</summary>
    private static void Shade(Cell c, bool front, int frame, bool down, bool clawing)
    {
        Rgb deep = Rgb.Of(26, 18, 36);
        Rgb body = Rgb.Of(46, 30, 66);
        Rgb edge = Rgb.Of(82, 52, 112);
        Rgb wisp = Rgb.Of(122, 80, 164);
        double phase = frame * 1.6;
        for (int y = down ? 13 : 2; y < CellH; y++)
        {
            double t = down ? (y - 13) / 6.0 : (y - 2) / 17.0;
            double half = down ? 2.5 + (t * 3.5) : t < 0.25 ? 1.8 + (t * 6) : t < 0.6 ? 3.8 - ((t - 0.25) * 1.2) : 3.4 - ((t - 0.6) * 5);
            double sway = down ? 0 : Math.Sin((y * 0.7) + phase) * Math.Max(0, t - 0.45) * 3.5;
            for (int x = 0; x < CellW; x++)
            {
                double d = Math.Abs(x + 0.5 - 6 - sway) / Math.Max(half, 0.8);
                if (d > 1.25)
                {
                    continue;
                }

                double noise = Dither.Threshold(x + (frame * 5), y + (frame * 3));
                if (d > 0.95 && noise > 0.45)
                {
                    continue;
                }

                if (t > 0.78 && noise > 1.7 - t - (t - 0.78))
                {
                    continue;
                }

                c.Set(x, y, d > 0.85 ? (noise > 0.2 ? edge : wisp) : x < 6 && d > 0.45 ? body : d < 0.4 && y > 8 ? deep : body);
            }
        }

        if (down)
        {
            c.Set(4, 16, wisp);
            c.Set(7, 16, wisp);
            return;
        }

        // Horn-like wisps, claws and eyes.
        c.Set(3, 2 + (frame % 2), edge);
        c.Set(8, 2 + ((frame + 1) % 2), edge);
        c.Set(2, 1 + (frame % 2), wisp);
        c.Set(9, 1 + ((frame + 1) % 2), wisp);
        int reach = clawing ? -3 : frame is 1 or 2 ? 1 : 0;
        c.Set(1, 10 + (frame % 2), edge);
        c.Set(1, 11 + (frame % 2), edge);
        c.Set(0, 12 + (frame % 2), wisp);
        c.Set(10, 10 + reach, edge);
        c.Set(10, 11 + reach, edge);
        c.Set(11, 12 + reach, wisp);
        c.Set(11, 10 + reach, wisp);
        if (front)
        {
            c.Set(5, 5, Rgb.Of(232, 190, 255));
            c.Set(8, 5, Rgb.Of(232, 190, 255));
            c.Set(5, 6, Rgb.Of(170, 92, 232));
            c.Set(7, 5, Rgb.Of(170, 92, 232));
            if (clawing)
            {
                c.Rect(5, 8, 3, 1, Rgb.Of(170, 92, 232));
            }
        }
    }
}

/// <summary>Cars as little isometric solids, 64x48 to a cell, the middle of their footprint at (32, 34).</summary>
static class CarArt
{
    private const int CellW = 64;
    private const int CellH = 48;

    private readonly record struct V(double A, double B, double Z);

    /// <summary>A flat polygon of the car in its own coordinates (along, to the right, up) with what is painted on it.</summary>
    private sealed record Panel(V[] Points, Rgb Color, V[][] Windows)
    {
        public Rgb? Glass { get; init; }
    }

    private static readonly Rgb GlassDim = Rgb.Of(70, 90, 112);
    private static readonly Rgb GlassLit = Rgb.Of(104, 134, 156);
    private static readonly Rgb Tyre = Rgb.Of(34, 30, 34);
    private static readonly Rgb Hub = Rgb.Of(176, 176, 170);
    private static readonly Rgb Chrome = Rgb.Of(164, 168, 170);
    private static readonly Rgb Head = Rgb.Of(250, 236, 170);
    private static readonly Rgb Tail = Rgb.Of(214, 52, 44);

    private sealed class Car(Canvas canvas, int heading)
    {
        // Forward in the world for NE (-Y), SE (+X), SW (+Y) and NW (-X); the right-hand side is a quarter turn on.
        private readonly (double X, double Y) forward = heading switch { 0 => (0, -1), 1 => (1, 0), 2 => (0, 1), _ => (-1, 0) };

        private (double X, double Y) Right => (-forward.Y, forward.X);

        private (double X, double Y, double Z) World(V v) => ((v.A * forward.X) + (v.B * Right.X), (v.A * forward.Y) + (v.B * Right.Y), v.Z);

        private Pt Screen(V v)
        {
            (double x, double y, double z) = World(v);
            return new Pt(32 + (16 * (x - y)), 34 + (8 * (x + y)) - z);
        }

        /// <summary>The outward normal of a face of a convex solid, in world terms, scaled so cells and pixels compare.</summary>
        private (double X, double Y, double Z) Normal(V[] face, V centre)
        {
            (double X, double Y, double Z) p0 = World(face[0]);
            (double X, double Y, double Z) p1 = World(face[1]);
            (double X, double Y, double Z) p2 = World(face[2]);
            (double X, double Y, double Z) e1 = (p1.X - p0.X, p1.Y - p0.Y, (p1.Z - p0.Z) / 16);
            (double X, double Y, double Z) e2 = (p2.X - p0.X, p2.Y - p0.Y, (p2.Z - p0.Z) / 16);
            (double X, double Y, double Z) n = ((e1.Y * e2.Z) - (e1.Z * e2.Y), (e1.Z * e2.X) - (e1.X * e2.Z), (e1.X * e2.Y) - (e1.Y * e2.X));
            (double X, double Y, double Z) c = World(centre);
            double outward = (n.X * (p0.X - c.X)) + (n.Y * (p0.Y - c.Y)) + (n.Z * ((p0.Z - c.Z) / 16));
            double sign = outward < 0 ? -1 : 1;
            double length = Math.Sqrt((n.X * n.X) + (n.Y * n.Y) + (n.Z * n.Z)) * sign;
            return (n.X / length, n.Y / length, n.Z / length);
        }

        public bool Faces(double a, double b)
        {
            (double x, double y, double _) = World(new V(a, b, 0));
            return x + y > 0.01;
        }

        public void Fill(V[] points, Rgb color) => canvas.FillPolygon([.. points.Select(Screen)], (_, _) => color);

        public void Line(V a, V b, Rgb color) => canvas.Line(Screen(a), Screen(b), color);

        public void Dot(V v, int dx, int dy, Rgb color)
        {
            Pt p = Screen(v);
            canvas.Set((int)Math.Floor(p.X) + dx, (int)Math.Floor(p.Y) + dy, color);
        }

        /// <summary>
        /// A solid between two rectangles along the car: the lower from a0 to a1 and the upper from a2 to a3,
        /// each as wide as given. Only the faces turned to the viewer are drawn, lit from the left.
        /// </summary>
        public void Prism(double a0, double a1, double z0, double w0, double a2, double a3, double z1, double w1, Rgb color, V[][]? sideWindows = null, bool frontGlass = false, bool rearGlass = false)
        {
            V rl0 = new(a0, -w0, z0);
            V rr0 = new(a0, w0, z0);
            V fl0 = new(a1, -w0, z0);
            V fr0 = new(a1, w0, z0);
            V rl1 = new(a2, -w1, z1);
            V rr1 = new(a2, w1, z1);
            V fl1 = new(a3, -w1, z1);
            V fr1 = new(a3, w1, z1);
            V centre = new((a0 + a1 + a2 + a3) / 4, 0, (z0 + z1) / 2);
            (V[] Points, int Kind)[] faces =
            [
                ([rl1, fl1, fr1, rr1], 0),
                ([fr0, fl0, fl1, fr1], 1),
                ([rl0, rr0, rr1, rl1], 2),
                ([rr0, fr0, fr1, rr1], 3),
                ([fl0, rl0, rl1, fl1], 4),
            ];
            foreach ((V[] points, int kind) in faces)
            {
                (double x, double y, double z) = Normal(points, centre);
                if (x + y + z <= 0.05)
                {
                    continue;
                }

                double light = (z * 0.3) + (y * 0.02) - (x * 0.26);
                Rgb shade = light >= 0 ? color.Lighter(Math.Min(0.4, light)) : color.Darker(Math.Min(0.4, -light));
                Fill(points, shade);
                Rgb glass = y > 0.5 ? GlassLit : GlassDim;
                if ((kind == 1 && frontGlass) || (kind == 2 && rearGlass))
                {
                    V[] pane = Inset(points, 0.14);
                    Fill(pane, glass);
                    Line(Lerp(pane[0], pane[2], 0.15), Lerp(pane[0], pane[2], 0.45), GlassLit.Lighter(0.4));
                }

                if (kind is 3 or 4 && sideWindows is not null)
                {
                    double side = kind == 3 ? 1 : -1;
                    foreach (V[] window in sideWindows)
                    {
                        // Window corners are given as (along, up) on the side; the side leans in as it rises.
                        V[] pane = [.. window.Select(v => new V(v.A, side * (w0 + ((w1 - w0) * (v.Z - z0) / (z1 - z0))), v.Z))];
                        Fill(pane, glass);
                    }
                }
            }
        }

        private static V Lerp(V a, V b, double t) => new(a.A + ((b.A - a.A) * t), a.B + ((b.B - a.B) * t), a.Z + ((b.Z - a.Z) * t));

        private static V[] Inset(V[] quad, double t)
        {
            V middle = new(quad.Average(v => v.A), quad.Average(v => v.B), quad.Average(v => v.Z));
            return [.. quad.Select(v => Lerp(v, middle, t))];
        }

        /// <summary>A wheel standing in the plane of one side.</summary>
        public void Wheel(double a, double b, double radius = 4.2)
        {
            Pt centre = Screen(new V(a, b, radius - 0.4));
            Pt along = Screen(new V(a + 1, b, radius - 0.4));
            double slope = (along.Y - centre.Y) / (along.X - centre.X);
            for (int y = (int)(centre.Y - radius - 4); y <= (int)(centre.Y + radius + 4); y++)
            {
                for (int x = (int)(centre.X - radius - 1); x <= (int)(centre.X + radius + 1); x++)
                {
                    double dx = x + 0.5 - centre.X;
                    double dy = y + 0.5 - centre.Y - (slope * dx);
                    double r = Math.Sqrt((dx * dx / 0.8) + (dy * dy));
                    if (r <= radius)
                    {
                        canvas.Set(x, y, r < 1.3 ? Hub.Darker(0.2) : r < 2.3 ? Hub : Tyre);
                    }
                }
            }
        }

        public void Wheels(double rear, double front, double half, bool near)
        {
            foreach (double side in new[] { -1.0, 1.0 })
            {
                if (Faces(0, side) == near)
                {
                    Wheel(rear, side * half);
                    Wheel(front, side * half);
                }
            }
        }

        /// <summary>Head lamps and tail lamps on whichever end is in view.</summary>
        public void Lamps(double front, double rear, double half, int z)
        {
            if (Faces(1, 0))
            {
                foreach (double side in new[] { -0.7, 0.7 })
                {
                    Fill([new V(front, (side * half) - 0.1, z), new V(front, (side * half) + 0.1, z), new V(front, (side * half) + 0.1, z + 2.4), new V(front, (side * half) - 0.1, z + 2.4)], Head);
                }

                Line(new V(front, -half, z - 2), new V(front, half, z - 2), Chrome);
                Fill([new V(front, -half * 0.3, z), new V(front, half * 0.3, z), new V(front, half * 0.3, z + 2), new V(front, -half * 0.3, z + 2)], Tyre);
            }

            if (Faces(-1, 0))
            {
                foreach (double side in new[] { -0.75, 0.75 })
                {
                    Fill([new V(rear, (side * half) - 0.09, z), new V(rear, (side * half) + 0.09, z), new V(rear, (side * half) + 0.09, z + 2.6), new V(rear, (side * half) - 0.09, z + 2.6)], Tail);
                }

                Line(new V(rear, -half, z - 2), new V(rear, half, z - 2), Chrome);
                Fill([new V(rear, -0.14, z - 1), new V(rear, 0.14, z - 1), new V(rear, 0.14, z + 1), new V(rear, -0.14, z + 1)], Rgb.Of(226, 222, 200));
            }
        }

        /// <summary>A line drawn along both visible sides.</summary>
        public void SideLine(double a0, double a1, double half, double z, Rgb color)
        {
            foreach (double side in new[] { -1.0, 1.0 })
            {
                if (Faces(0, side))
                {
                    Line(new V(a0, side * half, z), new V(a1, side * half, z), color);
                }
            }
        }

        public void SidePatch(double a0, double a1, double half, double z0, double z1, Rgb color)
        {
            foreach (double side in new[] { -1.0, 1.0 })
            {
                if (Faces(0, side))
                {
                    Fill([new V(a0, side * half, z0), new V(a1, side * half, z0), new V(a1, side * half, z1), new V(a0, side * half, z1)], color);
                }
            }
        }

        public void Shadow(double a, double b)
        {
            Fill([new V(-a, -b, 0), new V(a, -b, 0), new V(a, b, 0), new V(-a, b, 0)], Rgb.Of(42, 36, 38));
        }
    }

    private static V[] Pane(double a0, double a1, double b0, double b1, double z0, double z1) =>
        [new V(a0, 0, z0), new V(a1, 0, z0), new V(b1, 0, z1), new V(b0, 0, z1)];

    public static Canvas Sheet()
    {
        Canvas sheet = new(4 * CellW, 16 * CellH);
        for (int model = 0; model < 16; model++)
        {
            for (int heading = 0; heading < 4; heading++)
            {
                Canvas cell = new(CellW, CellH);
                Draw(new Car(cell, heading), model);
                cell.SelectiveOutline(Pal.Outline, 0.5);
                sheet.Blit(cell, heading * CellW, model * CellH);
                sheet.Lose(cell.Clipped);
            }
        }

        return sheet;
    }

    private static void Draw(Car car, int model)
    {
        Rgb red = Rgb.Of(172, 60, 50);
        Rgb blue = Rgb.Of(70, 104, 152);
        Rgb white = Rgb.Of(218, 212, 198);
        Rgb green = Rgb.Of(84, 128, 88);
        Rgb brown = Rgb.Of(138, 96, 62);
        Rgb yellow = Rgb.Of(226, 174, 50);
        Rgb black = Rgb.Of(56, 52, 62);

        car.Shadow(1.12, 0.52);
        car.Wheels(-0.7, 0.72, 0.5, near: false);
        switch (model)
        {
            case 0:
            case 1:
            case 2:
                Sedan(car, model == 0 ? red : model == 1 ? blue : white, null);
                break;
            case 3:
                Hatchback(car, green);
                break;
            case 4:
                Pickup(car, brown);
                break;
            case 5:
                Van(car, white);
                break;
            case 6:
                Bus(car, yellow);
                break;
            case 9:
                Sedan(car, Rgb.Of(232, 184, 40), null);
                car.Prism(-0.3, 0.02, 17, 0.2, -0.3, 0.02, 20, 0.2, Rgb.Of(238, 234, 220));
                break;
            case 10:
                Sedan(car, Rgb.Of(160, 164, 170), null);
                break;
            case 11:
                Sedan(car, Rgb.Of(52, 96, 84), null);
                break;
            case 12:
                Hatchback(car, Rgb.Of(116, 42, 58));
                break;
            case 13:
                Pickup(car, Rgb.Of(62, 96, 142));
                break;
            case 14:
                Van(car, Rgb.Of(128, 90, 60));
                break;
            case 15:
                Hatchback(car, Rgb.Of(206, 118, 48));
                break;
            default:
                Sedan(car, black, white);
                LightBar(car, model == 7);
                break;
        }
    }

    private static void Sedan(Car car, Rgb paint, Rgb? doors)
    {
        car.Prism(-1.16, 1.16, 3, 0.55, -1.14, 1.12, 10, 0.55, paint);
        if (doors is Rgb panel)
        {
            car.SidePatch(-0.5, 0.52, 0.55, 3.5, 10, panel);
        }

        car.Wheels(-0.72, 0.74, 0.57, near: true);
        car.Prism(-0.84, 0.56, 10, 0.53, -0.56, 0.24, 17, 0.45, doors ?? paint,
            [Pane(-0.66, -0.2, -0.5, -0.2, 11.2, 15.8), Pane(-0.08, 0.38, -0.08, 0.17, 11.2, 15.8)], frontGlass: true, rearGlass: true);
        car.SideLine(-0.14, -0.14, 0.55, 8, paint.Darker(0.35));
        car.SideLine(-0.45, -0.3, 0.55, 8.5, Chrome);
        car.SideLine(0.1, 0.25, 0.55, 8.5, Chrome);
        car.Lamps(1.16, -1.16, 0.55, 6);
    }

    private static void Hatchback(Car car, Rgb paint)
    {
        car.Prism(-1.02, 1.08, 3, 0.55, -1.02, 1.04, 10, 0.55, paint);
        car.Wheels(-0.66, 0.7, 0.57, near: true);
        car.Prism(-1.0, 0.5, 10, 0.53, -0.88, 0.14, 17.5, 0.45, paint,
            [Pane(-0.78, -0.3, -0.74, -0.3, 11.2, 16.2), Pane(-0.18, 0.3, -0.18, 0.08, 11.2, 16.2)], frontGlass: true, rearGlass: true);
        car.SideLine(-0.24, -0.1, 0.55, 8.5, Chrome);
        car.Lamps(1.08, -1.02, 0.55, 6);
    }

    private static void Pickup(Car car, Rgb paint)
    {
        // The bed first or last, whichever is farther from the viewer.
        void Bed()
        {
            car.Prism(-1.16, -0.2, 3, 0.55, -1.16, -0.2, 8, 0.55, paint);
            car.Fill([new(-1.08, -0.46, 8), new(-0.28, -0.46, 8), new(-0.28, 0.46, 8), new(-1.08, 0.46, 8)], paint.Darker(0.45));
            car.Prism(-1.16, -1.08, 8, 0.55, -1.16, -1.08, 11, 0.55, paint);
            double far = car.Faces(0, 1) ? -1 : 1;
            car.Prism(-1.08, -0.2, 8, 0.04, -1.08, -0.2, 8.5, 0.04, paint);
            foreach (double side in new[] { far, -far })
            {
                car.Fill([new(-1.16, side * 0.55, 8), new(-0.2, side * 0.55, 8), new(-0.2, side * 0.55, 11), new(-1.16, side * 0.55, 11)], side == far ? paint.Darker(0.25) : paint);
                car.Line(new(-1.16, side * 0.55, 11), new(-0.2, side * 0.55, 11), paint.Lighter(0.3));
            }

            // A load in the back.
            car.Prism(-0.9, -0.5, 8, 0.24, -0.9, -0.5, 13, 0.24, Rgb.Of(170, 132, 86));
        }

        void Cab()
        {
            car.Prism(-0.2, 1.16, 3, 0.55, -0.2, 1.12, 11, 0.55, paint);
            car.Prism(-0.2, 0.66, 11, 0.54, -0.18, 0.38, 19, 0.47, paint,
                [Pane(-0.08, 0.48, -0.08, 0.3, 12.2, 17.6)], frontGlass: true, rearGlass: true);
        }

        if (car.Faces(1, 0))
        {
            Bed();
            Cab();
        }
        else
        {
            Cab();
            Bed();
        }

        car.Wheels(-0.72, 0.74, 0.57, near: true);
        car.SideLine(0.0, 0.14, 0.55, 9, Chrome);
        car.Lamps(1.16, -1.16, 0.55, 6);
    }

    private static void Van(Car car, Rgb paint)
    {
        void Nose() => car.Prism(0.66, 1.16, 3, 0.55, 0.66, 1.1, 11, 0.54, paint);
        void Box() => car.Prism(-1.16, 0.66, 3, 0.57, -1.16, 0.66, 20, 0.55, paint);
        void Screen() => car.Prism(0.5, 0.92, 11, 0.54, 0.5, 0.68, 18, 0.52, paint, [Pane(0.54, 0.8, 0.54, 0.68, 12, 16.6)], frontGlass: true);
        if (car.Faces(1, 0))
        {
            Box();
            Screen();
            Nose();
        }
        else
        {
            Screen();
            Nose();
            Box();
        }

        car.Wheels(-0.72, 0.74, 0.58, near: true);
        car.SidePatch(-1.1, 0.5, 0.56, 9, 11, Rgb.Of(74, 116, 150));
        car.SideLine(-0.1, -0.1, 0.57, 18, paint.Darker(0.3));
        car.SideLine(-0.8, -0.8, 0.57, 18, paint.Darker(0.3));
        car.Lamps(1.16, -1.16, 0.55, 6);
        if (car.Faces(-1, 0))
        {
            car.Line(new(-1.16, 0, 4), new(-1.16, 0, 19), paint.Darker(0.35));
        }
    }

    private static void Bus(Car car, Rgb paint)
    {
        void Nose() => car.Prism(0.74, 1.18, 3, 0.54, 0.74, 1.16, 10, 0.52, paint);
        void Body() => car.Prism(-1.18, 0.76, 3, 0.56, -1.18, 0.74, 20, 0.54, paint);
        if (car.Faces(1, 0))
        {
            Body();
            Nose();
            car.Fill([new(0.76, -0.46, 11), new(0.76, 0.46, 11), new(0.75, 0.46, 17), new(0.75, -0.46, 17)], GlassLit);
            car.Line(new(0.76, 0, 11), new(0.75, 0, 17), paint.Darker(0.3));
        }
        else
        {
            Nose();
            Body();
            car.Fill([new(-1.18, -0.4, 11), new(-1.18, 0.4, 11), new(-1.18, 0.4, 16), new(-1.18, -0.4, 16)], GlassDim);
        }

        for (double a = -1.08; a < 0.6; a += 0.28)
        {
            car.SidePatch(a, a + 0.2, 0.555, 11.5, 16.5, car.Faces(0, 1) ? GlassLit : GlassDim);
        }

        car.Wheels(-0.74, 0.8, 0.57, near: true);
        car.SideLine(-1.18, 0.76, 0.565, 9, Rgb.Of(44, 38, 40));
        car.SideLine(-1.18, 0.76, 0.565, 7, Rgb.Of(44, 38, 40));
        car.Lamps(1.18, -1.18, 0.54, 6);
        car.Dot(new V(0.6, 0, 20), 0, -1, Tail);
        car.Dot(new V(-1.05, 0, 20), 0, -1, Tail);
    }

    private static void LightBar(Car car, bool redLit)
    {
        Rgb redOn = Rgb.Of(255, 84, 66);
        Rgb redOff = Rgb.Of(112, 40, 40);
        Rgb blueOn = Rgb.Of(90, 164, 255);
        Rgb blueOff = Rgb.Of(40, 56, 108);
        Rgb left = redLit ? redOn : redOff;
        Rgb right = redLit ? blueOff : blueOn;
        void Half(double b0, double b1, Rgb color)
        {
            double middle = (b0 + b1) / 2;
            car.Fill([new(-0.3, b0, 19.6), new(-0.08, b0, 19.6), new(-0.08, b1, 19.6), new(-0.3, b1, 19.6)], color.Lighter(0.25));
            foreach (double a in new[] { -0.3, -0.08 })
            {
                if (car.Faces(a > -0.2 ? 1 : -1, 0))
                {
                    car.Fill([new(a, b0, 17), new(a, b1, 17), new(a, b1, 19.6), new(a, b0, 19.6)], color);
                }
            }

            foreach (double b in new[] { b0, b1 })
            {
                if (car.Faces(0, b > middle ? 1 : -1))
                {
                    car.Fill([new(-0.3, b, 17), new(-0.08, b, 17), new(-0.08, b, 19.6), new(-0.3, b, 19.6)], color.Darker(0.15));
                }
            }
        }

        bool rightNear = car.Faces(0, 1);
        if (rightNear)
        {
            Half(-0.4, -0.02, left);
            Half(0.02, 0.4, right);
        }
        else
        {
            Half(0.02, 0.4, right);
            Half(-0.4, -0.02, left);
        }

        // A gleam over whichever lamp is lit.
        car.Dot(new V(-0.19, redLit ? -0.22 : 0.22, 21), 0, -1, redLit ? redOn.Lighter(0.4) : blueOn.Lighter(0.4));
        car.SidePatch(-0.3, 0.3, 0.552, 6, 8, Rgb.Of(206, 166, 72));
    }
}

/// <summary>Spell effects, four frames each, centred in 32x32 cells.</summary>
static class EffectArt
{
    private const int Size = 32;

    private static readonly Rgb Deep = Rgb.Of(62, 32, 92);
    private static readonly Rgb Purple = Rgb.Of(118, 64, 168);
    private static readonly Rgb Violet = Rgb.Of(176, 112, 230);
    private static readonly Rgb Pale = Rgb.Of(226, 188, 250);
    private static readonly Rgb White = Rgb.Of(252, 244, 232);

    public static Canvas Sheet()
    {
        Canvas sheet = new(4 * Size, 7 * Size);
        for (int kind = 0; kind < 7; kind++)
        {
            for (int frame = 0; frame < 4; frame++)
            {
                Canvas cell = new(Size, Size);
                Action<Canvas, int> paint = kind switch
                {
                    0 => Hex,
                    1 => Dread,
                    2 => Whisper,
                    3 => Mend,
                    4 => Portal,
                    5 => Hit,
                    _ => Smoke,
                };
                paint(cell, frame);
                sheet.Blit(cell, frame * Size, kind * Size);
                sheet.Lose(cell.Clipped);
            }
        }

        return sheet;
    }

    private static void Each(Canvas c, Func<double, double, int, int, Rgb?> paint)
    {
        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                if (paint(x + 0.5 - 16, y + 0.5 - 16, x, y) is Rgb color)
                {
                    c.Set(x, y, color);
                }
            }
        }
    }

    private static void Line(Canvas c, double x0, double y0, double x1, double y1, Rgb color) =>
        c.Line(new Pt(16 + x0, 16 + y0), new Pt(16 + x1, 16 + y1), color);

    private static void Spark(Canvas c, int x, int y, int arm, Rgb core, Rgb edge)
    {
        for (int i = 1; i <= arm; i++)
        {
            Rgb color = i == arm ? edge.Darker(0.2) : edge;
            c.Set(x + i, y, color);
            c.Set(x - i, y, color);
            c.Set(x, y + i, color);
            c.Set(x, y - i, color);
        }

        c.Set(x, y, core);
    }

    private static void Hex(Canvas c, int frame)
    {
        double radius = new[] { 5.0, 9.0, 12.0, 14.0 }[frame];
        Pt[] hex = [.. Enumerable.Range(0, 6).Select(n => new Pt(Math.Cos((n * Math.PI / 3) + (frame * 0.25)) * radius, Math.Sin((n * Math.PI / 3) + (frame * 0.25)) * radius))];
        if (frame < 2)
        {
            Each(c, (dx, dy, x, y) =>
            {
                double r = Math.Sqrt((dx * dx) + (dy * dy));
                double core = frame == 0 ? 5 : 6.5;
                return r < core * 0.4 ? White : r < core * 0.65 ? Pale : r < core && Dither.Threshold(x, y) > (r / core) - 0.4 ? Violet : null;
            });
        }

        for (int n = 0; n < 6; n++)
        {
            Pt a = hex[n];
            Pt b = hex[(n + 1) % 6];
            if (frame == 3)
            {
                // Nothing left but straight shards flying outward.
                Line(c, a.X * 0.72, a.Y * 0.72, a.X, a.Y, Purple);
                Spark(c, 16 + (int)Math.Round((a.X + b.X) * 0.34), 16 + (int)Math.Round((a.Y + b.Y) * 0.34), 1, Pale, Violet);
                continue;
            }

            Line(c, a.X, a.Y, b.X, b.Y, frame == 2 ? Purple : Violet);
            Line(c, a.X * 0.86, a.Y * 0.86, b.X * 0.86, b.Y * 0.86, frame == 2 ? Deep : Purple);

            // A bolt crackling out to each corner, kinked one way and then the other.
            double angle = Math.Atan2(a.Y, a.X) + (n % 2 == 0 ? 0.24 : -0.24);
            double mid = radius * 0.55;
            Line(c, 0, 0, Math.Cos(angle) * mid, Math.Sin(angle) * mid, frame < 2 ? Pale : Violet);
            Line(c, Math.Cos(angle) * mid, Math.Sin(angle) * mid, a.X, a.Y, frame < 2 ? Violet : Purple);
            Spark(c, 16 + (int)Math.Round(a.X * 0.98), 16 + (int)Math.Round(a.Y * 0.98), 1, White, Violet);
        }
    }

    private static void Cloud(Canvas c, (double X, double Y, double R)[] lumps, Rgb[] ramp, double fade, int seed)
    {
        Each(c, (dx, dy, x, y) =>
        {
            double best = -1;
            double light = 0;
            foreach ((double cx, double cy, double r) in lumps)
            {
                double d = 1 - (Math.Sqrt(Math.Pow(dx - cx, 2) + Math.Pow(dy - cy, 2)) / r);
                if (d > best)
                {
                    best = d;
                    light = (-(dx - cx) - ((dy - cy) * 1.4)) / r;
                }
            }

            if (best <= 0 || Dither.Threshold(x + seed, y + (seed * 7)) < fade * (1.2 - best))
            {
                return null;
            }

            return Dither.Pick(ramp, 1.2 + (light * 1.1) + (best < 0.18 ? -0.8 : 0), x, y);
        });
    }

    private static void Dread(Canvas c, int frame)
    {
        double grow = new[] { 0.65, 0.9, 1.0, 1.08 }[frame];
        double turn = frame * 0.9;
        Rgb[] ramp = [Rgb.Of(34, 22, 44), Rgb.Of(54, 34, 70), Rgb.Of(82, 52, 100), Rgb.Of(112, 76, 130)];
        (double X, double Y, double R)[] lumps = [(0, -1, 10 * grow), .. Enumerable.Range(0, 6).Select(n => (Math.Cos(turn + n) * 8 * grow, Math.Sin(turn + n) * 7 * grow, 5.5 * grow))];
        Cloud(c, lumps, ramp, frame == 3 ? 0.65 : 0.03, frame * 3);

        // The death's head in it.
        Rgb bone = frame == 3 ? Violet : Rgb.Of(214, 196, 220);
        Rgb hollow = Rgb.Of(22, 14, 28);
        string[] skull = ["..bbbbb..", ".bbbbbbb.", "bbbbbbbbb", "bhhbbbhhb", "bhhbbbhhb", "bbbbhbbbb", ".bbbbbbb.", "..bhbhb..", "..bhbhb.."];
        int open = frame % 2;
        for (int r = 0; r < skull.Length; r++)
        {
            for (int i = 0; i < 9; i++)
            {
                if (skull[r][i] != '.' && (frame != 0 || r is 3 or 4))
                {
                    int y = 10 + r + (r > 6 ? open : 0);
                    c.Set(12 + i, y, skull[r][i] == 'h' ? hollow : frame == 0 ? Violet : r > 5 || i > 6 ? bone.Darker(0.25) : bone);
                }
            }
        }
    }

    private static void Whisper(Canvas c, int frame)
    {
        for (int arm = 0; arm < 3; arm++)
        {
            double phase = (arm * 2 * Math.PI / 3) + (frame * Math.PI / 6);
            for (int n = 0; n < 26; n++)
            {
                double t = n / 25.0;
                double angle = phase + (t * 3.4);
                double radius = 3 + (t * 10);
                int x = 16 + (int)Math.Round(Math.Cos(angle) * radius);
                int y = 16 + (int)Math.Round((Math.Sin(angle) * radius * 0.7) - (t * 3) + 1.5);
                Rgb color = t > 0.8 ? Pale : t > 0.5 ? Violet : t > 0.25 ? Purple : Deep;
                c.Set(x, y, color);
                if (t is > 0.3 and < 0.85)
                {
                    c.Set(x, y + 1, color.Darker(0.3));
                }

                if (n == 25)
                {
                    Spark(c, x, y, 1, White, Pale);
                }
            }
        }

        Spark(c, 16, 16, 1 + (frame % 2), White, Violet);
    }

    private static void Mend(Canvas c, int frame)
    {
        Rgb green = Rgb.Of(112, 200, 112);
        Rgb gold = Rgb.Of(236, 196, 80);
        (int X, int Y, int Phase)[] sparks = [(16, 22, 0), (9, 19, 1), (23, 20, 2), (13, 13, 3), (21, 11, 1), (7, 10, 2), (17, 7, 0), (26, 14, 3), (11, 25, 2), (21, 26, 1)];
        foreach ((int x, int y, int phase) in sparks)
        {
            int step = (frame + phase) % 4;
            int up = y - (frame * 2);
            int arm = new[] { 0, 1, 2, 1 }[step];
            Rgb color = phase % 2 == 0 ? green : gold;
            Spark(c, x, Math.Max(3, up), arm, White, color);
        }

        // A soft ring on the ground beneath.
        Each(c, (dx, dy, x, y) =>
        {
            double r = Math.Sqrt((dx * dx) + Math.Pow((dy - 9) * 2, 2));
            double ring = 6 + (frame * 2);
            return Math.Abs(r - ring) < 1.2 && Dither.Threshold(x, y) > frame * 0.18 ? (r > ring ? green : gold) : null;
        });
    }

    private static void Portal(Canvas c, int frame)
    {
        double rx = new[] { 7.0, 11.0, 14.0, 14.5 }[frame];
        double ry = rx / 2;
        Each(c, (dx, dy, x, y) =>
        {
            double r = Math.Sqrt(Math.Pow(dx / rx, 2) + Math.Pow(dy / ry, 2));
            if (r > 1.15)
            {
                return null;
            }

            if (r > 0.95)
            {
                return Dither.Threshold(x + frame, y) > (r - 0.95) * 4 ? Violet : null;
            }

            double swirl = Math.Sin((Math.Atan2(dy * 2, dx) * 3) + (r * 9) - (frame * 1.7));
            return r > 0.76 ? Purple : swirl > 0.5 && r > 0.25 ? Deep : Rgb.Of(18, 10, 26);
        });

        // Tongues of violet fire rising from the rim.
        if (frame > 0)
        {
            for (int n = 0; n < 9; n++)
            {
                double a = (n * 2 * Math.PI / 9) + (frame * 0.4);
                int x = 16 + (int)Math.Round(Math.Cos(a) * rx * 0.95);
                int y = 16 + (int)Math.Round(Math.Sin(a) * ry * 0.95);
                int tall = 2 + (int)(Dither.Hash(n, frame, 5) % (uint)(2 + (frame * 2)));
                for (int up = 0; up < tall; up++)
                {
                    c.Set(x + (up > 2 ? (n % 2 == 0 ? 1 : -1) : 0), y - up, up > tall - 2 ? Pale : up > tall / 2 ? Violet : Purple);
                }
            }
        }
    }

    private static void Hit(Canvas c, int frame)
    {
        double radius = new[] { 7.0, 12.0, 13.5, 14.5 }[frame];
        double inner = new[] { 0.0, 3.0, 7.0, 11.0 }[frame];
        Rgb yellow = Rgb.Of(250, 214, 96);
        Rgb orange = Rgb.Of(226, 134, 54);
        Each(c, (dx, dy, x, y) =>
        {
            double r = Math.Sqrt((dx * dx) + (dy * dy));
            double angle = Math.Atan2(dy, dx);
            double spike = radius * (0.42 + (0.58 * Math.Pow(Math.Abs(Math.Cos(angle * 4)), 6)));
            if (r > spike || r < inner)
            {
                return null;
            }

            if (frame == 3 && Dither.Threshold(x, y) > 0.55)
            {
                return null;
            }

            return r < radius * 0.28 ? White : r < radius * 0.55 ? yellow : orange;
        });
        if (frame >= 2)
        {
            foreach ((int x, int y) in new[] { (7, 8), (25, 10), (9, 24), (23, 23) })
            {
                Spark(c, x, y, 1, White, yellow);
            }
        }
    }

    private static void Smoke(Canvas c, int frame)
    {
        double grow = new[] { 0.55, 0.85, 1.05, 1.15 }[frame];
        double rise = frame * 1.6;
        Rgb[] ramp = [Rgb.Of(92, 86, 88), Rgb.Of(122, 116, 114), Rgb.Of(156, 150, 144), Rgb.Of(192, 186, 176)];
        Cloud(c, [(0, 3 - rise, 8 * grow), (-6 * grow, 5 - rise, 5.5 * grow), (6 * grow, 4 - rise, 6 * grow), (-2 * grow, -3 - rise, 5.5 * grow), (4 * grow, -2 - rise, 4.5 * grow)], ramp, new[] { 0.0, 0.12, 0.5, 0.9 }[frame], 11);
    }
}

static class BubbleArt
{
    // Icons are 7 wide and 6 tall: k dark, r red, b blue, w white, y gold, a grey.
    private static readonly string[][] Marks =
    [
        ["...r...", "..rrr..", "..rrr..", "...r...", ".......", "...r..."],
        ["..bbb..", ".b...b.", "....bb.", "...b...", ".......", "...b..."],
        [".rr.rr.", "rwrrrrr", "rrrrrrr", ".rrrrr.", "..rrr..", "...r..."],
        [".kkkk..", ".kwwkk.", ".krrwk.", ".kwwwk.", ".kaawk.", ".kkkkk."],
        ["..rrr..", ".rwkwr.", "rwrkrwr", ".rwkwr.", "..rrr..", "......."],
        ["kkkk...", "..k....", ".k.....", "kkkkbbb", ".....b.", "....bbb"],
        ["..yyy..", ".ywwyy.", "yywyyyy", "yyyyyyy", ".yyyyy.", "..yyy.."],
        ["..r.r..", "rrr.rrr", ".......", "rrr.rrr", "..r.r..", "......."],
        [".......", ".......", "kk.kk.k", "kk.kk.k", ".......", "......."],
    ];

    public static Canvas Sheet()
    {
        Canvas sheet = new(9 * 11, 11);
        Rgb edge = Rgb.Of(58, 44, 44);
        Rgb paper = Rgb.Of(244, 236, 214);
        string[] bubble = ["..eeeeeee..", ".ewwwwwwwe.", "ewwwwwwwwwe", "ewwwwwwwwwe", "ewwwwwwwwwe", "ewwwwwwwwwe", "ewwwwwwwwwe", ".ewwwwwwwe.", "..eewweee..", "...ewe.....", "....e......"];
        for (int n = 0; n < 9; n++)
        {
            for (int y = 0; y < 11; y++)
            {
                for (int x = 0; x < 11; x++)
                {
                    if (bubble[y][x] != '.')
                    {
                        sheet.Set((n * 11) + x, y, bubble[y][x] == 'e' ? edge : y >= 7 ? paper.Darker(0.1) : paper);
                    }
                }
            }

            for (int y = 0; y < 6; y++)
            {
                for (int x = 0; x < 7; x++)
                {
                    Rgb? color = Marks[n][y][x] switch
                    {
                        'k' => Rgb.Of(60, 48, 54),
                        'r' => Rgb.Of(190, 46, 44),
                        'b' => Rgb.Of(60, 100, 160),
                        'w' => Rgb.Of(250, 240, 220),
                        'y' => Rgb.Of(206, 156, 54),
                        'g' => Rgb.Of(70, 128, 70),
                        'a' => Rgb.Of(150, 136, 120),
                        _ => null,
                    };
                    if (color is Rgb set)
                    {
                        sheet.Set((n * 11) + 2 + x, 2 + y, set);
                    }
                }
            }
        }

        return sheet;
    }

    /// <summary>A gold diamond to ring whatever is selected.</summary>
    public static Canvas Marker()
    {
        Canvas marker = new(32, 16);
        static bool Inside(int x, int y)
        {
            if (x < 0 || x >= 32 || y < 0 || y >= 16)
            {
                return false;
            }

            int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y);
            return x >= 16 - half && x < 16 + half;
        }

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                if (!Inside(x, y))
                {
                    continue;
                }

                bool rim = !Inside(x - 2, y) || !Inside(x + 2, y) || !Inside(x, y - 1) || !Inside(x, y + 1);
                bool second = !Inside(x - 4, y) || !Inside(x + 4, y) || !Inside(x, y - 2) || !Inside(x, y + 2);
                if (rim)
                {
                    marker.Set(x, y, y < 8 ? Rgb.Of(250, 220, 120) : Rgb.Of(226, 180, 72));
                }
                else if (second)
                {
                    marker.Set(x, y, Rgb.Of(146, 104, 44));
                }
            }
        }

        return marker;
    }
}

/// <summary>Interface icons: drawn on a 14x14 field inside a 16x16 grid, outlined, then doubled to 32x32.</summary>
static class IconArt
{
    private static readonly string[] Names =
    [
        "Funds", "Followers", "Supplies", "Pamphlets", "Essence", "Heat", "Support", "Relic",
        "Sun", "Moon", "Pause", "Play", "Fast", "Fastest", "Missions", "Flock",
        "Sanctum", "Town", "Spells", "Help", "Menu", "Whisper", "Veil",
        "Hex", "Dread", "Mend", "Shade", "Charm", "Stealth", "Muscle", "Occult",
        "Business", "Police", "Jail", "Warning", "Check", "Lock", "Sigil", "Prophet",
        "Map", "Rain", "Fog", "Duties", "Find", "Kindle", "Bounty",
    ];

    // w cream, y gold, o orange, r red, g green, b blue, v violet, p pale violet, n tan, s skin, a grey,
    // d dark; a capital is the shaded tone of the same colour.
    private static readonly string[][] Grids =
    [
        // Funds
        [
            "....yyyyyy....", "..yyyyyyyyyy..",
            ".yyYYYYYYYYyy.", ".yYyyyyyyyyYY.",
            "yyYyyywwyyyYYY", "yyYyywwwwyyYYY",
            "yyYywwwwwwyYYY", "yyYywwwwwwyYYY",
            "yyYyywwwwyyYYY", "yyYyyywwyyyYYY",
            ".yYyyyyyyyyYY.", ".yyYYYYYYYYYY.",
            "..YyyyyyyyYY..", "....YYYYYY....",
        ],
        // Followers
        [
            "..............", ".....wwww.....",
            ".....wwww.....", ".....wwww.....",
            ".ss...ww...ss.", "ssss......ssss",
            "ssss.wwww.ssss", ".ss.wwwwww.ss.",
            "...wwwwwwww...", "bbbwwwwwwwwggg",
            "bbbwwwwwwwwggg", "bbbwwwwwwwwggg",
            "bbbWWWWWWWWggg", "..............",
        ],
        // Supplies
        [
            "..............", "nnnnnnnnnnnnnn",
            "nnnnnnnnnnnnnn", "nnNNNNNNNNNNnn",
            "nnnnNNNNNNNNnn", "nnNnnnNNNNNNnn",
            "nnNNnnnNNNNNnn", "nnNNNNnnnNNNnn",
            "nnNNNNNnnnNNnn", "nnNNNNNNnnnNnn",
            "nnNNNNNNNNnnnn", "nnnnnnnnnnnnnn",
            "nnnnnnnnnnnnnn", "..............",
        ],
        // Pamphlets
        [
            "...wwwwwwwww..", "...wwwwwwwwwW.",
            "..wwwwwwwwwwW.", "..wrrrrrrrwwW.",
            "..wwwwwwwwwwW.", ".wwaaaaaaawwW.",
            ".wwwwwwwwwwwW.", ".wwaaaaawwwwW.",
            ".wwwwwwwwwwW..", ".wwaaaaaaawW..",
            ".wwwwwwwwwwW..", ".wwwwrrwwwwW..",
            ".wwwwwwwwwW...", "..............",
        ],
        // Essence
        [
            "......p.......", "......pp......",
            ".....vpp......", ".....vppv..v..",
            "..v..vppvv.v..", "..vv.vpppvvv..",
            "..vvvvpwppvv..", ".vvvvppwwppvv.",
            ".vvvppwwwppvv.", ".vvvppwwwwpvv.",
            ".VvvppwwwppvV.", "..VvvpwwwpvV..",
            "...VvvpppvVV..", ".....VVVVV....",
        ],
        // Heat
        [
            "......yy......", ".y....yy....y.",
            "..y........y..", "...y.rrbb.y...",
            "....rrrbbb....", "...rwrrbbbb...",
            "...rwrrbbbb...", "...rwrrbbbb...",
            "...rrrrbbbb...", "...rrrrbbbb...",
            "..aaaaaaaaaa..", ".aaaaaaaaaaaa.",
            ".AAAAAAAAAAAA.", "..............",
        ],
        // Support
        [
            "......yy......", ".s.s.yyyy.s.s.",
            ".s.ss.yy.ss.s.", ".ssss.yy.ssss.",
            ".sssss..sssss.", "ssssss..ssssss",
            ".ssss....ssss.", "..sss....sss..",
            "..sss....sss..", "..SSS....SSS..",
            "..bbb....ggg..", ".bbbb....gggg.",
            ".bbbb....gggg.", ".BBBB....GGGG.",
        ],
        // Relic
        [
            "..............", ".NNNNNNNNNNN..",
            ".NnnnnnnnnnNw.", ".NnynnnnnynNw.",
            ".NnnnnyynnnNw.", ".NnnnyrrynnNw.",
            ".NnnyrddrynNw.", ".NnnnyrrynnNw.",
            ".NnnnnyynnnNw.", ".NnynnnnnynNw.",
            ".NnnnnnnnnnNw.", ".NNNNNNNNNNNw.",
            "..Wwwwwwwwwww.", "..............",
        ],
        // Sun
        [
            "......oo......", "......oo......",
            "..o........o..", "...o.yyyy.o...",
            "....yywwyy....", "...yywwyyyy...",
            "oo.yywyyyyy.oo", "oo.yyyyyyyy.oo",
            "...yyyyyyyy...", "....yyyyyy....",
            "...o.yyyy.o...", "..o........o..",
            "......oo......", "......oo......",
        ],
        // Moon
        [
            ".....wwww.....", "...wwwww...y..",
            "..wwwww...yyy.", ".wwwww.....y..",
            ".wwww.........", "wwwww.........",
            "wwwww.........", "wwwwww........",
            "wwwwwww.......", ".wwwwwwww...w.",
            ".Wwwwwwwwwwww.", "..WWwwwwwwww..",
            "...WWWWwwww...", ".....WWWW.....",
        ],
        // Pause
        [
            "..............", "..wwww..wwww..",
            "..wwwW..wwwW..", "..wwwW..wwwW..",
            "..wwwW..wwwW..", "..wwwW..wwwW..",
            "..wwwW..wwwW..", "..wwwW..wwwW..",
            "..wwwW..wwwW..", "..wwwW..wwwW..",
            "..wwwW..wwwW..", "..wwwW..wwwW..",
            "..WWWW..WWWW..", "..............",
        ],
        // Play
        [
            "..............", "...ww.........",
            "...wwww.......", "...wwwwww.....",
            "...wwwwwwww...", "...wwwwwwwwww.",
            "...wwwwwwwwwww", "...wwwwwwwwwWW",
            "...wwwwwwwWW..", "...wwwwwWW....",
            "...wwwWW......", "...wWW........",
            "...WW.........", "..............",
        ],
        // Fast
        [
            "..............", "..............",
            ".ww....ww.....", ".wwww..wwww...",
            ".wwwww.wwwww..", ".wwwwwwwwwwww.",
            ".wwwwwwwwwwwww", ".wwwwwwwwwwwWW",
            ".wwwwW.wwwwW..", ".wwWW..wwWW...",
            ".WW....WW.....", "..............",
            "..............", "..............",
        ],
        // Fastest
        [
            "..............", "..............",
            "w....w....w...", "ww...ww...ww..",
            "www..www..www.", "wwww.wwww.wwww",
            "wwww.wwww.wwww", "wwww.wwww.wwww",
            "wwW..wwW..wwW.", "wW...wW...wW..",
            "W....W....W...", "..............",
            "..............", "..............",
        ],
        // Missions
        [
            "..nwwwwwwwwn..", ".nnwwwwwwwwnn.",
            "...wwrrrrww...", "...wrwwwwrw...",
            "...wrwrrwrw...", "...wrwrrwrw...",
            "...wrwwwwrw...", "...wwrrrrww...",
            "...wwwwwwww...", "...waaaaaaw...",
            "...wwwwwwww...", ".nnwwwwwwwwnn.",
            "..nWWWWWWWWn..", "..............",
        ],
        // Flock
        [
            "..............", ".....vvvv.....",
            "....vvvvvv....", "....vddddv....",
            "....vdssdv....", ".VV.vdssdv.VV.",
            "VVVV.vddv.VVVV", "VddV..vv..VddV",
            "VssV.vvvv.VssV", ".VV.vvrrvv.VV.",
            "VVVVvvrrvvVVVV", "VVVVvvrrvvVVVV",
            "VVVVvvvvvvVVVV", "..............",
        ],
        // Sanctum
        [
            "......yy......", ".....wwww.....",
            "...wwwrrwww...", ".wwwwrddrwwww.",
            "wwwwwwrrwwwwww", "WWWWWWWWWWWWWW",
            ".ww.ww..ww.ww.", ".ww.ww..ww.ww.",
            ".ww.ww..ww.ww.", ".ww.ww..ww.ww.",
            ".ww.ww..ww.ww.", "WWWWWWWWWWWWWW",
            "wwwwwwwwwwwwww", "..............",
        ],
        // Town
        [
            ".......bbbbb..", ".......bybyb..",
            ".......bbbbb..", "...r...bybyb..",
            "..rrr..bbbbb..", ".rrrrr.bybyb..",
            "rrrrrrrbbbbb..", ".wwwww.bybybgg",
            ".wywyw.bbbbbgg", ".wwwww.bybybgG",
            ".wwnww.bbbbbgg", ".wwnww.bbnbbgG",
            ".wwnww.bbnbbgg", "..............",
        ],
        // Spells
        [
            "......p.......", "..p..ppp..p...",
            "...pppwppp....", ".....ppp......",
            "..p...p...p...", "..............",
            "...........ss.", "ss.......sss..",
            "sssssss.ssss..", "sssssssssss...",
            "ssssssssss....", "bbSSSSSSS.....",
            "bbbSSS........", "bbbb..........",
        ],
        // Help
        [
            "....wwwwww....", "..wwwwwwwwww..",
            "..wwww..wwww..", ".wwww....wwww.",
            ".wwww....wwww.", ".........wwww.",
            ".......wwwww..", "......wwww....",
            ".....wwww.....", ".....WWWW.....",
            "..............", ".....wwww.....",
            ".....wwww.....", ".....WWWW.....",
        ],
        // Menu
        [
            "..............", "wwwwwwwwwwwwww",
            "wwwwwwwwwwwwww", "WWWWWWWWWWWWWW",
            "..............", "wwwwwwwwwwwwww",
            "wwwwwwwwwwwwww", "WWWWWWWWWWWWWW",
            "..............", "wwwwwwwwwwwwww",
            "wwwwwwwwwwwwww", "WWWWWWWWWWWWWW",
            "..............", "..............",
        ],
        // Whisper
        [
            "..nnnn........", ".nnnnnn.....v.",
            ".nnsssss.....v", ".nssdsss..p..v",
            ".nsssssss..p.v", ".nssssss.p.p.v",
            "..sssrr...pp.v", "..ssss...p.p.v",
            "..sssss....p.v", "..ssss....p..v",
            ".bbbbbb.....v.", "bbbbbbbb......",
            "..............", "..............",
        ],
        // Veil
        [
            "yyyyyyyyyyyyyy", ".vpvVvpvVvpvV.",
            ".vpvVvpvVvpvV.", ".vpvVvpvVvpvV.",
            ".vpvwwwwwwpvV.", ".vpwwwrrwwwvV.",
            ".vpvwwwwwwpvV.", ".vpvVvpvVvpvV.",
            ".vpvVvpvVvpvV.", ".vpvVvpvVvpvV.",
            ".vpvVvpvVvpvV.", ".vp.Vv.vV.pvV.",
            ".v...v..V..v..", "..............",
        ],
        // Hex
        [
            ".p.....ppppp..", "......ppppv...",
            "..p..ppppv....", "....ppppv.....",
            "...ppppv....p.", "..ppppvvvvv...",
            "..pwwwwppv....", ".....pwwv..p..",
            "....pwwv......", "...pwpv.......",
            "...ppv....p...", "..ppv.........",
            "..pv..........", "..v...........",
        ],
        // Dread
        [
            "....wwwwww....", "..wwwwwwwwww..",
            ".wwwwwwwwwwwW.", ".wwwwwwwwwwwW.",
            ".wddwwwwwddwW.", ".wdddwwwdddwW.",
            ".wddvwwwvddwW.", ".wwwwwdwwwwwW.",
            "..wwwdddwwwW..", "...wwwwwwwW...",
            "...wdwdwdwW...", "...wdwdwdwW...",
            "....WWWWWW....", "..............",
        ],
        // Mend
        [
            "..............", "..ggg....ggg..",
            ".ggggg..ggggg.", "gggggggggggggg",
            "gggggwwwwggggg", "gggggwwwwggggg",
            "gggwwwwwwwwggg", "gggwwwwwwwwggG",
            ".ggggwwwwgggG.", "..gggwwwwggG..",
            "...ggggggGG...", "....ggggGG....",
            ".....ggGG.....", "......GG......",
        ],
        // Shade
        [
            "..v........v..", "..vv......vv..",
            "...vvvvvvvv...", "..vvvvvvvvvv..",
            "..vppvvvvppv..", "..vwpvvvvpwv..",
            "..vvvvvvvvvv..", "v.vvvvvvvvvv.v",
            "vvvvVVVVVVvvvv", ".vvvvvvvvvvvv.",
            "...vvvvvvvv...", "...vvvVVvvv...",
            "..v.vv.vv.v...", "..V..v..V.....",
        ],
        // Charm
        [
            "...yyyyyyyy...", ".yyyyyyyyyyyy.",
            "yyyyyyyyyyyyyy", "yyyddyyyyddyyy",
            "yyyddyyyyddyyy", "yoyyyyyyyyyyoy",
            "yydyyyyyyyydyy", "yyyddddddddyyy",
            "yyyyyyyyyyyyyy", ".yyyyyyyyyyyy.",
            "...YYYYYYYY...", "...YYY........",
            "..YY..........", "..Y...........",
        ],
        // Stealth
        [
            "..............", "..............",
            ".vvvv....vvvv.", "vppvvvvvvvvvvv",
            "vvvvvvvvvvvvvv", "vvddddvvddddvv",
            "vvdwwdvvdwwdvv", "vvvddvvvvddvvv",
            ".vvvvvv.vvvvv.", "..VVVV...VVV..",
            "..............", "..............",
            "..............", "..............",
        ],
        // Muscle
        [
            "..............", "..ss.ss.ss....",
            ".ssssssssssss.", ".sSssSssSssss.",
            ".sSssSssSssss.", ".sSssSssSssss.",
            ".ssssssssssss.", "sSSSSSSSsssss.",
            "sssssssSSssss.", ".sssssssssss..",
            "..ssssssssS...", "...SSSSSSSS...",
            "...bbbbbbbb...", "...BBBBBBBB...",
        ],
        // Occult
        [
            "......vv......", ".....vppv.....",
            ".....p..p.....", "....vp..pv....",
            "....p.ww.p....", "...vpwwwwpv...",
            "...pwwrrwwp...", "..vpwrddrwpv..",
            "..p.wwrrww.p..", ".vp..wwww..pv.",
            ".p..........p.", "vppppppppppppv",
            "vvvvvvvvvvvvvv", "..............",
        ],
        // Business
        [
            "..............", ".NNNNNNNNNNNN.",
            "rrwwrrwwrrwwrr", "rrwwrrwwrrwwrr",
            "rrwwrrwwrrwwrr", ".r.w.r.w.r.w..",
            ".aaaaaaaaaaaa.", ".abbbbbaannna.",
            ".abwbbbaannna.", ".abbbbbaanyna.",
            ".abbbbbaannna.", ".aaaaaaaannna.",
            "AAAAAAAAAAAAAA", "..............",
        ],
        // Police
        [
            "..yy..yy..yy..", ".yyyyyyyyyyyy.",
            ".yyyyyyyyyyyY.", ".yyyyywwyyyyY.",
            ".yyyyywwyyyyY.", ".ywwwwwwwwwwY.",
            ".yyywwwwwwyyY.", ".yyyywwwwyyyY.",
            ".yyywwyywwyyY.", "..yywyyyywyY..",
            "..yyyyyyyyyY..", "...YyyyyyyY...",
            ".....YyyY.....", "......YY......",
        ],
        // Jail
        [
            "aaaaaaaaaaaaaa", "AAAAAAAAAAAAAA",
            "aA..aA..aA..aA", "aA..aA..aA..aA",
            "aA..aA..aA..aA", "aA..aA..aA..aA",
            "aA..aAyyaA..aA", "aA..aAyyaA..aA",
            "aA..aA..aA..aA", "aA..aA..aA..aA",
            "aA..aA..aA..aA", "aA..aA..aA..aA",
            "aaaaaaaaaaaaaa", "AAAAAAAAAAAAAA",
        ],
        // Warning
        [
            "......yy......", ".....yyyy.....",
            ".....yyyy.....", "....yyddyy....",
            "....yyddyy....", "...yyyddyyy...",
            "...yyyddyyy...", "..yyyyddyyyy..",
            "..yyyyddyyyy..", ".yyyyyyyyyyyy.",
            ".yyyyyddyyyyy.", "yyyyyyddyyyyyy",
            "YYYYYYYYYYYYYY", "..............",
        ],
        // Check
        [
            "..............", "...........gg.",
            "..........ggg.", ".........gggG.",
            "........gggG..", ".......gggG...",
            "gg....gggG....", "ggg..gggG.....",
            ".gggggggG.....", "..gggggG......",
            "...gggG.......", "....gG........",
            "..............", "..............",
        ],
        // Lock
        [
            "....aaaaaa....", "...aaaaaaaa...",
            "..aaa....aaa..", "..aa......aA..",
            "..aa......aA..", "..aa......aA..",
            ".yyyyyyyyyyyy.", ".yyyyyyyyyyyy.",
            ".yyyyyddyyyyY.", ".yyyyddddyyyY.",
            ".yyyyyddyyyyY.", ".yyyyyddyyyyY.",
            ".yyyyyyyyyyYY.", ".YYYYYYYYYYYY.",
        ],
        // Sigil
        [
            "......rr......", "..r...rr...r..",
            "...r..rr..r...", "....rrrrrr....",
            "..rrRRrrRRrr..", ".rrRwwyywwRrr.",
            "rrRwwyddywwRrr", "rrRwwyddywwRrr",
            ".rrRwwyywwRrr.", "..rrRRRRRRrr..",
            "....rrrrrr....", "......rr......",
            ".....rrrr.....", "......rr......",
        ],
        // Prophet
        [
            "...nnnnnnnn...", "..nnnnnnnnnn..",
            ".nnnssssssnnn.", ".nnsssssssssn.",
            ".nsnnssssnnsn.", ".nsddssssddsn.",
            ".nsssssSsssSn.", ".nssssSSssssn.",
            ".nnnnnnnnnnnn.", ".nnnnnddnnnnn.",
            "..nnnnnnnnnn..", "...nnnnnnnn...",
            "....nnnnnn....", "......nn......",
        ],
        // Map
        [
            "..............", ".nnn.....nnn..",
            "nnnnNNNNnnnnn.", "nnnnNNNNnnnnn.",
            "nngnNNNNnnnnn.", "nggnNNrNnnbbn.",
            "nnnnNrrrnnbbn.", "nnnnNNrNnnnbn.",
            "nnrnNNNNnnnnn.", "nnnrNNNNnnggn.",
            "nnnnNNNNnnggn.", "nnnnNNNNnnnnn.",
            "....NNNN......", "..............",
        ],
        // Rain
        [
            ".....wwww.....", "...wwwwwwww...",
            "..wwwwwwwwwW..", ".wwwwwwwwwwwW.",
            "wwwwwwwwwwwwWW", "wwwwwwwwwwwWWW",
            ".WWWWWWWWWWWW.", "..............",
            "..b...b...b...", ".bb..bb..bb...",
            ".b...b...b....", ".....b...b...b",
            "....bb..bb..bb", "....b...b...b.",
        ],
        // Fog
        [
            "..............", "....wwww......",
            "..wwwwwwww....", ".wwwwwwwwwww..",
            "..............", "aaaaaaaaaa....",
            "..............", "....wwwwwwwwww",
            "..............", "aaaaaaaaaaaa..",
            "..............", "..wwwwwwwwww..",
            "..............", "....aaaaaa....",
        ],
        // Duties
        [
            "..............", "....yyyyy..y..",
            "..yyyYYYyy.y..", "..yY.....yyy..",
            ".yY.....yyyy..", ".yY...........",
            ".yY........Yy.", ".yY........Yy.",
            "...........Yy.", "..yyyy.....Yy.",
            "..yyy.....Yy..", "..y.yyyYYyyy..",
            "..y..yyyyy....", "..............",
        ],
        // Find
        [
            "....wwww......", "..wwppppww....",
            ".wpwwppppvw...", ".wpwppppppw...",
            "wppppppppppw..", "wppppppppppw..",
            "wppppppppppw..", ".wppppppppw...",
            ".wvppppppvwn..", "..wwppppwwnnn.",
            "....wwww..nnNn", "...........nnN",
            "............NN", "..............",
        ],
        // Kindle
        [
            "......y.......", "......yy......",
            ".....yyy......", ".....yooy.....",
            "....yooooy....", "...yoooooyy...",
            "...yooowoooy..", "..yoooowwoooy.",
            "..yooowwwwooy.", "..yooowwwwooy.",
            "..yrooowwoory.", "...yrrooooory.",
            "....yrrrrrry..", ".....yyyyyy...",
        ],
        // Bounty
        [
            "..............", "....nnnnnn....",
            "..nnnyyyynnn..", ".nnyyyyyyyynn.",
            ".nyyyyyyyyyyn.", "nnyyNyyNyyNynn",
            "nyyyyyyyyyyyyn", "nyyyyyyyyyyyyn",
            "nnyyyyyyyyyynn", ".nnnyyyyyynnn.",
            "..nnnnnnnnnn..", "..NNNNNNNNNN..",
            "..............", "..............",
        ],
    ];

    public static Canvas Sheet()
    {
        if (Grids.Length != Names.Length)
        {
            throw new InvalidOperationException("Every icon needs a grid.");
        }

        Canvas sheet = new(Grids.Length * 32, 32);
        for (int n = 0; n < Grids.Length; n++)
        {
            Rgb?[,] pixels = Pixels(n);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    if (pixels[x, y] is Rgb set)
                    {
                        for (int dy = 0; dy < 2; dy++)
                        {
                            for (int dx = 0; dx < 2; dx++)
                            {
                                sheet.Set((n * 32) + (x * 2) + dx, (y * 2) + dy, set);
                            }
                        }
                    }
                }
            }
        }

        return sheet;
    }

    public static readonly Rgb Outline = Rgb.Of(36, 26, 34);

    public static int Count => Grids.Length;

    /// <summary>One icon in its sixteen by sixteen cell, outlined.</summary>
    public static Rgb?[,] Pixels(int n)
    {
        Rgb?[,] cell = new Rgb?[16, 16];
        for (int y = 0; y < 14; y++)
        {
            for (int x = 0; x < 14; x++)
            {
                cell[x + 1, y + 1] = Colour(Grids[n][y][x], Names[n]);
            }
        }

        Rgb?[,] pixels = new Rgb?[16, 16];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                bool touches = (x > 0 && cell[x - 1, y] is not null) || (x < 15 && cell[x + 1, y] is not null)
                    || (y > 0 && cell[x, y - 1] is not null) || (y < 15 && cell[x, y + 1] is not null);
                pixels[x, y] = cell[x, y] ?? (touches ? Outline : null);
            }
        }

        return pixels;
    }

    private static Rgb? Colour(char key, string name) => key switch
    {
        '.' => null,
        'w' => Rgb.Of(246, 234, 206),
        'W' => Rgb.Of(200, 180, 150),
        'y' => Rgb.Of(242, 196, 82),
        'Y' => Rgb.Of(190, 138, 50),
        'o' => Rgb.Of(236, 140, 58),
        'r' => Rgb.Of(214, 72, 62),
        'R' => Rgb.Of(150, 40, 46),
        'g' => Rgb.Of(122, 196, 100),
        'G' => Rgb.Of(72, 138, 72),
        'b' => Rgb.Of(104, 154, 214),
        'B' => Rgb.Of(66, 100, 156),
        'v' => Rgb.Of(158, 104, 212),
        'V' => Rgb.Of(108, 70, 156),
        'p' => Rgb.Of(214, 174, 246),
        'n' => Rgb.Of(184, 130, 82),
        'N' => Rgb.Of(122, 80, 54),
        's' => Rgb.Of(240, 196, 156),
        'S' => Rgb.Of(196, 142, 108),
        'a' => Rgb.Of(176, 176, 182),
        'A' => Rgb.Of(116, 114, 128),
        'd' => Rgb.Of(52, 34, 46),
        _ => throw new InvalidOperationException($"Icon {name} uses the unknown colour '{key}'."),
    };
}

/// <summary>
/// The icons again as a TrueType colour font (COLR and CPAL tables), one private use character each from U+E000 in sheet
/// order, so that any line of text can carry them. The engine tints every other kind of glyph with the colour of its text.
/// </summary>
static class IconFont
{
    private const int First = 0xE000;
    private const int Em = 1500;
    private const int Pixel = 100;
    private const int Bearing = 80;

    // Short of the cell's right edge, which holds nothing but outline, so that a comma sits close.
    private const int Advance = (16 * Pixel) + 40;
    private const int Bottom = -300;
    private const int Ascent = 1200;
    private const int Descent = 300;

    public static byte[] Build()
    {
        List<Rgb> palette = [IconArt.Outline];
        List<bool[,]> shapes = [new bool[16, 16]];
        List<(int Glyph, int First, int Count)> bases = [];
        List<(int Glyph, int Colour)> layers = [];
        List<Rgb?[,]> icons = [.. Enumerable.Range(0, IconArt.Count).Select(IconArt.Pixels)];

        // Glyph 0 is the missing glyph, then one for each icon (all of its pixels), then the colour layers.
        shapes.AddRange(icons.Select(icon => Mask(icon, _ => true)));
        for (int n = 0; n < icons.Count; n++)
        {
            Rgb?[,] icon = icons[n];
            List<Rgb> order = [IconArt.Outline, .. icon.Cast<Rgb?>().OfType<Rgb>().Distinct().Where(colour => colour != IconArt.Outline)];
            bases.Add((n + 1, layers.Count, order.Count));
            for (int k = 0; k < order.Count; k++)
            {
                // Each layer runs on under those after it, so that no seam shows where two colours meet.
                int from = k;
                layers.Add((shapes.Count, Index(palette, order[k])));
                shapes.Add(Mask(icon, colour => order.IndexOf(colour) >= from));
            }
        }

        List<byte[]> glyphs = [.. shapes.Select(Outline)];
        Dictionary<string, byte[]> tables = new(StringComparer.Ordinal)
        {
            ["COLR"] = Colr(bases, layers),
            ["CPAL"] = Cpal(palette),
            ["OS/2"] = Os2(icons.Count),
            ["cmap"] = Cmap(icons.Count),
            ["glyf"] = [.. glyphs.SelectMany(glyph => glyph)],
            ["head"] = Head(),
            ["hhea"] = Hhea(shapes.Count),
            // A side bearing other than the glyph's own left edge would shift that layer against the others.
            ["hmtx"] = [.. glyphs.SelectMany(glyph => glyph.Length == 0 ? Words(Advance, 0) : [.. Words(Advance), glyph[2], glyph[3]])],
            ["loca"] = Loca(glyphs),
            ["maxp"] = [.. Longs(0x00010000), .. Words(shapes.Count, 1024, 256, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0)],
            ["name"] = Name(),
            ["post"] = [.. Longs(0x00030000, 0), .. Words(-200, 100), .. Longs(0, 0, 0, 0, 0)],
        };
        return Assemble(tables);
    }

    private static int Index(List<Rgb> palette, Rgb colour)
    {
        if (!palette.Contains(colour))
        {
            palette.Add(colour);
        }

        return palette.IndexOf(colour);
    }

    private static bool[,] Mask(Rgb?[,] icon, Func<Rgb, bool> wanted)
    {
        bool[,] mask = new bool[16, 16];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                mask[x, y] = icon[x, y] is Rgb colour && wanted(colour);
            }
        }

        return mask;
    }

    /// <summary>One rectangle for every run of pixels in a row, wound clockwise.</summary>
    private static byte[] Outline(bool[,] mask)
    {
        List<(int X, int Y)> points = [];
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                if (!mask[x, y])
                {
                    continue;
                }

                int end = x;
                while (end < 16 && mask[end, y])
                {
                    end++;
                }

                int left = Bearing + (x * Pixel);
                int right = Bearing + (end * Pixel);
                int low = Bottom + ((15 - y) * Pixel);
                points.AddRange([(left, low), (left, low + Pixel), (right, low + Pixel), (right, low)]);
                x = end;
            }
        }

        if (points.Count == 0)
        {
            return [];
        }

        int contours = points.Count / 4;
        List<byte> glyph = [.. Words(contours, points.Min(p => p.X), points.Min(p => p.Y), points.Max(p => p.X), points.Max(p => p.Y))];
        glyph.AddRange(Words([.. Enumerable.Range(0, contours).Select(i => (i * 4) + 3)]));
        glyph.AddRange(Words(0));
        glyph.AddRange(points.Select(_ => (byte)1));
        glyph.AddRange(Words([.. points.Select((p, i) => p.X - (i == 0 ? 0 : points[i - 1].X))]));
        glyph.AddRange(Words([.. points.Select((p, i) => p.Y - (i == 0 ? 0 : points[i - 1].Y))]));
        while (glyph.Count % 4 != 0)
        {
            glyph.Add(0);
        }

        return [.. glyph];
    }

    private static byte[] Loca(List<byte[]> glyphs)
    {
        List<long> offsets = [0];
        foreach (byte[] glyph in glyphs)
        {
            offsets.Add(offsets[^1] + glyph.Length);
        }

        return Longs([.. offsets]);
    }

    private static byte[] Colr(List<(int Glyph, int First, int Count)> bases, List<(int Glyph, int Colour)> layers)
        =>
        [
            .. Words(0, bases.Count), .. Longs(14, 14 + (bases.Count * 6)), .. Words(layers.Count),
            .. bases.SelectMany(b => Words(b.Glyph, b.First, b.Count)),
            .. layers.SelectMany(l => Words(l.Glyph, l.Colour)),
        ];

    private static byte[] Cpal(List<Rgb> palette)
        => [.. Words(0, palette.Count, 1, palette.Count), .. Longs(14), .. Words(0), .. palette.SelectMany(c => new byte[] { c.B, c.G, c.R, 255 })];

    private static byte[] Cmap(int count)
        =>
        [
            .. Words(0, 1, 3, 1), .. Longs(12),
            .. Words(4, 32, 0, 4, 4, 1, 0),
            .. Words(First + count - 1, 0xFFFF, 0, First, 0xFFFF, 1 - First, 1, 0, 0),
        ];

    private static byte[] Head()
        =>
        [
            .. Longs(0x00010000, 0x00010000, 0, 0x5F0F3CF5), .. Words(3, Em), .. Longs(0, 0, 0, 0),
            .. Words(Bearing, Bottom, Bearing + (16 * Pixel), Bottom + (16 * Pixel), 0, 8, 2, 1, 0),
        ];

    private static byte[] Hhea(int glyphs)
        => [.. Longs(0x00010000), .. Words(Ascent, -Descent, 0, Advance, Bearing, Advance - Bearing - (16 * Pixel), Bearing + (16 * Pixel), 1, 0, 0, 0, 0, 0, 0, 0, glyphs)];

    private static byte[] Os2(int count)
        =>
        [
            .. Words(4, Advance, 400, 5, 0, 650, 600, 0, 75, 650, 600, 0, 350, 50, 300, 0),
            .. new byte[10], .. Longs(0, 1 << 28, 0, 0), .. "NONE"u8,
            .. Words(0x40, First, First + count - 1, Ascent, -Descent, 0, Ascent + 100, Descent), .. Longs(1, 0),
            .. Words(700, 1000, 0, 32, 1),
        ];

    private static byte[] Name()
    {
        (int Id, string Text)[] names = [(1, "Cult Icons"), (2, "Regular"), (4, "Cult Icons"), (6, "CultIcons")];
        List<byte> records = [.. Words(0, names.Length, 6 + (names.Length * 12))];
        List<byte> strings = [];
        foreach ((int id, string text) in names)
        {
            byte[] encoded = System.Text.Encoding.BigEndianUnicode.GetBytes(text);
            records.AddRange(Words(3, 1, 0x409, id, encoded.Length, strings.Count));
            strings.AddRange(encoded);
        }

        return [.. records, .. strings];
    }

    private static byte[] Assemble(Dictionary<string, byte[]> tables)
    {
        string[] tags = [.. tables.Keys.Order(StringComparer.Ordinal)];
        int power = (int)Math.Log2(tags.Length);
        List<byte> font = [.. Longs(0x00010000), .. Words(tags.Length, 16 << power, power, (tags.Length - (1 << power)) * 16)];
        List<byte> body = [];
        int start = 12 + (tags.Length * 16);
        int head = 0;
        foreach (string tag in tags)
        {
            byte[] table = tables[tag];
            head = tag == "head" ? start + body.Count : head;
            font.AddRange(System.Text.Encoding.ASCII.GetBytes(tag));
            font.AddRange(Longs(Sum(table), start + body.Count, table.Length));
            body.AddRange(table);
            body.AddRange(new byte[(4 - (table.Length % 4)) % 4]);
        }

        byte[] whole = [.. font, .. body];
        BinaryPrimitives.WriteUInt32BigEndian(whole.AsSpan(head + 8), unchecked(0xB1B0AFBA - Sum(whole)));
        return whole;
    }

    private static uint Sum(byte[] bytes)
    {
        uint sum = 0;
        for (int i = 0; i < bytes.Length; i++)
        {
            sum = unchecked(sum + ((uint)bytes[i] << (24 - (8 * (i % 4)))));
        }

        return sum;
    }

    private static byte[] Words(params int[] values)
        => [.. values.SelectMany(value => new[] { (byte)(value >> 8), (byte)value })];

    private static byte[] Longs(params long[] values)
        => [.. values.SelectMany(value => new[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value })];
}

/// <summary>The town at night seen from a hill, with something opening its eye above it.</summary>
static class BackdropArt
{
    private const int W = 640;
    private const int H = 360;

    // Warm lamplight; deliberately not one of the two colours the night shader looks for.
    private static readonly Rgb Lit = Rgb.Of(240, 196, 104);
    private static readonly Rgb LitDim = Rgb.Of(176, 122, 72);

    public static Canvas Paint()
    {
        Canvas c = new(W, H);
        Sky(c);
        Eye(c);
        Clouds(c);
        Hills(c);
        Town(c);
        Foreground(c);
        Figure(c);
        return c;
    }

    private static double Noise(double x, double y, int seed)
    {
        int ix = (int)Math.Floor(x);
        int iy = (int)Math.Floor(y);
        double fx = x - ix;
        double fy = y - iy;
        fx = fx * fx * (3 - (2 * fx));
        fy = fy * fy * (3 - (2 * fy));
        double a = Dither.Hash01(ix, iy, seed);
        double b = Dither.Hash01(ix + 1, iy, seed);
        double d = Dither.Hash01(ix, iy + 1, seed);
        double e = Dither.Hash01(ix + 1, iy + 1, seed);
        return ((a + ((b - a) * fx)) * (1 - fy)) + ((d + ((e - d) * fx)) * fy);
    }

    private static double Fractal(double x, double y, int seed) =>
        (Noise(x, y, seed) * 0.55) + (Noise(x * 2.1, y * 2.1, seed + 1) * 0.3) + (Noise(x * 4.3, y * 4.3, seed + 2) * 0.15);

    private static void Rect(Canvas c, int x, int y, int w, int h, Rgb color)
    {
        for (int j = Math.Max(0, y); j < Math.Min(H, y + h); j++)
        {
            for (int i = Math.Max(0, x); i < Math.Min(W, x + w); i++)
            {
                c.Set(i, j, color);
            }
        }
    }

    private static readonly Rgb[] SkyRamp =
    [
        Rgb.Of(19, 15, 32), Rgb.Of(23, 18, 38), Rgb.Of(28, 21, 44), Rgb.Of(34, 25, 50), Rgb.Of(42, 29, 55),
        Rgb.Of(51, 33, 59), Rgb.Of(62, 38, 62), Rgb.Of(75, 44, 63), Rgb.Of(90, 52, 64), Rgb.Of(108, 62, 64),
    ];

    private static void Sky(Canvas c)
    {
        for (int y = 0; y < H; y++)
        {
            for (int x = 0; x < W; x++)
            {
                double t = Math.Clamp(y / 245.0, 0, 1);
                c.Set(x, y, Dither.Pick(SkyRamp, Math.Pow(t, 1.35) * (SkyRamp.Length - 1), x, y));
            }
        }

        for (int n = 0; n < 420; n++)
        {
            int x = (int)(Dither.Hash(n, 1, 71) % W);
            int y = (int)(Dither.Hash(n, 2, 71) % 190);
            double bright = Dither.Hash01(n, 3, 71) * (1 - (y / 230.0));
            Rgb star = c.Get(x, y).Mix(Rgb.Of(236, 226, 214), 0.2 + (bright * 0.75));
            c.Set(x, y, star);
            if (bright > 0.82)
            {
                foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    if (x + dx >= 0 && x + dx < W && y + dy >= 0)
                    {
                        c.Set(x + dx, y + dy, c.Get(x + dx, y + dy).Mix(star, 0.35));
                    }
                }
            }
        }
    }

    private static void Eye(Canvas c)
    {
        const double cx = 436;
        const double cy = 82;
        const double halfW = 116;
        const double halfH = 40;
        Rgb[] glow = [Rgb.Of(70, 24, 46), Rgb.Of(104, 30, 48), Rgb.Of(142, 40, 48), Rgb.Of(182, 62, 52), Rgb.Of(214, 108, 66)];
        for (int y = 0; y < 170; y++)
        {
            for (int x = 280; x < 600; x++)
            {
                double dx = (x + 0.5 - cx) / halfW;
                double dy = y + 0.5 - cy;
                Rgb sky = c.Get(x, y);

                // A haze about the whole of it.
                double halo = 1 - Math.Sqrt((dx * dx * 0.7) + Math.Pow(dy / (halfH * 1.7), 2));
                if (halo > 0 && halo * 1.1 > Dither.Threshold(x, y))
                {
                    sky = sky.Mix(Rgb.Of(112, 28, 52), 0.16);
                }

                double lid = Math.Abs(dx) < 1 ? halfH * Math.Pow(1 - (dx * dx), 0.9) : -1;
                if (lid > 0 && Math.Abs(dy) <= lid)
                {
                    double depth = 1 - (Math.Abs(dy) / lid);
                    sky = sky.Mix(Rgb.Of(122, 36, 50), 0.14 + (Dither.Threshold(x + 3, y + 5) < depth ? 0.2 : 0.08));
                    double r = Math.Sqrt(Math.Pow(x + 0.5 - cx, 2) + (dy * dy));
                    if (r < 34)
                    {
                        double slit = Math.Abs(x + 0.5 - cx) / (7.5 * Math.Max(0.05, 1 - Math.Pow(dy / 34, 2)));
                        if (slit < 1)
                        {
                            sky = Rgb.Of(30, 12, 28);
                        }
                        else
                        {
                            double ray = Noise(Math.Atan2(dy, x + 0.5 - cx) * 14, r * 0.08, 9);
                            double level = 3.6 - (r / 11) + ((ray - 0.5) * 2.4) + (slit < 1.6 ? 1.2 : 0);
                            sky = sky.Mix(Dither.Pick(glow, level, x, y), r > 31 ? 0.32 : 0.6);
                        }
                    }
                }

                if (lid > 0)
                {
                    double upper = Math.Abs(dy + lid);
                    double under = Math.Abs(dy - lid);
                    if (upper < 1.6 || under < 1.1)
                    {
                        sky = sky.Mix(Rgb.Of(206, 84, 66), 0.36 * (1 - Math.Pow(Math.Abs(dx), 4)));
                    }
                    else if (Math.Abs(dy + lid + 8) < 1)
                    {
                        sky = sky.Mix(Rgb.Of(156, 52, 60), 0.35 * (1 - (dx * dx)));
                    }
                }

                c.Set(x, y, sky);
            }
        }
    }

    private static void Clouds(Canvas c)
    {
        for (int y = 0; y < 232; y++)
        {
            for (int x = 0; x < W; x++)
            {
                // Long banks of cloud that part around the eye and stay thin where the menu sits.
                double n = Fractal(x / 74.0, y / 21.0, 31);
                double ex = (x - 436) / 120.0;
                double ey = (y - 82) / 46.0;
                double clear = Math.Clamp(1.25 - Math.Sqrt((ex * ex) + (ey * ey)), 0, 1);
                double calm = x is > 90 and < 310 && y is > 70 and < 225 ? 0.07 : 0;
                double density = n - 0.55 - (clear * 0.14) - calm;
                if (density <= 0)
                {
                    continue;
                }

                if (Dither.Threshold(x, y) > density * 9)
                {
                    continue;
                }

                // Their undersides catch a little of the town's light, those near the eye a little red.
                bool under = Fractal(x / 74.0, (y + 5) / 21.0, 31) - 0.55 < density - 0.015;
                Rgb cloud = c.Get(x, y).Mix(Rgb.Of(12, 10, 24), density > 0.08 ? 0.42 : 0.26);
                if (under)
                {
                    cloud = c.Get(x, y).Mix(clear > 0.05 ? Rgb.Of(170, 54, 60) : Rgb.Of(120, 84, 102), 0.28);
                }

                c.Set(x, y, cloud);
            }
        }
    }

    private static void Hills(Canvas c)
    {
        for (int x = 0; x < W; x++)
        {
            int far = (int)(218 + (Fractal(x / 120.0, 0.3, 5) * 34) - (x > 480 ? (x - 480) * 0.04 : 0));
            Rect(c, x, far, 1, H - far, Rgb.Of(54, 36, 56));
            int near = (int)(238 + (Fractal(x / 80.0, 0.7, 6) * 24));
            Rect(c, x, near, 1, H - near, Rgb.Of(42, 30, 48));

            // Pine tops along the nearer ridge.
            if (Dither.Hash(x, 1, 13) % 5 == 0)
            {
                int tall = 3 + (int)(Dither.Hash(x, 2, 13) % 6);
                for (int up = 0; up < tall; up++)
                {
                    int half = (tall - up) / 3;
                    Rect(c, x - half, near - up, (half * 2) + 1, 1, Rgb.Of(42, 30, 48));
                }
            }
        }
    }

    private static void Windows(Canvas c, int x, int y, int w, int h, int seed, double share)
    {
        for (int wy = y + 4; wy < y + h - 5; wy += 7)
        {
            for (int wx = x + 3; wx < x + w - 3; wx += 6)
            {
                double roll = Dither.Hash01(wx, wy, seed);
                if (roll < share)
                {
                    Rect(c, wx, wy, 2, 3, roll < share * 0.6 ? Lit : LitDim);
                }
                else if (roll > 0.72)
                {
                    Rect(c, wx, wy, 2, 3, Rgb.Of(40, 34, 56));
                }
            }
        }
    }

    private static void House(Canvas c, int x, int ground, int w, int h, bool gable, Rgb wall, int seed, double share)
    {
        int top = ground - h;
        Rect(c, x, top, w, h, wall);
        Rect(c, x, top, 1, h, wall.Mix(Rgb.Of(120, 70, 96), 0.28));
        if (gable)
        {
            int rise = Math.Max(5, w / 3);
            for (int up = 1; up <= rise; up++)
            {
                int inset = (up * (w / 2)) / rise;
                Rect(c, x - 1 + inset, top - up, w + 2 - (inset * 2), 1, wall.Mix(Rgb.Of(14, 10, 22), 0.25));
                c.Set(Math.Clamp(x - 1 + inset, 0, W - 1), top - up, wall.Mix(Rgb.Of(150, 86, 104), 0.42));
            }

            Rect(c, x + (w * 3 / 4), top - rise + 1, 3, rise / 2, wall);
        }
        else
        {
            Rect(c, x - 1, top - 2, w + 2, 2, wall.Mix(Rgb.Of(150, 86, 104), 0.28));
            if (Dither.Hash(x, w, seed) % 2 == 0)
            {
                Rect(c, x + 3, top - 5, 6, 3, wall);
            }
        }

        Windows(c, x, top, w, h, seed, share);
    }

    private static void Town(Canvas c)
    {
        // A back row, then a front row, each of houses and flat-roofed blocks.
        (int Base, Rgb Wall, int Seed, double Share)[] rows =
        [
            (270, Rgb.Of(36, 26, 44), 101, 0.11),
            (292, Rgb.Of(29, 22, 38), 202, 0.13),
            (316, Rgb.Of(23, 18, 32), 303, 0.12),
        ];
        foreach ((int ground, Rgb wall, int seed, double share) in rows)
        {
            int x = -6;
            int n = 0;
            while (x < W)
            {
                int w = 16 + (int)(Dither.Hash(n, 1, seed) % 22);
                bool gable = Dither.Hash(n, 2, seed) % 3 != 0;
                int h = 11 + (int)(Dither.Hash(n, 3, seed) % (gable ? 9u : 22u));
                int drop = (int)(Fractal(x / 90.0, seed, seed) * 14) - 7;
                House(c, x, ground + drop, w, h, gable, wall, seed, share);
                Rect(c, x - 1, ground + drop, w + 2, H - ground - drop, wall);
                x += w + 1 + (int)(Dither.Hash(n, 4, seed) % 9);
                n++;
            }

            if (ground == 270)
            {
                WaterTower(c, 74, 276);
                Church(c, 352, 282);
                Mast(c, 590, 282);
            }

            // Street lamps strung between this row and the next.
            for (int lamp = 14; lamp < W; lamp += 43)
            {
                int lx = lamp + (int)(Dither.Hash(lamp, 5, seed) % 17);
                int ly = ground + 4 + (int)(Dither.Hash(lamp, 6, seed) % 3);
                if (lx < W - 2 && ground < 300)
                {
                    Rect(c, lx, ly - 5, 1, 7, Rgb.Of(18, 14, 26));
                    Rect(c, lx - 1, ly - 6, 3, 2, Lit);
                    for (int dy = -9; dy <= 1; dy++)
                    {
                        for (int dx = -5; dx <= 5; dx++)
                        {
                            int px = lx + dx;
                            int py = ly - 5 + dy + 3;
                            double r = Math.Sqrt((dx * dx) + (dy * dy * 0.8));
                            if (px >= 0 && px < W && r is > 1.5 and < 6 && Dither.Threshold(px, py) > r / 6)
                            {
                                c.Set(px, py, c.Get(px, py).Mix(Lit, 0.25));
                            }
                        }
                    }
                }
            }
        }
    }

    private static void Church(Canvas c, int x, int ground)
    {
        Rgb wall = Rgb.Of(31, 23, 40);
        Rgb rim = Rgb.Of(104, 62, 90);

        // Nave with a steep roof, then the tower and its spire.
        House(c, x + 18, ground, 46, 28, true, wall, 404, 0);
        for (int wx = x + 26; wx < x + 60; wx += 10)
        {
            Rect(c, wx, ground - 20, 3, 9, Lit);
            c.Set(wx + 1, ground - 21, Lit);
            Rect(c, wx + 1, ground - 20, 1, 9, LitDim);
        }

        Rect(c, x, ground - 62, 20, 62, wall);
        Rect(c, x, ground - 62, 1, 62, rim);
        Rect(c, x - 2, ground - 64, 24, 2, rim);
        for (int up = 0; up < 44; up++)
        {
            int half = (int)Math.Round(9.0 * (1 - (up / 44.0)));
            Rect(c, x + 10 - half, ground - 65 - up, (half * 2) + 1, 1, wall);
            c.Set(x + 10 - half, ground - 65 - up, rim);
        }

        Rect(c, x + 10, ground - 120, 1, 12, Rgb.Of(150, 100, 110));
        Rect(c, x + 7, ground - 117, 7, 1, Rgb.Of(150, 100, 110));

        // Clock and belfry opening.
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                if ((dx * dx) + (dy * dy) <= 17)
                {
                    c.Set(x + 10 + dx, ground - 52 + dy, Lit);
                }
            }
        }

        Rect(c, x + 10, ground - 55, 1, 4, wall);
        Rect(c, x + 10, ground - 52, 3, 1, wall);
        Rect(c, x + 7, ground - 40, 7, 9, Rgb.Of(16, 12, 24));
        Rect(c, x + 8, ground - 42, 5, 2, Rgb.Of(16, 12, 24));
    }

    private static void WaterTower(Canvas c, int x, int ground)
    {
        Rgb steel = Rgb.Of(34, 25, 44);
        Rgb rim = Rgb.Of(96, 58, 86);
        foreach (int leg in new[] { -11, 0, 11 })
        {
            c.Line(new Pt(x + (leg * 0.8), ground - 48), new Pt(x + (leg * 1.25), ground), steel);
            c.Line(new Pt(x + (leg * 0.8) + 1, ground - 48), new Pt(x + (leg * 1.25) + 1, ground), steel);
        }

        c.Line(new Pt(x - 10, ground - 40), new Pt(x + 12, ground - 14), steel);
        c.Line(new Pt(x + 10, ground - 40), new Pt(x - 12, ground - 14), steel);
        Rect(c, x - 13, ground - 68, 27, 20, steel);
        Rect(c, x - 13, ground - 68, 1, 20, rim);
        Rect(c, x - 14, ground - 49, 29, 2, rim);
        for (int up = 0; up < 8; up++)
        {
            Rect(c, x - 13 + (up * 13 / 8), ground - 69 - up, 27 - (2 * (up * 13 / 8)), 1, steel);
            c.Set(x - 13 + (up * 13 / 8), ground - 69 - up, rim);
        }
    }

    private static void Mast(Canvas c, int x, int ground)
    {
        Rgb steel = Rgb.Of(24, 18, 34);
        const int tall = 150;
        c.Line(new Pt(x, ground - tall), new Pt(x - 34, ground), Rgb.Of(60, 42, 66));
        c.Line(new Pt(x, ground - tall + 40), new Pt(x + 30, ground), Rgb.Of(60, 42, 66));
        c.Line(new Pt(x - 9, ground), new Pt(x - 1, ground - tall), steel);
        c.Line(new Pt(x + 9, ground), new Pt(x + 1, ground - tall), steel);
        for (int h = 0; h < tall - 8; h += 12)
        {
            double a = 9 - (8.0 * h / tall);
            double b = 9 - (8.0 * (h + 12) / tall);
            c.Line(new Pt(x - a, ground - h), new Pt(x + b, ground - h - 12), steel);
            c.Line(new Pt(x + a, ground - h), new Pt(x - b, ground - h - 12), steel);
            c.Line(new Pt(x - b, ground - h - 12), new Pt(x + b, ground - h - 12), steel);
        }

        Rect(c, x, ground - tall - 8, 1, 9, steel);
        foreach (int y in new[] { ground - tall - 9, ground - 76 })
        {
            for (int dy = -5; dy <= 5; dy++)
            {
                for (int dx = -5; dx <= 5; dx++)
                {
                    double r = Math.Sqrt((dx * dx) + (dy * dy));
                    if (r < 5.5 && Dither.Threshold(x + dx, y + dy) > r / 5.5)
                    {
                        c.Set(x + dx, y + dy, c.Get(x + dx, y + dy).Mix(Rgb.Of(240, 70, 60), 0.45));
                    }
                }
            }

            Rect(c, x - 1, y - 1, 3, 3, Rgb.Of(244, 84, 70));
        }
    }

    private static int Ridge(int x) =>
        (int)(331 + (Math.Sin(x / 97.0) * 5) + (Fractal(x / 31.0, 2.5, 17) * 7) - (24 * Math.Exp(-Math.Pow((x - 502) / 92.0, 2))) - (22 * Math.Exp(-Math.Pow((x - 10) / 70.0, 2))));

    private static void Foreground(Canvas c)
    {
        Rgb earth = Rgb.Of(15, 11, 20);
        Rgb grass = Rgb.Of(62, 40, 62);
        for (int x = 0; x < W; x++)
        {
            int top = Ridge(x);
            Rect(c, x, top, 1, H - top, earth);
            c.Set(x, top, grass);
            for (int y = top + 2; y < H; y++)
            {
                if (Dither.Hash(x, y, 41) % 23 == 0)
                {
                    Rect(c, x, y, 1, 2, Rgb.Of(27, 20, 34));
                }
            }

            if (Dither.Hash(x, 3, 19) % 3 == 0)
            {
                int tall = 2 + (int)(Dither.Hash(x, 4, 19) % 6);
                int lean = (int)(Dither.Hash(x, 5, 19) % 3) - 1;
                for (int up = 0; up < tall; up++)
                {
                    int px = x + (up > tall / 2 ? lean : 0);
                    if (px >= 0 && px < W)
                    {
                        c.Set(px, top - up, up == tall - 1 ? grass : earth);
                    }
                }
            }
        }

        // A dead tree leaning in from the left.
        void Branch(double x, double y, double angle, double length, int width, int depth)
        {
            double ex = x + (Math.Cos(angle) * length);
            double ey = y + (Math.Sin(angle) * length);
            for (int w = 0; w < width; w++)
            {
                c.Line(new Pt(Math.Max(0, x + w - (width / 2.0)), y), new Pt(Math.Max(0, ex + w - (width / 2.0)), ey), earth);
            }

            if (depth > 0)
            {
                double jitter = Dither.Hash01((int)ex, (int)ey, depth) - 0.5;
                Branch(ex, ey, angle - 0.55 + (jitter * 0.5), length * 0.74, Math.Max(1, width - 2), depth - 1);
                Branch(ex, ey, angle + 0.5 + (jitter * 0.4), length * 0.66, Math.Max(1, width - 2), depth - 1);
            }
        }

        Branch(26, Ridge(26) + 6, -1.5, 46, 9, 5);
    }

    private static void Figure(Canvas c)
    {
        const int x = 502;
        int ground = Ridge(x) + 5;
        Rgb cloak = Rgb.Of(18, 11, 20);
        Rgb fold = Rgb.Of(30, 16, 28);
        Rgb deep = Rgb.Of(10, 7, 14);
        Rgb trim = Rgb.Of(120, 30, 40);
        Rgb rim = Rgb.Of(168, 62, 62);

        Pt[] Shape(params (int X, int Y)[] points) => [.. points.Select(p => new Pt(x + p.X, ground + p.Y))];

        Pt[] body = Shape((-34, 0), (-27, -30), (-25, -62), (-27, -80), (-19, -90), (-9, -94), (9, -94), (20, -90), (29, -78), (27, -58), (31, -30), (40, 0), (28, 3), (12, 0), (-6, 4), (-20, 0));
        Pt[] hood = Shape((-13, -88), (-17, -101), (-15, -113), (-8, -122), (2, -128), (8, -121), (15, -112), (16, -100), (12, -88), (0, -83));
        c.FillPolygon(body, (px, py) => cloak);
        c.FillPolygon(Shape((-19, 0), (-13, -50), (-15, -82), (-8, -52), (-6, 2)), (px, py) => fold);
        c.FillPolygon(Shape((8, 0), (10, -48), (17, -80), (19, -40), (27, 1)), (px, py) => deep);
        c.FillPolygon(Shape((-2, 2), (1, -66), (5, -30), (5, 1)), (px, py) => fold);
        c.FillPolygon(hood, (px, py) => cloak);
        c.FillPolygon(Shape((-6, -90), (-11, -104), (-6, -117), (1, -124), (-1, -104), (2, -88)), (px, py) => fold);

        // Red trim at the hem and the foot of the hood.
        for (int n = -33; n < 39; n++)
        {
            int y = ground - 4 + (int)Math.Round(Math.Sin(n / 7.0) * 1.2);
            Rect(c, x + n, y, 1, 2, n % 6 == 0 ? rim : trim);
        }

        c.Line(new Pt(x - 13, ground - 88), new Pt(x, ground - 79), trim);
        c.Line(new Pt(x, ground - 79), new Pt(x + 12, ground - 88), trim);
        c.Line(new Pt(x - 13, ground - 87), new Pt(x, ground - 78), trim);
        c.Line(new Pt(x, ground - 78), new Pt(x + 12, ground - 87), trim);

        // The light of the eye along the upper edges.
        Pt[] edge = Shape((-25, -50), (-27, -80), (-19, -90), (-13, -92), (-17, -101), (-15, -113), (-8, -122), (2, -128), (8, -121), (15, -112), (16, -100), (13, -92), (20, -90), (29, -78), (27, -60));
        for (int n = 0; n + 1 < edge.Length; n++)
        {
            c.Line(edge[n], edge[n + 1], n is >= 5 and <= 10 ? rim : trim);
        }

        // An arm held out with a lantern.
        c.FillPolygon(Shape((-20, -78), (-40, -62), (-48, -58), (-47, -50), (-37, -51), (-24, -56)), (px, py) => cloak);
        c.Line(new Pt(x - 20, ground - 78), new Pt(x - 48, ground - 58), trim);
        Rect(c, x - 51, ground - 57, 4, 4, Rgb.Of(150, 104, 90));
        int lx = x - 50;
        int ly = ground - 40;
        for (int dy = -26; dy <= 26; dy++)
        {
            for (int dx = -26; dx <= 26; dx++)
            {
                double r = Math.Sqrt((dx * dx) + (dy * dy));
                if (r < 26 && Dither.Threshold(lx + dx, ly + dy) > r / 26)
                {
                    c.Set(lx + dx, ly + dy, c.Get(lx + dx, ly + dy).Mix(Lit, r < 11 ? 0.3 : 0.14));
                }
            }
        }

        Rect(c, lx, ground - 53, 1, 7, deep);
        Rect(c, lx - 4, ground - 46, 9, 2, deep);
        Rect(c, lx - 3, ground - 44, 7, 9, Lit);
        Rect(c, lx - 1, ground - 42, 3, 5, Rgb.Of(255, 236, 170));
        Rect(c, lx - 3, ground - 44, 1, 9, deep);
        Rect(c, lx + 3, ground - 44, 1, 9, deep);
        Rect(c, lx - 4, ground - 35, 9, 2, deep);
    }
}

/// <summary>
/// The interface's frames, buttons and ornaments: one part to a cell, in the order of the game's <c>UiPart</c>,
/// drawn at half size and doubled so that its pixels are as chunky as the town's. Gold is marked to take the
/// cult's trim, gems its cloth, and button faces the hue of its cloth at the depth drawn.
/// </summary>
static class UiArt
{
    private const int Cell = 64;
    private const int Columns = 8;

    private static readonly Rgb Ink = Rgb.Of(12, 6, 14);
    private static readonly Rgb Shadow = Rgb.Of(15, 9, 20);

    // The cult's trim. The brightest but one is the colour the game recolours from.
    private static readonly Rgb GoldDim = Trim(112, 88, 44);
    private static readonly Rgb GoldMid = Trim(166, 132, 64);
    private static readonly Rgb Gold = Trim(220, 176, 84);
    private static readonly Rgb GoldLight = Trim(244, 214, 140);

    // The cult's cloth, as it is worn.
    private static readonly Rgb Gem = Rgb.Of(146, 34, 40) with { Tag = 1 };
    private static readonly Rgb GemLight = Rgb.Of(198, 88, 66) with { Tag = 1 };
    private static readonly Rgb GemDark = Rgb.Of(96, 22, 32) with { Tag = 1 };

    public static Canvas Sheet()
    {
        Func<Canvas>[] parts =
        [
            Panel, Grimoire, Card,
            () => Button(GoldMid, null, Deep(98, 30, 42), Deep(76, 20, 32), Deep(54, 13, 24)),
            () => Button(GoldLight, null, Deep(146, 48, 54), Deep(116, 32, 42), Deep(86, 22, 33)),
            () => Button(Gold, null, Deep(38, 9, 18), Deep(56, 14, 24), Deep(74, 20, 31)),
            () => Button(Rgb.Of(76, 68, 80), null, Rgb.Of(48, 42, 54), Rgb.Of(38, 33, 45), Rgb.Of(30, 26, 37)),
            () => Button(GoldLight, Gold, Deep(150, 52, 56), Deep(118, 34, 43), Deep(90, 24, 35)),
            () => Button(Rgb.Of(188, 178, 188), Rgb.Of(120, 110, 126), Rgb.Of(58, 51, 66), Rgb.Of(44, 38, 52), Rgb.Of(34, 30, 42)),
            () => Rite(GoldMid, Deep(98, 30, 42), Deep(76, 20, 32), Deep(54, 13, 24), Gem),
            () => Rite(GoldLight, Deep(146, 48, 54), Deep(116, 32, 42), Deep(86, 22, 33), GemLight),
            () => Rite(Gold, Deep(38, 9, 18), Deep(56, 14, 24), Deep(74, 20, 31), Gem),
            () => Rite(Rgb.Of(76, 68, 80), Rgb.Of(48, 42, 54), Rgb.Of(38, 33, 45), Rgb.Of(30, 26, 37), Rgb.Of(76, 68, 80)),
            () => Niche(GoldDim, Deep(62, 18, 32), Deep(48, 13, 27), Deep(36, 10, 22)),
            () => Niche(Gold, Deep(108, 34, 44), Deep(86, 24, 36), Deep(62, 16, 28)),
            () => Niche(GoldLight, Deep(176, 76, 60), Deep(138, 46, 48), Deep(100, 28, 38)),
            Bar, Tooltip, Channel, Fill,
            () => Ribbon(GoldDim, Rgb.Of(14, 9, 20) with { Tag = 28 }),
            () => Ribbon(GoldLight, Rgb.Of(36, 20, 40) with { Tag = 10 }),
            Section, RuleLine, RuleGem, Medallion,
            () => Candle(0), () => Candle(1), () => Candle(2),
            () => Box(false), () => Box(true), Knob,
            () => Slim(GoldDim, Deep(92, 28, 40), Deep(72, 19, 31), Deep(56, 14, 25)),
            () => Slim(GoldLight, Deep(140, 44, 52), Deep(112, 31, 41), Deep(88, 23, 34)),
            () => Slim(Gold, Deep(38, 9, 18), Deep(52, 13, 23), Deep(70, 19, 30)),
            () => Slim(Rgb.Of(70, 62, 74), Rgb.Of(44, 38, 50), Rgb.Of(36, 31, 43), Rgb.Of(30, 26, 37)),
            () => Slim(GoldLight, Deep(166, 66, 62), Deep(134, 42, 48), Deep(104, 29, 40)),
            () => Slim(Rgb.Of(214, 204, 214), Rgb.Of(58, 51, 66), Rgb.Of(44, 38, 52), Rgb.Of(34, 30, 42)),
        ];
        int rows = (parts.Length + Columns - 1) / Columns;
        Canvas sheet = new(Columns * Cell * 2, rows * Cell * 2);
        for (int i = 0; i < parts.Length; i++)
        {
            Canvas part = parts[i]();
            int left = i % Columns * Cell;
            int top = i / Columns * Cell;
            for (int y = 0; y < part.Height * 2; y++)
            {
                for (int x = 0; x < part.Width * 2; x++)
                {
                    if (part.IsOpaque(x / 2, y / 2))
                    {
                        sheet.Set((left * 2) + x, (top * 2) + y, part.Get(x / 2, y / 2));
                    }
                }
            }
        }

        return sheet;
    }

    private static Rgb Trim(int r, int g, int b) => Rgb.Of(r, g, b) with { Tag = 2 };

    private static Rgb Deep(int r, int g, int b) => Rgb.Of(r, g, b) with { Tag = 6 };

    // Fills a shape ring by ring: the shader is told how many pixels in from the edge of the shape it is.
    private static void Shape(Canvas c, Func<int, int, bool> inside, Func<int, int, int, Rgb?> shader)
    {
        int[,] depth = new int[c.Width, c.Height];
        bool In(int x, int y) => x >= 0 && y >= 0 && x < c.Width && y < c.Height && inside(x, y);
        for (int y = 0; y < c.Height; y++)
        {
            for (int x = 0; x < c.Width; x++)
            {
                depth[x, y] = !In(x, y) ? -1 : !In(x - 1, y) || !In(x + 1, y) || !In(x, y - 1) || !In(x, y + 1) ? 0 : int.MaxValue;
            }
        }

        for (int ring = 1; ring < 8; ring++)
        {
            for (int y = 1; y < c.Height - 1; y++)
            {
                for (int x = 1; x < c.Width - 1; x++)
                {
                    if (depth[x, y] == int.MaxValue && (depth[x - 1, y] == ring - 1 || depth[x + 1, y] == ring - 1 || depth[x, y - 1] == ring - 1 || depth[x, y + 1] == ring - 1))
                    {
                        depth[x, y] = ring;
                    }
                }
            }
        }

        for (int y = 0; y < c.Height; y++)
        {
            for (int x = 0; x < c.Width; x++)
            {
                if (depth[x, y] >= 0 && shader(x, y, depth[x, y]) is Rgb color)
                {
                    c.Set(x, y, color);
                }
            }
        }
    }

    // A rectangle with its corners cut off.
    private static Func<int, int, bool> Cut(int width, int height, int corner)
        => (x, y) => Math.Min(x, width - 1 - x) + Math.Min(y, height - 1 - y) >= corner;

    // Mottled like old velvet, repeating so that it can be tiled across a panel of any size.
    private static Rgb Velvet(int x, int y, byte alpha)
    {
        double grain = Dither.Hash01(x % 24, y % 24, 211);
        Rgb shade = grain < 0.12 ? Rgb.Of(18, 11, 24) : grain > 0.9 ? Rgb.Of(28, 18, 35) : grain > 0.72 ? Rgb.Of(24, 15, 31) : Rgb.Of(22, 14, 29);
        return shade with { Tag = (byte)(255 - alpha) };
    }

    private static void Diamond(Canvas c, int cx, int cy, int radius, Func<int, int, int, Rgb?> shader)
    {
        for (int dy = -radius; dy <= radius; dy++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                int from = Math.Abs(dx) + Math.Abs(dy);
                if (from <= radius && shader(from, dx, dy) is Rgb color)
                {
                    c.Set(cx + dx, cy + dy, color);
                }
            }
        }
    }

    // Sets a pixel and its likeness in the other three corners.
    private static void Corners(Canvas c, int u, int v, Rgb color)
    {
        c.Set(u, v, color);
        c.Set(c.Width - 1 - u, v, color);
        c.Set(u, c.Height - 1 - v, color);
        c.Set(c.Width - 1 - u, c.Height - 1 - v, color);
    }

    private static Canvas Panel()
    {
        Canvas c = new(48, 48);
        Shape(c, Cut(48, 48, 2), (x, y, d) => d switch
        {
            0 => Ink,
            1 => x < 2 || y < 2 ? Gold : GoldMid,
            2 => Ink,
            3 => Deep(70, 18, 32),
            4 => Shadow,
            _ => Velvet(x, y, 244),
        });
        // Filigree running a little way from each stud.
        for (int i = 7; i <= 10; i++)
        {
            Corners(c, i, 5, GoldDim);
            Corners(c, 5, i, GoldDim);
        }

        Corners(c, 11, 6, GoldMid);
        Corners(c, 6, 11, GoldMid);
        foreach ((int x, int y) in new[] { (3, 3), (44, 3), (3, 44), (44, 44) })
        {
            Diamond(c, x, y, 3, (from, dx, dy) => from switch
            {
                3 => Ink,
                2 => dy < 0 ? GoldLight : Gold,
                1 => dy < 0 ? GoldLight : GoldMid,
                _ => GemLight,
            });
        }

        return c;
    }

    private static Canvas Grimoire()
    {
        Canvas c = new(64, 64);
        Shape(c, Cut(64, 64, 3), (x, y, d) => d switch
        {
            0 => Ink,
            1 => x < 2 || y < 2 ? GoldLight : Gold,
            2 => x < 3 || y < 3 ? Gold : GoldMid,
            3 => Ink,
            4 => Deep(104, 28, 42),
            5 => Deep(70, 18, 32),
            6 => Ink,
            _ => null,
        });
        for (int y = 7; y < 57; y++)
        {
            for (int x = 7; x < 57; x++)
            {
                int d = Math.Min(Math.Min(x, y), Math.Min(63 - x, 63 - y));
                c.Set(x, y, d == 7 ? GoldDim : d == 8 ? Shadow : Velvet(x, y, 246));
            }
        }

        for (int i = 12; i <= 17; i++)
        {
            Corners(c, i, 10, GoldMid);
            Corners(c, 10, i, GoldMid);
        }

        foreach ((int u, int v) in new[] { (18, 10), (10, 18) })
        {
            Corners(c, u, v, Gold);
            Corners(c, u + 1, v, GoldDim);
            Corners(c, u, v + 1, GoldDim);
        }

        foreach ((int x, int y) in new[] { (6, 6), (57, 6), (6, 57), (57, 57) })
        {
            Diamond(c, x, y, 6, (from, dx, dy) => from switch
            {
                6 => Ink,
                5 => dy < 0 ? GoldLight : Gold,
                4 => dy < 0 ? Gold : GoldMid,
                3 => Ink,
                2 => Gem,
                1 => dy <= 0 ? GemLight : Gem,
                _ => GemLight,
            });
            c.Set(x - 1, y - 1, GoldLight);
        }

        return c;
    }

    private static Canvas Card()
    {
        Canvas c = new(16, 16);
        Shape(c, Cut(16, 16, 2), (x, y, d) => d switch
        {
            0 => GoldDim,
            1 => y < 2 ? Rgb.Of(56, 40, 64) with { Tag = 9 } : Rgb.Of(30, 20, 38) with { Tag = 9 },
            _ => Rgb.Of(34, 23, 42) with { Tag = 9 },
        });
        Corners(c, 2, 2, Gold);
        return c;
    }

    private static Canvas Button(Rgb border, Rgb? inner, Rgb top, Rgb face, Rgb bottom)
    {
        Canvas c = new(16, 16);
        Shape(c, Cut(16, 16, 3), (x, y, d) => d switch
        {
            0 => Ink,
            1 => border,
            2 when inner is Rgb second => second,
            _ => y <= 3 ? top : y >= 12 ? bottom : face,
        });
        return c;
    }

    // A compact button, with no more rim than its few pixels can spare.
    private static Canvas Slim(Rgb border, Rgb top, Rgb face, Rgb bottom)
    {
        Canvas c = new(12, 10);
        Shape(c, Cut(12, 10, 2), (x, y, d) => d == 0 ? border : y <= 2 ? top : y >= 7 ? bottom : face);
        return c;
    }

    // A long button that comes to a point at each end, with a stone set in each.
    private static Canvas Rite(Rgb border, Rgb top, Rgb face, Rgb bottom, Rgb stone)
    {
        Canvas c = new(40, 18);
        Shape(c, (x, y) => Math.Min(x, 39 - x) >= (int)(Math.Abs(y - 8.5) * 0.75), (x, y, d) => d switch
        {
            0 => Ink,
            1 => border,
            _ => y <= 4 ? top : y >= 13 ? bottom : face,
        });
        foreach (int x in new[] { 8, 31 })
        {
            Diamond(c, x, 8, 2, (from, dx, dy) => from == 2 ? border : stone);
            Diamond(c, x, 9, 2, (from, dx, dy) => from == 2 && dy >= 0 ? border : from < 2 ? stone : null);
        }

        return c;
    }

    // A pointed arch on a sill, for the buttons that open panels.
    private static Canvas Niche(Rgb border, Rgb top, Rgb face, Rgb bottom)
    {
        Canvas c = new(24, 21);
        double[] half = [1, 4, 6.5, 8, 9.5, 10.5, 11, 11.5];
        Shape(c, (x, y) => y >= 18 || Math.Abs(x - 11.5) <= (y < half.Length ? half[y] : 11.5), (x, y, d) =>
            y >= 18 ? (y == 18 ? border : y == 19 ? GoldDim : Ink)
            : d switch
            {
                0 => Ink,
                1 => border,
                2 => bottom,
                _ => y <= 7 ? top : y >= 14 ? bottom : face,
            });
        return c;
    }

    // The bar along the top: velvet over a gold hem, with pennants hanging below it.
    private static Canvas Bar()
    {
        Canvas c = new(32, 25);
        for (int x = 0; x < 32; x++)
        {
            for (int y = 0; y < 18; y++)
            {
                c.Set(x, y, y == 0 ? Ink : Velvet(x % 16, y, 246));
            }

            c.Set(x, 18, Gold);
            c.Set(x, 19, GoldDim);
            c.Set(x, 20, Ink);
            int across = x % 8;
            double from = Math.Abs(across - 3.5);
            for (int row = 0; row < 4; row++)
            {
                if (from <= 3.5 - row)
                {
                    c.Set(x, 21 + row, from > 2.5 - row ? GoldMid : row == 0 ? Deep(104, 28, 42) : Deep(76, 20, 32));
                }
            }
        }

        return c;
    }

    private static Canvas Tooltip()
    {
        Canvas c = new(16, 16);
        Shape(c, Cut(16, 16, 2), (x, y, d) => d switch
        {
            0 => GoldMid,
            1 => Ink,
            _ => Rgb.Of(24, 15, 31) with { Tag = 7 },
        });
        Corners(c, 2, 2, GoldLight);
        return c;
    }

    private static Canvas Channel()
    {
        Canvas c = new(12, 8);
        Shape(c, Cut(12, 8, 1), (x, y, d) => d == 0 ? GoldDim : y == 1 ? Ink : Rgb.Of(20, 12, 28));
        return c;
    }

    // Inset by a pixel, so that the rim of the channel it lies in still shows.
    private static Canvas Fill()
    {
        Canvas c = new(12, 8);
        for (int y = 1; y < 7; y++)
        {
            for (int x = 1; x < 11; x++)
            {
                c.Set(x, y, y == 1 ? GemLight : y >= 5 ? GemDark : Gem);
            }
        }

        return c;
    }

    private static Canvas Ribbon(Rgb border, Rgb fill)
    {
        Canvas c = new(24, 12);
        Shape(c, Cut(24, 12, 4), (x, y, d) => d == 0 ? border : fill);
        return c;
    }

    // A rule under the words, from a small stone at its start.
    private static Canvas Section()
    {
        Canvas c = new(24, 8);
        for (int x = 3; x < 24; x++)
        {
            c.Set(x, 5, x < 18 ? GoldMid : GoldDim);
        }

        Diamond(c, 2, 5, 2, (from, dx, dy) => from == 2 ? Gold : GemLight);
        return c;
    }

    private static Canvas RuleLine()
    {
        Canvas c = new(32, 7);
        for (int x = 0; x < 32; x++)
        {
            if (x >= 9 || x == 1 || x == 4 || x == 5 || x == 7)
            {
                c.Set(x, 3, x < 14 ? GoldDim : GoldMid);
            }
        }

        return c;
    }

    private static Canvas RuleGem()
    {
        Canvas c = new(17, 7);
        Diamond(c, 8, 3, 3, (from, dx, dy) => from == 3 ? Gold : from == 2 ? Ink : GemLight);
        Diamond(c, 2, 3, 1, (from, dx, dy) => from == 1 ? GoldMid : GoldLight);
        Diamond(c, 14, 3, 1, (from, dx, dy) => from == 1 ? GoldMid : GoldLight);
        return c;
    }

    // The round setting the cult's symbol is shown in.
    private static Canvas Medallion()
    {
        Canvas c = new(28, 28);
        double From(int x, int y) => Math.Sqrt(((x - 13.5) * (x - 13.5)) + ((y - 13.5) * (y - 13.5)));
        Shape(c, (x, y) => From(x, y) <= 13.8, (x, y, d) =>
        {
            double from = From(x, y);
            return d == 0 ? Ink
                : from > 11.4 ? (x + y < 27 ? GoldLight : GoldMid)
                : from > 10.4 ? Ink
                : from > 8.5 ? Deep(70, 18, 32)
                : Rgb.Of(22, 14, 29);
        });
        foreach ((int x, int y) in new[] { (13, 1), (13, 25), (1, 13), (25, 13) })
        {
            foreach ((int dx, int dy) in new[] { (0, 0), (1, 0), (0, 1), (1, 1) })
            {
                c.Set(x + dx, y + dy, GemLight);
            }
        }

        return c;
    }

    // A candle in a brass dish, its flame leaning a different way in each picture.
    private static Canvas Candle(int frame)
    {
        Canvas c = new(11, 24);
        Rgb wax = Rgb.Of(222, 208, 172);
        for (int y = 11; y < 21; y++)
        {
            c.Set(3, y, wax.Darker(0.1));
            c.Set(4, y, wax.Lighter(0.4));
            c.Set(5, y, wax);
            c.Set(6, y, wax.Darker(0.15));
            c.Set(7, y, wax.Darker(0.35));
        }

        foreach ((int x, int y) in new[] { (3, 10), (4, 10), (5, 10), (6, 10), (7, 11), (2, 13), (2, 14), (8, 16) })
        {
            c.Set(x, y, wax.Lighter(0.2));
        }

        for (int x = 1; x < 10; x++)
        {
            c.Set(x, 21, Gold);
            if (x is > 1 and < 9)
            {
                c.Set(x, 22, GoldDim);
            }
        }

        c.Set(4, 23, GoldMid);
        c.Set(5, 23, GoldMid);
        c.Set(6, 23, GoldDim);
        c.Set(5, 9, Ink);
        int lean = frame - 1;
        string[] flame = ["..o..", ".oo..", ".oyo.", "ooyoo", "oywyo", "oywyo", ".oyo."];
        for (int row = 0; row < flame.Length; row++)
        {
            int shift = row < 3 ? lean : 0;
            for (int x = 0; x < 5; x++)
            {
                Rgb? color = flame[row][x] switch
                {
                    'o' => Rgb.Of(232, 120, 48),
                    'y' => Rgb.Of(250, 196, 80),
                    'w' => Rgb.Of(255, 240, 190),
                    _ => null,
                };
                if (color is Rgb lit)
                {
                    c.Set(3 + x + shift, 2 + row, lit);
                }
            }
        }

        // A faint warmth round the flame.
        for (int y = 0; y < 11; y++)
        {
            for (int x = 0; x < 11; x++)
            {
                double from = Math.Sqrt(((x - 5) * (x - 5)) + ((y - 6) * (y - 6)));
                if (!c.IsOpaque(x, y) && from <= 5)
                {
                    c.Set(x, y, Rgb.Of(240, 150, 60) with { Tag = (byte)(255 - (int)(46 - (from * 7))) });
                }
            }
        }

        return c;
    }

    private static Canvas Box(bool ticked)
    {
        Canvas c = new(9, 9);
        Shape(c, Cut(9, 9, 1), (x, y, d) => d switch
        {
            0 => ticked ? GoldLight : GoldMid,
            1 => Ink,
            _ => ticked ? Deep(100, 28, 40) : Rgb.Of(20, 12, 28),
        });
        if (ticked)
        {
            Diamond(c, 4, 4, 2, (from, dx, dy) => from == 2 ? Gold : GoldLight);
        }

        return c;
    }

    private static Canvas Knob()
    {
        Canvas c = new(9, 9);
        Diamond(c, 4, 4, 4, (from, dx, dy) => from == 4 ? Ink : from == 3 ? GoldLight : from == 2 ? Gold : GemLight);
        return c;
    }
}
