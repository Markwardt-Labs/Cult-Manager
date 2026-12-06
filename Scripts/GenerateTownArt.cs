#:property TreatWarningsAsErrors=true

// Procedural isometric pixel art for the town of Cult Manager: ground tiles, buildings, props and the insides
// of buildings. The actors,
// cars, effects, icons and menu backdrop are drawn by GenerateActorArt.cs.
// The drawing toolkit is adapted from City-Builder (same author, MIT).
// Run from anywhere in the repo: dotnet run --file Scripts/GenerateTownArt.cs
// Optional: dotnet run --file Scripts/GenerateTownArt.cs -- --preview <dir> writes enlarged contact sheets.
// Everything is drawn from code (seeded hashes, no external images), output is deterministic.

using System.Buffers.Binary;
using System.IO.Compression;

string? entryPoint = AppContext.GetData("EntryPointFilePath") as string;
string repoRoot = entryPoint is null
    ? Directory.GetCurrentDirectory()
    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(entryPoint)!, ".."));
string assets = Path.Combine(repoRoot, "Assets");
string? previewDir = args.Length >= 2 && args[0] == "--preview" ? Path.GetFullPath(args[1]) : null;

int totalClipped = 0;

void Save(string relative, Canvas image)
{
    string full = Path.Combine(assets, relative);
    Directory.CreateDirectory(Path.GetDirectoryName(full)!);
    File.WriteAllBytes(full, image.ToPng());
    totalClipped += image.Clipped;
    string warning = image.Clipped > 0 ? $"  WARNING: {image.Clipped} pixels were clipped" : string.Empty;
    Console.WriteLine($"Assets/{relative}: {image.Width}x{image.Height}{warning}");
}

if (args.Length >= 2 && args[0] == "--annex")
{
    string only = args.Length >= 3 ? args[2] : string.Empty;
    List<(string Id, Canvas Image)> drawn = [];
    foreach (Plan plan in Plans.Annexes().Where(plan => plan.Id.Contains(only, StringComparison.Ordinal)))
    {
        Lot lot = new(plan.W, plan.D, plan.Extra);
        plan.Draw(lot);
        drawn.Add((plan.Id, lot.Compose()));
    }

    Directory.CreateDirectory(args[1]);
    Preview.Annexes(Path.GetFullPath(args[1]), drawn);
    return 0;
}

Canvas ground = GroundArt.Atlas();
Save("Tiles/Ground.png", ground);
Canvas decals = GroundArt.Decals();
Save("Tiles/Decals.png", decals);
Save("Tiles/Grime.png", GroundArt.Grime());
Save("Tiles/Shore.png", GroundArt.Shore());
Save("Interior/Floors.png", Interiors.Floors());
Save("Interior/Walls.png", Interiors.Walls());
Save("Interior/Furniture.png", Interiors.Furniture());
Save("Interior/Animations.png", Interiors.Animations());

// Draws a plan and saves it. Whatever bears the cult's symbol is drawn once for each symbol, under Cult/.
Canvas Build(Plan plan, string folder)
{
    Canvas? first = null;
    foreach (string symbol in Symbols.Marks(plan.Id) ? Symbols.Names : Symbols.Names.Take(1))
    {
        Symbols.Current = symbol;
        Lot lot = new(plan.W, plan.D, plan.Extra);
        plan.Draw(lot);
        Canvas image = lot.Compose();
        first ??= image;
        Save(Symbols.Marks(plan.Id) ? $"Cult/{symbol}/{plan.Id}.png" : $"{folder}/{plan.Id}.png", image);
    }

    Symbols.Current = Symbols.Names[0];
    return first!;
}

List<(string Id, Canvas Image)> buildings = [];
foreach (Plan plan in Plans.Buildings())
{
    buildings.Add((plan.Id, Build(plan, "Buildings")));
}

List<(string Id, Canvas Image)> cityBuildings = [];
foreach (Plan plan in Plans.CityBuildings())
{
    cityBuildings.Add((plan.Id, Build(plan, "Buildings/City")));
}

foreach (Plan plan in Plans.Annexes())
{
    Build(plan, "Buildings");
}

List<(string Id, Canvas Image)> props = [];
foreach (Plan plan in Plans.Props())
{
    props.Add((plan.Id, Build(plan, "Props")));
}

// The lit lamps laid over the traffic lights in play: one picture the size of the pole for each state, in
// the order of the game's Lamp.
Canvas pole = props.First(prop => prop.Id == "TrafficLight").Image;
Canvas lamps = new(3 * pole.Width, pole.Height);
for (int state = 0; state < 3; state++)
{
    Lot lot = new(1, 1) { Outlined = false };
    PropArt.LitLamp(lot, state);
    Canvas lit = lot.Compose();
    lamps.Blit(lit, state * pole.Width, pole.Height - lit.Height);
}

Save("Props/TrafficLamps.png", lamps);

Canvas banners = Symbols.Banners();
Save("Ui/Banners.png", banners);
Canvas symbols = Symbols.Icons();
Save("Ui/Symbols.png", symbols);

if (previewDir is not null)
{
    Directory.CreateDirectory(previewDir);
    Preview.Sheets(previewDir, ground, buildings, props);
    Preview.Emblems(previewDir, banners, symbols);
    Preview.Decals(previewDir, decals);
}

Console.WriteLine($"Done. Clipped pixels: {totalClipped}");
return totalClipped == 0 ? 0 : 1;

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

readonly record struct V3(double X, double Y, double Z);

/// <summary>One shaded pixel of a face: screen pixel, world position (cells, cells, pixels up) and texture coordinates.</summary>
readonly record struct Hit(int X, int Y, double Gx, double Gy, double Z, double U, double V);

readonly record struct CylHit(int X, int Y, double Sin, double Arc, double Z);

delegate Rgb? Shader(Hit hit);

/// <summary>A wall surface: <c>shade</c> is added to the ramp index (negative on the shaded wall), (u, v) are pixels along and up the wall.</summary>
delegate Rgb Material(double shade, int u, int v, int x, int y);

enum Side
{
    Left,
    Right,
}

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

    /// <summary>Removes the empty rows above the picture; the bottom edge, where the footprint lies, stays.</summary>
    public Canvas CropTop(int keep)
    {
        int top = 0;
        while (top < Height - keep && !Enumerable.Range(0, Width).Any(x => IsOpaque(x, top)))
        {
            top++;
        }

        Canvas result = new(Width, Height - top);
        Buffer.BlockCopy(data, top * Width * 4, result.data, 0, (Height - top) * Width * 4);
        result.Clipped = Clipped;
        return result;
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

/// <summary>Muted, warm, limited colours. Ramps run dark to light.</summary>
static class Pal
{
    // The two colours a shader lights at night by exact match: window glass, and what always glows.
    public static readonly Rgb Window = Rgb.Of(45, 41, 47);
    public static readonly Rgb Glow = Rgb.Of(46, 41, 48);

    public static readonly Rgb Dark = Rgb.Of(44, 36, 40);
    public static readonly Rgb Light = Rgb.Of(246, 236, 208);
    public static readonly Rgb Outline = Rgb.Of(52, 40, 38);

    public static readonly Rgb White = Rgb.Of(232, 226, 210);
    public static readonly Rgb Black = Rgb.Of(34, 28, 32);
    public static readonly Rgb Red = Rgb.Of(172, 58, 48);
    public static readonly Rgb Blood = Rgb.Of(128, 28, 34);
    public static readonly Rgb Orange = Rgb.Of(206, 116, 50);
    public static readonly Rgb Gold = Rgb.Of(214, 172, 82);
    public static readonly Rgb Yellow = Rgb.Of(226, 192, 84);
    public static readonly Rgb Green = Rgb.Of(76, 118, 78);
    public static readonly Rgb Teal = Rgb.Of(66, 124, 120);
    public static readonly Rgb Blue = Rgb.Of(62, 90, 134);
    public static readonly Rgb Sky = Rgb.Of(122, 164, 184);
    public static readonly Rgb Pink = Rgb.Of(222, 96, 150);
    public static readonly Rgb Purple = Rgb.Of(148, 88, 190);
    public static readonly Rgb Violet = Rgb.Of(190, 130, 230);
    public static readonly Rgb PaleViolet = Rgb.Of(224, 188, 246);
    public static readonly Rgb Reflect = Rgb.Of(112, 128, 144);
    public static readonly Rgb Brass = Rgb.Of(150, 118, 62);

    public static readonly Rgb[] Brick = [Rgb.Of(76, 42, 38), Rgb.Of(104, 56, 46), Rgb.Of(132, 70, 54), Rgb.Of(156, 88, 64), Rgb.Of(178, 108, 78), Rgb.Of(198, 134, 98)];
    public static readonly Rgb[] TanBrick = [Rgb.Of(104, 78, 54), Rgb.Of(132, 102, 70), Rgb.Of(158, 126, 88), Rgb.Of(182, 150, 108), Rgb.Of(202, 172, 128), Rgb.Of(220, 194, 152)];
    public static readonly Rgb[] DimBrick = [Rgb.Of(52, 34, 36), Rgb.Of(70, 44, 42), Rgb.Of(90, 54, 48), Rgb.Of(108, 66, 56), Rgb.Of(126, 80, 66), Rgb.Of(146, 98, 80)];
    public static readonly Rgb[] Cream = [Rgb.Of(124, 108, 88), Rgb.Of(154, 138, 112), Rgb.Of(182, 166, 136), Rgb.Of(208, 192, 160), Rgb.Of(228, 214, 182), Rgb.Of(240, 230, 204)];
    public static readonly Rgb[] Whitewash = [Rgb.Of(130, 126, 124), Rgb.Of(162, 158, 152), Rgb.Of(192, 188, 178), Rgb.Of(214, 210, 198), Rgb.Of(232, 228, 214), Rgb.Of(244, 240, 228)];
    public static readonly Rgb[] Sage = [Rgb.Of(62, 76, 66), Rgb.Of(84, 100, 84), Rgb.Of(108, 124, 102), Rgb.Of(132, 148, 122), Rgb.Of(156, 170, 142), Rgb.Of(180, 192, 164)];
    public static readonly Rgb[] BlueSiding = [Rgb.Of(58, 70, 86), Rgb.Of(78, 92, 108), Rgb.Of(100, 116, 130), Rgb.Of(124, 140, 152), Rgb.Of(148, 164, 174), Rgb.Of(174, 188, 194)];
    public static readonly Rgb[] Butter = [Rgb.Of(126, 96, 58), Rgb.Of(158, 124, 72), Rgb.Of(186, 150, 88), Rgb.Of(210, 176, 108), Rgb.Of(228, 198, 132), Rgb.Of(242, 218, 164)];
    public static readonly Rgb[] BarnRed = [Rgb.Of(76, 34, 34), Rgb.Of(104, 46, 42), Rgb.Of(132, 60, 50), Rgb.Of(156, 76, 60), Rgb.Of(178, 96, 74), Rgb.Of(196, 120, 94)];
    public static readonly Rgb[] Stone = [Rgb.Of(84, 80, 66), Rgb.Of(118, 110, 86), Rgb.Of(150, 140, 106), Rgb.Of(180, 168, 130), Rgb.Of(208, 196, 152), Rgb.Of(232, 222, 182)];
    public static readonly Rgb[] GreyStone = [Rgb.Of(70, 68, 72), Rgb.Of(96, 94, 96), Rgb.Of(122, 120, 118), Rgb.Of(148, 144, 138), Rgb.Of(174, 170, 160), Rgb.Of(198, 194, 182)];
    public static readonly Rgb[] BlackStone = [Rgb.Of(24, 20, 28), Rgb.Of(36, 30, 42), Rgb.Of(50, 42, 58), Rgb.Of(66, 56, 76), Rgb.Of(86, 74, 98), Rgb.Of(108, 96, 122)];
    public static readonly Rgb[] Concrete = [Rgb.Of(86, 80, 76), Rgb.Of(112, 106, 98), Rgb.Of(136, 130, 120), Rgb.Of(160, 153, 141), Rgb.Of(182, 175, 161), Rgb.Of(202, 196, 180)];
    public static readonly Rgb[] Asphalt = [Rgb.Of(52, 47, 46), Rgb.Of(62, 57, 54), Rgb.Of(72, 66, 62), Rgb.Of(84, 77, 72), Rgb.Of(98, 90, 84)];
    public static readonly Rgb[] Metal = [Rgb.Of(66, 72, 80), Rgb.Of(90, 98, 106), Rgb.Of(116, 124, 130), Rgb.Of(142, 150, 152), Rgb.Of(170, 176, 174), Rgb.Of(198, 202, 196)];
    public static readonly Rgb[] Rust = [Rgb.Of(68, 42, 34), Rgb.Of(96, 58, 40), Rgb.Of(124, 76, 48), Rgb.Of(148, 98, 62), Rgb.Of(160, 124, 94), Rgb.Of(176, 150, 124)];
    public static readonly Rgb[] Chrome = [Rgb.Of(64, 70, 84), Rgb.Of(98, 106, 118), Rgb.Of(138, 146, 156), Rgb.Of(178, 184, 190), Rgb.Of(214, 218, 218), Rgb.Of(242, 240, 232)];
    public static readonly Rgb[] Terracotta = [Rgb.Of(84, 42, 34), Rgb.Of(126, 60, 40), Rgb.Of(162, 82, 44), Rgb.Of(192, 106, 52), Rgb.Of(216, 134, 64), Rgb.Of(238, 170, 92)];
    public static readonly Rgb[] RedRoof = [Rgb.Of(68, 30, 34), Rgb.Of(96, 40, 40), Rgb.Of(122, 52, 46), Rgb.Of(146, 68, 54), Rgb.Of(168, 86, 66), Rgb.Of(190, 108, 82)];
    public static readonly Rgb[] Shingle = [Rgb.Of(40, 32, 30), Rgb.Of(60, 49, 43), Rgb.Of(84, 70, 60), Rgb.Of(108, 92, 78), Rgb.Of(132, 114, 96), Rgb.Of(156, 136, 114)];
    public static readonly Rgb[] Slate = [Rgb.Of(40, 42, 52), Rgb.Of(56, 60, 72), Rgb.Of(72, 78, 92), Rgb.Of(92, 98, 112), Rgb.Of(114, 120, 132), Rgb.Of(140, 146, 154)];
    public static readonly Rgb[] Copper = [Rgb.Of(34, 70, 62), Rgb.Of(46, 92, 80), Rgb.Of(62, 114, 98), Rgb.Of(84, 138, 118), Rgb.Of(110, 162, 138), Rgb.Of(140, 186, 158)];
    public static readonly Rgb[] Wood = [Rgb.Of(52, 36, 28), Rgb.Of(82, 56, 38), Rgb.Of(112, 78, 50), Rgb.Of(140, 102, 64), Rgb.Of(168, 128, 82), Rgb.Of(194, 156, 104)];
    public static readonly Rgb[] Weathered = [Rgb.Of(52, 44, 38), Rgb.Of(74, 64, 54), Rgb.Of(96, 84, 70), Rgb.Of(118, 104, 86), Rgb.Of(140, 126, 106), Rgb.Of(160, 148, 128)];
    public static readonly Rgb[] Iron = [Rgb.Of(30, 30, 36), Rgb.Of(48, 50, 58), Rgb.Of(70, 74, 84), Rgb.Of(98, 102, 114), Rgb.Of(130, 134, 146)];
    // The cult's cloth and trim, which the player may recolour. Their tags must match Dye in the game.
    public static readonly Rgb[] Crimson = [.. new[] { Rgb.Of(48, 14, 22), Rgb.Of(78, 20, 30), Rgb.Of(110, 30, 36), Rgb.Of(142, 42, 42), Rgb.Of(174, 60, 50), Rgb.Of(198, 88, 66) }.Select(shade => shade with { Tag = 1 })];
    public static readonly Rgb CultGold = Rgb.Of(214, 172, 82) with { Tag = 2 };
    public static readonly Rgb[] Lawn = [Rgb.Of(86, 104, 56), Rgb.Of(104, 124, 64), Rgb.Of(120, 140, 72), Rgb.Of(136, 154, 80), Rgb.Of(152, 168, 90)];
    public static readonly Rgb[] Grass = [Rgb.Of(94, 110, 68), Rgb.Of(106, 125, 74), Rgb.Of(119, 138, 82), Rgb.Of(133, 152, 89), Rgb.Of(148, 166, 102)];
    public static readonly Rgb[] Dirt = [Rgb.Of(100, 78, 54), Rgb.Of(120, 94, 66), Rgb.Of(138, 110, 76), Rgb.Of(155, 126, 88), Rgb.Of(172, 142, 102)];
    public static readonly Rgb[] Soil = [Rgb.Of(48, 34, 30), Rgb.Of(64, 46, 36), Rgb.Of(80, 58, 44), Rgb.Of(96, 70, 52), Rgb.Of(112, 84, 62)];
    public static readonly Rgb[] Water = [Rgb.Of(44, 80, 91), Rgb.Of(53, 93, 104), Rgb.Of(62, 106, 116), Rgb.Of(74, 126, 133), Rgb.Of(130, 176, 176)];
    public static readonly Rgb[] Gravel = [Rgb.Of(112, 102, 88), Rgb.Of(134, 122, 104), Rgb.Of(154, 140, 118), Rgb.Of(172, 158, 134), Rgb.Of(190, 176, 150)];
}

static class Mats
{
    private static double Occlusion(int v) => v < 4 ? -0.35 * (4 - v) / 2.0 : 0;

    public static Material Brick(Rgb[] ramp, int seed = 3, double baseIdx = 3.2) => (shade, u, v, x, y) =>
    {
        int row = Math.DivRem(v + 300, 3, out int inRow);
        int shifted = u + 6000 + ((row & 1) * 3);
        int block = Math.DivRem(shifted, 6, out int inBlock);
        double idx = baseIdx + shade + ((Dither.Hash01(block, row, seed) - 0.5) * 1.0) + Occlusion(v);
        if (inRow == 0)
        {
            idx -= 0.9;
        }
        else if (inBlock == 0)
        {
            idx -= 0.6;
        }

        return Dither.Pick(ramp, Math.Round(idx * 2) / 2, x, y);
    };

    /// <summary>Clapboard: boards laid along the wall, each casting a thin shadow on the one below.</summary>
    public static Material Siding(Rgb[] ramp, int seed = 5, double baseIdx = 3.6) => (shade, u, v, x, y) =>
    {
        int board = Math.DivRem(v + 300, 3, out int inBoard);
        double idx = baseIdx + shade + Occlusion(v);
        if (inBoard == 2)
        {
            idx -= 1.0;
        }
        else if (inBoard == 0)
        {
            idx += 0.35;
        }

        if (Dither.Hash01((u + (board * 7)) / 9, board, seed) > 0.86)
        {
            idx -= 0.3;
        }

        return Dither.Pick(ramp, Math.Round(idx * 3) / 3, x, y);
    };

    public static Material Stucco(Rgb[] ramp, int seed = 7, double baseIdx = 3.5) => (shade, u, v, x, y) =>
    {
        double idx = baseIdx + shade + Occlusion(v) + ((Dither.Hash01(u / 2, v / 2, seed) - 0.5) * 0.45);
        return Dither.Pick(ramp, idx, x, y);
    };

    public static Material Ashlar(Rgb[] ramp, int seed = 9, double baseIdx = 3.4, int blockW = 10, int rowH = 5) => (shade, u, v, x, y) =>
    {
        int row = Math.DivRem(v + 500, rowH, out int inRow);
        int block = Math.DivRem(u + 6000 + ((row & 1) * (blockW / 2)), blockW, out int inBlock);
        double idx = baseIdx + shade + ((Dither.Hash01(block, row, seed) - 0.5) * 0.8) + Occlusion(v);
        if (inRow == 0 || inBlock == 0)
        {
            idx -= 0.85;
        }
        else if (inRow == rowH - 1 && Dither.Hash01(x, y, 5) < 0.5)
        {
            idx += 0.4;
        }

        return Dither.Pick(ramp, idx, x, y);
    };

    public static Material Corrugated(Rgb[] ramp, int seed = 11, double baseIdx = 3.2, Rgb[]? rust = null) => (shade, u, v, x, y) =>
    {
        int rib = Math.DivRem(u + 6000, 4, out int inRib);
        double idx = baseIdx + shade + Occlusion(v) + (inRib == 0 ? 0.9 : inRib == 2 ? -0.9 : 0);
        if (v % 22 == 0)
        {
            idx -= 0.7;
        }

        Rgb[] use = rust is not null && Dither.Hash01(rib, (v + (rib * 3)) / 9, seed) > 0.72 ? rust : ramp;
        return Dither.Pick(use, idx, x, y);
    };

    public static Material Panels(Rgb[] ramp, int panelW = 24, int panelH = 16, double baseIdx = 3.4) => (shade, u, v, x, y) =>
    {
        double idx = baseIdx + shade + Occlusion(v) + ((Dither.Hash01((u + 6000) / panelW, v / panelH, 13) - 0.5) * 0.5);
        if ((u + 6000) % panelW == 0 || v % panelH == panelH - 1)
        {
            idx -= 0.9;
        }

        return Dither.Pick(ramp, idx + ((Dither.Hash01(x, y, 4) - 0.5) * 0.3), x, y);
    };

    /// <summary>Upright planks of a fence, shed or shack.</summary>
    public static Material Planks(Rgb[] ramp, int seed = 15, double baseIdx = 2.8) => (shade, u, v, x, y) =>
    {
        int plank = Math.DivRem(u + 6000, 4, out int inPlank);
        double idx = baseIdx + shade + Occlusion(v) + ((Dither.Hash01(plank, 0, seed) - 0.5) * 1.3);
        if (inPlank == 0)
        {
            idx -= 1.2;
        }
        else if (Dither.Hash01(x, y, seed) > 0.9)
        {
            idx -= 0.5;
        }

        return Dither.Pick(ramp, idx, x, y);
    };

    /// <summary>The ribbed stainless steel of a diner: bands of sheen along the wall.</summary>
    public static Material Chrome() => (shade, u, v, x, y) =>
    {
        double idx = (v % 6) switch { 0 => 1.4, 1 => 2.6, 2 => 3.6, 3 => 4.8, 4 => 3.8, _ => 3.0 };
        if ((u + 6000) % 14 == 0)
        {
            idx -= 1.0;
        }

        return Dither.Pick(Pal.Chrome, idx + shade, x, y);
    };

    public static Material Plain(Rgb color) => (shade, u, v, x, y) => shade < 0 ? color.Darker(0.22) : color;
}

/// <summary>
/// World to screen: cell axes are x = (+16,+8) and y = (-16,+8) per cell, z is pixels up.
/// (Ox, Oy) is where world (0,0,0) lands, which is the top vertex of the footprint diamond.
/// </summary>
readonly record struct Iso(double Ox, double Oy)
{
    public Pt Project(double gx, double gy, double z) => new(Ox + (16.0 * (gx - gy)), Oy + (8.0 * (gx + gy)) - z);
}

/// <summary>Draws faces back to front onto a canvas; callers choose the painter order.</summary>
sealed class Scene
{
    public Scene(int footprintX, int footprintY, int height)
    {
        Canvas = new Canvas((footprintX + footprintY) * 16, height);
        Iso = new Iso(footprintY * 16, height - ((footprintX + footprintY) * 8));
    }

    public Canvas Canvas { get; }

    public Iso Iso { get; }

    public Pt P(double gx, double gy, double z) => Iso.Project(gx, gy, z);

    /// <summary>Vertical face at world y = gy facing down-left. Outline points are (gx, z).</summary>
    public void LeftFace(double gy, (double A, double Z)[] outline, Shader shader)
    {
        Pt[] poly = [.. outline.Select(o => Iso.Project(o.A, gy, o.Z))];
        Canvas.FillPolygon(poly, (x, y) =>
        {
            double gx = ((x + 0.5 - Iso.Ox) / 16.0) + gy;
            double z = Iso.Oy + (8.0 * (gx + gy)) - (y + 0.5);
            return shader(new Hit(x, y, gx, gy, z, gx * 16.0, z));
        });
    }

    /// <summary>Vertical face at world x = gx facing down-right. Outline points are (gy, z).</summary>
    public void RightFace(double gx, (double A, double Z)[] outline, Shader shader)
    {
        Pt[] poly = [.. outline.Select(o => Iso.Project(gx, o.A, o.Z))];
        Canvas.FillPolygon(poly, (x, y) =>
        {
            double gy = gx - ((x + 0.5 - Iso.Ox) / 16.0);
            double z = Iso.Oy + (8.0 * (gx + gy)) - (y + 0.5);
            return shader(new Hit(x, y, gx, gy, z, -gy * 16.0, z));
        });
    }

    /// <summary>Plane z = z0 + a*gx + b*gy bounded by a polygon of world points. Texture coordinates are (gx, gy) times 16.</summary>
    public void Slope(V3[] outline, double z0, double a, double b, Shader shader)
    {
        Pt[] poly = [.. outline.Select(o => Iso.Project(o.X, o.Y, o.Z))];
        double denominator = 16.0 - a - b;
        Canvas.FillPolygon(poly, (x, y) =>
        {
            double p = (x + 0.5 - Iso.Ox) / 16.0;
            double q = y + 0.5 - Iso.Oy + z0;
            double gy = (q - ((8.0 - a) * p)) / denominator;
            double gx = gy + p;
            double z = z0 + (a * gx) + (b * gy);
            return shader(new Hit(x, y, gx, gy, z, gx * 16.0, gy * 16.0));
        });
    }

    public void Quad(double x0, double y0, double x1, double y1, double z, Shader shader) =>
        Slope([new V3(x0, y0, z), new V3(x1, y0, z), new V3(x1, y1, z), new V3(x0, y1, z)], z, 0, 0, shader);

    public void Quad(double x0, double y0, double x1, double y1, double z, Rgb color) => Quad(x0, y0, x1, y1, z, _ => color);

    /// <summary>A plain box of one colour, lit from the left.</summary>
    public void Box(double x0, double y0, double z0, double x1, double y1, double z1, Rgb color)
    {
        LeftFace(y1, [(x0, z0), (x1, z0), (x1, z1), (x0, z1)], _ => color);
        RightFace(x1, [(y0, z0), (y1, z0), (y1, z1), (y0, z1)], _ => color.Darker(0.28));
        Quad(x0, y0, x1, y1, z1, color.Lighter(0.22));
    }

    public void Line(double x0, double y0, double z0, double x1, double y1, double z1, Rgb color) =>
        Canvas.Line(Iso.Project(x0, y0, z0), Iso.Project(x1, y1, z1), color);

    /// <summary>A one or two pixel upright post standing at a ground point.</summary>
    public void Post(double gx, double gy, int z0, int z1, Rgb color, int width = 1)
    {
        Pt p = Iso.Project(gx, gy, 0);
        int px = (int)Math.Floor(p.X - (width / 2.0) + 0.5);
        int py = (int)Math.Floor(p.Y);
        for (int z = z0; z < z1; z++)
        {
            for (int i = 0; i < width; i++)
            {
                Canvas.Set(px + i, py - z - 1, i == 0 ? color : color.Darker(0.3));
            }
        }
    }

    /// <summary>Paints a single pixel offset from the screen position of a world point.</summary>
    public void Dot(double gx, double gy, double z, int dx, int dy, Rgb color)
    {
        Pt p = Iso.Project(gx, gy, z);
        Canvas.Set((int)Math.Floor(p.X) + dx, (int)Math.Floor(p.Y) + dy, color);
    }

    /// <summary>A flat ellipse or ring lying on a horizontal plane; radius is in screen pixels horizontally.</summary>
    public void Disc(double gx, double gy, double z, double rx, Func<int, int, double, Rgb?> shader)
    {
        Pt c = Iso.Project(gx, gy, z);
        double ry = rx / 2.0;
        for (int y = (int)Math.Floor(c.Y - ry); y <= (int)Math.Ceiling(c.Y + ry); y++)
        {
            for (int x = (int)Math.Floor(c.X - rx); x <= (int)Math.Ceiling(c.X + rx); x++)
            {
                double dx = (x + 0.5 - c.X) / rx;
                double dy = (y + 0.5 - c.Y) / ry;
                double r = Math.Sqrt((dx * dx) + (dy * dy));
                if (r <= 1.0 && shader(x, y, r) is Rgb color)
                {
                    Canvas.Set(x, y, color);
                }
            }
        }
    }

    /// <summary>Vertical cylinder standing on a world point; the cap is the top ellipse.</summary>
    public void Cylinder(double gx, double gy, double rx, double z0, double z1, Func<CylHit, Rgb?> side, Func<CylHit, Rgb?>? cap)
    {
        Pt c = Iso.Project(gx, gy, 0);
        double cx = c.X;
        double yBase = c.Y;
        double ry = rx / 2.0;
        for (int x = (int)Math.Floor(cx - rx); x <= (int)Math.Ceiling(cx + rx); x++)
        {
            double t = (x + 0.5 - cx) / rx;
            if (Math.Abs(t) > 1.0)
            {
                continue;
            }

            double s = Math.Sqrt(1.0 - (t * t));
            double yBottom = yBase - z0 + (ry * s);
            double yTopFront = yBase - z1 + (ry * s);
            double yTopBack = yBase - z1 - (ry * s);
            double arc = Math.Asin(t) * rx;
            for (int y = (int)Math.Floor(yTopBack); y <= (int)Math.Ceiling(yBottom); y++)
            {
                double py = y + 0.5;
                if (py < yTopBack || py >= yBottom)
                {
                    continue;
                }

                Rgb? color = py < yTopFront
                    ? cap?.Invoke(new CylHit(x, y, t, arc, z1))
                    : side(new CylHit(x, y, t, arc, yBase + (ry * s) - py));
                if (color is Rgb c2)
                {
                    Canvas.Set(x, y, c2);
                }
            }
        }
    }

    /// <summary>A plain upright drum of one colour, shaded round.</summary>
    public void Drum(double gx, double gy, double rx, double z0, double z1, Rgb color, Rgb? top = null) =>
        Cylinder(gx, gy, rx, z0, z1, h => h.Sin < -0.35 ? color.Lighter(0.18) : h.Sin > 0.4 ? color.Darker(0.32) : color, _ => top ?? color.Lighter(0.28));

    /// <summary>A pointed cone, used for spires and conical roofs.</summary>
    public void Cone(double gx, double gy, double rx, double z0, double height, Rgb[] ramp, int rowH = 4)
    {
        Pt c = Iso.Project(gx, gy, z0);
        double ry = rx / 2.0;
        for (int y = (int)Math.Floor(c.Y - height); y <= (int)Math.Ceiling(c.Y + ry); y++)
        {
            for (int x = (int)Math.Floor(c.X - rx); x <= (int)Math.Ceiling(c.X + rx); x++)
            {
                double dx = x + 0.5 - c.X;
                double py = y + 0.5;
                double a = Math.Abs(dx) / rx;
                if (a > 1.0)
                {
                    continue;
                }

                double top = c.Y - (height * (1.0 - a));
                double bottom = c.Y + (ry * Math.Sqrt(1.0 - (a * a)));
                if (py < top || py >= bottom)
                {
                    continue;
                }

                double up = c.Y - py;
                double radius = Math.Max(rx * (1.0 - (Math.Max(up, 0) / height)), 0.6);
                double sin = Math.Clamp(dx / radius, -1, 1);
                double idx = 2.9 - (sin * 1.5) - (((int)Math.Floor(up + (sin * sin * 3) + 200) % rowH) == 0 ? 0.9 : 0);
                Canvas.Set(x, y, Dither.Pick(ramp, idx, x, y));
            }
        }
    }
}

/// <summary>Pixel art drawn straight onto a wall: u counts pixels from the left end of the wall, v pixels up from the ground.</summary>
sealed class Face(Scene scene, Side side, double plane, double from, double to)
{
    public int Length { get; } = (int)Math.Round((to - from) * 16);

    public Side Side => side;

    /// <summary>A small eye drawn flat on the ground, centred on a screen pixel.</summary>
    public static void EyeOnGround(Canvas canvas, int cx, int cy, int rx, int ry, Rgb color) =>
        Deco.EyeShape(rx, ry, color, color.Darker(0.5), color, Pal.Black, (i, j, c) =>
        {
            if (c != color.Darker(0.5))
            {
                canvas.Set(cx + i, cy - j, c);
            }
        });

    public double Shade => side == Side.Left ? 0 : -1.25;

    /// <summary>The column of a world coordinate along the wall.</summary>
    public int U(double along) => side == Side.Left ? (int)Math.Round((along - from) * 16) : (int)Math.Round((to - along) * 16);

    public int ScreenX(int u) => (int)Math.Round(scene.Iso.Ox + (16.0 * (side == Side.Left ? from - plane : plane - to))) + u;

    public int ScreenY(int u, int v)
    {
        int x = ScreenX(u);
        double along = side == Side.Left ? ((x + 0.5 - scene.Iso.Ox) / 16.0) + plane : plane - ((x + 0.5 - scene.Iso.Ox) / 16.0);
        double ground = scene.Iso.Oy + (8.0 * (along + plane));
        return (int)Math.Floor(ground - 0.5) - v;
    }

    /// <summary>How far to lift column u so that it lies level with column <paramref name="level"/>.</summary>
    public int Rise(int u, int level) => ScreenY(u, 0) - ScreenY(level, 0);

    public Rgb Tone(Rgb color) => side == Side.Right && !color.Reserved ? color.Darker(0.24) : color;

    /// <summary>Paints exactly this colour, without the shading of the wall's side.</summary>
    public void Raw(int u, int v, Rgb color)
    {
        if (u >= 0 && u < Length)
        {
            scene.Canvas.Set(ScreenX(u), ScreenY(u, v), color);
        }
    }

    public void Set(int u, int v, Rgb color) => Raw(u, v, Tone(color));

    public void Fill(int u, int v, int w, int h, Func<int, int, Rgb?> paint)
    {
        for (int i = 0; i < w; i++)
        {
            for (int j = 0; j < h; j++)
            {
                if (paint(i, j) is Rgb color)
                {
                    Set(u + i, v + j, color);
                }
            }
        }
    }

    public void Rect(int u, int v, int w, int h, Rgb color) => Fill(u, v, w, h, (_, _) => color);

    public void Wall(int v0, int v1, Material material)
    {
        for (int u = 0; u < Length; u++)
        {
            for (int v = v0; v < v1; v++)
            {
                Raw(u, v, material(Shade, u, v, ScreenX(u), ScreenY(u, v)));
            }
        }
    }

    public void Part(int u, int v, int w, int h, Material material)
    {
        for (int i = u; i < u + w; i++)
        {
            for (int j = v; j < v + h; j++)
            {
                if (i >= 0 && i < Length)
                {
                    Raw(i, j, material(Shade, i, j, ScreenX(i), ScreenY(i, j)));
                }
            }
        }
    }

    /// <summary>Darkens what is already drawn, for the shadow under eaves and slabs.</summary>
    public void Shadow(int u, int v, int w, int h, double amount = 0.3)
    {
        for (int i = Math.Max(u, 0); i < Math.Min(u + w, Length); i++)
        {
            for (int j = v; j < v + h; j++)
            {
                int x = ScreenX(i);
                int y = ScreenY(i, j);
                if (scene.Canvas.IsOpaque(x, y) && !scene.Canvas.Get(x, y).Reserved)
                {
                    scene.Canvas.Set(x, y, scene.Canvas.Get(x, y).Darker(amount));
                }
            }
        }
    }
}

static class Font
{
    private static readonly Dictionary<char, string> Glyphs = new()
    {
        ['A'] = ".#.|#.#|###|#.#|#.#",
        ['B'] = "##.|#.#|##.|#.#|##.",
        ['C'] = ".##|#..|#..|#..|.##",
        ['D'] = "##.|#.#|#.#|#.#|##.",
        ['E'] = "###|#..|##.|#..|###",
        ['F'] = "###|#..|##.|#..|#..",
        ['G'] = ".##|#..|#.#|#.#|.##",
        ['H'] = "#.#|#.#|###|#.#|#.#",
        ['I'] = "###|.#.|.#.|.#.|###",
        ['J'] = "..#|..#|..#|#.#|.#.",
        ['K'] = "#.#|#.#|##.|#.#|#.#",
        ['L'] = "#..|#..|#..|#..|###",
        ['M'] = "#...#|##.##|#.#.#|#...#|#...#",
        ['N'] = "#...#|##..#|#.#.#|#..##|#...#",
        ['O'] = ".#.|#.#|#.#|#.#|.#.",
        ['P'] = "###|#.#|###|#..|#..",
        ['Q'] = ".#.|#.#|#.#|##.|.##",
        ['R'] = "###|#.#|##.|#.#|#.#",
        ['S'] = ".##|#..|.#.|..#|##.",
        ['T'] = "###|.#.|.#.|.#.|.#.",
        ['U'] = "#.#|#.#|#.#|#.#|###",
        ['V'] = "#.#|#.#|#.#|#.#|.#.",
        ['W'] = "#...#|#...#|#.#.#|#.#.#|.#.#.",
        ['X'] = "#.#|#.#|.#.|#.#|#.#",
        ['Y'] = "#.#|#.#|.#.|.#.|.#.",
        ['Z'] = "###|..#|.#.|#..|###",
        ['0'] = "###|#.#|#.#|#.#|###",
        ['1'] = ".#.|##.|.#.|.#.|###",
        ['2'] = "##.|..#|.#.|#..|###",
        ['3'] = "##.|..#|.#.|..#|##.",
        ['4'] = "#.#|#.#|###|..#|..#",
        ['5'] = "###|#..|##.|..#|##.",
        ['6'] = ".##|#..|###|#.#|###",
        ['7'] = "###|..#|.#.|.#.|.#.",
        ['8'] = "###|#.#|###|#.#|###",
        ['9'] = "###|#.#|###|..#|##.",
        ['$'] = "..#..|.####|#.#..|.###.|..#.#|####.|..#..",
        ['&'] = ".#.|#.#|.#.|#.#|.##",
        ['.'] = ".|.|.|.|#",
        ['!'] = "#|#|#|.|#",
        ['?'] = "##.|..#|.#.|...|.#.",
        ['-'] = "..|..|##|..|..",
        ['\''] = "#|#|.|.|.",
        [' '] = "..|..|..|..|..",
    };

    public static int Width(string text, int scale = 1) => (text.Sum(c => Glyphs[c].IndexOf('|') + 1) - 1) * scale;

    /// <summary>Calls <paramref name="plot"/> with (middle column of the letter, column, row from the top) for every pixel of the text.</summary>
    public static void Each(string text, int scale, Action<int, int, int> plot)
    {
        int column = 0;
        foreach (char c in text)
        {
            string[] rows = Glyphs[c].Split('|');
            // A glyph taller than the others (the dollar sign's bar) sticks out equally above and below them.
            int raised = (rows.Length - 5) / 2;
            for (int r = 0; r < rows.Length; r++)
            {
                for (int i = 0; i < rows[r].Length; i++)
                {
                    if (rows[r][i] != '#')
                    {
                        continue;
                    }

                    for (int a = 0; a < scale; a++)
                    {
                        for (int b = 0; b < scale; b++)
                        {
                            plot(column + (rows[0].Length * scale / 2), column + (i * scale) + a, ((r - raised) * scale) + b);
                        }
                    }
                }
            }

            column += (rows[0].Length + 1) * scale;
        }
    }
}

/// <summary>Windows, doors, signs and other things that hang on walls.</summary>
static class Deco
{
    public static void Window(this Face f, int u, int v, int w, int h, Rgb frame, bool cross = true, Rgb? sill = null, Rgb? shutter = null)
    {
        f.Rect(u - 1, v - 1, w + 2, h + 2, frame);
        f.Rect(u, v, w, h, Pal.Window);
        if (cross)
        {
            f.Rect(u + (w / 2), v, 1, h, frame);
            if (h >= 8)
            {
                f.Rect(u, v + (h / 2), w, 1, frame);
            }
        }

        f.Rect(u - 2, v - 2, w + 4, 1, sill ?? frame.Darker(0.15));
        if (shutter is Rgb s)
        {
            f.Fill(u - 5, v - 1, 4, h + 2, (i, j) => j % 3 == 0 || i == 0 ? s.Darker(0.3) : s);
            f.Fill(u + w + 1, v - 1, 4, h + 2, (i, j) => j % 3 == 0 || i == 3 ? s.Darker(0.3) : s);
        }
    }

    /// <summary>A window with a rounded head.</summary>
    public static void Arch(this Face f, int u, int v, int w, int h, Rgb frame, Rgb? glass = null, bool mullion = true)
    {
        double half = w / 2.0;
        bool Inside(int i, int j, double pad)
        {
            double dx = Math.Abs(i + 0.5 - half);
            double centre = h - half;
            if (j + 0.5 < centre)
            {
                return dx <= half + pad && j >= -pad;
            }

            double dz = j + 0.5 - centre;
            return (dx * dx) + (dz * dz) <= (half + pad) * (half + pad);
        }

        for (int i = -2; i < w + 2; i++)
        {
            for (int j = -1; j < h + 3; j++)
            {
                if (Inside(i, j, 0))
                {
                    bool bar = mullion && (i == w / 2 || (j == h - (int)half - 1));
                    f.Set(u + i, v + j, bar ? frame : glass ?? Pal.Window);
                }
                else if (Inside(i, j, 1.4))
                {
                    f.Set(u + i, v + j, frame);
                }
            }
        }

        f.Rect(u - 2, v - 2, w + 4, 1, frame.Darker(0.15));
    }

    public static void Door(this Face f, int uc, Rgb color, Rgb frame, int w = 10, int h = 16, bool glass = false, bool twin = false, int sill = 0)
    {
        int u = uc - (w / 2);
        f.Rect(u - 1, sill, w + 2, h + 1, frame);
        f.Rect(u, sill, w, h, color);
        f.Rect(u, sill + h - 1, w, 1, color.Darker(0.35));
        int leaves = twin ? 2 : 1;
        int leaf = w / leaves;
        for (int n = 0; n < leaves; n++)
        {
            int left = u + (n * leaf);
            if (glass)
            {
                f.Rect(left + 1, sill + 5, leaf - 2, h - 7, Pal.Window);
            }
            else
            {
                f.Rect(left + 2, sill + 2, leaf - 4, 4, color.Darker(0.22));
                f.Rect(left + 2, sill + 8, leaf - 4, h - 11, color.Darker(0.22));
            }

            if (twin)
            {
                f.Rect(left, sill, 1, h, color.Darker(0.4));
            }
        }

        if (twin)
        {
            f.Set(uc - 2, sill + 7, Pal.Gold);
            f.Set(uc + 1, sill + 7, Pal.Gold);
        }
        else
        {
            f.Set(u + w - 2, sill + 7, Pal.Gold);
        }
    }

    /// <summary>A big shop window split by thin frames, with a kick plate and a couple of glints.</summary>
    public static void Shopfront(this Face f, int u, int v, int w, int h, Rgb frame, int pane = 14)
    {
        f.Rect(u - 1, v - 1, w + 2, h + 2, frame);
        f.Rect(u, v, w, h, Pal.Window);
        int panes = Math.Max(1, (int)Math.Round(w / (double)pane));
        for (int n = 1; n < panes; n++)
        {
            f.Rect(u + (n * w / panes), v, 1, h, frame);
        }

        f.Rect(u, v + h - 4, w, 1, frame);
        for (int n = 0; n < panes; n += 2)
        {
            int left = u + (n * w / panes) + 2;
            for (int k = 0; k < Math.Min(5, h - 6); k++)
            {
                f.Set(left + k, v + h - 11 + k, Pal.Reflect);
            }
        }

        f.Rect(u - 1, v - 2, w + 2, 1, frame.Darker(0.3));
    }

    public static void Text(this Face f, int u, int vTop, string text, Rgb ink, int scale = 1) =>
        f.Letters(u, vTop, text, f.Tone(ink), scale);

    // Shearing letters a few pixels wide along the wall garbles them, so each stands upright and only the baseline steps.
    private static void Letters(this Face f, int u, int vTop, string text, Rgb ink, int scale) =>
        Font.Each(text, scale, (middle, i, j) => f.Raw(u + i, vTop - j + f.Rise(u + i, u + middle), ink));

    public static void TextCentred(this Face f, int uc, int vTop, string text, Rgb ink, int scale = 1) =>
        f.Text(uc - (Font.Width(text, scale) / 2), vTop, text, ink, scale);

    /// <summary>A painted board with lettering. <paramref name="v"/> is the bottom row of the board.</summary>
    public static void Sign(this Face f, int uc, int v, string text, Rgb board, Rgb ink, int scale = 1, Rgb? border = null)
    {
        int w = Font.Width(text, scale) + 6;
        int h = (5 * scale) + 4;
        int u = uc - (w / 2);
        f.Rect(u - 1, v - 1, w + 2, h + 2, border ?? board.Darker(0.4));
        f.Rect(u, v, w, h, board);
        f.Text(u + 3, v + h - 3, text, ink, scale);
    }

    /// <summary>A shop sign lit from within: pale board, letters in the colour the night shader sets alight.</summary>
    public static void LitSign(this Face f, int uc, int v, string text, Rgb board, int scale = 1, Rgb? border = null) =>
        f.Sign(uc, v, text, board, Pal.Glow, scale, border);

    /// <summary>Neon tubing: coloured letters, each shadowed by a core that lights up at night.</summary>
    public static void Neon(this Face f, int uc, int vTop, string text, Rgb tube, int scale = 1)
    {
        int u = uc - (Font.Width(text, scale) / 2);
        f.Letters(u + 1, vTop - 1, text, Pal.Glow, scale);
        f.Letters(u, vTop, text, tube, scale);
    }

    /// <summary>The red eye of the cult, almond shaped.</summary>
    public static void Eye(this Face f, int uc, int vc, int rx, int ry, Rgb lid, Rgb white, Rgb iris, Rgb pupil)
    {
        EyeShape(rx, ry, lid, white, iris, pupil, (i, j, color) => f.Set(uc + i, vc + j, color));
    }

    /// <summary>The cult's symbol, sized to the room an eye of these radii would take.</summary>
    public static void Sigil(this Face f, int uc, int vc, int rx, int ry, Rgb lid, Rgb white, Rgb iris, Rgb pupil)
    {
        if (Symbols.Current == "Eye")
        {
            f.Eye(uc, vc, rx, ry, lid, white, iris, pupil);
            return;
        }

        bool large = Math.Min((2 * rx) + 1, (2 * ry) + 5) >= 13;
        Symbols.Plot(large, ry >= 10 ? 2 : 1, (i, j, color) => f.Set(uc + i, vc + j, color));
    }

    public static void EyeShape(int rx, int ry, Rgb lid, Rgb white, Rgb iris, Rgb pupil, Action<int, int, Rgb> plot)
    {
        bool Almond(int i, int j) => Math.Abs(i) <= rx && Math.Abs(j) <= (ry * (1.0 - Math.Pow(i / (rx + 0.5), 2))) + 0.35;
        for (int i = -rx - 1; i <= rx + 1; i++)
        {
            for (int j = -ry - 1; j <= ry + 1; j++)
            {
                if (!Almond(i, j))
                {
                    continue;
                }

                bool edge = !Almond(i - 1, j) || !Almond(i + 1, j) || !Almond(i, j - 1) || !Almond(i, j + 1);
                double r = Math.Sqrt((i * i) + (j * j));
                Rgb color = edge ? lid : r <= ry * 0.85 ? iris : white;
                if (!edge && Math.Abs(i) <= (rx >= 12 ? 1 : 0) && Math.Abs(j) <= ry * 0.55)
                {
                    color = pupil;
                }

                plot(i, j, color);
            }
        }
    }

    /// <summary>A hanging banner with a swallow tail and the eye on it.</summary>
    public static void Banner(this Face f, int uc, int top, int w, int h, Rgb cloth, bool eye = true)
    {
        int u = uc - (w / 2);
        f.Rect(u - 1, top, w + 2, 1, Pal.CultGold);
        f.Fill(u, top - h, w, h, (i, j) =>
        {
            if (j < Math.Min(i, w - 1 - i) is false && j < (w / 2) - Math.Min(i, w - 1 - i))
            {
                return null;
            }

            return i == 0 || i == w - 1 ? Pal.CultGold.Darker(0.25) : i % 4 == 2 ? cloth.Darker(0.18) : cloth;
        });
        if (eye)
        {
            f.Sigil(uc, top - (h / 2) + 1, (w / 2) - 1, Math.Max(2, (w / 4) + 0), Pal.Black, Pal.White, Pal.Crimson[3], Pal.Black);
        }
    }

    /// <summary>A striped awning over the front (+Y) wall at world y = <paramref name="y1"/>.</summary>
    public static void Awning(this Scene s, double x0, double x1, double y1, double depth, int zTop, int drop, Rgb a, Rgb b, int stripe = 4)
    {
        double k = drop / depth;
        s.Slope([new V3(x0, y1, zTop), new V3(x1, y1, zTop), new V3(x1, y1 + depth, zTop - drop), new V3(x0, y1 + depth, zTop - drop)], zTop + (k * y1), 0, -k, hit =>
        {
            Rgb color = ((int)Math.Floor((hit.U + 1600) / stripe) & 1) == 0 ? a : b;
            return hit.Gy - y1 < depth * 0.25 ? color.Darker(0.12) : color;
        });
        s.LeftFace(y1 + depth, [(x0, zTop - drop - 3), (x1, zTop - drop - 3), (x1, zTop - drop), (x0, zTop - drop)], hit =>
        {
            Rgb color = ((int)Math.Floor((hit.U + 1600) / stripe) & 1) == 0 ? a : b;
            return hit.Z < zTop - drop - 2 && ((int)Math.Floor(hit.U + 1600) % stripe) is 0 ? null : color.Darker(0.25);
        });
        s.RightFace(x1, [(y1, zTop - 3), (y1 + depth, zTop - drop - 3), (y1 + depth, zTop - drop), (y1, zTop)], _ => a.Darker(0.38));
    }
}

/// <summary>Walls and roofs.</summary>
static class Build
{
    /// <summary>Draws the two visible walls of a block and returns them to be decorated: the front (+Y) and the side (+X).</summary>
    public static (Face Front, Face Side) Block(this Scene s, double x0, double y0, double x1, double y1, int z0, int z1, Material material)
    {
        Face front = new(s, Side.Left, y1, x0, x1);
        Face side = new(s, Side.Right, x1, y0, y1);
        front.Wall(z0, z1, material);
        side.Wall(z0, z1, material);
        for (int v = z0; v < z1; v++)
        {
            side.Raw(0, v, material(0.1, 1, v, side.ScreenX(0), side.ScreenY(0, v)));
        }

        return (front, side);
    }

    public static Face Front(this Scene s, double y, double x0, double x1) => new(s, Side.Left, y, x0, x1);

    public static Face SideFace(this Scene s, double x, double y0, double y1) => new(s, Side.Right, x, y0, y1);

    private static Shader Shingles(Rgb[] ramp, double light, Func<Hit, double> row, Func<Hit, double> col, int seed) => hit =>
    {
        double rowAt = row(hit) + 400;
        int r = (int)Math.Floor(rowAt);
        double f = rowAt - r;
        double c = col(hit) + 400 + ((r & 1) * 0.5);
        int ci = (int)Math.Floor(c);
        double idx = light + ((Dither.Hash01(ci, r, seed) - 0.5) * 0.8);
        if (f < 0.3)
        {
            idx -= 0.95;
        }
        else if (c - ci < 0.16)
        {
            idx -= 0.6;
        }
        else if (f > 0.78)
        {
            idx += 0.45;
        }

        return Dither.Pick(ramp, idx, hit.X, hit.Y);
    };

    /// <summary>A gable roof with its ridge along the X axis; the gable end shows on the +X side.</summary>
    public static void GableX(this Scene s, double x0, double y0, double x1, double y1, int h, int rise, double over, Rgb[] roof, Material gable, Action? behindFront = null)
    {
        double ym = (y0 + y1) / 2;
        double k = rise / (ym - y0);
        double eave = h - (k * over);
        s.Slope([new V3(x0 - over, y0 - over, eave), new V3(x1 + over, y0 - over, eave), new V3(x1 + over, ym, h + rise), new V3(x0 - over, ym, h + rise)], h - (k * y0), 0, k, Shingles(roof, 1.9, t => (ym - t.Gy) * 4.4, t => t.Gx * 3.2, 21));
        s.RightFace(x1, [(y0, h), (y1, h), (ym, h + rise)], hit => gable(-1.25, (int)Math.Floor(hit.U) + 2000, (int)Math.Floor(hit.Z), hit.X, hit.Y));
        behindFront?.Invoke();
        s.Slope([new V3(x0 - over, ym, h + rise), new V3(x1 + over, ym, h + rise), new V3(x1 + over, y1 + over, eave), new V3(x0 - over, y1 + over, eave)], h + (k * y1), 0, -k, Shingles(roof, 3.4, t => (t.Gy - ym) * 4.4, t => t.Gx * 3.2, 22));
        s.Line(x0 - over, ym, h + rise, x1 + over, ym, h + rise, roof[^1]);
        s.Line(x1 + over, y0 - over, eave, x1 + over, ym, h + rise, Pal.White.Darker(0.28));
        s.Line(x1 + over, ym, h + rise, x1 + over, y1 + over, eave, Pal.White.Darker(0.12));
        s.Line(x0 - over, y1 + over, eave, x1 + over, y1 + over, eave, roof[0]);
        s.Front(y1, x0, x1).Shadow(0, (int)eave - 4, (int)((x1 - x0) * 16), 3);
    }

    /// <summary>A gable roof with its ridge along the Y axis; the gable end shows on the +Y side.</summary>
    public static void GableY(this Scene s, double x0, double y0, double x1, double y1, int h, int rise, double over, Rgb[] roof, Material gable)
    {
        double xm = (x0 + x1) / 2;
        double k = rise / (xm - x0);
        double eave = h - (k * over);
        s.Slope([new V3(x0 - over, y0 - over, eave), new V3(xm, y0 - over, h + rise), new V3(xm, y1 + over, h + rise), new V3(x0 - over, y1 + over, eave)], h - (k * x0), k, 0, Shingles(roof, 3.6, t => (xm - t.Gx) * 4.4, t => t.Gy * 3.2, 23));
        s.LeftFace(y1, [(x0, h), (x1, h), (xm, h + rise)], hit => gable(0, (int)Math.Floor(hit.U), (int)Math.Floor(hit.Z), hit.X, hit.Y));
        s.Slope([new V3(xm, y0 - over, h + rise), new V3(x1 + over, y0 - over, eave), new V3(x1 + over, y1 + over, eave), new V3(xm, y1 + over, h + rise)], h + (k * x1), -k, 0, Shingles(roof, 2.4, t => (t.Gx - xm) * 4.4, t => t.Gy * 3.2, 24));
        s.Line(xm, y0 - over, h + rise, xm, y1 + over, h + rise, roof[^1]);
        s.Line(x0 - over, y1 + over, eave, xm, y1 + over, h + rise, Pal.White.Darker(0.08));
        s.Line(xm, y1 + over, h + rise, x1 + over, y1 + over, eave, Pal.White.Darker(0.3));
        s.Line(x1 + over, y0 - over, eave, x1 + over, y1 + over, eave, roof[0]);
        s.SideFace(x1, y0, y1).Shadow(0, (int)eave - 4, (int)((y1 - y0) * 16), 3);
    }

    /// <summary>A hipped roof: four slopes meeting in a short ridge along X (or a point).</summary>
    public static void Hip(this Scene s, double x0, double y0, double x1, double y1, int h, int rise, double over, Rgb[] roof)
    {
        double ax = x0 - over;
        double ay = y0 - over;
        double bx = x1 + over;
        double by = y1 + over;
        double run = (by - ay) / 2;
        double ym = (ay + by) / 2;
        double left = Math.Min(ax + run, (ax + bx) / 2);
        double right = Math.Max(bx - run, (ax + bx) / 2);
        double k = rise / run;
        int top = h + rise;
        s.Slope([new V3(ax, ay, h), new V3(bx, ay, h), new V3(right, ym, top), new V3(left, ym, top)], h - (k * ay), 0, k, Shingles(roof, 2.1, t => (ym - t.Gy) * 4.4, t => t.Gx * 3.2, 25));
        double kx = rise / (left - ax);
        s.Slope([new V3(ax, ay, h), new V3(left, ym, top), new V3(ax, by, h)], h - (kx * ax), kx, 0, Shingles(roof, 3.9, t => (left - t.Gx) * 4.4, t => t.Gy * 3.2, 26));
        s.Slope([new V3(bx, ay, h), new V3(bx, by, h), new V3(right, ym, top)], h + (kx * bx), -kx, 0, Shingles(roof, 2.3, t => (t.Gx - right) * 4.4, t => t.Gy * 3.2, 27));
        s.Slope([new V3(left, ym, top), new V3(right, ym, top), new V3(bx, by, h), new V3(ax, by, h)], h + (k * by), 0, -k, Shingles(roof, 3.3, t => (t.Gy - ym) * 4.4, t => t.Gx * 3.2, 28));
        s.Line(left, ym, top, right, ym, top, roof[^1]);
        s.Line(right, ym, top, bx, by, h, roof[^2]);
        s.Line(left, ym, top, ax, by, h, roof[^1]);
        s.Line(ax, by, h, bx, by, h, roof[0]);
        s.Line(bx, ay, h, bx, by, h, roof[0]);
        s.Front(y1, x0, x1).Shadow(0, h - 4, (int)((x1 - x0) * 16), 4);
        s.SideFace(x1, y0, y1).Shadow(0, h - 4, (int)((y1 - y0) * 16), 4);
    }

    /// <summary>
    /// A flat roof inside a parapet, on walls already drawn up to h + p. What stands on the roof is painted by
    /// <paramref name="items"/> before the near side of the parapet, which hides its foot.
    /// </summary>
    public static void FlatRoof(this Scene s, double x0, double y0, double x1, double y1, int h, int p, Material wall, Rgb cap, Rgb[] surface, Action? items = null)
    {
        const double t = 0.25;
        s.Quad(x0, y0, x1, y1, h, hit => Dither.Pick(surface, 2.1 + ((Dither.Hash01(hit.X, hit.Y, 31) - 0.5) * 1.1) + ((Dither.Hash01((int)(hit.U / 24), (int)(hit.V / 24), 32) - 0.5) * 0.6), hit.X, hit.Y));
        s.LeftFace(y0 + t, [(x0, h), (x1, h), (x1, h + p), (x0, h + p)], hit => wall(-1.7, (int)hit.U, (int)hit.Z, hit.X, hit.Y));
        s.RightFace(x0 + t, [(y0, h), (y1, h), (y1, h + p), (y0, h + p)], hit => wall(-0.7, (int)hit.U + 3000, (int)hit.Z, hit.X, hit.Y));
        s.Quad(x0 + t, y0 + t, x1, y0 + 0.75, h, hit => Dither.Pick(surface, 1.0, hit.X, hit.Y));
        s.Quad(x0, y0, x1, y0 + t, h + p, cap.Darker(0.1));
        s.Quad(x0, y0, x0 + t, y1, h + p, cap);
        items?.Invoke();
        Face front = new(s, Side.Left, y1, x0, x1);
        Face side = new(s, Side.Right, x1, y0, y1);
        front.Wall(h, h + p, wall);
        side.Wall(h, h + p, wall);
        s.Quad(x0, y1 - t, x1, y1, h + p, cap.Lighter(0.1));
        s.Quad(x1 - t, y0, x1, y1, h + p, cap.Darker(0.05));
        front.Rect(0, h + p - 2, front.Length, 2, cap);
        side.Rect(0, h + p - 2, side.Length, 2, cap);
        front.Shadow(0, h + p - 4, front.Length, 2, 0.22);
        side.Shadow(0, h + p - 4, side.Length, 2, 0.22);
    }

    /// <summary>A rooftop air conditioner with a fan grille.</summary>
    public static void AcUnit(this Scene s, double x, double y, int z, double w = 1.25, double d = 1.0, int height = 8)
    {
        s.Quad(x + 0.2, y + 0.2, x + w + 0.45, y + d + 0.2, z, Pal.Asphalt[0]);
        s.Box(x, y, z, x + w, y + d, z + height, Pal.Metal[3]);
        s.Front(y + d, x, x + w).Fill(2, z + 2, (int)(w * 16) - 4, height - 4, (i, j) => j % 2 == 0 ? Pal.Metal[1] : null);
        s.Disc(x + (w / 2), y + (d / 2), z + height, w * 7, (px, py, r) => r > 0.75 ? Pal.Metal[2] : r < 0.25 ? Pal.Metal[4] : Pal.Metal[0]);
    }

    public static void VentPipe(this Scene s, double x, double y, int z, int height = 8)
    {
        s.Drum(x, y, 2.6, z, z + height, Pal.Metal[2]);
        s.Drum(x, y, 4.0, z + height, z + height + 2, Pal.Metal[3]);
    }

    public static void Skylight(this Scene s, double x, double y, int z, double w, double d)
    {
        s.Box(x, y, z, x + w, y + d, z + 3, Pal.Metal[3]);
        s.Quad(x + 0.15, y + 0.15, x + w - 0.15, y + d - 0.15, z + 3, hit => ((int)Math.Floor(hit.U) % 8) == 0 ? Pal.Metal[4] : Pal.Window);
    }

    public static void StairHut(this Scene s, double x, double y, int z, Material wall, Rgb[] surface)
    {
        (Face front, Face side) = s.Block(x, y, x + 1.75, y + 1.5, z, z + 17, wall);
        front.Rect(8, z, 9, 13, Pal.Metal[1]);
        front.Set(15, z + 6, Pal.Metal[5]);
        side.Rect(6, z + 8, 8, 5, Pal.Window);
        s.Quad(x, y, x + 1.75, y + 1.5, z + 17, hit => Dither.Pick(surface, 3.2, hit.X, hit.Y));
        s.Line(x, y + 1.5, z + 17, x + 1.75, y + 1.5, z + 17, Pal.Concrete[5]);
        s.Line(x + 1.75, y, z + 17, x + 1.75, y + 1.5, z + 17, Pal.Concrete[4]);
    }

    /// <summary>A brick chimney whose foot follows a roof slope.</summary>
    public static void Chimney(this Scene s, double x, double y, int z0, int z1, Rgb[]? ramp = null)
    {
        Material brick = Mats.Brick(ramp ?? Pal.Brick, 41);
        s.Block(x, y, x + 0.5, y + 0.5, z0, z1, brick);
        s.Box(x - 0.0625, y - 0.0625, z1, x + 0.5625, y + 0.5625, z1 + 2, Pal.Concrete[3]);
        s.Quad(x + 0.125, y + 0.125, x + 0.375, y + 0.375, z1 + 2, Pal.Black);
    }
}

/// <summary>Trees, bushes and flowers: natural things, drawn without outline.</summary>
static class Nature
{
    public static readonly Rgb[] Oak = [Rgb.Hex(0x2C4A33), Rgb.Hex(0x3C6140), Rgb.Hex(0x55803F), Rgb.Hex(0x7E9F4F)];
    public static readonly Rgb[] Light = [Rgb.Hex(0x36552F), Rgb.Hex(0x4B7034), Rgb.Hex(0x6B8C3A), Rgb.Hex(0x9AAE55)];
    public static readonly Rgb[] Birch = [Rgb.Hex(0x4A6E3C), Rgb.Hex(0x6A8F48), Rgb.Hex(0x9AB45A), Rgb.Hex(0xC4D27C)];
    public static readonly Rgb[] Autumn = [Rgb.Hex(0x70402A), Rgb.Hex(0x96592C), Rgb.Hex(0xBA7C3A), Rgb.Hex(0xD6A458)];
    public static readonly Rgb[] Pine = [Rgb.Hex(0x1F3A2C), Rgb.Hex(0x2C4D38), Rgb.Hex(0x3B6144), Rgb.Hex(0x52794F)];
    public static readonly Rgb[] Dry = [Rgb.Hex(0x5A5434), Rgb.Hex(0x776C3E), Rgb.Hex(0x948650), Rgb.Hex(0xAEA066)];

    /// <summary>Clumps of leaves lit from the upper left; blobs are (x, height, radius x, radius y) from the foot.</summary>
    public static void Blobs(Canvas c, int cx, int foot, (double X, double Up, double Rx, double Ry)[] blobs, Rgb[] palette, int seed)
    {
        double lowest = blobs.Min(b => b.Up - b.Ry);
        double highest = blobs.Max(b => b.Up + b.Ry);
        double middle = (lowest + highest) / 2;
        double radius = Math.Max(4, (highest - lowest) / 2);
        for (int up = (int)Math.Floor(lowest); up <= (int)Math.Ceiling(highest); up++)
        {
            for (int dx = -20; dx <= 20; dx++)
            {
                double best = double.NegativeInfinity;
                foreach ((double x, double bu, double rx, double ry) in blobs)
                {
                    double u = (dx + 0.5 - x) / rx;
                    double v = (up + 0.5 - bu) / ry;
                    if ((u * u) + (v * v) <= 1)
                    {
                        best = Math.Max(best, (-u * 0.45) + (v * 0.55));
                    }
                }

                if (double.IsNegativeInfinity(best))
                {
                    continue;
                }

                double value = best - ((dx + 0.5) / radius * 0.22) + ((up + 0.5 - middle) / radius * 0.3)
                    + ((Dither.Hash01(dx, up, seed) - 0.5) * 0.35) + ((Dither.Threshold(cx + dx, foot - up) - 0.5) * 0.35);
                int index = value < -0.15 ? 0 : value < 0.3 ? 1 : value < 0.72 ? 2 : 3;
                c.Set(cx + dx, foot - up, palette[index]);
            }
        }
    }

    private static void Shade(Canvas c, int cx, int foot, int rx)
    {
        int half = Math.Max(3, (rx * 2) / 3);
        for (int dy = -2; dy <= 2; dy++)
        {
            for (int dx = -half; dx <= half; dx++)
            {
                if (Math.Pow(dx / (half + 0.5), 2) + Math.Pow(dy / 2.4, 2) <= 1)
                {
                    c.Set(cx + dx, foot + dy, Rgb.Of(76, 88, 56));
                }
            }
        }
    }

    private static void Trunk(Canvas c, int cx, int foot, int height, int width, Rgb[] bark)
    {
        for (int up = 0; up < height; up++)
        {
            int w = up < 2 ? width + 1 : width;
            for (int i = 0; i < w; i++)
            {
                c.Set(cx - (w / 2) + i, foot - up, i == 0 ? bark[2] : i == w - 1 ? bark[0] : bark[1]);
            }
        }
    }

    private static readonly Rgb[] Bark = [Rgb.Hex(0x3A2A20), Rgb.Hex(0x5C4330), Rgb.Hex(0x7C5C40)];

    public static void Broadleaf(Canvas c, int cx, int foot, Rgb[] palette, int seed, double size = 1.0, Rgb[]? bark = null)
    {
        Shade(c, cx, foot, (int)(10 * size));
        Trunk(c, cx, foot, (int)(20 * size), Math.Max(2, (int)(3 * size)), bark ?? Bark);
        (double X, double Up, double Rx, double Ry)[] blobs =
            [(0, 28, 11, 11), (-7, 24, 7, 7), (7, 25, 7, 7), (-3, 35, 8, 7), (4, 33, 7, 7)];
        Blobs(c, cx, foot, [.. blobs.Select(b => (b.X * size, b.Up * size, b.Rx * size, b.Ry * size))], palette, seed);
    }

    public static void BirchTree(Canvas c, int cx, int foot, int seed)
    {
        Rgb[] bark = [Rgb.Hex(0x8C8576), Rgb.Hex(0xC2BBA8), Rgb.Hex(0xE6E0D0)];
        Shade(c, cx, foot, 8);
        Trunk(c, cx, foot, 26, 3, bark);
        foreach (int up in new[] { 4, 9, 13, 18 })
        {
            c.Set(cx - 1, foot - up, Rgb.Hex(0x4A4338));
            c.Set(cx, foot - up, Rgb.Hex(0x4A4338));
        }

        Blobs(c, cx, foot, [(0, 32, 8, 10), (-5, 27, 5, 6), (5, 29, 5, 6), (0, 41, 5.5, 5)], Birch, seed);
        Trunk(c, cx, foot, 19, 2, bark);
    }

    public static void PineTree(Canvas c, int cx, int foot, int seed, double size = 1.0)
    {
        Shade(c, cx, foot, (int)(9 * size));
        Trunk(c, cx, foot, 7, 2, Bark);
        (int Bottom, int Height, double Half)[] layers = [(5, 15, 12), (13, 14, 10.5), (21, 13, 8.5), (29, 11, 6.5), (36, 10, 4)];
        foreach ((int bottom, int height, double half) in layers)
        {
            int b = (int)(bottom * size);
            int h = (int)(height * size);
            for (int j = 0; j < h; j++)
            {
                double x = Math.Max(0, (half * size * (h - j) / h) + ((Dither.Hash01(j, bottom, seed + 20) - 0.5) * 1.6) - (j % 3 == 0 ? 0.6 : 0));
                for (int k = -16; k < 16; k++)
                {
                    double num = Math.Abs(k + 0.5);
                    if (num > x + 0.5)
                    {
                        continue;
                    }

                    double value = (-(k + 0.5) / Math.Max(half * size, 1) * 0.75) + ((double)j / h * 0.25)
                        + ((Dither.Hash01(k, j + (bottom * 20), seed) - 0.5) * 0.35) + ((Dither.Threshold(cx + k, foot - b - j) - 0.5) * 0.4);
                    value = j == 0 ? -1 : j == 1 ? value - 0.35 : value;
                    int index = value < -0.4 ? 0 : value < 0 ? 1 : value < 0.5 ? 2 : 3;
                    c.Set(cx + k, foot - b - j, Pine[index]);
                }
            }
        }
    }

    public static void DeadTree(Canvas c, int cx, int foot)
    {
        Rgb[] bark = [Rgb.Hex(0x30261F), Rgb.Hex(0x4C3E33), Rgb.Hex(0x6C5A49)];
        Shade(c, cx, foot, 6);
        Trunk(c, cx, foot, 24, 3, bark);
        (int X0, int Y0, int X1, int Y1)[] limbs =
        [
            (0, 14, -8, 24), (-8, 24, -10, 32), (-8, 24, -13, 26), (0, 19, 8, 27), (8, 27, 12, 28), (8, 27, 9, 36),
            (0, 23, -2, 34), (-2, 34, -6, 41), (-2, 34, 3, 43), (3, 43, 2, 46), (-1, 29, 4, 33),
        ];
        foreach ((int x0, int y0, int x1, int y1) in limbs)
        {
            c.Line(new Pt(cx + x0, foot - y0), new Pt(cx + x1, foot - y1), bark[1]);
            if (y0 < 25)
            {
                c.Line(new Pt(cx + x0 + 1, foot - y0), new Pt(cx + x1 + 1, foot - y1), bark[0]);
            }
        }
    }

    public static void Bush(Canvas c, int cx, int foot, int seed, double size = 1.0, Rgb[]? palette = null)
    {
        Shade(c, cx, foot, (int)(8 * size));
        (double X, double Up, double Rx, double Ry)[] blobs = [(0, 5, 6, 5.5), (-4, 3, 4.5, 3.5), (4, 3.5, 4.5, 4)];
        Blobs(c, cx, foot, [.. blobs.Select(b => (b.X * size, b.Up * size, b.Rx * size, b.Ry * size))], palette ?? Oak, seed);
    }

    public static void Flowers(Canvas c, int cx, int foot, int seed, int spread = 9)
    {
        Rgb[] petals = [Rgb.Of(208, 80, 70), Rgb.Of(230, 190, 76), Rgb.Of(226, 220, 204), Rgb.Of(150, 112, 176), Rgb.Of(220, 128, 148)];
        for (int n = 0; n < spread * 2; n++)
        {
            int dx = (int)(Dither.Hash(n, seed, 1) % (uint)((spread * 2) - 1)) - spread + 1;
            int room = Math.Max(1, (spread - Math.Abs(dx)) / 2);
            int dy = (int)(Dither.Hash(n, seed, 2) % (uint)((room * 2) + 1)) - room;
            c.Set(cx + dx, foot + dy, Oak[2]);
            c.Set(cx + dx, foot + dy - 1, Oak[1]);
            Rgb petal = petals[Dither.Hash(n / 3, seed, 3) % (uint)petals.Length];
            c.Set(cx + dx, foot + dy - 2, petal);
            if (spread > 8)
            {
                c.Set(cx + dx + 1, foot + dy - 2, petal.Darker(0.15));
                c.Set(cx + dx, foot + dy - 3, petal.Lighter(0.3));
            }
        }
    }

    public static void Weeds(Canvas c, int cx, int foot, int seed)
    {
        for (int n = 0; n < 6; n++)
        {
            int dx = n - 3;
            int h = 2 + (int)(Dither.Hash(n, seed, 4) % 4);
            for (int up = 0; up < h; up++)
            {
                c.Set(cx + dx + (up > 2 ? (dx < 0 ? -1 : 1) : 0), foot - up, up == h - 1 ? Dry[3] : Dry[1 + (n % 2)]);
            }
        }
    }

    public static void Rock(Canvas c, int cx, int foot, double size, int seed)
    {
        Rgb[] granite = [Rgb.Of(78, 76, 76), Rgb.Of(106, 102, 98), Rgb.Of(136, 130, 122), Rgb.Of(166, 160, 146)];
        Shade(c, cx, foot, (int)(8 * size));
        Blobs(c, cx, foot, [(0, 4 * size, 7 * size, 5 * size), (-4 * size, 2 * size, 4 * size, 3 * size), (4 * size, 2.5 * size, 4 * size, 3.5 * size)], granite, seed);
    }
}

/// <summary>Man-made things that stand about: used inside lots and as prop sprites of their own.</summary>
static class Gear
{
    public static void LampPost(this Scene s, double x, double y, int height = 38)
    {
        s.Drum(x, y, 3, 0, 3, Pal.Iron[2]);
        s.Post(x, y, 2, height, Pal.Iron[3], 2);
        Pt p = s.P(x, y, height);
        int cx = (int)p.X;
        int cy = (int)p.Y;
        for (int i = 0; i < 6; i++)
        {
            s.Canvas.Set(cx + i, cy - 1, Pal.Iron[2]);
        }

        for (int i = 3; i < 9; i++)
        {
            s.Canvas.Set(cx + i, cy, Pal.Iron[3]);
            s.Canvas.Set(cx + i, cy + 1, i is 3 or 8 ? Pal.Iron[2] : Pal.Glow);
        }

        for (int i = 4; i < 8; i++)
        {
            s.Canvas.Set(cx + i, cy + 2, Pal.Glow);
        }
    }

    /// <summary>A small lantern on a short post.</summary>
    public static void Lantern(this Scene s, double x, double y, int height = 14, Rgb? frame = null)
    {
        Rgb iron = frame ?? Pal.Iron[2];
        s.Post(x, y, 0, height, iron, 1);
        Pt p = s.P(x, y, height);
        int cx = (int)p.X;
        int cy = (int)p.Y;
        for (int i = -2; i <= 2; i++)
        {
            s.Canvas.Set(cx + i, cy - 6, iron);
            s.Canvas.Set(cx + i, cy - 1, iron);
        }

        for (int j = 2; j <= 5; j++)
        {
            s.Canvas.Set(cx - 2, cy - j, iron);
            s.Canvas.Set(cx - 1, cy - j, Pal.Glow);
            s.Canvas.Set(cx, cy - j, Pal.Glow);
            s.Canvas.Set(cx + 1, cy - j, Pal.Glow);
            s.Canvas.Set(cx + 2, cy - j, iron);
        }

        s.Canvas.Set(cx, cy - 7, iron);
    }

    public static void Candle(this Scene s, double x, double y, double z, int height = 5, int frame = -1)
    {
        Pt p = s.P(x, y, z);
        int cx = (int)p.X;
        int cy = (int)p.Y - 1;
        for (int up = 0; up < height; up++)
        {
            s.Canvas.Set(cx, cy - up, Pal.White);
            s.Canvas.Set(cx + 1, cy - up, Pal.White.Darker(0.25));
        }

        if (frame >= 0)
        {
            int lean = (int)(Dither.Hash01(cx, frame, 61) * 3) - 1;
            int tall = 2 + (int)(Dither.Hash01(frame, cy, 62) * 2);
            s.Canvas.Set(cx, cy - height, Pal.Yellow);
            s.Canvas.Set(cx, cy - height - 1, Pal.Yellow);
            for (int up = 2; up <= tall; up++)
            {
                s.Canvas.Set(cx + (up == tall ? lean : 0), cy - height - up, up == tall ? Pal.Orange : Pal.Yellow);
            }

            return;
        }

        s.Canvas.Set(cx, cy - height, Pal.Glow);
        s.Canvas.Set(cx, cy - height - 1, Pal.Glow);
        s.Canvas.Set(cx, cy - height - 2, Pal.Orange);
    }

    /// <summary>An iron bowl of fire on legs; the violet kind burns for the cult's temple.</summary>
    public static void Brazier(this Scene s, double x, double y, bool violet = false)
    {
        s.Post(x - 0.15, y + 0.15, 0, 8, Pal.Iron[2]);
        s.Post(x + 0.15, y - 0.15, 0, 8, Pal.Iron[1]);
        s.Post(x, y, 0, 8, Pal.Iron[3]);
        s.Drum(x, y, 5.5, 7, 12, Pal.Iron[2], Pal.Black);
        Pt p = s.P(x, y, 12);
        int cx = (int)p.X;
        int cy = (int)p.Y;
        string[] flame = ["....o....", "...o.....", "...oo.o..", "..ooGoo..", ".ooGGGoo.", ".oGGGGGo.", "..oGGGo.."];
        Rgb outer = violet ? Pal.Purple : Pal.Orange;
        Rgb tip = violet ? Pal.Violet : Pal.Yellow;
        for (int r = 0; r < flame.Length; r++)
        {
            for (int i = 0; i < 9; i++)
            {
                if (flame[r][i] != '.')
                {
                    s.Canvas.Set(cx + i - 4, cy - flame.Length + r + 1, flame[r][i] == 'G' ? Pal.Glow : r < 3 ? tip : outer);
                }
            }
        }
    }

    public static void Barrel(this Scene s, double x, double y, int z = 0, Rgb? color = null)
    {
        Rgb wood = color ?? Pal.Wood[3];
        s.Cylinder(
            x,
            y,
            5,
            z,
            z + 11,
            h => h.Z is >= 2 and < 3 or >= 8 and < 9 ? Pal.Iron[2] : h.Sin < -0.35 ? wood.Lighter(0.18) : h.Sin > 0.4 ? wood.Darker(0.35) : ((int)Math.Floor(h.Arc + 20) % 3 == 0 ? wood.Darker(0.15) : wood),
            h => Math.Abs(h.Sin) > 0.75 ? Pal.Iron[3] : wood.Lighter(0.1));
    }

    public static void Crate(this Scene s, double x, double y, int z, double size = 0.6, Rgb? color = null)
    {
        Rgb wood = color ?? Pal.Wood[4];
        int h = (int)(size * 16);
        s.Box(x, y, z, x + size, y + size, z + h, wood);
        foreach (Face face in new[] { s.Front(y + size, x, x + size), s.SideFace(x + size, y, y + size) })
        {
            face.Rect(0, z, face.Length, 1, wood.Darker(0.35));
            face.Rect(0, z + h - 1, face.Length, 1, wood.Darker(0.35));
            face.Rect(0, z, 1, h, wood.Darker(0.35));
            face.Rect(face.Length - 1, z, 1, h, wood.Darker(0.35));
            face.Fill(1, z + 1, face.Length - 2, h - 2, (i, j) => Math.Abs((i * (h - 2) / Math.Max(1, face.Length - 2)) - j) < 1 ? wood.Darker(0.22) : null);
        }
    }

    public static void Tyres(this Scene s, double x, double y, int count)
    {
        for (int n = 0; n < count; n++)
        {
            s.Drum(x, y, 5.5, n * 4, (n * 4) + 3, Rgb.Of(62, 58, 62), Rgb.Of(104, 98, 98));
            s.Drum(x, y, 5.6, (n * 4) + 1, (n * 4) + 2, Rgb.Of(44, 41, 44));
        }

        s.Disc(x, y, (count * 4) - 1, 2.6, (_, _, _) => Rgb.Of(24, 22, 24));
    }

    public static void TrashCan(this Scene s, double x, double y, Rgb? paint = null)
    {
        if (paint is Rgb coat)
        {
            s.Cylinder(x, y, 4.5, 0, 10, h => h.Z is >= 7 and < 8 ? coat.Lighter(0.2) : (int)Math.Floor(h.Arc + 20) % 3 == 0 ? coat.Lighter(0.2) : h.Sin < -0.3 ? coat.Darker(0.35) : h.Sin > 0.4 ? coat.Lighter(0.2) : coat, null);
        }
        else
        {
            s.Cylinder(x, y, 4.5, 0, 10, h => h.Z is >= 7 and < 8 ? Pal.Metal[1] : (int)Math.Floor(h.Arc + 20) % 3 == 0 ? Pal.Metal[1] : h.Sin < -0.3 ? Pal.Metal[4] : h.Sin > 0.4 ? Pal.Metal[1] : Pal.Metal[3], null);
        }

        s.Drum(x, y, 5.2, 10, 12, Pal.Metal[3]);
        s.Drum(x, y, 1.6, 12, 14, Pal.Metal[2]);
    }

    public static void Hydrant(this Scene s, double x, double y, Rgb? paint = null)
    {
        Rgb red = paint ?? Rgb.Of(184, 64, 46);
        s.Drum(x, y, 4, 0, 2, red.Darker(0.2));
        s.Drum(x, y, 3, 2, 9, red);
        s.Drum(x, y, 4, 9, 11, red);
        s.Drum(x, y, 2.4, 11, 13, red);
        s.Dot(x, y, 14, 0, 0, Pal.Metal[4]);
        s.Dot(x, y, 6, -4, 0, Pal.Metal[4]);
        s.Dot(x, y, 6, 3, 0, Pal.Metal[2]);
        s.Dot(x, y, 4, 0, 1, Pal.Metal[3]);
    }

    public static void Bench(this Scene s, double x, double y, double length = 1.0, Rgb? slats = null, Rgb? frame = null)
    {
        double x1 = x + length;
        Rgb wood = slats ?? Pal.Wood[4];
        foreach (double leg in new[] { x + 0.08, x1 - 0.08 })
        {
            s.Post(leg, y, 0, 13, frame ?? Pal.Iron[2]);
            s.Post(leg, y + 0.3, 0, 5, frame?.Darker(0.15) ?? Pal.Iron[3]);
        }

        s.Box(x, y - 0.0625, 8, x1, y, 10, wood);
        s.Box(x, y - 0.0625, 11, x1, y, 13, wood);
        s.Box(x, y + 0.0625, 4, x1, y + 0.375, 6, wood);
    }

    public static void Mailbox(this Scene s, double x, double y, Rgb color)
    {
        s.Post(x - 0.15, y + 0.15, 0, 4, Pal.Iron[2]);
        s.Post(x + 0.2, y - 0.05, 0, 4, Pal.Iron[1]);
        s.Box(x - 0.22, y - 0.18, 3, x + 0.22, y + 0.18, 13, color);
        s.Box(x - 0.2, y - 0.15, 13, x + 0.2, y + 0.15, 15, color.Lighter(0.1));
        s.Front(y + 0.18, x - 0.22, x + 0.22).Rect(1, 10, 5, 1, Pal.Black);
        s.Front(y + 0.18, x - 0.22, x + 0.22).Rect(2, 6, 3, 2, Pal.White);
    }

    public static void Flag(this Scene s, double x, double y, int height, Rgb field, Rgb stripe, Rgb canton, int base0 = 0)
    {
        s.Post(x, y, base0, base0 + height, Pal.Metal[4]);
        Pt p = s.P(x, y, base0 + height);
        int cx = (int)p.X + 1;
        int top = (int)p.Y;
        s.Canvas.Set(cx - 1, top - 1, Pal.Gold);
        for (int i = 0; i < 15; i++)
        {
            int wave = (int)Math.Round(Math.Sin(i / 2.6) * 1.3);
            for (int j = 0; j < 9; j++)
            {
                Rgb color = i < 6 && j < 4 ? canton : (j % 2 == 0 ? field : stripe);
                if (Math.Sin((i / 2.6) + 1.2) < -0.4)
                {
                    color = color.Darker(0.2);
                }

                s.Canvas.Set(cx + i, top + j + wave, color);
            }
        }
    }

    /// <summary>A run of pickets or iron bars between two ground points, which lie along one grid axis.</summary>
    public static void Fence(this Scene s, double x0, double y0, double x1, double y1, Rgb color, int height, double step, int[] rails, bool tips = true)
    {
        double length = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        int count = (int)Math.Round(length / step);
        foreach (int rail in rails)
        {
            s.Line(x0, y0, rail, x1, y1, rail, color.Darker(0.2));
        }

        for (int n = 0; n < count; n++)
        {
            double t = (n + 0.5) / count;
            double x = x0 + ((x1 - x0) * t);
            double y = y0 + ((y1 - y0) * t);
            s.Dot(x, y, 0, 0, -1, color.Darker(0.25));
            for (int z = 1; z < height; z++)
            {
                s.Dot(x, y, z, 0, -1, color);
            }

            if (tips)
            {
                s.Dot(x, y, height, 0, -1, color.Lighter(0.25));
            }
        }
    }

    public static void Gravestone(this Scene s, double x, double y, int kind)
    {
        Rgb stone = Pal.GreyStone[3];
        s.Quad(x - 0.3, y + 0.08, x + 0.3, y + 0.42, 0, hit => Dither.Pick(Pal.Soil, 2.2 + (Dither.Hash01(hit.X, hit.Y, 51) - 0.5), hit.X, hit.Y));
        if (kind == 2)
        {
            s.Box(x - 0.2, y - 0.1, 0, x + 0.2, y + 0.05, 3, stone.Darker(0.1));
            s.Box(x - 0.07, y - 0.08, 3, x + 0.07, y + 0.02, 17, stone);
            s.Box(x - 0.3, y - 0.08, 11, x + 0.3, y + 0.02, 14, stone);
            return;
        }

        s.Box(x - 0.3125, y - 0.1875, 0, x + 0.3125, y, kind == 0 ? 11 : 9, stone);
        if (kind == 0)
        {
            s.Box(x - 0.1875, y - 0.1875, 11, x + 0.1875, y, 13, stone);
        }
        else
        {
            s.Box(x - 0.375, y - 0.1875, 9, x + 0.375, y, 11, stone.Lighter(0.05));
        }

        Face face = s.Front(y, x - 0.3125, x + 0.3125);
        face.Rect(3, 8, 4, 1, stone.Darker(0.35));
        face.Rect(2, 6, 6, 1, stone.Darker(0.3));
        face.Rect(3, 4, 4, 1, stone.Darker(0.25));
    }

    public static void Pallet(this Scene s, double x, double y, int z)
    {
        s.Box(x, y, z, x + 0.9, y + 0.7, z + 3, Pal.Wood[3]);
        s.Front(y + 0.7, x, x + 0.9).Fill(0, z + 1, 14, 1, (i, _) => i % 5 is 1 or 2 ? Pal.Black : null);
    }

    /// <summary>A tall lattice mast narrowing as it rises, banded red and white.</summary>
    public static void Mast(this Scene s, double x, double y, int base0, int height)
    {
        for (int z = 0; z < height; z += 10)
        {
            double a = 0.55 - (0.45 * z / height);
            double b = 0.55 - (0.45 * Math.Min(height, z + 10) / height);
            int top = Math.Min(height, z + 10);
            Rgb color = (z / 30) % 2 == 0 ? Rgb.Of(184, 74, 56) : Pal.White;
            s.Line(x - a, y - a, base0 + z, x - b, y - b, base0 + top, color.Darker(0.4));
            s.Line(x - a, y + a, base0 + z, x + b, y - b, base0 + top, color.Darker(0.25));
            s.Line(x + a, y - a, base0 + z, x - b, y + b, base0 + top, color.Darker(0.25));
            s.Line(x - a, y + a, base0 + z, x - b, y + b, base0 + top, color);
            s.Line(x + a, y - a, base0 + z, x + b, y - b, base0 + top, color.Darker(0.15));
            s.Line(x + a, y + a, base0 + z, x + b, y + b, base0 + top, color);
            s.Line(x - a, y + a, base0 + z, x + a, y + a, base0 + z, color);
            s.Line(x + a, y - a, base0 + z, x + a, y + a, base0 + z, color.Darker(0.2));
        }

        s.Post(x, y, base0 + height, base0 + height + 14, Pal.Metal[3]);
        s.Dot(x, y, base0 + height + 15, 0, 0, Pal.Glow);
        s.Dot(x, y, base0 + height + 15, -1, 0, Pal.Red);
        s.Dot(x, y, base0 + height + 15, 1, 0, Pal.Red);
        s.Dot(x, y, base0 + height + 16, 0, 0, Pal.Red);
    }

    public static void Dish(this Scene s, double x, double y, int z, int radius)
    {
        s.Post(x, y, z, z + radius, Pal.Metal[2], 2);
        Pt c = s.P(x, y, z + radius + 3);
        for (int j = -radius; j <= radius; j++)
        {
            for (int i = -radius; i <= radius; i++)
            {
                double u = (i + (j * 0.5)) / radius;
                double v = j / (radius * 0.85);
                double r = (u * u) + (v * v);
                if (r <= 1)
                {
                    s.Canvas.Set((int)c.X + i, (int)c.Y + j, r > 0.72 ? Pal.Whitewash[5] : u + v < 0 ? Pal.Whitewash[2] : Pal.Whitewash[3]);
                }
            }
        }

        s.Canvas.Line(c, new Pt(c.X + radius, c.Y - radius), Pal.Metal[1]);
        s.Canvas.Set((int)c.X + radius, (int)c.Y - radius, Pal.Red);
    }

    /// <summary>A parked shopping cart.</summary>
    public static void Cart(this Scene s, double x, double y)
    {
        s.Post(x, y, 0, 3, Pal.Black);
        s.Post(x + 0.3, y, 0, 3, Pal.Black);
        s.Box(x - 0.05, y - 0.15, 3, x + 0.35, y + 0.15, 4, Pal.Metal[2]);
        s.Front(y + 0.15, x - 0.05, x + 0.35).Fill(0, 4, 7, 6, (i, j) => i % 2 == 0 || j == 5 ? Pal.Metal[4] : null);
        s.Post(x - 0.05, y + 0.15, 9, 13, Pal.Red);
    }
}

/// <summary>The ground of a lot, painted over the footprint diamond.</summary>
static class Paving
{
    private static Shader Speckle(Rgb[] ramp, double baseIdx, double spread, int seed) => hit =>
        Dither.Pick(ramp, baseIdx + ((Dither.Hash01(hit.X, hit.Y, seed) - 0.5) * spread) + ((Dither.Hash01((int)(hit.U + 800) / 11, (int)(hit.V + 800) / 11, seed + 1) - 0.5) * 0.8), hit.X, hit.Y);

    public static Shader Lawn => Speckle(Pal.Lawn, 2.1, 1.3, 61);

    public static Shader Dirt => Speckle(Pal.Dirt, 2.0, 1.6, 62);

    public static Shader Asphalt => Speckle(Pal.Asphalt, 2.2, 1.2, 63);

    public static Shader Gravel => Speckle(Pal.Gravel, 2.0, 2.4, 64);

    public static Shader Soil => Speckle(Pal.Soil, 2.0, 1.8, 65);

    public static Shader Sidewalk => hit =>
    {
        bool joint = (hit.U + 1600) % 12 < 1 || (hit.V + 1600) % 12 < 1;
        double idx = joint ? 2.4 : 3.8 + ((Dither.Hash01((int)(hit.U / 12), (int)(hit.V / 12), 66) - 0.5) * 0.5) + ((Dither.Hash01(hit.X, hit.Y, 67) - 0.5) * 0.35);
        return Dither.Pick(Pal.Concrete, idx, hit.X, hit.Y);
    };

    public static Shader Concrete => hit =>
    {
        bool joint = (hit.U + 1600) % 32 < 1 || (hit.V + 1600) % 32 < 1;
        double idx = joint ? 1.6 : 2.6 + ((Dither.Hash01(hit.X, hit.Y, 68) - 0.5) * 0.9) + ((Dither.Hash01((int)(hit.U + 800) / 9, (int)(hit.V + 800) / 9, 69) - 0.5) * 0.6);
        return Dither.Pick(Pal.Concrete, idx, hit.X, hit.Y);
    };

    public static Shader Pavers => hit =>
    {
        int row = (int)Math.Floor((hit.V + 1600) / 5);
        double along = hit.U + 1600 + ((row & 1) * 4);
        int block = (int)Math.Floor(along / 8);
        bool joint = (hit.V + 1600) % 5 < 1 || along % 8 < 1;
        double idx = joint ? 1.4 : 2.9 + ((Dither.Hash01(block, row, 70) - 0.5) * 1.4);
        return Dither.Pick(Pal.TanBrick, idx, hit.X, hit.Y);
    };

    /// <summary>Covers an area of the lot; a ragged edge frays softly into whatever lies round it.</summary>
    public static void Patch(this Lot lot, Shader shader, double x0, double y0, double x1, double y1, bool ragged = false)
    {
        lot.Floor.Quad(x0, y0, x1, y1, 0, hit =>
        {
            if (ragged)
            {
                double edge = Math.Min(Math.Min(hit.Gx - x0, x1 - hit.Gx), Math.Min(hit.Gy - y0, y1 - hit.Gy));
                if (edge < 0.4 && Dither.Threshold(hit.X, hit.Y) > (edge / 0.4) + 0.12)
                {
                    return null;
                }
            }

            return shader(hit);
        });
    }

    public static void Base(this Lot lot, Shader shader, bool ragged = false) => lot.Patch(shader, 0, 0, lot.W, lot.D, ragged);

    /// <summary>White lines of parking stalls, running along Y.</summary>
    public static void Stalls(this Lot lot, double x0, double x1, double y0, double y1, double step = 1.5)
    {
        for (double x = x0; x <= x1 + 0.001; x += step)
        {
            lot.Floor.Quad(x, y0, x + 0.0625, y1, 0, Pal.Whitewash[2]);
        }
    }
}

/// <summary>The layers of one sprite, back to front: ground, plants behind, outlined structures, plants in front.</summary>
sealed class Lot
{
    public Lot(int w, int d, int extra = 0)
    {
        W = w;
        D = d;
        int height = ((w + d) * 8) + 320 + extra;
        Floor = new Scene(w, d, height);
        Behind = new Scene(w, d, height);
        S = new Scene(w, d, height);
        Before = new Scene(w, d, height);
    }

    public int W { get; }

    public int D { get; }

    public Scene Floor { get; }

    public Scene Behind { get; }

    public Scene S { get; }

    public Scene Before { get; }

    public bool Outlined { get; set; } = true;

    public Canvas Compose()
    {
        if (Outlined)
        {
            S.Canvas.SelectiveOutline(Pal.Outline, 0.55);
        }

        Canvas result = new(Floor.Canvas.Width, Floor.Canvas.Height);
        foreach (Scene layer in new[] { Floor, Behind, S, Before })
        {
            result.Blit(layer.Canvas, 0, 0);
            result.Lose(layer.Canvas.Clipped);
        }

        return result.CropTop((W + D) * 8);
    }

    private (int X, int Y) At(double gx, double gy)
    {
        Pt p = Floor.P(gx, gy, 0);
        return ((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
    }

    public void Tree(double gx, double gy, Rgb[] palette, double size = 0.8, bool front = true)
    {
        (int x, int y) = At(gx, gy);
        Nature.Broadleaf((front ? Before : Behind).Canvas, x, y, palette, x + y, size);
    }

    public void Pine(double gx, double gy, double size = 0.9, bool front = true)
    {
        (int x, int y) = At(gx, gy);
        Nature.PineTree((front ? Before : Behind).Canvas, x, y, x + y, size);
    }

    public void Bush(double gx, double gy, double size = 0.8, bool front = true, Rgb[]? palette = null)
    {
        (int x, int y) = At(gx, gy);
        Nature.Bush((front ? Before : Behind).Canvas, x, y, x + y, size, palette);
    }

    public void Flowers(double gx, double gy, int spread = 7, bool front = true)
    {
        (int x, int y) = At(gx, gy);
        Nature.Flowers((front ? Before : Behind).Canvas, x, y, x + y, spread);
    }

    public void Weeds(double gx, double gy, bool front = true)
    {
        (int x, int y) = At(gx, gy);
        Nature.Weeds((front ? Before : Behind).Canvas, x, y, x + y);
    }
}

/// <summary>A building to draw. <paramref name="Extra"/> is extra canvas height in pixels for sprites taller than the usual budget.</summary>
sealed record Plan(string Id, int W, int D, Action<Lot> Draw, int Extra = 0);

/// <summary>
/// The symbols a cult may take. The order of the names must match CultSymbol in the game. The eye is
/// drawn as a shape of its own; the others are little pictures: # in the trim colour, o in the cloth's.
/// </summary>
static class Symbols
{
    public static readonly string[] Names = ["Eye", "Moon", "Star", "Spiral", "Flame", "Key", "Skull", "Trident"];

    private static readonly string[] Marked = ["HqShack", "HqHouse", "HqCompound", "HqTemple", "BillboardCult", "RitualCircle", "Soapbox"];

    private static readonly Dictionary<string, (string[] Small, string[] Large)> Art = new()
    {
        ["Moon"] = (
            ["..###..", ".##....", "##.....", "##...o.", "##.....", ".##....", "..###.."],
            [".....####....", "...####......", "..####.......", ".####........", ".###.........", "####.......o.", "####......ooo", "####.......o.", ".###.........", ".####........", "..####.....#.", "...######.##.", ".....#####..."]),
        ["Star"] = (
            ["...#...", ".#.#.#.", "..###..", "###o###", "..###..", ".#.#.#.", "...#..."],
            ["......#......", "......#......", ".#....#....#.", "..#..###..#..", "...#.###.#...", "....##o##....", "#####ooo#####", "....##o##....", "...#.###.#...", "..#..###..#..", ".#....#....#.", "......#......", "......#......"]),
        ["Spiral"] = (
            ["#######", "......#", "#####.#", "#...#.#", "#.o##.#", "#.....#", "#######"],
            ["...#######...", "..#.......#..", ".#..#####..#.", "#..#.....#..#", "#.#..###..#.#", "#.#.#...#.#.#", "#.#.#.o.#.#.#", "#.#.#..##.#.#", "#.#..#....#.#", "#..#..####..#", ".#..#......#.", "..#..######..", "...##........"]),
        ["Flame"] = (
            ["...#...", "..##...", "..###..", ".##o##.", "##ooo##", "##ooo##", ".#####."],
            ["......#......", "......##.....", ".....###.....", ".....####....", "..#.#####....", "..###oo###.#.", ".###ooo####..", ".##oooo######", "###ooooo#####", "##oooooooo##.", ".##oooooo###.", "..###oo####..", "....#####...."]),
        ["Key"] = (
            ["..###..", ".#.o.#.", "..###..", "...#...", "...##..", "...#...", "...##.."],
            ["....#####....", "...##...##...", "...#..o..#...", "...##...##...", "....#####....", ".....##......", ".....##......", ".....##......", ".....####....", ".....##......", ".....#####...", ".....##......", ".....##......"]),
        ["Skull"] = (
            [".#####.", "#######", "#oo#oo#", "#oo#oo#", "###.###", ".#####.", ".#.#.#."],
            ["....#####....", "..#########..", ".###########.", ".###########.", "##ooo###ooo##", "##ooo###ooo##", "##ooo###ooo##", "#####.#.#####", ".####...####.", "..#########..", "...#######...", "...#.#.#.#...", "...#.#.#.#..."]),
        ["Trident"] = (
            ["#..#..#", "#..#..#", "#..#..#", "#######", "...o...", "...#...", "...#..."],
            ["......#......", ".#...###...#.", "###...#...###", ".#....#....#.", ".#....#....#.", ".##...#...##.", "..#########..", "......o......", "......#......", "......#......", ".....###.....", "......#......", "......#......"]),
    };

    public static string Current { get; set; } = "Eye";

    public static bool Marks(string plan) => Marked.Contains(plan) || plan.StartsWith("Annex_", StringComparison.Ordinal);

    /// <summary>Plots the current symbol with a dark edge about a centre; i runs right and j up.</summary>
    public static void Plot(bool large, int scale, Action<int, int, Rgb> plot)
    {
        string[] rows = large ? Art[Current].Large : Art[Current].Small;
        int size = rows.Length;
        int half = size * scale / 2;
        bool Filled(int x, int y) => x >= 0 && y >= 0 && x < size * scale && y < size * scale && rows[y / scale][x / scale] != '.';
        for (int y = -1; y <= size * scale; y++)
        {
            for (int x = -1; x <= size * scale; x++)
            {
                if (Filled(x, y))
                {
                    plot(x - half, half - y, rows[y / scale][x / scale] == 'o' ? Pal.Crimson[4] : Pal.CultGold.Lighter(0.18));
                }
                else if (Filled(x - 1, y) || Filled(x + 1, y) || Filled(x, y - 1) || Filled(x, y + 1))
                {
                    plot(x - half, half - y, Pal.Black);
                }
            }
        }
    }

    /// <summary>The small picture lying on the ground: twice as wide as it is tall, as the ground is seen.</summary>
    public static void Flat(Action<int, int> plot)
    {
        string[] rows = Art[Current].Small;
        for (int y = 0; y < rows.Length; y++)
        {
            for (int x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] != '.')
                {
                    plot((x * 2) - 7, 3 - y);
                    plot((x * 2) - 6, 3 - y);
                }
            }
        }
    }

    /// <summary>A hanging banner for each symbol, 21 by 32 to a cell, for the interface.</summary>
    public static Canvas Banners()
    {
        Canvas sheet = new(Names.Length * 21, 32);
        for (int n = 0; n < Names.Length; n++)
        {
            Current = Names[n];
            int left = n * 21;
            for (int x = 0; x < 21; x++)
            {
                sheet.Set(left + x, 0, Pal.CultGold);
                sheet.Set(left + x, 1, Pal.CultGold.Darker(0.3));
            }

            for (int x = 1; x < 20; x++)
            {
                // A swallow tail: shortest in the middle.
                int bottom = 23 + Math.Min(8, Math.Abs(x - 10));
                for (int y = 2; y <= bottom; y++)
                {
                    Rgb color = x == 1 || x == 19 || y == bottom ? Pal.CultGold.Darker(0.2) : x % 5 == 3 ? Pal.Crimson[1] : Pal.Crimson[2];
                    sheet.Set(left + x, y, color);
                }
            }

            Emblem((i, j, color) => sheet.Set(left + 10 + i, 12 - j, color));
        }

        Current = Names[0];
        return sheet;
    }

    /// <summary>Each symbol alone, 32 by 32 to a cell.</summary>
    public static Canvas Icons()
    {
        Canvas sheet = new(Names.Length * 32, 32);
        for (int n = 0; n < Names.Length; n++)
        {
            Current = Names[n];
            int left = n * 32;
            Emblem((i, j, color) =>
            {
                for (int dy = 0; dy < 2; dy++)
                {
                    for (int dx = 0; dx < 2; dx++)
                    {
                        sheet.Set(left + 16 + (i * 2) + dx, 16 - (j * 2) + dy, color);
                    }
                }
            });
        }

        Current = Names[0];
        return sheet;
    }

    private static void Emblem(Action<int, int, Rgb> plot)
    {
        if (Current == "Eye")
        {
            Deco.EyeShape(6, 4, Pal.CultGold, Pal.White, Pal.Crimson[3], Pal.Black, plot);
        }
        else
        {
            Plot(true, 1, plot);
        }
    }
}

static partial class Plans
{
    public static IEnumerable<Plan> Buildings() =>
    [
        new("House1", 7, 6, Homes.House1),
        new("House2", 6, 6, Homes.House2),
        new("House3", 6, 5, Homes.House3),
        new("House4", 8, 6, Homes.House4),
        new("Apartments", 12, 8, Homes.Apartments),
        new("Motel", 16, 6, Homes.Motel),
        new("Diner", 10, 7, Shops.Diner),
        new("Supermarket", 16, 12, Shops.Supermarket),
        new("GasStation", 10, 8, Shops.GasStation),
        new("Bar", 8, 7, Shops.Bar),
        new("Laundromat", 8, 7, Shops.Laundromat),
        new("PawnShop", 7, 7, Shops.PawnShop),
        new("Hardware", 10, 8, Shops.Hardware),
        new("Convenience", 8, 7, Shops.Convenience),
        new("Bank", 10, 9, Civic.Bank),
        new("PrintShop", 8, 7, Shops.PrintShop),
        new("AutoShop", 12, 8, Shops.AutoShop),
        new("Nightclub", 10, 9, Shops.Nightclub),
        new("TownHall", 14, 10, Civic.TownHall),
        new("PoliceStation", 12, 10, Civic.PoliceStation),
        new("FireStation", 12, 9, Civic.FireStation),
        new("Church", 9, 13, Civic.Church),
        new("School", 18, 10, Civic.School),
        new("Library", 11, 9, Civic.Library),
        new("Clinic", 11, 8, Civic.Clinic),
        new("PostOffice", 9, 7, Civic.PostOffice),
        new("RadioStation", 10, 8, Works.RadioStation),
        new("Newspaper", 10, 8, Works.Newspaper),
        new("Warehouse", 16, 11, Works.Warehouse),
        new("Factory", 16, 12, Works.Factory),
        new("Trailer", 6, 4, Homes.Trailer),
        new("Mansion", 12, 9, Homes.Mansion),
        new("Cafe", 8, 7, Shops.Cafe),
        new("BurgerBar", 9, 7, Shops.BurgerBar),
        new("Cinema", 12, 9, Shops.Cinema),
        new("Gym", 10, 8, Shops.Gym),
        new("HqLot", 14, 14, Headquarters.Vacant),
        new("HqShack", 14, 14, Headquarters.Shack),
        new("HqHouse", 14, 14, Headquarters.House),
        new("HqCompound", 14, 14, Headquarters.Compound),
        new("HqTemple", 14, 14, Headquarters.Temple),
        new("House1_1", 7, 6, Homes.House1Variant(1)),
        new("House1_2", 7, 6, Homes.House1Variant(2)),
        new("House1_3", 7, 6, Homes.House1Variant(3)),
        new("House2_1", 6, 6, Homes.House2Variant(1)),
        new("House2_2", 6, 6, Homes.House2Variant(2)),
        new("House2_3", 6, 6, Homes.House2Variant(3)),
        new("House3_1", 6, 5, Homes.House3Variant(1)),
        new("House3_2", 6, 5, Homes.House3Variant(2)),
        new("House3_3", 6, 5, Homes.House3Variant(3)),
        new("House4_1", 8, 6, Homes.House4Variant(1)),
        new("House4_2", 8, 6, Homes.House4Variant(2)),
        new("House4_3", 8, 6, Homes.House4Variant(3)),
        new("Mansion_1", 12, 9, Homes.Mansion1),
        new("Mansion_2", 12, 9, Homes.Mansion2),
        new("Trailer_1", 6, 4, Homes.Trailer1),
        new("Trailer_2", 6, 4, Homes.Trailer2),
        new("Trailer_3", 6, 4, Homes.Trailer3),
        new("Apartments_1", 12, 8, Homes.CedarFlats),
    ];

    public static IEnumerable<Plan> Props() =>
    [
        new("TreeOak", 1, 1, PropArt.TreeOak),
        new("TreePine", 1, 1, PropArt.TreePine),
        new("TreeBirch", 1, 1, PropArt.TreeBirch),
        new("TreeAutumn", 1, 1, PropArt.TreeAutumn),
        new("TreeDead", 1, 1, PropArt.TreeDead),
        new("Bush", 1, 1, PropArt.Bush),
        new("Flowers", 1, 1, PropArt.Flowers),
        new("StreetLight", 1, 1, PropArt.StreetLight),
        new("TrafficLight", 1, 1, PropArt.TrafficLight),
        new("Hydrant", 1, 1, PropArt.Hydrant),
        new("Bench", 1, 1, PropArt.Bench),
        new("SoupStall", 2, 1, WorksArt.SoupStall, 14),
        new("FieldClinic", 2, 1, WorksArt.FieldClinic, 16),
        new("PoliceMemorial", 1, 1, WorksArt.PoliceMemorial, 12),
        new("Playground", 3, 2, WorksArt.Playground),
        new("ReadingKiosk", 2, 1, WorksArt.ReadingKiosk, 10),
        new("CommunityGarden", 3, 2, WorksArt.CommunityGarden, 14),
        new("MarketStall", 2, 1, lot => WorksArt.MarketStall(lot, Pal.Red, 0), 14),
        new("MarketStall2", 2, 1, lot => WorksArt.MarketStall(lot, Pal.Blue, 1), 14),
        new("MarketStall3", 2, 1, lot => WorksArt.MarketStall(lot, Pal.Green, 2), 14),
        new("Bench2", 1, 1, PropArt.Bench2),
        new("Bench3", 1, 1, PropArt.Bench3),
        new("Hydrant2", 1, 1, PropArt.Hydrant2),
        new("TrashCan2", 1, 1, PropArt.TrashCan2),
        new("TrashCan3", 1, 1, PropArt.TrashCan3),
        new("Dumpster2", 2, 1, PropArt.Dumpster2),
        new("Dumpster3", 2, 1, PropArt.Dumpster3),
        new("Mailbox", 1, 1, PropArt.Mailbox),
        new("Mailbox2", 1, 1, lot => lot.S.Mailbox(0.5, 0.5, Rgb.Of(150, 54, 50))),
        new("Mailbox3", 1, 1, lot => lot.S.Mailbox(0.5, 0.5, Rgb.Of(70, 76, 82))),
        new("TrashCan", 1, 1, PropArt.TrashCan),
        new("Dumpster", 2, 1, PropArt.Dumpster),
        new("PowerPole", 1, 1, PropArt.PowerPole),
        new("FenceX", 1, 1, PropArt.FenceX),
        new("FenceY", 1, 1, PropArt.FenceY),
        new("Fountain", 4, 4, PropArt.Fountain),
        new("Gazebo", 4, 4, PropArt.Gazebo),
        new("Gravestone1", 1, 1, PropArt.Gravestone1),
        new("Gravestone2", 1, 1, PropArt.Gravestone2),
        new("GraveCross", 1, 1, PropArt.GraveCross),
        new("Billboard", 4, 1, PropArt.Billboard),
        new("BillboardCult", 4, 1, PropArt.BillboardCult),
        new("Soapbox", 1, 1, PropArt.Soapbox),
        new("NewsStand", 1, 1, PropArt.NewsStand),
        new("PicnicTable", 2, 2, PropArt.PicnicTable),
        new("PicnicTable2", 2, 2, lot => PropArt.PicnicTable(lot, Pal.Blue)),
        new("PicnicTable3", 2, 2, lot => PropArt.PicnicTable(lot, Pal.Green)),
        new("Rock", 1, 1, PropArt.Rock),
        new("RitualCircle", 4, 4, PropArt.RitualCircle),
        new("Candles", 1, 1, PropArt.Candles),
        new("Barrel", 1, 1, PropArt.Barrel),
        new("Barrel2", 1, 1, lot => lot.S.Barrel(0.5, 0.5, 0, Pal.Blue.Darker(0.1))),
        new("Barrel3", 1, 1, lot => lot.S.Barrel(0.5, 0.5, 0, Pal.Green.Darker(0.2))),
        new("Crates", 1, 1, PropArt.Crates),
        new("Crates2", 1, 1, lot => PropArt.Crates(lot, 1)),
        new("Crates3", 1, 1, lot => PropArt.Crates(lot, 2)),
        new("Billboard2", 4, 1, AdArt.UsedCars),
        new("Billboard3", 4, 1, AdArt.Lawyer),
        new("Billboard4", 4, 1, AdArt.Lake),
        new("Shed", 2, 2, YardArt.Shed),
        new("Shed2", 2, 2, lot => YardArt.Shed(lot, Pal.BarnRed)),
        new("Shed3", 2, 2, lot => YardArt.Shed(lot, Pal.Slate)),
        new("Pool", 3, 2, YardArt.Pool),
        new("VegetableBed", 2, 1, YardArt.VegetableBed),
        new("Clothesline", 2, 1, YardArt.Clothesline),
        new("PatioSet", 2, 2, YardArt.PatioSet),
        new("Grill", 1, 1, YardArt.Grill),
        new("Grill2", 1, 1, lot => YardArt.Grill(lot, Pal.Black.Lighter(0.2))),
        new("Grill3", 1, 1, lot => YardArt.Grill(lot, Pal.Green.Darker(0.2))),
        new("WoodPile", 1, 1, YardArt.WoodPile),
        new("Doghouse", 1, 1, YardArt.Doghouse),
        new("Doghouse2", 1, 1, lot => YardArt.Doghouse(lot, Pal.Slate)),
        new("Doghouse3", 1, 1, lot => YardArt.Doghouse(lot, Pal.Wood)),
        new("Birdbath", 1, 1, YardArt.Birdbath),
        new("LawnChair", 1, 1, YardArt.LawnChair),
        new("LawnChair2", 1, 1, lot => YardArt.LawnChair(lot, Pal.Blue)),
        new("LawnChair3", 1, 1, lot => YardArt.LawnChair(lot, Pal.Pink)),
        new("HedgeX", 1, 1, YardArt.HedgeX),
        new("HedgeY", 1, 1, YardArt.HedgeY),
        new("Planter", 1, 1, YardArt.Planter),
        new("Planter2", 1, 1, lot => YardArt.Planter(lot, Pal.GreyStone[3])),
        new("Planter3", 1, 1, lot => YardArt.Planter(lot, Pal.Slate[2])),
        new("FlowersRed", 1, 1, YardArt.FlowersRed),
        new("FlowersBlue", 1, 1, YardArt.FlowersBlue),
        new("BushRound", 1, 1, YardArt.BushRound),
        new("Flamingo", 1, 1, YardArt.Flamingo),
        new("PropaneTank", 1, 1, YardArt.PropaneTank),
        new("TreeMaple", 1, 1, YardArt.TreeMaple),
        new("TreeSapling", 1, 1, YardArt.TreeSapling),
        new("Stump", 1, 1, YardArt.Stump),
        new("Log", 2, 1, YardArt.Log),
        new("TallGrass", 1, 1, YardArt.TallGrass),
        new("Reeds", 1, 1, YardArt.Reeds),
        new("Statue", 2, 2, YardArt.Statue),
        new("Obelisk", 1, 1, YardArt.Obelisk),
        new("AngelStatue", 1, 1, YardArt.AngelStatue),
        new("Crypt", 3, 2, YardArt.Crypt),
        new("ParkingMeter", 1, 1, YardArt.ParkingMeter),
        new("ParkingMeter2", 1, 1, lot => YardArt.ParkingMeter(lot, Pal.Green)),
        new("ParkingMeter3", 1, 1, lot => YardArt.ParkingMeter(lot, Pal.Blue)),
        new("BusShelter", 3, 1, YardArt.BusShelter),
        new("BusShelter2", 3, 1, lot => YardArt.BusShelter(lot, Pal.Red.Darker(0.1), Pal.Pink)),
        new("BusShelter3", 3, 1, lot => YardArt.BusShelter(lot, Pal.Blue, Pal.Yellow)),
        new("PhoneBooth", 1, 1, lot => YardArt.PhoneBooth(lot, Pal.Red)),
        new("PhoneBooth2", 1, 1, lot => YardArt.PhoneBooth(lot, Pal.Blue.Darker(0.1))),
        new("PhoneBooth3", 1, 1, lot => YardArt.PhoneBooth(lot, Pal.Metal[4])),
        new("CafeTable", 1, 1, lot => YardArt.CafeTable(lot, Pal.Red)),
        new("CafeTable2", 1, 1, lot => YardArt.CafeTable(lot, Pal.Green)),
        new("CafeTable3", 1, 1, lot => YardArt.CafeTable(lot, Pal.Blue)),
        new("VendingMachine", 1, 1, lot => YardArt.VendingMachine(lot, Pal.Blue, Pal.Red)),
        new("VendingMachine2", 1, 1, lot => YardArt.VendingMachine(lot, Pal.Red, Pal.Cream[3])),
        new("VendingMachine3", 1, 1, lot => YardArt.VendingMachine(lot, Pal.Green.Darker(0.1), Pal.Yellow)),
        new("Bollard", 1, 1, YardArt.Bollard),
        new("Bollard2", 1, 1, lot => YardArt.Bollard(lot, Pal.Red)),
        new("Bollard3", 1, 1, lot => YardArt.Bollard(lot, Pal.Whitewash[4])),
        new("BikeRack", 1, 1, YardArt.BikeRack),
        new("BikeRack2", 1, 1, lot => YardArt.BikeRack(lot, Pal.Blue)),
        new("BikeRack3", 1, 1, lot => YardArt.BikeRack(lot, Pal.Green)),
        new("StopSign", 1, 1, YardArt.StopSign),
        new("TrafficCone", 1, 1, YardArt.TrafficCone),
        new("StreetPlanter", 1, 1, YardArt.StreetPlanter),
        new("StreetPlanter2", 1, 1, YardArt.StreetPlanter2),
        new("StreetPlanter3", 1, 1, YardArt.StreetPlanter3),
        new("Atm", 1, 1, YardArt.Atm),
        new("SandwichBoard", 1, 1, YardArt.SandwichBoard),
        new("SandwichBoard2", 1, 1, lot => YardArt.SandwichBoard(lot, Pal.Yellow)),
        new("SandwichBoard3", 1, 1, lot => YardArt.SandwichBoard(lot, Pal.Pink)),
        new("Pallets", 1, 1, YardArt.Pallets),
        new("Pipes", 2, 1, YardArt.Pipes),
        new("Container", 3, 2, YardArt.Container),
        new("StorageTank", 2, 2, YardArt.StorageTank),
        new("TyrePile", 1, 1, YardArt.TyrePile),
        new("Campfire", 1, 1, YardArt.Campfire),
        new("Tarp", 2, 2, YardArt.Tarp),
        new("ShoppingCart", 1, 1, YardArt.ShoppingCart),
        new("Cardboard", 1, 1, YardArt.Cardboard),
        new("TrashBags", 1, 1, StreetArt.TrashBags),
        new("GarbagePile", 1, 1, StreetArt.GarbagePile),
        new("Litter", 1, 1, StreetArt.Litter),
        new("OverflowingBin", 1, 1, StreetArt.OverflowingBin),
        new("NewsBox", 1, 1, lot => StreetArt.NewsBox(lot, Rgb.Of(58, 88, 150))),
        new("NewsBox2", 1, 1, lot => StreetArt.NewsBox(lot, Rgb.Of(150, 54, 50))),
        new("NewsBox3", 1, 1, lot => StreetArt.NewsBox(lot, Rgb.Of(60, 112, 78))),
        new("SteamVent", 1, 1, StreetArt.SteamVent),
        new("SubwayEntrance", 2, 2, StreetArt.SubwayEntrance),
        new("HotdogCart", 2, 1, StreetArt.HotdogCart),
        new("StreetTree", 1, 1, StreetArt.StreetTree),
        new("JerseyBarrier", 1, 1, StreetArt.JerseyBarrier),
    ];
}
/// <summary>The ground tiles: four looks of each kind, every one an exact 32x16 diamond.</summary>
static class GroundArt
{
    private const int Kinds = 18;

    public static Canvas Atlas()
    {
        Canvas atlas = new(4 * 32, Kinds * 16);
        for (int kind = 0; kind < Kinds; kind++)
        {
            for (int variant = 0; variant < 4; variant++)
            {
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        if (Inside(x, y))
                        {
                            atlas.Set((variant * 32) + x, (kind * 16) + y, Paint(kind, variant, x, y));
                        }
                    }
                }

                Details(atlas, kind, variant, variant * 32, kind * 16);
            }
        }

        return atlas;
    }

    /// <summary>Small things scattered over lawn and wild grass, one to a 32x16 cell.</summary>
    /// <summary>The colours the game paints ponds with: water along the first row, earth along the second.</summary>
    public static Canvas Shore()
    {
        Canvas shades = new(Pal.Water.Length, 2);
        for (int n = 0; n < Pal.Water.Length; n++)
        {
            shades.Set(n, 0, Pal.Water[n]);
            shades.Set(n, 1, Pal.Dirt[n]);
        }

        return shades;
    }

    public static Canvas Decals()
    {
        Canvas atlas = new(8 * 32, 16);
        for (int kind = 0; kind < 8; kind++)
        {
            int left = kind * 32;
            Random rng = new(900 + kind);
            void Dot(int x, int y, Rgb color)
            {
                if (Inside(x, y))
                {
                    atlas.Set(left + x, y, color);
                }
            }

            void Tuft(int x, int y)
            {
                Dot(x, y, Pal.Lawn[0]);
                Dot(x, y - 1, Pal.Lawn[1]);
                Dot(x - 1, y - 2, Pal.Lawn[4]);
                Dot(x + 1, y, Pal.Lawn[0]);
                Dot(x + 2, y - 1, Pal.Lawn[1]);
                Dot(x + 2, y - 2, Pal.Lawn[4]);
                Dot(x + 3, y - 3, Pal.Lawn[4]);
            }

            (int X, int Y) Spot() => (rng.Next(7, 24), rng.Next(5, 12));

            void Scatter(int count, Action<int, int, int> paint)
            {
                for (int n = 0; n < count; n++)
                {
                    (int x, int y) = Spot();
                    paint(n, x, y);
                }
            }

            switch (kind)
            {
                case 0:
                    Tuft(14, 10);
                    break;
                case 1:
                    Tuft(8, 9);
                    Tuft(15, 6);
                    Tuft(21, 9);
                    Tuft(14, 12);
                    break;
                case 2:
                case 3:
                    Rgb petal = kind == 2 ? Rgb.Of(228, 224, 206) : Rgb.Of(226, 196, 82);
                    Scatter(5, (_, x, y) =>
                    {
                        Dot(x, y + 1, Pal.Lawn[0]);
                        Dot(x, y, petal);
                        Dot(x + 1, y, petal.Darker(0.15));
                        if (kind == 2)
                        {
                            Dot(x - 1, y, petal);
                            Dot(x, y - 1, petal);
                            Dot(x, y, Pal.Yellow);
                        }
                    });
                    break;
                case 4:
                    Scatter(6, (n, x, y) =>
                    {
                        Dot(x, y, Pal.Gravel[3 + (n % 2)]);
                        Dot(x + 1, y, Pal.Gravel[1 + (n % 2)]);
                        Dot(x, y + 1, Pal.Lawn[0]);
                        Dot(x + 1, y + 1, Pal.Lawn[0]);
                    });
                    break;
                case 5:
                    Rgb[] leaves = [Rgb.Of(184, 108, 52), Rgb.Of(206, 156, 66), Rgb.Of(150, 70, 42)];
                    Scatter(9, (n, x, y) =>
                    {
                        Rgb leaf = leaves[n % 3];
                        Dot(x, y, leaf);
                        Dot(x + 1, y, leaf.Darker(0.2));
                        Dot(x + (n % 2), y - 1, leaf);
                    });
                    break;
                case 6:
                    for (int y = 0; y < 16; y++)
                    {
                        for (int x = 0; x < 32; x++)
                        {
                            double r = Math.Pow((x - 15.5) / 10.0, 2) + Math.Pow((y - 7.5) / 4.5, 2) + ((Dither.Hash01(x / 2, y, 901) - 0.5) * 0.7);
                            if (r < 0.55 || (r < 1.0 && Dither.Threshold(x, y) > 0.6))
                            {
                                Dot(x, y, Dither.Pick(Pal.Dirt, 2.4 + ((Dither.Hash01(x, y, 902) - 0.5) * 1.4), x, y).Mix(Pal.Lawn[2], 0.35));
                            }
                        }
                    }

                    break;
                default:
                    Scatter(11, (n, _, _) =>
                    {
                        int x = rng.Next(10, 21);
                        int y = rng.Next(5, 11);
                        Dot(x, y, Pal.Lawn[0]);
                        Dot(x - 1, y - 1, Pal.Lawn[4].Lighter(0.08));
                        Dot(x + 1, y - 1, Pal.Lawn[4]);
                        Dot(x, y - 2, n % 5 == 0 ? Rgb.Of(214, 216, 186) : Pal.Lawn[1]);
                    });
                    break;
            }
        }

        return atlas;
    }

    /// <summary>Translucent decals to lay over a ground tile, 8 to a row: rubbish, stains, cracks and soot.</summary>
    public static Canvas Grime()
    {
        Canvas sheet = new(8 * 32, 4 * 16);
        for (int row = 0; row < 4; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                GrimeTile tile = new(1000 + (row * 8) + col);
                GrimeArt.Paint(tile, row, col);
                tile.Flush(sheet, col * 32, row * 16);
            }
        }

        return sheet;
    }

    // City-Builder's diamond, which tiles without gaps or overlaps.
    public static bool Inside(int x, int y)
    {
        if (x < 0 || x >= 32 || y < 0 || y >= 16)
        {
            return false;
        }

        int half = y < 8 ? 2 * (y + 1) : 2 * (16 - y);
        return x >= 16 - half && x < 16 + half;
    }

    // Value noise on a lattice that wraps round the cell; its rim is shared by every variant, so any two tiles meet.
    private static double Noise(double gx, double gy, int kind, int variant)
    {
        const int n = 4;
        double Corner(int i, int j)
        {
            i = ((i % n) + n) % n;
            j = ((j % n) + n) % n;
            return Dither.Hash01(i, j, (kind * 17) + (i == 0 || j == 0 ? 0 : variant + 1));
        }

        double fx = gx * n;
        double fy = gy * n;
        int ix = (int)Math.Floor(fx);
        int iy = (int)Math.Floor(fy);
        double tx = fx - ix;
        double ty = fy - iy;
        double top = (Corner(ix, iy) * (1 - tx)) + (Corner(ix + 1, iy) * tx);
        double bottom = (Corner(ix, iy + 1) * (1 - tx)) + (Corner(ix + 1, iy + 1) * tx);
        return (top * (1 - ty)) + (bottom * ty);
    }

    private static Rgb Asphalt(int variant, int x, int y, double gx, double gy)
    {
        double idx = 2.15 + ((Noise(gx, gy, 2, variant) - 0.5) * 0.7);
        double grain = Dither.Hash01(x, y, 200 + variant);
        idx += grain > 0.93 ? 1.0 : grain < 0.09 ? -0.9 : 0;
        return Dither.Pick(Pal.Asphalt, idx, x, y);
    }

    private static Rgb Paint(int kind, int variant, int x, int y)
    {
        // Cell coordinates of the pixel centre: x along the grid's X axis, y along its Y axis, both 0 to 1.
        double a = (x + 0.5 - 16) / 16.0;
        double b = (y + 0.5) / 8.0;
        double gx = (a + b) / 2;
        double gy = (b - a) / 2;
        double hash = Dither.Hash01(x, y, (kind * 31) + variant);
        switch (kind)
        {
            case 0:
                return Dither.Pick(Pal.Grass, 2.0 + ((Noise(gx, gy, 0, variant) - 0.5) * 2.6) + ((hash - 0.5) * 0.9), x, y);
            case 1:
                return Dither.Pick(Pal.Dirt, 2.0 + ((Noise(gx, gy, 1, variant) - 0.5) * 2.4) + ((hash - 0.5) * 0.9), x, y);
            case 3:
            {
                // Two by two slabs to a cell.
                int u = (int)(gx * 16);
                int v = (int)(gy * 16);
                bool joint = u % 8 == 0 || v % 8 == 0;
                double idx = joint ? 2.6 : 4.0 + ((Dither.Hash01(u / 8, v / 8, 90 + variant) - 0.5) * 0.45) + ((hash - 0.5) * 0.3);
                return Dither.Pick(Pal.Concrete, idx, x, y);
            }

            case 11:
            {
                int row = (int)(gy * 4);
                double along = (gx * 4) + ((row & 1) * 0.5);
                int block = (int)Math.Floor(along);
                bool joint = (gy * 16) - (row * 4) < 1 || (along - block) * 8 < 1;
                double idx = joint ? 1.3 : 2.9 + ((Dither.Hash01(block % 4, row, 91 + variant) - 0.5) * 1.4) + ((hash - 0.5) * 0.3);
                return Dither.Pick(Pal.TanBrick, idx, x, y);
            }

            case 12:
            {
                bool joint = gx * 16 < 1 || gy * 16 < 1;
                double idx = joint ? 1.3 : 2.4 + ((Noise(gx, gy, 12, variant) - 0.5) * 1.3) + ((hash - 0.5) * 0.7);
                return Dither.Pick(Pal.Concrete, idx, x, y);
            }

            case 13:
                return Dither.Pick(Pal.Water, 1.7 + ((Noise(gx, gy, 13, variant) - 0.5) * 2.2) + ((hash - 0.5) * 0.25), x, y);
            case 14:
                return Dither.Pick(Pal.Gravel, 2.0 + ((Noise(gx, gy, 14, variant) - 0.5) * 1.2) + ((hash - 0.5) * 2.6), x, y);
            case 15:
            {
                // Mowing stripes, two to a cell.
                double stripe = ((int)Math.Floor(gy * 2) & 1) == 0 ? 0.35 : -0.3;
                return Dither.Pick(Pal.Lawn, 2.35 + stripe + ((Noise(gx, gy, 15, variant) - 0.5) * 0.8) + ((hash - 0.5) * 0.7), x, y);
            }

            case 16:
                return Dither.Pick(Pal.Soil, 2.0 + ((Noise(gx, gy, 16, variant) - 0.5) * 2.0) + ((hash - 0.5) * 1.2), x, y);
            default:
                break;
        }

        // Everything else is asphalt with paint on it. Steps count one pixel rows in from an edge of the cell.
        Rgb road = Asphalt(variant, x, y, gx, gy);
        Rgb yellow = hash > 0.86 ? Rgb.Of(184, 148, 70) : Rgb.Of(212, 170, 72);
        Rgb white = hash > 0.86 ? Rgb.Of(176, 170, 156) : Rgb.Of(208, 202, 186);
        int fromY = (int)Math.Floor((1 - gy) * 16);
        int fromX = (int)Math.Floor((1 - gx) * 16);
        return kind switch
        {
            4 when fromY is 0 or 2 => yellow,
            5 when fromX is 0 or 2 => yellow,
            6 when fromY == 0 && gx >= 0.22 && gx < 0.72 => white,
            7 when fromX == 0 && gy >= 0.22 && gy < 0.72 => white,
            8 when ((int)Math.Floor(gy * 8) & 1) == 0 && gx >= 0.12 && gx < 0.88 => white,
            9 when ((int)Math.Floor(gx * 8) & 1) == 0 && gy >= 0.12 && gy < 0.88 => white,
            // Set in from the edge: the next cell is drawn over the outermost pixels, which would leave the line dotted.
            10 when (int)Math.Floor((1 - gx) * 32) is 1 or 2 => white,
            _ => road,
        };
    }

    private static void Details(Canvas atlas, int kind, int variant, int ox, int oy)
    {
        Random rng = new((kind * 101) + variant + 5);
        void Dot(int x, int y, Rgb color)
        {
            if (Inside(x, y))
            {
                atlas.Set(ox + x, oy + y, color);
            }
        }

        (int X, int Y) Spot() => (rng.Next(6, 26), rng.Next(4, 12));

        switch (kind)
        {
            case 0:
                for (int n = 0; n < 4 + variant; n++)
                {
                    (int x, int y) = Spot();
                    Dot(x, y, Pal.Grass[0]);
                    Dot(x, y - 1, Pal.Grass[1]);
                    Dot(x + 1, y - 2, Pal.Grass[4]);
                    Dot(x + 2, y, Pal.Grass[0]);
                    Dot(x + 2, y - 1, Pal.Grass[4]);
                }

                if (variant == 3)
                {
                    for (int n = 0; n < 4; n++)
                    {
                        (int x, int y) = Spot();
                        Dot(x, y, n % 2 == 0 ? Rgb.Of(226, 214, 170) : Rgb.Of(206, 170, 190));
                    }
                }

                break;
            case 1:
            case 16:
                for (int n = 0; n < 3 + variant; n++)
                {
                    (int x, int y) = Spot();
                    Rgb[] ramp = kind == 1 ? Pal.Dirt : Pal.Soil;
                    Dot(x, y, ramp[4].Lighter(0.15));
                    Dot(x + 1, y, ramp[4]);
                    Dot(x, y + 1, ramp[0]);
                    Dot(x + 1, y + 1, ramp[0]);
                }

                break;
            case 2:
                if (variant >= 2)
                {
                    // A crack, or a tarred patch.
                    (int x, int y) = (rng.Next(9, 18), rng.Next(6, 9));
                    for (int n = 0; n < 7; n++)
                    {
                        Dot(x + n, y + (variant == 2 ? (n + 1) / 3 : 0), Pal.Asphalt[0]);
                        if (variant == 3 && n is > 0 and < 6)
                        {
                            Dot(x + n, y + 1, Pal.Asphalt[1]);
                        }
                    }
                }

                break;
            case 13:
                for (int n = 0; n < 3; n++)
                {
                    (int x, int y) = Spot();
                    Dot(x, y, Pal.Water[4]);
                    Dot(x + 1, y, Pal.Water[4]);
                    Dot(x + 2, y, Pal.Water[3]);
                    Dot(x - 1, y + 1, Pal.Water[3]);
                }

                break;
            case 14:
                for (int n = 0; n < 8; n++)
                {
                    (int x, int y) = Spot();
                    Dot(x, y, Pal.Gravel[4].Lighter(0.2));
                    Dot(x, y + 1, Pal.Gravel[0]);
                }

                break;
            case 15:
                if (variant == 2)
                {
                    for (int n = 0; n < 5; n++)
                    {
                        (int x, int y) = Spot();
                        Dot(x, y, Rgb.Of(220, 208, 130));
                    }
                }

                break;
            default:
                break;
        }
    }
}

/// <summary>
/// Rooms seen from inside: floors, the two back walls and the furniture. The order of the floor styles, wall
/// styles and pieces must match FloorStyle, WallStyle and FurnitureKind in the game.
/// </summary>
static class Interiors
{
    private const int FloorStyles = 9;
    private const int WallStyles = 10;
    private const int WallHeight = 38;
    private const int WallLooks = 8;
    private const int PieceColumns = 8;
    private const int PieceWidth = 64;
    private const int PieceHeight = 80;

    /// <summary>One row for each floor style, four looks of each, every one a 32x16 diamond.</summary>
    public static Canvas Floors()
    {
        Canvas atlas = new(4 * 32, FloorStyles * 16);
        for (int style = 0; style < FloorStyles; style++)
        {
            for (int variant = 0; variant < 4; variant++)
            {
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        if (!GroundArt.Inside(x, y))
                        {
                            continue;
                        }

                        double across = (x + 0.5 - 16) / 16.0;
                        double down = (y + 0.5) / 8.0;
                        double gx = Math.Clamp((down + across) / 2, 0, 0.999);
                        double gy = Math.Clamp((down - across) / 2, 0, 0.999);
                        atlas.Set((variant * 32) + x, (style * 16) + y, Floor(style, variant, gx, gy, (variant * 32) + x, (style * 16) + y));
                    }
                }
            }
        }

        return atlas;
    }

    private static Rgb Floor(int style, int variant, double gx, double gy, int x, int y)
    {
        double grain = Dither.Hash01(x, y, 71 + variant) - 0.5;
        switch (style)
        {
            case 0:
            {
                // Boards running along x, three to a cell, each with a joint somewhere.
                int board = (int)(gy * 3);
                double inBoard = (gy * 3) - board;
                double joint = Dither.Hash01(board, variant, 5);
                double index = 3.0 + ((Dither.Hash01(board, variant, 9) - 0.5) * 0.9) + (grain * 0.5);
                if (inBoard < 0.14 || Math.Abs(gx - joint) < 0.035)
                {
                    index -= 1.1;
                }

                return Dither.Pick(Pal.Wood, index, x, y);
            }

            case 1:
            {
                bool dark = (((int)(gx * 2)) + ((int)(gy * 2))) % 2 == 0;
                return dark ? Dither.Pick(Pal.Sage, 2.4 + (grain * 0.4), x, y) : Dither.Pick(Pal.Cream, 3.6 + (grain * 0.4), x, y);
            }

            case 2:
                return Dither.Pick(Pal.RedRoof, 2.0 + (grain * 1.1), x, y);
            case 3:
                return Dither.Pick(Pal.Slate, 2.4 + (grain * 1.1), x, y);
            case 4:
            {
                double index = 2.2 + (grain * 0.8) + ((Dither.Hash01((int)(gx * 3), (int)(gy * 3), variant) - 0.5) * 0.4);
                if (variant == 3 && Math.Abs(gx - 0.3 - (gy * 0.4)) < 0.03 && gy < 0.7)
                {
                    index -= 1.2;
                }

                return Dither.Pick(Pal.Concrete, index, x, y);
            }

            case 5:
            {
                bool grout = (gx * 2) % 1 < 0.1 || (gy * 2) % 1 < 0.1;
                return Dither.Pick(Pal.Whitewash, (grout ? 1.8 : 3.6) + (grain * 0.3), x, y);
            }

            case 6:
            {
                bool dark = (((int)(gx + 0.001)) + ((int)gy)) % 2 == 0;
                double vein = Math.Abs(Math.Sin((gx * 7) + (gy * 3) + (variant * 2) + (Math.Sin(gy * 9) * 0.8)));
                bool grout = gx < 0.06 || gy < 0.06;
                double index = (dark ? 3.6 : 4.2) - (vein < 0.12 ? 0.9 : 0) - (grout ? 1.2 : 0) + (grain * 0.3);
                return Dither.Pick(Pal.Cream, index, x, y);
            }

            case 7:
            case 8:
            {
                int row = (int)(gy * 2);
                double shifted = (gx * 2) + (row * 0.5) + (variant * 0.25);
                int block = (int)shifted;
                bool seam = (gy * 2) - row < 0.11 || shifted - block < 0.11;
                double index = 2.6 + ((Dither.Hash01(block, row, variant + (style * 4)) - 0.5) * 1.0) - (seam ? 1.3 : 0) + (grain * 0.5);
                if (style == 7)
                {
                    return Dither.Pick(Pal.GreyStone, index, x, y);
                }

                return !seam && Dither.Hash01(x, y, 97) > 0.985 ? Pal.Purple : Dither.Pick(Pal.BlackStone, index, x, y);
            }

            default:
                return Pal.Black;
        }
    }

    /// <summary>
    /// One row for each wall style. Each wall piece is one cell long (16 pixels): plain, window, picture, clock,
    /// shelf, board, mirror and poster for the wall that runs down to the right, then the same for the wall that
    /// runs down to the left. The order must match WallLook in the game.
    /// </summary>
    public static Canvas Walls()
    {
        int tall = WallHeight + 8;
        Canvas atlas = new(WallLooks * 2 * 16, WallStyles * tall);
        for (int style = 0; style < WallStyles; style++)
        {
            for (int column = 0; column < WallLooks * 2; column++)
            {
                bool leftward = column >= WallLooks;
                int variant = column % WallLooks;
                for (int i = 0; i < 16; i++)
                {
                    int bottom = WallHeight + ((leftward ? 15 - i : i) / 2) + 1;
                    for (int v = 0; v < WallHeight; v++)
                    {
                        int x = (column * 16) + i;
                        int y = (style * tall) + bottom - v - 1;
                        Rgb color = Wall(style, variant, i, v, x, y);
                        // The wall that runs down to the left faces away from the light.
                        atlas.Set(x, y, leftward ? color.Darker(0.16) : color);
                    }
                }
            }
        }

        return atlas;
    }

    private static Rgb Wall(int style, int variant, int u, int v, int x, int y)
    {
        // A tent's side: seams and a ridge pole, and nothing to hang a window or a picture on.
        if (style == 9)
        {
            double fold = u % 16 is 0 ? -1.2 : u % 16 is 1 ? 0.5 : 0;
            double sag = v >= WallHeight - 3 ? -1.6 : v < 4 ? -0.8 : 0;
            return Dither.Pick(Pal.Cream, 1.9 + fold + sag + ((Dither.Hash01(x, y, 61) - 0.5) * 0.5), x, y);
        }

        if (v >= WallHeight - 3)
        {
            return v == WallHeight - 3 ? Pal.Outline : Dither.Pick(Pal.Weathered, v == WallHeight - 1 ? 4.4 : 3.2, x, y);
        }

        if (variant == 1 && u is >= 2 and <= 13 && v is >= 13 and <= 28)
        {
            if (u is 2 or 13 || v is 13 or 28)
            {
                return Pal.Wood[2];
            }

            if (u is 7 or 8 || v == 21)
            {
                return Pal.Wood[3];
            }

            return u + v is >= 28 and <= 30 ? Pal.Sky.Lighter(0.35) : v > 21 ? Pal.Sky : Pal.Reflect;
        }

        if (variant == 2 && u is >= 4 and <= 11 && v is >= 17 and <= 27)
        {
            if (u is 4 or 11 || v is 17 or 27)
            {
                return style == 8 ? Pal.CultGold : Pal.Wood[1];
            }

            if (style == 8)
            {
                int d = Math.Abs(u - 7) + Math.Abs(v - 22);
                return d <= 1 ? Pal.CultGold : Pal.Crimson[2];
            }

            return v < 21 ? Pal.Green : u is 6 or 7 && v < 24 ? Pal.Wood[2] : Pal.Sky;
        }

        if (Hung(variant, u, v) is Rgb hung)
        {
            return hung;
        }

        if (v < 3)
        {
            return Dither.Pick(Pal.Wood, v == 2 ? 3.0 : 1.6, x, y);
        }

        double grain = Dither.Hash01(x, y, 43) - 0.5;
        double shade = v < 6 ? -0.5 : 0;
        switch (style)
        {
            case 0:
                return Dither.Pick(Pal.Cream, 3.6 + shade + (grain * 0.4), x, y);
            case 1:
                return Dither.Pick(Pal.Sage, (u % 6 < 3 ? 4.0 : 3.3) + shade + (grain * 0.2), x, y);
            case 2:
            {
                bool dot = (u + 2) % 6 == 0 && (v % 8) is 2 or 3;
                return Dither.Pick(Pal.BlueSiding, (dot ? 5.0 : 3.6) + shade + (grain * 0.3), x, y);
            }

            case 3:
            {
                int row = v / 3;
                bool mortar = v % 3 == 0 || (u + ((row & 1) * 4)) % 8 == 0;
                return Dither.Pick(Pal.Brick, (mortar ? 1.6 : 3.0 + ((Dither.Hash01((x + ((row & 1) * 4)) / 8, row, 3) - 0.5) * 1.1)) + shade, x, y);
            }

            case 4:
            {
                if (v > 15)
                {
                    return Dither.Pick(Pal.Cream, 3.2 + (grain * 0.3), x, y);
                }

                double index = v >= 14 ? 4.2 : u % 8 == 0 ? 1.4 : u % 8 == 1 ? 3.6 : 2.8;
                return Dither.Pick(Pal.Wood, index + shade + (grain * 0.4), x, y);
            }

            case 5:
            {
                if (v > 19)
                {
                    return Dither.Pick(Pal.Sage, 4.6 + (grain * 0.3), x, y);
                }

                bool grout = v % 5 == 0 || u % 5 == 0;
                return Dither.Pick(Pal.Whitewash, (grout ? 2.2 : 4.4) + shade, x, y);
            }

            case 6:
                return Dither.Pick(Pal.Concrete, (u == 0 || v == 19 ? 1.8 : 2.9) + shade + (grain * 0.7), x, y);
            case 7:
            case 8:
            {
                int row = v / 6;
                bool seam = v % 6 == 0 || (u + ((row & 1) * 5)) % 10 == 0;
                Rgb[] ramp = style == 7 ? Pal.GreyStone : Pal.BlackStone;
                double index = (seam ? 1.2 : 2.9 + ((Dither.Hash01((x + ((row & 1) * 5)) / 10, row, style) - 0.5) * 0.9)) + shade;
                return Dither.Pick(ramp, index + (grain * 0.3), x, y);
            }

            default:
                return Pal.Black;
        }
    }

    // What hangs on a stretch of wall besides windows and pictures, in its own pixels along and up.
    private static Rgb? Hung(int variant, int u, int v)
    {
        switch (variant)
        {
            case 3:
            {
                double r = Math.Sqrt(((u - 7.5) * (u - 7.5)) + ((v - 25.0) * (v - 25.0)));
                if (r > 5.2)
                {
                    return null;
                }

                if (r > 3.9)
                {
                    return Pal.Wood[1];
                }

                return (u == 7 && v is >= 25 and <= 28) || (v == 25 && u is >= 7 and <= 10) ? Pal.Black : Pal.White;
            }

            case 4:
            {
                if (u is < 1 or > 14)
                {
                    return null;
                }

                if (v is 17 or 25)
                {
                    return Pal.Wood[3];
                }

                if (v is 16 or 24)
                {
                    return Pal.Wood[1];
                }

                if (v is >= 18 and <= 21 && u % 4 != 0)
                {
                    return u < 5 ? Pal.Terracotta[3] : u < 9 ? Pal.Chrome[3] : Pal.Teal;
                }

                return v is >= 26 and <= 30 && u % 3 != 0 && v - 26 < 2 + (u % 5) ? (u < 8 ? Pal.Red : Pal.Gold) : null;
            }

            case 5:
            {
                if (u is < 1 or > 14 || v is < 14 or > 29)
                {
                    return null;
                }

                if (u is 1 or 14 || v is 14 or 29)
                {
                    return Pal.Wood[3];
                }

                bool chalk = v is 18 or 22 or 26 && u > 2 && u < 5 + ((v * 3) % 9);
                return chalk ? Pal.White : Pal.Green.Darker(0.35);
            }

            case 6:
            {
                if (u is < 4 or > 11 || v is < 13 or > 30)
                {
                    return null;
                }

                if (u is 4 or 11 || v is 13 or 30)
                {
                    return Pal.Chrome[2];
                }

                return u + v is >= 28 and <= 30 ? Pal.White : Pal.Sky.Lighter(0.15);
            }

            case 7:
            {
                if (u is < 3 or > 12 || v is < 12 or > 29)
                {
                    return null;
                }

                if (v is >= 24 and <= 26 && u is >= 5 and <= 10)
                {
                    return Pal.Black;
                }

                return Math.Abs(u - 7.5) + Math.Abs(v - 18) < 4 ? Pal.Yellow : u is 3 or 12 || v is 12 or 29 ? Pal.White : Pal.Teal;
            }

            default:
                return null;
        }
    }

    // Every piece is drawn facing down-left, along x; the game mirrors it to stand along the other wall.
    private static readonly (int W, int D, Action<Scene> Draw)[] Pieces =
    [
        (2, 1, Counter),
        (1, 1, Register),
        (1, 1, Table),
        (2, 1, LongTable),
        (1, 1, Chair),
        (1, 1, Stool),
        (2, 1, Booth),
        (2, 1, Sofa),
        (1, 1, Armchair),
        (1, 2, s => Bed(s, Pal.Crimson[3] with { Tag = 0 })),
        (1, 2, s => Bed(s, Pal.Whitewash[4])),
        (2, 1, Desk),
        (1, 1, SchoolDesk),
        (2, 1, Bookshelf),
        (2, 1, Goods),
        (1, 1, Cabinet),
        (2, 1, Lockers),
        (1, 1, Fridge),
        (1, 1, Stove),
        (1, 1, Sink),
        (1, 1, Washer),
        (1, 1, Television),
        (1, 1, Plant),
        (1, 1, Jukebox),
        (2, 2, PoolTable),
        (3, 1, Pew),
        (2, 1, Altar),
        (1, 1, Pulpit),
        (1, 1, Bars),
        (2, 1, Vault),
        (1, 1, Boxes),
        (2, 2, CarLift),
        (2, 2, Press),
        (2, 2, Machine),
        (2, 1, Workbench),
        (2, 1, RadioDesk),
        (2, 1, Sorter),
        (2, 2, Rug),
        (1, 1, Speaker),
        (2, 2, DanceFloor),
        (1, 1, Flag),
        (1, 1, Pole),
        (1, 1, Mat),
        (2, 1, BottleShelf),
        (1, 1, CandleStand),
        (1, 1, DeskStool),
        (1, 2, StairsUp),
        (1, 2, StairsDown),
        (3, 1, Screen),
        (2, 1, WeightBench),
        (2, 1, Bathtub),
        (1, 1, Toilet),
        (1, 1, Shower),
        (2, 1, Wardrobe),
        (2, 1, Dresser),
        (1, 1, Nightstand),
        (1, 1, FloorLamp),
        (1, 1, CoffeeTable),
        (2, 1, KitchenCounter),
        (2, 1, Fireplace),
        (2, 1, Piano),
        (1, 1, GrandfatherClock),
        (2, 1, Aquarium),
        (1, 1, Statue),
        (1, 1, Basket),
        (1, 1, TrashBin),
        (1, 1, CoatRack),
        (1, 1, VendingMachine),
        (1, 1, WaterCooler),
        (2, 1, ParkSeat),
        (2, 1, Mailboxes),
        (1, 1, RopePost),
        (1, 1, CashMachine),
        (2, 1, Cooler),
        (2, 1, Produce),
        (2, 1, ClothesRail),
        (2, 1, DisplayCase),
        (1, 1, ShoppingCart),
        (1, 1, Cask),
        (2, 2, LoadedPallet),
        (1, 1, ToolChest),
        (1, 1, TyreStack),
        (1, 2, Forklift),
        (3, 1, FireTruck),
        (1, 1, Arcade),
        (1, 1, Popcorn),
        (1, 2, Treadmill),
        (1, 1, PunchingBag),
        (2, 1, Dumbbells),
        (1, 1, Copier),
        (1, 1, Globe),
        (1, 1, Monitor),
        (2, 1, Curtain),
        (1, 1, Safe),
        (1, 1, EquipmentRack),
        (2, 1, Conveyor),
        (2, 1, Organ),
        (1, 1, Font),
        (1, 1, Palm),
        (2, 2, BlueRug),
        (1, 1, Runner),
        (1, 1, Toys),
        (1, 1, Luggage),
        (2, 2, DoubleBed),
        (3, 1, s => ScreenSection(s, true, false)),
        (3, 1, s => ScreenSection(s, false, false)),
        (3, 1, s => ScreenSection(s, false, true)),
        (3, 1, s => Seats(s, 3, false)),
        (2, 1, s => Seats(s, 2, false)),
        (1, 1, s => Seats(s, 1, false)),
        (3, 1, s => Seats(s, 3, true)),
        (2, 1, s => Seats(s, 2, true)),
        (1, 1, s => Seats(s, 1, true)),
        (2, 1, StorageRack),
        (1, 1, ToiletStall),
    ];

    /// <summary>
    /// The furniture, eight to a row, each in a 64x80 box: its footprint is centred across the box and its
    /// lowest corner lies four pixels above the bottom.
    /// </summary>
    public static Canvas Furniture()
    {
        Canvas atlas = new(PieceColumns * PieceWidth, ((Pieces.Length + PieceColumns - 1) / PieceColumns) * PieceHeight);
        for (int index = 0; index < Pieces.Length; index++)
        {
            (int w, int d, Action<Scene> draw) = Pieces[index];
            int height = ((w + d) * 8) + 64;
            Scene scene = new(w, d, height);
            draw(scene);
            if (draw != Rug && draw != DanceFloor && draw != Mat && draw != BlueRug && draw != Runner)
            {
                scene.Canvas.SelectiveOutline(Pal.Outline, 0.55);
            }

            int left = ((index % PieceColumns) * PieceWidth) + ((PieceWidth - ((w + d) * 16)) / 2);
            int top = ((index / PieceColumns) * PieceHeight) + PieceHeight - 4 - height;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < (w + d) * 16; x++)
                {
                    if (scene.Canvas.IsOpaque(x, y))
                    {
                        atlas.Set(left + x, top + y, scene.Canvas.Get(x, y));
                    }
                }
            }

            atlas.Lose(scene.Canvas.Clipped);
        }

        return atlas;
    }

    private static readonly (int W, int D, Action<Scene, int> Draw)[] Animated =
    [
        (2, 1, Fireplace),
        (1, 1, CandleStand),
        (1, 1, Television),
        (2, 1, Aquarium),
        (1, 1, Jukebox),
        (1, 1, Arcade),
        (1, 1, Monitor),
        (1, 1, GrandfatherClock),
        (1, 1, Washer),
        (1, 1, Font),
        (1, 1, Stove),
    ];

    /// <summary>
    /// The frames of every animated piece, seven to a row in the order of <see cref="Animated"/>, each in the same kind of box as the furniture. The last frame is the piece switched off.
    /// </summary>
    public static Canvas Animations()
    {
        int frames = 7;
        Canvas atlas = new(frames * PieceWidth, Animated.Length * PieceHeight);
        for (int row = 0; row < Animated.Length; row++)
        {
            (int w, int d, Action<Scene, int> draw) = Animated[row];
            for (int frame = 0; frame < frames; frame++)
            {
                int height = ((w + d) * 8) + 64;
                Scene scene = new(w, d, height);
                draw(scene, frame);
                scene.Canvas.SelectiveOutline(Pal.Outline, 0.55);
                int left = (frame * PieceWidth) + ((PieceWidth - ((w + d) * 16)) / 2);
                int top = (row * PieceHeight) + PieceHeight - 4 - height;
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < (w + d) * 16; x++)
                    {
                        if (scene.Canvas.IsOpaque(x, y))
                        {
                            atlas.Set(left + x, top + y, scene.Canvas.Get(x, y));
                        }
                    }
                }

                atlas.Lose(scene.Canvas.Clipped);
            }
        }

        return atlas;
    }

    private static void Legs(Scene s, double x0, double y0, double x1, double y1, int height, Rgb color)
    {
        s.Post(x0, y0, 0, height, color);
        s.Post(x1, y0, 0, height, color);
        s.Post(x0, y1, 0, height, color);
        s.Post(x1, y1, 0, height, color);
    }

    // A lit picture in a dark frame, high enough to be seen over the seats.
    private static void Screen(Scene s)
    {
        s.Box(0.1, 0.1, 0, 0.35, 0.3, 6, Pal.Iron[1]);
        s.Box(2.65, 0.1, 0, 2.9, 0.3, 6, Pal.Iron[1]);
        s.Box(0.05, 0.1, 6, 2.95, 0.22, 36, Pal.Iron[0]);
        for (int z = 9; z < 34; z++)
        {
            s.Line(0.18, 0.22, z, 2.82, 0.22, z, z > 25 ? Pal.Sky : z > 17 ? Pal.Reflect : z > 13 ? Pal.Blue : Pal.Teal);
        }

        for (int z = 13; z < 22; z++)
        {
            s.Line(1.3, 0.22, z, 1.7 - ((z - 13) * 0.03), 0.22, z, Pal.Iron[2]);
        }
    }

    // One section of a single wide picture: the ends close it in, and the middle runs on into the next.
    private static void ScreenSection(Scene s, bool first, bool last)
    {
        double from = first ? 0.05 : 0.0;
        double to = last ? 2.95 : 3.0;
        s.Box(from, 0.1, 6, to, 0.22, 36, Pal.Iron[0]);
        if (first)
        {
            s.Box(0.1, 0.1, 0, 0.35, 0.3, 6, Pal.Iron[1]);
        }

        if (last)
        {
            s.Box(2.65, 0.1, 0, 2.9, 0.3, 6, Pal.Iron[1]);
        }

        for (int z = 9; z < 34; z++)
        {
            s.Line(first ? 0.18 : 0.0, 0.22, z, last ? 2.82 : 3.0, 0.22, z, z > 25 ? Pal.Sky : z > 17 ? Pal.Reflect : z > 13 ? Pal.Blue : Pal.Teal);
        }
    }

    // Cinema seats in a row, drawn in two layers so that whoever sits is drawn between them: the cushions and arms,
    // then the backs, which stand nearer the viewer.
    private static void Seats(Scene s, int width, bool backs)
    {
        for (int i = 0; i < width; i++)
        {
            if (backs)
            {
                s.Box(i + 0.08, 0.66, 6, i + 0.92, 0.78, 24, Pal.BarnRed[2]);
                s.Box(i + 0.12, 0.66, 24, i + 0.88, 0.76, 27, Pal.BarnRed[3]);
            }
            else
            {
                s.Box(i + 0.1, 0.2, 0, i + 0.9, 0.62, 4, Pal.Iron[1]);
                s.Box(i + 0.12, 0.2, 4, i + 0.88, 0.62, 7, Pal.BarnRed[2]);
            }
        }

        if (!backs)
        {
            for (int edge = 0; edge <= width; edge++)
            {
                double x = Math.Clamp(edge - 0.07, 0.0, width - 0.14);
                s.Box(x, 0.2, 0, x + 0.14, 0.7, 11, Pal.Iron[2]);
            }
        }
    }

    // A tall steel shelving bay with crates on its beams.
    private static void StorageRack(Scene s)
    {
        Rgb upright = Pal.Blue.Darker(0.2);
        foreach (double x in new[] { 0.02, 1.9 })
        {
            foreach (double y in new[] { 0.12, 0.8 })
            {
                s.Box(x, y, 0, x + 0.08, y + 0.08, 46, upright);
            }
        }

        Rgb[] cargo = [Pal.Wood[1], Pal.Wood[2], Pal.Wood[2], Pal.Whitewash[2], Pal.Terracotta[2], Pal.Wood[3]];
        foreach (int level in new[] { 2, 16, 30 })
        {
            s.Box(0.02, 0.12, level, 1.98, 0.2, level + 2, Pal.Orange);
            s.Box(0.02, 0.8, level, 1.98, 0.88, level + 2, Pal.Orange);
            double gx = 0.12;
            for (int n = 0; gx < 1.6; n++)
            {
                double right = Math.Min(gx + 0.35 + (Dither.Hash01(n, level, 41) * 0.35), 1.88);
                int tall = 8 + (int)(Dither.Hash01(n, level, 43) * 5);
                double deep = 0.45 + (Dither.Hash01(n, level, 47) * 0.2);
                Rgb color = cargo[(int)(Dither.Hash01(n, level, 53) * cargo.Length)];
                s.Box(gx, 0.22, level + 2, right, 0.22 + deep, level + 2 + tall, color);
                s.Line(gx + 0.02, 0.22 + deep, level + 2 + (tall / 2), right - 0.02, 0.22 + deep, level + 2 + (tall / 2), color.Darker(0.3));
                gx = right + 0.05;
            }
        }

        s.Box(0.02, 0.12, 44, 1.98, 0.2, 46, Pal.Orange);
    }

    // A toilet in its own stall: panels at either side and a door standing clear of the floor.
    private static void ToiletStall(Scene s)
    {
        s.Box(0.3, 0.12, 0, 0.7, 0.3, 16, Pal.Whitewash[3]);
        s.Drum(0.5, 0.55, 3, 0, 5, Pal.Whitewash[2]);
        s.Drum(0.5, 0.55, 5.5, 5, 8, Pal.Whitewash[4], Pal.White);
        s.Disc(0.5, 0.55, 8, 3.5, (_, _, _) => Pal.Sky);
        s.Box(0.0, 0.04, 2, 0.06, 0.94, 38, Pal.Slate[3]);
        s.Box(0.94, 0.04, 2, 1.0, 0.94, 38, Pal.Slate[3]);
        s.Box(0.06, 0.88, 5, 0.94, 0.94, 32, Pal.Teal.Darker(0.15));
        s.Line(0.15, 0.94, 19, 0.85, 0.94, 19, Pal.Teal.Darker(0.4));
        s.Dot(0.78, 0.94, 18, 0, 0, Pal.Chrome[4]);
    }

    private static void WeightBench(Scene s)
    {
        Legs(s, 0.5, 0.35, 1.5, 0.65, 5, Pal.Iron[2]);
        s.Box(0.4, 0.3, 5, 1.6, 0.7, 7, Pal.Red);
        s.Post(0.35, 0.2, 0, 16, Pal.Chrome[2], 2);
        s.Post(1.65, 0.2, 0, 16, Pal.Chrome[2], 2);
        s.Line(0.05, 0.2, 16, 1.95, 0.2, 16, Pal.Chrome[4]);
        foreach (double gx in new[] { 0.12, 0.24, 1.76, 1.88 })
        {
            s.Box(gx - 0.05, 0.1, 12, gx + 0.05, 0.3, 20, Pal.Iron[1]);
        }
    }

    private static void Counter(Scene s)
    {
        s.Box(0.05, 0.2, 0, 1.95, 0.8, 10, Pal.Wood[2]);
        s.Box(0.0, 0.15, 10, 2.0, 0.87, 12, Pal.Wood[4]);
        s.Line(0.1, 0.8, 5, 1.9, 0.8, 5, Pal.Wood[3]);
    }

    private static void Register(Scene s)
    {
        s.Box(0.0, 0.2, 0, 1.0, 0.8, 10, Pal.Wood[2]);
        s.Box(0.0, 0.15, 10, 1.0, 0.87, 12, Pal.Wood[4]);
        s.Box(0.3, 0.3, 12, 0.7, 0.65, 17, Pal.Metal[2]);
        s.Box(0.38, 0.34, 17, 0.62, 0.46, 21, Pal.Iron[3]);
    }

    private static void Table(Scene s)
    {
        s.Post(0.5, 0.5, 0, 9, Pal.Iron[2], 2);
        s.Disc(0.5, 0.5, 10, 10, (_, _, r) => r > 0.8 ? Pal.Wood[2] : Pal.Wood[4]);
        s.Disc(0.5, 0.5, 11, 10, (_, _, r) => r > 0.85 ? Pal.Wood[3] : Pal.Wood[4]);
        s.Drum(0.42, 0.5, 2, 11, 14, Pal.White);
    }

    private static void LongTable(Scene s)
    {
        Legs(s, 0.2, 0.2, 1.8, 0.8, 9, Pal.Wood[1]);
        s.Box(0.1, 0.1, 9, 1.9, 0.9, 11, Pal.Wood[3]);
        s.Drum(0.6, 0.5, 3, 11, 12, Pal.White);
        s.Drum(1.4, 0.5, 3, 11, 12, Pal.White);
    }

    private static void Chair(Scene s)
    {
        Legs(s, 0.32, 0.32, 0.68, 0.68, 5, Pal.Wood[1]);
        s.Box(0.28, 0.28, 5, 0.72, 0.72, 7, Pal.Wood[3]);
        s.Box(0.28, 0.28, 7, 0.72, 0.38, 15, Pal.Wood[2]);
    }

    private static void Stool(Scene s)
    {
        s.Post(0.5, 0.5, 0, 8, Pal.Chrome[2], 2);
        s.Drum(0.5, 0.5, 2, 0, 1, Pal.Chrome[1]);
        s.Drum(0.5, 0.5, 5, 8, 11, Pal.Red);
    }

    private static void DeskStool(Scene s)
    {
        // Toward the desk, which stands behind it.
        s.Post(0.5, 0.3, 0, 4, Pal.Iron[2], 2);
        s.Drum(0.5, 0.3, 2, 0, 1, Pal.Iron[1]);
        s.Drum(0.5, 0.3, 4, 4, 6, Pal.Iron[3]);
    }

    private static void StairsUp(Scene s)
    {
        // Climbing away from its foot at the front, the farthest and highest tread drawn first.
        for (int step = 5; step >= 0; step--)
        {
            double front = 2.0 - (step / 3.0);
            s.Box(0.12, front - (1.0 / 3.0), 0, 0.88, front, (step + 1) * 5, step % 2 == 0 ? Pal.Wood[3] : Pal.Wood[2]);
        }

        s.Post(0.88, 1.9, 5, 17, Pal.Wood[1], 2);
        s.Post(0.88, 0.15, 30, 42, Pal.Wood[1], 2);
        s.Line(0.88, 1.9, 16, 0.88, 0.15, 41, Pal.Wood[4]);
    }

    private static void StairsDown(Scene s)
    {
        // A well in the floor, darker the farther down, with a rail round all but the side it is entered from.
        for (int step = 0; step < 6; step++)
        {
            double front = 1.95 - (step * 0.3);
            s.Quad(0.1, front - 0.3, 0.9, front, 0, Pal.Wood[2].Darker(step * 0.14));
        }

        s.Line(0.08, 0.1, 0, 0.08, 1.95, 0, Pal.Wood[0]);
        s.Line(0.92, 0.1, 0, 0.92, 1.95, 0, Pal.Wood[0]);
        foreach ((double x, double y) in new[] { (0.08, 0.1), (0.92, 0.1), (0.08, 1.0), (0.92, 1.0), (0.08, 1.9), (0.92, 1.9) })
        {
            s.Post(x, y, 0, 11, Pal.Wood[1]);
        }

        s.Line(0.08, 0.1, 11, 0.92, 0.1, 11, Pal.Wood[4]);
        s.Line(0.08, 0.1, 11, 0.08, 1.9, 11, Pal.Wood[4]);
        s.Line(0.92, 0.1, 11, 0.92, 1.9, 11, Pal.Wood[4]);
    }

    private static void Booth(Scene s)
    {
        s.Box(0.05, 0.1, 0, 1.95, 0.35, 18, Pal.Red);
        s.Box(0.05, 0.35, 0, 1.95, 0.8, 6, Pal.Red.Darker(0.2));
        s.Line(0.05, 0.35, 13, 1.95, 0.35, 13, Pal.Red.Lighter(0.2));
    }

    private static void Sofa(Scene s)
    {
        Rgb cloth = Pal.Sage[2];
        s.Box(0.1, 0.1, 0, 1.9, 0.35, 15, cloth);
        s.Box(0.1, 0.35, 0, 0.3, 0.85, 10, cloth);
        s.Box(0.3, 0.35, 0, 1.0, 0.82, 6, cloth.Lighter(0.1));
        s.Box(1.0, 0.35, 0, 1.7, 0.82, 6, cloth.Lighter(0.1));
        s.Box(1.7, 0.35, 0, 1.9, 0.85, 10, cloth);
    }

    private static void Armchair(Scene s)
    {
        Rgb cloth = Pal.Terracotta[2];
        s.Box(0.15, 0.1, 0, 0.85, 0.35, 15, cloth);
        s.Box(0.15, 0.35, 0, 0.3, 0.85, 10, cloth);
        s.Box(0.3, 0.35, 0, 0.7, 0.82, 6, cloth.Lighter(0.1));
        s.Box(0.7, 0.35, 0, 0.85, 0.85, 10, cloth);
    }

    // The head is at the back, against the wall at y = 0.
    private static void Bed(Scene s, Rgb blanket)
    {
        s.Box(0.1, 0.05, 0, 0.9, 0.18, 14, Pal.Wood[2]);
        s.Box(0.12, 0.18, 0, 0.88, 1.9, 5, Pal.Wood[3]);
        s.Box(0.14, 0.18, 5, 0.86, 0.62, 7, Pal.Whitewash[3]);
        s.Box(0.24, 0.24, 7, 0.76, 0.52, 9, Pal.White);
        s.Box(0.12, 0.62, 5, 0.88, 1.9, 8, blanket);
        s.Line(0.12, 0.72, 8, 0.88, 0.72, 8, Pal.Whitewash[4]);
    }

    private static void DoubleBed(Scene s)
    {
        s.Box(0.1, 0.05, 0, 1.9, 0.18, 14, Pal.Wood[2]);
        s.Box(0.12, 0.18, 0, 1.88, 1.9, 5, Pal.Wood[3]);
        s.Box(0.14, 0.18, 5, 1.86, 0.62, 7, Pal.Whitewash[3]);
        s.Box(0.24, 0.24, 7, 0.82, 0.52, 9, Pal.White);
        s.Box(1.18, 0.24, 7, 1.76, 0.52, 9, Pal.White);
        s.Box(0.12, 0.62, 5, 1.88, 1.9, 8, Pal.Crimson[3] with { Tag = 0 });
        s.Line(0.12, 0.72, 8, 1.88, 0.72, 8, Pal.Whitewash[4]);
    }

    private static void Desk(Scene s)
    {
        s.Box(0.1, 0.2, 0, 0.55, 0.8, 9, Pal.Wood[2]);
        s.Post(1.82, 0.25, 0, 9, Pal.Wood[1]);
        s.Post(1.82, 0.75, 0, 9, Pal.Wood[1]);
        s.Box(0.05, 0.15, 9, 1.95, 0.85, 11, Pal.Wood[3]);
        s.Post(1.15, 0.35, 11, 13, Pal.Iron[2], 2);
        s.Box(0.85, 0.3, 13, 1.45, 0.4, 20, Pal.Iron[2]);
        s.Line(0.9, 0.4, 18, 1.4, 0.4, 18, Pal.Sky);
        s.Line(0.9, 0.4, 16, 1.4, 0.4, 16, Pal.Sky);
        s.Box(0.3, 0.45, 11, 0.65, 0.7, 12, Pal.White);
    }

    private static void SchoolDesk(Scene s)
    {
        Legs(s, 0.25, 0.3, 0.75, 0.65, 8, Pal.Iron[2]);
        s.Box(0.2, 0.25, 8, 0.8, 0.7, 10, Pal.Wood[4]);
        s.Box(0.35, 0.35, 10, 0.65, 0.55, 11, Pal.White);
    }

    private static void Bookshelf(Scene s)
    {
        s.Box(0.05, 0.1, 0, 1.95, 0.45, 28, Pal.Wood[2]);
        Rgb[] spines = [Pal.Red, Pal.Blue, Pal.Green, Pal.Gold, Pal.White, Pal.Teal];
        for (int shelf = 0; shelf < 3; shelf++)
        {
            int n = 0;
            for (double gx = 0.15; gx < 1.85; gx += 0.125, n++)
            {
                Rgb color = spines[(int)(Dither.Hash01(n, shelf, 12) * spines.Length)];
                int tall = 5 + (int)(Dither.Hash01(n, shelf, 13) * 2);
                s.Post(gx, 0.45, 3 + (shelf * 8), 3 + (shelf * 8) + tall, color, 2);
            }

            s.Line(0.05, 0.45, 2 + (shelf * 8), 1.95, 0.45, 2 + (shelf * 8), Pal.Wood[4]);
        }
    }

    private static void Goods(Scene s)
    {
        s.Box(0.05, 0.2, 0, 1.95, 0.55, 3, Pal.Metal[2]);
        s.Box(0.05, 0.2, 3, 1.95, 0.3, 22, Pal.Metal[3]);
        Rgb[] tins = [Pal.Red, Pal.Yellow, Pal.Teal, Pal.Orange, Pal.White, Pal.Green];
        for (int shelf = 0; shelf < 3; shelf++)
        {
            int z = 3 + (shelf * 7);
            s.Box(0.05, 0.3, z, 1.95, 0.6, z + 1, Pal.Metal[4]);
            int n = 0;
            for (double gx = 0.15; gx < 1.8; gx += 0.25, n++)
            {
                s.Box(gx, 0.34, z + 1, gx + 0.16, 0.52, z + 5, tins[(int)(Dither.Hash01(n, shelf, 21) * tins.Length)]);
            }
        }
    }

    private static void Cabinet(Scene s)
    {
        s.Box(0.2, 0.15, 0, 0.8, 0.6, 20, Pal.Metal[2]);
        foreach (int z in new[] { 6, 13 })
        {
            s.Line(0.2, 0.6, z, 0.8, 0.6, z, Pal.Metal[0]);
        }

        foreach (int z in new[] { 3, 10, 17 })
        {
            s.Line(0.42, 0.6, z, 0.58, 0.6, z, Pal.Chrome[4]);
        }
    }

    private static void Lockers(Scene s)
    {
        s.Box(0.05, 0.15, 0, 1.95, 0.5, 27, Pal.Slate[3]);
        for (double gx = 0.05; gx < 1.9; gx += 0.475)
        {
            s.Line(gx, 0.5, 1, gx, 0.5, 26, Pal.Slate[0]);
            s.Line(gx + 0.12, 0.5, 22, gx + 0.35, 0.5, 22, Pal.Slate[1]);
            s.Line(gx + 0.36, 0.5, 13, gx + 0.36, 0.5, 15, Pal.Chrome[4]);
        }
    }

    private static void Fridge(Scene s)
    {
        s.Box(0.15, 0.1, 0, 0.85, 0.7, 25, Pal.Whitewash[3]);
        s.Line(0.15, 0.7, 16, 0.85, 0.7, 16, Pal.Whitewash[1]);
        s.Line(0.72, 0.7, 18, 0.72, 0.7, 22, Pal.Chrome[2]);
        s.Line(0.72, 0.7, 9, 0.72, 0.7, 13, Pal.Chrome[2]);
    }

    private static void Stove(Scene s) => Stove(s, 6);

    private static void Stove(Scene s, int frame)
    {
        bool on = frame != 6;
        s.Box(0.1, 0.15, 0, 0.9, 0.75, 11, Pal.Chrome[3]);
        s.Box(0.2, 0.75, 2, 0.8, 0.77, 8, on ? Pal.Orange : Pal.Iron[1]);
        s.Disc(0.32, 0.45, 11, 3.5, (_, _, _) => on ? Pal.Orange : Pal.Iron[0]);
        s.Disc(0.68, 0.45, 11, 3.5, (_, _, _) => on ? Pal.Red : Pal.Iron[0]);
        s.Drum(0.68, 0.45, 3.5, 11, 16, Pal.Metal[3]);
        if (on)
        {
            for (int n = 0; n < 6; n++)
            {
                double turn = (n / 6.0) * Math.Tau;
                s.Dot(0.32 + (Math.Cos(turn) * 0.08), 0.45 + (Math.Sin(turn) * 0.08), 12, 0, 0, (n + frame) % 2 == 0 ? Pal.Sky : Pal.Blue);
            }

            for (int n = 0; n < 3; n++)
            {
                s.Dot(0.68, 0.45, 18 + (((frame + (n * 2)) % 6) * 2), (n - 1) * 2, 0, Pal.White);
            }
        }
    }

    private static void Sink(Scene s)
    {
        s.Box(0.1, 0.15, 0, 0.9, 0.7, 10, Pal.Wood[3]);
        s.Box(0.08, 0.12, 10, 0.92, 0.74, 12, Pal.Whitewash[4]);
        s.Quad(0.28, 0.3, 0.72, 0.6, 12, Pal.Reflect);
        s.Post(0.5, 0.2, 12, 17, Pal.Chrome[3]);
        s.Line(0.5, 0.2, 17, 0.5, 0.38, 17, Pal.Chrome[4]);
    }

    private static void Washer(Scene s) => Washer(s, 0);

    private static void Washer(Scene s, int frame)
    {
        s.Box(0.12, 0.15, 0, 0.88, 0.75, 14, Pal.Whitewash[3]);
        Pt door = s.P(0.5, 0.75, 6);
        Rgb[] clothes = [Pal.Blue, Pal.White, Pal.Pink];
        for (int y = -4; y <= 4; y++)
        {
            for (int x = -4; x <= 4; x++)
            {
                double r = Math.Sqrt((x * x) + (y * y));
                if (r <= 4.4)
                {
                    int band = (int)Math.Floor((Math.Atan2(y, x) / Math.Tau * 12) + (frame * 2) + 24) % 3;
                    s.Canvas.Set((int)door.X + x, (int)door.Y + y + (x / 2), r > 2.8 ? Pal.Chrome[2] : frame == 6 ? Pal.Iron[1] : clothes[band]);
                }
            }
        }

        s.Line(0.2, 0.75, 12, 0.5, 0.75, 12, Pal.Iron[3]);
    }

    private static void Television(Scene s) => Television(s, 0);

    private static void Television(Scene s, int frame)
    {
        s.Box(0.1, 0.2, 0, 0.9, 0.6, 6, Pal.Wood[2]);
        s.Box(0.15, 0.3, 6, 0.85, 0.45, 18, Pal.Iron[1]);
        for (int z = 8; z < 16; z++)
        {
            Rgb row = frame switch
            {
                6 => Pal.Iron[0],
                0 => z > 13 ? Pal.Sky : z > 10 ? Pal.Reflect : Pal.Blue,
                1 => Dither.Hash01(z, frame, 41) < 0.5 ? Pal.White : Pal.Iron[4],
                2 => z > 13 ? Pal.Yellow : z > 10 ? Pal.Orange : Pal.Brick[3],
                3 => z > 12 ? Pal.Sky : Pal.Lawn[2],
                4 => z == 11 || z == 12 ? Pal.White : Pal.Iron[0],
                _ => z > 12 ? Pal.Pink : Pal.Violet,
            };
            s.Line(0.2, 0.45, z, 0.8, 0.45, z, row);
        }

        s.Dot(0.8, 0.45, 5, 0, 0, frame % 2 == 0 && frame != 6 ? Pal.Red : Pal.Iron[2]);
    }

    private static void Plant(Scene s)
    {
        s.Drum(0.5, 0.5, 5, 0, 7, Pal.Terracotta[3], Pal.Soil[2]);
        Pt p = s.P(0.5, 0.5, 14);
        for (int y = -8; y <= 7; y++)
        {
            for (int x = -7; x <= 7; x++)
            {
                double r = Math.Sqrt((x * x / 49.0) + (y * y / 64.0));
                int px = (int)p.X + x;
                int py = (int)p.Y + y;
                if (r < 1 && Dither.Hash01(px, py, 33) > r * 0.5)
                {
                    s.Canvas.Set(px, py, Dither.Pick(Pal.Lawn, 3.6 - (r * 1.5) - ((x + y) / 9.0), px, py));
                }
            }
        }
    }

    private static void Jukebox(Scene s) => Jukebox(s, 0);

    private static void Jukebox(Scene s, int frame)
    {
        s.Box(0.15, 0.2, 0, 0.85, 0.65, 22, Pal.Terracotta[1]);
        bool off = frame == 6;
        s.Box(0.2, 0.25, 22, 0.8, 0.6, 25, off ? Pal.Terracotta[2] : frame % 2 == 0 ? Pal.Gold : Pal.Yellow);
        Rgb[] lights = [Pal.Violet, Pal.Pink, Pal.Sky, Pal.Yellow];
        for (int z = 12; z < 19; z++)
        {
            s.Line(0.25, 0.65, z, 0.75, 0.65, z, off ? Pal.Iron[1] : lights[(z + frame) % lights.Length]);
        }

        s.Line(0.25, 0.65, 6, 0.75, 0.65, 6, Pal.Yellow);
        s.Line(0.25, 0.65, 3, 0.75, 0.65, 3, Pal.Chrome[3]);
        s.Dot(0.5, 0.65, 9, frame % 3 - 1, 0, Pal.White);
    }

    private static void PoolTable(Scene s)
    {
        Legs(s, 0.3, 0.45, 1.7, 1.55, 8, Pal.Wood[0]);
        s.Box(0.2, 0.35, 7, 1.8, 1.65, 11, Pal.Wood[2]);
        s.Quad(0.32, 0.47, 1.68, 1.53, 11, Pal.Green);
        s.Dot(0.7, 1.0, 12, 0, 0, Pal.White);
        s.Dot(1.3, 0.9, 12, 0, 0, Pal.Red);
        s.Dot(1.4, 1.05, 12, 0, 0, Pal.Yellow);
        s.Dot(1.2, 1.1, 12, 0, 0, Pal.Black);
    }

    private static void Pew(Scene s)
    {
        s.Box(0.05, 0.25, 4, 2.95, 0.65, 6, Pal.Wood[3]);
        s.Box(0.05, 0.65, 0, 2.95, 0.75, 14, Pal.Wood[2]);
        s.Box(0.05, 0.2, 0, 0.17, 0.75, 11, Pal.Wood[1]);
        s.Box(2.83, 0.2, 0, 2.95, 0.75, 11, Pal.Wood[1]);
    }

    private static void Altar(Scene s)
    {
        s.Box(0.15, 0.2, 0, 1.85, 0.8, 11, Pal.GreyStone[2]);
        s.Box(0.05, 0.12, 11, 1.95, 0.88, 14, Pal.GreyStone[3]);
        s.Box(0.7, 0.8, 2, 1.3, 0.9, 11, Pal.Crimson[3]);
        s.Box(0.7, 0.12, 14, 1.3, 0.88, 15, Pal.Crimson[3]);
        s.Candle(0.3, 0.5, 14);
        s.Candle(1.7, 0.5, 14);
        s.Drum(1.0, 0.5, 4, 15, 18, Pal.Brass);
    }

    private static void Pulpit(Scene s)
    {
        s.Box(0.25, 0.3, 0, 0.75, 0.7, 15, Pal.Wood[2]);
        s.Box(0.2, 0.25, 15, 0.8, 0.75, 17, Pal.Wood[4]);
        s.Line(0.5, 0.7, 4, 0.5, 0.7, 12, Pal.CultGold with { Tag = 0 });
        s.Line(0.35, 0.7, 9, 0.65, 0.7, 9, Pal.CultGold with { Tag = 0 });
    }

    private static void Bars(Scene s)
    {
        for (double gx = 0.06; gx < 1.0; gx += 0.19)
        {
            s.Post(gx, 0.9, 0, 30, Pal.Iron[3]);
        }

        s.Line(0.0, 0.9, 30, 1.0, 0.9, 30, Pal.Iron[4]);
        s.Line(0.0, 0.9, 16, 1.0, 0.9, 16, Pal.Iron[2]);
    }

    private static void Vault(Scene s)
    {
        s.Box(0.1, 0.0, 0, 1.9, 0.3, 30, Pal.Metal[2]);
        Pt c = s.P(1.0, 0.3, 14);
        for (int y = -13; y <= 13; y++)
        {
            for (int x = -10; x <= 10; x++)
            {
                double r = Math.Sqrt((x * x / 100.0) + (y * y / 144.0));
                if (r <= 1)
                {
                    s.Canvas.Set((int)c.X + x, (int)c.Y + y + (x / 2), r > 0.82 ? Pal.Chrome[1] : r < 0.22 ? Pal.Chrome[4] : Pal.Chrome[2]);
                }
            }
        }

        for (int i = -5; i <= 5; i++)
        {
            s.Canvas.Set((int)c.X + i, (int)c.Y + (i / 2), Pal.Iron[2]);
            s.Canvas.Set((int)c.X, (int)c.Y + i, Pal.Iron[2]);
        }
    }

    private static void Boxes(Scene s)
    {
        s.Crate(0.1, 0.15, 0, 0.45);
        s.Crate(0.5, 0.45, 0, 0.4);
        s.Crate(0.15, 0.2, 7, 0.35);
    }

    private static void CarLift(Scene s)
    {
        s.Post(0.25, 0.3, 0, 30, Pal.Yellow.Darker(0.2), 3);
        s.Post(1.75, 0.3, 0, 30, Pal.Yellow.Darker(0.2), 3);
        s.Box(0.2, 0.6, 13, 1.8, 1.4, 19, Pal.Blue);
        s.Box(0.55, 0.65, 19, 1.35, 1.35, 25, Pal.Blue.Lighter(0.12));
        s.Line(0.65, 1.35, 23, 1.25, 1.35, 23, Pal.Sky);
        s.Line(0.65, 1.35, 22, 1.25, 1.35, 22, Pal.Reflect);
        foreach (double gx in new[] { 0.5, 1.5 })
        {
            s.Drum(gx, 1.4, 4, 9, 14, Pal.Black, Pal.Iron[2]);
        }

        s.Post(1.75, 1.7, 0, 30, Pal.Yellow, 3);
        s.Post(0.25, 1.7, 0, 30, Pal.Yellow, 3);
    }

    private static void Press(Scene s)
    {
        s.Box(0.2, 0.4, 0, 1.8, 1.5, 10, Pal.Iron[2]);
        s.Box(0.3, 0.5, 10, 0.8, 1.4, 22, Pal.Iron[3]);
        s.Box(1.2, 0.5, 10, 1.7, 1.4, 22, Pal.Iron[3]);
        s.Box(0.8, 0.6, 14, 1.2, 1.3, 18, Pal.Chrome[3]);
        s.Box(0.5, 1.5, 0, 1.3, 1.85, 7, Pal.White);
        s.Line(0.6, 1.85, 3, 1.2, 1.85, 3, Pal.Concrete[2]);
        s.Post(0.55, 0.95, 22, 27, Pal.Red, 2);
    }

    private static void Machine(Scene s)
    {
        s.Box(0.15, 0.3, 0, 1.85, 1.6, 14, Pal.Sage[2]);
        s.Box(0.3, 0.45, 14, 1.0, 1.2, 24, Pal.Metal[2]);
        s.Drum(1.45, 0.9, 6, 14, 28, Pal.Metal[3]);
        s.Post(1.45, 0.9, 28, 36, Pal.Iron[2], 3);
        for (int n = 0; n < 4; n++)
        {
            s.Dot(0.35 + (n * 0.22), 1.6, 9, 0, 0, n % 2 == 0 ? Pal.Yellow : Pal.Red);
        }

        s.Line(0.2, 1.6, 3, 1.8, 1.6, 3, Pal.Yellow);
    }

    private static void Workbench(Scene s)
    {
        s.Box(0.1, 0.05, 0, 1.9, 0.15, 24, Pal.Wood[1]);
        s.Line(0.4, 0.15, 15, 0.4, 0.15, 21, Pal.Chrome[3]);
        s.Line(0.8, 0.15, 17, 1.1, 0.15, 17, Pal.Chrome[2]);
        s.Line(1.5, 0.15, 14, 1.5, 0.15, 20, Pal.Red);
        Legs(s, 0.2, 0.2, 1.8, 0.75, 9, Pal.Iron[2]);
        s.Box(0.1, 0.15, 9, 1.9, 0.85, 11, Pal.Wood[3]);
        s.Box(0.4, 0.35, 11, 0.75, 0.6, 15, Pal.Red);
        s.Box(1.3, 0.4, 11, 1.55, 0.55, 13, Pal.Metal[3]);
    }

    private static void RadioDesk(Scene s)
    {
        s.Box(0.1, 0.2, 0, 1.9, 0.8, 9, Pal.Iron[2]);
        s.Box(0.2, 0.3, 9, 1.4, 0.75, 12, Pal.Metal[1]);
        for (int n = 0; n < 6; n++)
        {
            s.Dot(0.35 + (n * 0.18), 0.55, 13, 0, 0, n % 3 == 0 ? Pal.Red : Pal.Chrome[4]);
        }

        s.Post(1.65, 0.45, 9, 17, Pal.Chrome[2]);
        s.Drum(1.65, 0.45, 2.5, 17, 22, Pal.Iron[1]);
    }

    private static void Sorter(Scene s)
    {
        s.Box(0.05, 0.1, 0, 1.95, 0.45, 27, Pal.Wood[3]);
        for (int row = 0; row < 3; row++)
        {
            for (double gx = 0.15; gx < 1.8; gx += 0.31)
            {
                int z = 5 + (row * 7);
                for (int up = 0; up < 5; up++)
                {
                    s.Line(gx, 0.45, z + up, gx + 0.2, 0.45, z + up, Pal.Wood[0]);
                }

                if (Dither.Hash01((int)(gx * 10), row, 8) > 0.4)
                {
                    s.Line(gx, 0.45, z, gx + 0.2, 0.45, z, Pal.White);
                    s.Line(gx, 0.45, z + 1, gx + 0.12, 0.45, z + 1, Pal.Cream[3]);
                }
            }
        }
    }

    private static void Rug(Scene s) => s.Quad(0.1, 0.1, 1.9, 1.9, 0, h =>
    {
        double edge = Math.Min(Math.Min(h.Gx - 0.1, 1.9 - h.Gx), Math.Min(h.Gy - 0.1, 1.9 - h.Gy));
        return edge < 0.12 ? Pal.Gold.Darker(0.2) : edge < 0.28 ? Pal.Blood : Dither.Pick(Pal.RedRoof, 3.0 + ((Dither.Hash01(h.X, h.Y, 61) - 0.5) * 0.9), h.X, h.Y);
    });

    private static void Speaker(Scene s)
    {
        s.Box(0.2, 0.25, 0, 0.8, 0.75, 24, Pal.Iron[1]);
        foreach ((int z, int radius) in new[] { (7, 4), (17, 3) })
        {
            Pt c = s.P(0.5, 0.75, z);
            for (int y = -radius; y <= radius; y++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    double r = Math.Sqrt((x * x) + (y * y));
                    if (r <= radius)
                    {
                        s.Canvas.Set((int)c.X + x, (int)c.Y + y + (x / 2), r > radius - 1.4 ? Pal.Iron[4] : Pal.Black);
                    }
                }
            }
        }
    }

    private static void DanceFloor(Scene s)
    {
        Rgb[] lights = [Pal.Purple, Pal.Pink, Pal.Teal, Pal.Blue];
        for (int i = 0; i < 4; i++)
        {
            for (int j = 0; j < 4; j++)
            {
                Rgb light = lights[(i + (j * 3)) % 4];
                s.Quad(i * 0.5, j * 0.5, (i * 0.5) + 0.5, (j * 0.5) + 0.5, 0, h =>
                    (h.Gx % 0.5) < 0.07 || (h.Gy % 0.5) < 0.07 ? Pal.Iron[1] : light);
            }
        }
    }

    private static void Flag(Scene s)
    {
        s.Drum(0.5, 0.5, 3, 0, 2, Pal.Brass);
        s.Flag(0.5, 0.5, 32, Pal.Red, Pal.White, Pal.Blue);
    }

    private static void Pole(Scene s)
    {
        s.Disc(0.5, 0.5, 0, 8, (_, _, r) => r > 0.65 ? Pal.Iron[3] : Pal.Iron[0]);
        s.Post(0.5, 0.5, 0, 44, Pal.Brass.Lighter(0.2), 3);
    }

    private static void Mat(Scene s) => s.Quad(0.1, 0.25, 0.9, 0.95, 0, h =>
        h.Gx < 0.18 || h.Gx > 0.82 || h.Gy < 0.33 || h.Gy > 0.87 ? Pal.Wood[1] : Dither.Pick(Pal.Dirt, 1.6 + ((Dither.Hash01(h.X, h.Y, 62) - 0.5) * 1.2), h.X, h.Y));

    private static void CandleStand(Scene s) => CandleStand(s, 0);

    private static void CandleStand(Scene s, int frame)
    {
        s.Drum(0.5, 0.5, 5, 0, 2, Pal.Iron[2]);
        s.Post(0.5, 0.5, 2, 12, Pal.Iron[3], 2);
        s.Disc(0.5, 0.5, 12, 7, (_, _, r) => r > 0.7 ? Pal.Iron[4] : Pal.Iron[1]);
        s.Candle(0.35, 0.55, 12, 5, frame);
        s.Candle(0.55, 0.4, 12, 8, frame + 2);
        s.Candle(0.65, 0.65, 12, 4, frame + 4);
    }

    private static void Bathtub(Scene s)
    {
        s.Box(0.1, 0.15, 0, 1.9, 0.85, 8, Pal.Whitewash[3]);
        s.Quad(0.22, 0.27, 1.78, 0.73, 8, Pal.Sky.Lighter(0.2));
        s.Post(0.2, 0.5, 8, 13, Pal.Chrome[3]);
        s.Line(0.2, 0.5, 13, 0.4, 0.5, 13, Pal.Chrome[4]);
    }

    private static void Toilet(Scene s)
    {
        s.Box(0.3, 0.12, 0, 0.7, 0.3, 16, Pal.Whitewash[3]);
        s.Drum(0.5, 0.55, 3, 0, 5, Pal.Whitewash[2]);
        s.Drum(0.5, 0.55, 5.5, 5, 8, Pal.Whitewash[4], Pal.White);
        s.Disc(0.5, 0.55, 8, 3.5, (_, _, _) => Pal.Sky);
    }

    private static void Shower(Scene s)
    {
        s.Box(0.08, 0.08, 0, 0.92, 0.92, 2, Pal.Whitewash[3]);
        s.Box(0.08, 0.08, 2, 0.92, 0.14, 28, Pal.Whitewash[4]);
        s.Box(0.08, 0.14, 2, 0.14, 0.92, 28, Pal.Whitewash[3]);
        s.Post(0.5, 0.2, 18, 25, Pal.Chrome[2]);
        s.Line(0.5, 0.2, 25, 0.5, 0.45, 24, Pal.Chrome[4]);
        s.Post(0.92, 0.92, 0, 28, Pal.Chrome[3]);
        s.Line(0.92, 0.08, 28, 0.92, 0.92, 28, Pal.Chrome[3]);
        s.Line(0.08, 0.92, 28, 0.92, 0.92, 28, Pal.Chrome[4]);
    }

    private static void Wardrobe(Scene s)
    {
        s.Box(0.1, 0.1, 0, 1.9, 0.55, 30, Pal.Wood[2]);
        s.Box(0.05, 0.08, 30, 1.95, 0.6, 32, Pal.Wood[3]);
        s.Line(1.0, 0.55, 2, 1.0, 0.55, 28, Pal.Wood[0]);
        s.Line(0.88, 0.55, 13, 0.88, 0.55, 18, Pal.Brass);
        s.Line(1.12, 0.55, 13, 1.12, 0.55, 18, Pal.Brass);
    }

    private static void Dresser(Scene s)
    {
        s.Box(0.15, 0.15, 0, 1.85, 0.65, 13, Pal.Wood[3]);
        foreach (int z in new[] { 4, 9 })
        {
            s.Line(0.2, 0.65, z, 1.8, 0.65, z, Pal.Wood[1]);
        }

        foreach (int z in new[] { 2, 6, 11 })
        {
            s.Line(0.85, 0.65, z, 1.15, 0.65, z, Pal.Brass);
        }

        s.Drum(0.45, 0.4, 3, 13, 18, Pal.Teal);
        s.Box(1.2, 0.28, 13, 1.65, 0.34, 21, Pal.Wood[1]);
        s.Line(1.26, 0.34, 17, 1.58, 0.34, 17, Pal.Sky);
    }

    private static void Nightstand(Scene s)
    {
        s.Box(0.25, 0.2, 0, 0.75, 0.65, 9, Pal.Wood[2]);
        s.Line(0.4, 0.65, 5, 0.6, 0.65, 5, Pal.Brass);
        s.Post(0.5, 0.4, 9, 14, Pal.Brass, 2);
        s.Drum(0.5, 0.4, 4.5, 13, 18, Pal.Yellow);
    }

    private static void FloorLamp(Scene s)
    {
        s.Drum(0.5, 0.5, 4, 0, 2, Pal.Iron[2]);
        s.Post(0.5, 0.5, 2, 24, Pal.Brass, 2);
        s.Drum(0.5, 0.5, 6, 23, 30, Pal.Yellow, Pal.Cream[5]);
    }

    private static void CoffeeTable(Scene s)
    {
        Legs(s, 0.25, 0.3, 0.75, 0.7, 5, Pal.Wood[0]);
        s.Box(0.18, 0.22, 5, 0.82, 0.78, 6, Pal.Wood[3]);
        s.Box(0.3, 0.35, 6, 0.55, 0.55, 7, Pal.Red);
        s.Drum(0.65, 0.55, 2, 6, 9, Pal.White);
    }

    private static void KitchenCounter(Scene s)
    {
        s.Box(0.02, 0.12, 0, 1.98, 0.7, 10, Pal.Wood[3]);
        s.Box(0.0, 0.08, 10, 2.0, 0.75, 12, Pal.Whitewash[2]);
        s.Line(0.7, 0.7, 1, 0.7, 0.7, 9, Pal.Wood[1]);
        s.Line(1.35, 0.7, 1, 1.35, 0.7, 9, Pal.Wood[1]);
        s.Box(0.2, 0.25, 12, 0.5, 0.45, 18, Pal.Chrome[2]);
        s.Drum(0.95, 0.4, 3.5, 12, 15, Pal.Red);
        s.Box(1.35, 0.3, 12, 1.8, 0.6, 13, Pal.Wood[4]);
        s.Drum(1.55, 0.45, 2, 13, 15, Pal.Orange);
    }

    private static void Fireplace(Scene s) => Fireplace(s, 0);

    private static void Fireplace(Scene s, int frame)
    {
        bool off = frame == 6;
        double heat = off ? 0 : 0.26 + (0.06 * Dither.Hash01(frame, 1, 91));
        s.Quad(0.0, 0.4, 2.0, 0.9, 0, h =>
        {
            double warm = Math.Abs(h.Gx - 1.0) / 1.1 + Math.Abs(h.Gy - 0.5) / 0.6;
            bool joint = (int)(h.Gx * 4) % 2 == 0 ? (int)(h.Gy * 8) % 4 == 0 : (int)(h.Gy * 8) % 4 == 2;
            return warm < heat * 3 && Dither.Hash01(h.X, h.Y, 17 + frame) < 0.7 ? Pal.TanBrick[4] : joint ? Pal.GreyStone[2] : Pal.GreyStone[3];
        });
        s.Box(0.1, 0.05, 0, 1.9, 0.4, 20, Pal.Brick[3]);
        s.LeftFace(0.4, [(0.1, 0), (1.9, 0), (1.9, 20), (0.1, 20)], h =>
        {
            int row = (int)(h.Z / 3);
            bool mortar = h.Z % 3 < 1 || (int)((h.Gx * 16) + (row % 2 * 6)) % 12 == 0;
            return mortar ? Pal.GreyStone[3] : Dither.Hash01(h.X, h.Y, 7) < 0.25 ? Pal.Brick[4] : Dither.Hash01(h.X, h.Y, 8) < 0.2 ? Pal.Brick[2] : Pal.Brick[3];
        });
        (double A, double Z)[] opening = [(0.55, 0), (1.45, 0), (1.45, 9), (1.37, 11.5), (1.0, 13), (0.63, 11.5), (0.55, 9)];
        s.LeftFace(0.4, opening, h => h.Z > 9 ? Pal.Black : Dither.Hash01(h.X, h.Y, 21) < 0.15 ? Pal.Iron[0] : Pal.Black);
        for (int n = 0; n < opening.Length - 1; n++)
        {
            s.Line(opening[n].A, 0.41, opening[n].Z, opening[n + 1].A, 0.41, opening[n + 1].Z, Pal.GreyStone[4]);
        }

        s.Line(0.55, 0.41, 9, 0.63, 0.41, 11.5, Pal.GreyStone[4]);
        s.Dot(1.0, 0.41, 14, 0, 0, Pal.GreyStone[4]);
        s.Dot(1.0, 0.41, 14, 0, -1, Pal.GreyStone[3]);
        s.Box(0.02, 0.02, 20, 1.98, 0.5, 23, Pal.GreyStone[4]);
        s.Line(0.02, 0.5, 20, 1.98, 0.5, 20, Pal.GreyStone[2]);
        s.Box(0.5, 0.1, 23, 1.5, 0.3, 38, Pal.Brick[2]);
        s.LeftFace(0.3, [(0.5, 23), (1.5, 23), (1.5, 38), (0.5, 38)], h =>
        {
            int row = (int)((h.Z - 23) / 3);
            bool mortar = (h.Z - 23) % 3 < 1 || (int)((h.Gx * 16) + (row % 2 * 6)) % 12 == 0;
            return mortar ? Pal.GreyStone[3] : Dither.Hash01(h.X, h.Y, 9) < 0.25 ? Pal.Brick[3] : Pal.Brick[2];
        });
        s.Box(0.45, 0.08, 38, 1.55, 0.32, 40, Pal.GreyStone[3]);
        s.Line(0.55, 0.42, 3, 1.45, 0.42, 3, Pal.Wood[0]);
        s.Line(0.6, 0.42, 4, 1.4, 0.42, 4, Pal.Wood[1]);
        s.Line(0.7, 0.42, 5, 1.3, 0.42, 5, Pal.Wood[2]);
        s.Dot(0.58, 0.42, 4, 0, 0, Pal.Wood[4]);
        s.Dot(1.42, 0.42, 4, 0, 0, Pal.Wood[4]);
        s.Post(0.58, 0.43, 0, 6, Pal.Iron[2]);
        s.Post(1.42, 0.43, 0, 6, Pal.Iron[2]);
        s.Dot(0.58, 0.43, 6, 0, 0, Pal.Brass);
        s.Dot(1.42, 0.43, 6, 0, 0, Pal.Brass);
        for (int n = 0; n < (off ? 0 : 7); n++)
        {
            double fx = 0.68 + (n * 0.105);
            double centre = 1.0 - (Math.Abs(n - 3) / 4.0);
            int lick = 3 + (int)((2 + (centre * 4) + (Dither.Hash01(n, frame, 5) * 4)));
            s.Post(fx, 0.43, 5, 5 + lick, Pal.Red, 2);
            s.Post(fx, 0.44, 5, 5 + lick - 1, Pal.Orange, 2);
            s.Post(fx, 0.45, 5, 5 + (lick * 2 / 3), Pal.Yellow);
            s.Post(fx, 0.45, 5, 6, Pal.White);
        }

        for (int n = 0; n < 6; n++)
        {
            s.Dot(0.65 + (n * 0.14), 0.43, 2, 0, 0, off ? Pal.Iron[1] : Dither.Hash01(n, frame, 12) < 0.5 ? Pal.Orange : Pal.Red);
        }

        for (int n = 0; n < (off ? 0 : 2); n++)
        {
            int rise = 8 + (int)(Dither.Hash01(n, frame, 13) * 4);
            s.Dot(0.8 + (Dither.Hash01(frame, n, 14) * 0.4), 0.45, rise + 6, 0, 0, Pal.Yellow);
        }

        s.Drum(0.35, 0.25, 2.5, 23, 28, Pal.Teal);
        s.Dot(0.35, 0.25, 28, 0, 0, Pal.Green);
        s.Box(0.85, 0.3, 23, 1.15, 0.42, 28, Pal.Wood[2]);
        s.Dot(1.0, 0.42, 26, 0, 0, Pal.White);
        s.Dot(1.0, 0.42, 26, 1, 0, Pal.Iron[0]);
        s.Candle(1.7, 0.3, 23, 4, frame);
    }

    private static void Piano(Scene s)
    {
        s.Box(0.15, 0.1, 0, 1.85, 0.5, 20, Pal.Iron[1]);
        s.Box(0.15, 0.5, 10, 1.85, 0.72, 12, Pal.Iron[2]);
        s.Quad(0.2, 0.52, 1.8, 0.7, 12, Pal.White);
        for (double gx = 0.3; gx < 1.75; gx += 0.2)
        {
            s.Line(gx, 0.52, 12, gx, 0.62, 12, Pal.Black);
        }

        s.Post(0.2, 0.68, 0, 10, Pal.Iron[0]);
        s.Post(1.8, 0.68, 0, 10, Pal.Iron[0]);
        s.Box(0.8, 0.25, 20, 1.2, 0.3, 24, Pal.White);
    }

    private static void GrandfatherClock(Scene s) => GrandfatherClock(s, 0);

    private static void GrandfatherClock(Scene s, int frame)
    {
        s.Box(0.3, 0.15, 0, 0.7, 0.45, 32, Pal.Wood[1]);
        s.Box(0.26, 0.12, 32, 0.74, 0.5, 35, Pal.Wood[3]);
        s.Dot(0.5, 0.45, 26, 0, 0, Pal.White);
        foreach ((int dx, int dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, 1) })
        {
            s.Dot(0.5, 0.45, 26, dx, dy, Pal.White);
        }

        s.Line(0.5, 0.45, 26, 0.5, 0.45, 28, Pal.Black);
        s.Line(0.5, 0.45, 26, 0.56, 0.45, 26, Pal.Black);
        double swing = 0.13 * Math.Sin(frame * Math.Tau / 6);
        s.Line(0.5, 0.46, 21, 0.5 + swing, 0.46, 9, Pal.Brass);
        s.Dot(0.5 + swing, 0.46, 9, 0, 0, Pal.Gold);
        s.Dot(0.5 + swing, 0.46, 8, 0, 0, Pal.Gold);
    }

    private static void Aquarium(Scene s) => Aquarium(s, 0);

    private static void Aquarium(Scene s, int frame)
    {
        s.Box(0.2, 0.2, 0, 1.8, 0.7, 9, Pal.Wood[1]);
        s.Box(0.2, 0.2, 9, 1.8, 0.7, 22, Pal.Water[3]);
        s.Box(0.18, 0.18, 22, 1.82, 0.72, 24, Pal.Iron[2]);
        double turn = frame * Math.Tau / 6;
        foreach ((double gx, int z, Rgb color, double lag) in new[] { (0.75, 14, Pal.Orange, 0.0), (1.1, 18, Pal.Yellow, 2.1), (1.2, 13, Pal.Red, 4.2) })
        {
            double fx = gx + (0.3 * Math.Sin(turn + lag));
            bool right = Math.Cos(turn + lag) > 0;
            s.Line(fx, 0.7, z, fx + 0.14, 0.7, z, color);
            s.Dot(fx + (right ? 0.14 : 0), 0.7, z, right ? 1 : -1, -1, Pal.White);
            s.Dot(fx + (right ? 0 : 0.14), 0.7, z, right ? -1 : 1, 0, color.Darker(0.2));
        }

        for (int n = 0; n < 3; n++)
        {
            s.Dot(0.35 + (n * 0.55), 0.7, 11 + ((frame * 2) + (n * 4)) % 10, 0, 0, Pal.Reflect);
        }

        s.Post(0.35, 0.7, 10, 16, Pal.Green);
        s.Post(1.65, 0.7, 10, 18, Pal.Green);
    }

    private static void Statue(Scene s)
    {
        s.Box(0.25, 0.25, 0, 0.75, 0.75, 9, Pal.GreyStone[2]);
        s.Drum(0.5, 0.5, 4, 9, 22, Pal.GreyStone[4]);
        s.Drum(0.5, 0.5, 3, 22, 28, Pal.GreyStone[4]);
        s.Line(0.5, 0.5, 19, 0.8, 0.5, 24, Pal.GreyStone[3]);
    }

    private static void Basket(Scene s)
    {
        s.Drum(0.5, 0.5, 5.5, 0, 9, Pal.Wood[4], Pal.Wood[1]);
        s.Box(0.35, 0.35, 8, 0.6, 0.55, 12, Pal.Whitewash[4]);
        s.Box(0.45, 0.45, 8, 0.68, 0.65, 11, Pal.Blue);
    }

    private static void TrashBin(Scene s)
    {
        s.Drum(0.5, 0.5, 4, 0, 10, Pal.Metal[2], Pal.Iron[1]);
        s.Disc(0.5, 0.5, 10, 4, (_, _, r) => r > 0.7 ? Pal.Metal[4] : Pal.Iron[1]);
        s.Dot(0.5, 0.45, 11, 0, 0, Pal.White);
    }

    private static void CoatRack(Scene s)
    {
        s.Drum(0.5, 0.5, 4, 0, 1, Pal.Wood[1]);
        s.Post(0.5, 0.5, 1, 28, Pal.Wood[2], 2);
        s.Line(0.3, 0.5, 28, 0.7, 0.5, 28, Pal.Wood[3]);
        s.Box(0.2, 0.45, 14, 0.4, 0.6, 26, Pal.Blue);
        s.Box(0.6, 0.45, 16, 0.78, 0.6, 26, Pal.Red);
        s.Drum(0.5, 0.5, 4, 28, 31, Pal.Wood[0]);
    }

    private static void VendingMachine(Scene s)
    {
        s.Box(0.15, 0.2, 0, 0.85, 0.7, 29, Pal.Red);
        for (int row = 0; row < 4; row++)
        {
            for (int n = 0; n < 3; n++)
            {
                Rgb color = (row + n) % 3 == 0 ? Pal.Yellow : (row + n) % 3 == 1 ? Pal.Teal : Pal.White;
                s.Post(0.25 + (n * 0.18), 0.7, 9 + (row * 5), 12 + (row * 5), color, 2);
            }
        }

        s.Line(0.25, 0.7, 4, 0.65, 0.7, 4, Pal.Black);
        s.Line(0.75, 0.7, 12, 0.75, 0.7, 22, Pal.Chrome[4]);
    }

    private static void WaterCooler(Scene s)
    {
        s.Box(0.3, 0.3, 0, 0.7, 0.7, 13, Pal.Whitewash[3]);
        s.Drum(0.5, 0.5, 4.5, 13, 23, Pal.Sky.Lighter(0.15), Pal.Sky);
        s.Dot(0.45, 0.7, 10, 0, 0, Pal.Red);
        s.Dot(0.6, 0.7, 10, 0, 0, Pal.Blue);
    }

    private static void ParkSeat(Scene s)
    {
        Legs(s, 0.2, 0.3, 1.8, 0.7, 5, Pal.Iron[2]);
        s.Box(0.1, 0.25, 5, 1.9, 0.75, 7, Pal.Wood[3]);
        s.Box(0.1, 0.2, 9, 1.9, 0.28, 15, Pal.Wood[2]);
        s.Post(0.2, 0.25, 6, 10, Pal.Iron[2]);
        s.Post(1.8, 0.25, 6, 10, Pal.Iron[2]);
    }

    private static void Mailboxes(Scene s)
    {
        s.Box(0.1, 0.05, 8, 1.9, 0.3, 28, Pal.Brass);
        foreach (int z in new[] { 14, 21 })
        {
            s.Line(0.1, 0.3, z, 1.9, 0.3, z, Pal.Wood[0]);
        }

        for (double gx = 0.4; gx < 1.9; gx += 0.3)
        {
            s.Line(gx, 0.3, 9, gx, 0.3, 27, Pal.Wood[0]);
            s.Dot(gx - 0.15, 0.3, 11, 0, 0, Pal.White);
            s.Dot(gx - 0.15, 0.3, 18, 0, 0, Pal.White);
            s.Dot(gx - 0.15, 0.3, 25, 0, 0, Pal.White);
        }
    }

    private static void RopePost(Scene s)
    {
        s.Drum(0.2, 0.5, 3.5, 0, 2, Pal.Brass);
        s.Post(0.2, 0.5, 2, 12, Pal.Gold, 2);
        s.Drum(0.8, 0.5, 3.5, 0, 2, Pal.Brass);
        s.Post(0.8, 0.5, 2, 12, Pal.Gold, 2);
        s.Line(0.2, 0.5, 11, 0.5, 0.5, 8, Pal.Blood);
        s.Line(0.5, 0.5, 8, 0.8, 0.5, 11, Pal.Blood);
    }

    private static void CashMachine(Scene s)
    {
        s.Box(0.2, 0.2, 0, 0.8, 0.65, 24, Pal.Slate[3]);
        for (int z = 15; z < 21; z++)
        {
            s.Line(0.3, 0.65, z, 0.7, 0.65, z, z > 18 ? Pal.Sky : Pal.Teal);
        }

        s.Line(0.3, 0.65, 12, 0.7, 0.65, 12, Pal.Chrome[4]);
        s.Line(0.4, 0.65, 8, 0.6, 0.65, 8, Pal.Black);
        s.Box(0.18, 0.18, 24, 0.82, 0.68, 26, Pal.Green);
    }

    private static void Cooler(Scene s)
    {
        s.Box(0.05, 0.1, 0, 1.95, 0.55, 28, Pal.Whitewash[2]);
        for (int z = 4; z < 25; z++)
        {
            s.Line(0.15, 0.55, z, 1.85, 0.55, z, Pal.Sky.Lighter(z % 7 == 4 ? 0.35 : 0));
        }

        for (int shelf = 0; shelf < 3; shelf++)
        {
            int n = 0;
            for (double gx = 0.22; gx < 1.8; gx += 0.19, n++)
            {
                Rgb color = (n + shelf) % 4 == 0 ? Pal.Red : (n + shelf) % 4 == 1 ? Pal.Green : (n + shelf) % 4 == 2 ? Pal.White : Pal.Orange;
                s.Post(gx, 0.55, 5 + (shelf * 7), 9 + (shelf * 7), color, 2);
            }
        }

        s.Line(1.0, 0.55, 3, 1.0, 0.55, 26, Pal.Chrome[3]);
        s.Line(0.05, 0.55, 27, 1.95, 0.55, 27, Pal.Blue);
    }

    private static void Produce(Scene s)
    {
        s.Box(0.1, 0.15, 0, 1.9, 0.85, 8, Pal.Wood[3]);
        int n = 0;
        for (double gx = 0.22; gx < 1.8; gx += 0.2)
        {
            for (double gy = 0.25; gy < 0.8; gy += 0.22, n++)
            {
                Rgb color = gx < 0.7 ? Pal.Red : gx < 1.3 ? Pal.Orange : Pal.Lawn[3];
                s.Drum(gx, gy, 2.2, 8, 10 + (n % 2), color);
            }
        }
    }

    private static void ClothesRail(Scene s)
    {
        s.Post(0.15, 0.5, 0, 22, Pal.Chrome[2]);
        s.Post(1.85, 0.5, 0, 22, Pal.Chrome[2]);
        Rgb[] cloth = [Pal.Red, Pal.Blue, Pal.Green, Pal.Brass, Pal.Purple, Pal.Teal, Pal.White];
        int n = 0;
        for (double gx = 0.3; gx < 1.75; gx += 0.2, n++)
        {
            s.Box(gx, 0.3, 7 + (n % 3), gx + 0.1, 0.7, 20, cloth[n % cloth.Length]);
        }

        s.Line(0.15, 0.5, 22, 1.85, 0.5, 22, Pal.Chrome[4]);
    }

    private static void DisplayCase(Scene s)
    {
        s.Box(0.1, 0.2, 0, 1.9, 0.75, 8, Pal.Wood[2]);
        s.Box(0.12, 0.22, 8, 1.88, 0.73, 13, Pal.Sky.Lighter(0.25));
        foreach ((double gx, Rgb color) in new[] { (0.4, Pal.Gold), (0.85, Pal.Chrome[4]), (1.3, Pal.Purple), (1.65, Pal.Gold) })
        {
            s.Dot(gx, 0.5, 13, 0, 0, color);
            s.Dot(gx, 0.5, 13, 1, 0, color);
            s.Dot(gx, 0.73, 10, 0, 0, color);
        }
    }

    private static void ShoppingCart(Scene s)
    {
        s.Post(0.28, 0.35, 0, 5, Pal.Iron[2]);
        s.Post(0.72, 0.35, 0, 5, Pal.Iron[2]);
        s.Post(0.28, 0.7, 0, 5, Pal.Iron[2]);
        s.Post(0.72, 0.7, 0, 5, Pal.Iron[2]);
        s.Box(0.22, 0.25, 5, 0.78, 0.75, 11, Pal.Chrome[3]);
        s.Box(0.35, 0.35, 11, 0.55, 0.55, 15, Pal.Green);
        s.Line(0.22, 0.2, 14, 0.78, 0.2, 14, Pal.Red);
    }

    private static void Cask(Scene s) => s.Barrel(0.5, 0.5);

    private static void LoadedPallet(Scene s)
    {
        s.Box(0.15, 0.15, 0, 1.85, 1.85, 3, Pal.Wood[1]);
        s.Crate(0.25, 0.25, 3, 0.7);
        s.Crate(1.05, 0.3, 3, 0.65);
        s.Crate(0.35, 1.05, 3, 0.65);
        s.Crate(1.1, 1.1, 3, 0.6);
        s.Crate(0.55, 0.5, 14, 0.55);
    }

    private static void ToolChest(Scene s)
    {
        s.Box(0.2, 0.25, 2, 0.8, 0.7, 17, Pal.Red);
        foreach (int z in new[] { 6, 10, 14 })
        {
            s.Line(0.25, 0.7, z, 0.75, 0.7, z, Pal.Chrome[4]);
        }

        s.Post(0.25, 0.65, 0, 2, Pal.Black);
        s.Post(0.75, 0.65, 0, 2, Pal.Black);
        s.Box(0.35, 0.35, 17, 0.6, 0.55, 19, Pal.Metal[3]);
    }

    private static void TyreStack(Scene s) => s.Tyres(0.5, 0.5, 4);

    private static void Forklift(Scene s)
    {
        s.Box(0.2, 0.3, 2, 0.8, 1.3, 11, Pal.Yellow);
        s.Box(0.25, 0.4, 11, 0.75, 0.8, 14, Pal.Yellow.Darker(0.15));
        foreach ((double gx, double gy) in new[] { (0.24, 0.4), (0.76, 0.4), (0.24, 1.0), (0.76, 1.0) })
        {
            s.Post(gx, gy, 11, 24, Pal.Iron[2]);
        }

        s.Box(0.2, 0.36, 24, 0.8, 1.04, 25, Pal.Iron[3]);
        s.Drum(0.2, 1.15, 3.5, 0, 6, Pal.Black);
        s.Drum(0.8, 1.15, 3.5, 0, 6, Pal.Black);
        s.Post(0.3, 1.38, 0, 28, Pal.Iron[3], 2);
        s.Post(0.7, 1.38, 0, 28, Pal.Iron[3], 2);
        s.Box(0.28, 1.4, 1, 0.38, 1.9, 2, Pal.Metal[3]);
        s.Box(0.62, 1.4, 1, 0.72, 1.9, 2, Pal.Metal[3]);
    }

    private static void FireTruck(Scene s)
    {
        s.Box(0.05, 0.2, 4, 2.2, 0.85, 17, Pal.Red);
        s.Box(2.2, 0.2, 4, 2.95, 0.85, 22, Pal.Red);
        for (int z = 13; z < 20; z++)
        {
            s.Line(2.3, 0.85, z, 2.85, 0.85, z, Pal.Sky);
        }

        s.Line(0.05, 0.85, 8, 2.95, 0.85, 8, Pal.White);
        foreach (double gy in new[] { 0.3, 0.7 })
        {
            s.Line(0.1, gy, 21, 2.1, gy, 21, Pal.Chrome[4]);
        }

        for (double gx = 0.2; gx < 2.1; gx += 0.2)
        {
            s.Line(gx, 0.3, 21, gx, 0.7, 21, Pal.Chrome[3]);
        }

        foreach (double gx in new[] { 0.45, 1.0, 2.5 })
        {
            s.Drum(gx, 0.88, 4.5, 0, 8, Pal.Black, Pal.Iron[2]);
        }

        s.Box(2.4, 0.4, 22, 2.7, 0.65, 25, Pal.Blue);
    }

    private static void Arcade(Scene s) => Arcade(s, 0);

    private static void Arcade(Scene s, int frame)
    {
        s.Box(0.2, 0.2, 0, 0.8, 0.65, 28, Pal.Purple.Darker(0.3));
        for (int z = 15; z < 23; z++)
        {
            s.Line(0.28, 0.65, z, 0.72, 0.65, z, frame != 6 && (z + frame) % 3 == 0 ? Pal.Pink : Pal.Black);
        }

        if (frame != 6)
        {
            s.Dot(0.3 + (0.08 * ((frame * 2) % 5)), 0.65, 17 + (frame % 4), 0, 0, Pal.Yellow);
        }

        s.Box(0.2, 0.65, 10, 0.8, 0.8, 12, Pal.Iron[2]);
        s.Dot(0.4, 0.72, 13, 0, 0, frame % 2 == 0 && frame != 6 ? Pal.Red : Pal.Brick[3]);
        s.Dot(0.6, 0.72, 13, 0, 0, frame % 3 == 0 && frame != 6 ? Pal.Yellow : Pal.Gold.Darker(0.3));
        s.Box(0.22, 0.22, 25, 0.78, 0.68, 28, frame == 6 ? Pal.Purple.Darker(0.5) : frame % 2 == 0 ? Pal.Yellow : Pal.Orange);
    }

    private static void Popcorn(Scene s)
    {
        s.Box(0.2, 0.25, 0, 0.8, 0.75, 10, Pal.Red);
        s.Box(0.22, 0.27, 10, 0.78, 0.73, 20, Pal.Sky.Lighter(0.3));
        for (int n = 0; n < 14; n++)
        {
            s.Dot(0.3 + (Dither.Hash01(n, 1, 77) * 0.4), 0.73, 11 + (Dither.Hash01(n, 2, 77) * 5), 0, 0, n % 3 == 0 ? Pal.White : Pal.Yellow);
        }

        s.Box(0.18, 0.22, 20, 0.82, 0.78, 23, Pal.Red);
        s.Drum(0.2, 0.75, 2.5, 0, 4, Pal.Black);
    }

    private static void Treadmill(Scene s)
    {
        s.Box(0.2, 0.2, 0, 0.8, 1.85, 4, Pal.Iron[2]);
        s.Quad(0.3, 0.4, 0.7, 1.75, 4, Pal.Black);
        s.Post(0.24, 0.3, 4, 22, Pal.Chrome[2], 2);
        s.Post(0.76, 0.3, 4, 22, Pal.Chrome[2], 2);
        s.Box(0.2, 0.2, 20, 0.8, 0.4, 25, Pal.Iron[1]);
        s.Dot(0.5, 0.4, 23, 0, 0, Pal.Sky);
    }

    private static void PunchingBag(Scene s)
    {
        s.Drum(0.5, 0.5, 6, 0, 2, Pal.Iron[2]);
        s.Post(0.5, 0.5, 2, 10, Pal.Iron[3], 2);
        s.Drum(0.5, 0.5, 5, 10, 28, Pal.Red.Darker(0.15));
        s.Line(0.5, 0.5, 28, 0.5, 0.5, 33, Pal.Chrome[2]);
    }

    private static void Dumbbells(Scene s)
    {
        s.Box(0.1, 0.25, 0, 0.18, 0.65, 15, Pal.Iron[2]);
        s.Box(1.82, 0.25, 0, 1.9, 0.65, 15, Pal.Iron[2]);
        foreach (int z in new[] { 6, 13 })
        {
            s.Line(0.14, 0.45, z, 1.86, 0.45, z, Pal.Iron[3]);
            for (double gx = 0.35; gx < 1.8; gx += 0.35)
            {
                s.Drum(gx - 0.07, 0.45, 2, z, z + 4, Pal.Iron[1]);
                s.Drum(gx + 0.07, 0.45, 2, z, z + 4, Pal.Iron[1]);
                s.Line(gx - 0.07, 0.45, z + 2, gx + 0.07, 0.45, z + 2, Pal.Chrome[4]);
            }
        }
    }

    private static void Copier(Scene s)
    {
        s.Box(0.15, 0.2, 0, 0.85, 0.75, 14, Pal.Whitewash[2]);
        s.Box(0.18, 0.22, 14, 0.82, 0.65, 17, Pal.Iron[3]);
        s.Line(0.25, 0.75, 9, 0.75, 0.75, 9, Pal.Iron[2]);
        s.Line(0.25, 0.75, 5, 0.75, 0.75, 5, Pal.Iron[2]);
        s.Box(0.85, 0.3, 9, 0.98, 0.6, 10, Pal.White);
        s.Dot(0.3, 0.75, 12, 0, 0, Pal.Green);
    }

    private static void Globe(Scene s)
    {
        s.Drum(0.5, 0.5, 4, 0, 2, Pal.Wood[1]);
        s.Post(0.5, 0.5, 2, 10, Pal.Brass, 2);
        Pt c = s.P(0.5, 0.5, 15);
        for (int y = -6; y <= 6; y++)
        {
            for (int x = -6; x <= 6; x++)
            {
                if ((x * x) + (y * y) <= 36)
                {
                    bool land = Dither.Hash01((x + 12) / 3, (y + 12) / 3, 91) > 0.55;
                    s.Canvas.Set((int)c.X + x, (int)c.Y + y, land ? Pal.Lawn[x + y < 0 ? 4 : 2] : Pal.Blue.Lighter(x + y < 0 ? 0.2 : 0));
                }
            }
        }
    }

    private static void Monitor(Scene s) => Monitor(s, 0);

    private static void Monitor(Scene s, int frame)
    {
        s.Drum(0.35, 0.5, 3.5, 0, 2, Pal.Iron[2]);
        s.Post(0.35, 0.5, 2, 16, Pal.Chrome[3]);
        s.Box(0.2, 0.35, 16, 0.55, 0.6, 23, Pal.Whitewash[3]);
        if (frame == 6)
        {
            for (int z = 18; z < 23; z++)
            {
                s.Line(0.24, 0.6, z, 0.5, 0.6, z, Pal.Iron[0]);
            }
        }
        else
        {
            s.Line(0.24, 0.6, 19, 0.5, 0.6, 19, Pal.Green.Lighter(0.4));
            s.Line(0.24, 0.6, 21, 0.24 + (0.05 * (1 + (frame % 4))), 0.6, 21, Pal.Green.Lighter(0.4));
            s.Dot(0.24 + (0.05 * (1 + (frame % 4))), 0.6, 21, 2, 0, frame % 2 == 0 ? Pal.White : Pal.Green.Darker(0.5));
        }

        s.Post(0.75, 0.5, 0, 28, Pal.Chrome[2]);
        s.Box(0.68, 0.46, 22, 0.84, 0.54, 27, frame == 6 ? Pal.Iron[2] : frame % 3 == 0 ? Pal.Sky.Lighter(0.5) : Pal.Sky.Lighter(0.3));
    }

    private static void Curtain(Scene s)
    {
        s.Post(0.08, 0.5, 0, 28, Pal.Chrome[2]);
        s.Post(1.92, 0.5, 0, 28, Pal.Chrome[2]);
        for (double gx = 0.12; gx < 1.85; gx += 0.22)
        {
            s.Box(gx, 0.46, 3, gx + 0.2, 0.54, 26, (int)(gx * 5) % 2 == 0 ? Pal.Teal.Lighter(0.25) : Pal.Teal.Lighter(0.1));
        }

        s.Line(0.08, 0.5, 28, 1.92, 0.5, 28, Pal.Chrome[4]);
    }

    private static void Safe(Scene s)
    {
        s.Box(0.2, 0.2, 0, 0.8, 0.75, 16, Pal.Iron[2]);
        s.Line(0.3, 0.75, 3, 0.7, 0.75, 3, Pal.Iron[4]);
        s.Line(0.3, 0.75, 13, 0.7, 0.75, 13, Pal.Iron[4]);
        s.Dot(0.45, 0.75, 8, 0, 0, Pal.Chrome[4]);
        s.Dot(0.45, 0.75, 8, 1, 0, Pal.Chrome[3]);
        s.Dot(0.45, 0.75, 8, 0, 1, Pal.Chrome[3]);
        s.Line(0.6, 0.75, 8, 0.68, 0.75, 8, Pal.Brass);
    }

    private static void EquipmentRack(Scene s)
    {
        s.Box(0.2, 0.2, 0, 0.8, 0.65, 28, Pal.Iron[1]);
        for (int z = 4; z < 27; z += 5)
        {
            s.Line(0.25, 0.65, z, 0.75, 0.65, z, Pal.Iron[4]);
            s.Dot(0.32, 0.65, z + 2, 0, 0, z % 2 == 0 ? Pal.Green.Lighter(0.4) : Pal.Red);
            s.Dot(0.45, 0.65, z + 2, 0, 0, Pal.Yellow);
        }
    }

    private static void Conveyor(Scene s)
    {
        Legs(s, 0.15, 0.3, 1.85, 0.7, 8, Pal.Iron[2]);
        s.Box(0.0, 0.2, 8, 2.0, 0.8, 11, Pal.Metal[1]);
        s.Quad(0.0, 0.28, 2.0, 0.72, 11, Pal.Iron[0]);
        s.Crate(0.25, 0.32, 11, 0.35);
        s.Crate(1.2, 0.32, 11, 0.4);
        s.Line(0.0, 0.8, 11, 2.0, 0.8, 11, Pal.Yellow);
    }

    private static void Organ(Scene s)
    {
        s.Box(0.1, 0.05, 0, 1.9, 0.4, 16, Pal.Wood[1]);
        int n = 0;
        for (double gx = 0.2; gx < 1.85; gx += 0.16, n++)
        {
            s.Post(gx, 0.22, 16, 30 + (int)(9 * Math.Sin(n * Math.PI / 10)), Pal.Brass.Lighter(n % 2 * 0.15), 2);
        }

        s.Box(0.35, 0.4, 8, 1.65, 0.62, 10, Pal.Wood[3]);
        s.Quad(0.4, 0.42, 1.6, 0.6, 10, Pal.White);
    }

    private static void Font(Scene s) => Font(s, 0);

    private static void Font(Scene s, int frame)
    {
        s.Drum(0.5, 0.5, 5, 0, 3, Pal.GreyStone[2]);
        s.Drum(0.5, 0.5, 3, 3, 10, Pal.GreyStone[3]);
        s.Drum(0.5, 0.5, 7, 10, 14, Pal.GreyStone[4]);
        s.Disc(0.5, 0.5, 14, 5, (x, y, r) => Dither.Hash01(x, y, 70 + frame) < 0.1 ? Pal.White : r > 0.6 ? Pal.Water[3] : Pal.Water[4]);
    }

    private static void Palm(Scene s)
    {
        s.Drum(0.5, 0.5, 5, 0, 8, Pal.Whitewash[2], Pal.Soil[2]);
        s.Post(0.5, 0.5, 8, 22, Pal.Wood[2], 2);
        foreach ((double gx, double gy, int z) in new[] { (0.05, 0.5, 22), (0.95, 0.5, 21), (0.5, 0.05, 25), (0.5, 0.95, 20), (0.2, 0.2, 29), (0.8, 0.8, 26) })
        {
            s.Line(0.5, 0.5, 24, gx, gy, z, Pal.Lawn[1]);
            s.Line(0.5, 0.5, 25, gx, gy, z + 1, Pal.Lawn[3]);
        }
    }

    private static void BlueRug(Scene s) => s.Quad(0.1, 0.1, 1.9, 1.9, 0, h =>
    {
        double edge = Math.Min(Math.Min(h.Gx - 0.1, 1.9 - h.Gx), Math.Min(h.Gy - 0.1, 1.9 - h.Gy));
        bool middle = Math.Abs(h.Gx - 1) + Math.Abs(h.Gy - 1) < 0.35;
        return edge < 0.12 ? Pal.Cream[4] : edge < 0.28 || middle ? Pal.Slate[1] : Dither.Pick(Pal.BlueSiding, 2.4 + ((Dither.Hash01(h.X, h.Y, 63) - 0.5) * 0.9), h.X, h.Y);
    });

    private static void Runner(Scene s) => s.Quad(0.0, 0.2, 1.0, 0.8, 0, h =>
        h.Gy < 0.28 || h.Gy > 0.72 ? Pal.Gold.Darker(0.25) : Dither.Pick(Pal.RedRoof, 2.6 + ((Dither.Hash01(h.X, h.Y, 64) - 0.5) * 0.9), h.X, h.Y));

    private static void Toys(Scene s)
    {
        s.Box(0.15, 0.2, 0, 0.45, 0.5, 5, Pal.Red);
        s.Box(0.22, 0.26, 5, 0.4, 0.44, 8, Pal.Yellow);
        s.Drum(0.7, 0.4, 3.5, 0, 6, Pal.Blue);
        s.Box(0.4, 0.62, 0, 0.7, 0.85, 4, Pal.Green);
    }

    private static void Luggage(Scene s)
    {
        s.Box(0.15, 0.3, 0, 0.6, 0.7, 13, Pal.Wood[2]);
        s.Line(0.28, 0.7, 14, 0.46, 0.7, 14, Pal.Iron[2]);
        s.Box(0.62, 0.45, 0, 0.9, 0.75, 8, Pal.Slate[2]);
        s.Line(0.15, 0.7, 7, 0.6, 0.7, 7, Pal.Brass);
    }

    private static void BottleShelf(Scene s)
    {
        s.Box(0.05, 0.05, 0, 1.95, 0.35, 10, Pal.Wood[1]);
        s.Box(0.05, 0.05, 10, 1.95, 0.12, 28, Pal.Wood[0]);
        Rgb[] glass = [Pal.Green, Pal.Brass, Pal.Teal, Pal.Blood, Pal.Chrome[4]];
        foreach (int z in new[] { 11, 20 })
        {
            s.Box(0.05, 0.12, z - 1, 1.95, 0.35, z, Pal.Wood[3]);
            int n = 0;
            for (double gx = 0.15; gx < 1.85; gx += 0.19, n++)
            {
                Rgb color = glass[(int)(Dither.Hash01(n, z, 17) * glass.Length)];
                s.Post(gx, 0.25, z, z + 5, color, 2);
                s.Post(gx, 0.25, z + 5, z + 7, color.Lighter(0.2));
            }
        }
    }
}

static class Preview
{
    public static void Sheets(string dir, Canvas ground, List<(string Id, Canvas Image)> buildings, List<(string Id, Canvas Image)> props)
    {
        Write(dir, "ground.png", Scale(ground, 4, Rgb.Of(90, 40, 90)));
        Write(dir, "homes.png", Scale(Sheet([.. buildings.Take(6)], 640), 3, null));
        List<(string Id, Canvas Image)> town = [.. buildings.Where(building => !building.Id.StartsWith("Hq", StringComparison.Ordinal))];
        for (int page = 0; page * 6 < town.Count; page++)
        {
            Write(dir, $"buildings{page + 1}.png", Scale(Sheet([.. town.Skip(page * 6).Take(6)], 760), 2, null));
        }

        Write(dir, "hq.png", Scale(Sheet([.. buildings.Where(building => building.Id.StartsWith("Hq", StringComparison.Ordinal))], 920), 2, null));
        Write(dir, "all.png", Sheet(buildings, 1600));
        Write(dir, "props.png", Scale(Sheet(props, 420), 3, null));
    }

    public static void Annexes(string dir, List<(string Id, Canvas Image)> annexes)
    {
        for (int page = 0; page * 3 < annexes.Count; page++)
        {
            Write(dir, $"annex{page + 1}.png", Scale(Sheet([.. annexes.Skip(page * 3).Take(3)], 900), 3, null));
        }
    }

    public static void Decals(string dir, Canvas decals) => Write(dir, "decals.png", Scale(decals, 5, Rgb.Of(120, 140, 72)));

    public static void Emblems(string dir, Canvas banners, Canvas symbols)
    {
        Write(dir, "banners.png", Scale(banners, 6, Rgb.Of(106, 125, 74)));
        Write(dir, "symbols.png", Scale(symbols, 4, Rgb.Of(40, 30, 48)));
    }

    private static Canvas Sheet(List<(string Id, Canvas Image)> items, int width)
    {
        List<(Canvas Image, int X, int Y, int Row)> placed = [];
        List<int> rows = [];
        int x = 4;
        int rowHeight = 0;
        int top = 4;
        int row = 0;
        foreach ((string _, Canvas image) in items)
        {
            if (x + image.Width + 4 > width && x > 4)
            {
                rows.Add(rowHeight);
                top += rowHeight + 6;
                x = 4;
                rowHeight = 0;
                row++;
            }

            placed.Add((image, x, top, row));
            x += image.Width + 6;
            rowHeight = Math.Max(rowHeight, image.Height);
        }

        rows.Add(rowHeight);
        Canvas sheet = new(width, top + rowHeight + 4);
        Fill(sheet, Rgb.Of(106, 125, 74));
        foreach ((Canvas image, int px, int py, int r) in placed)
        {
            sheet.Blit(image, px, py + rows[r] - image.Height);
        }

        return sheet;
    }

    private static void Fill(Canvas canvas, Rgb color)
    {
        for (int y = 0; y < canvas.Height; y++)
        {
            for (int x = 0; x < canvas.Width; x++)
            {
                canvas.Set(x, y, color);
            }
        }
    }

    private static Canvas Scale(Canvas source, int scale, Rgb? background)
    {
        Canvas result = new(source.Width * scale, source.Height * scale);
        for (int y = 0; y < result.Height; y++)
        {
            for (int x = 0; x < result.Width; x++)
            {
                if (source.IsOpaque(x / scale, y / scale))
                {
                    result.Set(x, y, source.Get(x / scale, y / scale));
                }
                else if (background is Rgb color)
                {
                    result.Set(x, y, color);
                }
            }
        }

        return result;
    }

    private static void Write(string dir, string name, Canvas image) => File.WriteAllBytes(Path.Combine(dir, name), image.ToPng());
}
/// <summary>Pieces shared by several buildings.</summary>
static class Parts
{
    public static readonly Rgb Trim = Pal.Whitewash[4];

    /// <summary>A shallow porch: deck, posts and a lean-to roof. Kept shallow so the door behind stays in sight.</summary>
    public static void Porch(this Scene s, double x0, double x1, double y1, double[] posts, int zRoof, Rgb[] roof, Rgb post)
    {
        s.Box(x0, y1, 0, x1, y1 + 0.75, 3, Pal.Wood[3]);
        s.Front(y1 + 0.75, x0, x1).Fill(0, 0, (int)((x1 - x0) * 16), 2, (i, j) => i % 4 == 0 || j == 0 ? Pal.Wood[1] : Pal.Wood[2]);
        foreach (double x in posts)
        {
            s.Post(x, y1 + 0.5, 3, zRoof - 3, post, 2);
        }

        for (int n = 0; n + 1 < posts.Length; n++)
        {
            if (n == posts.Length / 2 - 1)
            {
                continue;
            }

            s.Line(posts[n], y1 + 0.5, 9, posts[n + 1], y1 + 0.5, 9, post);
            for (double x = posts[n] + 0.1875; x < posts[n + 1]; x += 0.1875)
            {
                s.Line(x, y1 + 0.5, 4, x, y1 + 0.5, 8, post.Darker(0.18));
            }
        }

        s.Slope([new V3(x0, y1, zRoof), new V3(x1, y1, zRoof), new V3(x1, y1 + 0.5625, zRoof - 3), new V3(x0, y1 + 0.5625, zRoof - 3)], zRoof + (3 / 0.5625 * y1), 0, -3 / 0.5625, hit =>
            Dither.Pick(roof, 3.4 - (((int)Math.Floor(hit.U + 800) % 5) == 0 ? 0.8 : 0) - (hit.Gy - y1 > 0.4 ? 0.6 : 0), hit.X, hit.Y));
        s.LeftFace(y1 + 0.5625, [(x0, zRoof - 5), (x1, zRoof - 5), (x1, zRoof - 3), (x0, zRoof - 3)], _ => post);
        s.RightFace(x1, [(y1, zRoof - 2), (y1 + 0.5625, zRoof - 5), (y1 + 0.5625, zRoof - 3), (y1, zRoof)], _ => post.Darker(0.3));
    }

    /// <summary>Steps down from a door.</summary>
    public static void Steps(this Scene s, double x0, double x1, double y, int count, int rise = 2, Rgb? stone = null)
    {
        for (int n = 0; n < count; n++)
        {
            s.Box(x0, y + (n * 0.25), 0, x1, y + ((n + 1) * 0.25), (count - n) * rise, stone ?? Pal.Concrete[3]);
        }
    }

    /// <summary>A little gabled hood over a door.</summary>
    public static void Hood(this Scene s, double x0, double x1, double y1, int z, Rgb[] roof)
    {
        s.GableY(x0, y1, x1, y1 + 0.375, z, 6, 0, roof, Mats.Plain(Trim));
    }

    public static void FlowerBox(this Face f, int u, int v, int w)
    {
        f.Rect(u - 1, v, w + 2, 3, Pal.Wood[2]);
        for (int i = 0; i < w + 2; i++)
        {
            f.Set(u - 1 + i, v + 3, Nature.Oak[1 + (i % 2)]);
            if (i % 3 != 2)
            {
                f.Set(u - 1 + i, v + 4, (i / 3 % 2) == 0 ? Rgb.Of(208, 84, 72) : Rgb.Of(232, 196, 90));
            }
        }
    }

    /// <summary>A panelled garage or loading door.</summary>
    public static void RollDoor(this Face f, int u, int v, int w, int h, Rgb color, bool lights = false)
    {
        f.Rect(u - 2, v, w + 4, h + 2, Pal.Concrete[2]);
        f.Fill(u, v, w, h, (i, j) => j % 5 == 4 ? color.Darker(0.3) : j % 5 == 3 ? color.Lighter(0.18) : color);
        if (lights)
        {
            for (int i = 2; i + 5 <= w; i += 7)
            {
                f.Rect(u + i, v + h - 8, 5, 4, Pal.Window);
            }
        }

        f.Rect(u + (w / 2) - 3, v + 2, 6, 1, Pal.Iron[1]);
    }

    /// <summary>A triangular pediment or gable front given in face pixels.</summary>
    public static void Triangle(this Face f, int uc, int v, int half, int height, Rgb fill, Rgb edge)
    {
        for (int i = -half; i <= half; i++)
        {
            int top = (int)Math.Round(height * (1.0 - (Math.Abs(i) / (double)half)));
            for (int j = 0; j <= top; j++)
            {
                f.Set(uc + i, v + j, j >= top - 1 || j == 0 ? edge : fill);
            }
        }
    }

    public static void Round(this Face f, int uc, int vc, int r, Func<double, Rgb> color)
    {
        for (int i = -r; i <= r; i++)
        {
            for (int j = -r; j <= r; j++)
            {
                double d = Math.Sqrt((i * i) + (j * j));
                if (d <= r + 0.35)
                {
                    f.Set(uc + i, vc + j, color(d));
                }
            }
        }
    }

    public static void Clock(this Face f, int uc, int vc, int r)
    {
        f.Round(uc, vc, r, d => d > r - 1 ? Pal.Gold : Pal.Whitewash[5]);
        f.Rect(uc, vc, 1, r - 2, Pal.Black);
        f.Rect(uc, vc, r - 3, 1, Pal.Black);
        f.Set(uc, vc + r - 1, Pal.Black);
        f.Set(uc, vc - r + 2, Pal.Black);
        f.Set(uc - r + 2, vc, Pal.Black);
        f.Set(uc + r - 2, vc, Pal.Black);
    }

    /// <summary>A four sided pointed roof; only the two near sides can be seen.</summary>
    public static void Pyramid(this Scene s, double x0, double y0, double x1, double y1, int z, int height, Rgb[] ramp)
    {
        double cx = (x0 + x1) / 2;
        double cy = (y0 + y1) / 2;
        double ky = height / ((y1 - y0) / 2);
        double kx = height / ((x1 - x0) / 2);
        s.Slope([new V3(x0, y1, z), new V3(x1, y1, z), new V3(cx, cy, z + height)], z + (ky * y1), 0, -ky, hit =>
            Dither.Pick(ramp, 3.5 - ((((int)Math.Floor(hit.Z) + 1000) % 4) == 0 ? 0.9 : 0), hit.X, hit.Y));
        s.Slope([new V3(x1, y1, z), new V3(x1, y0, z), new V3(cx, cy, z + height)], z + (kx * x1), -kx, 0, hit =>
            Dither.Pick(ramp, 1.9 - ((((int)Math.Floor(hit.Z) + 1000) % 4) == 0 ? 0.8 : 0), hit.X, hit.Y));
        s.Line(x1, y1, z, cx, cy, z + height, ramp[^1]);
        s.Line(x0, y1, z, cx, cy, z + height, ramp[^2]);
        s.Line(x0, y1, z, x1, y1, z, ramp[0]);
        s.Line(x1, y0, z, x1, y1, z, ramp[0]);
    }

    public static void Cross(this Scene s, double x, double y, int z, Rgb color, int height = 12)
    {
        s.Post(x, y, z, z + height, color, 2);
        Pt p = s.P(x, y, z + height - 4);
        for (int i = -4; i <= 4; i++)
        {
            s.Canvas.Set((int)p.X + i, (int)p.Y - 1, color);
            s.Canvas.Set((int)p.X + i, (int)p.Y, color.Darker(0.25));
        }
    }

    /// <summary>A rounded tank or roll lying along the X axis.</summary>
    public static void Capsule(this Scene s, double x0, double x1, double y, double z, int r, Rgb color)
    {
        int steps = (int)Math.Ceiling((x1 - x0) * 32);
        for (int n = 0; n <= steps; n++)
        {
            Pt c = s.P(x0 + ((x1 - x0) * n / steps), y, z);
            for (int i = -r; i <= r; i++)
            {
                for (int j = -r; j <= r; j++)
                {
                    if ((i * i) + (j * j) <= r * (r + 1))
                    {
                        Rgb tone = j < -r / 2 ? color.Lighter(0.22) : j > r / 3 ? color.Darker(0.28) : color;
                        s.Canvas.Set((int)c.X + i, (int)c.Y + j, tone);
                    }
                }
            }
        }
    }

    /// <summary>A free standing board facing +Y with a little thickness.</summary>
    public static Face Board(this Scene s, double x0, double x1, double y, int z0, int z1, Rgb color)
    {
        s.Box(x0, y - 0.1875, z0, x1, y, z1, color);
        return s.Front(y, x0, x1);
    }

    public static void Dumpster(this Scene s, double x0, double y0, double x1, double y1, Rgb? paint = null)
    {
        Rgb green = paint ?? Rgb.Of(72, 106, 86);
        s.Post(x0 + 0.1, y1 - 0.05, 0, 2, Pal.Black, 2);
        s.Post(x1 - 0.1, y1 - 0.05, 0, 2, Pal.Black, 2);
        s.Post(x1 - 0.05, y0 + 0.1, 0, 2, Pal.Black, 2);
        s.Box(x0, y0, 2, x1, y1, 13, green);
        Face f = s.Front(y1, x0, x1);
        for (int u = 3; u < f.Length - 2; u += 7)
        {
            f.Rect(u, 3, 1, 8, green.Darker(0.3));
        }

        f.Rect(0, 11, f.Length, 2, green.Lighter(0.15));
        s.Box(x0 - 0.05, y0 - 0.05, 13, x1 + 0.05, y1 + 0.0625, 15, Rgb.Of(58, 58, 62));
        s.Line((x0 + x1) / 2, y0, 15, (x0 + x1) / 2, y1, 15, Pal.Black);
    }

    /// <summary>A rooftop water tank on legs.</summary>
    public static void WaterTank(this Scene s, double x, double y, int z)
    {
        foreach ((double dx, double dy) in new[] { (-0.4, 0.4), (0.4, -0.4), (0.45, 0.45), (-0.45, -0.45) })
        {
            s.Post(x + dx, y + dy, z, z + 12, Pal.Iron[2]);
        }

        s.Cylinder(x, y, 14, z + 10, z + 30, h => h.Z is >= 13 and < 14 or >= 24 and < 25 ? Pal.Iron[2] : Dither.Pick(Pal.Weathered, 3.4 - (h.Sin * 1.7) - (((int)Math.Floor(h.Arc + 40) % 3) == 0 ? 0.7 : 0), h.X, h.Y), _ => Pal.Weathered[3]);
        s.Cone(x, y, 16, z + 30, 11, Pal.Slate, 3);
    }
}

static partial class Homes
{
    public static void House1(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 3.125, 5.0, 3.875, 6.0);
        lot.Bush(0.5, 2.0, 0.9, false);
        lot.Tree(6.4, 0.7, Nature.Light, 0.9, false);

        const int h = 28;
        (Face front, Face side) = s.Block(0.75, 0.75, 6.25, 4.25, 0, h, Mats.Siding(Pal.BlueSiding));
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.Concrete[2]);
            f.Rect(0, 3, 2, h - 3, Parts.Trim);
            f.Rect(f.Length - 2, 3, 2, h - 3, Parts.Trim);
        }

        front.Window(5, 10, 11, 12, Parts.Trim, shutter: Pal.BarnRed[3]);
        front.Window(72, 10, 11, 12, Parts.Trim, shutter: Pal.BarnRed[3]);
        front.Window(19, 8, 9, 10, Parts.Trim);
        front.Door(44, Pal.BarnRed[3], Parts.Trim, 10, 18);
        side.Window(8, 10, 11, 12, Parts.Trim);
        side.Window(34, 10, 11, 12, Parts.Trim);
        s.GableX(0.75, 0.75, 6.25, 4.25, h, 22, 0.3, Pal.Shingle, Mats.Siding(Pal.BlueSiding), () => s.Chimney(1.5, 1.4, h + 6, h + 32));
        Face gable = s.SideFace(6.25, 0.75, 4.25);
        gable.Round(28, h + 9, 4, d => d > 3 ? Parts.Trim : Pal.Window);

        s.Porch(2.25, 5.25, 4.25, [2.3125, 3.125, 4.625, 5.1875], 27, Pal.Shingle, Parts.Trim);
        s.Steps(3.125, 3.875, 5.0, 1);

        lot.Bush(1.3, 4.75, 0.7);
        lot.Flowers(2.0, 4.85, 7);
        lot.Bush(6.1, 4.75, 0.75);
        lot.Flowers(5.55, 4.95, 6);
        s.Fence(0.25, 5.8125, 3.0, 5.8125, Parts.Trim, 7, 0.25, [3, 6]);
        s.Fence(4.0, 5.8125, 6.8125, 5.8125, Parts.Trim, 7, 0.25, [3, 6]);
        s.Mailbox(4.2, 5.55, Pal.Iron[3]);
    }

    public static void House2(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Sidewalk, 2.125, 4.75, 2.875, 6.0);
        lot.Tree(5.4, 0.8, Nature.Autumn, 1.0, false);

        const int h = 46;
        Material wall = Mats.Siding(Pal.BarnRed);
        (Face front, Face side) = s.Block(0.75, 0.75, 5.0, 4.75, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.GreyStone[2]);
            f.Rect(0, 23, f.Length, 2, Parts.Trim);
            f.Rect(0, 3, 2, h - 3, Parts.Trim);
            f.Rect(f.Length - 2, 3, 2, h - 3, Parts.Trim);
        }

        front.Window(47, 7, 14, 12, Parts.Trim);
        front.Window(7, 8, 8, 10, Parts.Trim);
        front.Door(28, Pal.Whitewash[3], Parts.Trim, 10, 17);
        foreach (int u in new[] { 9, 30, 51 })
        {
            front.Window(u, 29, 8, 12, Parts.Trim, shutter: Pal.Slate[1]);
        }

        foreach (int u in new[] { 9, 40 })
        {
            side.Window(u, 7, 12, 12, Parts.Trim);
            side.Window(u, 29, 12, 12, Parts.Trim);
        }

        s.GableY(0.75, 0.75, 5.0, 4.75, h, 28, 0.25, Pal.Slate, wall);
        s.Chimney(4.0, 1.4, h + 8, h + 30);
        Face gable = s.Front(4.75, 0.75, 5.0);
        gable.Arch(30, h + 5, 9, 12, Parts.Trim);
        s.Hood(1.875, 3.125, 4.75, 20, Pal.Slate);
        s.Steps(2.125, 2.875, 4.75, 2);

        lot.Bush(1.2, 5.05, 0.75);
        lot.Bush(3.8, 5.05, 0.7);
        lot.Bush(4.55, 5.05, 0.8);
        lot.Flowers(1.2, 5.55, 8);
        lot.Flowers(4.2, 5.55, 9);
        lot.Bush(5.45, 3.0, 0.8);
        s.Mailbox(3.2, 5.7, Pal.Blue);
    }

    public static void House3(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Gravel, 2.125, 3.75, 2.875, 5.0);

        const int h = 27;
        Material wall = Mats.Siding(Pal.Butter);
        (Face front, Face side) = s.Block(0.625, 0.5, 5.25, 3.75, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 4, Pal.Brick[2]);
            f.Rect(0, 4, 2, h - 4, Parts.Trim);
            f.Rect(f.Length - 2, 4, 2, h - 4, Parts.Trim);
        }

        front.Window(6, 10, 11, 10, Parts.Trim);
        front.FlowerBox(6, 6, 11);
        front.Window(47, 10, 18, 10, Parts.Trim);
        front.FlowerBox(47, 6, 18);
        front.Door(30, Pal.Teal, Parts.Trim, 10, 18);
        side.Window(9, 10, 11, 10, Parts.Trim);
        side.Window(31, 10, 11, 10, Parts.Trim);
        s.Hip(0.625, 0.5, 5.25, 3.75, h, 20, 0.3, Pal.Sage);
        s.Chimney(3.6, 1.1, h + 9, h + 27);
        s.Hood(1.875, 3.125, 3.75, 21, Pal.Sage);
        s.Steps(2.125, 2.875, 3.75, 2);

        lot.Bush(0.9, 4.25, 0.7);
        lot.Flowers(1.5, 4.5, 8);
        lot.Bush(5.35, 4.1, 0.75);
        lot.Flowers(4.3, 4.45, 10);
        s.Fence(0.1875, 4.875, 2.0, 4.875, Parts.Trim, 7, 0.25, [3, 6]);
        s.Fence(3.0, 4.875, 5.8125, 4.875, Parts.Trim, 7, 0.25, [3, 6]);
        s.Fence(5.8125, 0.5, 5.8125, 4.875, Parts.Trim, 7, 0.25, [3, 6]);
    }

    public static void House4(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Concrete, 0.625, 4.75, 3.125, 6.0);
        lot.Patch(Paving.Sidewalk, 4.125, 4.25, 4.875, 6.0);
        lot.Tree(7.4, 0.6, Nature.Oak, 0.8, false);

        Material siding = Mats.Siding(Pal.Cream);
        (Face garage, Face garageSide) = s.Block(0.5, 0.75, 3.25, 4.75, 0, 26, siding);
        garage.Rect(0, 0, 2, 26, Parts.Trim);
        garage.Rect(garage.Length - 2, 0, 2, 26, Parts.Trim);
        garage.RollDoor(6, 0, 32, 20, Pal.Whitewash[3]);
        garage.Rect(10, 15, 24, 3, Pal.Window);
        garage.Rect(18, 15, 1, 3, Pal.Whitewash[3]);
        garage.Rect(26, 15, 1, 3, Pal.Whitewash[3]);
        garageSide.Window(24, 10, 8, 9, Parts.Trim);
        s.GableX(0.5, 0.75, 3.25, 4.75, 26, 14, 0.2, Pal.RedRoof, siding);

        (Face front, Face side) = s.Block(3.25, 0.75, 7.5, 4.25, 0, 28, siding);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 10, Mats.Brick(Pal.TanBrick));
            f.Rect(0, 10, f.Length, 1, Parts.Trim);
        }

        front.Door(20, Pal.Brick[2], Parts.Trim, 10, 18);
        front.Window(36, 11, 24, 11, Parts.Trim, cross: false);
        front.Rect(44, 11, 1, 11, Parts.Trim);
        front.Rect(52, 11, 1, 11, Parts.Trim);
        front.Window(5, 12, 5, 9, Parts.Trim, cross: false);
        side.Window(10, 11, 12, 11, Parts.Trim);
        side.Window(35, 11, 12, 11, Parts.Trim);
        s.GableX(3.25, 0.75, 7.5, 4.25, 28, 19, 0.3, Pal.RedRoof, siding, () => s.Chimney(6.4, 1.4, 34, 56, Pal.TanBrick));
        s.SideFace(7.5, 0.75, 4.25).Round(28, 36, 3, d => d > 2 ? Parts.Trim : Pal.Window);
        s.Hood(3.875, 5.125, 4.25, 22, Pal.RedRoof);
        s.Steps(4.125, 4.875, 4.25, 2);

        lot.Bush(3.65, 4.65, 0.7);
        lot.Bush(5.7, 4.65, 0.7);
        lot.Bush(6.45, 4.65, 0.8);
        lot.Bush(7.25, 4.65, 0.7);
        lot.Flowers(6.2, 5.35, 12);
        lot.Bush(7.6, 3.0, 0.75);
        s.Mailbox(5.2, 5.7, Pal.Iron[3]);
        s.TrashCan(0.45, 5.0);
    }

    public static void Apartments(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        const int h = 84;
        Material wall = Mats.Brick(Pal.Brick);
        (Face front, Face side) = s.Block(0.5, 0.5, 11.375, 6.875, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 11.375, 6.875, h, 5, wall, Pal.Stone[4], Pal.Asphalt, () =>
        {
            s.WaterTank(2.0, 2.0, h);
            s.StairHut(4.5, 1.0, h, wall, Pal.Asphalt);
            s.AcUnit(8.0, 1.25, h);
            s.AcUnit(9.5, 1.25, h);
            s.AcUnit(8.75, 3.5, h);
            s.VentPipe(3.5, 4.5, h);
            s.VentPipe(5.0, 4.75, h);
            s.Post(10.5, 4.5, h, h + 24, Pal.Metal[2]);
            s.Line(10.2, 4.5, h + 22, 10.8, 4.5, h + 22, Pal.Metal[2]);
            s.Line(10.3, 4.5, h + 18, 10.7, 4.5, h + 18, Pal.Metal[2]);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Ashlar(Pal.Stone));
            f.Rect(0, 22, f.Length, 2, Pal.Stone[3]);
            f.Rect(0, h - 3, f.Length, 3, Pal.Stone[4]);
            for (int u = 1; u < f.Length; u += 4)
            {
                f.Rect(u, h - 5, 2, 2, Pal.Stone[3]);
            }
        }

        int[] floors = [8, 29, 49, 68];
        foreach (int v in floors)
        {
            foreach (int u in new[] { 9, 31, 53, 75, 99, 121, 143, 160 })
            {
                if (v == 8 && u is 75 or 53 or 99)
                {
                    continue;
                }

                front.Window(u, v, 9, 11, Pal.Whitewash[3], sill: Pal.Stone[4]);
                front.Rect(u - 2, v + 12, 13, 2, Pal.Stone[3]);
                if ((u + v) % 5 == 0)
                {
                    front.Rect(u + 1, v + 7, 7, 4, Pal.Cream[2]);
                }
            }

            foreach (int u in new[] { 8, 32, 62, 85 })
            {
                side.Window(u, v, 9, 11, Pal.Whitewash[3], sill: Pal.Stone[4]);
                side.Rect(u - 2, v + 12, 13, 2, Pal.Stone[3]);
            }
        }

        // The fire escape: a landing to each upper floor and ladders slanting between.
        foreach (int v in new[] { 26, 46, 66 })
        {
            side.Rect(27, v, 42, 2, Pal.Iron[1]);
            for (int u = 27; u < 69; u += 4)
            {
                side.Rect(u, v + 2, 1, 7, Pal.Iron[2]);
            }

            side.Rect(27, v + 8, 42, 1, Pal.Iron[3]);
            for (int n = 0; n < 18; n++)
            {
                side.Set(42 + n, v - 18 + n, Pal.Iron[2]);
                side.Set(46 + n, v - 18 + n, Pal.Iron[2]);
                if (n % 3 == 0)
                {
                    side.Rect(42 + n, v - 18 + n, 5, 1, Pal.Iron[3]);
                }
            }
        }

        front.Rect(64, 0, 33, 27, Pal.Stone[3]);
        front.Rect(66, 0, 29, 25, Pal.Stone[4]);
        front.Door(80, Pal.Teal.Darker(0.3), Pal.Stone[1], 18, 20, glass: true, twin: true);
        front.Window(53, 8, 8, 11, Pal.Whitewash[3], sill: Pal.Stone[4]);
        front.Window(101, 8, 8, 11, Pal.Whitewash[3], sill: Pal.Stone[4]);
        s.Awning(4.5, 6.5, 6.875, 0.4375, 31, 4, Rgb.Of(64, 96, 78), Rgb.Of(64, 96, 78));
        s.Front(6.875, 0.5, 11.375).LitSign(80, 32, "MAPLE COURT", Pal.Cream[5], 1, Pal.Iron[1]);
        s.Steps(5.0, 6.0, 6.875, 3);

        lot.Bush(1.3, 7.4, 0.9);
        lot.Bush(2.4, 7.4, 0.8);
        lot.Bush(3.5, 7.4, 0.9);
        lot.Bush(7.6, 7.4, 0.9);
        lot.Bush(8.7, 7.4, 0.8);
        s.TrashCan(10.25, 7.35);
        s.TrashCan(10.85, 7.35);
        s.Hydrant(6.8, 7.6);
    }

    public static void Trailer(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Dirt, true);
        lot.Patch(Paving.Gravel, 0.2, 2.6, 5.8, 3.7, true);
        lot.Patch(Paving.Gravel, 2.1, 3.0, 2.9, 4.0, true);
        lot.Weeds(0.3, 0.4, false);
        lot.Weeds(5.8, 0.4, false);

        double xa = 0.25;
        double xb = 5.5;
        double y0 = 0.6;
        double y1 = 2.7;
        int floor = 6;
        int top = 29;

        // Skirting, with a panel or two gone.
        (Face skirt, Face skirtSide) = s.Block(xa + 0.0625, y0, xb - 0.0625, y1 - 0.0625, 0, floor, Mats.Corrugated(Pal.Weathered, 63, 2.2));
        skirt.Rect(54, 0, 9, 5, Pal.Black);
        skirt.Rect(8, 0, 5, 4, Pal.Black);
        skirtSide.Rect(12, 0, 7, 4, Pal.Black);

        Material metal = Mats.Corrugated(Pal.Whitewash, 64, 3.2);
        (Face front, Face side) = s.Block(xa, y0, xb, y1, floor, top, metal);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, floor, f.Length, 1, Pal.Iron[2]);
            f.Rect(0, floor + 5, f.Length, 3, Pal.Teal);
            f.Rect(0, floor + 8, f.Length, 1, Pal.Teal.Darker(0.3));
            f.Rect(0, top - 2, f.Length, 2, Pal.Metal[2]);
        }

        // Rust runs down from the roof and creeps up from the floor.
        foreach ((int u, int length) in new[] { (3, 9), (19, 5), (47, 13), (66, 7), (80, 11) })
        {
            front.Rect(u, top - 2 - length, 1, length, Pal.Rust[3]);
            front.Rect(u + 1, top - 2 - (length / 2), 1, length / 2, Pal.Rust[4]);
        }

        front.Fill(70, floor + 1, 12, 4, (i, j) => Dither.Hash01(i, j, 65) > 0.35 + (j * 0.14) ? Pal.Rust[3] : null);
        side.Fill(2, floor + 1, 10, 4, (i, j) => Dither.Hash01(i, j, 66) > 0.35 + (j * 0.14) ? Pal.Rust[2] : null);

        front.Window(8, 17, 10, 7, Pal.Metal[3]);
        front.Window(49, 17, 12, 7, Pal.Metal[3]);
        front.Window(69, 17, 7, 7, Pal.Metal[3], cross: false);
        // One pane is patched with cardboard.
        front.Rect(55, 18, 6, 5, Rgb.Of(166, 132, 88));
        side.Window(11, 17, 11, 7, Pal.Metal[3]);
        front.Door(front.U(2.5), Pal.Cream[3], Pal.Metal[2], 10, 17, sill: floor);
        front.Rect(front.U(2.5) - 2, floor + 11, 4, 3, Pal.Window);

        // The roof, its seams and what holds it down.
        s.Quad(xa, y0, xb, y1, top, hit => Dither.Pick(Pal.Metal, 3.3 - (((int)Math.Floor(hit.U + 800) % 12) == 0 ? 1.2 : 0) + ((Dither.Hash01(hit.X / 3, hit.Y / 2, 67) - 0.5) * 0.9), hit.X, hit.Y));
        s.Quad(3.4, 0.9, 4.1, 1.5, top, Pal.Rust[3]);
        s.Line(xa, y1, top, xb, y1, top, Pal.Metal[5]);
        s.Line(xb, y0, top, xb, y1, top, Pal.Metal[4]);
        s.Box(0.9, 1.1, top, 1.8, 1.9, top + 6, Pal.Metal[2]);
        foreach ((double x, double y) in new[] { (2.8, 2.0), (4.5, 1.4) })
        {
            s.Drum(x, y, 5.5, top, top + 3, Rgb.Of(40, 36, 38), Rgb.Of(62, 56, 56));
            s.Disc(x, y, top + 3, 2.5, (_, _, _) => Pal.Black);
        }

        s.Post(5.0, 0.9, top, top + 17, Pal.Iron[3]);
        s.Line(4.7, 0.9, top + 16, 5.3, 0.9, top + 16, Pal.Iron[3]);
        s.Line(4.8, 0.9, top + 13, 5.2, 0.9, top + 13, Pal.Iron[3]);

        // The towing hitch at the end.
        s.Line(xb, 1.2, floor - 2, 5.95, 1.65, 2, Pal.Iron[2]);
        s.Line(xb, 2.1, floor - 2, 5.95, 1.65, 2, Pal.Iron[3]);
        s.Post(5.85, 1.65, 0, 4, Pal.Iron[2], 2);

        s.Awning(2.0, 3.0, y1, 0.375, 30, 3, Pal.Rust[4], Pal.Cream[3], 4);
        s.Steps(2.125, 2.875, y1, 2, 3, Pal.Wood[3]);

        // A propane tank on its blocks.
        s.Box(3.9, 3.05, 0, 4.05, 3.35, 3, Pal.Concrete[2]);
        s.Box(4.75, 3.05, 0, 4.9, 3.35, 3, Pal.Concrete[2]);
        s.Capsule(3.9, 4.85, 3.2, 8, 5, Pal.Whitewash[3]);
        s.Post(4.4, 3.2, 12, 16, Pal.Metal[2], 2);

        s.Tyres(0.5, 3.3, 2);
        s.TrashCan(5.55, 3.1);

        // A folding chair by the door.
        s.Post(3.2, 3.35, 0, 6, Pal.Metal[3]);
        s.Post(3.55, 3.35, 0, 6, Pal.Metal[2]);
        s.Box(3.15, 3.1, 5, 3.6, 3.4, 6, Pal.Green);
        s.Box(3.15, 3.05, 6, 3.6, 3.12, 13, Pal.Green);
        s.Mailbox(1.75, 3.75, Pal.Rust[2]);
        lot.Weeds(0.9, 3.8);
        lot.Weeds(5.2, 3.75);
        lot.Weeds(1.8, 2.95);
    }

    private static void Hedge(Scene s, double x0, double y0, double x1, double y1, int height)
    {
        Material leaves = (shade, u, v, x, y) => Dither.Pick(Nature.Pine, 2.1 + shade + ((Dither.Hash01(x, y, 71) - 0.5) * 1.8), x, y);
        s.Block(x0, y0, x1, y1, 0, height, leaves);
        s.Quad(x0, y0, x1, y1, height, hit => Dither.Pick(Nature.Oak, 2.1 + ((Dither.Hash01(hit.X, hit.Y, 72) - 0.5) * 1.8), hit.X, hit.Y));
    }

    private static void Topiary(Scene s, double x, double y)
    {
        s.Drum(x, y, 4, 0, 5, Pal.Terracotta[3]);
        s.Cone(x, y, 5.5, 5, 17, [Nature.Pine[0], Nature.Pine[1], Nature.Pine[2], Nature.Pine[3], Nature.Oak[2]], 3);
    }

    private static void Dormer(Scene s, double x0, double x1, double front, int foot, int head)
    {
        // The dormer's cheek meets the roof it sits on, which falls toward the front at a fixed pitch.
        double back = front - 0.9;
        s.RightFace(x1, [(back, head), (front, foot), (front, head)], _ => Pal.Whitewash[2]);
        Face face = s.Front(front, x0, x1);
        face.Wall(foot, head, Mats.Plain(Pal.Whitewash[4]));
        face.Window(3, foot + 2, face.Length - 6, head - foot - 4, Pal.Whitewash[5]);
        s.GableY(x0, back, x1, front, head, 7, 0.0625, Pal.Slate, Mats.Plain(Pal.Whitewash[4]));
    }

    public static void Mansion(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Gravel, 3.625, 6.0, 7.375, 8.0);
        lot.Patch(Paving.Pavers, 5.0, 7.0, 6.0, 9.0);
        lot.Tree(0.4, 0.8, Nature.Oak, 1.0, false);
        lot.Pine(11.3, 0.6, 1.0, false);
        Hedge(s, 0.25, 1.5, 0.625, 6.5, 8);

        double y1 = 6.0;
        int h = 58;
        Material wall = Mats.Ashlar(Pal.Cream, 73, 4.0, 14, 7);
        (Face front, Face side) = s.Block(1.0, 1.0, 10.0, y1, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.GreyStone, 74));
            f.Rect(0, 29, f.Length, 3, Pal.Whitewash[4]);
            f.Rect(0, h - 5, f.Length, 5, Pal.Whitewash[4]);
            for (int u = 1; u < f.Length; u += 4)
            {
                f.Rect(u, h - 7, 2, 2, Pal.Whitewash[3]);
            }

            for (int v = 6; v < h - 7; v += 6)
            {
                f.Rect(0, v, 4, 4, Pal.Whitewash[3]);
                f.Rect(f.Length - 4, v, 4, 4, Pal.Whitewash[3]);
            }
        }

        Rgb shutter = Rgb.Of(52, 78, 66);
        foreach (int u in new[] { 11, 31, 51, 85, 105, 125 })
        {
            front.Window(u, 10, 8, 14, Pal.Whitewash[5], shutter: shutter);
            front.Window(u, 36, 8, 13, Pal.Whitewash[5], shutter: shutter);
        }

        front.Window(66, 35, 12, 13, Pal.Whitewash[5]);
        foreach (int u in new[] { 11, 35, 59 })
        {
            side.Window(u, 10, 10, 14, Pal.Whitewash[5]);
            side.Window(u, 36, 10, 13, Pal.Whitewash[5]);
        }

        front.Door(front.U(5.5), Pal.Black.Lighter(0.08), Pal.Whitewash[5], 16, 22, twin: true, sill: 4);
        front.Rect(front.U(5.5) - 8, 27, 16, 2, Pal.Window);

        s.Hip(1.0, 1.0, 10.0, y1, h, 28, 0.25, Pal.Slate);
        foreach (double x in new[] { 2.4, 8.1 })
        {
            s.Chimney(x, 2.2, h + 21, h + 44, Pal.TanBrick);
        }

        Dormer(s, 2.2, 3.1, 5.6, h + 7, h + 19);
        Dormer(s, 7.9, 8.8, 5.6, h + 7, h + 19);

        // The conservatory on the east end.
        Material trim = Mats.Plain(Pal.Whitewash[4]);
        (Face wing, Face wingSide) = s.Block(10.0, 2.0, 11.375, 5.25, 0, 33, wall);
        s.FlatRoof(10.0, 2.0, 11.375, 5.25, 28, 5, trim, Pal.Whitewash[5], Pal.Slate);
        wing.Part(0, 0, wing.Length, 6, Mats.Ashlar(Pal.GreyStone, 74));
        wing.Arch(6, 8, 10, 18, Pal.Whitewash[5]);
        foreach (int u in new[] { 5, 21, 37 })
        {
            wingSide.Part(0, 0, wingSide.Length, 6, Mats.Ashlar(Pal.GreyStone, 74));
            wingSide.Arch(u, 8, 10, 18, Pal.Whitewash[5]);
        }

        // The portico: a deck, four columns and a pediment, shallow so the door stays in sight between them.
        s.Box(3.625, y1, 0, 7.375, 6.75, 4, Pal.Stone[3]);
        s.Steps(4.75, 6.25, 6.75, 2, 2, Pal.Stone[4]);
        foreach (double x in new[] { 3.8125, 4.3125, 6.75, 7.1875 })
        {
            Civic.Column(s, x, 6.5625, 4, 47, 3.0);
        }

        s.Block(3.625, y1, 7.375, 6.75, 47, 55, Mats.Plain(Pal.Whitewash[4]));
        Face frieze = s.Front(6.75, 3.625, 7.375);
        frieze.Rect(0, 47, frieze.Length, 1, Pal.Whitewash[2]);
        frieze.Rect(0, 54, frieze.Length, 1, Pal.Whitewash[5]);
        for (int u = 4; u < frieze.Length - 2; u += 5)
        {
            frieze.Rect(u, 49, 2, 4, Pal.Whitewash[2]);
        }

        s.GableY(3.625, y1, 7.375, 6.75, 55, 16, 0.125, Pal.Slate, Mats.Stucco(Pal.Whitewash, 75, 4.0));
        s.Front(6.75, 3.625, 7.375).Round(30, 61, 4, d => d > 3 ? Pal.Gold : Pal.Window);

        // The tidy garden.
        s.Lantern(4.1, 7.75, 16);
        s.Lantern(6.9, 7.75, 16);
        Topiary(s, 3.2, 6.5);
        Topiary(s, 7.8, 6.5);
        foreach (double x in new[] { 1.4, 2.4, 8.7, 9.6 })
        {
            lot.Bush(x, 6.45, 0.65);
        }

        lot.Flowers(1.9, 7.2, 14);
        lot.Flowers(3.0, 7.4, 10);
        lot.Flowers(8.0, 7.3, 14);
        lot.Flowers(9.4, 7.1, 12);
        Topiary(s, 11.2, 6.3);
        Hedge(s, 0.25, 8.25, 4.5, 8.625, 8);
        Hedge(s, 6.5, 8.25, 11.75, 8.625, 8);
        Hedge(s, 11.375, 6.75, 11.75, 8.25, 8);
        foreach (double x in new[] { 4.5, 6.25 })
        {
            s.Box(x, 8.25, 0, x + 0.25, 8.625, 14, Pal.Stone[4]);
            s.Box(x - 0.0625, 8.1875, 14, x + 0.3125, 8.6875, 16, Pal.Stone[5]);
            s.Drum(x + 0.125, 8.4375, 2.4, 16, 20, Pal.Stone[3]);
        }
    }

    public static void Motel(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 2.75;
        Material wall = Mats.Stucco(Pal.Cream);
        (Face front, Face side) = s.Block(0.5, 0.25, 13.25, y1, 0, 44, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 2, Pal.Concrete[2]);
        }

        // Rooms: a door and a window each, on two floors.
        double[] rooms = [4.25, 5.75, 7.25, 8.75, 10.25, 11.75];
        int n = 0;
        front.Window(8, 29, 12, 8, Parts.Trim);
        front.Window(40, 29, 12, 8, Parts.Trim);
        foreach (double gx in rooms)
        {
            int u = front.U(gx);
            Rgb paint = (n++ % 2) == 0 ? Pal.Teal : Pal.Red;
            front.Rect(u - 5, 23, 10, 16, Parts.Trim);
            front.Rect(u - 4, 23, 8, 15, paint);
            front.Set(u + 2, 29, Pal.Gold);
            front.Rect(u - 1, 35, 2, 2, Pal.Gold.Lighter(0.3));
            front.Window(u + 8, 28, 8, 8, Parts.Trim, cross: false);
            front.Rect(u + 12, 28, 1, 8, Parts.Trim);
        }

        n = 1;
        foreach (double gx in rooms)
        {
            int u = front.U(gx);
            Rgb paint = (n++ % 2) == 0 ? Pal.Teal : Pal.Red;
            front.Rect(u - 5, 0, 10, 17, Parts.Trim);
            front.Rect(u - 4, 0, 8, 16, paint);
            front.Set(u + 2, 7, Pal.Gold);
            front.Rect(u - 1, 12, 2, 2, Pal.Gold.Lighter(0.3));
            front.Window(u + 8, 6, 8, 9, Parts.Trim, cross: false);
            front.Rect(u + 12, 6, 1, 9, Parts.Trim);
        }

        // The office, where the main door is.
        front.Shopfront(2, 4, 21, 12, Pal.Iron[2], 10);
        front.Door(front.U(2.5), Pal.Iron[2], Parts.Trim, 11, 17, glass: true);
        front.LitSign(32, 20, "OFFICE", Pal.Cream[5], 1, Pal.Red.Darker(0.2));
        side.Window(10, 28, 10, 8, Parts.Trim);
        side.Window(10, 7, 10, 8, Parts.Trim);

        s.FlatRoof(0.5, 0.25, 13.25, y1, 44, 3, wall, Pal.Teal, Pal.Asphalt, () =>
        {
            s.AcUnit(2.0, 0.75, 44);
            s.AcUnit(6.0, 0.75, 44);
            s.AcUnit(10.0, 0.75, 44);
        });
        s.Box(0.5, y1, 41, 13.25, y1 + 0.375, 44, Pal.Teal);

        // The walkway and its stair.
        s.Box(3.5, y1, 20, 13.25, y1 + 0.4375, 22, Pal.Concrete[4]);
        s.Front(y1, 3.5, 13.25).Shadow(0, 17, 156, 3, 0.25);
        for (double x = 3.5625; x <= 13.2; x += 1.375)
        {
            s.Post(x, y1 + 0.4375, 0, 20, Pal.Teal, 1);
        }

        s.Line(3.5, y1 + 0.4375, 29, 13.25, y1 + 0.4375, 29, Parts.Trim);
        for (double x = 3.625; x < 13.25; x += 0.25)
        {
            s.Line(x, y1 + 0.4375, 22, x, y1 + 0.4375, 29, Parts.Trim.Darker(0.15));
        }

        for (int step = 0; step < 11; step++)
        {
            double sy = 0.5 + (step * 0.2);
            s.Box(13.25, sy, step * 2, 13.625, sy + 0.25, (step * 2) + 2, Pal.Concrete[3]);
        }

        s.Line(13.625, 0.5, 9, 13.625, 2.75, 31, Pal.Teal);

        // The roadside sign.
        s.Post(14.5, 3.75, 0, 40, Pal.Iron[3], 2);
        s.Post(15.25, 3.75, 0, 40, Pal.Iron[3], 2);
        Face sign = s.Board(13.875, 15.9375, 3.75, 38, 86, Pal.Blue.Darker(0.35));
        sign.Rect(0, 84, sign.Length, 2, Pal.Red);
        sign.Rect(0, 38, sign.Length, 2, Pal.Red);
        sign.Neon(16, 81, "SLEEPY", Pal.Green.Lighter(0.35));
        sign.Neon(16, 73, "PINES", Pal.Green.Lighter(0.35));
        sign.Neon(16, 65, "MOTEL", Pal.Pink);
        sign.LitSign(16, 42, "VACANCY", Pal.Cream[5], 1, Pal.Gold);
        for (int u = 5; u < 28; u += 3)
        {
            sign.Raw(u, 55, Pal.Glow);
        }

        sign.Rect(7, 54, 20, 1, Pal.Yellow);
        sign.Rect(7, 56, 20, 1, Pal.Yellow);
        for (int k = 0; k < 4; k++)
        {
            sign.Set(5 + k, 55 - k, Pal.Yellow);
            sign.Set(5 + k, 55 + k, Pal.Yellow);
        }

        s.Disc(14.9375, 3.65, 90, 5, (_, _, r) => r > 0.65 ? Pal.Yellow : Pal.Glow);

        s.TrashCan(0.6, 3.35);
        lot.Bush(14.4, 4.4, 0.8);
        lot.Bush(15.3, 4.4, 0.7);
        lot.Bush(13.9, 1.0, 0.9, false);
        lot.Tree(15.0, 1.2, Nature.Light, 0.85, false);
    }
}
static class Shops
{
    public static void Diner(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 4.75;
        (Face front, Face side) = s.Block(0.75, 1.0, 9.25, y1, 0, 29, Mats.Chrome());
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 2, Pal.Iron[2]);
            f.Rect(0, 7, f.Length, 3, Pal.Red);
            f.Rect(0, 10, f.Length, 1, Pal.Red.Darker(0.3));
            f.Rect(0, 24, f.Length, 2, Pal.Red);
        }

        // A continuous band of windows with the booths' red backs showing at the sill.
        foreach ((Face f, int from, int to) in new[] { (front, 4, 50), (front, 72, 132), (side, 4, 56) })
        {
            f.Rect(from - 1, 11, to - from + 2, 13, Pal.Chrome[1]);
            f.Rect(from, 12, to - from, 11, Pal.Window);
            for (int u = from + 11; u < to - 3; u += 12)
            {
                f.Rect(u, 12, 2, 11, Pal.Chrome[4]);
            }

            for (int u = from + 2; u + 7 < to; u += 12)
            {
                f.Rect(u, 12, 7, 3, Pal.Red.Darker(0.15));
                f.Set(u + 3, 21, Pal.Yellow);
                f.Rect(u + 2, 20, 3, 1, Pal.Yellow.Darker(0.2));
            }
        }

        front.Door(60, Pal.Chrome[4], Pal.Chrome[1], 12, 22, glass: true);
        front.Rect(front.Length - 2, 2, 2, 27, Pal.Chrome[5]);

        // The rounded roof, built up of narrowing courses.
        (double Inset, int Z0, int Z1)[] courses = [(-0.125, 29, 32), (0.0625, 32, 35), (0.25, 35, 38), (0.5625, 38, 40)];
        foreach ((double inset, int z0, int z1) in courses)
        {
            Material band = z0 == 32 ? Mats.Plain(Pal.Red) : Mats.Chrome();
            s.Block(0.75 + inset, 1.0 + inset, 9.25 - inset, y1 - inset, z0, z1, band);
            s.Quad(0.75 + inset, 1.0 + inset, 9.25 - inset, y1 - inset, z1, hit => Dither.Pick(Pal.Chrome, 3.4 - (((int)Math.Floor(hit.U + 800) % 10) == 0 ? 1.2 : 0), hit.X, hit.Y));
        }

        s.AcUnit(7.25, 1.9, 40, 1.0, 0.8, 6);
        s.VentPipe(2.0, 2.0, 40, 6);
        s.Post(2.75, 3.375, 40, 46, Pal.Iron[2], 2);
        s.Post(6.25, 3.375, 40, 46, Pal.Iron[2], 2);
        Face sign = s.Board(2.25, 6.75, 3.375, 44, 76, Pal.Blood.Darker(0.35));
        sign.Rect(0, 44, sign.Length, 1, Pal.Yellow);
        sign.Rect(0, 75, sign.Length, 1, Pal.Yellow);
        for (int u = 2; u < sign.Length; u += 5)
        {
            sign.Raw(u, 45, Pal.Glow);
            sign.Raw(u, 74, Pal.Glow);
        }

        sign.Neon(36, 73, "DOT'S", Pal.Yellow, 2);
        sign.Neon(36, 57, "DINER", Pal.Pink, 2);

        // A giant cup of coffee.
        s.Drum(7.0, 3.5, 7, 40, 52, Pal.Whitewash[3], Rgb.Of(92, 58, 40));
        s.Disc(7.0, 3.5, 45, 7.2, (x, y, r) => r > 0.85 ? Pal.Red : null);
        Pt cup = s.P(7.0, 3.5, 46);
        foreach ((int dx, int dy) in new[] { (7, -3), (8, -3), (9, -2), (9, -1), (9, 0), (8, 1), (7, 1) })
        {
            s.Canvas.Set((int)cup.X + dx, (int)cup.Y + dy, Pal.Whitewash[3]);
        }

        foreach ((int dx, int dy) in new[] { (-2, -10), (-1, -11), (-1, -12), (-2, -13), (2, -9), (3, -10), (3, -11), (2, -12), (2, -13), (3, -14) })
        {
            s.Canvas.Set((int)cup.X + dx, (int)cup.Y + dy, Pal.Whitewash[2]);
        }

        s.Steps(4.0, 5.0, y1, 2);
        lot.Bush(1.1, 5.25, 0.65);
        lot.Bush(2.0, 5.25, 0.65);
        lot.Bush(7.7, 5.25, 0.65);
        lot.Bush(8.6, 5.25, 0.65);
        s.TrashCan(9.35, 4.2);
        s.Bench(5.75, 5.25);
    }

    public static void Supermarket(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 8.75;
        const int h = 48;
        Material wall = Mats.Panels(Pal.Cream, 32, 16, 3.5);
        (Face front, Face side) = s.Block(0.5, 0.5, 15.5, y1, 0, h + 6, wall);
        s.FlatRoof(0.5, 0.5, 15.5, y1, h, 6, wall, Rgb.Of(72, 120, 80), Pal.Concrete, () =>
        {
            for (int i = 0; i < 4; i++)
            {
                s.AcUnit(1.5 + (i * 3.5), 1.25, h, 1.75, 1.25, 10);
            }

            for (int i = 0; i < 3; i++)
            {
                s.Skylight(2.0 + (i * 4.5), 4.0, h, 2.5, 1.25);
                s.Skylight(2.0 + (i * 4.5), 6.25, h, 2.5, 1.25);
            }

            s.VentPipe(14.25, 3.0, h);
            s.VentPipe(14.25, 4.0, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Brick(Pal.Brick));
            f.Rect(0, 28, f.Length, 3, Rgb.Of(72, 120, 80));
        }

        front.Shopfront(30, 3, 168, 22, Pal.Iron[3], 14);

        // Produce and posters behind the glass.
        for (int u = 36; u < 90; u += 18)
        {
            front.Rect(u, 4, 11, 5, Pal.Wood[2]);
            for (int i = 0; i < 11; i++)
            {
                front.Set(u + i, 9, i % 3 == 0 ? Pal.Red : i % 3 == 1 ? Pal.Orange : Pal.Green.Lighter(0.2));
            }
        }

        foreach (int u in new[] { 142, 164 })
        {
            front.Rect(u, 9, 9, 10, Pal.Whitewash[3]);
            front.Rect(u + 2, 14, 5, 3, Pal.Red);
            front.Rect(u + 2, 11, 5, 1, Pal.Black);
        }

        front.Rect(98, 0, 30, 26, Pal.Iron[3]);
        front.Door(112, Pal.Metal[4], Pal.Metal[2], 24, 23, glass: true, twin: true);
        front.Rect(16 + 90, 25, 12, 2, Pal.Black);
        s.Awning(2.5, 12.75, y1, 0.5, 33, 5, Rgb.Of(72, 120, 80), Rgb.Of(232, 220, 190), 8);

        // The great sign, standing proud of the parapet.
        Face sign = s.Board(4.0, 11.0, y1 + 0.0625, 36, 60, Rgb.Of(52, 92, 62));
        sign.Rect(0, 36, sign.Length, 1, Pal.Gold);
        sign.Rect(0, 59, sign.Length, 1, Pal.Gold);
        sign.Rect(22, 44, 82, 14, Pal.Cream[5]);
        sign.TextCentred(63, 55, "VALUMART", Pal.Glow, 2);
        sign.TextCentred(63, 42, "GROCERIES", Pal.Yellow);
        sign.Round(12, 47, 5, d => d > 4 ? Pal.Blood : Pal.Red);
        sign.Rect(12, 52, 1, 3, Pal.Wood[2]);
        sign.Rect(13, 53, 3, 2, Pal.Green.Lighter(0.3));
        sign.Round(100, 47, 5, d => d > 4 ? Pal.Orange.Darker(0.3) : Pal.Orange);
        sign.Rect(101, 52, 3, 2, Pal.Green.Lighter(0.3));

        side.RollDoor(14, 0, 30, 24, Pal.Metal[3]);
        side.Window(64, 8, 14, 10, Pal.Iron[3]);
        side.Window(92, 8, 14, 10, Pal.Iron[3]);
        side.Door(118, Pal.Iron[3], Pal.Concrete[2]);

        // The cart bay.
        s.Fence(12.5, 10.25, 14.75, 10.25, Pal.Metal[3], 9, 0.75, [9]);
        for (int i = 0; i < 5; i++)
        {
            s.Cart(12.7 + (i * 0.34), 10.7);
        }

        s.Fence(12.5, 11.125, 14.75, 11.125, Pal.Metal[4], 9, 0.75, [9]);
        Face carts = s.Board(14.75, 15.75, 10.7, 16, 26, Pal.Blue);
        carts.Text(1, 23, "CART", Pal.White);
        s.Post(15.25, 10.6, 0, 16, Pal.Metal[3]);
        s.LampPost(1.0, 11.0, 42);
        s.LampPost(15.0, 8.0 + 1.25, 42);
        s.TrashCan(9.75, 9.25);
        s.Crate(1.0, 9.0, 0);
        s.Crate(1.75, 9.0, 0);
        lot.Bush(2.8, 9.25, 0.7);
        lot.Bush(3.8, 9.25, 0.7);
    }

    public static void GasStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 4.875, 2.0, 10.0, 8.0);
        lot.Patch(Paving.Asphalt, 0.0, 4.75, 4.875, 8.0);
        lot.Patch(Paving.Sidewalk, 0.375, 3.75, 4.875, 4.625);
        lot.Patch(_ => Pal.Yellow.Darker(0.1), 0.25, 7.5, 9.75, 7.5625);

        const double y1 = 3.75;
        Material wall = Mats.Stucco(Pal.Whitewash);
        (Face front, Face side) = s.Block(0.5, 0.5, 4.75, y1, 0, 32, wall);
        s.FlatRoof(0.5, 0.5, 4.75, y1, 28, 4, wall, Pal.Red, Pal.Asphalt, () => s.AcUnit(1.25, 1.0, 28));

        // The price pole stands behind the pumps.
        s.Post(9.0, 1.0, 0, 44, Pal.Metal[3], 3);
        Face price = s.Board(7.8125, 10.0, 1.0625, 42, 74, Pal.Whitewash[4]);
        price.Rect(0, 62, price.Length, 12, Pal.Red);
        price.Rect(2, 64, price.Length - 4, 9, Pal.Cream[5]);
        price.TextCentred(17, 71, "STARWAY", Pal.Glow);
        price.Text(3, 58, "REG", Pal.Black);
        price.Text(18, 58, "349", Pal.Glow);
        price.Text(3, 50, "PRM", Pal.Black);
        price.Text(18, 50, "399", Pal.Glow);
        price.Rect(0, 52, price.Length, 1, Pal.Concrete[3]);

        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.Concrete[1]);
            f.Rect(0, 22, f.Length, 3, Pal.Red);
        }

        front.Shopfront(3, 4, 20, 15, Pal.Iron[3], 10);
        front.Door(32, Pal.Metal[3], Pal.Iron[3], 11, 18, glass: true);
        front.Shopfront(42, 4, 22, 15, Pal.Iron[3], 11);
        front.LitSign(34, 23, "MINI MART", Pal.Cream[5], 1, Pal.Red);
        side.Shopfront(6, 5, 24, 13, Pal.Iron[3], 12);

        // An ice chest by the door.
        s.Box(4.75, 2.9, 0, 5.15, 3.7, 12, Pal.Whitewash[4]);
        s.SideFace(5.15, 2.9, 3.7).Text(1, 8, "ICE", Pal.Blue);

        // Pump islands, pumps and the canopy over them.
        foreach (double px in new[] { 6.25, 8.375 })
        {
            s.Box(px - 0.375, 4.25, 0, px + 0.375, 5.875, 3, Pal.Concrete[3]);
            s.Post(px, 4.5, 3, 34, Pal.Metal[4], 3);
            s.Box(px - 0.25, 5.125, 3, px + 0.25, 5.5, 19, Pal.Whitewash[4]);
            s.Box(px - 0.28125, 5.09375, 19, px + 0.28125, 5.53125, 22, Pal.Red);
            Face pump = s.Front(5.5, px - 0.25, px + 0.25);
            pump.Rect(1, 12, 6, 5, Pal.Window);
            pump.Rect(1, 6, 6, 4, Pal.Red);
            pump.Set(2, 4, Pal.Black);
            pump.Set(5, 4, Pal.Yellow);
            Face hose = s.SideFace(px + 0.25, 5.125, 5.5);
            hose.Rect(2, 6, 1, 9, Pal.Black);
            hose.Rect(2, 15, 3, 2, Pal.Iron[3]);
        }

        s.Box(5.25, 3.0, 34, 9.6875, 6.0, 45, Pal.Whitewash[4]);
        Face fascia = s.Front(6.0, 5.25, 9.6875);
        fascia.Rect(0, 34, fascia.Length, 2, Pal.Red.Darker(0.2));
        fascia.Rect(0, 43, fascia.Length, 2, Pal.Red);
        fascia.Text(30, 41, "GAS", Pal.Glow);
        for (int u = 4; u < 22; u += 5)
        {
            fascia.Raw(u, 38, Pal.Glow);
            fascia.Raw(u + 42, 38, Pal.Glow);
        }

        Face fasciaSide = s.SideFace(9.6875, 3.0, 6.0);
        fasciaSide.Rect(0, 34, fasciaSide.Length, 2, Pal.Red.Darker(0.2));
        fasciaSide.Rect(0, 43, fasciaSide.Length, 2, Pal.Red);
        s.Quad(5.5, 3.25, 9.4375, 5.75, 45, hit => Dither.Pick(Pal.Whitewash, 3.2, hit.X, hit.Y));

        s.TrashCan(4.9, 4.6);
        s.Tyres(0.7, 4.3, 2);
        lot.Bush(0.8, 6.8, 0.7);
        lot.Weeds(0.4, 5.5);
    }

    public static void Bar(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Sidewalk, 0.25, 5.0, 7.75, 6.25);

        const double y1 = 5.0;
        const int h = 38;
        Material wall = Mats.Brick(Pal.DimBrick, 7);
        (Face front, Face side) = s.Block(0.5, 0.5, 7.25, y1, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 7.25, y1, h, 5, wall, Pal.GreyStone[1], Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.VentPipe(5.5, 2.0, h, 10);
            s.Box(3.5, 1.0, h, 4.5, 1.75, h + 6, Pal.Rust[2]);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.GreyStone[0]);
        }

        // Boarded frontage in dark wood round the door.
        front.Part(24, 0, 48, 21, Mats.Planks(Pal.Wood, 16, 1.4));
        front.Rect(24, 21, 48, 2, Pal.Wood[3]);
        front.Door(48, Pal.Wood[2], Pal.Wood[4], 12, 18);
        front.Round(48, 12, 3, d => d > 2 ? Pal.Gold : Pal.Window);
        front.Window(29, 9, 9, 8, Pal.Wood[1]);
        front.Window(59, 9, 9, 8, Pal.Wood[1]);
        front.Window(6, 13, 11, 9, Pal.GreyStone[1]);
        front.Window(84, 13, 17, 9, Pal.GreyStone[1]);
        front.Neon(93, 19, "OPEN", Pal.Green.Lighter(0.35));

        // The neon sign over the door.
        Face board = s.Board(1.875, 5.125, y1 + 0.0625, 24, 50, Pal.Black);
        board.Rect(1, 25, board.Length - 2, 1, Pal.Blue.Lighter(0.3));
        board.Rect(1, 48, board.Length - 2, 1, Pal.Blue.Lighter(0.3));
        board.Neon(26, 46, "RUSTY NAIL", Pal.Yellow);
        board.Neon(26, 37, "BAR", Pal.Pink, 2);

        // A foaming mug in tubes on the side wall.
        side.Rect(24, 12, 22, 24, Pal.Black);
        side.Rect(29, 16, 10, 13, Pal.Yellow);
        side.Rect(31, 18, 6, 9, Pal.Black);
        side.Rect(32, 18, 1, 9, Pal.Glow);
        side.Rect(35, 18, 1, 9, Pal.Glow);
        side.Rect(39, 19, 4, 1, Pal.Yellow);
        side.Rect(39, 25, 4, 1, Pal.Yellow);
        side.Rect(42, 20, 1, 5, Pal.Yellow);
        foreach (int u in new[] { 28, 31, 34, 37 })
        {
            side.Rect(u, 29, 3, 3, Pal.White);
            side.Set(u + 1, 32, Pal.White);
            side.Set(u + 1, 30, Pal.Glow);
        }

        side.Window(6, 13, 11, 9, Pal.GreyStone[1]);
        side.Window(54, 13, 11, 9, Pal.GreyStone[1]);

        s.Lantern(2.0, 5.35, 18);
        s.Barrel(0.8, 5.5);
        s.Barrel(1.45, 5.6);
        s.Barrel(1.1, 5.55, 11);
        s.Bench(5.5, 5.5);
        s.Crate(6.9, 5.2, 0, 0.5);
        s.TrashCan(7.55, 3.0);
        lot.Weeds(7.6, 1.2);
        lot.Weeds(0.4, 6.6);
    }

    public static void Laundromat(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.0;
        const int h = 40;
        Material wall = Mats.Panels(Pal.BlueSiding, 8, 6, 4.0);
        (Face front, Face side) = s.Block(0.5, 0.5, 7.25, y1, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 7.25, y1, h, 5, wall, Pal.Whitewash[4], Pal.Concrete, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            for (int i = 0; i < 4; i++)
            {
                s.VentPipe(3.5 + (i * 0.8), 1.5, h, 9);
            }

            s.AcUnit(4.5, 3.0, h, 1.0, 0.8, 6);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 2, Pal.Slate[1]);
            f.Rect(0, 25, f.Length, 2, Pal.Whitewash[4]);
        }

        void Machine(Face f, int u, int v)
        {
            f.Rect(u, v, 9, 11, Pal.Whitewash[4]);
            f.Rect(u, v + 9, 9, 1, Pal.Concrete[2]);
            f.Set(u + 7, v + 10, Pal.Red);
            f.Set(u + 2, v + 10, Pal.Blue);
            f.Round(u + 4, v + 4, 3, d => d > 2.2 ? Pal.Metal[2] : d > 1 ? Pal.Blue.Darker(0.3) : Pal.Sky);
        }

        front.Shopfront(4, 3, 36, 20, Pal.Whitewash[4], 18);
        front.Shopfront(57, 3, 46, 20, Pal.Whitewash[4], 23);
        foreach (int u in new[] { 6, 17, 28 })
        {
            Machine(front, u, 3);
        }

        foreach (int u in new[] { 59, 70, 81, 92 })
        {
            Machine(front, u, 3);
        }

        front.Door(48, Pal.Whitewash[3], Pal.Whitewash[5], 12, 20, glass: true);
        side.Shopfront(6, 3, 58, 20, Pal.Whitewash[4], 29);
        for (int u = 9; u < 56; u += 12)
        {
            Machine(side, u, 3);
            Machine(side, u, 14);
        }

        Face sign = s.Board(1.5, 6.25, y1 + 0.0625, 29, 53, Pal.Blue);
        sign.Rect(0, 29, sign.Length, 1, Pal.Whitewash[5]);
        sign.Rect(0, 52, sign.Length, 1, Pal.Whitewash[5]);
        sign.Rect(8, 30, 60, 22, Pal.Cream[5]);
        sign.TextCentred(38, 50, "SUDS", Pal.Blue.Darker(0.2));
        sign.TextCentred(38, 41, "LAUNDRY", Pal.Glow, 2);
        foreach ((int u, int v, int r) in new[] { (5, 34, 3), (3, 41, 2), (71, 37, 3), (68, 32, 1), (72, 43, 1) })
        {
            sign.Round(u, v, r, d => d > r - 0.7 ? Pal.White : Pal.Sky);
        }

        side.LitSign(36, 29, "COIN OP", Pal.Cream[5], 1, Pal.Blue);

        s.Bench(1.0, 5.6);
        s.TrashCan(6.5, 5.5);
        lot.Bush(7.5, 5.5, 0.7);
        s.Crate(7.4, 2.0, 0, 0.45, Pal.Whitewash[3]);
    }

    public static void PawnShop(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.0;
        const int h = 46;
        Material wall = Mats.Brick(Pal.TanBrick, 8);
        (Face front, Face side) = s.Block(0.5, 0.5, 6.5, y1, 0, h + 6, wall);
        s.FlatRoof(0.5, 0.5, 6.5, y1, h, 6, wall, Pal.Wood[3], Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.5, h);
            s.VentPipe(4.5, 1.5, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, h - 2, f.Length, 2, Pal.TanBrick[1]);
        }

        Rgb green = Rgb.Of(48, 78, 64);
        front.Rect(0, 0, front.Length, 25, green);
        front.Rect(0, 0, front.Length, 3, green.Darker(0.35));
        side.Rect(0, 0, 3, 25, green);

        void Bars(Face f, int u, int v, int w, int ht)
        {
            for (int i = 3; i < w; i += 4)
            {
                f.Rect(u + i, v, 1, ht, Pal.Metal[2]);
            }

            f.Rect(u, v + (ht / 2), w, 1, Pal.Metal[2]);
        }

        front.Shopfront(5, 5, 33, 15, Pal.Gold.Darker(0.35), 33);
        front.Shopfront(58, 5, 33, 15, Pal.Gold.Darker(0.35), 33);

        // A guitar, a television, rings and watches.
        front.Round(13, 9, 3, _ => Pal.Orange);
        front.Round(13, 13, 2, _ => Pal.Orange);
        front.Set(13, 10, Pal.Black);
        front.Rect(13, 14, 1, 5, Pal.Wood[3]);
        front.Rect(22, 6, 11, 8, Pal.Wood[4]);
        front.Rect(24, 8, 7, 5, Pal.Reflect);
        front.Rect(61, 6, 28, 1, Pal.Gold.Darker(0.2));
        for (int u = 63; u < 88; u += 5)
        {
            front.Rect(u, 7, 2, 2, Pal.Gold);
            front.Set(u + 2, 12, Pal.Yellow);
            front.Set(u + 1, 13, Pal.Gold);
        }

        Bars(front, 5, 5, 33, 15);
        Bars(front, 58, 5, 33, 15);
        front.Door(48, Pal.Iron[2], Pal.Gold.Darker(0.35), 12, 19, glass: true);
        Bars(front, 44, 5, 8, 12);

        foreach (int u in new[] { 10, 37, 64 })
        {
            front.Window(u, 32, 11, 9, Pal.Wood[4], cross: false);
            Bars(front, u, 32, 11, 9);
        }

        side.Window(10, 8, 12, 12, Pal.Wood[4], cross: false);
        Bars(side, 10, 8, 12, 12);
        side.Window(46, 32, 11, 9, Pal.Wood[4], cross: false);
        Bars(side, 46, 32, 11, 9);
        side.Sign(40, 17, "WE BUY", Pal.Cream[5], Pal.Blood, 1, Pal.Gold);
        side.LitSign(40, 5, "GOLD $", Pal.Cream[5], 1, Pal.Gold);

        Face sign = s.Board(1.25, 5.75, y1 + 0.0625, 22, 49, Pal.Black);
        sign.Rect(0, 22, sign.Length, 1, Pal.Gold);
        sign.Rect(0, 48, sign.Length, 1, Pal.Gold);
        sign.TextCentred(36, 46, "GOLD STAR", Pal.Cream[5]);
        sign.TextCentred(36, 35, "PAWN", Pal.Gold.Lighter(0.2), 2);
        sign.TextCentred(8, 35, "$", Pal.Glow, 2);
        sign.TextCentred(64, 35, "$", Pal.Glow, 2);

        // The three golden balls on their bracket, high on the corner.
        s.Post(6.25, 4.75, h + 6, h + 34, Pal.Iron[2], 2);
        s.Line(5.7, 4.75, h + 33, 6.25, 4.75, h + 33, Pal.Iron[3]);
        Pt c = s.P(6.25, 4.75, h + 30);
        foreach ((int dx, int dy) in new[] { (-5, 0), (5, 0), (0, 7) })
        {
            for (int i = -3; i <= 3; i++)
            {
                for (int j = -3; j <= 3; j++)
                {
                    if ((i * i) + (j * j) <= 10)
                    {
                        s.Canvas.Set((int)c.X + dx + i, (int)c.Y + dy + j, i + j < -2 ? Pal.Gold.Lighter(0.45) : i + j > 2 ? Pal.Gold.Darker(0.35) : Pal.Gold);
                    }
                }
            }
        }

        s.TrashCan(0.6, 5.7);
        s.Crate(5.5, 5.6, 0, 0.45);
        lot.Weeds(6.7, 5.0);
    }

    public static void Hardware(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Gravel);
        lot.Patch(Paving.Sidewalk, 0.25, 5.75, 9.25, 7.0);

        const double y1 = 5.75;
        const int h = 36;
        Material wall = Mats.Siding(Pal.BarnRed, 17, 3.2);
        (Face front, Face side) = s.Block(0.5, 0.5, 9.25, y1, 0, h + 4, wall);
        s.FlatRoof(0.5, 0.5, 9.25, y1, h, 4, wall, Pal.Whitewash[3], Pal.Weathered, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.AcUnit(6.5, 2.0, h);
            s.Skylight(3.25, 2.5, h, 2.0, 1.25);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.GreyStone[1]);
            f.Rect(0, 0, 2, h, Pal.Whitewash[3]);
            f.Rect(f.Length - 2, 0, 2, h, Pal.Whitewash[3]);
        }

        front.Shopfront(6, 4, 46, 18, Pal.Whitewash[3], 15);
        front.Shopfront(78, 4, 56, 18, Pal.Whitewash[3], 14);

        // Tools hung up in the windows.
        for (int u = 9; u < 50; u += 8)
        {
            front.Rect(u, 5, 1, 10, Pal.Wood[4]);
            if (u % 3 == 0)
            {
                front.Rect(u - 2, 15, 5, 2, Pal.Metal[4]);
            }
            else
            {
                front.Rect(u - 1, 15, 3, 4, Pal.Metal[3]);
            }
        }

        for (int u = 81; u < 132; u += 7)
        {
            Rgb tin = (u % 3) switch { 0 => Pal.Blue.Lighter(0.1), 1 => Pal.Yellow, _ => Pal.Green.Lighter(0.1) };
            front.Rect(u, 5, 5, 5, tin);
            front.Rect(u, 10, 5, 1, Pal.Metal[5]);
            front.Rect(u + 1, 12, 3, 3, tin.Darker(0.2));
        }

        front.Door(64, Pal.Green, Pal.Whitewash[3], 13, 19, glass: true);
        s.Awning(0.75, 3.75, y1, 0.4375, 29, 4, Rgb.Of(72, 108, 80), Rgb.Of(226, 214, 186));
        s.Awning(5.25, 9.0, y1, 0.4375, 29, 4, Rgb.Of(72, 108, 80), Rgb.Of(226, 214, 186));

        // The false front with the name of the shop.
        Face sign = s.Board(1.75, 7.25, y1 + 0.0625, 29, 53, Pal.Cream[5]);
        sign.Rect(0, 51, sign.Length, 2, Pal.Red);
        sign.Rect(0, 29, sign.Length, 2, Pal.Red);
        sign.TextCentred(44, 49, "MILLER", Pal.Wood[0]);
        sign.TextCentred(44, 41, "HARDWARE", Pal.Blood, 2);
        s.Front(y1 + 0.0625, 3.25, 5.75).Triangle(20, 53, 18, 8, Pal.Cream[5], Pal.Red);

        side.Window(8, 9, 12, 12, Pal.Whitewash[3]);
        side.Sign(54, 20, "TOOLS", Pal.Cream[5], Pal.Black);
        side.Sign(54, 9, "PAINT", Pal.Cream[5], Pal.Black);

        // Lumber, a ladder and paint pails out on the pavement.
        for (int n = 0; n < 4; n++)
        {
            for (int k = 0; k < 4 - n; k++)
            {
                s.Box(0.5 + (n * 0.05), 5.9 + (k * 0.22) + (n * 0.1), n * 3, 2.5 - (n * 0.05), 6.08 + (k * 0.22) + (n * 0.1), (n * 3) + 3, Pal.Wood[4 + ((n + k) % 2)]);
            }
        }

        s.Line(9.35, 3.2, 0, 9.25, 3.0, 34, Pal.Yellow);
        s.Line(9.35, 3.7, 0, 9.25, 3.5, 34, Pal.Yellow);
        for (int z = 4; z < 33; z += 5)
        {
            s.Line(9.34, 3.18, z, 9.34, 3.66, z, Pal.Yellow.Darker(0.15));
        }

        foreach ((double x, double y, Rgb color) in new[] { (6.4, 6.4, Pal.Blue), (6.85, 6.55, Pal.Red), (7.2, 6.25, Pal.Whitewash[3]) })
        {
            s.Drum(x, y, 3.5, 0, 7, Pal.Metal[3], color);
        }

        s.Barrel(8.4, 6.3);
        s.Post(8.4, 6.2, 11, 24, Pal.Wood[3]);
        s.Post(8.6, 6.3, 11, 22, Pal.Wood[4]);
        s.Crate(9.35, 5.0, 0, 0.5);
        s.Tyres(9.6, 1.5, 3);
        s.Barrel(3.0, 6.4, 0, Pal.Metal[2]);
    }

    public static void Convenience(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.25;
        const int h = 32;
        Material wall = Mats.Stucco(Pal.Whitewash);
        (Face front, Face side) = s.Block(0.75, 0.5, 7.25, y1, 0, h + 8, wall);
        s.FlatRoof(0.75, 0.5, 7.25, y1, h, 8, wall, Pal.Iron[3], Pal.Concrete, () =>
        {
            s.AcUnit(1.5, 1.25, h);
            s.AcUnit(4.5, 1.25, h, 1.5, 1.25, 9);
            s.VentPipe(3.5, 3.0, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.Brick[2]);
            f.Rect(0, 24, f.Length, 15, Pal.Whitewash[5]);
            f.Rect(0, 24, f.Length, 2, Pal.Green);
            f.Rect(0, 26, f.Length, 2, Pal.Red);
            f.Rect(0, 37, f.Length, 2, Pal.Orange);
        }

        front.Shopfront(3, 4, 32, 18, Pal.Iron[3], 11);
        front.Door(44, Pal.Metal[4], Pal.Iron[3], 12, 20, glass: true);
        front.Shopfront(54, 4, 47, 18, Pal.Iron[3], 16);
        side.Shopfront(3, 4, 70, 18, Pal.Iron[3], 14);

        // Shelves and posters.
        foreach ((Face f, int from, int to) in new[] { (front, 56, 98), (side, 5, 70) })
        {
            for (int u = from; u < to; u += 3)
            {
                f.Rect(u, 5, 2, 3, (u % 4) switch { 0 => Pal.Red, 1 => Pal.Yellow, 2 => Pal.Teal, _ => Pal.Orange });
                if (u % 5 != 0)
                {
                    f.Rect(u, 10, 2, 2, (u % 7) < 3 ? Pal.Blue.Lighter(0.2) : Pal.Green.Lighter(0.2));
                }
            }
        }

        front.Rect(8, 12, 13, 7, Pal.Yellow);
        front.Text(9, 17, "ATM", Pal.Blood);

        Face sign = s.Board(1.25, 6.75, y1 + 0.0625, 28, 48, Pal.Cream[5]);
        sign.Rect(0, 28, sign.Length, 2, Pal.Red);
        sign.Rect(0, 46, sign.Length, 2, Pal.Orange);
        sign.TextCentred(44, 43, "QUICK STOP", Pal.Glow, 2);
        side.TextCentred(38, 35, "SNACKS", Pal.Blood);

        s.Box(0.9, 5.375, 0, 1.9, 5.875, 13, Pal.Whitewash[4]);
        Face ice = s.Front(5.875, 0.9, 1.9);
        ice.Rect(0, 8, 16, 5, Pal.Blue);
        ice.Text(3, 6, "ICE", Pal.Blue);
        s.Box(5.25, 5.5, 0, 5.75, 5.875, 12, Pal.Red);
        s.Front(5.875, 5.25, 5.75).Rect(1, 5, 6, 5, Pal.White);
        s.Box(5.875, 5.5, 0, 6.375, 5.875, 12, Pal.Blue);
        s.Front(5.875, 5.875, 6.375).Rect(1, 5, 6, 5, Pal.White);
        s.TrashCan(7.0, 5.8);
        s.LampPost(0.5, 6.4, 36);
    }

    public static void PrintShop(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.0;
        const int h = 34;
        Material wall = Mats.Stucco(Pal.Concrete, 19, 4.0);
        (Face front, Face side) = s.Block(0.5, 0.5, 7.25, y1, 0, h + 7, wall);
        s.FlatRoof(0.5, 0.5, 7.25, y1, h, 7, wall, Pal.Slate[3], Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.VentPipe(4.0, 1.5, h);
            s.Skylight(4.75, 2.25, h, 1.75, 1.25);
        });
        Rgb[] inks = [Rgb.Of(56, 150, 176), Rgb.Of(196, 70, 132), Rgb.Of(224, 190, 68), Pal.Black];
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 3, Pal.Slate[1]);
            for (int i = 0; i < 4; i++)
            {
                f.Rect(0, 23 + (i * 2), f.Length, 2, inks[3 - i]);
            }
        }

        front.Shopfront(4, 4, 34, 17, Pal.Whitewash[5], 17);
        front.Shopfront(58, 4, 46, 17, Pal.Whitewash[5], 23);

        // A copier, a rack of cards and stacks of paper behind the glass.
        front.Rect(8, 4, 15, 8, Pal.Whitewash[3]);
        front.Rect(8, 12, 15, 2, Pal.Concrete[1]);
        front.Rect(10, 14, 11, 1, Rgb.Of(150, 220, 170));
        front.Rect(21, 8, 5, 1, Pal.White);
        for (int v = 4; v < 13; v += 2)
        {
            front.Rect(27, v, 8, 1, Pal.White);
        }

        for (int u = 63; u < 100; u += 7)
        {
            front.Rect(u, 9, 5, 7, Pal.White);
            front.Rect(u + 1, 12, 3, 3, inks[(u / 7) % 3]);
            front.Rect(u + 1, 10, 3, 1, Pal.Black);
        }

        front.Door(48, Pal.Slate[2], Pal.Whitewash[5], 12, 19, glass: true);
        side.Shopfront(6, 4, 28, 17, Pal.Whitewash[5], 14);
        side.Window(46, 8, 16, 12, Pal.Whitewash[5]);

        Face sign = s.Board(1.125, 6.625, y1 + 0.0625, 30, 47, Pal.Whitewash[5]);
        sign.Rect(0, 30, sign.Length, 1, Pal.Black);
        sign.Rect(0, 46, sign.Length, 1, Pal.Black);
        sign.TextCentred(44, 43, "INKWELL", Pal.Glow, 2);
        for (int i = 0; i < 4; i++)
        {
            sign.Rect(2 + (i * 4), 31, 3, 2, inks[i]);
        }

        side.TextCentred(36, 38, "PRINT & COPY", Pal.Black);

        s.Crate(0.6, 5.4, 0, 0.55, Pal.TanBrick[3]);
        s.Crate(1.2, 5.45, 0, 0.45, Pal.TanBrick[4]);
        s.Crate(0.65, 5.45, 9, 0.45, Pal.TanBrick[4]);
        s.Drum(6.0, 5.8, 5, 0, 12, Pal.Whitewash[4]);
        s.Disc(6.0, 5.8, 12, 1.8, (_, _, _) => Pal.Wood[2]);
        s.TrashCan(6.9, 5.7);
    }

    public static void AutoShop(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0.0, 7.0, 12.0, 8.0);
        foreach ((double gx, double gy) in new[] { (5.2, 6.4), (7.9, 6.9), (10.2, 6.3) })
        {
            lot.Floor.Disc(gx, gy, 0, 7, (x, y, r) => r < 0.7 || Dither.Threshold(x, y) > 0.6 ? Rgb.Of(58, 52, 54) : null);
        }

        const double y1 = 5.75;
        const int h = 42;
        Material wall = Mats.Corrugated(Pal.Metal, 21, 3.2, Pal.Rust);
        (Face front, Face side) = s.Block(0.5, 0.5, 11.5, y1, 0, h + 4, wall);
        s.FlatRoof(0.5, 0.5, 11.5, y1, h, 4, wall, Pal.Yellow.Darker(0.15), Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.VentPipe(4.5, 1.5, h, 10);
            s.VentPipe(6.0, 1.5, h, 10);
            s.Skylight(7.25, 2.0, h, 2.5, 1.25);
            s.Skylight(3.5, 3.25, h, 2.5, 1.25);
        });

        // The office is brick; the bays are in the tin shed.
        front.Part(0, 0, 54, h, Mats.Brick(Pal.Brick, 23));
        front.Window(5, 8, 12, 11, Pal.Whitewash[3]);
        front.Door(32, Pal.Blue, Pal.Whitewash[3], 11, 18, glass: true);
        front.LitSign(27, 23, "OFFICE", Pal.Cream[5], 1, Pal.Blood);
        side.Window(10, 8, 14, 11, Pal.Iron[2]);
        side.Window(52, 8, 14, 11, Pal.Iron[2]);

        front.RollDoor(60, 0, 32, 28, Pal.Red.Darker(0.1), lights: true);
        front.RollDoor(138, 0, 32, 28, Pal.Red.Darker(0.1), lights: true);

        // The middle bay is open, with a car up on the lift.
        front.Rect(97, 0, 36, 30, Pal.Concrete[2]);
        front.Rect(99, 0, 32, 28, Rgb.Of(58, 50, 52));
        front.Fill(99, 24, 32, 4, (i, j) => j % 2 == 0 ? Pal.Red.Darker(0.1) : Pal.Red.Darker(0.35));
        front.Rect(101, 0, 2, 12, Pal.Yellow);
        front.Rect(127, 0, 2, 12, Pal.Yellow);
        front.Rect(102, 11, 26, 6, Pal.Blue.Lighter(0.12));
        front.Rect(108, 17, 14, 4, Pal.Blue.Lighter(0.12));
        front.Rect(110, 17, 4, 3, Pal.Sky);
        front.Rect(116, 17, 4, 3, Pal.Sky);
        front.Rect(102, 13, 2, 2, Pal.Yellow);
        front.Round(107, 11, 3, d => d > 1.5 ? Pal.Black : Pal.Metal[4]);
        front.Round(122, 11, 3, d => d > 1.5 ? Pal.Black : Pal.Metal[4]);
        front.Rect(105, 2, 6, 3, Pal.Red);
        front.Rect(118, 1, 4, 5, Pal.Metal[3]);

        Face sign = s.Board(3.5, 10.5, y1 + 0.0625, 32, 51, Pal.Black);
        sign.Rect(0, 32, sign.Length, 1, Pal.Yellow);
        sign.Rect(0, 50, sign.Length, 1, Pal.Yellow);
        sign.TextCentred(56, 46, "LOU'S AUTO", Pal.Yellow, 2);
        sign.Rect(4, 40, 8, 2, Pal.Metal[4]);
        sign.Round(4, 41, 2, d => d > 0.5 ? Pal.Metal[4] : Pal.Black);
        sign.Rect(100, 40, 8, 2, Pal.Metal[4]);
        sign.Round(107, 41, 2, d => d > 0.5 ? Pal.Metal[4] : Pal.Black);

        s.Tyres(0.8, 6.4, 4);
        s.Tyres(1.5, 6.5, 3);
        s.Tyres(1.15, 7.1, 2);
        s.Barrel(4.0, 6.2, 0, Pal.Blue);
        s.Barrel(4.55, 6.15, 0, Pal.Rust[3]);
        s.Barrel(11.0, 6.3, 0, Pal.Red);
        s.Box(9.6, 7.0, 0, 10.3, 7.4, 9, Pal.Red);
        s.Front(7.4, 9.6, 10.3).Fill(1, 1, 9, 7, (i, j) => j % 3 == 2 ? Pal.Black : j % 3 == 1 && i is >= 3 and <= 5 ? Pal.Metal[4] : null);
        lot.Weeds(11.7, 1.0);
    }

    public static void Nightclub(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 7.25;
        const int h = 56;
        Material wall = Mats.Panels(Pal.BlackStone, 16, 14, 3.2);
        (Face front, Face side) = s.Block(0.75, 0.75, 9.25, y1, 0, h + 6, wall);
        s.FlatRoof(0.75, 0.75, 9.25, y1, h, 6, wall, Pal.Purple.Darker(0.3), Pal.BlackStone, () =>
        {
            s.AcUnit(1.5, 1.5, h);
            s.AcUnit(6.5, 1.5, h, 1.5, 1.25, 9);
            s.VentPipe(4.5, 2.0, h);
            s.AcUnit(2.0, 4.0, h);
        });

        // Neon runs round the roof line and down the corners.
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, h + 2, f.Length, 1, Pal.Pink);
            for (int u = 1; u < f.Length; u += 2)
            {
                f.Raw(u, h + 1, Pal.Glow);
            }

            f.Rect(0, h, f.Length, 1, Pal.Pink.Darker(0.2));
            f.Rect(0, 0, f.Length, 2, Pal.Black);
        }

        void Tube(Face f, int u, int v0, int v1, Rgb color)
        {
            f.Rect(u, v0, 1, v1 - v0, color);
            for (int v = v0; v < v1; v += 2)
            {
                f.Raw(u + 1, v, Pal.Glow);
            }

            f.Rect(u + 2, v0, 1, v1 - v0, color.Darker(0.25));
        }

        Tube(front, 6, 6, 50, Pal.Purple);
        Tube(front, 13, 14, 42, Pal.Pink);
        Tube(front, 20, 22, 34, Pal.Violet);
        Tube(front, 98, 22, 34, Pal.Violet);
        Tube(front, 106, 14, 42, Pal.Pink);
        Tube(front, 114, 6, 50, Pal.Purple);
        Tube(front, 127, 6, 50, Pal.Violet);

        front.Rect(46, 0, 28, 24, Pal.Purple.Darker(0.35));
        front.Door(60, Pal.Blood.Darker(0.2), Pal.Gold.Darker(0.2), 20, 21, twin: true);
        front.Round(55, 14, 2, d => d > 1 ? Pal.Gold : Pal.Window);
        front.Round(64, 14, 2, d => d > 1 ? Pal.Gold : Pal.Window);
        s.Awning(3.375, 5.625, y1, 0.5625, 31, 4, Pal.Purple.Darker(0.15), Pal.Purple.Darker(0.4));

        Face sign = s.Board(2.5, 7.0, y1 + 0.0625, 33, 66, Pal.Black);
        sign.Rect(1, 34, sign.Length - 2, 1, Pal.Violet);
        sign.Rect(1, 64, sign.Length - 2, 1, Pal.Violet);
        sign.Rect(1, 34, 1, 31, Pal.Violet);
        sign.Rect(sign.Length - 2, 34, 1, 31, Pal.Violet);
        sign.Neon(36, 62, "CLUB", Pal.Sky.Lighter(0.2), 2);
        sign.Neon(36, 46, "NEON", Pal.Pink, 2);

        // A tilted glass with its olive, drawn in light on the side wall.
        for (int i = 0; i <= 14; i++)
        {
            side.Set(36 + i, 46 - i, Pal.Violet);
            side.Set(64 - i, 46 - i, Pal.Violet);
            side.Raw(36 + i, 45 - i, Pal.Glow);
            side.Raw(64 - i, 45 - i, Pal.Glow);
        }

        side.Rect(36, 47, 29, 1, Pal.Violet);
        side.Rect(50, 18, 1, 14, Pal.Violet);
        side.Rect(51, 18, 1, 14, Pal.Glow);
        side.Rect(42, 17, 18, 1, Pal.Violet);
        side.Round(49, 41, 3, d => d > 2 ? Pal.Green.Lighter(0.4) : Pal.Glow);
        side.Rect(51, 43, 7, 1, Pal.Pink);
        side.Neon(20, 40, "XOXO", Pal.Sky.Lighter(0.2));
        side.Door(88, Pal.Iron[2], Pal.Iron[1]);

        // The velvet rope.
        foreach (double x in new[] { 3.0, 6.0 })
        {
            foreach (double y in new[] { 7.75, 8.5 })
            {
                s.Post(x, y, 0, 11, Pal.Gold, 2);
                s.Dot(x, y, 12, 0, 0, Pal.Gold.Lighter(0.4));
            }

            s.Line(x, 7.75, 9, x, 8.125, 6, Pal.Red);
            s.Line(x, 8.125, 6, x, 8.5, 9, Pal.Red);
        }

        lot.Patch(_ => Pal.Blood.Darker(0.1), 4.125, 7.25, 4.875, 9.0);
        s.TrashCan(9.5, 4.0);
        s.Crate(9.35, 2.0, 0, 0.5, Pal.Iron[3]);
        s.LampPost(8.75, 8.25, 34);
    }

    private static void CafeTable(Scene s, double x, double y, Rgb shade)
    {
        foreach (double chair in new[] { x - 0.5, x + 0.5 })
        {
            s.Post(chair, y, 0, 5, Pal.Iron[2]);
            s.Box(chair - 0.14, y - 0.14, 5, chair + 0.14, y + 0.14, 6, Pal.Wood[4]);
            double back = chair < x ? chair - 0.14 : chair + 0.08;
            s.Box(back, y - 0.14, 6, back + 0.06, y + 0.14, 12, Pal.Wood[4]);
        }

        s.Post(x, y, 0, 28, Pal.Iron[3]);
        s.Disc(x, y, 8, 7, (_, _, r) => r > 0.8 ? Pal.Metal[2] : Pal.Metal[4]);
        s.Drum(x - 0.12, y + 0.08, 1.6, 8, 11, Pal.White);
        s.Cone(x, y, 13, 23, 9, [shade.Darker(0.45), shade.Darker(0.3), shade.Darker(0.15), shade, shade.Lighter(0.2)], 9);
    }

    private static void Cup(Face f, int uc, int v)
    {
        f.Rect(uc - 6, v, 12, 10, Pal.White);
        f.Rect(uc - 5, v - 1, 10, 1, Pal.White);
        f.Rect(uc - 6, v + 9, 12, 1, Pal.Wood[1]);
        f.Rect(uc + 6, v + 6, 3, 1, Pal.White);
        f.Rect(uc + 8, v + 3, 1, 4, Pal.White);
        f.Rect(uc + 6, v + 3, 3, 1, Pal.White);
        f.Rect(uc - 8, v - 3, 16, 1, Pal.White.Darker(0.2));
        foreach (int u in new[] { uc - 3, uc + 2 })
        {
            for (int j = 0; j < 7; j++)
            {
                f.Set(u + ((j / 2) % 2), v + 12 + j, Pal.Cream[4]);
            }
        }
    }

    public static void Cafe(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Pavers, 0.25, 5.0, 7.75, 6.75);

        double y1 = 5.0;
        int h = 38;
        Material wall = Mats.Stucco(Pal.Terracotta, 76, 3.2);
        (Face front, Face side) = s.Block(0.5, 0.5, 7.0, y1, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 7.0, y1, h, 5, wall, Pal.Cream[4], Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.VentPipe(4.5, 1.5, h, 10);
            s.Skylight(3.5, 2.5, h, 2.0, 1.25);
        });
        Rgb green = Rgb.Of(50, 82, 70);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 25, green);
            f.Rect(0, 0, f.Length, 3, Pal.Wood[1]);
            f.Rect(0, 25, f.Length, 1, Pal.Cream[4]);
        }

        front.Shopfront(4, 5, 34, 16, Pal.Wood[4], 17);
        front.Shopfront(58, 5, 40, 16, Pal.Wood[4], 20);

        // Pastries on the sill and lamps hanging over the tables inside.
        foreach (int u in new[] { 8, 17, 26, 63, 73, 83, 91 })
        {
            front.Rect(u, 5, 5, 2, Pal.Wood[3]);
            front.Rect(u + 1, 7, 3, 2, Pal.Butter[3]);
            front.Rect(u + 2, 18, 1, 3, Pal.Brass);
            front.Rect(u + 1, 16, 3, 2, Pal.Yellow);
        }

        front.Door(front.U(3.5), Pal.Wood[3], Pal.Wood[4], 12, 20, glass: true);

        side.Window(7, 7, 13, 13, Pal.Wood[4]);
        side.Window(52, 7, 13, 13, Pal.Wood[4]);
        Cup(side, 36, 9);
        side.LitSign(36, 30, "COFFEE", Pal.Cream[5], 1, Pal.Wood[2]);

        s.Awning(0.625, 6.875, y1, 0.5, 29, 5, Pal.Cream[4], Pal.Wood[3], 6);

        Face sign = s.Board(1.5, 5.5, y1 + 0.0625, 31, 56, Pal.Cream[5]);
        sign.Rect(0, 31, sign.Length, 2, Pal.Wood[2]);
        sign.Rect(0, 54, sign.Length, 2, Pal.Wood[2]);
        sign.TextCentred(32, 52, "MORNING GLORY", Pal.Wood[1]);
        sign.TextCentred(32, 44, "CAFE", Pal.Glow, 2);
        foreach (int u in new[] { 8, 56 })
        {
            sign.Round(u, 39, 3, d => d > 2 ? Pal.Violet : d > 0.5 ? Pal.Purple : Pal.Yellow);
        }

        CafeTable(s, 1.5, 6.1, Pal.Teal);
        CafeTable(s, 5.9, 6.1, Pal.Teal);

        // The chalkboard out on the walk.
        Face chalk = s.Board(4.25, 4.8125, 6.625, 1, 13, Pal.Wood[3]);
        chalk.Rect(1, 2, 7, 10, Pal.Black);
        chalk.Rect(2, 9, 5, 1, Pal.White);
        chalk.Rect(2, 7, 3, 1, Pal.Yellow);
        chalk.Rect(3, 5, 4, 1, Pal.White);

        lot.Bush(7.4, 5.4, 0.7);
        lot.Flowers(7.35, 6.0, 7);
        lot.Bush(7.5, 1.2, 0.75, false);
        s.TrashCan(7.4, 3.4);
    }

    private static void Burger(Face f, int uc, int v)
    {
        f.Fill(uc - 9, v, 19, 4, (i, j) => j == 0 && i is 0 or 18 ? null : Pal.Butter[2]);
        f.Rect(uc - 10, v + 4, 21, 3, Pal.Wood[1]);
        f.Rect(uc - 9, v + 7, 19, 1, Pal.Yellow);
        foreach (int u in new[] { -6, 1, 7 })
        {
            f.Rect(uc + u, v + 6, 2, 1, Pal.Yellow);
        }

        for (int i = -10; i <= 10; i++)
        {
            f.Rect(uc + i, v + 8, 1, 1 + (((i + 10) / 2) % 2), Nature.Birch[2]);
        }

        f.Rect(uc - 9, v + 9, 19, 1, Pal.Red);
        for (int i = -9; i <= 9; i++)
        {
            int rise = (int)Math.Round(7 * Math.Sqrt(1.0 - (i * i / 90.0)));
            f.Rect(uc + i, v + 10, 1, rise, Pal.Butter[3]);
            f.Set(uc + i, v + 9 + rise, Pal.Butter[4]);
        }

        foreach ((int i, int j) in new[] { (-5, 13), (-1, 15), (3, 13), (5, 12), (-3, 11), (1, 12) })
        {
            f.Set(uc + i, v + j, Pal.White);
        }
    }

    public static void BurgerBar(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        double y1 = 5.0;
        int h = 28;
        Material wall = Mats.Panels(Pal.Whitewash, 12, 9, 4.0);
        (Face front, Face side) = s.Block(0.75, 0.75, 8.0, y1, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, 0, f.Length, 5, Pal.Red);
            f.Rect(0, 5, f.Length, 1, Pal.Yellow);
        }

        front.Shopfront(4, 8, 44, 15, Pal.Red.Darker(0.2), 15);
        front.Shopfront(72, 8, 38, 15, Pal.Red.Darker(0.2), 13);
        foreach (int u in new[] { 9, 24, 37, 77, 90, 101 })
        {
            front.Rect(u, 8, 5, 4, Pal.Red);
            front.Rect(u + 1, 12, 3, 1, Pal.Yellow);
        }

        front.Door(front.U(4.5), Pal.Red, Pal.Yellow, 14, 22, glass: true, twin: true);

        // The takeout window and its menu.
        side.Window(8, 10, 14, 11, Pal.Red);
        side.Rect(6, 8, 18, 2, Pal.Metal[3]);
        side.Rect(30, 8, 14, 15, Pal.Black);
        for (int v = 11; v < 22; v += 3)
        {
            side.Rect(32, v, 6, 1, Pal.Glow);
            side.Rect(40, v, 2, 1, Pal.Yellow);
        }

        side.Window(52, 10, 11, 11, Pal.Red);

        // The striped crown of the roof, lit along its lower edge.
        double ax = 0.5;
        double bx = 8.25;
        double ay = 0.5;
        double by = 5.25;
        int low = h - 2;
        int high = h + 11;
        Shader Stripes(double darken) => hit =>
        {
            Rgb color = ((int)Math.Floor((hit.U + 1600) / 6) & 1) == 0 ? Pal.Red : Pal.Yellow;
            color = hit.Z >= high - 2 ? Pal.White : hit.Z < low + 2 ? Pal.Glow : color;
            return color.Reserved ? color : color.Darker(darken);
        };
        s.LeftFace(by, [(ax, low), (bx, low), (bx, high), (ax, high)], Stripes(0));
        s.RightFace(bx, [(ay, low), (by, low), (by, high), (ay, high)], Stripes(0.25));
        s.Quad(ax, ay, bx, by, high, hit => Dither.Pick(Pal.Concrete, 2.4 + ((Dither.Hash01(hit.X, hit.Y, 77) - 0.5) * 1.0), hit.X, hit.Y));
        s.Line(ax, ay, high, bx, ay, high, Pal.White.Darker(0.15));
        s.Line(ax, ay, high, ax, by, high, Pal.White);
        s.Line(ax, by, high, bx, by, high, Pal.White);
        s.Line(bx, ay, high, bx, by, high, Pal.White.Darker(0.2));
        s.AcUnit(1.25, 1.25, high);
        s.AcUnit(5.75, 1.25, high);
        s.VentPipe(3.75, 1.5, high, 10);

        s.Post(2.25, 3.9, high, high + 6, Pal.Iron[2], 2);
        s.Post(6.75, 3.9, high, high + 6, Pal.Iron[2], 2);
        Face sign = s.Board(1.5, 7.5, 3.9, high + 5, high + 33, Pal.Red);
        sign.Rect(0, high + 5, sign.Length, 2, Pal.Yellow);
        sign.Rect(0, high + 31, sign.Length, 2, Pal.Yellow);
        for (int u = 2; u < sign.Length; u += 5)
        {
            sign.Raw(u, high + 6, Pal.Glow);
            sign.Raw(u, high + 31, Pal.Glow);
        }

        Burger(sign, 17, high + 10);
        sign.Neon(63, high + 29, "BURGER", Pal.Yellow, 2);
        sign.Neon(63, high + 17, "BARN", Pal.White, 2);

        side.LitSign(36, 28, "24 HOURS", Pal.Cream[5], 1, Pal.Red);

        // The pole sign by the road.
        s.Post(8.5, 5.4, 0, 40, Pal.Iron[3], 2);
        Face post = s.Board(8.0, 8.9375, 5.4, 38, 62, Pal.Yellow);
        post.Rect(0, 38, post.Length, 1, Pal.Red);
        post.Rect(0, 61, post.Length, 1, Pal.Red);
        post.TextCentred(8, 59, "24", Pal.Glow, 2);
        post.TextCentred(8, 46, "HR", Pal.Red.Darker(0.2));

        s.Bench(1.5, 5.4);
        s.TrashCan(3.25, 5.35);
        s.TrashCan(6.0, 5.35);
        lot.Bush(0.5, 5.4, 0.65);
        s.Dumpster(8.2, 1.0, 8.85, 2.4);
    }

    private static void Poster(Face f, int u, int kind)
    {
        f.Rect(u - 2, 6, 18, 24, Pal.Gold.Darker(0.15));
        f.Rect(u - 1, 7, 16, 22, Pal.Black);
        Rgb sky = kind switch { 0 => Pal.Blue, 1 => Pal.Blood, 2 => Pal.Teal, _ => Pal.Purple };
        f.Rect(u, 8, 14, 20, sky);
        switch (kind)
        {
            case 0:
                f.Round(u + 7, 21, 4, d => d > 3 ? Pal.Sky : Pal.White);
                f.Fill(u, 8, 14, 7, (i, j) => j < 3 + (i % 5) ? Pal.Black : null);
                break;
            case 1:
                f.Round(u + 7, 20, 3, _ => Pal.Cream[3]);
                f.Rect(u + 4, 12, 7, 6, Pal.Black);
                f.Set(u + 6, 21, Pal.Black);
                f.Set(u + 8, 21, Pal.Black);
                break;
            case 2:
                f.Fill(u, 14, 14, 5, (i, j) => Math.Abs(i - 7) <= 6 - (Math.Abs(j - 2) * 3) ? Pal.Metal[4] : null);
                f.Round(u + 7, 18, 2, _ => Pal.Yellow);
                break;
            default:
                f.Triangle(u + 7, 12, 6, 12, Pal.Black, Pal.Pink);
                break;
        }

        f.Rect(u + 2, 9, 10, 2, Pal.Yellow);
        for (int i = u; i < u + 15; i += 3)
        {
            f.Raw(i, 30, Pal.Glow);
        }
    }

    public static void Cinema(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Pavers, 3.0, 7.0, 8.0, 8.75);

        double y1 = 7.0;
        int h = 58;
        Material wall = Mats.Stucco(Pal.Cream, 78, 3.3);
        (Face front, Face side) = s.Block(0.25, 0.5, 10.75, y1, 0, h + 6, wall);
        s.FlatRoof(0.25, 0.5, 10.75, y1, h, 6, wall, Pal.Red, Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h, 1.5, 1.25, 9);
            s.AcUnit(7.75, 1.25, h, 1.5, 1.25, 9);
            s.VentPipe(5.0, 2.0, h);
            s.StairHut(8.25, 3.75, h, wall, Pal.Asphalt);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 4, Mats.Ashlar(Pal.BlackStone, 79));
            f.Rect(0, h - 4, f.Length, 2, Pal.Red);
            f.Rect(0, h - 8, f.Length, 2, Pal.Red);
        }

        // Fluted piers in red climb the front.
        foreach (int u in new[] { 2, 30, 133, 161 })
        {
            front.Rect(u, 4, 5, h - 12, Pal.BarnRed[3]);
            front.Rect(u + 1, 4, 1, h - 12, Pal.BarnRed[5]);
            front.Rect(u + 3, 4, 1, h - 12, Pal.BarnRed[1]);
        }

        Poster(front, 11, 0);
        Poster(front, 39, 1);
        Poster(front, 115, 2);
        Poster(front, 142, 3);
        foreach (int u in new[] { 13, 41, 117, 144 })
        {
            front.Window(u, 38, 10, 9, Pal.Whitewash[4]);
        }

        front.Rect(front.U(5.5) - 24, 0, 48, 27, Pal.BarnRed[1]);
        front.Door(front.U(5.5) - 10, Pal.BarnRed[3], Pal.Gold, 18, 22, glass: true, twin: true);
        front.Door(front.U(5.5) + 10, Pal.BarnRed[3], Pal.Gold, 18, 22, glass: true, twin: true);

        Poster(side, 14, 2);
        Poster(side, 40, 0);
        side.Door(86, Pal.Iron[2], Pal.Iron[1]);
        side.LitSign(86, 21, "EXIT", Pal.Cream[5], 1, Pal.Red);
        side.TextCentred(52, 45, "MOVIES", Pal.BarnRed[2], 2);

        // The tall crown of the front with the house's name.
        Face crown = s.Board(2.75, 8.25, y1 + 0.0625, 46, 76, Pal.BarnRed[2]);
        crown.Rect(0, 74, crown.Length, 2, Pal.Gold);
        crown.Rect(0, 46, crown.Length, 2, Pal.Gold);
        crown.Neon(44, 66, "STARLITE", Pal.Yellow, 2);
        Face step = s.Board(4.0, 7.0, y1 + 0.0625, 76, 86, Pal.BarnRed[3]);
        step.Rect(0, 84, step.Length, 2, Pal.Gold);
        foreach (int u in new[] { 12, 24, 36 })
        {
            step.Rect(u - 2, 80, 5, 1, Pal.Yellow);
            step.Rect(u, 78, 1, 5, Pal.Yellow);
            step.Set(u, 80, Pal.Glow);
        }

        // The marquee over the doors, ringed with bulbs.
        s.Box(2.75, y1, 28, 8.25, y1 + 0.875, 47, Pal.BarnRed[3]);
        Face marquee = s.Front(y1 + 0.875, 2.75, 8.25);
        Face cheek = s.SideFace(8.25, y1, y1 + 0.875);
        marquee.Rect(3, 31, marquee.Length - 6, 15, Pal.Cream[5]);
        marquee.TextCentred(44, 44, "NOW SHOWING", Pal.Blood);
        marquee.TextCentred(44, 36, "THE VISITOR", Pal.Black);
        cheek.Rect(2, 31, cheek.Length - 4, 15, Pal.Cream[5]);
        cheek.Rect(4, 38, cheek.Length - 8, 1, Pal.Blood);
        cheek.Rect(cheek.Length / 2, 35, 1, 7, Pal.Blood);
        foreach (Face f in new[] { marquee, cheek })
        {
            for (int u = 1; u < f.Length; u += 3)
            {
                f.Raw(u, 29, Pal.Glow);
                f.Raw(u, 46, Pal.Glow);
            }
        }

        s.LampPost(11.25, 7.75, 36);
        s.Bench(1.0, 7.6);
        s.TrashCan(2.5, 7.55);
        foreach (double x in new[] { 3.25, 7.75 })
        {
            foreach (double y in new[] { 8.1, 8.75 })
            {
                s.Post(x, y, 0, 10, Pal.Gold, 2);
            }

            s.Line(x, 8.1, 8, x, 8.425, 5, Pal.Red);
            s.Line(x, 8.425, 5, x, 8.75, 8, Pal.Red);
        }

        lot.Patch(_ => Pal.Blood.Darker(0.1), 5.125, 7.0, 5.875, 9.0);
        s.Dumpster(11.0, 1.0, 11.75, 2.6);
    }

    private static void Barbell(Face f, int uc, int v, Rgb bar, Rgb plate)
    {
        f.Rect(uc - 13, v, 27, 2, bar);
        foreach (int dir in new[] { -1, 1 })
        {
            f.Rect(uc + (dir * 11) - 1, v - 6, 3, 14, plate);
            f.Rect(uc + (dir * 15) - 1, v - 4, 3, 10, plate);
        }
    }

    public static void Gym(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Sidewalk, 0.25, 6.0, 9.75, 7.5);

        double y1 = 6.0;
        int h = 46;
        Material wall = Mats.Brick(Pal.Brick, 80, 2.4);
        (Face front, Face side) = s.Block(0.5, 0.5, 9.25, y1, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 9.25, y1, h, 5, wall, Pal.Metal[3], Pal.Asphalt, () =>
        {
            s.Skylight(1.5, 1.25, h, 2.5, 1.5);
            s.Skylight(5.0, 1.25, h, 2.5, 1.5);
            s.AcUnit(2.0, 3.75, h, 1.5, 1.25, 9);
            s.AcUnit(6.5, 3.75, h);
            s.VentPipe(4.75, 4.25, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 4, Mats.Ashlar(Pal.GreyStone, 81));
            f.Rect(0, 29, f.Length, 3, Pal.Iron[2]);
            f.Rect(0, h - 3, f.Length, 2, Pal.Orange);
        }

        front.Shopfront(5, 6, 47, 20, Pal.Metal[3], 16);
        front.Shopfront(77, 6, 58, 20, Pal.Metal[3], 19);

        // Weights racked behind the glass, and runners on their machines.
        foreach (int u in new[] { 21, 100 })
        {
            Barbell(front, u, 12, Pal.Metal[3], Pal.Iron[3]);
            front.Rect(u - 6, 6, 1, 6, Pal.Metal[2]);
            front.Rect(u + 6, 6, 1, 6, Pal.Metal[2]);
        }

        foreach (int u in new[] { 44, 123 })
        {
            front.Rect(u - 5, 7, 11, 2, Pal.Metal[2]);
            front.Rect(u + 4, 9, 1, 8, Pal.Metal[3]);
            front.Rect(u - 1, 17, 3, 3, Pal.Cream[2]);
            front.Rect(u - 2, 12, 4, 5, Pal.Orange.Darker(0.2));
            front.Rect(u - 3, 9, 1, 3, Pal.Slate[4]);
            front.Rect(u + 1, 9, 1, 3, Pal.Slate[4]);
        }

        front.Door(front.U(4.5), Pal.Orange.Darker(0.2), Pal.Metal[3], 16, 23, glass: true, twin: true);

        foreach (int u in new[] { 8, 35, 62 })
        {
            side.Window(u, 8, 16, 18, Pal.Metal[3]);
        }

        side.LitSign(16, 33, "GYM", Pal.Cream[5], 1, Pal.Orange);
        Barbell(side, 56, 37, Pal.Cream[4], Pal.Orange);

        Face sign = s.Board(1.5, 7.5, y1 + 0.0625, 31, 53, Pal.Cream[5]);
        sign.Rect(0, 31, sign.Length, 2, Pal.Orange);
        sign.Rect(0, 51, sign.Length, 2, Pal.Orange);
        sign.TextCentred(48, 47, "IRON WORKS", Pal.Glow, 2);
        Face crest = s.Board(3.25, 5.75, y1 + 0.0625, 53, 67, Pal.Black);
        Barbell(crest, 20, 59, Pal.Metal[4], Pal.Orange);

        // A tyre to flip, loose plates and a rack of bikes.
        s.Tyres(8.5, 6.8, 2);
        s.Capsule(6.4, 7.2, 6.75, 3, 1, Pal.Metal[3]);
        s.Drum(6.4, 6.75, 3.5, 0, 6, Pal.Iron[2]);
        s.Drum(7.2, 6.75, 3.5, 0, 6, Pal.Iron[2]);
        foreach (double x in new[] { 1.0, 1.5, 2.0, 2.5 })
        {
            s.Line(x, 6.6, 0, x, 6.6, 9, Pal.Metal[3]);
            s.Line(x, 7.0, 0, x, 7.0, 9, Pal.Metal[2]);
            s.Line(x, 6.6, 9, x, 7.0, 9, Pal.Metal[4]);
        }

        s.TrashCan(3.25, 6.5);
        s.LampPost(9.4, 7.4, 34);
        s.Dumpster(9.3, 1.5, 9.95, 3.0);
        lot.Weeds(9.6, 0.5);
    }
}
static class Civic
{
    public static void Column(Scene s, double x, double y, int z0, int z1, double radius = 3.5)
    {
        s.Box(x - 0.1875, y - 0.1875, z0, x + 0.1875, y + 0.1875, z0 + 3, Pal.Stone[4]);
        s.Cylinder(x, y, radius, z0 + 3, z1 - 3, h => Dither.Pick(Pal.Stone, 4.6 - ((h.Sin + 0.4) * 1.9) - (((int)Math.Floor(h.Arc + 20) % 2) == 0 ? 0.5 : 0), h.X, h.Y), null);
        s.Box(x - 0.1875, y - 0.1875, z1 - 3, x + 0.1875, y + 0.1875, z1, Pal.Stone[4]);
    }

    public static void Bank(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 6.0;
        const int h = 52;
        Material wall = Mats.Ashlar(Pal.Stone, 25, 3.4, 12, 6);
        (Face front, Face side) = s.Block(0.75, 0.75, 8.5, y1, 0, h + 6, wall);
        s.FlatRoof(0.75, 0.75, 8.5, y1, h, 6, wall, Pal.Stone[5], Pal.Slate, () =>
        {
            s.AcUnit(1.5, 1.5, h);
            s.Skylight(3.5, 2.0, h, 2.5, 2.0);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.GreyStone, 26));
            f.Rect(0, h - 4, f.Length, 2, Pal.Stone[5]);
            f.Rect(0, h - 6, f.Length, 2, Pal.Stone[2]);
        }

        foreach (int u in new[] { 6, 22, 96, 111 })
        {
            front.Arch(u, 10, 9, 28, Pal.Stone[2]);
        }

        foreach (int u in new[] { 10, 31, 52 })
        {
            side.Arch(u, 10, 11, 29, Pal.Stone[2]);
        }

        front.Door(front.U(4.5), Pal.Brass, Pal.Stone[5], 16, 24, twin: true, glass: true);
        front.Round(front.U(4.5), 31, 5, d => d > 4 ? Pal.Gold : Pal.Window);

        // The portico: steps, columns, frieze and pediment.
        s.Box(1.25, y1, 0, 7.75, 7.25, 3, Pal.Stone[3]);
        s.Steps(1.5, 7.5, 7.25, 2, 1);
        foreach (double x in new[] { 1.5625, 2.625, 3.6875, 4.75, 6.3125, 7.4375 })
        {
            Column(s, x, 7.0, 3, 42);
        }

        s.Block(1.25, y1, 7.75, 7.25, 42, 53, Mats.Ashlar(Pal.Stone, 27, 4.2, 20, 11));
        Face frieze = s.Front(7.25, 1.25, 7.75);
        frieze.Rect(0, 42, frieze.Length, 1, Pal.Stone[2]);
        frieze.Rect(0, 52, frieze.Length, 1, Pal.Stone[5]);
        frieze.TextCentred(52, 51, "FIRST HARVEST BANK", Pal.Wood[0]);
        s.GableY(1.25, y1, 7.75, 7.25, 53, 20, 0.125, Pal.Slate, Mats.Stucco(Pal.Stone, 28, 4.2));
        Face pediment = s.Front(7.25, 1.25, 7.75);
        s.Line(1.25, 7.25, 53, 4.5, 7.25, 73, Pal.Stone[5]);
        s.Line(4.5, 7.25, 73, 7.75, 7.25, 53, Pal.Stone[5]);
        s.Line(1.25, 7.25, 54, 4.5, 7.25, 74, Pal.Stone[5]);
        s.Line(4.5, 7.25, 74, 7.75, 7.25, 54, Pal.Stone[4]);
        s.Line(1.25, 7.25, 53, 7.75, 7.25, 53, Pal.Stone[5]);
        pediment.Round(52, 61, 6, d => d > 5 ? Pal.Gold.Darker(0.2) : Pal.Gold);
        pediment.TextCentred(52, 63, "$", Pal.Wood[1]);

        s.Lantern(0.75, 7.75, 18);
        s.Lantern(8.5, 7.0, 18);
        lot.Bush(0.7, 6.6, 0.75);
        lot.Bush(9.0, 6.25, 0.75);
        lot.Bush(9.1, 2.0, 0.8, false);
        s.TrashCan(9.0, 7.9);
        s.Bench(1.0, 8.55);
    }

    public static void TownHall(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 5.25, 8.0, 7.75, 10.0);
        lot.Patch(Paving.Pavers, 0.5, 9.0, 13.5, 10.0);
        lot.Tree(0.8, 1.5, Nature.Oak, 1.0, false);
        lot.Tree(13.4, 2.0, Nature.Oak, 1.0, false);

        const double y1 = 7.0;
        const int h = 56;
        Material brick = Mats.Brick(Pal.Brick, 29);
        (Face front, Face side) = s.Block(0.75, 1.0, 13.25, y1, 0, h, brick);
        void Dress(Face f)
        {
            f.Part(0, 0, f.Length, 8, Mats.Ashlar(Pal.Stone, 30));
            f.Rect(0, 30, f.Length, 2, Pal.Stone[4]);
            f.Rect(0, h - 4, f.Length, 4, Pal.Stone[4]);
            f.Rect(0, h - 5, f.Length, 1, Pal.Stone[2]);
            for (int v = 8; v < h - 5; v += 8)
            {
                f.Rect(0, v, 6, 5, Pal.Stone[4]);
                f.Rect(f.Length - 6, v, 6, 5, Pal.Stone[4]);
            }
        }

        Dress(front);
        Dress(side);
        foreach (int u in new[] { 11, 29, 47, 143, 161, 179 })
        {
            front.Window(u, 12, 9, 14, Pal.Stone[5], sill: Pal.Stone[4]);
            front.Arch(u, 35, 9, 14, Pal.Stone[5]);
        }

        foreach (int u in new[] { 12, 34, 56, 78 })
        {
            side.Window(u, 12, 9, 14, Pal.Stone[5], sill: Pal.Stone[4]);
            side.Arch(u, 35, 9, 14, Pal.Stone[5]);
        }

        s.Hip(0.75, 1.0, 13.25, y1, h, 24, 0.25, Pal.Slate);

        // The clock tower rising from the middle of the roof.
        const int towerTop = 112;
        Material stone = Mats.Ashlar(Pal.Stone, 31, 3.8);
        (Face tower, Face towerSide) = s.Block(5.25, 3.0, 7.75, 5.5, 66, towerTop, stone);
        foreach (Face f in new[] { tower, towerSide })
        {
            f.Rect(0, towerTop - 3, f.Length, 3, Pal.Stone[5]);
            f.Rect(0, 84, f.Length, 2, Pal.Stone[5]);
            f.Clock(20, 98, 10);
            f.Arch(9, 70, 7, 11, Pal.Stone[2]);
            f.Arch(24, 70, 7, 11, Pal.Stone[2]);
        }

        (Face belfry, Face belfrySide) = s.Block(5.5, 3.25, 7.5, 5.25, towerTop, towerTop + 20, Mats.Stucco(Pal.Whitewash, 32, 4.0));
        s.Quad(5.25, 3.0, 7.75, 5.5, towerTop, hit => hit.Gy > 5.25 || hit.Gx > 7.5 ? Pal.Stone[5] : null);
        foreach (Face f in new[] { belfry, belfrySide })
        {
            f.Arch(5, towerTop + 2, 8, 15, Pal.Stone[3], Pal.Black, false);
            f.Arch(19, towerTop + 2, 8, 15, Pal.Stone[3], Pal.Black, false);
            f.Rect(0, towerTop + 18, f.Length, 2, Pal.Stone[5]);
        }

        s.Pyramid(5.375, 3.125, 7.625, 5.375, towerTop + 20, 34, Pal.Copper);
        s.Post(6.5, 4.25, towerTop + 53, towerTop + 64, Pal.Gold, 1);
        s.Disc(6.5, 4.25, towerTop + 60, 2.5, (_, _, _) => Pal.Gold);

        // The pavilion with the great door.
        (Face pavilion, Face pavilionSide) = s.Block(4.5, y1, 8.5, 8.0, 0, h + 2, Mats.Ashlar(Pal.Stone, 33, 3.9));
        pavilionSide.Window(4, 35, 7, 13, Pal.Stone[2]);
        pavilion.Part(0, 0, pavilion.Length, 8, Mats.Ashlar(Pal.GreyStone, 34));
        pavilion.Rect(0, h - 3, pavilion.Length, 5, Pal.Stone[5]);
        pavilion.Door(32, Pal.Wood[2], Pal.Stone[2], 18, 24, twin: true);
        pavilion.Arch(24, 27, 16, 11, Pal.Stone[2]);
        foreach (int u in new[] { 5, 19, 37, 51 })
        {
            pavilion.Arch(u, 34, 8, 15, Pal.Stone[2]);
        }

        foreach (int u in new[] { 2, 15, 46, 60 })
        {
            pavilion.Rect(u, 6, 2, h - 10, Pal.Stone[5]);
        }

        pavilion.Window(6, 11, 7, 14, Pal.Stone[2]);
        pavilion.Window(51, 11, 7, 14, Pal.Stone[2]);
        pavilion.TextCentred(32, h, "TOWN HALL", Pal.Wood[0]);
        s.GableY(4.5, 5.5, 8.5, 8.0, h + 2, 18, 0.1875, Pal.Slate, Mats.Stucco(Pal.Stone, 35, 4.3));
        Face pediment = s.Front(8.0, 4.5, 8.5);
        s.Line(4.5, 8.0, h + 2, 6.5, 8.0, h + 20, Pal.Stone[5]);
        s.Line(6.5, 8.0, h + 20, 8.5, 8.0, h + 2, Pal.Stone[5]);
        s.Line(4.5, 8.0, h + 2, 8.5, 8.0, h + 2, Pal.Stone[5]);
        pediment.Round(32, h + 9, 4, d => d > 3 ? Pal.Gold : Pal.Window);

        s.Steps(5.25, 7.75, 8.0, 4, 1);
        s.Lantern(4.75, 8.75, 20);
        s.Lantern(8.25, 8.75, 20);
        s.Flag(11.75, 8.75, 66, Pal.Red, Pal.White, Pal.Blue);
        foreach (double x in new[] { 1.25, 2.25, 3.25, 4.1, 9.0, 10.0, 12.75 })
        {
            lot.Bush(x, 7.5, 0.75);
        }

        lot.Flowers(2.0, 8.25, 11);
        lot.Flowers(9.8, 8.25, 11);
        s.Bench(1.0, 9.4);
        s.Bench(9.5, 9.4);
    }

    public static void PoliceStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Asphalt, 0.0, 8.75, 3.75, 10.0);

        const double y1 = 7.5;
        const int h = 56;
        Material wall = Mats.Panels(Pal.Concrete, 20, 12, 4.0);
        (Face front, Face side) = s.Block(0.75, 0.75, 11.25, y1, 0, h + 6, wall);
        s.FlatRoof(0.75, 0.75, 11.25, y1, h, 6, wall, Pal.Blue, Pal.Asphalt, () =>
        {
            s.AcUnit(1.5, 1.5, h);
            s.AcUnit(3.25, 1.5, h);
            s.StairHut(8.5, 1.5, h, wall, Pal.Asphalt);
            s.Post(5.5, 2.5, h, h + 40, Pal.Metal[3]);
            s.Line(5.0, 2.5, h + 36, 6.0, 2.5, h + 36, Pal.Metal[3]);
            s.Line(5.2, 2.5, h + 30, 5.8, 2.5, h + 30, Pal.Metal[3]);
            s.Dot(5.5, 2.5, h + 41, 0, 0, Pal.Red);
            s.Dish(3.0, 4.5, h, 7);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 8, Mats.Brick(Pal.TanBrick, 36));
            f.Rect(0, 27, f.Length, 5, Pal.Blue);
            f.Rect(0, 29, f.Length, 1, Pal.Whitewash[4]);
            f.Rect(0, h - 4, f.Length, 3, Pal.Blue);
        }

        foreach (int u in new[] { 8, 27, 46, 98, 119, 140 })
        {
            front.Window(u, 36, 11, 13, Pal.Blue.Darker(0.2));
        }

        foreach (int u in new[] { 8, 27, 46 })
        {
            front.Window(u, 11, 11, 12, Pal.Blue.Darker(0.2));
        }

        // The cells look out through bars.
        foreach (int u in new[] { 104, 124, 144 })
        {
            front.Window(u, 13, 9, 9, Pal.GreyStone[1], cross: false);
            for (int i = 1; i < 9; i += 3)
            {
                front.Rect(u + i, 13, 1, 9, Pal.Metal[3]);
            }
        }

        foreach (int u in new[] { 9, 32, 55, 80 })
        {
            side.Window(u, 11, 11, 12, Pal.Blue.Darker(0.2));
            side.Window(u, 36, 11, 13, Pal.Blue.Darker(0.2));
        }

        int door = front.U(5.5);
        front.Rect(door - 17, 0, 34, 27, Pal.Blue.Darker(0.15));
        front.Door(door, Pal.Metal[4], Pal.Blue.Darker(0.3), 22, 22, twin: true, glass: true);

        // The badge above the door.
        front.Round(door, 46, 7, d => d > 6 ? Pal.Gold.Darker(0.2) : d > 4 ? Pal.Gold : Pal.Blue);
        front.Rect(door - 2, 46, 5, 1, Pal.Gold.Lighter(0.3));
        front.Rect(door, 44, 1, 5, Pal.Gold.Lighter(0.3));

        Face sign = s.Board(3.625, 7.375, y1 + 0.1875, 24, 42, Pal.Blue);
        sign.Rect(0, 24, sign.Length, 1, Pal.Whitewash[4]);
        sign.Rect(0, 41, sign.Length, 1, Pal.Whitewash[4]);
        sign.Rect(4, 26, 52, 15, Pal.Whitewash[5]);
        sign.TextCentred(30, 38, "POLICE", Pal.Glow, 2);

        s.Steps(4.5, 6.5, y1, 3);

        // A blue lamp to each side of the steps.
        foreach (double x in new[] { 3.875, 7.375 })
        {
            s.Post(x, 8.25, 0, 22, Pal.Iron[2], 2);
            Pt p = s.P(x, 8.25, 26);
            for (int i = -4; i <= 4; i++)
            {
                for (int j = -4; j <= 4; j++)
                {
                    int r = (i * i) + (j * j);
                    if (r <= 18)
                    {
                        s.Canvas.Set((int)p.X + i, (int)p.Y + j, r <= 4 ? Pal.Glow : i + j < -1 ? Rgb.Of(130, 180, 224) : Rgb.Of(62, 110, 190));
                    }
                }
            }

            s.Canvas.Set((int)p.X, (int)p.Y - 5, Pal.Iron[2]);
        }

        s.Flag(10.25, 8.75, 64, Pal.Red, Pal.White, Pal.Blue);
        foreach (double x in new[] { 7.5, 8.25, 9.0, 9.75, 10.5 })
        {
            s.Drum(x, 9.6, 2.5, 0, 9, Pal.Blue);
        }

        lot.Patch(_ => Pal.Whitewash[2], 1.25, 8.9, 1.3125, 9.9);
        lot.Patch(_ => Pal.Whitewash[2], 3.0, 8.9, 3.0625, 9.9);
        lot.Bush(1.2, 8.1, 0.7);
        lot.Bush(2.1, 8.1, 0.7);
        lot.Bush(11.5, 7.0, 0.75);
        lot.Bush(11.5, 3.0, 0.75);
    }

    public static void FireStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        foreach (double x in new[] { 4.25, 6.625, 9.0, 11.375 })
        {
            lot.Patch(_ => Pal.Yellow.Darker(0.1), x - 0.0625, 6.5, x, 9.0);
        }

        const double y1 = 6.5;
        const int h = 48;
        Material wall = Mats.Brick(Pal.BarnRed, 37);
        (Face front, Face side) = s.Block(0.5, 0.75, 11.5, y1, 0, h + 6, wall);
        s.FlatRoof(0.5, 0.75, 11.5, y1, h, 6, wall, Pal.Stone[4], Pal.Asphalt, () =>
        {
            // The hose tower at the back corner.
            (Face tower, Face towerSide) = s.Block(0.75, 1.0, 3.0, 3.25, h, 106, wall);
            foreach (Face f in new[] { tower, towerSide })
            {
                f.Rect(0, 102, f.Length, 4, Pal.Stone[4]);
                f.Window(13, 66, 9, 12, Pal.Stone[4]);
                f.Arch(12, 86, 11, 13, Pal.Stone[4], Pal.Black, false);
            }

            tower.Round(17, 91, 3, d => d > 2 ? Pal.Gold.Darker(0.2) : Pal.Gold);
            s.Pyramid(0.625, 0.875, 3.125, 3.375, 106, 24, Pal.RedRoof);
            s.AcUnit(5.0, 1.5, h);
            s.AcUnit(8.5, 1.5, h);
            s.VentPipe(7.25, 3.0, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Ashlar(Pal.GreyStone, 38));
            f.Rect(0, h - 3, f.Length, 3, Pal.Stone[4]);
        }

        foreach (int u in new[] { 58, 96, 134 })
        {
            front.Rect(u - 3, 0, 36, 33, Pal.Stone[4]);
            front.Rect(u, 0, 30, 30, Pal.Red);
            front.Fill(u, 0, 30, 30, (i, j) => j % 6 == 5 ? Pal.Red.Darker(0.3) : i % 15 == 0 ? Pal.Red.Darker(0.35) : null);
            for (int i = 2; i < 28; i += 7)
            {
                front.Rect(u + i, 18, 5, 5, Pal.Window);
            }

            front.Rect(u, 29, 30, 1, Pal.Red.Darker(0.4));
        }

        front.Door(front.U(2.5), Pal.Red.Darker(0.15), Pal.Stone[4], 11, 18, glass: true);
        front.Window(6, 8, 9, 11, Pal.Stone[4]);
        front.Window(45, 8, 7, 11, Pal.Stone[4]);
        front.Window(8, 31, 11, 10, Pal.Stone[4]);
        front.Window(27, 31, 11, 10, Pal.Stone[4]);
        side.Window(10, 8, 13, 12, Pal.Stone[4]);
        side.Window(38, 8, 13, 12, Pal.Stone[4]);
        side.Window(66, 8, 13, 12, Pal.Stone[4]);
        side.Window(24, 29, 13, 11, Pal.Stone[4]);
        side.Window(52, 29, 13, 11, Pal.Stone[4]);

        Face sign = s.Board(4.5, 10.0, y1 + 0.0625, 34, 52, Pal.Whitewash[5]);
        sign.Rect(0, 34, sign.Length, 1, Pal.Gold);
        sign.Rect(0, 51, sign.Length, 1, Pal.Gold);
        sign.TextCentred(44, 47, "FIRE DEPT", Pal.Blood, 2);

        s.Lantern(3.5, 7.0, 20, Pal.Red.Darker(0.3));
        s.Hydrant(1.0, 7.6);
        s.Flag(0.75, 8.5, 56, Pal.Red, Pal.White, Pal.Blue);
        lot.Bush(1.1, 6.9, 0.65);
        s.TrashCan(11.6, 3.0);
    }

    public static void Church(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Gravel, 4.0, 11.25, 5.0, 13.0);
        lot.Tree(0.8, 2.0, Nature.Oak, 1.0, false);
        lot.Pine(8.4, 1.0, 1.0, false);

        const double y1 = 9.5;
        const int h = 46;
        Material white = Mats.Siding(Pal.Whitewash, 39, 4.2);
        (Face front, Face side) = s.Block(1.25, 0.75, 7.75, y1, 0, h, white);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Ashlar(Pal.GreyStone, 40));
            f.Rect(0, 5, 2, h - 5, Pal.Whitewash[5]);
            f.Rect(f.Length - 2, 5, 2, h - 5, Pal.Whitewash[5]);
        }

        // Tall leaded windows down the nave.
        foreach (int u in new[] { 12, 39, 66, 93, 120 })
        {
            side.Arch(u, 10, 10, 28, Pal.Slate[3]);
            side.Rect(u, 18, 10, 1, Pal.Slate[3]);
            side.Rect(u + 1, 30, 3, 3, Pal.Red);
            side.Rect(u + 6, 30, 3, 3, Pal.Blue.Lighter(0.1));
            side.Rect(u + 1, 12, 3, 2, Pal.Gold);
        }

        front.Arch(8, 10, 9, 25, Pal.Slate[3]);
        front.Arch(87, 10, 9, 25, Pal.Slate[3]);
        s.GableY(1.25, 0.75, 7.75, y1, h, 38, 0.25, Pal.Slate, white);

        // The steeple: a square tower over the door, a belfry, and a spire with its cross.
        const double ty = 11.25;
        const int th = 92;
        (Face tower, Face towerSide) = s.Block(3.25, 8.75, 5.75, ty, 0, th, white);
        foreach (Face f in new[] { tower, towerSide })
        {
            f.Part(0, 0, f.Length, 5, Mats.Ashlar(Pal.GreyStone, 41));
            f.Rect(0, 5, 2, th - 5, Pal.Whitewash[5]);
            f.Rect(f.Length - 2, 5, 2, th - 5, Pal.Whitewash[5]);
            f.Rect(0, 56, f.Length, 2, Pal.Whitewash[5]);
            f.Rect(0, th - 3, f.Length, 3, Pal.Whitewash[5]);
        }

        tower.Arch(13, 0, 14, 24, Pal.Slate[2], Pal.Wood[2], false);
        tower.Rect(20, 0, 1, 19, Pal.Wood[0]);
        tower.Set(18, 9, Pal.Gold);
        tower.Set(22, 9, Pal.Gold);
        tower.Round(20, 41, 8, d => d > 6.5 ? Pal.Slate[2] : d < 2 ? Pal.Gold : Pal.Window);
        tower.Rect(20, 35, 1, 13, Pal.Slate[3]);
        tower.Rect(14, 41, 13, 1, Pal.Slate[3]);
        towerSide.Arch(16, 20, 8, 22, Pal.Slate[3]);
        tower.Clock(20, 74, 8);
        towerSide.Clock(20, 74, 8);

        (Face belfry, Face belfrySide) = s.Block(3.5, 9.0, 5.5, ty - 0.25, th, th + 24, white);
        s.Quad(3.25, 8.75, 5.75, ty, th, hit => hit.Gx > 5.5 || hit.Gy > ty - 0.25 ? Pal.Whitewash[5] : null);
        foreach (Face f in new[] { belfry, belfrySide })
        {
            f.Arch(10, th + 2, 12, 18, Pal.Slate[2], Pal.Black, false);
            for (int v = th + 4; v < th + 16; v += 3)
            {
                f.Rect(10, v, 12, 1, Pal.Slate[3]);
            }

            f.Rect(0, th + 22, f.Length, 2, Pal.Whitewash[5]);
        }

        s.Pyramid(3.375, 8.875, 5.625, ty - 0.125, th + 24, 62, Pal.Slate);
        s.Cross(4.5, 10.0, th + 84, Pal.Gold, 18);
        s.Steps(3.875, 5.125, ty, 2);

        foreach ((double x, double y, int kind) in new[] { (8.4, 3.0, 0), (8.4, 4.5, 1), (8.4, 6.0, 2), (8.4, 7.5, 0), (8.4, 9.0, 1) })
        {
            s.Gravestone(x, y, kind);
        }

        lot.Bush(1.8, 10.0, 0.85);
        lot.Bush(2.7, 10.2, 0.7);
        lot.Bush(6.4, 10.1, 0.75);
        lot.Bush(7.3, 10.0, 0.85);
        lot.Flowers(2.3, 11.1, 9);
        lot.Flowers(8.2, 11.1, 9);
        Face notice = s.Board(5.75, 7.875, 12.25, 5, 25, Pal.Wood[2]);
        notice.Rect(2, 7, notice.Length - 4, 16, Pal.Whitewash[5]);
        notice.TextCentred(17, 20, "GRACE", Pal.Black);
        notice.TextCentred(17, 13, "CHAPEL", Pal.Black);
        s.Post(5.875, 12.25, 0, 5, Pal.Wood[1], 2);
        s.Post(7.75, 12.25, 0, 5, Pal.Wood[1], 2);
        s.Fence(0.1875, 12.8125, 4.0, 12.8125, Pal.Whitewash[4], 8, 0.25, [3, 6]);
        s.Fence(5.0, 12.8125, 8.8125, 12.8125, Pal.Whitewash[4], 8, 0.25, [3, 6]);
        s.Fence(8.8125, 1.0, 8.8125, 12.8125, Pal.Whitewash[4], 8, 0.25, [3, 6]);
    }

    public static void School(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Sidewalk, 7.25, 6.75, 9.75, 10.0);
        lot.Patch(Paving.Asphalt, 11.0, 7.25, 17.75, 9.875);
        lot.Tree(17.5, 0.8, Nature.Light, 0.9, false);

        // The painted court and hopscotch of the yard.
        lot.Patch(hit => Pal.Whitewash[3], 11.25, 7.5, 14.0, 7.5625);
        lot.Patch(hit => Pal.Whitewash[3], 11.25, 9.5, 14.0, 9.5625);
        lot.Patch(hit => Pal.Whitewash[3], 11.25, 7.5, 11.3125, 9.5625);
        lot.Patch(hit => Pal.Whitewash[3], 14.0, 7.5, 14.0625, 9.5625);
        lot.Patch(hit => Pal.Whitewash[3], 12.625, 7.5, 12.6875, 9.5625);
        for (int n = 0; n < 4; n++)
        {
            // Hopscotch squares in chalk, hollow.
            double x = 14.5 + (n * 0.5);
            Rgb chalk = n % 2 == 0 ? Pal.Yellow : Pal.Whitewash[4];
            lot.Patch(hit => hit.Gx - x < 0.1 || x + 0.5 - hit.Gx < 0.1 || hit.Gy - 7.5 < 0.1 || 7.9 - hit.Gy < 0.1 ? chalk : Pal.Asphalt[2], x, 7.5, x + 0.5, 7.9);
        }

        const double y1 = 6.75;
        const int h = 52;
        Material wall = Mats.Brick(Pal.Brick, 43);
        (Face front, Face side) = s.Block(0.5, 0.75, 17.25, y1, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.75, 17.25, y1, h, 5, wall, Pal.Stone[4], Pal.Asphalt, () =>
        {
            for (int i = 0; i < 5; i++)
            {
                s.AcUnit(1.5 + (i * 3.25), 1.5, h);
            }

            s.Skylight(2.5, 3.75, h, 2.5, 1.25);
            s.Skylight(12.0, 3.75, h, 2.5, 1.25);
            s.VentPipe(7.0, 3.0, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.Stone, 44));
            f.Rect(0, 26, f.Length, 2, Pal.Stone[4]);
            f.Rect(0, h - 3, f.Length, 3, Pal.Stone[4]);
        }

        foreach (int u in new[] { 8, 24, 40, 62, 78, 94, 166, 182, 198, 220, 236, 252 })
        {
            front.Window(u, 9, 11, 13, Pal.Whitewash[4], sill: Pal.Stone[4]);
            front.Window(u, 32, 11, 13, Pal.Whitewash[4], sill: Pal.Stone[4]);
        }

        foreach (int u in new[] { 55, 213 })
        {
            front.Rect(u, 6, 3, h - 9, Pal.Stone[3]);
        }

        foreach (int u in new[] { 10, 31, 52, 73 })
        {
            side.Window(u, 9, 11, 13, Pal.Whitewash[4], sill: Pal.Stone[4]);
            side.Window(u, 32, 11, 13, Pal.Whitewash[4], sill: Pal.Stone[4]);
        }

        // The entrance bay, standing a little proud and a little taller.
        (Face bay, Face baySide) = s.Block(7.0, y1, 10.0, 7.25, 0, h + 12, Mats.Ashlar(Pal.Stone, 45, 3.8));
        s.Quad(7.0, y1 - 0.5, 10.0, 7.25, h + 12, Pal.Stone[5]);
        bay.Rect(0, h + 9, bay.Length, 3, Pal.Stone[5]);
        int door = bay.U(8.5);
        bay.Door(door, Pal.Green.Darker(0.15), Pal.Stone[2], 22, 22, twin: true, glass: true);
        bay.Rect(door - 14, 24, 28, 2, Pal.Stone[5]);
        bay.Window(5, 32, 8, 13, Pal.Whitewash[4]);
        bay.Window(20, 32, 8, 13, Pal.Whitewash[4]);
        bay.Window(35, 32, 8, 13, Pal.Whitewash[4]);
        bay.TextCentred(24, 59, "VALLEY", Pal.Wood[0]);
        bay.TextCentred(24, 52, "COLLEGE", Pal.Wood[0]);
        bay.Rect(2, 46, 44, 1, Pal.Stone[2]);
        s.Front(7.25, 7.5, 9.5).Triangle(16, h + 12, 15, 11, Pal.Stone[4], Pal.Stone[5]);
        s.Front(7.25, 7.5, 9.5).Round(16, h + 16, 4, d => d > 3 ? Pal.Gold : Pal.Whitewash[5]);
        s.Front(7.25, 7.5, 9.5).Rect(16, h + 16, 1, 3, Pal.Black);
        s.Front(7.25, 7.5, 9.5).Rect(16, h + 16, 2, 1, Pal.Black);

        s.Steps(7.5, 9.5, 7.25, 3);
        s.Flag(4.0, 8.5, 68, Pal.Red, Pal.White, Pal.Blue);
        foreach (double x in new[] { 1.1, 2.1, 3.1, 4.1, 5.1, 6.2 })
        {
            lot.Bush(x, 7.2, 0.75);
        }

        lot.Flowers(4.0, 9.0, 10);
        s.Bench(1.25, 9.0);
        s.Bench(5.5, 9.25);

        // A basketball hoop and a swing.
        s.Post(17.5, 8.5, 0, 30, Pal.Metal[3], 2);
        Face hoop = s.Board(16.875, 17.75, 8.5, 26, 38, Pal.Whitewash[4]);
        hoop.Rect(4, 29, 6, 5, Pal.Red);
        hoop.Rect(5, 30, 4, 3, Pal.Whitewash[4]);
        s.Disc(17.2, 8.8, 27, 5, (_, _, r) => r > 0.6 ? Pal.Orange : null);
        foreach (double x in new[] { 14.75, 16.5 })
        {
            foreach (int up in new[] { 0, 1 })
            {
                s.Line(x, 9.0, up, x, 9.35, 22 + up, Pal.Red);
                s.Line(x, 9.7, up, x, 9.35, 22 + up, Pal.Red.Darker(0.15));
            }
        }

        s.Line(14.75, 9.35, 23, 16.5, 9.35, 23, Pal.Red);
        s.Line(14.75, 9.35, 22, 16.5, 9.35, 22, Pal.Red.Darker(0.2));
        foreach (double x in new[] { 15.25, 15.95 })
        {
            s.Line(x, 9.35, 7, x, 9.35, 21, Pal.Metal[4]);
            s.Line(x + 0.125, 9.35, 7, x + 0.125, 9.35, 21, Pal.Metal[4]);
            s.Box(x - 0.125, 9.25, 5, x + 0.25, 9.5, 7, Pal.Yellow);
        }
    }

    public static void Library(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Lawn, 0.0, 7.5, 4.0, 9.0, true);
        lot.Patch(Paving.Lawn, 7.0, 7.5, 11.0, 9.0, true);

        const double y1 = 7.0;
        const int h = 52;
        Material wall = Mats.Ashlar(Pal.TanBrick, 46, 3.9, 10, 5);
        (Face front, Face side) = s.Block(0.75, 0.75, 10.25, y1, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 9, Mats.Ashlar(Pal.GreyStone, 47, 3.2, 14, 5));
            f.Rect(0, 9, f.Length, 2, Pal.Stone[5]);
            f.Rect(0, h - 7, f.Length, 2, Pal.Stone[4]);
            f.Rect(0, h - 2, f.Length, 2, Pal.Stone[5]);
        }

        foreach (int u in new[] { 8, 28, 48, 114, 134 })
        {
            front.Arch(u, 14, 11, 27, Pal.Stone[5]);
            front.Rect(u, 24, 11, 1, Pal.Stone[5]);
        }

        foreach (int u in new[] { 11, 35, 59, 83 })
        {
            side.Arch(u, 14, 12, 27, Pal.Stone[5]);
            side.Rect(u, 24, 12, 1, Pal.Stone[5]);
        }

        s.Hip(0.75, 0.75, 10.25, y1, h, 32, 0.25, Pal.Copper);

        // A stone porch with a great arched door.
        (Face porch, Face porchSide) = s.Block(4.0, y1, 7.0, 7.75, 0, h + 6, Mats.Ashlar(Pal.Stone, 48, 3.9));
        porch.Rect(0, h - 6, porch.Length, 11, Pal.Stone[5]);
        porch.TextCentred(24, h + 4, "LIBRARY", Pal.Wood[0]);
        porch.Rect(2, h - 4, 44, 1, Pal.Stone[3]);
        int door = porch.U(5.5);
        porch.Arch(door - 11, 0, 22, 38, Pal.Stone[2], Pal.Window, false);
        porch.Rect(door - 1, 18, 1, 19, Pal.Stone[2]);
        porch.Rect(door - 11, 18, 22, 1, Pal.Stone[2]);
        porch.Door(door, Pal.Wood[2], Pal.Stone[2], 16, 17, twin: true);
        porch.Rect(3, 0, 3, h - 6, Pal.Stone[5]);
        porch.Rect(42, 0, 3, h - 6, Pal.Stone[5]);
        porchSide.Window(3, 16, 6, 18, Pal.Stone[2]);
        s.GableY(4.0, 5.0, 7.0, 7.75, h + 6, 18, 0.1875, Pal.Copper, Mats.Stucco(Pal.Stone, 49, 4.2));
        Face pediment = s.Front(7.75, 4.0, 7.0);
        s.Line(4.0, 7.75, h + 6, 5.5, 7.75, h + 24, Pal.Stone[5]);
        s.Line(5.5, 7.75, h + 24, 7.0, 7.75, h + 6, Pal.Stone[5]);
        s.Line(4.0, 7.75, h + 6, 7.0, 7.75, h + 6, Pal.Stone[5]);

        // An open book carved in the gable.
        pediment.Rect(17, h + 8, 7, 5, Pal.Whitewash[5]);
        pediment.Rect(25, h + 8, 7, 5, Pal.Whitewash[5]);
        pediment.Rect(18, h + 11, 5, 1, Pal.GreyStone[1]);
        pediment.Rect(26, h + 11, 5, 1, Pal.GreyStone[1]);
        pediment.Rect(18, h + 9, 5, 1, Pal.GreyStone[1]);
        pediment.Rect(26, h + 9, 5, 1, Pal.GreyStone[1]);
        pediment.Rect(24, h + 7, 1, 6, Pal.Blood);

        s.Steps(4.5, 6.5, 7.75, 3);
        s.Lantern(3.875, 8.25, 22);
        s.Lantern(7.125, 8.25, 22);
        foreach (double x in new[] { 1.3, 2.3, 3.2, 7.9, 8.8, 9.7 })
        {
            lot.Bush(x, 7.55, 0.75);
        }

        s.Bench(1.0, 8.35);
        lot.Flowers(9.0, 8.4, 10);
        lot.Bush(10.55, 4.0, 0.8);
    }

    public static void Clinic(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Asphalt, 6.5, 6.75, 11.0, 8.0);
        lot.Patch(_ => Pal.Red, 6.75, 7.0, 10.5, 7.0625);

        const double y1 = 6.0;
        const int h = 46;
        Material wall = Mats.Panels(Pal.Whitewash, 22, 22, 4.3);
        (Face front, Face side) = s.Block(0.75, 0.5, 10.25, y1, 0, h + 5, wall);
        Rgb red = Rgb.Of(190, 54, 50);
        s.FlatRoof(0.75, 0.5, 10.25, y1, h, 5, wall, Pal.Whitewash[5], Pal.Concrete, () =>
        {
            // A red cross painted on the roof for the helicopters.
            s.Quad(4.0, 1.75, 7.75, 5.25, h, Pal.Whitewash[4]);
            s.Quad(5.375, 2.125, 6.375, 4.875, h, red);
            s.Quad(4.5, 3.0, 7.25, 4.0, h, red);
            s.AcUnit(1.5, 1.25, h);
            s.AcUnit(1.5, 3.25, h);
            s.AcUnit(8.5, 1.25, h);
            s.VentPipe(9.25, 3.5, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Brick(Pal.TanBrick, 50));
            f.Rect(0, 24, f.Length, 2, red);
            f.Rect(0, h - 2, f.Length, 2, Pal.Sky);
        }

        foreach (int u in new[] { 8, 27, 46, 108, 128 })
        {
            front.Window(u, 30, 12, 10, Pal.Metal[3]);
        }

        foreach (int u in new[] { 8, 27, 46 })
        {
            front.Window(u, 8, 12, 11, Pal.Metal[3]);
        }

        foreach (int u in new[] { 9, 31, 53, 70 })
        {
            side.Window(u, 8, 11, 11, Pal.Metal[3]);
            side.Window(u, 30, 11, 10, Pal.Metal[3]);
        }

        int door = front.U(5.5);
        front.Shopfront(door - 20, 2, 40, 20, Pal.Metal[3], 10);
        front.Door(door, Pal.Metal[4], Pal.Metal[2], 18, 20, twin: true, glass: true);

        // The great cross on the wall.
        front.Rect(113, 5, 25, 21, Pal.Whitewash[5]);
        front.Rect(122, 7, 7, 17, red);
        front.Rect(117, 12, 17, 7, red);

        s.Awning(4.25, 6.75, y1, 0.5625, 30, 4, red, Pal.Whitewash[5], 6);
        Face sign = s.Board(3.75, 7.25, y1 + 0.0625, 31, 48, Pal.Whitewash[5]);
        sign.Rect(0, 31, sign.Length, 1, red);
        sign.Rect(0, 47, sign.Length, 1, red);
        sign.TextCentred(28, 44, "CLINIC", Pal.Glow, 2);

        s.Post(5.5, 1.0, h, h + 12, Pal.Metal[3], 2);
        Face cross = s.Board(5.0, 6.0, 1.0, h + 10, h + 28, Pal.Whitewash[5]);
        cross.Rect(6, h + 12, 4, 14, red);
        cross.Rect(2, h + 17, 12, 4, red);
        cross.Rect(7, h + 13, 2, 12, Pal.Glow);
        cross.Rect(3, h + 18, 10, 2, Pal.Glow);

        lot.Bush(1.3, 6.5, 0.75);
        lot.Bush(2.3, 6.5, 0.75);
        lot.Bush(3.3, 6.5, 0.75);
        s.Bench(1.5, 7.3);
        s.LampPost(0.5, 7.4, 36);
        s.TrashCan(3.9, 6.9);
    }

    public static void PostOffice(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.25;
        const int h = 40;
        Material wall = Mats.Brick(Pal.TanBrick, 51);
        (Face front, Face side) = s.Block(0.75, 0.5, 8.25, y1, 0, h + 7, wall);
        s.FlatRoof(0.75, 0.5, 8.25, y1, h, 7, wall, Pal.Blue, Pal.Asphalt, () =>
        {
            s.AcUnit(1.5, 1.25, h);
            s.VentPipe(4.0, 1.5, h);
            s.Skylight(5.0, 2.0, h, 2.0, 1.5);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.GreyStone, 52));
            f.Rect(0, 27, f.Length, 3, Pal.Blue);
            f.Rect(0, h - 3, f.Length, 2, Pal.Whitewash[4]);
        }

        foreach (int u in new[] { 7, 26, 81, 101 })
        {
            front.Window(u, 9, 12, 14, Pal.Whitewash[4]);
        }

        side.Window(9, 9, 13, 14, Pal.Whitewash[4]);
        side.RollDoor(40, 0, 26, 22, Pal.Metal[3]);
        front.Door(front.U(4.5), Pal.Blue, Pal.Whitewash[5], 18, 22, twin: true, glass: true);

        Face sign = s.Board(1.25, 7.75, y1 + 0.0625, 29, 47, Pal.Blue);
        sign.Rect(0, 29, sign.Length, 1, Pal.Whitewash[5]);
        sign.Rect(0, 46, sign.Length, 1, Pal.Whitewash[5]);
        sign.Rect(11, 31, 92, 15, Pal.Whitewash[5]);
        sign.TextCentred(57, 43, "POST OFFICE", Pal.Glow, 2);

        // The eagle over the sign.
        string[] eagle = ["w.....w", "ww...ww", "wwwywww", ".wwwww.", "...w...", "..w.w.."];
        Face crest = s.Front(y1 + 0.0625, 4.25, 4.75);
        for (int r = 0; r < eagle.Length; r++)
        {
            for (int i = 0; i < 7; i++)
            {
                if (eagle[r][i] != '.')
                {
                    crest.Set(i, 54 - r, eagle[r][i] == 'y' ? Pal.Gold : Pal.Whitewash[5]);
                }
            }
        }

        s.Steps(3.875, 5.125, y1, 2);
        s.Mailbox(2.0, 6.1, Pal.Blue);
        s.Mailbox(2.75, 6.1, Pal.Blue);
        s.Flag(7.5, 1.0, 34, Pal.Red, Pal.White, Pal.Blue, h);
        s.Crate(8.35, 2.0, 0, 0.5, Pal.TanBrick[3]);
        s.TrashCan(6.0, 6.0);
        lot.Bush(0.8, 5.65, 0.65);
    }
}

static class Works
{
    public static void RadioStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Gravel, true);
        lot.Patch(Paving.Sidewalk, 3.75, 6.0, 5.25, 8.0);
        lot.Patch(Paving.Concrete, 8.0, 0.25, 9.875, 2.25);

        // The mast stands behind and to one side of the studio.
        s.Mast(8.875, 1.25, 0, 176);
        s.Line(8.875, 1.25, 120, 9.8, 0.2, 0, Pal.Metal[1]);
        s.Line(8.875, 1.25, 120, 9.8, 3.5, 0, Pal.Metal[1]);

        const double y1 = 6.0;
        const int h = 32;
        Material wall = Mats.Panels(Pal.Cream, 16, 10, 3.6);
        (Face front, Face side) = s.Block(1.0, 2.0, 7.75, y1, 0, h + 5, wall);
        s.FlatRoof(1.0, 2.0, 7.75, y1, h, 5, wall, Pal.Teal, Pal.Asphalt, () =>
        {
            s.Dish(2.5, 3.25, h, 11);
            s.Dish(6.25, 3.0, h, 6);
            s.AcUnit(4.0, 2.75, h);
            s.Post(4.25, 4.75, h, h + 26, Pal.Metal[3]);
            s.Line(3.9, 4.75, h + 24, 4.6, 4.75, h + 24, Pal.Metal[3]);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 4, Mats.Brick(Pal.Brick, 53));
            f.Rect(0, 23, f.Length, 3, Pal.Teal);
        }

        front.Window(8, 8, 28, 12, Pal.Iron[2], cross: false);
        front.Rect(22, 8, 1, 12, Pal.Iron[2]);
        front.Window(72, 8, 28, 12, Pal.Iron[2], cross: false);
        front.Rect(86, 8, 1, 12, Pal.Iron[2]);

        // A microphone and a console in the studio window.
        front.Rect(14, 8, 2, 5, Pal.Metal[2]);
        front.Round(15, 15, 2, _ => Pal.Metal[4]);
        front.Rect(74, 8, 24, 3, Pal.Metal[1]);
        for (int u = 76; u < 96; u += 4)
        {
            front.Set(u, 10, u % 8 == 0 ? Pal.Red : Rgb.Of(120, 210, 130));
        }

        front.Door(front.U(4.5), Pal.Teal, Pal.Whitewash[3], 12, 19, glass: true);
        side.Window(10, 8, 14, 11, Pal.Iron[2]);
        side.Window(40, 8, 14, 11, Pal.Iron[2]);

        Face sign = s.Board(2.0, 6.75, y1 + 0.0625, 27, 44, Pal.Black);
        sign.Rect(0, 27, sign.Length, 1, Pal.Orange);
        sign.Rect(0, 43, sign.Length, 1, Pal.Orange);
        sign.Neon(38, 40, "WPNV 88.1", Pal.Orange, 2);

        Face onAir = s.Front(y1, 5.0, 7.0);
        onAir.Sign(16, 13, "ON AIR", Pal.Red, Pal.Glow);

        s.Fence(7.875, 2.5, 9.9375, 2.5, Pal.Metal[3], 11, 0.1875, [4, 10]);
        s.Fence(7.875, 0.125, 7.875, 2.5, Pal.Metal[2], 11, 0.1875, [4, 10]);
        s.Box(8.25, 3.25, 0, 9.25, 4.25, 12, Pal.Metal[3]);
        s.Front(4.25, 8.25, 9.25).Fill(3, 3, 10, 7, (i, j) => j % 2 == 0 ? Pal.Metal[1] : null);
        lot.Bush(1.4, 6.5, 0.7);
        lot.Bush(2.4, 6.5, 0.7);
        lot.Weeds(9.5, 5.5);
        lot.Weeds(0.5, 7.0);
        s.TrashCan(0.8, 5.75);
        s.Lantern(3.5, 6.9, 14);
    }

    public static void Newspaper(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);

        const double y1 = 5.75;
        const int h = 52;
        Material wall = Mats.Brick(Pal.TanBrick, 54, 2.6);
        (Face front, Face side) = s.Block(0.5, 0.5, 9.25, y1, 0, h + 7, wall);
        s.FlatRoof(0.5, 0.5, 9.25, y1, h, 7, wall, Pal.Cream[4], Pal.Asphalt, () =>
        {
            s.AcUnit(1.25, 1.25, h);
            s.WaterTank(7.5, 2.0, h);
            s.Skylight(3.0, 1.75, h, 2.5, 1.5);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 5, Mats.Ashlar(Pal.GreyStone, 55));
            f.Rect(0, 27, f.Length, 2, Pal.Cream[4]);
            f.Rect(0, h - 3, f.Length, 3, Pal.Cream[4]);
        }

        foreach (int u in new[] { 8, 28, 48, 83, 103, 123 })
        {
            front.Window(u, 33, 10, 13, Pal.Cream[5]);
            front.Rect(u - 2, 47, 14, 2, Pal.Cream[3]);
        }

        front.Shopfront(6, 5, 48, 18, Pal.Green.Darker(0.35), 16);
        front.Shopfront(76, 5, 58, 18, Pal.Green.Darker(0.35), 19);

        // Desks with green lamps, and front pages in the window.
        for (int u = 9; u < 50; u += 16)
        {
            front.Rect(u, 5, 11, 4, Pal.Wood[3]);
            front.Rect(u + 7, 9, 1, 3, Pal.Gold);
            front.Rect(u + 5, 12, 4, 2, Rgb.Of(120, 190, 130));
            front.Rect(u + 1, 9, 4, 3, Pal.Whitewash[3]);
        }

        for (int u = 80; u < 130; u += 14)
        {
            front.Rect(u, 8, 10, 12, Pal.Whitewash[4]);
            front.Rect(u + 1, 17, 8, 2, Pal.Black);
            front.Rect(u + 1, 13, 4, 3, Pal.Concrete[1]);
            for (int v = 9; v < 16; v += 2)
            {
                front.Rect(u + 6, v, 3, 1, Pal.Concrete[2]);
            }
        }

        front.Door(front.U(4.5), Pal.Green.Darker(0.2), Pal.Cream[5], 14, 20, glass: true);
        foreach (int u in new[] { 10, 33, 56 })
        {
            side.Window(u, 8, 12, 13, Pal.Cream[5]);
            side.Window(u, 33, 12, 13, Pal.Cream[5]);
        }

        Face sign = s.Board(0.75, 8.75, y1 + 0.0625, 23, 40, Pal.Cream[5]);
        sign.Rect(0, 23, sign.Length, 1, Pal.Black);
        sign.Rect(0, 39, sign.Length, 1, Pal.Black);
        sign.TextCentred(64, 36, "VALLEY HERALD", Pal.Black, 2);
        s.Front(y1 + 0.0625, 3.0, 6.0).Sign(24, 42, "THE", Pal.Cream[5], Pal.Blood);

        // Rolls of newsprint and bundles by the door, and a news box.
        foreach ((double x, double y) in new[] { (0.9, 6.5), (1.6, 6.6), (1.25, 7.15) })
        {
            s.Drum(x, y, 6, 0, 13, Pal.Whitewash[4]);
            s.Disc(x, y, 13, 2, (_, _, _) => Pal.Wood[2]);
        }

        for (int n = 0; n < 3; n++)
        {
            s.Box(6.0 + (n * 0.05), 6.25, n * 3, 6.75 + (n * 0.05), 6.75, (n * 3) + 2, Pal.Whitewash[3]);
        }

        s.Box(7.5, 6.4, 0, 8.0, 6.85, 12, Pal.Red);
        s.Front(6.85, 7.5, 8.0).Rect(1, 5, 6, 5, Pal.Whitewash[4]);
        s.Box(8.25, 6.4, 0, 8.75, 6.85, 12, Pal.Blue);
        s.Front(6.85, 8.25, 8.75).Rect(1, 5, 6, 5, Pal.Whitewash[4]);
        s.LampPost(9.3, 7.25, 38);
    }

    public static void Warehouse(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0.0, 9.25, 16.0, 11.0);
        foreach (double x in new[] { 6.0, 8.75, 11.5, 14.25 })
        {
            lot.Patch(_ => Pal.Yellow.Darker(0.1), x, 8.75, x + 0.0625, 10.5);
        }

        const double y1 = 8.0;
        const int h = 46;
        Material metal = Mats.Corrugated(Pal.Metal, 56, 3.3, Pal.Rust);
        (Face front, Face side) = s.Block(0.5, 0.5, 15.25, y1, 0, h, metal);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 7, Mats.Brick(Pal.Brick, 57));
            f.Rect(0, h - 3, f.Length, 3, Pal.Blue);
        }

        // The shallow tin roof.
        s.GableX(0.5, 0.5, 15.25, y1, h, 24, 0.25, Pal.Slate, metal);
        foreach (double x in new[] { 3.0, 7.0, 11.0 })
        {
            s.VentPipe(x, 4.25, h + 22, 6);
        }

        Face gable = s.SideFace(15.25, 0.5, y1);
        gable.Round(60, h + 7, 7, d => d > 6 ? Pal.Whitewash[3] : Pal.Blue);
        gable.TextCentred(60, h + 12, "7", Pal.Whitewash[5], 2);
        side.RollDoor(40, 0, 36, 30, Pal.Blue);
        side.Window(10, 28, 14, 8, Pal.Iron[2]);
        side.Window(94, 28, 14, 8, Pal.Iron[2]);

        // Office end, then the loading bays above their dock.
        front.Door(front.U(3.5), Pal.Blue, Pal.Whitewash[3], 11, 18, glass: true);
        front.Window(10, 9, 14, 11, Pal.Whitewash[3]);
        front.Window(62, 9, 12, 11, Pal.Whitewash[3]);
        front.Window(10, 30, 14, 8, Pal.Whitewash[3]);
        front.LitSign(front.U(3.5), 22, "OFFICE", Pal.Cream[5], 1, Pal.Blue);
        foreach (int u in new[] { 94, 138, 182 })
        {
            front.RollDoor(u, 9, 32, 26, Pal.Weathered[4]);
        }

        front.Rect(130, 9, 3, 26, Pal.Yellow);
        Face name = s.Board(6.5, 13.5, y1 + 0.0625, 38, 64, Pal.Blue);
        name.TextCentred(56, 61, "FREIGHT", Pal.Whitewash[5], 2);
        name.TextCentred(56, 47, "WAREHOUSE", Pal.Whitewash[5]);

        s.Box(5.5, y1, 0, 15.25, 8.75, 9, Pal.Concrete[3]);
        Face dock = s.Front(8.75, 5.5, 15.25);
        dock.Fill(0, 7, dock.Length, 2, (i, j) => ((i + j) / 4) % 2 == 0 ? Pal.Yellow : Pal.Black);
        foreach (int u in new[] { 14, 52, 58, 96, 102, 140 })
        {
            dock.Rect(u, 1, 4, 5, Pal.Black);
        }

        s.Crate(6.25, 8.1, 9, 0.55);
        s.Crate(6.9, 8.1, 9, 0.55);
        s.Crate(6.55, 8.15, 18, 0.5);
        s.Crate(12.75, 8.1, 9, 0.55, Pal.Wood[3]);
        s.Barrel(14.75, 8.4, 9, Pal.Blue);
        s.Pallet(1.0, 9.0, 0);
        s.Pallet(1.0, 9.0, 3);
        s.Pallet(1.0, 9.0, 6);
        s.Crate(2.25, 8.5, 0, 0.7);
        s.Crate(2.35, 8.55, 11, 0.55, Pal.Wood[3]);

        // A forklift.
        s.Tyres(9.3, 10.1, 1);
        s.Tyres(10.1, 10.1, 1);
        s.Box(9.0, 9.5, 3, 10.4, 10.2, 11, Pal.Yellow);
        s.Post(9.5, 10.2, 11, 22, Pal.Iron[2]);
        s.Post(10.25, 10.2, 11, 22, Pal.Iron[2]);
        s.Box(9.4, 9.6, 21, 10.35, 10.2, 23, Pal.Iron[3]);
        s.Post(10.65, 9.6, 1, 26, Pal.Iron[3], 2);
        s.Post(10.65, 10.15, 1, 26, Pal.Iron[3], 2);
        s.Box(10.65, 9.65, 2, 11.2, 10.1, 4, Pal.Iron[2]);

        s.Barrel(15.5, 3.0, 0, Pal.Rust[3]);
        s.Barrel(15.6, 3.6, 0, Pal.Rust[2]);
        s.LampPost(0.5, 10.4, 40);
        lot.Weeds(15.7, 8.5);
    }

    private static void Smokestack(Scene s, double x, double y, int height)
    {
        s.Box(x - 0.625, y - 0.625, 0, x + 0.625, y + 0.625, 16, Pal.Brick[2]);
        s.Cylinder(x, y, 10, 16, height, h =>
        {
            double taper = 1.0;
            bool band = h.Z >= height - 26 && h.Z < height - 18;
            Rgb[] ramp = band ? Pal.Whitewash : Pal.Brick;
            double idx = 3.4 - (h.Sin * 1.9 * taper) - ((((int)h.Z) % 3) == 0 ? 0.8 : 0);
            return Dither.Pick(ramp, idx, h.X, h.Y);
        }, null);
        s.Cylinder(x, y, 11.5, height - 6, height, h => Dither.Pick(Pal.GreyStone, 3.0 - (h.Sin * 1.6), h.X, h.Y), h => Math.Abs(h.Sin) > 0.7 ? Pal.GreyStone[4] : Pal.Black);
    }

    public static void Factory(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Gravel, 13.25, 0.25, 15.75, 11.75);

        const double y1 = 9.0;
        const int h = 50;
        Material brick = Mats.Brick(Pal.Brick, 58, 2.8);
        (Face front, Face side) = s.Block(0.5, 0.5, 13.0, y1, 0, h, brick);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.GreyStone, 59));
            f.Rect(0, h - 4, f.Length, 4, Pal.GreyStone[3]);
            for (int u = 0; u < f.Length; u += 5)
            {
                f.Rect(u, h - 7, 3, 3, Pal.Brick[1]);
            }
        }

        void Great(Face f, int u)
        {
            f.Rect(u - 2, 12, 24, 28, Pal.GreyStone[3]);
            f.Rect(u, 14, 20, 24, Pal.Window);
            for (int i = 4; i < 20; i += 5)
            {
                f.Rect(u + i, 14, 1, 24, Pal.Iron[3]);
            }

            for (int v = 20; v < 38; v += 6)
            {
                f.Rect(u, v, 20, 1, Pal.Iron[3]);
            }

            f.Rect(u - 3, 11, 26, 2, Pal.GreyStone[4]);
        }

        foreach (int u in new[] { 8, 72, 102, 132, 162 })
        {
            Great(front, u);
        }

        foreach (int u in new[] { 10, 42, 74, 106 })
        {
            Great(side, u);
        }

        front.Door(front.U(3.5), Pal.Iron[3], Pal.GreyStone[3], 14, 21, twin: true);

        // The sawtooth roof: each tooth rises to the east and shows its glazing there.
        const int teeth = 4;
        const double span = 12.5 / teeth;
        s.Quad(0.5, 0.5, 13.0, y1, h, hit => Dither.Pick(Pal.Asphalt, 1.5, hit.X, hit.Y));
        for (int n = 0; n < teeth; n++)
        {
            double a = 0.5 + (n * span);
            double b = a + span;
            double k = 22 / span;
            s.Slope([new V3(a, 0.5, h), new V3(b, 0.5, h + 22), new V3(b, y1, h + 22), new V3(a, y1, h)], h - (k * a), k, 0, hit =>
                Dither.Pick(Pal.Slate, 3.5 - (((int)Math.Floor(hit.V + 800) % 6) == 0 ? 1.1 : 0) - ((hit.Gx - a) < 0.2 ? 1.2 : 0), hit.X, hit.Y));
            Face glazing = new(s, Side.Right, b, 0.5, y1);
            glazing.Wall(h, h + 22, Mats.Plain(Pal.GreyStone[3]));
            for (int u = 4; u + 12 < glazing.Length; u += 15)
            {
                glazing.Rect(u, h + 4, 12, 15, Pal.Window);
                glazing.Rect(u + 6, h + 4, 1, 15, Pal.Iron[3]);
                glazing.Rect(u, h + 11, 12, 1, Pal.Iron[3]);
            }

            s.LeftFace(y1, [(a, h), (b, h), (b, h + 22)], hit => brick(0, (int)hit.U, (int)hit.Z, hit.X, hit.Y));
            s.Line(a, y1, h, b, y1, h + 22, Pal.GreyStone[4]);
            s.Line(b, 0.5, h + 22, b, y1, h + 22, Pal.Slate[5]);
        }

        Face name = s.Board(5.25, 11.25, y1 + 0.0625, 40, 65, Pal.Cream[4]);
        name.Rect(0, 40, name.Length, 1, Pal.Black);
        name.Rect(0, 64, name.Length, 1, Pal.Black);
        name.TextCentred(48, 62, "NORTHFIELD", Pal.Blood, 2);
        name.TextCentred(48, 48, "PACKING", Pal.Wood[0]);

        Smokestack(s, 14.5, 2.0, 150);
        Smokestack(s, 14.5, 5.25, 132);
        s.Box(13.0, 3.0, 20, 14.2, 3.5, 25, Pal.Metal[3]);
        s.Box(13.0, 6.0, 26, 14.2, 6.5, 31, Pal.Metal[3]);

        s.Barrel(13.75, 8.0);
        s.Barrel(14.35, 8.1, 0, Pal.Blue);
        s.Barrel(14.0, 8.6, 0, Pal.Rust[3]);
        s.Crate(0.75, 9.5, 0, 0.7);
        s.Crate(1.6, 9.6, 0, 0.55);
        s.Crate(1.0, 9.65, 11, 0.5);
        s.Pallet(5.5, 10.0, 0);
        s.Pallet(5.5, 10.0, 3);
        s.Box(8.0, 9.75, 0, 11.0, 10.75, 12, Pal.Rust[3]);
        s.Front(10.75, 8.0, 11.0).Fill(2, 2, 44, 9, (i, _) => i % 6 == 0 ? Pal.Rust[1] : null);
        s.Fence(0.25, 11.6875, 2.5, 11.6875, Pal.Metal[3], 12, 0.25, [4, 11]);
        s.Fence(4.5, 11.6875, 15.75, 11.6875, Pal.Metal[3], 12, 0.25, [4, 11]);
        s.Fence(15.75, 0.5, 15.75, 11.6875, Pal.Metal[2], 12, 0.25, [4, 11]);
    }
}
/// <summary>The cult's home at four stages, all on the same lot with its gate at column 6 of the front edge.</summary>
static class Headquarters
{
    private static readonly Rgb EyeRed = Rgb.Of(196, 44, 40) with { Tag = 1 };

    /// <summary>A banner on posts or a wall with the red eye.</summary>
    private static void EyeBanner(Face f, int uc, int top, int w, int h) => f.Banner(uc, top, w, h, Pal.Crimson[2]);

    /// <summary>The empty plot before anything is built: weeds, an old foundation, rubble and a sign.</summary>
    public static void Vacant(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Dirt, true);

        // A round patch of ground with a torn edge.
        void Blotch(Rgb[] ramp, double index, double cx, double cy, double rx, double ry, int salt) =>
            lot.Floor.Quad(cx - rx, cy - ry, cx + rx, cy + ry, 0, hit =>
            {
                double dx = (hit.Gx - cx) / rx;
                double dy = (hit.Gy - cy) / ry;
                double edge = 1.0 - Math.Sqrt((dx * dx) + (dy * dy)) + ((Dither.Hash01(hit.X / 3, hit.Y / 2, salt) - 0.5) * 0.35);
                return edge > Dither.Threshold(hit.X, hit.Y) * 0.3
                    ? Dither.Pick(ramp, index + ((Dither.Hash01(hit.X, hit.Y, salt + 1) - 0.5) * 1.6), hit.X, hit.Y)
                    : null;
            });

        Blotch(Pal.Grass, 1.6, 2.6, 2.8, 2.4, 2.4, 201);
        Blotch(Pal.Grass, 1.8, 11.4, 3.0, 2.3, 2.8, 203);
        Blotch(Pal.Grass, 1.5, 2.4, 10.4, 2.2, 3.0, 205);
        Blotch(Pal.Grass, 1.7, 11.2, 11.6, 2.6, 2.0, 207);
        Blotch(Pal.Soil, 2.4, 11.0, 7.4, 2.2, 1.8, 209);
        Blotch(Pal.Soil, 2.2, 4.2, 8.8, 1.8, 1.2, 211);
        Blotch(Pal.Soil, 2.0, 6.5, 5.0, 2.6, 2.0, 213);
        lot.Patch(Paving.Gravel, 6.0, 7.5, 7.0, 14.0, true);

        // What is left of the floor slab.
        lot.Patch(Paving.Concrete, 4.0, 3.25, 6.75, 5.5, true);
        lot.Patch(Paving.Concrete, 7.25, 5.0, 9.0, 7.25, true);

        // Weeds all over, thinner on the old floor and path.
        for (int n = 0; n < 130; n++)
        {
            double x = 0.5 + (Dither.Hash01(n, 1, 215) * 13.0);
            double y = 0.5 + (Dither.Hash01(n, 2, 215) * 13.0);
            bool onFloor = x > 3.5 && x < 9.5 && y > 2.75 && y < 7.75;
            bool onPath = x > 5.7 && x < 7.3 && y > 7.0;
            if ((!onFloor || n % 5 == 0) && !onPath)
            {
                lot.Weeds(x, y, false);
            }
        }

        // The leaning rail fence, with whole stretches missing.
        void Run(double x0, double y0, double x1, double y1, int salt)
        {
            double length = Math.Max(x1 - x0, y1 - y0);
            int posts = Math.Max(1, (int)Math.Round(length));
            for (int n = 0; n <= posts; n++)
            {
                double x = x0 + ((x1 - x0) * n / posts);
                double y = y0 + ((y1 - y0) * n / posts);
                double nx = x0 + ((x1 - x0) * (n + 1) / posts);
                double ny = y0 + ((y1 - y0) * (n + 1) / posts);
                if (Dither.Hash(n, salt, 217) % 5 == 0)
                {
                    if (n < posts)
                    {
                        s.Line(x, y, 1, nx, ny, 1, Pal.Weathered[2]);
                    }

                    continue;
                }

                s.Post(x, y, 0, 6 + (int)(Dither.Hash(n, salt, 218) % 6), Pal.Weathered[2], 2);
                if (n < posts && Dither.Hash(n, salt, 219) % 3 != 0)
                {
                    s.Line(x, y, 7, nx, ny, Dither.Hash(n, salt, 220) % 3 == 0 ? 1 : 6, Pal.Weathered[3]);
                    if (Dither.Hash(n, salt, 221) % 2 == 0)
                    {
                        s.Line(x, y, 3, nx, ny, 3, Pal.Weathered[1]);
                    }
                }
            }
        }

        Run(0.25, 0.25, 13.75, 0.25, 1);
        Run(0.25, 0.25, 0.25, 13.75, 2);

        // A stretch of the old foundation, crumbled to a few courses.
        void Footing(double x0, double y0, double x1, double y1, int height, Rgb[] ramp)
        {
            s.Block(x0, y0, x1, y1, 0, height, Mats.Ashlar(ramp, 223, 3.0, 8, 3));
            s.Quad(x0, y0, x1, y1, height, hit => Dither.Pick(ramp, 4.1 + ((Dither.Hash01(hit.X / 2, hit.Y, 224) - 0.5) * 1.4), hit.X, hit.Y));
        }

        Footing(3.75, 3.0, 5.25, 3.375, 7, Pal.GreyStone);
        Footing(5.25, 3.0, 6.25, 3.375, 4, Pal.GreyStone);
        Footing(7.25, 3.0, 8.5, 3.375, 5, Pal.GreyStone);
        Footing(8.5, 3.0, 9.25, 3.375, 9, Pal.GreyStone);
        Footing(3.75, 3.375, 4.125, 4.75, 6, Pal.GreyStone);
        Footing(3.75, 4.75, 4.125, 5.5, 3, Pal.GreyStone);
        Footing(3.75, 6.25, 4.125, 7.5, 4, Pal.GreyStone);
        Footing(8.875, 3.375, 9.25, 4.5, 6, Pal.GreyStone);
        Footing(8.875, 5.5, 9.25, 7.125, 3, Pal.GreyStone);

        // The stump of a chimney.
        Footing(7.75, 3.375, 8.625, 4.0, 13, Pal.DimBrick);

        Footing(4.125, 7.125, 5.25, 7.5, 5, Pal.GreyStone);
        Footing(5.25, 7.125, 5.875, 7.5, 3, Pal.GreyStone);
        Footing(7.125, 7.125, 8.0, 7.5, 4, Pal.GreyStone);
        Footing(8.375, 7.125, 9.25, 7.5, 2, Pal.GreyStone);

        // The doorstep that leads nowhere.
        s.Box(6.0, 7.5, 0, 7.0, 8.0, 2, Pal.Concrete[3]);

        // A low heap of broken stone, brick and timber.
        void Heap(double cx, double cy, double radius, int count, int salt)
        {
            Rgb[] colors = [Pal.GreyStone[2], Pal.GreyStone[3], Pal.Concrete[3], Pal.Brick[2], Pal.Brick[3], Pal.Weathered[2]];
            Blotch(Pal.Soil, 2.6, cx, cy, radius * 1.4, radius * 1.4, salt);
            IEnumerable<(double X, double Y, int N)> pieces = Enumerable.Range(0, count)
                .Select(n => (
                    X: cx + ((Dither.Hash01(n, salt, 225) - 0.5) * 2 * radius),
                    Y: cy + ((Dither.Hash01(n, salt, 226) - 0.5) * 2 * radius),
                    N: n))
                .OrderBy(piece => piece.X + piece.Y);
            foreach ((double x, double y, int n) in pieces)
            {
                double near = Math.Max(0, 1.0 - (Math.Sqrt(((x - cx) * (x - cx)) + ((y - cy) * (y - cy))) / radius));
                double w = 0.2 + (Dither.Hash01(n, salt, 227) * 0.3);
                double d = 0.15 + (Dither.Hash01(n, salt, 228) * 0.25);
                int height = 2 + (int)(near * 6) + (int)(Dither.Hash(n, salt, 229) % 2);
                s.Box(x, y, 0, x + w, y + d, height, colors[Dither.Hash(n, salt, 230) % (uint)colors.Length]);
            }
        }

        Heap(5.0, 4.4, 0.6, 11, 231);
        Heap(11.25, 4.25, 1.0, 22, 232);
        Heap(2.5, 7.0, 0.8, 16, 233);
        Heap(10.5, 8.75, 0.7, 12, 234);
        s.Line(10.4, 3.9, 9, 12.2, 5.1, 2, Pal.Wood[2]);
        s.Line(10.4, 3.9, 8, 12.2, 5.1, 1, Pal.Wood[1]);

        // Planks and bricks left lying.
        s.Box(2.5, 11.25, 0, 4.0, 11.5, 2, Pal.Weathered[3]);
        s.Box(2.75, 11.75, 0, 3.875, 12.0, 2, Pal.Weathered[2]);
        s.Box(11.0, 10.75, 0, 11.375, 11.0, 3, Pal.Brick[3]);
        s.Box(11.5, 11.125, 0, 11.875, 11.375, 3, Pal.Brick[2]);
        s.Tyres(2.0, 9.25, 1);

        Run(13.75, 0.25, 13.75, 13.75, 3);
        Run(0.25, 13.75, 4.25, 13.75, 4);
        Run(9.25, 13.75, 13.75, 13.75, 5);

        // The sign by the street.
        const double signY = 12.25;
        s.Post(4.5, signY - 0.125, 0, 29, Pal.Wood[2], 2);
        s.Post(8.5, signY - 0.125, 0, 29, Pal.Wood[2], 2);
        Face sign = s.Board(4.375, 8.625, signY, 9, 27, Pal.Whitewash[4]);
        sign.Rect(0, 9, sign.Length, 18, Pal.Red);
        sign.Rect(2, 11, sign.Length - 4, 14, Pal.Whitewash[5]);
        sign.TextCentred(sign.Length / 2, 22, "FOR SALE", Pal.Blood, 2);

        lot.Bush(0.9, 12.9, 0.7, true, Nature.Dry);
        lot.Bush(13.0, 12.6, 0.6, true, Nature.Dry);
        lot.Bush(12.8, 1.0, 0.8, false, Nature.Dry);
        lot.Bush(1.2, 1.4, 0.7, false, Nature.Dry);
        lot.Weeds(4.6, 12.7);
        lot.Weeds(8.7, 12.6);
        lot.Weeds(8.4, 12.9);
    }

    public static void Shack(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Dirt, true);
        lot.Patch(Paving.Soil, 0.5, 0.5, 5.0, 3.0, true);
        lot.Patch(Paving.Soil, 9.5, 5.5, 13.5, 9.0, true);
        lot.Patch(Paving.Gravel, 6.0, 7.25, 7.0, 14.0, true);
        lot.Tree(1.5, 2.0, Nature.Dry, 1.0, false);
        (int dx, int dy) = ((int)lot.Behind.P(12.0, 2.5, 0).X, (int)lot.Behind.P(12.0, 2.5, 0).Y);
        Nature.DeadTree(lot.Behind.Canvas, dx, dy);

        // Weeds everywhere, though those behind the painted sign must not grow over its words.
        for (int n = 0; n < 90; n++)
        {
            double x = 0.4 + (Dither.Hash01(n, 1, 71) * 13.2);
            double y = 0.4 + (Dither.Hash01(n, 2, 71) * 13.2);
            bool onHouse = x > 3.4 && x < 9.8 && y > 2.5 && y < 7.6;
            bool onPath = x > 5.7 && x < 7.3 && y > 7.0;
            if (!onHouse && !onPath)
            {
                bool behindSign = y < 12.75 && x - y > -5.5 && x - y < -1.6;
                lot.Weeds(x, y, x + y > 13 && !behindSign);
            }
        }

        // The sagging rail fence, broken in places.
        Rgb rail = Pal.Weathered[3];
        void Run(double x0, double y0, double x1, double y1, int salt)
        {
            double length = Math.Max(x1 - x0, y1 - y0);
            int posts = (int)Math.Round(length);
            for (int n = 0; n <= posts; n++)
            {
                double t = (double)n / posts;
                double x = x0 + ((x1 - x0) * t);
                double y = y0 + ((y1 - y0) * t);
                int tall = 9 + (int)(Dither.Hash(n, salt, 72) % 4);
                s.Post(x, y, 0, tall, Pal.Weathered[2], 2);
                if (n < posts && Dither.Hash(n, salt, 73) % 4 != 0)
                {
                    double nx = x0 + ((x1 - x0) * (n + 1) / posts);
                    double ny = y0 + ((y1 - y0) * (n + 1) / posts);
                    s.Line(x, y, 8, nx, ny, 7 - (int)(Dither.Hash(n, salt, 74) % 3), rail);
                    if (Dither.Hash(n, salt, 75) % 3 != 0)
                    {
                        s.Line(x, y, 4, nx, ny, 4, rail.Darker(0.2));
                    }
                }
            }
        }

        Run(0.25, 0.25, 13.75, 0.25, 1);
        Run(0.25, 0.25, 0.25, 13.75, 2);

        // The shack itself, at the back of the lot.
        const double y1 = 7.0;
        const int h = 32;
        Material planks = Mats.Planks(Pal.Weathered, 76, 3.0);
        (Face front, Face side) = s.Block(3.75, 3.0, 9.25, y1, 0, h, planks);
        front.Part(8, 6, 14, 20, Mats.Planks(Pal.Weathered, 77, 1.8));
        side.Part(30, 0, 18, h - 8, Mats.Planks(Pal.Wood, 78, 1.6));
        side.Part(4, 14, 16, 12, Mats.Corrugated(Pal.Rust, 79, 2.8));

        // A boarded window, a cracked one and the crooked door.
        front.Window(10, 11, 14, 11, Pal.Wood[1], cross: false);
        for (int i = 0; i < 18; i++)
        {
            front.Rect(8 + i, 12 + (i / 3), 1, 3, Pal.Wood[3]);
            front.Rect(8 + i, 20 - (i / 4), 1, 3, Pal.Wood[4]);
        }

        front.Window(64, 11, 13, 11, Pal.Wood[1]);
        front.Set(73, 20, Pal.Reflect);
        front.Set(74, 19, Pal.Reflect);
        front.Set(75, 19, Pal.Reflect);
        front.Set(72, 18, Pal.Reflect);
        front.Door(front.U(6.5), Pal.Wood[2], Pal.Wood[0], 12, 19);
        front.Rect(front.U(6.5) - 5, 12, 10, 1, Pal.Wood[0]);
        front.Sigil(front.U(6.5), 24, 6, 3, Pal.Crimson[1], Pal.Cream[4], EyeRed, Pal.Black);
        side.Window(60, 12, 12, 10, Pal.Wood[1]);

        s.GableX(3.75, 3.0, 9.25, y1, h, 20, 0.4, Pal.Rust, planks);
        foreach ((double x, double y, int w) in new[] { (4.5, 5.8, 20), (7.5, 6.3, 14), (8.0, 5.4, 12) })
        {
            double z = h + 20 - ((y - 5.0) * 10);
            Rgb[] patch = w == 20 ? Pal.Sage : w == 14 ? Pal.Weathered : Pal.BlueSiding;
            s.Slope([new V3(x, y, z + 1), new V3(x + (w / 16.0), y, z + 1), new V3(x + (w / 16.0), y + 0.7, z - 6), new V3(x, y + 0.7, z - 6)], z + 1 + (10 * y), 0, -10, hit =>
                Dither.Pick(patch, 2.2 + ((Dither.Hash01(hit.X / 3, hit.Y / 2, 99) - 0.5) * 1.4), hit.X, hit.Y));
        }

        s.Drum(8.5, 3.9, 3.5, h + 8, h + 30, Pal.Rust[2], Pal.Black);
        s.Drum(8.5, 3.9, 5, h + 28, h + 31, Pal.Rust[1]);

        // A step of old pallets.
        s.Pallet(6.05, 7.0, 0);

        // Junk about the yard.
        s.Tyres(2.0, 8.5, 3);
        s.Tyres(2.7, 8.9, 1);
        s.Tyres(1.5, 9.3, 2);
        s.Barrel(10.0, 4.0, 0, Pal.Rust[3]);
        s.Barrel(10.7, 4.4, 0, Pal.Rust[2]);
        s.Crate(10.0, 5.2, 0, 0.7, Pal.Weathered[3]);
        s.Crate(2.5, 5.5, 0, 0.8, Pal.Weathered[4]);
        s.Crate(2.7, 5.7, 13, 0.5, Pal.Weathered[3]);

        // A dead car with no wheels.
        s.Box(10.25, 8.75, 2, 12.75, 10.25, 10, Pal.Rust[3]);
        s.Box(10.75, 8.875, 10, 12.0, 10.125, 17, Pal.Rust[2]);
        Face wreck = s.Front(10.125, 10.75, 12.0);
        wreck.Rect(2, 11, 7, 5, Pal.Black);
        wreck.Rect(11, 11, 7, 5, Pal.Black);
        Face wreckSide = s.Front(10.25, 10.25, 12.75);
        wreckSide.Round(7, 4, 4, d => d > 2 ? Pal.Black : Pal.Rust[1]);
        wreckSide.Round(32, 4, 4, d => d > 2 ? Pal.Black : Pal.Rust[1]);
        wreckSide.Rect(14, 7, 10, 2, Pal.Blue.Darker(0.1));
        s.Crate(11.0, 10.4, 0, 0.35, Pal.Weathered[2]);

        // An old sofa.
        Rgb sofa = Rgb.Of(120, 90, 70);
        s.Box(1.75, 11.0, 0, 3.75, 11.25, 14, sofa.Darker(0.1));
        s.Box(1.75, 11.25, 0, 3.75, 11.875, 7, sofa);
        s.Box(1.75, 11.0, 0, 2.0, 11.875, 10, sofa);
        s.Box(3.5, 11.0, 0, 3.75, 11.875, 10, sofa);
        s.Box(2.5, 11.4, 7, 2.9, 11.7, 8, Pal.Cream[3]);

        s.Brazier(9.0, 8.75);
        s.Lantern(5.5, 7.6, 13);
        s.Barrel(4.25, 7.5, 0, Pal.Wood[2]);
        s.Candle(4.25, 7.5, 11);

        Run(13.75, 0.25, 13.75, 13.75, 3);
        Run(0.25, 13.75, 5.9, 13.75, 4);
        Run(7.1, 13.75, 13.75, 13.75, 5);

        // The hand painted sign by the gate.
        s.Post(8.0, 12.75, 0, 18, Pal.Wood[1], 2);
        s.Post(10.5, 12.75, 0, 15, Pal.Wood[1], 2);
        Face sign = s.Board(7.5, 10.875, 12.75, 11, 38, Pal.Cream[3]);
        sign.Part(0, 11, sign.Length, 27, Mats.Planks(Pal.Cream, 80, 3.4));
        sign.Sigil(27, 29, 14, 7, Pal.Crimson[1], Pal.Whitewash[5], EyeRed, Pal.Black);
        foreach ((int u, int len) in new[] { (19, 3), (29, 4), (36, 2) })
        {
            sign.Rect(u, 22 - len, 1, len, EyeRed);
        }

        sign.TextCentred(27, 16, "WE SEE", Pal.Crimson[2]);

        lot.Bush(0.9, 13.0, 0.8, true, Nature.Dry);
        lot.Bush(13.0, 12.5, 0.9, true, Nature.Dry);
        lot.Bush(12.8, 0.9, 0.8, false, Nature.Dry);
    }

    private static void IronRun(Scene s, double x0, double y0, double x1, double y1) =>
        s.Fence(x0, y0, x1, y1, Pal.Iron[1], 17, 0.1875, [4, 14]);

    private static void GatePillar(Scene s, double x, double y, int height, Rgb[] ramp)
    {
        s.Block(x - 0.25, y - 0.25, x + 0.25, y + 0.25, 0, height, Mats.Ashlar(ramp, 81, 3.2, 8, 5));
        s.Box(x - 0.3125, y - 0.3125, height, x + 0.3125, y + 0.3125, height + 3, ramp[4]);
    }

    public static void House(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 5.75, 8.75, 7.25, 14.0);
        lot.Patch(Paving.Gravel, 2.0, 8.75, 11.0, 10.0);
        lot.Patch(Paving.Soil, 2.0, 10.75, 5.0, 12.75);
        lot.Patch(Paving.Soil, 8.0, 10.75, 11.0, 12.75);
        lot.Tree(1.5, 2.0, Nature.Autumn, 1.15, false);
        lot.Tree(12.25, 1.75, Nature.Oak, 1.2, false);
        lot.Pine(1.25, 5.5, 1.1, false);

        IronRun(s, 0.25, 0.25, 13.75, 0.25);
        IronRun(s, 0.25, 0.25, 0.25, 13.75);

        const double y1 = 8.0;
        const int h = 54;
        Material wall = Mats.Siding(Pal.Cream, 82, 3.4);
        (Face front, Face side) = s.Block(3.0, 2.5, 10.0, y1, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 8, Mats.Ashlar(Pal.GreyStone, 83));
            f.Rect(0, 29, f.Length, 3, Pal.Wood[1]);
            f.Rect(0, h - 3, f.Length, 3, Pal.Wood[1]);
            f.Rect(0, 8, 3, h - 8, Pal.Wood[1]);
            f.Rect(f.Length - 3, 8, 3, h - 8, Pal.Wood[1]);
        }

        foreach (int u in new[] { 7, 19, 87, 99 })
        {
            front.Window(u, 12, 7, 13, Pal.Wood[1]);
            front.Arch(u, 35, 7, 14, Pal.Wood[1]);
        }

        foreach (int u in new[] { 10, 32, 54, 74 })
        {
            side.Window(u, 12, 9, 13, Pal.Wood[1]);
            side.Window(u, 35, 9, 13, Pal.Wood[1]);
        }

        int door = front.U(6.5);
        front.Door(door, Pal.Crimson[2], Pal.Wood[1], 16, 22, twin: true);
        EyeBanner(front, door - 21, 51, 13, 40);
        EyeBanner(front, door + 22, 51, 13, 40);

        s.GableY(3.0, 2.5, 10.0, y1, h, 42, 0.3, Pal.Shingle, wall);
        Face gable = s.Front(y1, 3.0, 10.0);
        s.Line(4.4, y1, h + 15, 8.6, y1, h + 15, Pal.Wood[1]);
        s.Line(4.4, y1, h + 16, 8.6, y1, h + 16, Pal.Wood[1]);
        gable.Round(door, h + 6, 5, d => d > 4 ? Pal.Wood[1] : Pal.Window);
        gable.Sigil(door, h + 22, 14, 7, Pal.Crimson[1], Pal.Whitewash[5], EyeRed, Pal.Black);

        // A little bell turret on the ridge.
        (Face turret, Face turretSide) = s.Block(5.875, 5.0, 7.125, 6.25, h + 34, h + 58, Mats.Siding(Pal.Cream, 84, 3.4));
        turret.Arch(6, h + 42, 8, 13, Pal.Wood[1], Pal.Black, false);
        turretSide.Arch(6, h + 42, 8, 13, Pal.Wood[1], Pal.Black, false);
        turret.Rect(9, h + 45, 2, 3, Pal.CultGold);
        s.Pyramid(5.75, 4.875, 7.25, 6.375, h + 58, 22, Pal.Shingle);
        s.Post(6.5, 5.625, h + 79, h + 87, Pal.Iron[2]);
        s.Disc(6.5, 5.625, h + 87, 3, (_, _, r) => r > 0.5 ? EyeRed : Pal.Glow);

        s.Chimney(3.75, 3.0, h + 10, h + 40);
        s.Hood(5.8125, 7.1875, y1, 27, Pal.Shingle);
        s.Steps(5.875, 7.125, y1, 3);

        foreach (double x in new[] { 3.5, 4.6, 8.4, 9.5 })
        {
            lot.Bush(x, 8.5, 0.85);
        }

        for (double y = 11.1; y < 12.7; y += 0.7)
        {
            for (double x = 2.4; x < 4.9; x += 0.8)
            {
                lot.Flowers(x, y, 5);
                lot.Flowers(x + 6.0, y, 5);
            }
        }

        foreach (double y in new[] { 9.75, 12.0 })
        {
            s.Lantern(5.25, y, 17);
            s.Lantern(7.75, y, 17);
        }

        s.Bench(1.5, 9.5);
        s.Bench(10.75, 9.5);
        s.Barrel(11.0, 6.0);
        s.Crate(11.25, 6.8, 0, 0.55);

        IronRun(s, 13.75, 0.25, 13.75, 13.75);
        IronRun(s, 0.25, 13.75, 5.75, 13.75);
        IronRun(s, 7.25, 13.75, 13.75, 13.75);
        foreach (double x in new[] { 0.4, 13.6 })
        {
            GatePillar(s, x, 13.6, 20, Pal.GreyStone);
        }

        foreach (double x in new[] { 5.75, 7.25 })
        {
            GatePillar(s, x, 13.625, 28, Pal.GreyStone);
            s.Lantern(x, 13.625, 41);
        }

        lot.Bush(1.2, 13.0, 0.75);
        lot.Bush(12.9, 13.0, 0.75);
    }

    private static void Merlons(Scene s, double x0, double y0, double x1, double y1, int z, Rgb[] ramp)
    {
        bool alongX = x1 - x0 > y1 - y0;
        double length = alongX ? x1 - x0 : y1 - y0;
        for (double t = 0; t + 0.3125 <= length; t += 0.625)
        {
            double ax = alongX ? x0 + t : x0;
            double ay = alongX ? y0 : y0 + t;
            s.Box(ax, ay, z, ax + (alongX ? 0.3125 : x1 - x0), ay + (alongX ? y1 - y0 : 0.3125), z + 4, ramp[3]);
        }
    }

    private static (Face Front, Face Side) Rampart(Scene s, double x0, double y0, double x1, double y1, int height)
    {
        (Face front, Face side) = s.Block(x0, y0, x1, y1, 0, height, Mats.Ashlar(Pal.GreyStone, 85, 2.3, 10, 5));
        s.Quad(x0, y0, x1, y1, height, Pal.GreyStone[4]);
        Merlons(s, x0, y0, x1, y1, height, Pal.GreyStone);
        return (front, side);
    }

    public static void Compound(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Gravel);
        lot.Patch(Paving.Pavers, 5.5, 7.0, 7.5, 14.0);
        lot.Patch(Paving.Pavers, 3.5, 7.75, 10.0, 10.25);
        lot.Patch(Paving.Soil, 1.0, 10.5, 4.0, 12.75);

        // Back walls first.
        Rampart(s, 0.0, 0.0, 14.0, 0.5, 26);
        (Face _, Face westInner) = Rampart(s, 0.0, 0.5, 0.5, 13.5, 24);
        EyeBanner(westInner, 150, 22, 11, 18);

        // The long house to the west, then the great hall, then the workshop to the east.
        Material plank = Mats.Planks(Pal.Wood, 88, 2.4);
        (Face west, Face westSide) = s.Block(1.0, 3.0, 3.25, 9.0, 0, 26, plank);
        west.Door(18, Pal.Wood[1], Pal.Wood[4], 10, 17);
        foreach (int u in new[] { 10, 34, 58, 78 })
        {
            westSide.Window(u, 10, 9, 10, Pal.Wood[4]);
        }

        s.GableY(1.0, 3.0, 3.25, 9.0, 26, 16, 0.2, Pal.Shingle, plank);

        // The great hall.
        const double y1 = 7.0;
        const int h = 54;
        Material wall = Mats.Ashlar(Pal.GreyStone, 86, 3.1, 12, 6);
        (Face front, Face side) = s.Block(3.75, 1.5, 9.25, y1, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 7, Mats.Ashlar(Pal.BlackStone, 87));
            f.Rect(0, h - 4, f.Length, 4, Pal.Wood[1]);
        }

        foreach (int u in new[] { 8, 71 })
        {
            front.Arch(u, 14, 9, 28, Pal.BlackStone[4]);
        }

        foreach (int u in new[] { 12, 38, 64 })
        {
            side.Arch(u, 14, 10, 28, Pal.BlackStone[4]);
        }

        int door = front.U(6.5);
        front.Arch(door - 11, 0, 22, 34, Pal.BlackStone[4], Pal.Wood[0], false);
        front.Door(door, Pal.Crimson[1], Pal.BlackStone[4], 16, 22, twin: true);
        EyeBanner(front, door - 18, 48, 11, 32);
        EyeBanner(front, door + 18, 48, 11, 32);
        s.GableY(3.75, 1.5, 9.25, y1, h, 36, 0.25, Pal.Crimson, wall);
        Face gable = s.Front(y1, 3.75, 9.25);
        gable.Sigil(door, h + 11, 13, 6, Pal.CultGold, Pal.Whitewash[5], EyeRed, Pal.Black);
        s.Post(6.5, 7.25, h + 36, h + 52, Pal.CultGold, 2);
        s.Disc(6.5, 7.25, h + 53, 4, (_, _, r) => r > 0.5 ? Pal.CultGold : EyeRed);
        s.Steps(5.75, 7.25, y1, 3);

        (Face shed, Face shedSide) = s.Block(10.25, 2.0, 12.75, 6.5, 0, 28, wall);
        shed.Door(20, Pal.Wood[2], Pal.Wood[0], 12, 18);
        shed.Window(3, 11, 7, 9, Pal.Wood[1]);
        shed.Window(31, 11, 6, 9, Pal.Wood[1]);
        shedSide.Window(14, 11, 10, 10, Pal.Wood[1]);
        shedSide.Window(46, 11, 10, 10, Pal.Wood[1]);
        s.GableY(10.25, 2.0, 12.75, 6.5, 28, 18, 0.2, Pal.Slate, wall);

        // The watchtower at the east corner: stone foot, timber gallery and a pointed cap.
        (Face tower, Face towerSide) = s.Block(10.75, 8.75, 12.75, 10.75, 0, 66, Mats.Ashlar(Pal.GreyStone, 89, 2.9));
        foreach (Face f in new[] { tower, towerSide })
        {
            f.Rect(13, 22, 3, 9, Pal.Window);
            f.Rect(13, 44, 3, 9, Pal.Window);
        }

        EyeBanner(tower, 16, 62, 11, 22);
        s.Box(10.5, 8.5, 66, 13.0, 11.0, 70, Pal.Wood[3]);
        foreach ((double x, double y) in new[] { (10.625, 8.625), (12.875, 8.625), (10.625, 10.875), (11.75, 10.875), (12.875, 9.75), (12.875, 10.875) })
        {
            s.Post(x, y, 70, 86, Pal.Wood[2], 2);
        }

        s.Line(10.625, 10.875, 77, 12.875, 10.875, 77, Pal.Wood[4]);
        s.Line(12.875, 8.625, 77, 12.875, 10.875, 77, Pal.Wood[3]);
        s.Lantern(11.75, 9.75, 84);
        s.Pyramid(10.375, 8.375, 13.125, 11.125, 86, 24, Pal.Crimson);

        s.Brazier(4.75, 8.5);
        s.Brazier(8.25, 8.5);
        s.Brazier(5.0, 12.25);
        s.Brazier(8.0, 12.25);
        s.Barrel(1.25, 9.75);
        s.Barrel(1.9, 9.9);
        s.Crate(2.5, 9.6, 0, 0.6);
        for (double x = 1.4; x < 3.8; x += 0.75)
        {
            lot.Bush(x, 11.25, 0.55, false);
            lot.Bush(x, 12.25, 0.55, false);
        }

        // Front walls and the gatehouse.
        (Face eastWall, Face eastSide) = Rampart(s, 13.5, 0.5, 14.0, 13.5, 22);
        eastSide.Rect(0, 0, eastSide.Length, 3, Pal.GreyStone[0]);
        EyeBanner(eastSide, 56, 20, 11, 17);
        EyeBanner(eastSide, 150, 20, 11, 17);
        (Face leftWall, Face _) = Rampart(s, 0.0, 13.5, 5.5, 14.0, 22);
        (Face rightWall, Face _) = Rampart(s, 7.5, 13.5, 14.0, 14.0, 22);
        EyeBanner(leftWall, 26, 20, 11, 17);
        EyeBanner(leftWall, 62, 20, 11, 17);
        EyeBanner(rightWall, 36, 20, 11, 17);
        EyeBanner(rightWall, 74, 20, 11, 17);
        eastWall.Rect(0, 0, eastWall.Length, 3, Pal.GreyStone[0]);

        foreach (double x in new[] { 5.25, 7.75 })
        {
            (Face post, Face postSide) = s.Block(x - 0.375, 13.25, x + 0.375, 14.0, 0, 40, Mats.Ashlar(Pal.GreyStone, 90, 3.0, 8, 5));
            post.Rect(5, 22, 2, 7, Pal.Window);
            postSide.Rect(5, 22, 2, 7, Pal.Window);
            s.Pyramid(x - 0.4375, 13.1875, x + 0.4375, 14.0, 40, 16, Pal.Crimson);
        }

        // The iron arch over the open gate.
        s.Line(5.625, 13.875, 36, 7.375, 13.875, 36, Pal.Iron[1]);
        s.Line(5.625, 13.875, 35, 7.375, 13.875, 35, Pal.Iron[2]);
        for (double x = 5.875; x < 7.3; x += 0.25)
        {
            s.Line(x, 13.875, 29, x, 13.875, 35, Pal.Iron[2]);
        }

        s.Front(13.875, 5.625, 7.375).Sigil(14, 42, 8, 4, Pal.CultGold, Pal.Whitewash[5], EyeRed, Pal.Black);
    }

    public static void Temple(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(hit =>
        {
            bool joint = (hit.U + 1600) % 16 < 1 || (hit.V + 1600) % 16 < 1;
            return Dither.Pick(Pal.BlackStone, joint ? 1.2 : 2.9 + ((Dither.Hash01((int)(hit.U / 16), (int)(hit.V / 16), 91) - 0.5) * 0.9) + ((Dither.Hash01(hit.X, hit.Y, 92) - 0.5) * 0.4), hit.X, hit.Y);
        });
        Shader runner = hit => Dither.Pick(Pal.Crimson, 2.1 - (Math.Abs(hit.Gx - 6.5) > 0.45 ? -2.0 : 0) + ((Dither.Hash01(hit.X, hit.Y, 93) - 0.5) * 0.4), hit.X, hit.Y);
        lot.Patch(runner, 5.875, 9.75, 7.125, 14.0);

        void LowWall(double x0, double y0, double x1, double y1)
        {
            s.Block(x0, y0, x1, y1, 0, 10, Mats.Ashlar(Pal.BlackStone, 94, 3.0, 8, 5));
            s.Quad(x0, y0, x1, y1, 10, Pal.BlackStone[4]);
            double length = Math.Max(x1 - x0, y1 - y0);
            for (double t = 0.1875; t < length; t += 0.4375)
            {
                double x = x1 - x0 > y1 - y0 ? x0 + t : (x0 + x1) / 2;
                double y = x1 - x0 > y1 - y0 ? (y0 + y1) / 2 : y0 + t;
                s.Post(x, y, 10, 17, Pal.Iron[1]);
                s.Dot(x, y, 18, 0, 0, Pal.Iron[4]);
            }
        }

        // A black spire with glowing slits.
        void Spire(double x0, double y0, double x1, double y1, int z0, int z1, int tip, bool slits)
        {
            (Face front, Face side) = s.Block(x0, y0, x1, y1, z0, z1, Mats.Ashlar(Pal.BlackStone, 95, 3.4, 10, 5));
            foreach (Face f in new[] { front, side })
            {
                f.Rect(0, z0, 3, z1 - z0, Pal.BlackStone[4]);
                f.Rect(f.Length - 3, z0, 3, z1 - z0, Pal.BlackStone[4]);
                f.Rect(0, z1 - 4, f.Length, 4, Pal.BlackStone[5]);
                f.Rect(0, z1 - 6, f.Length, 1, Pal.Crimson[3]);
                if (slits)
                {
                    Lancet(f, (f.Length / 2) - 3, z1 - 36, 7, 24);
                    if (z1 - z0 > 80)
                    {
                        Lancet(f, (f.Length / 2) - 3, z1 - 72, 7, 24);
                    }
                }
            }

            s.Pyramid(x0 - 0.125, y0 - 0.125, x1 + 0.125, y1 + 0.125, z1, tip, Pal.BlackStone);

            // Little pinnacles at the corners.
            foreach ((double x, double y) in new[] { (x0, y1), (x1, y1), (x1, y0) })
            {
                s.Post(x, y, z1, z1 + 12, Pal.BlackStone[4], 2);
                s.Dot(x, y, z1 + 13, 0, 0, Pal.Violet);
            }

            double cx = (x0 + x1) / 2;
            double cy = (y0 + y1) / 2;
            s.Post(cx, cy, z1 + tip - 2, z1 + tip + 12, Pal.Iron[2]);
            s.Disc(cx, cy, z1 + tip + 13, 3.5, (_, _, r) => r > 0.65 ? Pal.Purple : r > 0.3 ? Pal.Violet : Pal.Glow);
        }

        void Lancet(Face f, int u, int v, int w, int ht)
        {
            // Violet glass with a core that never goes out.
            double half = w / 2.0;
            for (int i = -1; i <= w; i++)
            {
                double dx = Math.Abs(i + 0.5 - half);
                int top = ht - (int)Math.Round(dx * 1.4);
                for (int j = -1; j <= top; j++)
                {
                    if (i == -1 || i == w || j == -1 || j == top)
                    {
                        f.Set(u + i, v + j, Pal.BlackStone[5]);
                        continue;
                    }

                    Rgb glass = j > ht * 0.66 ? Pal.PaleViolet : j > ht * 0.3 ? Pal.Violet : Pal.Purple;
                    bool core = i == w / 2 && j % 3 != 0;
                    f.Raw(u + i, v + j, core ? Pal.Glow : j % 6 == 5 ? Pal.Purple.Darker(0.4) : glass);
                }
            }
        }

        LowWall(0.0, 0.0, 14.0, 0.375);
        LowWall(0.0, 0.375, 0.375, 13.625);

        // The central tower at the back, then the nave before it.
        Spire(5.25, 1.0, 7.75, 3.0, 0, 136, 66, true);

        // The plinth.
        s.Block(2.0, 2.0, 11.0, 9.25, 0, 6, Mats.Ashlar(Pal.BlackStone, 96, 3.6, 14, 6));
        s.Quad(2.0, 2.0, 11.0, 9.25, 6, hit => Dither.Pick(Pal.BlackStone, 3.5, hit.X, hit.Y));
        s.Line(2.0, 9.25, 6, 11.0, 9.25, 6, Pal.BlackStone[5]);
        s.Line(11.0, 2.0, 6, 11.0, 9.25, 6, Pal.BlackStone[4]);

        Spire(2.25, 6.25, 4.0, 8.5, 6, 86, 46, true);

        const double y1 = 8.5;
        const int h = 74;
        Material wall = Mats.Ashlar(Pal.BlackStone, 97, 3.3, 12, 6);
        (Face front, Face side) = s.Block(4.0, 2.75, 9.0, y1, 6, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, h - 4, f.Length, 4, Pal.BlackStone[5]);
            f.Rect(0, h - 6, f.Length, 1, Pal.Crimson[3]);
        }

        int door = front.U(6.5);
        front.Arch(door - 13, 6, 26, 46, Pal.BlackStone[5], Pal.BlackStone[0], false);
        front.Arch(door - 10, 6, 20, 38, Pal.Crimson[3], Pal.Black, false);
        front.Door(door, Pal.Crimson[1], Pal.CultGold.Darker(0.3), 16, 26, twin: true, sill: 6);
        front.Rect(door - 3, 36, 7, 2, Pal.Glow);
        // The arches' frames reach below the threshold, so the plinth is laid again in front of them.
        s.Quad(4.0, y1, 9.0, 9.25, 6, hit => Dither.Pick(Pal.BlackStone, 3.5, hit.X, hit.Y));
        s.Line(4.0, 9.25, 6, 9.0, 9.25, 6, Pal.BlackStone[5]);
        Lancet(front, 4, 24, 9, 36);
        Lancet(front, front.Length - 13, 24, 9, 36);
        foreach (int u in new[] { 14, 36, 58 })
        {
            Lancet(side, u, 18, 9, 42);
        }

        // Buttresses down the nave.
        foreach (double y in new[] { 3.75, 5.125 })
        {
            s.Box(9.0, y, 6, 9.375, y + 0.25, 52, Pal.BlackStone[4]);
        }

        s.GableY(4.0, 2.75, 9.0, y1, h, 54, 0.25, Pal.Slate, wall);
        s.Line(4.0 - 0.25, y1 + 0.25, h - 5, 6.5, y1 + 0.25, h + 54, Pal.BlackStone[5]);
        s.Line(6.5, y1 + 0.25, h + 54, 9.25, y1 + 0.25, h - 5, Pal.BlackStone[4]);
        s.Line(4.0 - 0.25, y1 + 0.25, h - 4, 6.5, y1 + 0.25, h + 55, Pal.CultGold.Darker(0.25));
        s.Line(6.5, y1 + 0.25, h + 55, 9.25, y1 + 0.25, h - 4, Pal.CultGold.Darker(0.4));

        // The great eye with its rays.
        Face gable = s.Front(y1, 4.0, 9.0);
        const int eye = h + 18;
        foreach ((int dx, int dy) in new[] { (0, 1), (-1, 2), (1, 2), (0, -1), (-1, -1), (1, -1) })
        {
            for (int n = 9; n < 16; n++)
            {
                int u = door + (dx * (dy == 2 ? n / 2 : n));
                int v = eye + (dy == 2 ? n : dy * n * 3 / 4);
                gable.Set(u, v, n % 2 == 0 ? Pal.CultGold : Pal.Violet);
            }
        }

        gable.Sigil(door, eye, 22, 11, Pal.CultGold, Pal.PaleViolet, Pal.Purple, Pal.Black);
        gable.Round(door, eye, 6, d => d > 4.5 ? Pal.Violet : d > 3 ? Pal.Glow : Pal.Black);
        gable.Rect(door, eye - 4, 1, 9, Pal.Glow);
        s.Post(6.5, y1 + 0.25, h + 53, h + 70, Pal.CultGold, 2);
        s.Disc(6.5, y1 + 0.25, h + 71, 4, (_, _, r) => r > 0.55 ? Pal.CultGold : Pal.Glow);

        Spire(9.0, 6.25, 10.75, 8.5, 6, 86, 46, true);

        // Dark steps up to the plinth, the runner carried over them to the threshold.
        s.Steps(5.5, 7.5, 9.25, 3, 2, Pal.BlackStone[3]);
        s.Quad(5.875, y1, 7.125, 9.25, 6, runner);
        for (int n = 0; n < 3; n++)
        {
            double edge = 9.5 + (n * 0.25);
            int z = (3 - n) * 2;
            s.Quad(5.875, edge - 0.25, 7.125, edge, z, runner);
            s.LeftFace(edge, [(5.875, z - 2), (7.125, z - 2), (7.125, z), (5.875, z)], _ => Pal.Crimson[1]);
            s.Line(5.5, edge, z, 5.875, edge, z, Pal.BlackStone[5]);
            s.Line(7.125, edge, z, 7.5, edge, z, Pal.BlackStone[5]);
        }

        // Obelisks, violet braziers and candles line the way.
        foreach (double x in new[] { 2.5, 10.5 })
        {
            s.Box(x - 0.375, 10.5, 0, x + 0.375, 11.25, 5, Pal.BlackStone[4]);
            s.Box(x - 0.1875, 10.6875, 5, x + 0.1875, 11.0625, 36, Pal.BlackStone[3]);
            s.Pyramid(x - 0.1875, 10.6875, x + 0.1875, 11.0625, 36, 9, Pal.BlackStone);
            s.Front(11.0625, x - 0.1875, x + 0.1875).Eye(3, 27, 2, 1, Pal.Violet, Pal.Violet, Pal.Glow, Pal.Glow);
        }

        s.Brazier(4.75, 10.25, true);
        s.Brazier(8.25, 10.25, true);
        s.Brazier(4.75, 12.25, true);
        s.Brazier(8.25, 12.25, true);
        s.Brazier(12.0, 7.0, true);
        s.Brazier(1.5, 9.0, true);
        for (double y = 10.75; y < 13.3; y += 0.5)
        {
            s.Candle(5.5, y, 0, 4);
            s.Candle(7.5, y, 0, 4);
        }

        LowWall(13.625, 0.375, 14.0, 13.625);
        LowWall(0.0, 13.625, 5.5, 14.0);
        LowWall(7.5, 13.625, 14.0, 14.0);

        foreach (double x in new[] { 5.5, 7.5 })
        {
            (Face post, Face postSide) = s.Block(x - 0.3125, 13.375, x + 0.3125, 14.0, 0, 34, Mats.Ashlar(Pal.BlackStone, 98, 3.4, 8, 5));
            post.Rect(4, 18, 2, 8, Pal.Violet);
            post.Raw(5, 20, Pal.Glow);
            post.Raw(5, 22, Pal.Glow);
            post.Raw(5, 24, Pal.Glow);
            postSide.Rect(4, 18, 2, 8, Pal.Purple);
            s.Pyramid(x - 0.375, 13.3125, x + 0.375, 14.0, 34, 14, Pal.BlackStone);
        }

        // Crimson banners on the walls.
        Face left = s.Front(14.0, 0.0, 5.5);
        left.Banner(28, 16, 9, 14, Pal.Crimson[2]);
        left.Banner(60, 16, 9, 14, Pal.Crimson[2]);
        Face right = s.Front(14.0, 7.5, 14.0);
        right.Banner(36, 16, 9, 14, Pal.Crimson[2]);
        right.Banner(70, 16, 9, 14, Pal.Crimson[2]);
    }
}
static class PropArt
{
    private static (int X, int Y) Centre(Scene s)
    {
        Pt p = s.P(0.5, 0.5, 0);
        return ((int)p.X, (int)p.Y + 1);
    }

    public static void TreeOak(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.Broadleaf(lot.Before.Canvas, x, y, Nature.Oak, 101, 1.05);
    }

    public static void TreePine(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.PineTree(lot.Before.Canvas, x, y, 102, 1.05);
    }

    public static void TreeBirch(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.BirchTree(lot.Before.Canvas, x, y, 103);
    }

    public static void TreeAutumn(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.Broadleaf(lot.Before.Canvas, x, y, Nature.Autumn, 104, 1.0);
    }

    public static void TreeDead(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.DeadTree(lot.Before.Canvas, x, y);
    }

    public static void Bush(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.Bush(lot.Before.Canvas, x, y + 2, 105, 1.15);
    }

    public static void Flowers(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.Flowers(lot.Before.Canvas, x, y + 2, 106, 12);
    }

    public static void StreetLight(Lot lot) => lot.S.LampPost(0.5, 0.5, 42);

    public static void TrafficLight(Lot lot)
    {
        Scene s = lot.S;
        s.Drum(0.5, 0.5, 3, 0, 3, Pal.Iron[2]);
        s.Post(0.5, 0.5, 2, 28, Pal.Iron[3], 2);
        s.Box(0.3125, 0.3125, 27, 0.6875, 0.6875, 46, Pal.Iron[1]);
        foreach (Face f in LampFaces(s))
        {
            // All dark here: the game lays the lit one over them.
            f.Rect(1, 40, 4, 4, Pal.Red.Darker(0.68));
            f.Rect(1, 35, 4, 4, Pal.Yellow.Darker(0.7));
            f.Rect(1, 30, 4, 4, Rgb.Of(100, 200, 120).Darker(0.7));
            f.Rect(0, 44, 6, 1, Pal.Black);
            f.Rect(0, 39, 6, 1, Pal.Black);
            f.Rect(0, 34, 6, 1, Pal.Black);
        }

        s.Box(0.375, 0.375, 46, 0.625, 0.625, 48, Pal.Yellow.Darker(0.1));
    }

    /// <summary>One lamp alight on both faces of a traffic light and nothing else: red, amber or green.</summary>
    public static void LitLamp(Lot lot, int state)
    {
        (int v, Rgb color) = state switch
        {
            0 => (40, Rgb.Of(255, 74, 60)),
            1 => (35, Rgb.Of(255, 204, 64)),
            _ => (30, Rgb.Of(104, 255, 150)),
        };
        foreach (Face f in LampFaces(lot.S))
        {
            for (int u = 1; u < 5; u++)
            {
                for (int up = 0; up < 4; up++)
                {
                    // Not Set, which would shade the lamp with the side of the box it is on.
                    f.Raw(u, v + up, color);
                }
            }
        }
    }

    // The left face looks at traffic on streets along Y, the right face at traffic on streets along X.
    private static Face[] LampFaces(Scene s) => [s.Front(0.6875, 0.3125, 0.6875), s.SideFace(0.6875, 0.3125, 0.6875)];

    public static void Hydrant(Lot lot) => lot.S.Hydrant(0.5, 0.5);

    public static void Hydrant2(Lot lot) => lot.S.Hydrant(0.5, 0.5, Rgb.Of(214, 176, 54));

    public static void Bench(Lot lot) => lot.S.Bench(0.0625, 0.4375, 0.875);

    public static void Bench2(Lot lot) => lot.S.Bench(0.0625, 0.4375, 0.875, Rgb.Of(70, 112, 84), Pal.Iron[1]);

    public static void Bench3(Lot lot) => lot.S.Bench(0.0625, 0.4375, 0.875, Rgb.Of(176, 168, 150), Pal.Iron[3]);

    public static void Mailbox(Lot lot) => lot.S.Mailbox(0.5, 0.5, Pal.Blue);

    public static void TrashCan(Lot lot) => lot.S.TrashCan(0.5, 0.5);

    public static void TrashCan2(Lot lot) => lot.S.TrashCan(0.5, 0.5, Rgb.Of(66, 104, 84));

    public static void TrashCan3(Lot lot) => lot.S.TrashCan(0.5, 0.5, Rgb.Of(62, 86, 128));

    public static void Dumpster(Lot lot) => lot.S.Dumpster(0.25, 0.1875, 1.75, 0.8125);

    public static void Dumpster2(Lot lot) => lot.S.Dumpster(0.25, 0.1875, 1.75, 0.8125, Rgb.Of(64, 88, 128));

    public static void Dumpster3(Lot lot) => lot.S.Dumpster(0.25, 0.1875, 1.75, 0.8125, Rgb.Of(122, 74, 58));

    public static void PowerPole(Lot lot)
    {
        Scene s = lot.S;
        s.Post(0.5, 0.5, 0, 66, Pal.Wood[2], 3);
        s.Line(0.5, 0.125, 62, 0.5, 0.875, 62, Pal.Wood[3]);
        s.Line(0.5, 0.125, 61, 0.5, 0.875, 61, Pal.Wood[1]);
        s.Line(0.5, 0.2, 55, 0.5, 0.8, 55, Pal.Wood[3]);
        foreach (double y in new[] { 0.125, 0.3125, 0.6875, 0.875 })
        {
            s.Dot(0.5, y, 64, 0, 0, Pal.Sky);
            s.Dot(0.5, y, 63, 0, 0, Pal.Iron[2]);
        }

        s.Drum(0.64, 0.64, 4, 40, 50, Pal.Metal[2]);
        s.Dot(0.5, 0.5, 20, -1, 0, Pal.Metal[4]);
        s.Dot(0.5, 0.5, 28, 1, 0, Pal.Metal[4]);
    }

    private static void Picket(Scene s, bool alongX)
    {
        Rgb white = Pal.Whitewash[4];
        foreach (int rail in new[] { 3, 7 })
        {
            s.Line(alongX ? 0 : 0.5, alongX ? 0.5 : 0, rail, alongX ? 0.9375 : 0.5, alongX ? 0.5 : 0.9375, rail, white.Darker(0.28));
        }

        for (int n = 0; n < 4; n++)
        {
            double t = (n + 0.5) / 4.0;
            double x = alongX ? t : 0.5;
            double y = alongX ? 0.5 : t;
            Pt p = s.P(x, y, 0);
            int px = (int)Math.Floor(p.X) - 1;
            int py = (int)Math.Floor(p.Y);
            for (int up = 1; up < 10; up++)
            {
                s.Canvas.Set(px, py - up, white);
                s.Canvas.Set(px + 1, py - up, white.Darker(0.18));
            }

            s.Canvas.Set(px, py - 10, white.Lighter(0.3));
        }
    }

    public static void FenceX(Lot lot)
    {
        lot.Outlined = false;
        Picket(lot.S, true);
    }

    public static void FenceY(Lot lot)
    {
        lot.Outlined = false;
        Picket(lot.S, false);
    }

    public static void Fountain(Lot lot)
    {
        Scene s = lot.S;
        lot.Floor.Disc(2, 2, 0, 44, (x, y, r) => Dither.Pick(Pal.Concrete, r > 0.94 ? 2.2 : 3.4 + ((Dither.Hash01(x, y, 111) - 0.5) * 0.8), x, y));
        Rgb[] stone = Pal.Stone;
        Func<CylHit, Rgb?> Side(double light) => h => Dither.Pick(stone, light - (h.Sin * 1.5) - (((int)Math.Floor(h.Arc + 200) % 10) == 0 ? 0.9 : 0), h.X, h.Y);

        s.Cylinder(2, 2, 36, 0, 10, Side(3.2), h => Dither.Pick(stone, 4.6, h.X, h.Y));
        s.Disc(2, 2, 10, 31, (x, y, r) => r > 0.9 ? stone[1] : Dither.Pick(Pal.Water, 2.4 + (Math.Sin(r * 18) * 0.9), x, y));
        s.Cylinder(2, 2, 7, 8, 24, Side(3.4), null);
        s.Cylinder(2, 2, 16, 24, 29, Side(3.4), h => Dither.Pick(stone, 4.6, h.X, h.Y));
        s.Disc(2, 2, 29, 13, (x, y, _) => Dither.Pick(Pal.Water, 3.0, x, y));
        s.Cylinder(2, 2, 3.5, 29, 38, Side(3.4), null);
        s.Drum(2, 2, 6, 38, 40, stone[3], Pal.Water[4]);

        Pt c = s.P(2, 2, 40);
        Rgb foam = Rgb.Of(198, 226, 226);
        for (int up = 0; up < 8; up++)
        {
            s.Canvas.Set((int)c.X, (int)c.Y - up - 1, foam);
        }

        foreach (int dir in new[] { -1, 1 })
        {
            for (int i = 1; i < 13; i++)
            {
                int drop = (int)Math.Round((((i - 5) * (i - 5)) - 25) / 4.0);
                s.Canvas.Set((int)c.X + (dir * i), (int)c.Y - 7 + Math.Max(drop + 6, 0), i % 3 == 0 ? Pal.Water[4] : foam);
            }

            for (int i = 0; i < 6; i++)
            {
                s.Canvas.Set((int)c.X + (dir * (14 + (i / 3))), (int)c.Y + 13 + (i * 2), foam);
            }
        }

        lot.Flowers(0.7, 2.0, 5, false);
        lot.Flowers(2.0, 0.6, 5, false);
        lot.Flowers(3.4, 2.0, 5);
        lot.Flowers(2.0, 3.45, 5);
    }

    public static void Gazebo(Lot lot)
    {
        Scene s = lot.S;
        Rgb white = Pal.Whitewash[4];
        s.Cylinder(2, 2, 36, 0, 7, h => Dither.Pick(Pal.Whitewash, 2.8 - (h.Sin * 1.4) - (((int)Math.Floor(h.Arc + 200) % 9) == 0 ? 1.0 : 0), h.X, h.Y), h => Dither.Pick(Pal.Wood, 3.4 - (((h.X + (h.Y * 2)) % 9) == 0 ? 1.0 : 0), h.X, h.Y));

        List<(double X, double Y, double Angle)> posts = [.. Enumerable.Range(0, 8).Select(n =>
        {
            double a = (n * Math.PI / 4) + (Math.PI / 8);
            return (2 + (Math.Cos(a) * 1.35), 2 + (Math.Sin(a) * 1.35), a);
        })];

        void Rail((double X, double Y, double Angle) a, (double X, double Y, double Angle) b)
        {
            s.Line(a.X, a.Y, 16, b.X, b.Y, 16, white);
            for (int k = 1; k < 5; k++)
            {
                double t = k / 5.0;
                double x = a.X + ((b.X - a.X) * t);
                double y = a.Y + ((b.Y - a.Y) * t);
                s.Line(x, y, 8, x, y, 15, white.Darker(0.15));
            }
        }

        // Back posts and rails, then the front ones; the way in is at the front left.
        foreach (bool front in new[] { false, true })
        {
            for (int n = 0; n < 8; n++)
            {
                (double X, double Y, double Angle) a = posts[n];
                (double X, double Y, double Angle) b = posts[(n + 1) % 8];
                if (((a.X + a.Y + b.X + b.Y) / 2 > 4) == front && n != 1)
                {
                    Rail(a, b);
                }
            }

            foreach ((double x, double y, double _) in posts)
            {
                if ((x + y > 4) == front)
                {
                    s.Post(x, y, 7, 38, white, 2);
                }
            }
        }

        s.Cylinder(2, 2, 37, 36, 41, h => Dither.Pick(Pal.Whitewash, 3.6 - (h.Sin * 1.5), h.X, h.Y), null);
        s.Cone(2, 2, 40, 40, 30, Pal.RedRoof, 5);
        s.Post(2, 2, 68, 78, white, 2);
        s.Disc(2, 2, 79, 3, (_, _, _) => Pal.Gold);
    }

    public static void Gravestone1(Lot lot) => lot.S.Gravestone(0.5, 0.5, 0);

    public static void Gravestone2(Lot lot) => lot.S.Gravestone(0.5, 0.5, 1);

    public static void GraveCross(Lot lot) => lot.S.Gravestone(0.5, 0.5, 2);

    public static Face BillboardFrame(Lot lot, Rgb back)
    {
        Scene s = lot.S;
        foreach (double x in new[] { 0.625, 3.375 })
        {
            s.Post(x, 0.375, 0, 18, Pal.Iron[2], 3);
            s.Line(x, 0.375, 3, x + 0.375, 0.375, 17, Pal.Iron[1]);
        }

        Face panel = s.Board(0.125, 3.875, 0.5625, 16, 50, Pal.Iron[2]);
        panel.Rect(0, 16, panel.Length, 34, Pal.Whitewash[4]);
        panel.Rect(2, 18, panel.Length - 4, 30, back);
        foreach (int u in new[] { 10, 30, 50 })
        {
            panel.Rect(u - 2, 51, 5, 1, Pal.Iron[3]);
            panel.Raw(u, 50, Pal.Glow);
        }

        return panel;
    }

    public static void Billboard(Lot lot)
    {
        Face panel = BillboardFrame(lot, Rgb.Of(226, 180, 90));
        panel.Fill(2, 18, 56, 8, (i, j) => j < 4 + (int)(Math.Sin(i / 6.0) * 2.5) ? Pal.Orange : null);
        panel.Round(48, 38, 7, _ => Pal.Cream[5]);

        // A bottle of fizz.
        panel.Rect(6, 22, 8, 16, Pal.Red);
        panel.Rect(8, 38, 4, 5, Pal.Red);
        panel.Rect(8, 43, 4, 2, Pal.Whitewash[5]);
        panel.Rect(6, 28, 8, 5, Pal.Whitewash[5]);
        panel.Rect(7, 33, 1, 4, Pal.Light);
        panel.TextCentred(36, 44, "DRINK", Pal.Blood);
        panel.TextCentred(36, 36, "POP", Pal.Blood, 2);
        panel.TextCentred(36, 24, "SO FRESH", Pal.Wood[0]);
    }

    public static void BillboardCult(Lot lot)
    {
        Face panel = BillboardFrame(lot, Pal.Black);
        panel.Rect(2, 18, 56, 2, Pal.Crimson[3]);
        panel.Rect(2, 46, 56, 2, Pal.Crimson[3]);
        for (int n = 0; n < 12; n++)
        {
            double a = n * Math.PI / 6;
            for (int r = 8; r < 22; r++)
            {
                int u = 30 + (int)Math.Round(Math.Cos(a) * r * 1.35);
                int v = 36 + (int)Math.Round(Math.Sin(a) * r * 0.55);
                if (u is >= 3 and < 57 && v is >= 28 and < 46)
                {
                    panel.Set(u, v, Pal.Crimson[2]);
                }
            }
        }

        panel.Sigil(30, 36, 16, 8, Pal.Crimson[4], Pal.Cream[4], Rgb.Of(200, 40, 36) with { Tag = 1 }, Pal.Black);
        panel.TextCentred(30, 25, "WE SEE YOU", Pal.Cream[5]);
    }

    public static void Soapbox(Lot lot)
    {
        Scene s = lot.S;

        // A crate to stand on, and a cardboard placard on a stick wedged behind it.
        s.Post(0.25, 0.25, 0, 20, Pal.Wood[3], 2);
        Face sign = s.Board(0.0, 0.8125, 0.25, 18, 31, Pal.TanBrick[4]);
        sign.Sigil(6, 26, 4, 2, Pal.Crimson[1], Pal.Cream[5], Pal.Crimson[3], Pal.Black);
        sign.Rect(2, 22, 9, 1, Pal.Black);
        sign.Rect(3, 20, 7, 1, Pal.Crimson[2]);
        s.Crate(0.25, 0.375, 0, 0.5, Pal.Wood[4]);
        s.Front(0.875, 0.25, 0.75).Text(2, 6, "!!", Pal.Wood[0]);
    }

    public static void NewsStand(Lot lot)
    {
        Scene s = lot.S;
        Rgb green = Rgb.Of(66, 100, 82);
        (Face front, Face side) = s.Block(0.125, 0.125, 0.875, 0.625, 0, 26, Mats.Plain(green));
        front.Rect(1, 8, 10, 12, Pal.Black);
        front.Rect(2, 16, 2, 3, Pal.Red);
        front.Rect(5, 16, 2, 3, Pal.Yellow);
        front.Rect(8, 16, 2, 3, Pal.Sky);
        front.Rect(2, 12, 2, 3, Pal.White);
        front.Rect(5, 12, 2, 3, Pal.Pink);
        front.Rect(8, 12, 2, 3, Pal.White);
        side.Rect(1, 10, 6, 10, green.Darker(0.25));
        s.Awning(0.125, 0.875, 0.625, 0.25, 24, 3, Pal.Red, Pal.Cream[5], 3);
        s.Box(0, 0.0625, 26, 1, 0.6875, 35, green.Lighter(0.1));
        // A folded front page for a sign: lettering this small would not read on the slant.
        Face plate = s.Front(0.6875, 0, 1);
        plate.Rect(2, 27, 12, 7, Pal.Cream[5]);
        plate.Rect(3, 31, 10, 2, Pal.Black);
        plate.Rect(3, 28, 4, 2, Pal.Sky);
        plate.Rect(8, 29, 5, 1, Pal.Black);
        plate.Rect(8, 27, 4, 1, Pal.Black);
        s.Box(0.125, 0.625, 0, 0.875, 0.875, 8, Pal.Wood[3]);
        s.Quad(0.1875, 0.6875, 0.4375, 0.8125, 8, Pal.Whitewash[5]);
        s.Quad(0.5625, 0.6875, 0.8125, 0.8125, 8, Pal.Whitewash[3]);
    }

    public static void PicnicTable(Lot lot)
        => PicnicTable(lot, Pal.Red);

    public static void PicnicTable(Lot lot, Rgb cloth)
    {
        Scene s = lot.S;
        void Bench(double y)
        {
            s.Post(0.45, y + 0.1, 0, 5, Pal.Wood[1], 2);
            s.Post(1.55, y + 0.1, 0, 5, Pal.Wood[1], 2);
            s.Box(0.3125, y, 5, 1.6875, y + 0.25, 7, Pal.Wood[4]);
        }

        Bench(0.25);
        s.Line(0.5, 0.65, 0, 0.5, 1.0, 11, Pal.Wood[2]);
        s.Line(1.5, 0.65, 0, 1.5, 1.0, 11, Pal.Wood[2]);
        s.Line(0.5, 1.35, 0, 0.5, 1.0, 11, Pal.Wood[2]);
        s.Line(1.5, 1.35, 0, 1.5, 1.0, 11, Pal.Wood[2]);
        s.Box(0.25, 0.6875, 10, 1.75, 1.3125, 12, Pal.Wood[4]);
        s.Quad(0.625, 0.6875, 1.375, 1.3125, 12, hit => ((int)Math.Floor(hit.U + 800) % 5) < 2 ? cloth : Pal.Cream[5]);
        s.Box(0.9, 0.9, 12, 1.1, 1.1, 17, Pal.Sky);
        s.Box(1.45, 0.85, 12, 1.65, 1.05, 14, Pal.Orange);
        Bench(1.5);
    }

    public static void Rock(Lot lot)
    {
        (int x, int y) = Centre(lot.Before);
        Nature.Rock(lot.Before.Canvas, x, y + 1, 1.15, 112);
    }

    public static void RitualCircle(Lot lot)
    {
        lot.Outlined = false;
        Rgb dark = Rgb.Of(104, 22, 28) with { Tag = 1 };
        Rgb red = Rgb.Of(150, 34, 36) with { Tag = 1 };
        Rgb bright = Rgb.Of(184, 52, 46) with { Tag = 1 };
        Pt[] points = [.. Enumerable.Range(0, 5).Select(n =>
        {
            double a = (n * 2 * Math.PI / 5) + (Math.PI / 4);
            return new Pt(2 + (Math.Cos(a) * 1.55), 2 + (Math.Sin(a) * 1.55));
        })];

        static double Distance(double px, double py, Pt a, Pt b)
        {
            double dx = b.X - a.X;
            double dy = b.Y - a.Y;
            double t = Math.Clamp((((px - a.X) * dx) + ((py - a.Y) * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
            return Math.Sqrt(Math.Pow(px - a.X - (t * dx), 2) + Math.Pow(py - a.Y - (t * dy), 2));
        }

        lot.Floor.Quad(0, 0, 4, 4, 0, hit =>
        {
            double r = Math.Sqrt(Math.Pow(hit.Gx - 2, 2) + Math.Pow(hit.Gy - 2, 2));
            double worn = Dither.Hash01(hit.X, hit.Y, 113);
            if (Math.Abs(r - 1.82) < 0.07 || Math.Abs(r - 1.55) < 0.05)
            {
                return worn > 0.9 ? dark : red;
            }

            for (int n = 0; n < 5; n++)
            {
                if (Distance(hit.Gx, hit.Gy, points[n], points[(n + 2) % 5]) < 0.05)
                {
                    return worn > 0.85 ? dark : bright;
                }
            }

            // Runes between the two rings.
            if (r > 1.63 && r < 1.74)
            {
                int rune = (int)((Math.Atan2(hit.Gy - 2, hit.Gx - 2) + Math.PI) * 14);
                if (rune % 2 == 0 && worn > 0.35)
                {
                    return dark;
                }
            }

            if (r < 0.62 && r > 0.5)
            {
                return red;
            }

            return null;
        });

        // The eye at the heart, lying flat and drawn as the eye would be seen.
        Pt c = lot.Floor.P(2, 2, 0);
        if (Symbols.Current == "Eye")
        {
            Face.EyeOnGround(lot.Floor.Canvas, (int)c.X, (int)c.Y, 9, 4, bright);
        }
        else
        {
            Symbols.Flat((i, j) => lot.Floor.Canvas.Set((int)c.X + i, (int)c.Y - j, bright));
        }
        foreach (Pt p in points)
        {
            lot.S.Candle(p.X, p.Y, 0, 5);
        }
    }

    public static void Candles(Lot lot)
    {
        lot.Outlined = false;
        Scene s = lot.S;
        lot.Floor.Disc(0.5, 0.5, 0, 9, (x, y, r) => r < 0.7 || Dither.Threshold(x, y) > 0.6 ? Pal.Cream[2] : null);
        s.Candle(0.375, 0.25, 0, 7);
        s.Candle(0.25, 0.5625, 0, 4);
        s.Candle(0.6875, 0.375, 0, 5);
        s.Candle(0.5625, 0.5625, 0, 9);
        s.Candle(0.5, 0.8125, 0, 4);
        s.Candle(0.8125, 0.625, 0, 3);
    }

    public static void Barrel(Lot lot) => lot.S.Barrel(0.5, 0.5);

    public static void Crates(Lot lot)
        => Crates(lot, 0);

    public static void Crates(Lot lot, int arrangement)
    {
        Scene s = lot.S;
        if (arrangement == 1)
        {
            s.Crate(0.1, 0.1, 0, 0.5);
            s.Crate(0.1, 0.1, 7, 0.5, Pal.Wood[3]);
            s.Crate(0.55, 0.45, 0, 0.4, Pal.Wood[3]);
            return;
        }

        if (arrangement == 2)
        {
            s.Crate(0.05, 0.3, 0, 0.4);
            s.Crate(0.5, 0.3, 0, 0.4, Pal.Wood[3]);
            s.Crate(0.28, 0.35, 7, 0.4, Pal.Wood[3]);
            return;
        }

        s.Crate(0.0625, 0.125, 0, 0.4375);
        s.Crate(0.5, 0.125, 0, 0.4375, Pal.Wood[3]);
        s.Crate(0.25, 0.5, 0, 0.4375, Pal.Wood[3]);
        s.Crate(0.25, 0.1875, 7, 0.4375);
    }
}

enum RoofShape
{
    GableX,
    GableY,
    Hip,
}

enum Entry
{
    Porch,
    Hood,
    Awning,
}

/// <summary>What tells one house from another of the same kind. The door stands over the same column as in the first.</summary>
sealed record HouseLook(
    Material Wall,
    Rgb[] Roof,
    RoofShape Shape,
    int Rise,
    Rgb Door,
    Entry Entry,
    Shader Path,
    Action<Lot> Back,
    Action<Lot> Front)
{
    public Rgb Trim { get; init; } = Parts.Trim;

    public Rgb? Shutter { get; init; }

    public Rgb[]? Chimney { get; init; }

    public double ChimneyAt { get; init; } = 1.5;

    public Material? Foot { get; init; }

    public bool Boxes { get; init; }

    public bool FlatGarage { get; init; }
}

static partial class Homes
{
    private static readonly Rgb[] Rose = [Rgb.Of(112, 70, 70), Rgb.Of(142, 92, 90), Rgb.Of(170, 116, 110), Rgb.Of(196, 142, 134), Rgb.Of(214, 168, 158), Rgb.Of(230, 194, 182)];

    private static void Row(Face f, int from, int to, int v, int high, HouseLook look)
    {
        int span = to - from;
        if (span < 10)
        {
            return;
        }

        int count = span >= 40 ? 2 : 1;
        int slot = span / count;
        int pad = look.Shutter is null ? 6 : 12;
        int w = Math.Clamp(slot - pad, 6, 13);
        for (int n = 0; n < count; n++)
        {
            int u = from + (n * slot) + ((slot - w) / 2);
            f.Window(u, v, w, high, look.Trim, shutter: slot >= w + 10 ? look.Shutter : null);
            if (look.Boxes && v < 20)
            {
                f.FlowerBox(u, v - 4, w);
            }
        }
    }

    /// <summary>The body of a house: walls, windows, roof, chimney and the way in.</summary>
    private static void Body(Scene s, double x0, double y0, double x1, double y1, int h, double door, HouseLook look)
    {
        (Face front, Face side) = s.Block(x0, y0, x1, y1, 0, h, look.Wall);
        foreach (Face f in new[] { front, side })
        {
            if (look.Foot is Material foot)
            {
                f.Part(0, 0, f.Length, h > 36 ? 22 : 9, foot);
            }
            else
            {
                f.Rect(0, 0, f.Length, 3, Pal.Concrete[2]);
            }

            f.Rect(0, 3, 2, h - 3, look.Trim);
            f.Rect(f.Length - 2, 3, 2, h - 3, look.Trim);
            if (h > 36)
            {
                f.Rect(0, 23, f.Length, 2, look.Trim);
            }
        }

        int du = front.U(door);
        Row(front, 2, du - 7, 9, 11, look);
        Row(front, du + 7, front.Length - 2, 9, 11, look);
        Row(side, 4, side.Length - 4, 9, 11, look);
        if (h > 36)
        {
            Row(front, 3, front.Length / 2, 30, 11, look);
            Row(front, front.Length / 2, front.Length - 3, 30, 11, look);
            Row(side, 4, side.Length - 4, 30, 11, look);
        }

        front.Door(du, look.Door, look.Trim, 10, 18);

        Rgb[] brick = look.Chimney ?? Pal.Brick;
        double cx = x0 + look.ChimneyAt;
        switch (look.Shape)
        {
            case RoofShape.GableX:
                s.GableX(x0, y0, x1, y1, h, look.Rise, 0.3, look.Roof, look.Wall, () => s.Chimney(cx, y0 + 0.65, h + 6, h + look.Rise + 10, brick));
                s.SideFace(x1, y0, y1).Round((int)((y1 - y0) * 8), h + (look.Rise / 3) + 2, 3, d => d > 2 ? look.Trim : Pal.Window);
                break;
            case RoofShape.GableY:
                s.GableY(x0, y0, x1, y1, h, look.Rise, 0.25, look.Roof, look.Wall);
                s.Chimney(x1 - 1.0, y0 + 0.65, h + 8, h + look.Rise + 3, brick);
                s.Front(y1, x0, x1).Round((int)((x1 - x0) * 8), h + (look.Rise / 2), 4, d => d > 3 ? look.Trim : Pal.Window);
                break;
            default:
                s.Hip(x0, y0, x1, y1, h, look.Rise, 0.3, look.Roof);
                s.Chimney(cx + 1.0, y0 + 0.6, h + (look.Rise / 2), h + look.Rise + 7, brick);
                break;
        }

        switch (look.Entry)
        {
            case Entry.Porch:
                double a = Math.Max(x0, door - 1.375);
                double b = Math.Min(x1, door + 1.625);
                s.Porch(a, b, y1, [a + 0.0625, door - 0.5, door + 0.5, b - 0.0625], 27, look.Roof, look.Trim);
                s.Steps(door - 0.375, door + 0.375, y1 + 0.75, 1);
                break;
            case Entry.Hood:
                s.Hood(door - 0.625, door + 0.625, y1, 21, look.Roof);
                s.Steps(door - 0.375, door + 0.375, y1, 2);
                break;
            default:
                s.Awning(door - 0.6875, door + 0.6875, y1, 0.5, 25, 4, look.Roof[3], Pal.Cream[5], 3);
                s.Steps(door - 0.375, door + 0.375, y1, 2);
                break;
        }
    }

    private static Action<Lot> Detached(HouseLook look, double x0, double y0, double x1, double y1, int h, double door, double pathFrom) => lot =>
    {
        lot.Base(Paving.Lawn, true);
        lot.Patch(look.Path, door - 0.375, pathFrom, door + 0.375, lot.D);
        look.Back(lot);
        Body(lot.S, x0, y0, x1, y1, h, door, look);
        look.Front(lot);
    };

    private static Action<Lot> Garaged(HouseLook look) => lot =>
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Concrete, 0.625, 4.75, 3.125, 6.0);
        lot.Patch(look.Path, 4.125, 4.25, 4.875, 6.0);
        look.Back(lot);
        (Face garage, Face garageSide) = s.Block(0.5, 0.75, 3.25, 4.75, 0, 26, look.Wall);
        garage.Rect(0, 0, 2, 26, look.Trim);
        garage.Rect(garage.Length - 2, 0, 2, 26, look.Trim);
        garage.RollDoor(6, 0, 32, 20, look.Door.Lighter(0.35), lights: true);
        garageSide.Window(24, 10, 8, 9, look.Trim);
        if (look.FlatGarage)
        {
            s.FlatRoof(0.5, 0.75, 3.25, 4.75, 26, 0, look.Wall, look.Trim, Pal.Asphalt);
            s.Box(0.4375, 0.6875, 26, 3.3125, 4.8125, 29, look.Trim);
            s.Quad(0.625, 0.875, 3.125, 4.625, 29, Pal.Asphalt[2]);
        }
        else
        {
            s.GableY(0.5, 0.75, 3.25, 4.75, 26, 17, 0.2, look.Roof, look.Wall);
        }

        Body(s, 3.25, 0.75, 7.5, 4.25, 28, 4.5, look);
        look.Front(lot);
    };

    private static void Picketed(Lot lot, double door, double y, Rgb color, int height = 7)
    {
        lot.S.Fence(0.25, y, door - 0.5, y, color, height, 0.25, [3, height - 1]);
        lot.S.Fence(door + 0.5, y, lot.W - 0.1875, y, color, height, 0.25, [3, height - 1]);
    }

    public static Action<Lot> House1Variant(int n) => Detached(
        n switch
        {
            1 => new HouseLook(Mats.Brick(Pal.Brick), Pal.Slate, RoofShape.Hip, 24, Pal.Whitewash[3], Entry.Hood, Paving.Sidewalk,
                lot => lot.Pine(0.6, 0.7, 0.9, false),
                lot =>
                {
                    Hedge(lot.S, 0.25, 5.375, 2.75, 5.75, 8);
                    Hedge(lot.S, 4.25, 5.375, 6.75, 5.75, 8);
                    lot.Bush(1.2, 4.7, 0.7);
                    lot.Bush(5.7, 4.7, 0.7);
                    lot.S.Mailbox(2.8, 5.6, Pal.Red);
                }) { ChimneyAt = 0.8, Chimney = Pal.DimBrick },
            2 => new HouseLook(Mats.Stucco(Pal.Whitewash), Pal.Terracotta, RoofShape.GableY, 30, Pal.Teal, Entry.Awning, Paving.Pavers,
                lot => lot.Tree(6.3, 0.7, Nature.Autumn, 1.0, false),
                lot =>
                {
                    lot.Flowers(1.4, 4.8, 14);
                    lot.Flowers(2.4, 5.4, 9);
                    lot.Flowers(5.3, 4.9, 14);
                    lot.Bush(0.5, 4.2, 0.8);
                    lot.Bush(6.5, 4.4, 0.9);
                    YardArt.FlamingoAt(lot.S, 5.0, 5.5);
                    YardArt.FlamingoAt(lot.S, 5.8, 5.3);
                }) { Shutter = Pal.Teal.Darker(0.2), Trim = Pal.Wood[2] },
            _ => new HouseLook(Mats.Siding(Pal.Butter), Pal.Copper, RoofShape.GableX, 17, Pal.Wood[2], Entry.Porch, Paving.Gravel,
                lot =>
                {
                    lot.Tree(0.5, 0.6, Nature.Oak, 0.9, false);
                    lot.Pine(6.5, 0.6, 0.8, false);
                },
                lot =>
                {
                    Picketed(lot, 3.5, 5.8125, Pal.Wood[3], 8);
                    lot.S.Barrel(0.55, 4.6);
                    lot.S.Bench(5.2, 4.85, 0.9);
                    lot.Bush(1.6, 5.1, 0.8);
                    lot.S.Mailbox(2.75, 5.55, Pal.Green);
                }) { ChimneyAt = 3.9, Boxes = true },
        },
        0.75, 0.75, 6.25, 4.25, 28, 3.5, 4.25);

    public static Action<Lot> House2Variant(int n) => Detached(
        n switch
        {
            1 => new HouseLook(Mats.Siding(Pal.Whitewash), Pal.RedRoof, RoofShape.GableX, 24, Pal.Green, Entry.Porch, Paving.Pavers,
                lot => lot.Tree(0.4, 0.6, Nature.Oak, 0.9, false),
                lot =>
                {
                    Picketed(lot, 2.5, 5.8125, Pal.Iron[3]);
                    lot.Bush(0.7, 5.2, 0.8);
                    lot.Bush(4.9, 5.2, 0.9);
                    lot.S.Mailbox(3.4, 5.6, Pal.Iron[3]);
                }) { Shutter = Pal.Green.Darker(0.15), Trim = Pal.Wood[3] },
            2 => new HouseLook(Mats.Brick(Pal.TanBrick), Pal.Shingle, RoofShape.Hip, 24, Pal.Black.Lighter(0.1), Entry.Hood, Paving.Sidewalk,
                lot => lot.Pine(5.5, 0.6, 1.0, false),
                lot =>
                {
                    Hedge(lot.S, 5.25, 1.0, 5.625, 5.0, 10);
                    Hedge(lot.S, 0.375, 5.25, 1.75, 5.625, 9);
                    lot.Flowers(3.8, 5.2, 14);
                    lot.Bush(4.8, 5.35, 0.8);
                    lot.S.TrashCan(0.4, 4.7);
                }) { Chimney = Pal.DimBrick, ChimneyAt = 0.6 },
            _ => new HouseLook(Mats.Siding(Pal.BlueSiding), Pal.Copper, RoofShape.GableY, 24, Pal.Gold, Entry.Awning, Paving.Gravel,
                lot => lot.Bush(5.4, 1.0, 1.0, false),
                lot =>
                {
                    lot.Tree(5.3, 4.6, Nature.Birch, 0.8);
                    lot.Flowers(1.0, 5.2, 11);
                    lot.Flowers(4.0, 5.4, 11);
                    lot.Bush(0.5, 3.0, 0.8);
                    lot.S.Mailbox(1.7, 5.65, Pal.Gold);
                    lot.S.Bench(3.3, 5.0, 0.9);
                }) { Boxes = true },
        },
        0.75, 0.75, 5.0, 4.75, 46, 2.5, 4.75);

    public static Action<Lot> House3Variant(int n) => Detached(
        n switch
        {
            1 => new HouseLook(Mats.Siding(Pal.Sage), Pal.RedRoof, RoofShape.GableX, 18, Pal.Cream[3], Entry.Porch, Paving.Sidewalk,
                lot => lot.Tree(5.4, 0.5, Nature.Oak, 0.8, false),
                lot =>
                {
                    lot.Bush(0.6, 4.4, 0.9);
                    lot.Bush(4.8, 4.4, 0.8);
                    lot.Bush(5.5, 4.0, 0.7);
                    lot.S.Mailbox(3.4, 4.7, Pal.Red);
                }) { ChimneyAt = 3.2, Shutter = Pal.BarnRed[2] },
            2 => new HouseLook(Mats.Brick(Pal.Brick), Pal.Slate, RoofShape.GableY, 26, Pal.Green, Entry.Hood, Paving.Pavers,
                lot => lot.Pine(0.4, 0.5, 0.8, false),
                lot =>
                {
                    Hedge(lot.S, 0.25, 4.375, 1.75, 4.75, 8);
                    Hedge(lot.S, 3.25, 4.375, 5.5, 4.75, 8);
                    lot.Flowers(5.5, 3.9, 6);
                }) { Chimney = Pal.TanBrick },
            _ => new HouseLook(Mats.Siding(Pal.BlueSiding), Pal.Terracotta, RoofShape.Hip, 20, Pal.BarnRed[3], Entry.Awning, Paving.Concrete,
                lot => lot.Tree(0.4, 0.5, Nature.Autumn, 0.8, false),
                lot =>
                {
                    lot.Flowers(1.0, 4.4, 13);
                    lot.Flowers(4.0, 4.4, 10);
                    lot.S.Tyres(5.45, 4.2, 2);
                    lot.Weeds(5.2, 4.7);
                    lot.Weeds(0.4, 4.7);
                    lot.S.Mailbox(3.35, 4.65, Pal.Iron[3]);
                    lot.S.Fence(5.8125, 0.5, 5.8125, 3.5, Pal.Wood[3], 8, 0.25, [3, 7]);
                }) { ChimneyAt = 0.6 },
        },
        0.625, 0.5, 5.25, 3.75, 27, 2.5, 3.75);

    public static Action<Lot> House4Variant(int n) => Garaged(n switch
    {
        1 => new HouseLook(Mats.Siding(Pal.BlueSiding), Pal.Slate, RoofShape.Hip, 21, Pal.Whitewash[2], Entry.Hood, Paving.Pavers,
            lot => lot.Pine(7.4, 0.6, 0.9, false),
            lot =>
            {
                Hedge(lot.S, 5.25, 5.25, 7.5, 5.625, 8);
                lot.Bush(3.65, 4.65, 0.7);
                lot.Flowers(6.2, 4.7, 14);
                lot.S.Mailbox(3.55, 5.6, Pal.Blue);
            }) { Shutter = Pal.Slate[1] },
        2 => new HouseLook(Mats.Brick(Pal.Brick), Pal.Shingle, RoofShape.GableX, 20, Pal.Cream[3], Entry.Porch, Paving.Concrete,
            lot => lot.Tree(7.4, 0.6, Nature.Autumn, 0.9, false),
            lot =>
            {
                lot.S.Fence(5.25, 5.8125, 7.8125, 5.8125, Parts.Trim, 7, 0.25, [3, 6]);
                lot.Bush(6.6, 4.8, 0.8);
                lot.Bush(7.3, 4.8, 0.9);
                lot.S.Barrel(0.35, 5.2);
                lot.S.Mailbox(5.2, 5.5, Pal.BarnRed[3]);
            }) { ChimneyAt = 3.1, Chimney = Pal.DimBrick },
        _ => new HouseLook(Mats.Stucco(Rose), Pal.Terracotta, RoofShape.Hip, 17, Pal.Teal, Entry.Awning, Paving.Gravel,
            lot => lot.Tree(0.4, 0.5, Nature.Light, 0.8, false),
            lot =>
            {
                lot.Tree(7.1, 5.0, Nature.Birch, 0.75);
                lot.Flowers(5.6, 5.3, 12);
                lot.Bush(3.65, 4.65, 0.8);
                lot.Bush(5.7, 4.6, 0.7);
                lot.S.Crate(0.25, 5.0, 0, 0.4);
                lot.S.Mailbox(3.55, 5.6, Pal.Teal);
            }) { FlatGarage = true, Boxes = true },
    });

    public static void Mansion1(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 3.75, 6.0, 7.25, 7.5);
        lot.Patch(Paving.Pavers, 5.0, 7.5, 6.0, 9.0);
        lot.Pine(0.5, 0.7, 1.1, false);
        lot.Tree(11.2, 0.8, Nature.Autumn, 1.0, false);

        Material wall = Mats.Brick(Pal.Brick);
        const int h = 56;
        (Face front, Face side) = s.Block(1.0, 1.0, 9.25, 6.0, 0, h, wall);
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 6, Mats.Ashlar(Pal.Stone, 81));
            f.Rect(0, 29, f.Length, 3, Pal.Stone[4]);
            f.Rect(0, h - 4, f.Length, 4, Pal.Stone[4]);
        }

        foreach (int u in new[] { 8, 28, 48, 90, 112 })
        {
            front.Arch(u, 10, 9, 15, Pal.Stone[5]);
            front.Window(u, 36, 9, 13, Pal.Stone[5]);
        }

        front.Window(66, 36, 12, 13, Pal.Stone[5]);
        front.Door(front.U(5.5), Pal.Wood[2], Pal.Stone[5], 16, 22, twin: true, sill: 4);
        foreach (int u in new[] { 10, 36, 60 })
        {
            side.Window(u, 10, 10, 14, Pal.Stone[5]);
            side.Window(u, 36, 10, 13, Pal.Stone[5]);
        }

        s.Hip(1.0, 1.0, 9.25, 6.0, h, 30, 0.25, Pal.Copper);
        s.Chimney(2.4, 2.2, h + 18, h + 42);
        s.Chimney(6.8, 2.2, h + 18, h + 42);

        // The round turret at the east corner.
        Func<CylHit, Rgb?> round = hit => Dither.Pick(Pal.Brick, 3.0 - (hit.Sin * 1.6) - (((int)Math.Floor(hit.Z) % 3) == 0 ? 0.8 : 0), hit.X, hit.Y);
        s.Cylinder(9.75, 5.0, 24, 0, 78, round, null);
        foreach (int z in new[] { 10, 36, 58 })
        {
            foreach ((int dx, int dy) in new[] { (-13, 0), (3, 1), (15, -3) })
            {
                Pt p = s.P(9.75, 5.0, z);
                for (int i = 0; i < 6; i++)
                {
                    for (int j = -1; j < 13; j++)
                    {
                        s.Canvas.Set((int)p.X + dx + i - 3, (int)p.Y + 10 + dy - j, i is 0 or 5 || j is -1 or 12 or 6 ? Pal.Stone[5] : Pal.Window);
                    }
                }
            }
        }

        s.Cylinder(9.75, 5.0, 26, 75, 79, hit => Dither.Pick(Pal.Stone, 4.0 - (hit.Sin * 1.5), hit.X, hit.Y), null);
        s.Cone(9.75, 5.0, 28, 79, 40, Pal.Copper, 5);
        s.Post(9.75, 5.0, 116, 128, Pal.Gold, 1);

        s.Porch(3.75, 7.25, 6.0, [3.8125, 4.875, 6.125, 7.1875], 31, Pal.Copper, Pal.Stone[5]);
        s.Steps(5.0, 6.0, 6.75, 2, 2, Pal.Stone[4]);

        // An iron fence on a stone footing, and a rose garden.
        foreach (double x in new[] { 1.3, 2.6, 3.9, 7.3, 8.6, 9.9 })
        {
            lot.Bush(x, 6.7, 0.7);
        }

        lot.Flowers(2.0, 7.6, 14);
        lot.Flowers(3.7, 7.7, 12);
        lot.Flowers(7.5, 7.7, 12);
        lot.Flowers(9.4, 7.5, 14);
        lot.Tree(11.1, 7.4, Nature.Oak, 0.8);
        s.Fence(0.25, 8.625, 4.875, 8.625, Pal.Iron[2], 12, 0.1875, [3, 10]);
        s.Fence(6.125, 8.625, 11.75, 8.625, Pal.Iron[2], 12, 0.1875, [3, 10]);
        s.Box(4.625, 8.5, 0, 4.9375, 8.75, 17, Pal.Brick[3]);
        s.Box(6.0625, 8.5, 0, 6.375, 8.75, 17, Pal.Brick[3]);
    }

    public static void Mansion2(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Gravel, 3.0, 5.5, 8.0, 8.0);
        lot.Patch(Paving.Pavers, 5.0, 5.5, 6.0, 9.0);
        lot.Tree(0.5, 0.6, Nature.Light, 1.0, false);
        lot.Tree(11.3, 0.6, Nature.Oak, 0.9, false);

        Material wall = Mats.Ashlar(Pal.GreyStone, 82, 3.6, 11, 6);
        const int h = 50;
        Material trim = Mats.Plain(Pal.Whitewash[3]);

        (Face front, Face side) = s.Block(3.5, 1.0, 8.0, 5.5, 0, h, wall);
        front.Door(front.U(5.5), Pal.BarnRed[2], Pal.Whitewash[4], 16, 22, twin: true, sill: 4);
        front.Window(front.U(5.5) - 14, 34, 28, 13, Pal.Whitewash[4]);
        front.Window(6, 12, 8, 14, Pal.Whitewash[4]);
        front.Window(58, 12, 8, 14, Pal.Whitewash[4]);
        s.GableX(3.5, 1.0, 8.0, 5.5, h, 30, 0.1, Pal.BlackStone, wall, () =>
        {
            s.Chimney(4.2, 2.0, h + 12, h + 44, Pal.DimBrick);
            s.Chimney(6.8, 2.0, h + 12, h + 44, Pal.DimBrick);
        });

        // Two gabled wings stand forward of the middle.
        foreach (double x in new[] { 0.75, 8.0 })
        {
            (Face wing, Face wingSide) = s.Block(x, 1.5, x + 3.0, 6.75, 0, h, wall);
            wing.Arch(8, 9, 12, 17, Pal.Whitewash[4]);
            wing.Arch(28, 9, 12, 17, Pal.Whitewash[4]);
            wing.Window(9, 34, 10, 12, Pal.Whitewash[4]);
            wing.Window(29, 34, 10, 12, Pal.Whitewash[4]);
            foreach (int u in new[] { 10, 36, 62 })
            {
                wingSide.Window(u, 10, 10, 14, Pal.Whitewash[4]);
                wingSide.Window(u, 34, 10, 12, Pal.Whitewash[4]);
            }

            s.GableY(x, 1.5, x + 3.0, 6.75, h, 34, 0.15, Pal.BlackStone, wall);
            s.Front(6.75, x, x + 3.0).Round(24, h + 12, 5, d => d > 4 ? Pal.Whitewash[4] : Pal.Window);
        }

        s.Hood(4.75, 6.25, 5.5, 30, Pal.BlackStone);
        s.Steps(4.75, 6.25, 5.5, 3, 2, Pal.Stone[4]);

        // A pond to one side, a clipped garden to the other.
        lot.Floor.Disc(2.2, 7.8, 0, 17, (x, y, r) => r > 0.8 ? Pal.GreyStone[3] : Dither.Pick(Pal.Water, 2.3 + (Math.Sin(r * 11) * 0.8), x, y));
        Topiary(s, 4.4, 7.2);
        Topiary(s, 6.6, 7.2);
        Topiary(s, 8.0, 8.0);
        Topiary(s, 9.5, 8.0);
        Topiary(s, 11.0, 8.0);
        lot.Flowers(8.8, 7.4, 12);
        lot.Flowers(10.3, 7.4, 12);
        s.Lantern(4.7, 8.6, 18);
        s.Lantern(6.3, 8.6, 18);
        Hedge(s, 0.25, 8.5, 4.25, 8.875, 7);
        Hedge(s, 6.75, 8.5, 11.75, 8.875, 7);
    }

    private sealed record TrailerLook(Material Skin, Rgb Stripe, Rgb[] Roof, Rgb Awning, Rgb Door);

    private static void Caravan(Lot lot, TrailerLook look, double xa, double xb, int top)
    {
        Scene s = lot.S;
        const double y0 = 0.6;
        const double y1 = 2.7;
        const int floor = 6;
        s.Block(xa + 0.0625, y0, xb - 0.0625, y1 - 0.0625, 0, floor, Mats.Planks(Pal.Weathered, 83, 1.8));
        (Face front, Face side) = s.Block(xa, y0, xb, y1, floor, top, look.Skin);
        foreach (Face f in new[] { front, side })
        {
            f.Rect(0, floor, f.Length, 1, Pal.Iron[2]);
            f.Rect(0, floor + 4, f.Length, 4, look.Stripe);
            f.Rect(0, floor + 10, f.Length, 1, look.Stripe);
            f.Rect(0, top - 2, f.Length, 2, look.Roof[1]);
        }

        int door = front.U(2.5);
        front.Window(6, 17, 12, 8, Pal.Metal[3]);
        front.Window(door + 14, 17, 18, 8, Pal.Metal[3]);
        side.Window(10, 17, 12, 8, Pal.Metal[3]);
        front.Door(door, look.Door, Pal.Metal[2], 10, 17, sill: floor);
        s.Quad(xa, y0, xb, y1, top, hit => Dither.Pick(look.Roof, 3.2 - (((int)Math.Floor(hit.U + 800) % 14) == 0 ? 1.0 : 0), hit.X, hit.Y));
        s.Line(xa, y1, top, xb, y1, top, look.Roof[^1]);
        s.Line(xb, y0, top, xb, y1, top, look.Roof[^2]);
        s.Line(xb, 1.2, floor - 2, 5.9, 1.65, 2, Pal.Iron[2]);
        s.Line(xb, 2.1, floor - 2, 5.9, 1.65, 2, Pal.Iron[3]);
        s.Awning(2.0, 3.0, y1, 0.4375, 30, 3, look.Awning, Pal.Cream[5], 4);
        s.Steps(2.125, 2.875, y1, 2, 3, Pal.Wood[3]);
    }

    public static void Trailer1(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Gravel, 2.1, 2.7, 2.9, 4.0);
        lot.Weeds(0.3, 0.4, false);

        // A silver caravan with rounded ends.
        s.Capsule(0.5, 0.6, 1.65, 18, 11, Pal.Chrome[3]);
        Caravan(lot, new TrailerLook(Mats.Chrome(), Pal.Orange, Pal.Chrome, Pal.Orange, Pal.Chrome[4]), 0.625, 5.25, 30);
        s.Capsule(1.0, 4.9, 1.65, 31, 4, Pal.Chrome[4]);
        s.Dish(4.4, 1.2, 33, 5);

        s.Bench(3.7, 3.5, 0.9);
        YardArt.FlamingoAt(s, 1.2, 3.4);
        s.Mailbox(1.75, 3.75, Pal.Chrome[3]);
        lot.Flowers(0.6, 3.4, 8);
        lot.Flowers(5.2, 3.5, 8);
    }

    public static void Trailer2(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 2.1, 2.7, 2.9, 4.0);
        lot.Bush(5.8, 0.6, 0.9, false);

        Caravan(lot, new TrailerLook(Mats.Siding(Pal.Sage), Pal.Wood[2], Pal.RedRoof, Pal.Green, Pal.Wood[3]), 0.25, 5.5, 31);
        s.GableX(0.25, 0.6, 5.5, 2.7, 31, 9, 0.15, Pal.RedRoof, Mats.Siding(Pal.Sage));

        s.Box(0.3, 2.95, 0, 1.8, 3.3, 5, Pal.Wood[3]);
        lot.Flowers(0.7, 3.0, 7);
        lot.Flowers(1.4, 3.0, 7);
        s.Fence(0.2, 3.8125, 1.875, 3.8125, Parts.Trim, 7, 0.25, [3, 6]);
        s.Fence(3.125, 3.8125, 5.8125, 3.8125, Parts.Trim, 7, 0.25, [3, 6]);
        s.Barrel(5.6, 2.9);
        lot.Bush(4.0, 3.2, 0.8);
        s.Mailbox(3.3, 3.55, Pal.Green);
    }

    public static void Trailer3(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Dirt, true);
        lot.Patch(Paving.Gravel, 2.1, 2.7, 2.9, 4.0, true);
        lot.Weeds(0.3, 0.4, false);
        lot.Weeds(5.8, 0.5, false);

        Caravan(lot, new TrailerLook(Mats.Corrugated(Pal.Butter, 84, 3.0, Pal.Rust), Pal.BarnRed[2], Pal.Rust, Pal.Blue, Pal.Rust[2]), 0.25, 5.0, 28);

        // A blue tarp covers the leak, held by tyres.
        s.Quad(0.5, 0.7, 2.6, 2.6, 29, hit => Dither.Pick(Pal.BlueSiding, 2.6 + ((Dither.Hash01(hit.X / 3, hit.Y / 2, 85) - 0.5) * 2.0), hit.X, hit.Y));
        s.Drum(1.0, 1.3, 5.5, 29, 32, Rgb.Of(40, 36, 38), Rgb.Of(62, 56, 56));
        s.Drum(2.1, 2.0, 5.5, 29, 32, Rgb.Of(40, 36, 38), Rgb.Of(62, 56, 56));

        s.Tyres(5.45, 0.9, 4);
        s.Tyres(5.5, 2.4, 2);
        s.Crate(0.2, 3.0, 0, 0.55, Pal.Weathered[3]);
        s.Crate(0.85, 3.2, 0, 0.4);
        s.Barrel(3.6, 3.3, 0, Pal.Rust[3]);
        s.Cart(4.3, 3.45);
        s.TrashCan(5.3, 3.4);
        lot.Weeds(1.6, 3.7);
        lot.Weeds(5.0, 3.8);
        lot.Weeds(3.2, 2.95);
    }

    public static void CedarFlats(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        const int h = 66;
        Material wall = Mats.Brick(Pal.TanBrick, 85);
        Material foot = Mats.Stucco(Pal.Sage);
        (Face front, Face side) = s.Block(0.5, 0.5, 11.375, 6.875, 0, h + 5, wall);
        s.FlatRoof(0.5, 0.5, 11.375, 6.875, h, 5, wall, Pal.Sage[4], Pal.Gravel, () =>
        {
            s.StairHut(7.5, 0.9, h, wall, Pal.Asphalt);
            s.Skylight(1.5, 1.2, h, 1.5, 1.0);
            s.Skylight(3.75, 1.2, h, 1.5, 1.0);
            s.Dish(10.2, 2.0, h, 7);
            foreach (double x in new[] { 1.5, 3.0, 4.5 })
            {
                s.Box(x, 4.0, h, x + 1.0, 4.5, h + 4, Pal.Wood[3]);
                s.Drum(x + 0.3, 4.25, 5, h + 4, h + 7, Nature.Oak[1], Nature.Oak[2]);
                s.Drum(x + 0.75, 4.25, 4, h + 4, h + 8, Nature.Oak[2], Nature.Oak[3]);
            }

            s.AcUnit(8.5, 4.0, h);
        });
        foreach (Face f in new[] { front, side })
        {
            f.Part(0, 0, f.Length, 25, foot);
            f.Rect(0, 25, f.Length, 2, Pal.Whitewash[4]);
            f.Rect(0, h - 2, f.Length, 2, Pal.Sage[2]);
        }

        foreach (int u in new[] { 8, 36, 116, 148 })
        {
            front.Window(u, 7, 16, 13, Pal.Whitewash[4]);
        }

        foreach (int v in new[] { 31, 50 })
        {
            foreach (int u in new[] { 8, 36, 66, 90, 118, 148 })
            {
                front.Window(u, v, 12, 12, Pal.Whitewash[4]);
            }

            foreach (int u in new[] { 10, 38, 66, 84 })
            {
                side.Window(u, v, 11, 12, Pal.Whitewash[4], shutter: Pal.Sage[1]);
            }
        }

        side.Window(14, 7, 11, 12, Pal.Whitewash[4]);
        side.Window(68, 7, 11, 12, Pal.Whitewash[4]);

        // Balconies, each with its rail and a pot or two.
        foreach (int v in new[] { 28, 47 })
        {
            foreach (double x in new[] { 0.875, 2.625, 7.625, 9.5 })
            {
                s.Box(x, 6.875, v, x + 1.25, 7.25, v + 2, Pal.Concrete[4]);
                s.Line(x, 7.25, v + 8, x + 1.25, 7.25, v + 8, Pal.Iron[3]);
                for (double bar = x; bar <= x + 1.25; bar += 0.25)
                {
                    s.Line(bar, 7.25, v + 2, bar, 7.25, v + 8, Pal.Iron[2]);
                }

                s.Dot(x + 0.4, 7.1, v + 4, 0, 0, Nature.Oak[2]);
                s.Dot(x + 0.4, 7.1, v + 3, 0, 0, Pal.Terracotta[3]);
            }
        }

        front.Rect(66, 0, 29, 24, Pal.Whitewash[4]);
        front.Door(80, Pal.BarnRed[2], Pal.Wood[2], 18, 20, glass: true, twin: true);
        s.Awning(4.375, 6.625, 6.875, 0.5625, 33, 5, Pal.BarnRed[3], Pal.Cream[5]);
        s.Front(6.875, 0.5, 11.375).Sign(80, 35, "CEDAR FLATS", Pal.Sage[1], Pal.Cream[5], 1, Pal.Gold);
        s.Steps(5.0, 6.0, 6.875, 3);

        lot.S.Bench(2.0, 7.4, 1.0);
        lot.Tree(0.8, 7.5, Nature.Light, 0.65);
        lot.Tree(10.8, 7.5, Nature.Light, 0.65);
        lot.Bush(7.2, 7.4, 0.8);
        lot.Bush(8.2, 7.4, 0.8);
        s.Mailbox(4.4, 7.6, Pal.Blue);
    }
}

/// <summary>The advertising boards besides the pop drink.</summary>
static class AdArt
{
    public static void UsedCars(Lot lot)
    {
        Face panel = PropArt.BillboardFrame(lot, Rgb.Of(58, 104, 140));
        panel.Rect(2, 40, 56, 8, Pal.Yellow);
        panel.TextCentred(30, 46, "HONEST AL'S", Pal.Black);

        // A red saloon on a strip of road.
        panel.Rect(2, 18, 56, 5, Pal.Asphalt[2]);
        panel.Rect(5, 23, 28, 6, Pal.Red);
        panel.Fill(11, 29, 16, 6, (i, j) => i < j / 2 || i > 15 - j ? null : j < 5 && i is > 2 and < 13 && i != 8 ? Pal.Sky.Lighter(0.3) : Pal.Red);
        panel.Round(11, 23, 3, d => d > 1.5 ? Pal.Black : Pal.Chrome[4]);
        panel.Round(27, 23, 3, d => d > 1.5 ? Pal.Black : Pal.Chrome[4]);
        panel.Rect(32, 26, 1, 2, Pal.Yellow);
        panel.TextCentred(46, 37, "USED", Pal.White);
        panel.TextCentred(46, 31, "CARS", Pal.White);
        panel.TextCentred(46, 24, "DEAL", Pal.Yellow);
    }

    public static void Lawyer(Lot lot)
    {
        Face panel = PropArt.BillboardFrame(lot, Pal.Whitewash[5]);
        panel.Rect(2, 18, 17, 30, Pal.Green.Darker(0.25));

        // A grinning lawyer in a suit.
        panel.Rect(5, 18, 12, 11, Pal.Slate[1]);
        panel.Rect(10, 22, 2, 7, Pal.White);
        panel.Rect(10, 22, 2, 5, Pal.Red);
        panel.Rect(7, 30, 8, 9, Rgb.Of(214, 164, 128));
        panel.Rect(6, 38, 10, 3, Pal.Wood[1]);
        panel.Rect(6, 34, 1, 5, Pal.Wood[1]);
        panel.Set(9, 35, Pal.Black);
        panel.Set(12, 35, Pal.Black);
        panel.Rect(9, 32, 4, 1, Pal.White);
        panel.TextCentred(39, 46, "HURT?", Pal.Red, 2);
        panel.TextCentred(39, 33, "CALL DUKE", Pal.Black);
        panel.Rect(21, 20, 36, 8, Pal.Black);
        panel.TextCentred(39, 26, "555-0199", Pal.Yellow);
    }

    public static void Lake(Lot lot)
    {
        Face panel = PropArt.BillboardFrame(lot, Rgb.Of(236, 170, 130));
        panel.Rect(2, 36, 56, 12, Rgb.Of(246, 196, 140));
        panel.Round(42, 36, 6, _ => Pal.Yellow.Lighter(0.35));
        panel.Fill(2, 28, 56, 12, (i, j) => j < 5 + (int)(Math.Abs(((i + 6) % 26) - 13) * -0.5) + 4 ? Nature.Pine[2] : null);
        panel.Rect(2, 18, 56, 12, Pal.Water[2]);
        panel.Fill(2, 18, 56, 11, (i, j) => (j % 3 == 1) && ((i + (j * 5)) % 11) < 4 ? Pal.Water[4] : null);
        panel.Rect(36, 28, 13, 1, Pal.Yellow);

        // A sailing boat.
        panel.Rect(44, 22, 10, 2, Pal.Wood[1]);
        panel.Fill(45, 24, 8, 10, (i, j) => i <= 4 && i >= j / 2 ? Pal.White : null);
        panel.TextCentred(22, 46, "VISIT", Pal.Blood);
        panel.Rect(3, 19, 42, 14, Pal.Blue.Darker(0.4));
        panel.TextCentred(24, 31, "LAKE", Pal.Yellow);
        panel.TextCentred(24, 24, "MIRROR", Pal.White);
    }
}

/// <summary>Things for back yards, wild ground, streets and camps.</summary>
static class YardArt
{
    private static void Sprite(Canvas c, int cx, int foot, string[] rows, Func<char, Rgb> color)
    {
        for (int r = 0; r < rows.Length; r++)
        {
            for (int i = 0; i < rows[r].Length; i++)
            {
                if (rows[r][i] != '.')
                {
                    c.Set(cx - (rows[r].Length / 2) + i, foot - rows.Length + 1 + r, color(rows[r][i]));
                }
            }
        }
    }

    private static (int X, int Y) At(Scene s, double gx, double gy, double z = 0)
    {
        Pt p = s.P(gx, gy, z);
        return ((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
    }

    /// <summary>An upright oval wall with a top, such as a pool or a round planter.</summary>
    private static void Oval(Scene s, double cx, double cy, double a, double b, double z0, double z1, Rgb wall, Shader top)
    {
        const int n = 32;
        V3 Point(int i, double z) => new(cx + (a * Math.Cos(i * Math.Tau / n)), cy + (b * Math.Sin(i * Math.Tau / n)), z);
        Pt Screen(V3 v) => s.P(v.X, v.Y, v.Z);
        for (int i = 0; i < n; i++)
        {
            double mid = (i + 0.5) * Math.Tau / n;
            double nx = Math.Cos(mid) / a;
            double ny = Math.Sin(mid) / b;
            if (nx + ny <= 0)
            {
                continue;
            }

            double turn = (nx - ny) / Math.Sqrt((nx * nx) + (ny * ny));
            Rgb tone = turn < -0.5 ? wall.Lighter(0.2) : turn > 0.5 ? wall.Darker(0.3) : wall;
            Rgb shade = i % 4 == 0 ? tone.Darker(0.2) : tone;
            s.Canvas.FillPolygon([Screen(Point(i, z0)), Screen(Point(i + 1, z0)), Screen(Point(i + 1, z1)), Screen(Point(i, z1))], (_, _) => shade);
        }

        s.Slope([.. Enumerable.Range(0, n).Select(i => Point(i, z1))], z1, 0, 0, top);
    }

    public static void Shed(Lot lot)
        => Shed(lot, Pal.Wood);

    public static void Shed(Lot lot, Rgb[] paint)
    {
        Scene s = lot.S;
        Material wall = Mats.Planks(paint, 86, 3.2);
        (Face front, Face side) = s.Block(0.25, 0.25, 1.75, 1.625, 0, 20, wall);
        front.Door(front.U(0.875), Pal.Wood[1], Pal.Wood[4], 10, 16);
        front.Window(16, 9, 5, 5, Pal.Wood[4]);
        side.Window(7, 9, 7, 6, Pal.Wood[4]);
        s.GableY(0.25, 0.25, 1.75, 1.625, 20, 11, 0.15, Pal.Slate, wall);
    }

    public static void Pool(Lot lot)
    {
        Scene s = lot.S;
        Oval(s, 1.5, 1.0, 1.25, 0.88, 0, 8, Pal.Sky, _ => Pal.Whitewash[5]);
        s.Slope([.. Enumerable.Range(0, 32).Select(i => new V3(1.5 + (1.11 * Math.Cos(i * Math.Tau / 32)), 1.0 + (0.75 * Math.Sin(i * Math.Tau / 32)), 8))], 8, 0, 0, hit =>
            ((hit.X + (hit.Y * 3)) % 13) < 2 ? Rgb.Of(176, 220, 224) : Dither.Pick([Rgb.Of(70, 142, 176), Rgb.Of(92, 166, 194), Rgb.Of(116, 188, 208)], 1 + ((Dither.Hash01(hit.X / 4, hit.Y / 2, 87) - 0.5) * 1.6), hit.X, hit.Y));
        s.Line(1.9, 1.95, 0, 1.9, 1.85, 11, Pal.Metal[4]);
        s.Line(2.15, 1.9, 0, 2.15, 1.8, 11, Pal.Metal[4]);
        foreach (int z in new[] { 3, 6, 9 })
        {
            s.Line(1.9, 1.9, z, 2.15, 1.85, z, Pal.Metal[5]);
        }

        s.Drum(1.1, 0.85, 4, 8, 10, Pal.Pink, Pal.Pink.Lighter(0.3));
    }

    public static void VegetableBed(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.0625, 0.1875, 0, 1.9375, 0.8125, 4, Pal.Wood[3]);
        s.Quad(0.125, 0.25, 1.875, 0.75, 4, Paving.Soil);
        for (int n = 0; n < 6; n++)
        {
            double x = 0.3 + (n * 0.28);
            foreach (double y in new[] { 0.36, 0.64 })
            {
                (int px, int py) = At(s, x, y, 4);
                Rgb leaf = Nature.Light[1 + ((n / 2) % 3)];
                s.Canvas.Set(px, py - 1, leaf);
                s.Canvas.Set(px - 1, py - 2, leaf);
                s.Canvas.Set(px + 1, py - 2, leaf.Lighter(0.15));
                s.Canvas.Set(px, py - 3, n is 2 or 3 ? Pal.Red : n > 3 ? Pal.Orange : leaf.Lighter(0.25));
            }
        }
    }

    public static void Clothesline(Lot lot)
    {
        Scene s = lot.S;
        s.Post(0.15, 0.5, 0, 22, Pal.Weathered[3], 2);
        s.Line(0.15, 0.5, 20, 1.85, 0.5, 20, Pal.Whitewash[5]);
        Face cloth = s.Front(0.5, 0.15, 1.85);
        cloth.Rect(3, 10, 7, 10, Pal.Whitewash[4]);
        cloth.Rect(3, 10, 7, 1, Pal.Whitewash[2]);
        cloth.Rect(12, 13, 5, 7, Pal.Red);
        cloth.Rect(11, 17, 7, 3, Pal.Red);
        cloth.Rect(20, 9, 5, 11, Pal.Blue);
        cloth.Rect(22, 9, 1, 7, Pal.Blue.Darker(0.4));
        s.Post(1.85, 0.5, 0, 22, Pal.Weathered[4], 2);
    }

    private static void Chair(Scene s, double x, double y, Rgb color, bool backAlongX)
    {
        s.Post(x - 0.15, y + 0.15, 0, 5, Pal.Metal[2]);
        s.Post(x + 0.15, y - 0.15, 0, 5, Pal.Metal[2]);
        s.Post(x + 0.15, y + 0.15, 0, 5, Pal.Metal[3]);
        if (backAlongX)
        {
            s.Box(x - 0.18, y - 0.2, 5, x + 0.18, y - 0.12, 13, color);
            s.Box(x - 0.18, y - 0.18, 5, x + 0.18, y + 0.18, 6, color);
        }
        else
        {
            s.Box(x - 0.2, y - 0.18, 5, x - 0.12, y + 0.18, 13, color);
            s.Box(x - 0.18, y - 0.18, 5, x + 0.18, y + 0.18, 6, color);
        }
    }

    private static void Parasol(Scene s, double x, double y, int z, double rx, Rgb a, Rgb b)
    {
        s.Post(x, y, 0, z + 5, Pal.Metal[4]);
        Pt c = s.P(x, y, z);
        double rise = rx * 0.45;
        for (int py = (int)(c.Y - rise); py <= (int)(c.Y + (rx / 2)); py++)
        {
            for (int px = (int)(c.X - rx); px <= (int)(c.X + rx); px++)
            {
                double dx = (px + 0.5 - c.X) / rx;
                double dy = py + 0.5 - c.Y;
                if (Math.Abs(dx) > 1 || dy < -rise * (1 - Math.Abs(dx)) || dy > rx / 2 * Math.Sqrt(1 - (dx * dx)))
                {
                    continue;
                }

                double angle = Math.Atan2(dy + (rise * 0.8), px + 0.5 - c.X);
                Rgb color = ((int)Math.Floor((angle + 4) * 2.6) & 1) == 0 ? a : b;
                s.Canvas.Set(px, py, dx > 0.35 ? color.Darker(0.22) : color);
            }
        }

        s.Post(x, y, z + (int)rise - 1, z + (int)rise + 2, Pal.Metal[4]);
    }

    public static void PatioSet(Lot lot)
    {
        Scene s = lot.S;
        Chair(s, 0.45, 1.0, Pal.Wood[4], false);
        Chair(s, 1.0, 0.45, Pal.Wood[4], true);
        s.Post(1.0, 1.0, 0, 9, Pal.Metal[3], 2);
        s.Drum(1.0, 1.0, 11, 9, 11, Pal.Whitewash[3], Pal.Whitewash[5]);
        Parasol(s, 1.0, 1.0, 25, 20, Pal.Teal, Pal.Cream[5]);
        Chair(s, 1.55, 1.1, Pal.Wood[4], false);
        Chair(s, 1.05, 1.6, Pal.Wood[4], true);
    }

    public static void Grill(Lot lot)
        => Grill(lot, Pal.Red.Darker(0.15));

    public static void Grill(Lot lot, Rgb lid)
    {
        Scene s = lot.S;
        s.Line(0.35, 0.6, 0, 0.5, 0.5, 9, Pal.Metal[2]);
        s.Line(0.65, 0.4, 0, 0.5, 0.5, 9, Pal.Metal[2]);
        s.Line(0.65, 0.65, 0, 0.5, 0.5, 9, Pal.Metal[3]);
        s.Drum(0.5, 0.5, 7, 9, 13, Pal.Black.Lighter(0.1));
        s.Drum(0.5, 0.5, 6, 13, 15, lid);
        s.Drum(0.5, 0.5, 3.5, 15, 17, lid);
        s.Dot(0.5, 0.5, 18, 0, 0, Pal.Metal[4]);
    }

    public static void WoodPile(Lot lot)
    {
        Scene s = lot.S;
        for (int row = 0; row < 3; row++)
        {
            for (int n = 0; n < 4 - row; n++)
            {
                double x = 0.22 + (n * 0.19) + (row * 0.095);
                (int px, int py) = At(s, x, 0.7, 3 + (row * 4));
                s.Capsule(x - 0.02, x + 0.02, 0.45, 3 + (row * 4), 2, Pal.Wood[2]);
                s.Line(x, 0.2, 5 + (row * 4), x, 0.7, 5 + (row * 4), Pal.Wood[3]);
                Sprite(s.Canvas, px, py + 2, [".oo.", "oxxo", "oxxo", ".oo."], ch => ch == 'o' ? Pal.Wood[1] : Pal.Wood[5]);
            }
        }
    }

    public static void Doghouse(Lot lot)
        => Doghouse(lot, Pal.BarnRed);

    public static void Doghouse(Lot lot, Rgb[] paint)
    {
        Scene s = lot.S;
        Material wall = Mats.Planks(paint, 88, 3.2);
        (Face front, Face _) = s.Block(0.2, 0.2, 0.8, 0.8, 0, 10, wall);
        s.GableY(0.2, 0.2, 0.8, 0.8, 10, 7, 0.08, Pal.Shingle, wall);
        Face door = s.Front(0.8, 0.2, 0.8);
        door.Rect(2, 0, 6, 7, Pal.Black);
        door.Rect(3, 7, 4, 1, Pal.Black);
        s.Dot(0.8, 0.9, 0, 2, 0, Pal.Metal[4]);
        s.Dot(0.8, 0.9, 0, 3, 0, Pal.Metal[3]);
    }

    public static void Birdbath(Lot lot)
    {
        Scene s = lot.S;
        s.Drum(0.5, 0.5, 5, 0, 2, Pal.GreyStone[3]);
        s.Drum(0.5, 0.5, 2.5, 2, 11, Pal.GreyStone[4]);
        s.Drum(0.5, 0.5, 8, 11, 14, Pal.GreyStone[4], Pal.GreyStone[5]);
        s.Disc(0.5, 0.5, 14, 6, (_, _, _) => Pal.Water[3]);
        (int x, int y) = At(s, 0.5, 0.5, 14);
        Sprite(s.Canvas, x + 4, y - 1, [".bb.", "obbb", "..bd"], ch => ch == 'o' ? Pal.Orange : ch == 'd' ? Pal.Slate[1] : Pal.Blue);
    }

    public static void LawnChair(Lot lot)
        => LawnChair(lot, Pal.Yellow);

    public static void LawnChair(Lot lot, Rgb stripe)
    {
        Scene s = lot.S;
        s.Post(0.3, 0.7, 0, 5, Pal.Metal[3]);
        s.Post(0.7, 0.7, 0, 5, Pal.Metal[2]);
        s.Post(0.7, 0.35, 0, 5, Pal.Metal[2]);
        s.Slope([new V3(0.3, 0.15, 15), new V3(0.7, 0.15, 15), new V3(0.7, 0.4, 5), new V3(0.3, 0.4, 5)], 5 + (40 * 0.4), 0, -40, hit => ((hit.X / 2) & 1) == 0 ? stripe : Pal.White);
        s.Quad(0.3, 0.4, 0.7, 0.75, 5, hit => ((hit.X / 2) & 1) == 0 ? stripe : Pal.White);
        s.Line(0.3, 0.75, 5, 0.7, 0.75, 5, Pal.Metal[4]);
        s.Line(0.7, 0.4, 9, 0.7, 0.75, 9, Pal.Metal[4]);
    }

    private static void HedgeRun(Lot lot, bool alongX)
    {
        lot.Outlined = false;
        double x0 = alongX ? 0 : 0.3125;
        double x1 = alongX ? 1 : 0.6875;
        double y0 = alongX ? 0.3125 : 0;
        double y1 = alongX ? 0.6875 : 1;
        Scene s = lot.S;
        Material leaves = (shade, u, v, x, y) => Dither.Pick(Nature.Pine, 2.2 + shade + ((Dither.Hash01(x, y, 71) - 0.5) * 1.8), x, y);
        s.Block(x0, y0, x1, y1, 0, 10, leaves);
        s.Quad(x0, y0, x1, y1, 10, hit => Dither.Pick(Nature.Oak, 2.1 + ((Dither.Hash01(hit.X, hit.Y, 72) - 0.5) * 1.8), hit.X, hit.Y));
    }

    public static void HedgeX(Lot lot) => HedgeRun(lot, true);

    public static void HedgeY(Lot lot) => HedgeRun(lot, false);

    public static void Planter(Lot lot)
        => Planter(lot, Pal.Terracotta[3]);

    public static void Planter(Lot lot, Rgb pot)
    {
        Scene s = lot.S;
        s.Box(0.2, 0.2, 0, 0.8, 0.8, 7, pot);
        s.Quad(0.25, 0.25, 0.75, 0.75, 7, Paving.Soil);
        (int x, int y) = At(s, 0.5, 0.5, 7);
        Nature.Bush(lot.Before.Canvas, x, y - 1, 120, 0.75, Nature.Light);
    }

    private static void Bed(Lot lot, Rgb petal, int seed)
    {
        lot.Outlined = false;
        (int cx, int cy) = At(lot.Before, 0.5, 0.5);
        for (int n = 0; n < 22; n++)
        {
            int dx = (int)(Dither.Hash(n, seed, 1) % 21) - 10;
            int room = Math.Max(1, (11 - Math.Abs(dx)) / 2);
            int dy = (int)(Dither.Hash(n, seed, 2) % (uint)((room * 2) + 1)) - room;
            int x = cx + dx;
            int y = cy + dy;
            lot.Before.Canvas.Set(x, y, Nature.Oak[1]);
            lot.Before.Canvas.Set(x + 1, y, Nature.Oak[2]);
            lot.Before.Canvas.Set(x, y - 1, Nature.Oak[2]);
            lot.Before.Canvas.Set(x, y - 2, petal);
            lot.Before.Canvas.Set(x + 1, y - 2, petal.Darker(0.18));
            lot.Before.Canvas.Set(x, y - 3, petal.Lighter(0.28));
        }
    }

    public static void FlowersRed(Lot lot) => Bed(lot, Rgb.Of(204, 62, 56), 121);

    public static void FlowersBlue(Lot lot) => Bed(lot, Rgb.Of(96, 120, 200), 122);

    public static void BushRound(Lot lot)
    {
        (int x, int y) = At(lot.Before, 0.5, 0.5);
        Nature.Blobs(lot.Before.Canvas, x, y + 2, [(0, 8, 8, 8)], Nature.Light, 123);
        foreach ((int dx, int up) in new[] { (-4, 9), (2, 12), (4, 6), (-1, 5), (-2, 13) })
        {
            lot.Before.Canvas.Set(x + dx, y + 2 - up, Pal.Pink);
        }
    }

    public static void FlamingoAt(Scene s, double x, double y)
    {
        (int px, int py) = At(s, x, y);
        Sprite(
            s.Canvas,
            px,
            py,
            [".pp......", "kpp......", "..p......", "..p......", "..pp.....", "...ppppp.", "..ppPPPpp", "...pppppp", "....pp...", "....l....", "....l....", "....ll...", "....l....", "....l...."],
            ch => ch switch { 'p' => Pal.Pink, 'P' => Pal.Pink.Darker(0.2), 'k' => Pal.Black, _ => Pal.Iron[3] });
    }

    public static void Flamingo(Lot lot) => FlamingoAt(lot.S, 0.5, 0.5);

    public static void PropaneTank(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.2, 0.35, 0, 0.3, 0.65, 3, Pal.Concrete[2]);
        s.Box(0.7, 0.35, 0, 0.8, 0.65, 3, Pal.Concrete[2]);
        s.Capsule(0.2, 0.8, 0.5, 8, 5, Pal.Whitewash[3]);
        s.Post(0.5, 0.5, 12, 15, Pal.Metal[2], 2);
    }

    public static void TreeMaple(Lot lot)
    {
        Rgb[] maple = [Rgb.Hex(0x5E2424), Rgb.Hex(0x8C3428), Rgb.Hex(0xB84C2E), Rgb.Hex(0xDA7638)];
        (int x, int y) = At(lot.Before, 0.5, 0.5);
        Nature.Broadleaf(lot.Before.Canvas, x, y + 1, maple, 124, 1.05);
    }

    public static void TreeSapling(Lot lot)
    {
        (int x, int y) = At(lot.Before, 0.5, 0.5);
        Nature.Broadleaf(lot.Before.Canvas, x, y + 1, Nature.Light, 125, 0.55);
        lot.Before.Canvas.Line(new Pt(x + 4, y + 1), new Pt(x + 4, y - 10), Pal.Wood[4]);
    }

    public static void Stump(Lot lot)
    {
        Scene s = lot.S;
        s.Cylinder(0.5, 0.5, 7, 0, 7, h => Dither.Pick(Pal.Wood, 2.0 - (h.Sin * 1.4) - (((int)Math.Floor(h.Arc + 40) % 4) == 0 ? 0.9 : 0), h.X, h.Y), null);
        s.Disc(0.5, 0.5, 7, 7, (_, _, r) => r > 0.82 ? Pal.Wood[2] : r is > 0.45 and < 0.62 or < 0.18 ? Pal.Wood[3] : Pal.Wood[5]);
        s.Dot(0.5, 0.5, 1, -8, 1, Pal.Wood[2]);
        s.Dot(0.5, 0.5, 1, 7, 1, Pal.Wood[1]);
    }

    public static void Log(Lot lot)
    {
        Scene s = lot.S;
        s.Capsule(0.3, 1.7, 0.5, 5, 5, Pal.Wood[2]);
        s.Line(0.4, 0.5, 8, 1.5, 0.5, 8, Pal.Wood[1]);
        s.Line(0.9, 0.5, 9, 1.1, 0.3, 15, Pal.Wood[2]);
        (int x, int y) = At(s, 1.72, 0.5, 5);
        Sprite(s.Canvas, x, y + 5, ["..ooo..", ".oxxxo.", "oxxxxxo", "oxxoxxo", "oxxxxxo", "oxxxxxo", ".oxxxo.", "..ooo.."], ch => ch == 'o' ? Pal.Wood[1] : Pal.Wood[5]);
        Nature.Weeds(lot.Before.Canvas, x - 22, y + 2, 126);
    }

    private static void Blades(Lot lot, int count, int tall, bool heads, int seed)
    {
        lot.Outlined = false;
        (int cx, int cy) = At(lot.Before, 0.5, 0.5);
        for (int n = 0; n < count; n++)
        {
            int dx = (int)(Dither.Hash(n, seed, 1) % 21) - 10;
            int room = Math.Max(1, (11 - Math.Abs(dx)) / 2);
            int foot = cy - room + (n * room * 2 / count);
            int high = (tall / 2) + (int)(Dither.Hash(n, seed, 3) % (uint)(tall / 2));
            int lean = (int)(Dither.Hash(n, seed, 4) % 3) - 1;
            for (int up = 0; up < high; up++)
            {
                Rgb color = up > high - 3 ? Nature.Dry[3] : Nature.Light[1 + (n % 2)];
                lot.Before.Canvas.Set(cx + dx + (up > high * 2 / 3 ? lean : 0), foot - up, color);
            }

            if (heads && n % 4 == 0)
            {
                for (int up = high - 1; up < high + 4; up++)
                {
                    lot.Before.Canvas.Set(cx + dx + lean, foot - up, Pal.Wood[2]);
                }
            }
        }
    }

    public static void TallGrass(Lot lot) => Blades(lot, 28, 12, false, 127);

    public static void Reeds(Lot lot) => Blades(lot, 20, 22, true, 128);

    private static Rgb Carved(char ch) => ch switch { '#' => Pal.GreyStone[4], 'l' => Pal.GreyStone[5], 'd' => Pal.GreyStone[2], _ => Pal.GreyStone[3] };

    public static void Statue(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.35, 0.35, 0, 1.65, 1.65, 4, Pal.GreyStone[2]);
        s.Box(0.6, 0.6, 4, 1.4, 1.4, 18, Pal.GreyStone[3]);
        s.Box(0.52, 0.52, 18, 1.48, 1.48, 21, Pal.GreyStone[4]);
        s.Front(1.4, 0.6, 1.4).Rect(3, 8, 7, 5, Pal.Brass);
        (int x, int y) = At(s, 1.0, 1.0, 21);
        Sprite(
            s.Canvas,
            x,
            y,
            [
                "..........ld", "....lll...#d", "...llll#..#d", "...ll###..#d", "....###...#d", ".....#...##d", "..ll###d##d.", ".lll####dd..", ".l#l###d....", ".l#l###d....",
                ".l#.###d....", ".ll.###d....", "...l####d...", "...ll###d...", "...ll###d...", "..lll#d##...", "..ll#d.##d..", "..ll#d.##d..", "..l##d.##d..", "..l#d..#dd..", "..l#d..#d...", "..###..###..",
            ],
            Carved);
    }

    public static void Obelisk(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.2, 0.2, 0, 0.8, 0.8, 5, Pal.GreyStone[2]);
        s.Box(0.35, 0.35, 5, 0.65, 0.65, 33, Pal.GreyStone[4]);
        s.Pyramid(0.35, 0.35, 0.65, 0.65, 33, 8, Pal.GreyStone);
        Face f = s.Front(0.65, 0.35, 0.65);
        f.Rect(1, 22, 2, 1, Pal.GreyStone[1]);
        f.Rect(1, 19, 2, 1, Pal.GreyStone[1]);
        f.Rect(1, 16, 2, 1, Pal.GreyStone[1]);
    }

    public static void AngelStatue(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.2, 0.2, 0, 0.8, 0.8, 4, Pal.GreyStone[2]);
        s.Box(0.3, 0.3, 4, 0.7, 0.7, 10, Pal.GreyStone[3]);
        (int x, int y) = At(s, 0.5, 0.5, 10);
        Sprite(
            s.Canvas,
            x,
            y,
            [
                "......lll......", "ll...lllll...dd", "lll..ll###..ddd", "llll..###..dddd", "lllll..#..ddddd", "llll.l###d.dddd", ".llll#####dddd.", ".lll.#l#d#.ddd.",
                "..ll.##l##.dd..", "..l..l###d..d..", ".....l###d.....", ".....l###d.....", "....ll###dd....", "....ll#d#dd....", "...lll#d##dd...", "...lll#d##dd...",
            ],
            Carved);
    }

    public static void Crypt(Lot lot)
    {
        Scene s = lot.S;
        Material wall = Mats.Ashlar(Pal.GreyStone, 129);
        s.Box(0.15, 0.15, 0, 2.85, 1.85, 3, Pal.GreyStone[2]);
        (Face front, Face side) = s.Block(0.35, 0.3, 2.65, 1.6, 3, 24, wall);
        front.Arch(front.U(1.5) - 6, 3, 12, 17, Pal.GreyStone[5], Pal.Black, mullion: false);
        side.Arch(8, 10, 5, 9, Pal.GreyStone[5]);
        s.GableY(0.35, 0.3, 2.65, 1.6, 24, 13, 0.1, Pal.Slate, wall);
        s.Cross(1.5, 1.6, 37, Pal.GreyStone[5], 9);
        foreach (double x in new[] { 0.55, 1.0, 2.0, 2.45 })
        {
            s.Drum(x, 1.72, 2.6, 3, 21, Pal.GreyStone[4]);
        }
    }

    public static void ParkingMeter(Lot lot)
        => ParkingMeter(lot, Pal.Red);

    public static void ParkingMeter(Lot lot, Rgb flag)
    {
        Scene s = lot.S;
        s.Post(0.5, 0.5, 0, 13, Pal.Metal[2], 2);
        s.Drum(0.5, 0.5, 3.5, 12, 18, Pal.Iron[3]);
        s.Drum(0.5, 0.5, 2.5, 18, 20, Pal.Metal[3]);
        (int x, int y) = At(s, 0.5, 0.5, 15);
        Sprite(s.Canvas, x, y + 1, ["www", "wrw"], ch => ch == 'r' ? flag : Pal.Whitewash[5]);
    }

    public static void BusShelter(Lot lot)
        => BusShelter(lot, Pal.Teal, Pal.Orange);

    public static void BusShelter(Lot lot, Rgb roof, Rgb poster)
    {
        Scene s = lot.S;
        foreach (double x in new[] { 0.2, 1.5, 2.8 })
        {
            s.Post(x, 0.2, 0, 26, Pal.Iron[3], 2);
        }

        Face back = s.Front(0.2, 0.2, 2.8);
        back.Fill(0, 6, back.Length, 17, (i, j) => i % 10 == 0 || j is 0 or 16 ? Pal.Iron[3] : (i + j) % 9 == 0 ? Pal.Sky.Lighter(0.35) : (j % 2 == 0 ? Pal.Reflect : null));
        back.Rect(24, 9, 13, 12, Pal.Cream[5]);
        back.Rect(26, 11, 9, 5, poster);
        back.Rect(26, 18, 9, 1, Pal.Black);
        s.Bench(0.5, 0.45, 1.8);
        s.Post(0.2, 0.85, 0, 26, Pal.Iron[3], 2);
        s.Post(2.8, 0.85, 0, 26, Pal.Iron[3], 2);
        s.Box(0.08, 0.08, 26, 2.92, 0.95, 29, roof);
    }

    public static void PhoneBooth(Lot lot, Rgb red)
    {
        Scene s = lot.S;
        (Face front, Face side) = s.Block(0.28, 0.28, 0.72, 0.72, 0, 30, Mats.Plain(red));
        foreach (Face f in new[] { front, side })
        {
            f.Rect(1, 4, f.Length - 2, 20, Pal.Window);
            f.Rect(f.Length / 2, 4, 1, 20, red);
            f.Rect(1, 11, f.Length - 2, 1, red);
            f.Rect(1, 17, f.Length - 2, 1, red);
            f.Rect(1, 26, f.Length - 2, 2, Pal.Glow);
        }

        s.Box(0.25, 0.25, 30, 0.75, 0.75, 33, red);
    }

    public static void CafeTable(Lot lot, Rgb cover)
    {
        Scene s = lot.S;
        Chair(s, 0.22, 0.5, Pal.Iron[3], false);
        s.Post(0.55, 0.55, 0, 9, Pal.Metal[3], 2);
        s.Drum(0.55, 0.55, 6, 9, 11, Pal.Whitewash[3], Pal.Whitewash[5]);
        s.Drum(0.45, 0.55, 1.5, 11, 14, cover);
        Parasol(s, 0.55, 0.55, 24, 12, cover, Pal.Cream[5]);
    }

    public static void VendingMachine(Lot lot, Rgb body, Rgb band)
    {
        Scene s = lot.S;
        (Face front, Face side) = s.Block(0.15, 0.25, 0.85, 0.7, 0, 27, Mats.Plain(body));
        front.Rect(1, 8, 7, 15, Pal.Glow);
        for (int v = 10; v < 22; v += 4)
        {
            for (int u = 2; u < 7; u += 2)
            {
                front.Rect(u, v, 1, 3, u == 2 ? Pal.Red : u == 4 ? Pal.Green : Pal.Orange);
            }
        }

        front.Rect(9, 12, 1, 6, Pal.Chrome[4]);
        front.Rect(2, 3, 6, 3, Pal.Black);
        front.Rect(1, 24, 9, 2, band);
        side.Rect(1, 4, 5, 18, body.Darker(0.15));
        s.Quad(0.15, 0.25, 0.85, 0.7, 27, body.Lighter(0.2));
    }

    public static void Bollard(Lot lot)
        => Bollard(lot, Pal.Yellow);

    public static void Bollard(Lot lot, Rgb band)
    {
        Scene s = lot.S;
        s.Drum(0.5, 0.5, 3, 0, 11, Pal.Iron[2]);
        s.Drum(0.5, 0.5, 3, 7, 9, band);
        s.Drum(0.5, 0.5, 2, 11, 13, Pal.Iron[3]);
    }

    public static void BikeRack(Lot lot)
        => BikeRack(lot, Pal.Red);

    public static void BikeRack(Lot lot, Rgb frame)
    {
        Scene s = lot.S;
        foreach (double end in new[] { 0.2, 0.8 })
        {
            s.Post(0.5, end, 0, 8, Pal.Metal[3]);
        }

        s.Line(0.5, 0.2, 8, 0.5, 0.8, 8, Pal.Metal[4]);
        s.Line(0.5, 0.2, 4, 0.5, 0.8, 4, Pal.Metal[2]);

        // One bicycle stands in it.
        (int x, int y) = At(s, 0.5, 0.55);
        foreach (int hub in new[] { x - 7, x + 7 })
        {
            for (int i = -5; i <= 5; i++)
            {
                for (int j = -5; j <= 5; j++)
                {
                    double r = Math.Sqrt((i * i) + (j * j));
                    if (r is > 3.8 and <= 5.3)
                    {
                        s.Canvas.Set(hub + i, y - 3 + j, Pal.Black);
                    }
                }
            }

            s.Canvas.Set(hub, y - 3, Pal.Chrome[4]);
        }

        Pt rear = new(x - 7, y - 3);
        Pt pedal = new(x - 1, y - 3);
        Pt seat = new(x - 3, y - 11);
        Pt head = new(x + 4, y - 10);
        foreach ((Pt from, Pt to) in new[] { (rear, pedal), (rear, seat), (pedal, seat), (seat, head), (pedal, head), (head, new Pt(x + 7, y - 3)), (head, new Pt(x + 3, y - 13)) })
        {
            s.Canvas.Line(from, to, frame);
        }

        s.Canvas.Line(new Pt(x - 5, y - 12), new Pt(x - 2, y - 12), Pal.Black);
        s.Canvas.Line(new Pt(x + 2, y - 13), new Pt(x + 5, y - 13), Pal.Black);
    }

    public static void StopSign(Lot lot)
    {
        Scene s = lot.S;
        s.Post(0.5, 0.5, 0, 22, Pal.Metal[3], 2);
        (int x, int y) = At(s, 0.5, 0.5, 20);
        for (int j = -7; j <= 7; j++)
        {
            for (int i = -9; i <= 9; i++)
            {
                if (Math.Abs(i) + Math.Abs(j) <= 12)
                {
                    bool rim = Math.Abs(i) == 9 || Math.Abs(j) == 7 || Math.Abs(i) + Math.Abs(j) == 12;
                    s.Canvas.Set(x + i, y - 7 + j, rim ? Pal.White : Pal.Red);
                }
            }
        }

        Font.Each("STOP", 1, (_, i, j) => s.Canvas.Set(x - 7 + i, y - 9 + j, Pal.White));
    }

    public static void TrafficCone(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.32, 0.32, 0, 0.68, 0.68, 2, Pal.Orange.Darker(0.2));
        (int x, int y) = At(s, 0.5, 0.5, 2);
        Sprite(s.Canvas, x, y + 1, ["....od....", "....od....", "...oodd...", "...wwww...", "...wwww...", "..oooodd..", "..oooodd..", "..wwwwww..", ".oooooodd.", ".oooooodd."], ch => ch switch { 'o' => Pal.Orange.Lighter(0.08), 'd' => Pal.Orange.Darker(0.25), _ => Pal.White });
    }

    public static void StreetPlanter(Lot lot) => StreetPlanterWith(lot, Pal.Yellow, 130);

    public static void StreetPlanter2(Lot lot) => StreetPlanterWith(lot, Pal.Pink, 177);

    public static void StreetPlanter3(Lot lot) => StreetPlanterWith(lot, Pal.White, 241);

    private static void StreetPlanterWith(Lot lot, Rgb bloom, int seed)
    {
        Scene s = lot.S;
        s.Drum(0.5, 0.5, 9, 0, 8, Pal.Concrete[3], Pal.Soil[2]);
        (int x, int y) = At(s, 0.5, 0.5, 8);
        Nature.Bush(lot.Before.Canvas, x, y - 1, seed, 0.85);
        foreach ((int dx, int dy) in new[] { (-5, -3), (-1, -8), (4, -5), (2, -1) })
        {
            lot.Before.Canvas.Set(x + dx, y + dy, bloom);
        }
    }

    public static void Atm(Lot lot)
    {
        Scene s = lot.S;
        (Face front, Face side) = s.Block(0.2, 0.3, 0.8, 0.65, 0, 25, Mats.Plain(Pal.Metal[3]));
        front.Rect(1, 20, 8, 4, Pal.Green);
        front.TextCentred(5, 24, "$", Pal.White);
        front.Rect(2, 12, 6, 6, Pal.Glow);
        front.Rect(2, 8, 4, 3, Pal.Iron[1]);
        front.Rect(7, 8, 1, 3, Pal.Black);
        side.Rect(1, 20, 4, 4, Pal.Green);
        s.Quad(0.2, 0.3, 0.8, 0.65, 25, Pal.Metal[5]);
    }

    public static void SandwichBoard(Lot lot)
        => SandwichBoard(lot, Pal.Whitewash[4]);

    public static void SandwichBoard(Lot lot, Rgb chalk)
    {
        Scene s = lot.S;
        s.Line(0.2, 0.35, 0, 0.2, 0.55, 15, Pal.Wood[2]);
        s.Line(0.8, 0.35, 0, 0.8, 0.55, 15, Pal.Wood[2]);
        s.Slope([new V3(0.2, 0.5, 15), new V3(0.8, 0.5, 15), new V3(0.8, 0.72, 1), new V3(0.2, 0.72, 1)], 15 + (14 / 0.22 * 0.5), 0, -14 / 0.22, hit =>
            hit.Z > 13.5 || hit.Z < 3 || hit.Gx < 0.27 || hit.Gx > 0.73 ? Pal.Wood[4] : ((int)hit.Z % 3 == 0 && Dither.Hash01(hit.X, hit.Y, 131) > 0.4) ? chalk : Pal.Black);
    }

    public static void Pallets(Lot lot)
    {
        Scene s = lot.S;
        for (int n = 0; n < 4; n++)
        {
            s.Pallet(0.05 + (n % 2 * 0.04), 0.15, n * 4);
        }
    }

    public static void Pipes(Lot lot)
    {
        Scene s = lot.S;
        foreach ((double y, int z) in new[] { (0.25, 5), (0.55, 5), (0.82, 5), (0.4, 13), (0.69, 13) })
        {
            s.Capsule(0.25, 1.7, y, z, 4, Pal.Concrete[3]);
            (int x, int py) = At(s, 1.72, y, z);
            Sprite(s.Canvas, x, py + 4, ["..ooo..", ".ooooo.", "ookkkoo", "ookkkoo", "ookkkoo", ".ooooo.", "..ooo.."], ch => ch == 'o' ? Pal.Concrete[4] : Pal.Black);
        }
    }

    public static void Container(Lot lot)
    {
        Scene s = lot.S;
        Rgb[] paint = [Rgb.Of(60, 34, 32), Rgb.Of(94, 46, 38), Rgb.Of(128, 62, 44), Rgb.Of(156, 80, 52), Rgb.Of(178, 102, 66), Rgb.Of(196, 128, 88)];
        (Face front, Face side) = s.Block(0.15, 0.35, 2.85, 1.65, 0, 27, Mats.Corrugated(paint, 132, 3.2, Pal.Rust));
        front.Rect(0, 0, front.Length, 2, paint[0]);
        front.Rect(0, 25, front.Length, 2, paint[4]);
        front.TextCentred(22, 19, "ACME", Pal.Whitewash[4]);
        side.Rect(1, 2, side.Length - 2, 23, paint[2]);
        foreach (int u in new[] { 5, 9, 12, 16 })
        {
            side.Rect(u, 2, 1, 23, Pal.Metal[3]);
        }

        side.Rect(side.Length / 2, 2, 1, 23, paint[0]);
        s.Quad(0.15, 0.35, 2.85, 1.65, 27, hit => Dither.Pick(paint, 4.0 - (((int)Math.Floor(hit.U + 800) % 4) == 0 ? 1.0 : 0), hit.X, hit.Y));
    }

    public static void StorageTank(Lot lot)
    {
        Scene s = lot.S;
        s.Drum(1, 1, 20, 0, 3, Pal.Concrete[2]);
        s.Cylinder(1, 1, 18, 3, 38, h => Dither.Pick(Pal.Metal, 3.4 - (h.Sin * 1.9) - (((int)h.Z % 12) == 0 ? 0.9 : 0), h.X, h.Y), h => Dither.Pick(Pal.Metal, 4.4, h.X, h.Y));
        s.Disc(1, 1, 38, 8, (_, _, r) => r > 0.7 ? Pal.Metal[2] : Pal.Metal[4]);
        (int x, int y) = At(s, 1, 1);
        for (int up = 0; up < 40; up++)
        {
            s.Canvas.Set(x - 3, y + 7 - up, Pal.Iron[2]);
            s.Canvas.Set(x + 1, y + 7 - up, Pal.Iron[2]);
            if (up % 3 == 0)
            {
                for (int i = -2; i <= 0; i++)
                {
                    s.Canvas.Set(x + i, y + 7 - up, Pal.Iron[3]);
                }
            }
        }
    }

    public static void TyrePile(Lot lot)
    {
        Scene s = lot.S;
        s.Tyres(0.32, 0.35, 4);
        s.Tyres(0.68, 0.35, 2);
        s.Tyres(0.35, 0.68, 2);
        s.Tyres(0.68, 0.68, 1);
    }

    public static void Campfire(Lot lot)
    {
        lot.Outlined = false;
        Scene s = lot.S;
        lot.Floor.Disc(0.5, 0.5, 0, 11, (x, y, r) => r < 0.8 || Dither.Threshold(x, y) > 0.5 ? Pal.Soil[1] : null);
        for (int n = 0; n < 8; n++)
        {
            double a = n * Math.Tau / 8;
            if (Math.Sin(a) + Math.Cos(a) <= 0)
            {
                s.Drum(0.5 + (0.28 * Math.Cos(a)), 0.5 + (0.28 * Math.Sin(a)), 2.5, 0, 3, Pal.GreyStone[3]);
            }
        }

        s.Line(0.3, 0.5, 1, 0.7, 0.5, 3, Pal.Wood[1]);
        s.Line(0.5, 0.3, 1, 0.5, 0.7, 3, Pal.Wood[2]);
        (int x, int y) = At(s, 0.5, 0.5, 2);
        Sprite(s.Canvas, x, y + 1, ["....o....", "...o.....", "...oo.o..", "..ooGoo..", ".ooGGGoo.", ".oGGGGGo.", "..oGGGo.."], ch => ch == 'G' ? Pal.Glow : Pal.Orange);
        for (int n = 0; n < 8; n++)
        {
            double a = n * Math.Tau / 8;
            if (Math.Sin(a) + Math.Cos(a) > 0)
            {
                s.Drum(0.5 + (0.28 * Math.Cos(a)), 0.5 + (0.28 * Math.Sin(a)), 2.5, 0, 3, Pal.GreyStone[3]);
            }
        }
    }

    public static void Tarp(Lot lot)
    {
        Scene s = lot.S;
        s.Post(0.3, 1.6, 0, 22, Pal.Wood[2], 2);
        s.Box(0.5, 0.6, 0, 1.4, 1.1, 3, Pal.Weathered[3]);
        s.Crate(1.4, 0.7, 0, 0.35, Pal.Wood[3]);
        s.Slope([new V3(0.2, 0.2, 5), new V3(1.8, 0.2, 5), new V3(1.8, 1.6, 22), new V3(0.2, 1.6, 22)], 5 - (17 / 1.4 * 0.2), 0, 17 / 1.4, hit =>
            Dither.Pick(Pal.Sage, 2.9 + ((Dither.Hash01((int)(hit.U / 6), (int)(hit.V / 5), 133) - 0.5) * 1.5) - (((int)Math.Floor(hit.U + 800) % 11) == 0 ? 1.1 : 0), hit.X, hit.Y));
        s.Line(0.2, 1.6, 22, 1.8, 1.6, 22, Pal.Sage[5]);
        s.Post(1.7, 1.6, 0, 22, Pal.Wood[3], 2);
        s.Line(1.8, 1.6, 22, 1.95, 1.95, 0, Pal.Cream[3]);
    }

    public static void ShoppingCart(Lot lot)
    {
        (int x, int y) = At(lot.S, 0.5, 0.5);
        Sprite(
            lot.S.Canvas,
            x,
            y + 3,
            [
                "rr..............", ".rmmmmmmmmmmmmmm", "..m.m.m.m.m.m.m.", "..mmmmmmmmmmmmm.", "..m.m.m.m.m.m.m.", "...mmmmmmmmmmm..", "...m.m.m.m.m.m..",
                "...mmmmmmmmmm...", "....d.......d...", "....d.......d...", "....dddddddddd..", "...kk.......kk..", "...kk.......kk..",
            ],
            ch => ch switch { 'r' => Pal.Red, 'm' => Pal.Chrome[4], 'd' => Pal.Chrome[2], _ => Pal.Black });
    }

    public static void Cardboard(Lot lot)
    {
        Scene s = lot.S;
        Rgb card = Rgb.Of(166, 132, 88);
        s.Box(0.1, 0.2, 0, 0.7, 0.65, 2, card);
        s.Box(0.2, 0.3, 2, 0.75, 0.75, 3, card.Darker(0.12));
        s.Line(0.45, 0.3, 3, 0.45, 0.75, 3, card.Darker(0.35));
        s.Drum(0.7, 0.35, 5.5, 0, 7, Rgb.Of(54, 52, 60));
        s.Drum(0.7, 0.35, 2, 7, 10, Rgb.Of(54, 52, 60));
        s.Drum(0.35, 0.8, 4, 0, 5, Rgb.Of(72, 70, 80));
        s.Dot(0.8, 0.8, 0, 0, 0, Pal.White);
    }
}

/// <summary>A footprint rectangle in cells.</summary>
readonly record struct Area(double X0, double Y0, double X1, double Y1)
{
    public double MidX => (X0 + X1) / 2;

    public double MidY => (Y0 + Y1) / 2;

    public Area Inset(double d) => new(X0 + d, Y0 + d, X1 - d, Y1 - d);
}

/// <summary>Paints one window bay of a tower: the cell (u, v, w, h) of one floor and one column.</summary>
delegate void Bay(Face f, int u, int v, int w, int h, int floor, int column);

/// <summary>One stretch of a tower: identical floors under one wall, with a setback from the stretch below.</summary>
sealed record Tier(int Floors, double Inset, Material Wall, Bay Bay, int Pitch, Rgb Trim)
{
    public int FloorH { get; init; } = 22;

    public int Margin { get; init; } = 6;

    public int Parapet { get; init; } = 4;

    public Rgb? Pier { get; init; }

    public Rgb? Course { get; init; }

    public double? InsetX { get; init; }

    public double Soot { get; init; } = 0.07;

    public Action<int>? Behind { get; init; }

    public Action<int>? Front { get; init; }

    public Func<Side, int, int, bool>? Skip { get; init; }

    public Rgb[]? Roof { get; init; }
}

/// <summary>The bay painters used by towers. Every window glass is the exact colour the night shader lights.</summary>
static class Bays
{
    public static Bay None => (_, _, _, _, _, _, _) => { };

    public static Bay Punched(Rgb frame, int ww, int wh, int sill = 5, bool blinds = true, Rgb? lintel = null) => (f, u, v, w, h, floor, column) =>
    {
        int wu = u + ((w - ww) / 2);
        f.Window(wu, v + sill, ww, wh, frame, cross: wh >= 9);
        if (lintel is Rgb l)
        {
            f.Rect(wu - 2, v + sill + wh + 1, ww + 4, 2, l);
        }

        if (blinds && Dither.Hash(floor, column, 5) % 7 == 0)
        {
            f.Rect(wu, v + sill + wh - 4, ww, 4, Pal.Cream[2]);
        }
    };

    public static Bay Twin(Rgb frame, int ww, int wh, int sill = 5) => (f, u, v, w, h, floor, column) =>
    {
        int gap = (w - (2 * ww)) / 3;
        f.Window(u + gap, v + sill, ww, wh, frame, cross: false);
        f.Window(u + (2 * gap) + ww, v + sill, ww, wh, frame, cross: false);
    };

    public static Bay Arched(Rgb frame, int ww, int wh, int sill = 4, Rgb? glass = null) => (f, u, v, w, h, floor, column) =>
        f.Arch(u + ((w - ww) / 2), v + sill, ww, wh, frame, glass);

    public static Bay Curtain(Rgb mullion, Rgb spandrel, int band = 6) => (f, u, v, w, h, floor, column) =>
    {
        f.Rect(u, v, w, h, mullion);
        f.Rect(u + 1, v + 1, w - 1, band - 1, spandrel);
        f.Rect(u + 1, v + band, w - 1, h - band - 1, Pal.Window);
        uint hash = Dither.Hash(floor + (column * 3), column, 9);
        if (hash % 2 == 0)
        {
            for (int k = 0; k < Math.Min(6 + (int)(hash % 4), h - band - 3); k++)
            {
                f.Set(u + 2 + k, v + band + 2 + k, Pal.Reflect);
                if (hash % 3 == 0)
                {
                    f.Set(u + 5 + k, v + band + 2 + k, Pal.Reflect.Darker(0.15));
                }
            }
        }
    };

    public static Bay Ribbon(Rgb frame, Rgb sill, int glassH = 12) => (f, u, v, w, h, floor, column) =>
    {
        f.Rect(u, v, w, h - glassH - 1, sill);
        f.Rect(u, v + h - glassH - 1, w, 1, frame);
        f.Rect(u, v + h - glassH, w, glassH - 1, Pal.Window);
        f.Rect(u, v + h - glassH, 1, glassH - 1, frame);
        f.Rect(u, v + h - 1, w, 1, frame);
    };

    public static Bay Balcony(Rgb frame, Rgb slab, Rgb rail, int ww, int wh) => (f, u, v, w, h, floor, column) =>
    {
        f.Window(u + ((w - ww) / 2), v + 5, ww, wh, frame);
        f.Rect(u, v, w, 3, slab);
        f.Rect(u, v - 1, w, 1, slab.Darker(0.4));
        f.Rect(u, v + 9, w, 1, rail.Lighter(0.2));
        for (int i = 0; i < w; i += 4)
        {
            f.Rect(u + i, v + 3, 1, 6, rail);
        }
    };

    public static Bay Loft(Rgb frame, int ww, int wh, int panes, int sill = 4) => (f, u, v, w, h, floor, column) =>
    {
        int wu = u + ((w - ww) / 2);
        f.Window(wu, v + sill, ww, wh, frame, cross: false);
        for (int i = 1; i < panes; i++)
        {
            f.Rect(wu + (i * ww / panes), v + sill, 1, wh, frame);
        }

        for (int j = 1; j < 3; j++)
        {
            f.Rect(wu, v + sill + (j * wh / 3), ww, 1, frame);
        }
    };

    public static Bay Shop(Rgb frame, int pane = 16, int sill = 4) => (f, u, v, w, h, floor, column) =>
        f.Shopfront(u + 2, v + sill, w - 4, h - sill - 6, frame, pane);

    public static Bay Both(Bay a, Bay b) => (f, u, v, w, h, floor, column) =>
    {
        a(f, u, v, w, h, floor, column);
        b(f, u, v, w, h, floor, column);
    };

    public static Bay Alternate(Bay a, Bay b) => (f, u, v, w, h, floor, column) => ((floor + column) % 2 == 0 ? a : b)(f, u, v, w, h, floor, column);
}

static class Towers
{
    public static Area Frame(int w, int d) => new(0.5, 0.5, w - 0.5, d - 1.5);

    /// <summary>Draws tiers from <paramref name="n"/> upward, each inside the one below, painting the roof of a tier around the next.</summary>
    public static void Stack(this Scene s, Area a, int z, Tier[] tiers, int n = 0)
    {
        Tier t = tiers[n];
        double ix = t.InsetX ?? t.Inset;
        Area b = new(a.X0 + ix, a.Y0 + t.Inset, a.X1 - ix, a.Y1 - t.Inset);
        int top = z + (t.Floors * t.FloorH);
        bool open = n + 1 < tiers.Length && tiers[n + 1].Inset == 0 && (tiers[n + 1].InsetX ?? 0) == 0;
        int lip = open ? 0 : t.Parapet;
        (Face front, Face side) = s.Block(b.X0, b.Y0, b.X1, b.Y1, z, top + lip, t.Wall);
        foreach (Face f in new[] { front, side })
        {
            f.Dress(t, z, top, n, open);
        }

        void Above()
        {
            t.Behind?.Invoke(top);
            if (n + 1 < tiers.Length)
            {
                s.Stack(b, top, tiers, n + 1);
            }

            t.Front?.Invoke(top);
        }

        if (open)
        {
            Above();
            return;
        }

        s.FlatRoof(b.X0, b.Y0, b.X1, b.Y1, top, t.Parapet, t.Wall, t.Trim, t.Roof ?? Pal.Asphalt, Above);
    }

    public static void Storeys(this Face f, int z, int floors, int floorH, int pitch, int margin, Bay bay, Func<Side, int, int, bool>? skip = null)
    {
        int bays = Math.Max(1, (f.Length - (2 * margin)) / pitch);
        int left = margin + ((f.Length - (2 * margin) - (bays * pitch)) / 2);
        for (int floor = 0; floor < floors; floor++)
        {
            for (int column = 0; column < bays; column++)
            {
                if (skip?.Invoke(f.Side, floor, column) != true)
                {
                    bay(f, left + (column * pitch), z + (floor * floorH), pitch, floorH, floor, column);
                }
            }
        }
    }

    private static void Dress(this Face f, Tier t, int z, int top, int n, bool open)
    {
        f.Storeys(z, t.Floors, t.FloorH, t.Pitch, t.Margin, t.Bay, t.Skip);
        if (t.Pier is Rgb pier)
        {
            int bays = Math.Max(1, (f.Length - (2 * t.Margin)) / t.Pitch);
            int left = t.Margin + ((f.Length - (2 * t.Margin) - (bays * t.Pitch)) / 2);
            for (int c = 0; c <= bays; c++)
            {
                f.Rect(left + (c * t.Pitch) - 1, z, 2, top - z, pier);
            }
        }

        if (t.Course is Rgb course)
        {
            for (int floor = 1; floor < t.Floors; floor++)
            {
                f.Rect(0, z + (floor * t.FloorH) - 1, f.Length, 1, course);
            }
        }

        f.Soot(z, top, (n * 17) + t.Floors, t.Soot);
        f.Rect(0, top - 2, f.Length, 2, open ? t.Trim.Darker(0.1) : t.Trim);
        f.Rect(0, top - 3, f.Length, 1, t.Trim.Darker(0.35));
        f.Shadow(0, top - 6, f.Length, 3, 0.14);
    }

    /// <summary>Long dark runs of grime down the wall, strongest where they start.</summary>
    public static void Soot(this Face f, int v0, int v1, int seed, double density)
    {
        for (int u = 1; u < f.Length - 1; u++)
        {
            if (Dither.Hash01(u, seed, 77) > density)
            {
                continue;
            }

            int len = 10 + (int)(Dither.Hash01(u, seed, 78) * 42);
            int start = v0 + len + (int)(Dither.Hash01(u, seed, 79) * Math.Max(1, v1 - v0 - len));
            f.Shadow(u, start - len, 1, len, 0.07);
            f.Shadow(u, start - (len / 2), 1, len / 2, 0.07);
            if (Dither.Hash(u, seed, 80) % 3 == 0)
            {
                f.Shadow(u + 1, start - (len / 3), 1, len / 3, 0.07);
            }
        }
    }

    /// <summary>Iron fire escape: landings and zig-zag stairs, rusted here and there.</summary>
    public static void FireEscape(this Face f, int u, int w, int v0, int floors, int floorH)
    {
        Rgb iron = Pal.Iron[2];
        for (int n = 1; n < floors; n++)
        {
            int lv = v0 + (n * floorH) - 4;
            f.Rect(u, lv, w, 2, Pal.Iron[3]);
            f.Rect(u, lv - 1, w, 1, Pal.Iron[0]);
            f.Rect(u, lv + 8, w, 1, iron);
            for (int i = 0; i < w; i += 4)
            {
                f.Rect(u + i, lv + 2, 1, 6, Dither.Hash(n, i, 3) % 5 == 0 ? Pal.Rust[2] : iron);
            }

            bool right = n % 2 == 0;
            for (int k = 0; k < floorH - 3; k++)
            {
                int x = right ? u + 3 + (k * (w - 10) / floorH) : u + w - 7 - (k * (w - 10) / floorH);
                int v = lv - floorH + 3 + k;
                if (v > v0)
                {
                    f.Rect(x, v, 3, 1, k % 3 == 0 ? Pal.Iron[3] : iron);
                }
            }
        }

        f.Rect(u + w - 2, v0 + 2, 1, (floors - 1) * floorH, Pal.Iron[1]);
    }

    /// <summary>A blade sign standing out from the front wall; its lettering runs down its face.</summary>
    public static void Blade(this Scene s, double x, double wall, double depth, int z0, int z1, string text, Rgb board, Rgb tube, int scale = 2, bool neon = true)
    {
        s.Box(x - 0.0625, wall, z0, x, wall + depth, z1, board);
        s.Line(x, wall, z1 - 3, x, wall + depth, z1 - 3, Pal.Iron[3]);
        s.Line(x, wall, z0 + 3, x, wall + depth, z0 + 3, Pal.Iron[3]);
        Face face = s.SideFace(x, wall, wall + depth);
        face.Rect(1, z0 + 1, face.Length - 2, z1 - z0 - 2, board.Darker(0.25));
        int step = (6 * scale) + 2;
        int top = z1 - 5;
        for (int i = 0; i < text.Length; i++)
        {
            string letter = text[i].ToString();
            if (neon)
            {
                face.Neon(face.Length / 2, top - (i * step), letter, tube, scale);
            }
            else
            {
                face.TextCentred(face.Length / 2, top - (i * step), letter, tube, scale);
            }
        }
    }

    /// <summary>Stacks the letters of a word one above the other.</summary>
    public static void Vertical(this Face f, int uc, int vTop, string text, Rgb tube, int scale, bool neon)
    {
        int step = (6 * scale) + 2;
        for (int i = 0; i < text.Length; i++)
        {
            if (neon)
            {
                f.Neon(uc, vTop - (i * step), text[i].ToString(), tube, scale);
            }
            else
            {
                f.TextCentred(uc, vTop - (i * step), text[i].ToString(), tube, scale);
            }
        }
    }

    /// <summary>A dome built of thin round slices, lit from the left.</summary>
    public static void Dome(this Scene s, double x, double y, double rx, int z, Rgb[] ramp)
    {
        int slices = (int)(rx * 0.85);
        for (int k = 0; k < slices; k++)
        {
            double t = (double)k / slices;
            double r = Math.Max(1.5, rx * Math.Sqrt(1 - (t * t)));
            Rgb c = ramp[Math.Min(ramp.Length - 1, 2 + (k * 3 / slices))];
            s.Drum(x, y, r, z + k, z + k + 1, k % 5 == 4 ? c.Darker(0.3) : c, c.Lighter(0.15));
        }
    }

    /// <summary>A flat canopy over an entrance, on slim posts.</summary>
    public static void Canopy(this Scene s, double x0, double x1, double y0, double y1, int z, Rgb color, Rgb trim, bool posts = true)
    {
        if (posts)
        {
            foreach (double x in new[] { x0 + 0.15, x1 - 0.15 })
            {
                s.Post(x, y1 - 0.15, 0, z, Pal.Metal[3], 2);
            }
        }

        s.Box(x0, y0, z, x1, y1, z + 4, color);
        Face edge = s.Front(y1, x0, x1);
        edge.Rect(0, z, edge.Length, 1, trim);
        edge.Rect(0, z + 3, edge.Length, 1, trim.Lighter(0.2));
    }

    /// <summary>A rooftop board on two legs, facing the street.</summary>
    public static Face RoofSign(this Scene s, double x0, double x1, double y, int z, int lift, int height, Rgb board, Rgb leg)
    {
        s.Post(x0 + 0.2, y - 0.1, z, z + lift + 2, leg, 2);
        s.Post(x1 - 0.2, y - 0.1, z, z + lift + 2, leg, 2);
        return s.Board(x0, x1, y, z + lift, z + lift + height, board);
    }

    public static void Shrub(this Scene s, double x, double y, int z, double size = 0.7)
    {
        Pt p = s.P(x, y, z);
        Nature.Bush(s.Canvas, (int)p.X, (int)p.Y, (int)p.X + (int)p.Y, size, Nature.Light);
    }

    /// <summary>A haze of light thrown from a point up into the sky.</summary>
    public static void Beam(this Scene s, double x, double y, int z, int dx, int dy, int spread, Rgb color)
    {
        Pt p = s.P(x, y, z);
        Pt a = new(p.X - 1, p.Y);
        Pt b = new(p.X + 1, p.Y);
        Pt c = new(p.X + dx + spread, p.Y + dy);
        Pt d = new(p.X + dx - spread, p.Y + dy);
        s.Canvas.FillPolygon([a, b, c, d], (px, py) => Dither.Threshold(px, py) < 0.30 ? color : null);
    }

    public static void Puff(this Scene s, double x, double y, int z, int seed, double size = 1.0, Rgb[]? palette = null)
    {
        Pt p = s.P(x, y, z);
        Nature.Blobs(s.Canvas, (int)p.X, (int)p.Y, [(0, 6 * size, 5 * size, 5 * size), (-5 * size, 12 * size, 5 * size, 5 * size), (3 * size, 17 * size, 6 * size, 5 * size), (-2 * size, 24 * size, 4.5 * size, 4 * size)], palette ?? Pal.Whitewash.Skip(1).Take(4).ToArray(), seed);
    }
}

/// <summary>The residential and hotel towers of the city.</summary>
static class CityHomes
{
    public static void ApartmentsSlab(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(16, 12);
        Material concrete = Mats.Panels(Pal.Concrete, 24, 22, 3.7);
        Rgb teal = Pal.Teal.Darker(0.1);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 61, 3.0), Bays.Shop(Pal.Iron[2], 20), 40, Pal.Concrete[4]) { FloorH = 34, Margin = 4 },
            new Tier(15, 0, concrete, Bays.Balcony(Pal.Whitewash[3], Pal.Concrete[4], teal, 10, 12), 24, Pal.Concrete[5]) { Margin = 4, Soot = 0.14, Course = Pal.Concrete[1] },
            new Tier(2, 1.5, Mats.Stucco(Pal.Whitewash, 62, 3.4), Bays.Ribbon(Pal.Concrete[4], Pal.Whitewash[3]), 24, Pal.Concrete[5])
            {
                Margin = 4,
                Behind = z =>
                {
                    s.StairHut(2.5, 2.5, z, concrete, Pal.Asphalt);
                    s.AcUnit(6.0, 2.5, z);
                    s.AcUnit(7.5, 2.5, z);
                    s.VentPipe(10.0, 3.5, z);
                    s.Mast(12.5, 3.0, z, 70);
                },
                Front = z => s.AcUnit(6.5, 6.5, z),
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(6.5);
        front.Rect(door - 32, 0, 64, 31, Pal.Concrete[5]);
        front.Rect(door - 30, 0, 60, 29, Pal.Iron[2]);
        front.Door(door, Pal.Teal.Darker(0.3), Pal.Iron[3], 28, 24, glass: true, twin: true);
        s.Canopy(a.X0 + 4.0, a.X0 + 8.0, a.Y1, a.Y1 + 1.2, 31, Pal.Concrete[4], Pal.Teal);
        s.Front(a.Y1 + 1.2, a.X0 + 4.0, a.X0 + 8.0).TextCentred(32, 31, "SKYLINE", Pal.Teal.Darker(0.4));
        lot.Bush(1.5, 11.5, 0.8);
        lot.Bush(2.6, 11.5, 0.7);
        lot.Bush(14.3, 11.5, 0.8);
        s.TrashCan(11.5, 11.5);
        s.Hydrant(13.0, 11.7);
        s.LampPost(1.0, 11.7, 40);
    }

    public static void ApartmentsBrick(Lot lot)
        => ApartmentsBrickIn(lot, Pal.Brick, Pal.DimBrick, "TENEMENT", Pal.Gold, Pal.Green, Pal.Red);

    public static void ApartmentsTan(Lot lot)
        => ApartmentsBrickIn(lot, Pal.TanBrick, Pal.DimBrick, "CAMDEN", Pal.Gold, Pal.Red, Pal.Blue);

    private static void ApartmentsBrickIn(Lot lot, Rgb[] ramp, Rgb[] base0, string name, Rgb letters, Rgb awningA, Rgb awningB)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(16, 12);
        Material brick = Mats.Brick(ramp, 71, 3.0);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(base0, 72, 3.3), Bays.Shop(Pal.Iron[1], 24), 56, Pal.Stone[3]) { FloorH = 34, Margin = 6 },
            new Tier(21, 0, brick, Bays.Punched(Pal.Whitewash[3], 8, 12, 5, true, Pal.Stone[3]), 20, Pal.Stone[3])
            {
                Margin = 8,
                Soot = 0.16,
                Course = ramp[1],
                Behind = z =>
                {
                    s.WaterTank(2.5, 3.0, z);
                    s.WaterTank(5.5, 3.5, z);
                    s.StairHut(9.0, 2.0, z, brick, Pal.Asphalt);
                    s.VentPipe(7.5, 6.0, z);
                    s.VentPipe(12.0, 6.5, z, 11);
                    s.Chimney(12.5, 2.5, z, z + 34, ramp);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.FireEscape(176, 52, 34, 21, 22);
        side.FireEscape(26, 62, 34, 21, 22);
        side.FireEscape(106, 40, 34, 21, 22);
        int door = front.U(6.5);
        front.Rect(door - 14, 0, 28, 32, Pal.Stone[3]);
        front.Door(door, Pal.Wood[1], Pal.Stone[4], 18, 26, twin: true);
        front.Sign(door, 30, name, Pal.Black, letters);
        s.Awning(a.X0 + 0.5, a.X0 + 2.9, a.Y1, 0.5, 33, 5, awningA, Pal.Whitewash[4]);
        s.Awning(a.X0 + 9.4, a.X0 + 13.4, a.Y1, 0.5, 33, 5, awningB, Pal.Whitewash[4]);
        front.Sign(30, 34, "LIQUOR", Pal.Green.Darker(0.4), Pal.Yellow);
        s.TrashCan(1.0, 11.6);
        s.TrashCan(1.8, 11.6);
        s.Hydrant(7.4, 11.8);
        lot.Bush(14.8, 11.5, 0.8);
    }

    public static void ApartmentsGlass(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(16, 12);
        Rgb steel = Pal.Metal[4];
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Plain(Pal.Slate[1]), Bays.Curtain(steel, Pal.Slate[2], 5), 16, Pal.Metal[5]) { FloorH = 40, Margin = 0, Parapet = 5, Front = z => PlantStrip(s, 2.2, 13.8, a.Y1 - 0.5, z) },
            new Tier(12, 1.0, Mats.Plain(Pal.Slate[1]), Bays.Curtain(steel, Pal.Teal.Darker(0.25), 5), 12, Pal.Metal[5]) { Margin = 0, Soot = 0.04, Parapet = 3 },
            new Tier(2, 1.5, Mats.Plain(Pal.Slate[2]), Bays.Curtain(steel, Pal.Slate[3], 8), 12, Pal.Metal[5])
            {
                Margin = 0,
                Parapet = 3,
                Behind = z =>
                {
                    s.StairHut(3.5, 4.0, z, Mats.Plain(Pal.Slate[2]), Pal.Asphalt);
                    s.AcUnit(6.5, 4.0, z);
                    s.AcUnit(8.0, 4.0, z);
                    s.Dish(10.5, 4.5, z, 6);
                    s.Mast(5.0, 5.5, z, 56);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(6.5);
        front.Rect(door - 22, 0, 44, 34, steel);
        front.Door(door, Pal.Metal[3], Pal.Metal[5], 36, 28, glass: true, twin: true);
        front.LitSign(door, 34, "SKYLINE", Pal.Slate[0], 1, Pal.Metal[5]);
        s.Canopy(a.X0 + 4.5, a.X0 + 7.5, a.Y1, a.Y1 + 0.9, 33, Pal.Metal[2], Pal.Teal);
        s.LampPost(1.0, 11.7, 40);
        s.LampPost(15.0, 11.7, 40);
        lot.Bush(2.0, 11.6, 0.7);
        lot.Bush(14.0, 11.6, 0.7);
    }

    private static void PlantStrip(Scene s, double x0, double x1, double y, int z)
    {
        for (double x = x0; x < x1; x += 1.1)
        {
            s.Shrub(x, y, z, 0.55);
        }
    }

    public static void Hotel(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(22, 13);
        Material stone = Mats.Ashlar(Pal.Stone, 63, 3.6, 14, 6);
        Material cream = Mats.Ashlar(Pal.Cream, 64, 3.8, 16, 7);
        s.Stack(a, 0,
        [
            new Tier(1, 0, stone, Bays.Arched(Pal.Stone[5], 12, 30, 12), 24, Pal.Stone[5]) { FloorH = 68, Margin = 8, Pier = Pal.Stone[4], Parapet = 5 },
            new Tier(15, 1.0, cream, Bays.Twin(Pal.Stone[5], 5, 12), 20, Pal.Stone[5]) { Margin = 4, Pier = Pal.Stone[4], Course = Pal.Cream[1], Soot = 0.1 },
            new Tier(4, 1.5, cream, Bays.Twin(Pal.Stone[5], 5, 12), 20, Pal.Gold.Darker(0.1)) { Margin = 4, Pier = Pal.Stone[4], Course = Pal.Cream[1] },
            new Tier(2, 1.5, Mats.Ashlar(Pal.Butter, 65, 3.8, 16, 7), Bays.Arched(Pal.Gold, 7, 14, 4, Pal.Window), 16, Pal.Gold)
            {
                Margin = 4,
                Behind = z =>
                {
                    s.Pyramid(a.X0 + 4.4, a.Y0 + 4.2, a.X1 - 4.4, a.Y1 - 4.2, z, 40, Pal.Copper);
                    s.Post(a.MidX, a.MidY, z + 40, z + 80, Pal.Gold, 1);
                    s.Dot(a.MidX, a.MidY, z + 81, 0, 0, Pal.Glow);
                    s.Dot(a.MidX, a.MidY, z + 82, 0, 0, Pal.Red);
                    s.Dot(a.MidX, a.MidY, z + 82, 1, 0, Pal.Red);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(10.5);
        front.Rect(door - 34, 0, 68, 38, Pal.Stone[5]);
        front.Rect(door - 31, 0, 62, 36, Pal.Stone[3]);
        front.Door(door, Pal.Brass, Pal.Stone[5], 28, 30, glass: true, twin: true);
        front.Window(door - 25, 6, 8, 20, Pal.Gold, false);
        front.Window(door + 17, 6, 8, 20, Pal.Gold, false);
        front.LitSign(door, 50, "GRAND HOTEL", Pal.Cream[5], 1, Pal.Gold.Darker(0.2));
        s.Canopy(a.X0 + 7.0, a.X0 + 13.2, a.Y1, a.Y1 + 1.45, 41, Pal.Red.Darker(0.1), Pal.Gold);
        s.Front(a.Y1 + 1.45, a.X0 + 7.0, a.X0 + 13.2).Rect(2, 41, 97, 1, Pal.Gold);
        s.Steps(a.X0 + 8.2, a.X0 + 12.0, a.Y1 + 0.25, 2, 1, Pal.Stone[4]);
        s.Blade(a.X0 + 3.0, a.Y1, 1.4, 34, 104, "HOTEL", Pal.Black, Pal.Pink);
        s.Flag(a.X0 + 6.2, a.Y1 + 1.3, 58, Pal.Red, Pal.White, Pal.Blue);
        s.Flag(a.X0 + 14.4, a.Y1 + 1.3, 58, Pal.Blue, Pal.Gold, Pal.Red);
        side.Soot(0, 70, 5, 0.15);
        s.LampPost(1.0, 12.6, 40);
        s.LampPost(20.5, 12.6, 40);
        lot.Bush(2.4, 12.4, 0.7);
        lot.Bush(18.6, 12.4, 0.7);
        lot.Bush(19.5, 12.4, 0.7);
    }
}


/// <summary>The shop towers of the city: ground floor business, flats or offices above.</summary>
static class CityShops
{
    private static Action<int> Planters(Scene s, Area lower, Area upper) => z =>
    {
        double y = (lower.Y1 + upper.Y1) / 2;
        for (double x = upper.X0 + 0.3; x < upper.X1; x += 1.1)
        {
            s.Shrub(x, y, z, 0.5);
        }

        double xs = (lower.X1 + upper.X1) / 2;
        for (double yy = upper.Y0 + 0.5; yy < upper.Y1; yy += 1.1)
        {
            s.Shrub(xs, yy, z, 0.5);
        }
    };

    private static void Railing(Scene s, double x0, double y0, double x1, double y1, int z, int h, Rgb color)
    {
        s.Line(x0, y0, z + h, x1, y1, z + h, color.Lighter(0.2));
        s.Line(x0, y0, z + (h / 2), x1, y1, z + (h / 2), color);
        double length = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        int posts = (int)(length / 0.5);
        for (int n = 0; n <= posts; n++)
        {
            double t = posts == 0 ? 0 : (double)n / posts;
            s.Post(x0 + ((x1 - x0) * t), y0 + ((y1 - y0) * t), z, z + h, color);
        }
    }

    private static void Ladder(Scene s, double x, double wall, int top, Rgb color)
    {
        double foot = wall + 0.75;
        foreach (double dx in new[] { 0.0, 0.32 })
        {
            s.Line(x + dx, foot, 0, x + dx, wall + 0.03, top, color);
        }

        for (int rung = 4; rung < top; rung += 5)
        {
            double t = rung / (double)top;
            double y = foot - ((foot - wall - 0.03) * t);
            s.Line(x, y, rung, x + 0.32, y, rung, color.Darker(0.2));
        }
    }

    public static void Penthouse(Lot lot, int look)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(16, 13);
        bool gold = look == 0;
        Rgb[] ramp = gold ? Pal.Cream : Pal.Whitewash;
        Rgb trim = gold ? Pal.Gold : Pal.Sage[3];
        Rgb rail = gold ? Pal.Gold.Darker(0.1) : Pal.Teal;
        Material wall = Mats.Ashlar(ramp, 80 + look, 3.9, 18, 8);
        Bay balcony = Bays.Balcony(ramp[3], ramp[5], rail, 9, 13);
        Area a1 = a.Inset(0.9);
        Area a2 = a1.Inset(0.9);
        Area a3 = a2.Inset(0.9);
        Area a4 = a3.Inset(0.9);
        int[] floors = gold ? [9, 8, 7] : [7, 7, 6];
        Tier crown = new(2, 0.9, Mats.Plain(ramp[4]), Bays.Curtain(trim, ramp[3], 7), 12, trim)
        {
            Margin = 0,
            Parapet = 3,
            Behind = z =>
            {
                Area top = a4.Inset(0.9);
                if (gold)
                {
                    s.Pyramid(top.X0 + 0.3, top.Y0 + 0.3, top.X1 - 0.3, top.Y1 - 0.3, z, 24, Pal.Butter);
                    s.Post(top.MidX, top.MidY, z + 24, z + 52, Pal.Gold, 1);
                }
                else
                {
                    s.Pyramid(top.X0 + 0.3, top.Y0 + 0.3, top.X1 - 0.3, top.Y1 - 0.3, z, 46, Pal.Terracotta);
                    s.Post(top.MidX, top.MidY, z + 46, z + 62, Pal.Gold, 1);
                    s.Disc(top.MidX, top.MidY, z + 62, 2.5, (_, _, _) => Pal.Gold);
                }

                s.Dot(top.MidX, top.MidY, z + 54, 0, 0, Pal.Glow);
            },
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, wall, Bays.Arched(ramp[5], 12, 26, 8), 24, trim) { FloorH = 44, Margin = 8, Pier = ramp[5], Parapet = 5, Front = Planters(s, a, a1) },
            new Tier(floors[0], 0.9, wall, balcony, 24, trim) { Margin = 8, Soot = 0.04, Front = Planters(s, a1, a2) },
            new Tier(floors[1], 0.9, wall, balcony, 24, trim) { Margin = 8, Soot = 0.04, Front = Planters(s, a2, a3) },
            new Tier(floors[2], 0.9, wall, balcony, 24, trim) { Margin = 8, Soot = 0.04, Front = Planters(s, a3, a4) },
            crown,
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(7.5);
        front.Rect(door - 22, 0, 44, 38, ramp[5]);
        front.Door(door, Pal.Brass, ramp[4], 24, 30, glass: true, twin: true);
        front.Arch(door - 34, 8, 10, 26, ramp[5]);
        front.Arch(door + 26, 8, 10, 26, ramp[5]);
        foreach (double x in new[] { 6.6, 8.6, 10.6, 12.6 })
        {
            Civic.Column(s, x, a.Y1 + 0.7, 3, 46);
        }

        s.Box(a.X0 + 5.8, a.Y1 + 0.1, 46, a.X0 + 12.4, a.Y1 + 1.0, 52, ramp[4]);
        Face frieze = s.Front(a.Y1 + 1.0, a.X0 + 5.8, a.X0 + 12.4);
        frieze.Rect(0, 46, frieze.Length, 1, trim);
        frieze.Rect(0, 51, frieze.Length, 1, trim);
        frieze.TextCentred(frieze.Length / 2, 50, gold ? "THE REGENT" : "ALBANY", gold ? Pal.Wood[0] : Pal.Teal.Darker(0.4));
        s.Steps(a.X0 + 5.8, a.X0 + 12.4, a.Y1 + 1.0, 2, 2, ramp[4]);
        s.Lantern(a.X0 + 4.5, a.Y1 + 0.8, 18, trim);
        s.Lantern(a.X0 + 13.7, a.Y1 + 0.8, 18, trim);
        lot.Bush(1.5, 12.2, 0.8);
        lot.Bush(2.7, 12.3, 0.7);
        lot.Bush(14.5, 12.2, 0.8);
        s.LampPost(0.9, 12.7, 40);
    }

    public static void Diner(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material brick = Mats.Brick(Pal.Brick, 91, 3.1);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Chrome(), Bays.Shop(Pal.Red.Darker(0.2), 20), 44, Pal.Red) { FloorH = 36, Margin = 4 },
            new Tier(8, 0, brick, Bays.Punched(Pal.Whitewash[3], 8, 12, 5, true, Pal.Stone[3]), 22, Pal.Stone[3])
            {
                Margin = 6,
                Soot = 0.16,
                Course = Pal.Brick[1],
                Behind = z =>
                {
                    s.AcUnit(7.5, 2.0, z);
                    s.VentPipe(4.0, 3.5, z);
                    s.WaterTank(9.0, 4.5, z);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(2.2, 7.4, a.Y1 - 1.1, z, 10, 26, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2, z + 32, "DINER", Pal.Red, 3);
                    sign.Rect(1, z + 10, sign.Length - 2, 1, Pal.Glow);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.FireEscape(116, 44, 36, 8, 22);
        side.FireEscape(40, 60, 36, 8, 22);
        front.Rect(0, 30, front.Length, 2, Pal.Red);
        front.Rect(0, 32, front.Length, 1, Pal.White);
        int door = front.U(5.5);
        front.Rect(door - 13, 0, 26, 32, Pal.Chrome[4]);
        front.Door(door, Pal.Red.Darker(0.1), Pal.Chrome[4], 20, 26, twin: true, glass: true);
        s.Awning(a.X0 + 0.3, a.X0 + 4.2, a.Y1, 0.55, 33, 5, Pal.Red, Pal.White);
        s.Awning(a.X0 + 6.2, a.X0 + 10.6, a.Y1, 0.55, 33, 5, Pal.Red, Pal.White);
        s.Blade(a.X0 + 10.8, a.Y1, 0.9, 40, 110, "DINER", Pal.Black, Pal.Pink, 2);
        s.Hydrant(5.6, 10.2);
        s.TrashCan(0.8, 10.2);
        lot.Bush(1.5, 10.0, 0.7);
    }

    public static void DepartmentStore(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(26, 13);
        Material stone = Mats.Ashlar(Pal.Stone, 93, 3.7, 16, 7);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 94, 3.3, 14, 6), Bays.Shop(Pal.Brass, 26), 40, Pal.Stone[5]) { FloorH = 50, Margin = 4, Pier = Pal.Stone[4], Parapet = 4 },
            new Tier(9, 0, stone, Bays.Punched(Pal.Stone[5], 10, 13, 5, true, Pal.Stone[4]), 20, Pal.Stone[5])
            {
                Margin = 4,
                Pier = Pal.Stone[4],
                Course = Pal.Stone[2],
                Soot = 0.1,
                Behind = z =>
                {
                    s.WaterTank(3.0, 3.5, z);
                    s.AcUnit(7.0, 3.0, z);
                    s.AcUnit(8.5, 3.0, z);
                    s.AcUnit(20.0, 3.0, z);
                    s.StairHut(22.5, 5.0, z, stone, Pal.Asphalt);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(7.5, 18.0, a.Y1 - 1.0, z, 10, 30, Pal.Red.Darker(0.1), Pal.Iron[3]);
                    sign.Rect(0, z + 10, sign.Length, 1, Pal.Gold);
                    sign.Rect(0, z + 39, sign.Length, 1, Pal.Gold);
                    sign.TextCentred(sign.Length / 2, z + 31, "EMPORIUM", Pal.Glow, 3);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(12.5);
        front.Rect(door - 30, 0, 60, 46, Pal.Stone[5]);
        front.Rect(door - 28, 0, 56, 44, Pal.Brass.Darker(0.3));
        front.Door(door, Pal.Brass, Pal.Stone[5], 40, 32, twin: true, glass: true);
        front.Arch(door - 22, 34, 18, 8, Pal.Stone[5]);
        front.Arch(door + 4, 34, 18, 8, Pal.Stone[5]);
        front.LitSign(door, 56, "DEPARTMENT STORE", Pal.Cream[5], 1, Pal.Gold.Darker(0.2));
        foreach (int u in new[] { 20, 58, 134, 172, 212, 250, 288, 326, 364 })
        {
            if (Math.Abs(u - door) > 40)
            {
                front.Banner(u, 54, 11, 22, u % 2 == 0 ? Pal.Red : Pal.Blue, false);
            }
        }

        s.Awning(a.X0 + 0.4, a.X0 + 6.5, a.Y1, 0.5, 47, 4, Pal.Gold, Pal.White);
        s.Awning(a.X0 + 18.5, a.X0 + 24.6, a.Y1, 0.5, 47, 4, Pal.Gold, Pal.White);
        s.Steps(a.X0 + 11.0, a.X0 + 14.0, a.Y1, 2, 2, Pal.Stone[4]);
        side.Soot(0, 80, 9, 0.14);
        s.Flag(a.X0 + 9.5, a.Y1 + 0.9, 46, Pal.Red, Pal.White, Pal.Blue);
        s.LampPost(1.0, 12.5, 40);
        s.LampPost(12.8, 12.6, 40);
        s.LampPost(24.8, 12.5, 40);
        lot.Bush(3.0, 12.3, 0.7);
        lot.Bush(22.5, 12.3, 0.7);
        s.Bench(16.0, 12.5);
    }

    public static void GasStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0.0, 7.0, 16.0, 13.0);
        lot.Patch(Paving.Sidewalk, 0.5, 6.6, 9.5, 7.2);
        lot.Patch(_ => Pal.Yellow.Darker(0.1), 0.0, 12.6, 16.0, 12.7);
        Area b = new(0.5, 0.5, 9.5, 6.5);
        Material wall = Mats.Stucco(Pal.Whitewash, 95, 3.6);
        s.Stack(b, 0,
        [
            new Tier(1, 0, wall, Bays.Shop(Pal.Iron[3], 14), 40, Pal.Red) { FloorH = 34, Margin = 4 },
            new Tier(5, 0, Mats.Panels(Pal.BlueSiding, 20, 22, 3.6), Bays.Ribbon(Pal.Whitewash[4], Pal.BlueSiding[2], 11), 20, Pal.Whitewash[4])
            {
                Margin = 4,
                Behind = z =>
                {
                    s.AcUnit(2.0, 2.0, z);
                    s.AcUnit(3.5, 2.0, z);
                    s.Dish(7.0, 3.0, z, 6);
                    s.Post(6.0, 2.0, z, z + 30, Pal.Metal[3]);
                    s.Dot(6.0, 2.0, z + 31, 0, 0, Pal.Red);
                },
            },
        ]);

        Face front = s.Front(b.Y1, b.X0, b.X1);
        int door = front.U(6.5);
        front.Rect(0, 30, front.Length, 3, Pal.Red);
        front.Door(door, Pal.Metal[3], Pal.Iron[3], 14, 20, glass: true);
        front.LitSign(40, 34, "MINI MART", Pal.Cream[5], 1, Pal.Red);

        foreach (double px in new[] { 4.0, 6.0, 8.0, 10.0, 12.0 })
        {
            s.Box(px - 0.5, 8.3, 0, px + 0.5, 10.3, 3, Pal.Concrete[3]);
            foreach (double dx in new[] { -0.2, 0.2 })
            {
                s.Box(px + dx - 0.18, 9.2, 3, px + dx + 0.18, 9.6, 21, Pal.Whitewash[4]);
                s.Box(px + dx - 0.2, 9.17, 21, px + dx + 0.2, 9.63, 24, Pal.Red);
                Face pump = s.Front(9.6, px + dx - 0.18, px + dx + 0.18);
                pump.Rect(1, 13, 4, 5, Pal.Window);
                pump.Rect(1, 6, 4, 4, Pal.Red);
            }
        }

        foreach (double x in new[] { 3.4, 12.6 })
        {
            foreach (double y in new[] { 7.9, 11.4 })
            {
                s.Post(x, y, 0, 44, Pal.Metal[4], 2);
            }
        }

        s.Box(3.0, 7.7, 44, 13.0, 11.7, 49, Pal.Whitewash[4]);
        Face fascia = s.Front(11.7, 3.0, 13.0);
        fascia.Rect(0, 44, fascia.Length, 2, Pal.Red.Darker(0.2));
        fascia.Rect(0, 48, fascia.Length, 1, Pal.Red);
        fascia.TextCentred(fascia.Length / 2, 47, "GAS", Pal.Glow);
        Face fascia2 = s.SideFace(13.0, 7.7, 11.7);
        fascia2.Rect(0, 44, fascia2.Length, 2, Pal.Red.Darker(0.2));
        fascia2.Rect(0, 48, fascia2.Length, 1, Pal.Red);
        s.Quad(3.3, 8.0, 12.7, 11.4, 49, hit => Dither.Pick(Pal.Whitewash, 3.0, hit.X, hit.Y));

        s.Post(14.6, 7.8, 0, 90, Pal.Metal[3], 3);
        Face price = s.Board(13.8, 15.4, 7.8, 60, 100, Pal.Whitewash[4]);
        price.Rect(0, 86, price.Length, 14, Pal.Red);
        price.TextCentred(price.Length / 2, 97, "GAS", Pal.Glow, 2);
        price.Text(2, 82, "REG", Pal.Black);
        price.Text(2, 74, "3.49", Pal.Glow);
        price.Text(2, 66, "3.99", Pal.Glow);
        s.TrashCan(9.7, 7.2);
        s.Tyres(0.9, 7.4, 3);
        lot.Weeds(0.5, 6.3);
    }

    public static void Bar(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material brick = Mats.Brick(Pal.DimBrick, 97, 2.9);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.BlackStone, 98, 3.0), Bays.Shop(Pal.Wood[2], 24), 44, Pal.Wood[3]) { FloorH = 34, Margin = 6 },
            new Tier(9, 0, brick, Bays.Punched(Pal.Wood[3], 8, 12, 5, true, Pal.DimBrick[5]), 22, Pal.DimBrick[5])
            {
                Margin = 6,
                Soot = 0.2,
                Course = Pal.DimBrick[0],
                Behind = z =>
                {
                    s.AcUnit(7.5, 2.0, z);
                    s.WaterTank(3.0, 3.0, z);
                },
                Front = z =>
                {
                    Railing(s, a.X0 + 0.6, a.Y1 - 0.6, a.X1 - 0.6, a.Y1 - 0.6, z, 9, Pal.Iron[3]);
                    Railing(s, a.X1 - 0.6, a.Y0 + 2.5, a.X1 - 0.6, a.Y1 - 0.6, z, 9, Pal.Iron[3]);
                    foreach ((double x, double y, Rgb c) in new[] { (3.0, 6.2, Pal.Red), (6.0, 6.8, Pal.Orange), (9.0, 6.0, Pal.Teal) })
                    {
                        s.Drum(x, y, 2.5, z, z + 8, Pal.Wood[2]);
                        s.Post(x, y, z + 8, z + 17, Pal.Metal[3]);
                        s.Cone(x, y, 11, z + 17, 6, [c.Darker(0.4), c.Darker(0.2), c, c.Lighter(0.2), c.Lighter(0.4)], 3);
                    }

                    s.Line(a.X0 + 0.6, a.Y1 - 0.6, z + 22, a.X1 - 0.6, a.Y1 - 0.6, z + 22, Pal.Black);
                    for (int n = 1; n < 12; n++)
                    {
                        double x = a.X0 + 0.6 + (n * 0.85);
                        s.Dot(x, a.Y1 - 0.6, z + 20 - (int)(2 * Math.Sin(n * Math.PI / 12)), 0, 0, Pal.Glow);
                    }
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(5.5);
        front.Rect(door - 12, 0, 24, 30, Pal.Black);
        front.Door(door, Pal.Wood[1], Pal.Wood[3], 14, 24);
        front.Neon(28, 29, "BEER", Pal.Orange, 2);
        front.Neon(122, 29, "OPEN", Pal.Green.Lighter(0.3), 1);
        front.Neon(126, 79, "COLD", Pal.Sky, 2);
        front.Neon(48, 57, "PUB", Pal.Pink, 2);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        side.Neon(side.Length / 2, 58, "COLD", Pal.Sky, 2);
        side.Neon(side.Length / 2 - 20, 29, "BEER", Pal.Orange, 2);
        side.Neon(side.Length / 2 + 30, 108, "PUB", Pal.Pink, 2);
        s.Blade(a.X0 + 10.5, a.Y1, 0.9, 38, 94, "BAR", Pal.Black, Pal.Green.Lighter(0.35), 3);
        s.Awning(a.X0 + 3.3, a.X0 + 7.4, a.Y1, 0.45, 31, 4, Pal.Blood, Pal.Black);
        s.TrashCan(0.9, 10.2);
        s.Hydrant(9.8, 10.3);
    }

    public static void Laundromat(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material wall = Mats.Brick(Pal.TanBrick, 101, 3.4);
        s.Stack(a, 0,
        [
            new Tier(1, 0, wall, Bays.None, 44, Pal.Cream[5]) { FloorH = 36, Margin = 4 },
            new Tier(7, 0, wall, Bays.Punched(Pal.Whitewash[4], 8, 12, 5, true, Pal.Cream[5]), 22, Pal.Cream[5])
            {
                Margin = 6,
                Soot = 0.1,
                Course = Pal.TanBrick[2],
                Behind = z =>
                {
                    s.VentPipe(3.0, 3.0, z, 12);
                    s.VentPipe(5.0, 4.0, z, 10);
                    s.VentPipe(8.0, 3.0, z, 12);
                    s.AcUnit(8.5, 5.0, z);
                    s.Puff(3.0, 3.0, z + 14, 3);
                    s.Puff(5.0, 4.0, z + 12, 4, 0.8);
                    s.Puff(8.0, 3.0, z + 14, 5, 1.1);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 30, front.Length, 3, Pal.Teal);
        foreach (int u in new[] { 6, 112 })
        {
            front.Shopfront(u, 5, 56, 22, Pal.Whitewash[4], 56);
            for (int k = 0; k < 3; k++)
            {
                front.Round(u + 10 + (k * 18), 15, 6, d => d > 5 ? Pal.Metal[4] : d > 4 ? Pal.Metal[1] : Pal.Window);
            }
        }

        int door = front.U(5.5);
        front.Rect(door - 14, 0, 28, 31, Pal.Whitewash[4]);
        front.Door(door, Pal.Teal.Darker(0.2), Pal.Whitewash[5], 18, 24, glass: true, twin: true);
        front.LitSign(door, 33, "LAUNDROMAT", Pal.Cream[5], 1, Pal.Teal);
        side.Shopfront(10, 5, 60, 22, Pal.Whitewash[4], 30);
        side.Rect(0, 30, side.Length, 3, Pal.Teal);
        s.Awning(a.X0 + 0.4, a.X0 + 3.4, a.Y1, 0.45, 29, 4, Pal.Teal, Pal.White);
        s.Awning(a.X0 + 7.6, a.X0 + 10.8, a.Y1, 0.45, 29, 4, Pal.Teal, Pal.White);
        s.TrashCan(0.9, 10.2);
        s.Bench(4.4, 10.3, 0.9);
        lot.Bush(10.8, 10.2, 0.7);
    }

    public static void PawnShop(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(11, 11);
        Material brick = Mats.Brick(Pal.DimBrick, 103, 2.6);
        Bay barred = (f, u, v, w, h, floor, column) =>
        {
            f.Window(u + 5, v + 5, 8, 12, Pal.Iron[2], cross: false);
            for (int i = 2; i < 8; i += 2)
            {
                f.Rect(u + 5 + i, v + 5, 1, 12, Pal.Metal[2]);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.DimBrick, 104, 2.4), Bays.None, 44, Pal.Iron[2]) { FloorH = 34, Margin = 4, Soot = 0.3 },
            new Tier(6, 0, brick, barred, 18, Pal.Iron[2])
            {
                Margin = 6,
                Soot = 0.32,
                Course = Pal.DimBrick[0],
                Behind = z =>
                {
                    s.AcUnit(2.0, 2.0, z);
                    s.VentPipe(5.0, 3.0, z);
                    s.Post(7.5, 2.5, z, z + 36, Pal.Metal[2]);
                    s.Line(7.0, 2.5, z + 32, 8.0, 2.5, z + 32, Pal.Metal[2]);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(2.0, 6.5, a.Y1 - 1.0, z, 8, 14, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2, z + 18, "CASH", Pal.Yellow, 2);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 30, front.Length, 3, Pal.Iron[1]);
        foreach (int u in new[] { 8, 112 })
        {
            front.Window(u, 6, 36, 18, Pal.Iron[2], cross: false);
            for (int i = 3; i < 36; i += 4)
            {
                front.Rect(u + i, 6, 1, 18, Pal.Metal[2]);
            }

            front.Rect(u + 6, 6, 8, 5, Pal.Gold.Darker(0.2));
            front.Rect(u + 18, 6, 10, 4, Pal.Brass);
        }

        int door = front.U(5.5);
        front.Door(door, Pal.Iron[2], Pal.Iron[3], 14, 24, glass: true);
        front.Neon(door, 31, "PAWN SHOP", Pal.Yellow, 1);
        front.Neon(26, 18, "OPEN", Pal.Red, 1);
        s.Blade(a.X0 + 9.0, a.Y1, 1.1, 36, 98, "LOAN", Pal.Black, Pal.Gold, 2);
        Face arm = s.SideFace(a.X0 + 9.8, a.Y1, a.Y1 + 1.1);
        arm.Rect(0, 98, arm.Length, 2, Pal.Iron[3]);
        foreach ((int x, int v) in new[] { (4, 104), (13, 104), (8, 113) })
        {
            arm.Round(x, v, 4, d => d > 3 ? Pal.Gold.Darker(0.3) : d > 1.5 ? Pal.Gold : Pal.Gold.Lighter(0.4));
        }

        side.Soot(0, 60, 5, 0.3);
        s.TrashCan(1.0, 10.3);
        s.Tyres(9.3, 10.2, 2);
    }

    public static void Hardware(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Sidewalk, 0, 11.8, 18, 13);
        Area a = Towers.Frame(18, 13);
        Material brick = Mats.Brick(Pal.TanBrick, 105, 3.3);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.TanBrick, 106, 3.0), Bays.Shop(Pal.Green.Darker(0.3), 22), 44, Pal.Green.Darker(0.2)) { FloorH = 36, Margin = 4, Pier = Pal.Green.Darker(0.2) },
            new Tier(6, 0, brick, Bays.Loft(Pal.Iron[2], 18, 13, 3), 28, Pal.Stone[3])
            {
                Margin = 6,
                Course = Pal.TanBrick[1],
                Soot = 0.12,
                Behind = z =>
                {
                    s.WaterTank(3.0, 3.5, z);
                    s.AcUnit(7.5, 3.0, z);
                    s.AcUnit(9.0, 3.0, z);
                    s.VentPipe(13.0, 4.0, z);
                    s.StairHut(14.5, 2.0, z, brick, Pal.Asphalt);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 33, front.Length, 3, Pal.Green.Darker(0.3));
        front.TextCentred(front.Length / 2, 108, "HARDWARE", Pal.Cream[4], 3);
        front.Text(front.Length / 2 - 30, 90, "TOOLS - PAINT - LUMBER", Pal.Cream[3]);
        side.TextCentred(side.Length / 2, 90, "HARDWARE", Pal.Cream[4], 2);
        int door = front.U(8.5);
        front.Rect(door - 14, 0, 28, 34, Pal.Green.Darker(0.1));
        front.Door(door, Pal.Wood[2], Pal.Green.Darker(0.2), 18, 26, twin: true, glass: true);
        front.LitSign(door, 36, "OPEN", Pal.Cream[5], 1, Pal.Green.Darker(0.2));
        s.Awning(a.X0 + 0.4, a.X0 + 6.2, a.Y1, 0.5, 33, 4, Pal.Green, Pal.White);
        s.Awning(a.X0 + 10.8, a.X0 + 16.6, a.Y1, 0.5, 33, 4, Pal.Green, Pal.White);
        Ladder(s, 1.4, a.Y1, 56, Pal.Wood[4]);
        Ladder(s, 2.0, a.Y1, 50, Pal.Metal[3]);
        s.Crate(3.4, 11.7, 0, 0.5);
        s.Crate(3.4, 11.7, 8, 0.4, Pal.Wood[3]);
        s.Barrel(5.2, 12.2);
        s.Barrel(5.9, 12.0, 0, Pal.Green);
        s.Tyres(11.0, 12.0, 4);
        foreach ((double x, Rgb c) in new[] { (12.4, Pal.Red), (12.8, Pal.Yellow), (13.2, Pal.Blue) })
        {
            s.Box(x, 11.8, 0, x + 0.3, 12.1, 7, c);
        }

        s.Pallet(14.0, 11.9, 0);
        s.Pallet(14.0, 11.9, 3);
        s.Box(14.2, 12.0, 6, 14.7, 12.4, 12, Pal.Concrete[4]);
        s.LampPost(17.2, 12.4, 40);
    }

    public static void Convenience(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material wall = Mats.Panels(Pal.Sage, 22, 22, 3.6);
        Bay ac = (f, u, v, w, h, floor, column) =>
        {
            Bays.Punched(Pal.Whitewash[4], 8, 11, 6, true)(f, u, v, w, h, floor, column);
            if ((floor + column) % 3 == 0)
            {
                f.Rect(u + 6, v + 1, 9, 4, Pal.Metal[3]);
                f.Rect(u + 6, v + 1, 9, 1, Pal.Metal[1]);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Plain(Pal.Whitewash[4]), Bays.None, 44, Pal.Red) { FloorH = 40, Margin = 4 },
            new Tier(10, 0, wall, ac, 22, Pal.Whitewash[4])
            {
                Margin = 6,
                Course = Pal.Sage[1],
                Soot = 0.08,
                Behind = z =>
                {
                    s.AcUnit(7.5, 2.0, z);
                    s.AcUnit(3.0, 2.0, z);
                    s.Post(9.0, 5.0, z, z + 40, Pal.Metal[3]);
                    s.Dot(9.0, 5.0, z + 41, 0, 0, Pal.Red);
                    s.Dish(5.0, 6.0, z, 5);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 0, front.Length, 40, Pal.Whitewash[4]);
        front.Rect(0, 29, front.Length, 11, Pal.Red);
        front.Rect(0, 29, front.Length, 1, Pal.White);
        front.Rect(4, 4, 62, 22, Pal.Iron[2]);
        front.Rect(5, 5, 60, 20, Pal.Glow);
        front.Rect(106, 4, 66, 22, Pal.Iron[2]);
        front.Rect(107, 5, 64, 20, Pal.Glow);
        foreach (int u in new[] { 8, 28, 48, 110, 130, 150 })
        {
            front.Rect(u, 5, 14, 2, Pal.Iron[3]);
            front.Rect(u, 13, 14, 2, Pal.Iron[3]);
            front.Rect(u + 1, 7, 3, 5, Pal.Orange);
            front.Rect(u + 5, 7, 3, 5, Pal.Blue);
            front.Rect(u + 9, 7, 3, 5, Pal.Yellow);
            front.Rect(u + 2, 15, 3, 5, Pal.Pink);
            front.Rect(u + 7, 15, 4, 5, Pal.Green);
        }

        int door = front.U(5.5);
        front.Rect(door - 12, 0, 24, 28, Pal.Iron[2]);
        front.Door(door, Pal.Metal[3], Pal.Iron[3], 18, 24, glass: true, twin: true);
        front.Neon(door, 38, "24 HOUR", Pal.White, 2);
        front.Neon(34, 24, "OPEN", Pal.Orange, 1);
        side.Rect(0, 29, side.Length, 11, Pal.Red);
        side.Rect(0, 29, side.Length, 1, Pal.White);
        side.Neon(side.Length / 2, 38, "24 HOUR", Pal.White, 2);
        side.Rect(10, 4, 70, 22, Pal.Iron[2]);
        side.Rect(11, 5, 68, 20, Pal.Glow);
        s.Blade(a.X0 + 10.6, a.Y1, 0.8, 44, 100, "OPEN", Pal.Black, Pal.Orange, 2);
        s.TrashCan(0.9, 10.2);
        s.Hydrant(10.3, 10.3);
        lot.Bush(1.5, 10.0, 0.7);
    }
}

/// <summary>Skyscrapers and civic buildings: bank, city hall, police, fire.</summary>
static class CityCivic
{
    public static void Bank(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(18, 13);
        Rgb steel = Pal.Metal[4];
        Material glass = Mats.Plain(Pal.Slate[1]);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.Stone, 111, 3.7, 16, 7), Bays.Arched(Pal.Stone[5], 14, 38, 8), 34, Pal.Stone[5]) { FloorH = 64, Margin = 6, Pier = Pal.Stone[4], Parapet = 5 },
            new Tier(20, 1.0, glass, Bays.Curtain(steel, Pal.Slate[4], 5), 12, Pal.Metal[5]) { Margin = 0, Soot = 0.05, Parapet = 3 },
            new Tier(8, 1.0, glass, Bays.Curtain(steel, Pal.Teal.Darker(0.3), 5), 12, Pal.Metal[5]) { Margin = 0, Soot = 0.04, Parapet = 3 },
            new Tier(4, 1.0, Mats.Plain(Pal.Slate[2]), Bays.Curtain(Pal.Gold.Darker(0.1), Pal.Slate[3], 6), 12, Pal.Gold)
            {
                Margin = 0,
                Parapet = 3,
                Behind = z =>
                {
                    Area top = a.Inset(4.6);
                    s.Box(top.X0 + 0.2, top.Y0 + 0.2, z, top.X1 - 0.2, top.Y1 - 0.2, z + 10, Pal.Slate[3]);
                    s.Pyramid(top.X0 + 0.6, top.Y0 + 0.6, top.X1 - 0.6, top.Y1 - 0.6, z + 10, 26, Pal.Metal);
                    s.Post(top.MidX, top.MidY, z + 36, z + 112, Pal.Metal[4], 2);
                    foreach (int up in new[] { 60, 84, 108 })
                    {
                        s.Dot(top.MidX, top.MidY, z + up, 0, 0, Pal.Glow);
                        s.Dot(top.MidX, top.MidY, z + up, 1, 0, Pal.Red);
                    }
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(8.5);
        front.Rect(door - 18, 0, 36, 46, Pal.Stone[3]);
        front.Door(door, Pal.Brass, Pal.Stone[5], 28, 34, twin: true, glass: true);
        front.Round(door, 46, 6, d => d > 5 ? Pal.Gold : Pal.Window);
        double[] columns = [4.1, 5.6, 7.1, 9.9, 11.4, 12.9];
        foreach (double x in columns)
        {
            Civic.Column(s, x, a.Y1 + 0.85, 3, 58);
        }

        s.Box(3.6, a.Y1 + 0.1, 58, 13.4, a.Y1 + 1.25, 66, Pal.Stone[4]);
        Face frieze = s.Front(a.Y1 + 1.25, 3.6, 13.4);
        frieze.Rect(0, 58, frieze.Length, 1, Pal.Stone[2]);
        frieze.Rect(0, 65, frieze.Length, 1, Pal.Stone[5]);
        frieze.TextCentred(frieze.Length / 2, 63, "CITY BANK", Pal.Wood[0], 1);
        s.GableY(3.6, a.Y1 + 0.1, 13.4, a.Y1 + 1.25, 66, 18, 0, Pal.Slate, Mats.Stucco(Pal.Stone, 112, 4.2));
        Face pediment = s.Front(a.Y1 + 1.25, 3.6, 13.4);
        pediment.Round(pediment.Length / 2, 74, 6, d => d > 5 ? Pal.Gold.Darker(0.2) : Pal.Gold);
        pediment.TextCentred(pediment.Length / 2, 76, "$", Pal.Wood[1]);
        s.Steps(3.8, 13.2, a.Y1 + 1.0, 2, 2, Pal.Stone[4]);
        side.Soot(0, 64, 11, 0.12);
        s.Lantern(3.2, 12.8, 20);
        s.Lantern(13.8, 12.8, 20);
        s.Flag(a.X0 + 15.4, a.Y1 + 1.2, 60, Pal.Red, Pal.White, Pal.Blue);
        lot.Bush(1.4, 12.3, 0.8);
        lot.Bush(16.6, 12.3, 0.8);
        s.TrashCan(16.0, 12.4);
        s.LampPost(0.9, 12.7, 40);
    }

    public static void PrintShop(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material brick = Mats.Brick(Pal.BarnRed, 121, 3.2);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.BarnRed, 122, 2.8), Bays.Shop(Pal.Iron[2], 20), 44, Pal.Stone[3]) { FloorH = 36, Margin = 4, Pier = Pal.Stone[3] },
            new Tier(4, 0, brick, Bays.Arched(Pal.Cream[4], 14, 30, 5), 28, Pal.Cream[4])
            {
                FloorH = 44,
                Margin = 4,
                Pier = Pal.Cream[3],
                Soot = 0.16,
                Behind = z =>
                {
                    s.Skylight(2.5, 2.5, z, 2.5, 1.5);
                    s.Skylight(6.0, 2.5, z, 2.5, 1.5);
                    s.Chimney(9.5, 2.0, z, z + 70, Pal.BarnRed);
                    s.AcUnit(8.0, 5.5, z);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(1.5, 6.5, a.Y1 - 1.2, z, 10, 22, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2, z + 28, "PRESS", Pal.Yellow, 3);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(5.5);
        front.Rect(door - 13, 0, 26, 32, Pal.Stone[3]);
        front.Door(door, Pal.Wood[1], Pal.Stone[4], 16, 26, twin: true, glass: true);
        front.LitSign(door, 33, "PRINT SHOP", Pal.Cream[5], 1, Pal.Black);
        s.Blade(a.X0 + 10.6, a.Y1, 0.8, 44, 122, "PRINT", Pal.Cream[5], Pal.Blood, 2, false);
        s.Awning(a.X0 + 0.4, a.X0 + 3.7, a.Y1, 0.4, 31, 3, Pal.Blue, Pal.White);
        s.Awning(a.X0 + 7.3, a.X0 + 10.2, a.Y1, 0.4, 31, 3, Pal.Blue, Pal.White);
        s.TrashCan(0.9, 10.2);
        s.Crate(10.2, 10.0, 0, 0.5, Pal.Wood[3]);
        s.Hydrant(5.7, 10.3);
    }

    public static void ParkingGarage(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Sidewalk, 0, 12.0, 22, 13);
        Area a = Towers.Frame(22, 13);
        Rgb[] carColors = [Pal.Red, Pal.Blue, Pal.White, Pal.Yellow, Pal.Teal, Pal.Metal[2], Pal.Black, Pal.Orange];
        Bay deck = (f, u, v, w, h, floor, column) =>
        {
            f.Rect(u, v, w, 4, Pal.Concrete[4]);
            f.Rect(u, v + 4, w, 5, Pal.Concrete[3]);
            f.Rect(u, v + 8, w, 1, Pal.Concrete[1]);
            f.Rect(u, v + 9, w, h - 10, Pal.Iron[0]);
            f.Rect(u, v + 9, 3, h - 10, Pal.Concrete[2]);
            f.Set(u + (w / 2), v + h - 2, Pal.Glow);
            uint hash = Dither.Hash(floor, column, 42);
            if (hash % 3 != 0)
            {
                Rgb c = carColors[hash / 3 % (uint)carColors.Length];
                f.Rect(u + 5, v + 11, 17, 4, c);
                f.Rect(u + 9, v + 15, 9, 3, c.Lighter(0.15));
                f.Rect(u + 10, v + 15, 3, 2, Pal.Iron[1]);
                f.Rect(u + 14, v + 15, 3, 2, Pal.Iron[1]);
                f.Rect(u + 6, v + 10, 3, 2, Pal.Black);
                f.Rect(u + 18, v + 10, 3, 2, Pal.Black);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Panels(Pal.Concrete, 24, 20, 3.4), Bays.None, 24, Pal.Concrete[5]) { FloorH = 40, Margin = 0 },
            new Tier(5, 0, Mats.Plain(Pal.Concrete[2]), deck, 24, Pal.Concrete[5])
            {
                FloorH = 24,
                Margin = 0,
                Soot = 0.12,
                Behind = z =>
                {
                    s.StairHut(2.0, 2.0, z, Mats.Panels(Pal.Concrete, 24, 20, 3.4), Pal.Asphalt);
                    s.StairHut(18.0, 2.5, z, Mats.Panels(Pal.Concrete, 24, 20, 3.4), Pal.Asphalt);
                    for (int n = 0; n < 6; n++)
                    {
                        s.Box(5.5 + (n * 2.0), 4.5, z, 6.6 + (n * 2.0), 5.1, z + 6, carColors[(n * 3) % carColors.Length]);
                        s.Box(5.7 + (n * 2.0), 4.55, z + 6, 6.4 + (n * 2.0), 5.05, z + 9, carColors[(n * 3) % carColors.Length].Lighter(0.15));
                    }
                },
                Front = z =>
                {
                    for (int n = 0; n < 4; n++)
                    {
                        s.Box(3.0 + (n * 2.2), 8.6, z, 4.1 + (n * 2.2), 9.2, z + 6, carColors[(n * 5 + 1) % carColors.Length]);
                        s.Box(3.2 + (n * 2.2), 8.65, z + 6, 3.9 + (n * 2.2), 9.15, z + 9, carColors[(n * 5 + 1) % carColors.Length].Lighter(0.15));
                    }

                    s.LampPost(19.0, 8.8, 26);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 0, front.Length, 3, Pal.Concrete[1]);
        foreach (int u in new[] { 22, 66, 250, 294 })
        {
            front.RollDoor(u, 0, 36, 26, Pal.Orange.Darker(0.1), lights: true);
        }

        int door = front.U(10.5);
        front.Rect(door - 18, 0, 36, 30, Pal.Concrete[4]);
        front.Door(door, Pal.Metal[3], Pal.Iron[3], 24, 24, glass: true, twin: true);
        front.LitSign(door, 31, "AUTO REPAIR", Pal.Yellow, 1, Pal.Black);
        front.Rect(0, 38, front.Length, 2, Pal.Yellow.Darker(0.1));
        front.TextCentred(front.Length / 2, 36, "PARKING", Pal.Glow, 1);
        side.Rect(0, 38, side.Length, 2, Pal.Yellow.Darker(0.1));
        for (int n = 0; n < 120; n++)
        {
            int u = 12 + n;
            int v = 40 + (n * 100 / 120);
            side.Rect(u, v, 2, 2, Pal.Concrete[5]);
            side.Rect(u, v - 2, 1, 2, Pal.Concrete[1]);
        }

        s.Blade(a.X0 + 17.0, a.Y1, 0.9, 52, 108, "P", Pal.Blue, Pal.White, 3, true);
        s.Tyres(10.2, 12.4, 3);
        s.Tyres(11.0, 12.4, 2);
        s.LampPost(0.9, 12.6, 40);
        s.LampPost(21.0, 12.6, 40);
    }

    public static void Nightclub(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(_ => Pal.Blood, 6.6, 11.6, 8.4, 12.9);
        Area a = Towers.Frame(16, 13);
        Material black = Mats.Panels(Pal.BlackStone, 24, 22, 3.2);
        Rgb[] neon = [Pal.Pink, Pal.Sky, Pal.Violet, Pal.Green.Lighter(0.4)];
        Bay slit = (f, u, v, w, h, floor, column) =>
        {
            f.Window(u + 8, v + 6, 7, 10, Pal.BlackStone[4], cross: false);
            Rgb c = neon[(floor + column) % 4];
            f.Rect(u, v + 1, 1, h - 2, Pal.Glow);
            f.Rect(u + 1, v + 1, 1, h - 2, c);
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, black, Bays.None, 24, Pal.Violet) { FloorH = 38, Margin = 0 },
            new Tier(8, 0, black, slit, 24, Pal.Violet)
            {
                Margin = 0,
                Soot = 0.04,
                Behind = z =>
                {
                    s.AcUnit(3.0, 3.0, z);
                    s.AcUnit(5.0, 3.0, z);
                    s.Drum(3.0, 7.0, 6, z, z + 8, Pal.Iron[2]);
                    s.Drum(12.0, 7.0, 6, z, z + 8, Pal.Iron[2]);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(4.5, 11.5, a.Y1 - 1.2, z, 8, 34, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2, z + 38, "CLUB", Pal.Pink, 4);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(7.5);
        front.Rect(door - 22, 0, 44, 34, Pal.BlackStone[2]);
        front.Door(door, Pal.Blood, Pal.Violet, 24, 26, twin: true);
        s.Canopy(a.X0 + 5.6, a.X0 + 9.4, a.Y1, a.Y1 + 1.2, 30, Pal.Black, Pal.Pink);
        Face marquee = s.Front(a.Y1 + 1.2, a.X0 + 5.6, a.X0 + 9.4);
        for (int u = 2; u < marquee.Length; u += 4)
        {
            marquee.Raw(u, 31, u % 8 == 2 ? Pal.Glow : Pal.Yellow);
        }

        foreach (double x in new[] { 6.2, 7.0, 7.8, 8.6 })
        {
            s.Post(x, 12.7, 0, 9, Pal.Gold, 1);
        }

        s.Line(6.2, 12.7, 8, 7.0, 12.7, 6, Pal.Blood);
        s.Line(7.0, 12.7, 6, 7.8, 12.7, 8, Pal.Blood);
        s.Line(7.8, 12.7, 8, 8.6, 12.7, 6, Pal.Blood);
        for (int u = 8; u < 232; u += 48)
        {
            front.Rect(u, 40, 2, 130, Pal.Glow);
            front.Rect(u + 2, 40, 2, 130, neon[(u / 48) % 4]);
        }

        front.Neon(55, 100, "NIGHT", Pal.Sky, 2);
        front.Neon(176, 150, "DANCE", Pal.Violet, 2);
        for (int u = 10; u < 160; u += 40)
        {
            side.Rect(u, 40, 2, 120, Pal.Glow);
            side.Rect(u + 2, 40, 2, 120, neon[(u / 40 + 1) % 4]);
        }

        side.Neon(80, 120, "LIVE", Pal.Pink, 3);
        lot.Before.Beam(a.X0 + 3.0, a.Y0 + 7.0, 180, -50, -260, 18, Pal.PaleViolet);
        lot.Before.Beam(a.X0 + 12.0, a.Y0 + 7.0, 180, 90, -260, 18, Pal.Sky);
        s.Lantern(4.2, 12.6, 18, Pal.Gold);
        s.Lantern(10.8, 12.6, 18, Pal.Gold);
    }

    public static void CityHall(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Pavers);
        lot.Patch(Paving.Sidewalk, 0, 12.4, 26, 13);
        Area a = Towers.Frame(26, 13);
        Material stone = Mats.Ashlar(Pal.Stone, 131, 3.8, 16, 7);
        Area centre = new(8.0, 1.0, 17.0, 11.0);
        Area tower = centre.Inset(1.6);
        Area belfry = tower.Inset(0.6);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 132, 3.4, 14, 6), Bays.Arched(Pal.Stone[5], 12, 26, 6), 28, Pal.Stone[5]) { FloorH = 44, Margin = 6, Pier = Pal.Stone[4] },
            new Tier(7, 0, stone, Bays.Punched(Pal.Stone[5], 10, 14, 4, true, Pal.Stone[4]), 24, Pal.Stone[5])
            {
                Margin = 6,
                Pier = Pal.Stone[4],
                Course = Pal.Stone[2],
                Soot = 0.1,
                Behind = z => s.Stack(centre, z,
                [
                    new Tier(3, 0, stone, Bays.Arched(Pal.Stone[5], 10, 16, 3), 24, Pal.Stone[5]) { FloorH = 28, Margin = 6, Pier = Pal.Stone[4], Parapet = 3 },
                    new Tier(4, 1.6, Mats.Ashlar(Pal.Stone, 133, 4.0, 14, 6), Bays.Arched(Pal.Stone[5], 8, 14, 3), 22, Pal.Stone[5]) { FloorH = 24, Margin = 4, Parapet = 3, Soot = 0.06 },
                    new Tier(1, 0.6, Mats.Stucco(Pal.Whitewash, 134, 4.0), Bays.Arched(Pal.Stone[3], 7, 20, 6, Pal.Black), 14, Pal.Stone[5])
                    {
                        FloorH = 34,
                        Margin = 3,
                        Parapet = 3,
                        Behind = zz =>
                        {
                            s.Pyramid(belfry.X0 + 0.2, belfry.Y0 + 0.2, belfry.X1 - 0.2, belfry.Y1 - 0.2, zz, 50, Pal.Copper);
                            s.Post(belfry.MidX, belfry.MidY, zz + 50, zz + 74, Pal.Gold, 1);
                            s.Flag(belfry.MidX, belfry.MidY, 24, Pal.Red, Pal.White, Pal.Blue, zz + 50);
                        },
                    },
                ]),
            },
        ]);

        int towerBase = 44 + (7 * 22) + 4 + (3 * 28) + 3;
        Face clockFace = s.Front(tower.Y1, tower.X0, tower.X1);
        clockFace.Clock(clockFace.Length / 2, towerBase + 52, 12);
        Face clockSide = s.SideFace(tower.X1, tower.Y0, tower.Y1);
        clockSide.Clock(clockSide.Length / 2, towerBase + 52, 12);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(12.5);
        front.Rect(door - 14, 0, 28, 38, Pal.Stone[5]);
        front.Door(door, Pal.Wood[2], Pal.Stone[2], 18, 30, twin: true);
        front.Arch(door - 8, 32, 16, 8, Pal.Stone[2]);
        for (int k = 0; k < 8; k++)
        {
            Civic.Column(s, 8.5 + (k * 1.143), 12.3, 3, 68, 4.5);
        }

        s.Box(8.1, 11.6, 68, 17.0, 12.7, 76, Pal.Stone[4]);
        Face frieze = s.Front(12.7, 8.1, 17.0);
        frieze.Rect(0, 68, frieze.Length, 1, Pal.Stone[2]);
        frieze.Rect(0, 75, frieze.Length, 1, Pal.Stone[5]);
        frieze.TextCentred(frieze.Length / 2, 74, "CITY HALL", Pal.Wood[0], 1);
        s.GableY(8.1, 11.6, 17.0, 12.7, 76, 26, 0, Pal.Slate, Mats.Stucco(Pal.Stone, 135, 4.3));
        Face pediment = s.Front(12.7, 8.1, 17.0);
        pediment.Round(pediment.Length / 2, 88, 6, d => d > 5 ? Pal.Gold : Pal.Window);
        s.Steps(7.8, 17.3, 12.5, 2, 2, Pal.Stone[4]);
        s.Flag(a.X0 + 5.8, 12.6, 78, Pal.Red, Pal.White, Pal.Blue);
        s.Flag(a.X0 + 18.8, 12.6, 78, Pal.Blue, Pal.Gold, Pal.Red);
        side.Soot(0, 100, 13, 0.12);
        s.Lantern(7.2, 12.8, 20);
        s.Lantern(17.8, 12.8, 20);
        s.Bench(2.0, 12.4);
        s.Bench(21.0, 12.4);
        lot.Bush(1.0, 12.3, 0.7);
        lot.Bush(24.5, 12.3, 0.7);
    }

    public static void PoliceHq(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Asphalt, 0, 12.2, 24, 13);
        Area a = Towers.Frame(24, 13);
        Material panels = Mats.Panels(Pal.Concrete, 20, 22, 3.6);
        Bay barred = (f, u, v, w, h, floor, column) =>
        {
            f.Window(u + 6, v + 5, 11, 12, Pal.Blue.Darker(0.2), cross: false);
            for (int i = 3; i < 11; i += 3)
            {
                f.Rect(u + 6 + i, v + 5, 1, 12, Pal.Metal[3]);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.TanBrick, 141, 3.2), Bays.Shop(Pal.Blue.Darker(0.2), 20), 40, Pal.Blue) { FloorH = 36, Margin = 4 },
            new Tier(3, 0, panels, barred, 24, Pal.Blue) { Margin = 4, Course = Pal.Concrete[1], Soot = 0.1 },
            new Tier(10, 2.0, panels, Bays.Ribbon(Pal.Blue.Darker(0.2), Pal.BlueSiding[2], 12), 20, Pal.Blue)
            {
                Margin = 4,
                Soot = 0.08,
                Behind = z =>
                {
                    s.AcUnit(4.0, 3.5, z);
                    s.AcUnit(5.5, 3.5, z);
                    s.Dish(17.5, 4.0, z, 7);
                    s.Mast(11.5, 5.0, z, 80);
                    s.StairHut(15.0, 2.5, z, panels, Pal.Asphalt);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(11.5);
        front.Rect(door - 24, 0, 48, 36, Pal.Blue.Darker(0.15));
        front.Door(door, Pal.Metal[4], Pal.Blue.Darker(0.3), 26, 26, twin: true, glass: true);
        front.Round(door, 52, 8, d => d > 7 ? Pal.Gold.Darker(0.2) : d > 5 ? Pal.Gold : Pal.Blue);
        front.Rect(door - 2, 52, 5, 1, Pal.Gold.Lighter(0.3));
        front.Rect(door, 49, 1, 6, Pal.Gold.Lighter(0.3));
        front.Sign(door, 62, "POLICE HQ", Pal.Blue, Pal.White, 1);
        s.Steps(a.X0 + 10.0, a.X0 + 12.0, a.Y1, 2, 2, Pal.Concrete[3]);
        foreach (double x in new[] { 8.4, 14.6 })
        {
            s.Post(x, 12.2, 0, 22, Pal.Iron[2], 2);
            Pt p = s.P(x, 12.2, 26);
            for (int i = -4; i <= 4; i++)
            {
                for (int j = -4; j <= 4; j++)
                {
                    int r = (i * i) + (j * j);
                    if (r <= 18)
                    {
                        s.Canvas.Set((int)p.X + i, (int)p.Y + j, r <= 4 ? Pal.Glow : i + j < -1 ? Rgb.Of(130, 180, 224) : Rgb.Of(62, 110, 190));
                    }
                }
            }
        }

        s.Flag(a.X0 + 21.0, 12.4, 62, Pal.Red, Pal.White, Pal.Blue);
        foreach (double x in new[] { 3.0, 3.8, 4.6, 5.4, 6.2 })
        {
            s.Drum(x, 12.4, 2.5, 0, 9, Pal.Blue);
        }

        lot.Bush(1.4, 12.0, 0.7);
        lot.Bush(22.6, 12.0, 0.7);
    }

    public static void FireStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0, 11.9, 20, 13);
        Area main = new(0.5, 0.5, 15.5, 11.5);
        Material brick = Mats.Brick(Pal.BarnRed, 151, 3.2);
        s.Stack(main, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.BarnRed, 152, 2.9), Bays.None, 24, Pal.Stone[4]) { FloorH = 50, Margin = 0 },
            new Tier(3, 0, brick, Bays.Punched(Pal.Stone[4], 9, 12, 5, true, Pal.Stone[3]), 24, Pal.Stone[4])
            {
                Margin = 6,
                Soot = 0.14,
                Behind = z =>
                {
                    s.AcUnit(2.0, 2.0, z);
                    s.AcUnit(4.0, 2.0, z);
                    s.VentPipe(8.0, 3.0, z);
                    s.Skylight(10.0, 2.0, z, 2.0, 1.5);
                },
            },
        ]);

        Area hose = new(15.5, 5.0, 19.5, 11.5);
        s.Stack(hose, 0,
        [
            new Tier(11, 0, brick, Bays.Alternate(Bays.Arched(Pal.Stone[4], 8, 12, 4, Pal.Black), Bays.Punched(Pal.Stone[4], 8, 12, 5, false)), 32, Pal.Stone[4])
            {
                Margin = 8,
                Soot = 0.16,
                Parapet = 3,
                Behind = z =>
                {
                    s.Pyramid(hose.X0 + 0.1, hose.Y0 + 0.1, hose.X1 - 0.1, hose.Y1 - 0.1, z, 36, Pal.RedRoof);
                    s.Post(hose.MidX, hose.MidY, z + 36, z + 56, Pal.Gold, 1);
                    s.Dot(hose.MidX, hose.MidY, z + 57, 0, 0, Pal.Red);
                },
            },
        ]);

        Face front = s.Front(main.Y1, main.X0, main.X1);
        foreach (int c in new[] { 36, 88, 200 })
        {
            front.Rect(c - 21, 0, 42, 41, Pal.Stone[4]);
            front.Arch(c - 18, 0, 36, 36, Pal.Stone[3], Pal.Red);
            front.Fill(c - 18, 0, 36, 30, (i, j) => j % 6 == 5 ? Pal.Red.Darker(0.3) : i % 18 == 0 ? Pal.Red.Darker(0.35) : Pal.Red);
            for (int i = 3; i < 33; i += 8)
            {
                front.Rect(c - 18 + i, 20, 5, 5, Pal.Window);
            }
        }

        int door = front.U(9.5);
        front.Rect(door - 14, 0, 28, 36, Pal.Stone[4]);
        front.Door(door, Pal.Red.Darker(0.15), Pal.Stone[4], 18, 28, glass: true);
        front.Sign(door, 66, "FIRE DEPT", Pal.Whitewash[5], Pal.Blood, 2, Pal.Gold);
        front.Round(door, 56, 6, d => d > 5 ? Pal.Gold.Darker(0.2) : Pal.Gold);
        s.Steps(main.X0 + 8.4, main.X0 + 10.6, main.Y1, 1, 2, Pal.Stone[4]);
        s.Lantern(7.6, 12.2, 20, Pal.Red.Darker(0.3));
        s.Hydrant(1.0, 12.2);
        s.Hydrant(14.2, 12.4);
        s.Flag(18.5, 12.4, 60, Pal.Red, Pal.White, Pal.Blue);
        s.TrashCan(19.0, 12.0);
    }
}

/// <summary>The cathedral, university, library, hospital and post office.</summary>
static class CityInstitutions
{
    private static readonly string[] Eagle =
    [
        "..#.......#..",
        "..##.....##..",
        ".####.#.####.",
        "#############",
        "##.#######.##",
        "...#######...",
        "....#####....",
        ".....###.....",
        "....##.##....",
    ];

    private static void Rose(Face f, int uc, int vc, int r, Rgb stone)
    {
        for (int i = -r; i <= r; i++)
        {
            for (int j = -r; j <= r; j++)
            {
                double d = Math.Sqrt((i * i) + (j * j));
                if (d > r + 0.35)
                {
                    continue;
                }

                int spoke = (int)Math.Floor((Math.Atan2(j, i) + Math.PI) / (Math.PI / 6));
                double angle = ((Math.Atan2(j, i) + Math.PI) / (Math.PI / 6)) - spoke;
                Rgb c = d > r - 2 ? stone : d < 3 ? Pal.Gold : d > 8 && d < 9.4 ? stone : angle < 0.12 ? stone : (spoke + (d > 8.5 ? 1 : 0)) % 2 == 0 ? Pal.Window : Pal.Blue.Darker(0.25);
                f.Set(uc + i, vc + j, c);
            }
        }

        foreach ((int di, int dj, Rgb col) in new[] { (5, 5, Pal.Red), (-5, 5, Pal.Blue), (5, -5, Pal.Blue), (-5, -5, Pal.Red), (0, 6, Pal.Gold), (0, -6, Pal.Gold), (6, 0, Pal.Gold), (-6, 0, Pal.Gold) })
        {
            f.Rect(uc + di - 1, vc + dj - 1, 2, 2, col);
        }
    }

    public static void Cathedral(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Lawn, true);
        lot.Patch(Paving.Pavers, 8.6, 24.5, 12.4, 26.0);
        lot.Patch(Paving.Sidewalk, 0, 25.4, 22, 26);
        lot.Tree(0.9, 8.0, Nature.Oak, 1.0, false);
        lot.Tree(21.0, 6.0, Nature.Oak, 1.0, false);
        lot.Tree(0.9, 21.0, Nature.Oak, 0.9, true);
        lot.Tree(21.0, 22.0, Nature.Oak, 0.9, true);
        Material stone = Mats.Ashlar(Pal.GreyStone, 161, 3.7, 14, 7);
        Material pale = Mats.Ashlar(Pal.Stone, 162, 3.9, 12, 6);
        const double fy = 24.5;
        Area leftTower = new(1.5, 19.0, 5.5, fy);
        Area rightTower = new(15.5, 19.0, 19.5, fy);

        void Tower(Area t)
        {
            s.Block(t.X0, t.Y0, t.X1, t.Y1, 0, 230, stone);
            s.Block(t.X0 + 0.25, t.Y0 + 0.25, t.X1 - 0.25, t.Y1 - 0.25, 230, 282, pale);
            s.Pyramid(t.X0 + 0.15, t.Y0 + 0.15, t.X1 - 0.15, t.Y1 - 0.15, 282, 150, Pal.Slate);
            s.Cross(t.MidX, t.MidY, 432, Pal.Gold, 14);
            foreach ((double x, double y) in new[] { (t.X0 + 0.1, t.Y1 - 0.1), (t.X1 - 0.1, t.Y1 - 0.1), (t.X1 - 0.1, t.Y0 + 0.1) })
            {
                s.Box(x - 0.15, y - 0.15, 230, x + 0.15, y + 0.15, 250, Pal.Stone[4]);
                s.Pyramid(x - 0.18, y - 0.18, x + 0.18, y + 0.18, 250, 18, Pal.Slate);
            }
        }

        Tower(leftTower);
        s.Block(5.5, 1.0, 15.5, fy, 0, 120, pale);
        s.GableY(5.5, 1.0, 15.5, fy, 120, 54, 0, Pal.Slate, pale);
        s.Box(9.6, 11.1, 150, 11.4, 12.9, 176, Pal.Stone[3]);
        s.Pyramid(9.5, 11.0, 11.5, 13.0, 176, 80, Pal.Slate);
        s.Cross(10.5, 12.0, 256, Pal.Gold, 14);

        s.Block(15.5, 3.0, 18.0, 19.0, 0, 68, stone);
        s.Slope([new V3(15.5, 3, 82), new V3(18, 3, 68), new V3(18, 19, 68), new V3(15.5, 19, 82)], 82 + (5.6 * 15.5), -5.6, 0, hit =>
            Dither.Pick(Pal.Slate, 2.6 - ((int)Math.Floor((hit.Gy * 6) + 100) % 2 == 0 ? 0.7 : 0), hit.X, hit.Y));
        Face nave = s.SideFace(15.5, 1.0, fy);
        Face aisle = s.SideFace(18.0, 3.0, 19.0);
        for (int k = 0; k < 7; k++)
        {
            double yb = 4.0 + (k * 2.25);
            int uc = (int)Math.Round((19.0 - (yb + 1.125)) * 16);
            aisle.Arch(uc - 6, 14, 12, 34, Pal.Stone[5], Pal.Window, false);
            aisle.Rect(uc - 5, 30, 10, 1, Pal.Stone[5]);
            int nu = (int)Math.Round((fy - (yb + 1.125)) * 16);
            nave.Arch(nu - 5, 90, 10, 24, Pal.Stone[5]);
            s.Box(18.0, yb, 0, 18.55, yb + 0.35, 78, Pal.Stone[4]);
            s.Pyramid(18.0, yb, 18.55, yb + 0.35, 78, 10, Pal.Stone);
            for (int t = -1; t <= 1; t++)
            {
                s.Line(18.4, yb + 0.17, 76 + t, 15.6, yb + 0.17, 114 + t, t == 0 ? Pal.Stone[3] : Pal.Stone[1]);
            }

            s.Box(15.45, yb, 108, 15.95, yb + 0.35, 126, Pal.Stone[4]);
            s.Pyramid(15.45, yb, 15.95, yb + 0.35, 126, 12, Pal.Slate);
        }

        aisle.Rect(0, 66, aisle.Length, 2, Pal.Stone[5]);
        Tower(rightTower);

        Face front = s.Front(fy, 1.5, 19.5);
        Face rs = s.SideFace(19.5, 19.0, fy);
        int door = front.U(10.5);
        front.Rect(door - 14, 0, 28, 40, Pal.Stone[5]);
        front.Door(door, Pal.Wood[1], Pal.Stone[4], 22, 34, twin: true);
        front.Arch(door - 11, 35, 22, 22, Pal.Stone[5]);
        foreach (int c in new[] { door - 48, door + 48 })
        {
            front.Arch(c - 9, 0, 18, 40, Pal.Stone[5], Pal.Wood[1], false);
            front.Arch(c - 5, 62, 10, 40, Pal.Stone[5]);
        }

        Rose(front, door, 146, 15, Pal.Stone[5]);
        front.Rect(64, 118, 160, 2, Pal.Stone[5]);
        front.Rect(0, 228, 64, 2, Pal.Stone[5]);
        front.Rect(224, 228, 64, 2, Pal.Stone[5]);
        foreach (int tc in new[] { 32, 256 })
        {
            front.Arch(tc - 5, 30, 10, 28, Pal.Stone[5]);
            front.Arch(tc - 5, 80, 10, 36, Pal.Stone[5]);
            front.Arch(tc - 5, 140, 10, 36, Pal.Stone[5]);
            front.Arch(tc - 8, 232, 6, 38, Pal.Stone[5], Pal.Black, false);
            front.Arch(tc + 2, 232, 6, 38, Pal.Stone[5], Pal.Black, false);
            front.Rect(0 + (tc - 32), 190, 64, 2, Pal.Stone[5]);
            front.Rect(0 + (tc - 32), 70, 64, 1, Pal.Stone[3]);
        }

        rs.Arch(30, 40, 10, 34, Pal.Stone[5]);
        rs.Arch(30, 110, 10, 36, Pal.Stone[5]);
        rs.Arch(30, 232, 8, 38, Pal.Stone[5], Pal.Black, false);
        rs.Arch(48, 232, 8, 38, Pal.Stone[5], Pal.Black, false);
        rs.Rect(0, 190, rs.Length, 2, Pal.Stone[5]);
        foreach ((double x, double y) in new[] { (1.2, 24.2), (5.5, 24.2), (15.5, 24.2), (19.5, 24.2) })
        {
            s.Box(x - 0.3, y, 0, x + 0.3, y + 0.5, 150, Pal.Stone[3]);
            s.Pyramid(x - 0.3, y, x + 0.3, y + 0.5, 150, 16, Pal.Slate);
        }

        s.Steps(8.3, 12.7, 24.8, 2, 2, Pal.Stone[4]);
        s.Lantern(8.0, 25.5, 18, Pal.Iron[2]);
        s.Lantern(13.0, 25.5, 18, Pal.Iron[2]);
        lot.Bush(3.0, 25.2, 0.7);
        lot.Bush(18.0, 25.2, 0.7);
        lot.Bush(1.0, 25.2, 0.6);
    }

    public static void University(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Lawn, 0.6, 12.0, 8.6, 12.9, true);
        lot.Patch(Paving.Lawn, 16.4, 12.0, 25.4, 12.9, true);
        Area a = Towers.Frame(26, 13);
        Material brick = Mats.Brick(Pal.Brick, 171, 3.1);
        Material gate = Mats.Ashlar(Pal.Stone, 172, 3.9, 14, 6);
        Area centre = new(9.0, 1.5, 16.0, 11.3);
        Area c2 = centre.Inset(0.5);
        int wingTop = 44 + (6 * 24);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 173, 3.4, 14, 6), Bays.Arched(Pal.Stone[4], 10, 22, 6), 28, Pal.Stone[4]) { FloorH = 44, Margin = 6, Pier = Pal.Stone[3] },
            new Tier(6, 0, brick, Bays.Both(Bays.Punched(Pal.Stone[4], 9, 14, 4, true, Pal.Stone[3]), (f, u, v, w, h, fl, c) => f.Rect(u + 4, v + 19, 12, 1, Pal.Stone[2])), 24, Pal.Stone[4])
            {
                Margin = 6,
                Pier = Pal.Stone[3],
                Soot = 0.12,
                Behind = z =>
                {
                    s.AcUnit(2.0, 3.0, z);
                    s.AcUnit(3.5, 3.0, z);
                    s.Skylight(20.0, 3.0, z, 2.5, 1.5);
                    s.Chimney(23.0, 4.0, z, z + 30, Pal.Brick);
                    s.Stack(centre, z,
                    [
                        new Tier(5, 0, Mats.Brick(Pal.Brick, 174, 3.2), Bays.Both(Bays.Arched(Pal.Stone[4], 9, 16, 4), (f, u, v, w, h, fl, c) => f.Rect(u + 3, v + 1, 14, 2, Pal.Stone[3])), 28, Pal.Stone[5]) { FloorH = 24, Margin = 0, Pier = Pal.Stone[3], Parapet = 3 },
                        new Tier(1, 0.5, gate, Bays.Arched(Pal.Stone[4], 8, 20, 4, Pal.Black), 28, Pal.Stone[5])
                        {
                            FloorH = 44,
                            Margin = 0,
                            Parapet = 5,
                            Behind = zz =>
                            {
                                foreach ((double x, double y) in new[] { (c2.X0 + 0.45, c2.Y0 + 0.45), (c2.X1 - 0.45, c2.Y0 + 0.45) })
                                {
                                    s.Box(x - 0.4, y - 0.4, zz, x + 0.4, y + 0.4, zz + 34, Pal.Stone[4]);
                                    s.Pyramid(x - 0.45, y - 0.45, x + 0.45, y + 0.45, zz + 34, 22, Pal.Copper);
                                }
                            },
                            Front = zz =>
                            {
                                foreach ((double x, double y) in new[] { (c2.X0 + 0.45, c2.Y1 - 0.45), (c2.X1 - 0.45, c2.Y1 - 0.45) })
                                {
                                    s.Box(x - 0.4, y - 0.4, zz, x + 0.4, y + 0.4, zz + 34, Pal.Stone[4]);
                                    s.Pyramid(x - 0.45, y - 0.45, x + 0.45, y + 0.45, zz + 34, 22, Pal.Copper);
                                }

                                s.Flag(c2.MidX, c2.MidY, 40, Pal.Blood, Pal.Gold, Pal.Blood, zz);
                            },
                        },
                    ]);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int gateU = front.U(centre.X0);
        int gateW = front.U(centre.X1) - gateU;
        front.Part(gateU, 0, gateW, wingTop, gate);
        front.Rect(gateU, 0, 3, wingTop, Pal.Stone[5]);
        front.Rect(gateU + gateW - 3, 0, 3, wingTop, Pal.Stone[5]);
        for (int k = 1; k < 7; k++)
        {
            front.Rect(gateU, 44 + ((k - 1) * 24) + 22, gateW, 2, Pal.Stone[5]);
            for (int j = 0; j < 4; j++)
            {
                if (k > 1)
                {
                    front.Arch(gateU + 11 + (j * 25), 44 + ((k - 1) * 24) + 4, 8, 14, Pal.Stone[4]);
                }
            }
        }

        int door = front.U(12.5);
        front.Rect(door - 24, 0, 48, 48, Pal.Stone[5]);
        front.Arch(door - 20, 4, 40, 40, Pal.Stone[4], Pal.Wood[0], false);
        front.Door(door, Pal.Wood[1], Pal.Stone[3], 24, 28, twin: true);
        front.Arch(door - 10, 32, 20, 14, Pal.Stone[3]);
        int clockBase = wingTop + 120;
        Face belfry = s.Front(c2.Y1, c2.X0, c2.X1);
        belfry.Clock(belfry.Length / 2, clockBase + 22, 10);
        Face belfrySide = s.SideFace(c2.X1, c2.Y0, c2.Y1);
        belfrySide.Clock(belfrySide.Length / 2, clockBase + 22, 10);
        foreach (int u in new[] { 46, 102, 326, 382 })
        {
            front.Banner(u, 44, 11, 24, Pal.Blood, false);
        }

        front.LitSign(door, 54, "CITY UNIVERSITY", Pal.Cream[5], 1, Pal.Gold.Darker(0.2));
        s.Steps(a.X0 + 11.4, a.X0 + 13.6, a.Y1, 2, 2, Pal.Stone[4]);
        s.Lantern(10.0, 12.7, 18, Pal.Iron[2]);
        s.Lantern(15.0, 12.7, 18, Pal.Iron[2]);
        lot.Tree(2.0, 12.4, Nature.Autumn, 0.8);
        lot.Tree(23.8, 12.4, Nature.Autumn, 0.8);
        lot.Bush(5.0, 12.4, 0.7);
        lot.Bush(20.0, 12.4, 0.7);
        s.Bench(6.3, 12.5);
        s.Bench(18.0, 12.5);
    }

    public static void Library(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(20, 13);
        Material stone = Mats.Ashlar(Pal.Stone, 181, 3.9, 16, 7);
        Area centre = new(5.5, 2.0, 13.5, 10.5);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 182, 3.4, 14, 6), Bays.Arched(Pal.Stone[5], 10, 18, 6), 28, Pal.Stone[5]) { FloorH = 36, Margin = 6, Pier = Pal.Stone[4] },
            new Tier(3, 0, stone, Bays.Arched(Pal.Stone[5], 14, 26, 6), 28, Pal.Stone[5]) { FloorH = 40, Margin = 6, Pier = Pal.Stone[5], Soot = 0.08 },
            new Tier(1, 0, stone, Bays.Punched(Pal.Stone[5], 8, 9, 5, false), 28, Pal.Stone[5])
            {
                FloorH = 24,
                Margin = 6,
                Pier = Pal.Stone[4],
                Behind = z =>
                {
                    s.Stack(centre, z, [new Tier(1, 0, stone, Bays.Arched(Pal.Stone[5], 12, 20, 6), 32, Pal.Stone[5])
                    {
                        FloorH = 38,
                        Margin = 4,
                        Pier = Pal.Stone[5],
                        Parapet = 3,
                        Behind = zz =>
                        {
                            s.Drum(centre.MidX, centre.MidY, 60, zz, zz + 4, Pal.Stone[4], Pal.Stone[3]);
                            s.Dome(centre.MidX, centre.MidY, 54, zz + 4, Pal.Copper);
                            s.Post(centre.MidX, centre.MidY, zz + 50, zz + 74, Pal.Gold, 1);
                            s.Disc(centre.MidX, centre.MidY, zz + 62, 2.5, (_, _, _) => Pal.Gold);
                        },
                    }]);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(9.5);
        front.Rect(door - 14, 0, 28, 40, Pal.Stone[5]);
        front.Door(door, Pal.Wood[1], Pal.Stone[4], 20, 30, twin: true, glass: true);
        front.Arch(door - 11, 33, 22, 18, Pal.Stone[5]);
        double[] columns = [6.1, 7.4, 8.7, 10.3, 11.6, 12.9];
        foreach (double x in columns)
        {
            Civic.Column(s, x, 12.3, 3, 112, 4.0);
        }

        s.Box(5.6, 11.5, 112, 13.4, 12.7, 120, Pal.Stone[4]);
        Face frieze = s.Front(12.7, 5.6, 13.4);
        frieze.Rect(0, 112, frieze.Length, 1, Pal.Stone[2]);
        frieze.Rect(0, 119, frieze.Length, 1, Pal.Stone[5]);
        frieze.TextCentred(frieze.Length / 2, 118, "CENTRAL LIBRARY", Pal.Wood[0], 1);
        s.GableY(5.6, 11.5, 13.4, 12.7, 120, 20, 0, Pal.Slate, Mats.Stucco(Pal.Stone, 183, 4.3));
        Face pediment = s.Front(12.7, 5.6, 13.4);
        pediment.Round(pediment.Length / 2, 130, 5, d => d > 4 ? Pal.Gold : Pal.Window);
        s.Steps(5.4, 13.6, 12.5, 2, 2, Pal.Stone[4]);
        s.Lantern(4.6, 12.8, 20);
        s.Lantern(14.4, 12.8, 20);
        s.Lantern(a.X0 + 17.8, 12.8, 20);
        lot.Bush(1.3, 12.4, 0.8);
        lot.Bush(2.4, 12.4, 0.7);
        lot.Bush(17.5, 12.4, 0.8);
        s.Bench(16.0, 12.5);
    }

    public static void Hospital(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        lot.Patch(Paving.Asphalt, 0.5, 12.0, 8.5, 13.0);
        Area a = Towers.Frame(26, 13);
        Material white = Mats.Stucco(Pal.Whitewash, 191, 4.0);
        Rgb teal = Pal.Teal;
        Area tower = new(a.X0 + 5.0, a.Y0 + 1.0, a.X1 - 5.0, a.Y1 - 1.5);
        s.Stack(a, 0,
        [
            new Tier(1, 0, white, Bays.Shop(Pal.Whitewash[4], 22), 40, teal) { FloorH = 40, Margin = 4, Pier = Pal.Whitewash[5] },
            new Tier(2, 0, white, Bays.Ribbon(teal.Darker(0.1), Pal.Whitewash[4], 12), 20, teal) { Margin = 4, Soot = 0.04, Behind = z =>
            {
                s.AcUnit(1.5, 3.0, z);
                s.AcUnit(3.0, 3.0, z);
                s.AcUnit(21.0, 3.0, z);
                s.AcUnit(22.5, 3.0, z);
            }, },
            new Tier(13, 1.0, white, Bays.Ribbon(teal.Darker(0.1), Pal.Whitewash[4], 12), 20, teal)
            {
                InsetX = 5.0,
                Margin = 4,
                Soot = 0.05,
                Behind = z =>
                {
                    Area top = tower.Inset(0.25);
                    s.Disc(top.MidX, top.MidY, z, 56, (px, py, r) => r > 0.9 ? Pal.Yellow : r > 0.84 ? Pal.Whitewash[3] : Pal.Slate[2]);
                    Pt c = s.P(top.MidX, top.MidY, z);
                    foreach (int dx in new[] { -9, 9 })
                    {
                        for (int dy = -4; dy <= 4; dy++)
                        {
                            s.Canvas.Set((int)c.X + dx, (int)c.Y + dy - 1, Pal.Yellow);
                        }
                    }

                    for (int dx = -9; dx <= 9; dx++)
                    {
                        s.Canvas.Set((int)c.X + dx, (int)c.Y - 1, Pal.Yellow);
                    }

                    foreach ((double x, double y) in new[] { (top.X0 + 0.3, top.Y0 + 0.3), (top.X1 - 0.3, top.Y0 + 0.3), (top.X0 + 0.3, top.Y1 - 0.3), (top.X1 - 0.3, top.Y1 - 0.3) })
                    {
                        s.Dot(x, y, z + 1, 0, 0, Pal.Glow);
                    }

                    s.StairHut(top.X0 + 0.6, top.Y0 + 0.6, z, white, Pal.Asphalt);
                    s.Mast(top.X1 - 0.8, top.Y0 + 0.9, z, 40);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face tf = s.Front(tower.Y1, tower.X0, tower.X1);
        int towerBase = 40 + 44 + 4;
        tf.Rect((tf.Length / 2) - 18, towerBase + 150, 36, 36, Pal.White);
        tf.Rect((tf.Length / 2) - 16, towerBase + 152, 32, 32, Pal.Red);
        tf.Rect((tf.Length / 2) - 4, towerBase + 156, 8, 24, Pal.White);
        tf.Rect((tf.Length / 2) - 12, towerBase + 164, 24, 8, Pal.White);
        int door = front.U(12.5);
        front.Rect(door - 28, 0, 56, 46, Pal.Whitewash[5]);
        front.Rect(door - 26, 0, 52, 44, Pal.Iron[2]);
        front.Door(door, Pal.Metal[4], Pal.Whitewash[5], 30, 30, twin: true, glass: true);
        front.Rect(door - 8, 38, 16, 5, Pal.White);
        front.Rect(door - 2, 36, 4, 9, Pal.Red);
        front.Rect(door - 6, 39, 12, 3, Pal.Red);
        front.LitSign(door, 47, "HOSPITAL", Pal.Cream[5], 1, Pal.Teal);
        s.Canopy(a.X0 + 9.8, a.X0 + 15.2, a.Y1, a.Y1 + 1.4, 46, Pal.Whitewash[4], Pal.Red);
        s.Front(a.Y1 + 1.4, a.X0 + 9.8, a.X0 + 15.2).Rect(0, 46, 86, 1, Pal.Red);
        s.Box(1.2, 11.8, 0, 3.4, 12.6, 14, Pal.White);
        s.Box(1.5, 11.85, 14, 2.9, 12.55, 20, Pal.White.Darker(0.05));
        Face amb = s.Front(12.6, 1.2, 3.4);
        amb.Rect(1, 6, amb.Length - 2, 2, Pal.Red);
        amb.Rect(24, 4, 7, 6, Pal.Red);
        amb.Rect(26, 6, 3, 2, Pal.White);
        s.Box(1.5, 11.85, 14, 2.9, 12.55, 15, Pal.White);
        s.Dot(1.4, 12.6, 20, 0, 0, Pal.Red);
        s.Flag(a.X0 + 1.0, 12.4, 54, Pal.Red, Pal.White, Pal.Blue);
        s.Hydrant(20.5, 12.4);
        s.LampPost(24.8, 12.6, 40);
        lot.Bush(6.0, 12.4, 0.7);
        lot.Bush(7.0, 12.4, 0.7);
        lot.Bush(18.5, 12.4, 0.7);
        lot.Bush(19.6, 12.4, 0.7);
    }

    public static void PostOffice(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(22, 13);
        Material stone = Mats.Ashlar(Pal.Cream, 201, 3.9, 16, 7);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.GreyStone, 202, 3.5, 14, 6), Bays.Arched(Pal.Stone[5], 10, 18, 6), 28, Pal.Stone[5]) { FloorH = 38, Margin = 6, Pier = Pal.Stone[4] },
            new Tier(2, 0, stone, Bays.Arched(Pal.Stone[5], 12, 24, 6), 28, Pal.Stone[5]) { FloorH = 40, Margin = 6, Pier = Pal.Stone[5], Soot = 0.08 },
            new Tier(1, 0, stone, Bays.Punched(Pal.Stone[5], 8, 9, 5, false), 28, Pal.Stone[5])
            {
                FloorH = 24,
                Margin = 6,
                Pier = Pal.Stone[4],
                Behind = z =>
                {
                    s.AcUnit(3.0, 3.0, z);
                    s.AcUnit(4.5, 3.0, z);
                    s.Skylight(10.0, 4.0, z, 3.0, 2.0);
                    s.Flag(18.5, 3.0, 56, Pal.Red, Pal.White, Pal.Blue, z);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(10.5);
        front.Rect(door - 14, 0, 28, 38, Pal.Stone[5]);
        front.Door(door, Pal.Wood[1], Pal.Stone[4], 20, 30, twin: true, glass: true);
        front.Arch(door - 11, 33, 22, 14, Pal.Stone[5]);
        double[] columns = [7.1, 8.4, 9.7, 11.3, 12.6, 13.9];
        foreach (double x in columns)
        {
            Civic.Column(s, x, 12.3, 3, 78, 3.8);
        }

        s.Box(6.6, 11.6, 78, 14.4, 12.7, 86, Pal.Stone[4]);
        Face frieze = s.Front(12.7, 6.6, 14.4);
        frieze.Rect(0, 78, frieze.Length, 1, Pal.Stone[2]);
        frieze.Rect(0, 85, frieze.Length, 1, Pal.Stone[5]);
        frieze.TextCentred(frieze.Length / 2, 84, "POST OFFICE", Pal.Wood[0], 1);
        s.GableY(6.6, 11.6, 14.4, 12.7, 86, 18, 0, Pal.Slate, Mats.Stucco(Pal.Stone, 203, 4.3));
        Face pediment = s.Front(12.7, 6.6, 14.4);
        int eagleU = (pediment.Length / 2) - 6;
        for (int r = 0; r < Eagle.Length; r++)
        {
            for (int i = 0; i < Eagle[r].Length; i++)
            {
                if (Eagle[r][i] == '#')
                {
                    pediment.Set(eagleU + i, 92 + (Eagle.Length - r), r < 3 ? Pal.Gold.Darker(0.2) : Pal.Gold);
                }
            }
        }

        s.Steps(6.4, 14.6, 12.5, 2, 2, Pal.Stone[4]);
        s.Flag(a.X0 + 17.5, 12.5, 66, Pal.Red, Pal.White, Pal.Blue);
        s.Mailbox(4.5, 12.5, Pal.Blue);
        s.Mailbox(5.1, 12.5, Pal.Blue);
        s.Lantern(5.8, 12.8, 20);
        s.Lantern(15.2, 12.8, 20);
        lot.Bush(1.5, 12.4, 0.8);
        lot.Bush(19.5, 12.4, 0.8);
        s.Bench(17.0, 12.5);
        s.TrashCan(2.8, 12.5);
    }
}

/// <summary>Media, leisure and industry towers: radio, news, cafe, burgers, cinema, gym, warehouse and factory.</summary>
static class CityWorks
{
    private static void Globe(Scene s, double x, double y, int z, int r)
    {
        Pt c = s.P(x, y, z);
        int cx = (int)c.X;
        int cy = (int)c.Y;
        for (int j = -r; j <= r; j++)
        {
            for (int i = -r; i <= r; i++)
            {
                double d = Math.Sqrt((i * i) + (j * j));
                if (d > r + 0.3)
                {
                    continue;
                }

                bool land = Dither.Hash01((i + (r * 3)) / 3, (j + (r * 3)) / 3, 17) > 0.55 && Dither.Hash01((i + (r * 3)) / 2, (j + (r * 3)) / 4, 19) > 0.3;
                Rgb baseColor = land ? Pal.Green.Lighter(0.1) : Pal.Blue.Lighter(0.1);
                double shade = (i + j) / (2.0 * r);
                Rgb color = shade > 0.35 ? baseColor.Darker(0.4) : shade > 0 ? baseColor.Darker(0.18) : shade < -0.45 ? baseColor.Lighter(0.3) : baseColor;
                if (d > r - 1 || i == 0 || j == 0)
                {
                    color = color.Darker(0.25);
                }

                s.Canvas.Set(cx + i, cy - r - 2 + j, color);
            }
        }

        for (int i = -r - 3; i <= r + 3; i++)
        {
            s.Canvas.Set(cx + i, cy - r - 2 + (int)(Math.Abs(i) * 0.25), Pal.Gold);
        }

        s.Post(x, y, z, z + 3, Pal.Gold, 3);
    }

    private static void Poster(Face f, int u, int v, int w, int h, int kind, string title)
    {
        f.Rect(u - 2, v - 2, w + 4, h + 4, Pal.Gold.Darker(0.2));
        f.Fill(u, v, w, h, (i, j) =>
        {
            double t = j / (double)h;
            switch (kind)
            {
                case 0:
                    return t < 0.25 && Dither.Hash01(i, j, 3) > 0.5 && j < 12 ? Pal.Black : t < 0.3 ? Pal.Black : t < 0.5 ? Pal.Orange : t < 0.75 ? Pal.Pink : Pal.Purple.Darker(0.3);
                case 1:
                    return (i - (w * 0.7)) * (i - (w * 0.7)) + ((j - (h * 0.7)) * (j - (h * 0.7))) < 100 ? Pal.White : Dither.Hash01(i, j, 4) > 0.97 ? Pal.White : Pal.Blue.Darker(0.3 + (t * 0.2));
                case 2:
                    return Math.Abs(i - (w / 2)) < 3 + ((h - j) / 12) && j > 14 ? Pal.White : t < 0.3 ? Pal.Green.Darker(0.5) : Pal.Green.Darker(0.2);
                default:
                    return (i + j) % 12 < 4 ? Pal.Yellow : (i + j) % 12 < 8 ? Pal.Red : Pal.Orange;
            }
        });
        f.Rect(u, v, w, 11, Pal.Black);
        f.TextCentred(u + (w / 2), v + 8, title, Pal.White, 1);
    }

    private static void Table(Scene s, double x, double y, Rgb color)
    {
        s.Post(x, y, 0, 8, Pal.Iron[2]);
        s.Drum(x, y, 6, 8, 10, color, color.Lighter(0.2));
        foreach ((double dx, double dy) in new[] { (-0.55, 0.0), (0.55, 0.0), (0.0, 0.55) })
        {
            s.Box(x + dx - 0.15, y + dy - 0.15, 0, x + dx + 0.15, y + dy + 0.15, 7, Pal.Wood[2]);
        }
    }

    public static void RadioStation(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 12);
        Material slate = Mats.Panels(Pal.Slate, 22, 22, 3.2);
        Bay band = (f, u, v, w, h, floor, column) =>
        {
            Bays.Ribbon(Pal.Metal[4], Pal.Slate[3], 12)(f, u, v, w, h, floor, column);
            if (floor % 6 == 5)
            {
                f.Rect(u, v + h - 3, w, 3, Pal.Red);
                f.Rect(u, v + h - 4, w, 1, Pal.White);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.DimBrick, 211, 3.2), Bays.Shop(Pal.Iron[2], 20), 44, Pal.Metal[4]) { FloorH = 40, Margin = 4 },
            new Tier(22, 1.5, slate, band, 16, Pal.Metal[4]) { Margin = 0, Soot = 0.06 },
            new Tier(2, 0.7, Mats.Plain(Pal.Slate[2]), Bays.Arched(Pal.Metal[4], 8, 14, 4), 16, Pal.Red)
            {
                Margin = 0,
                Parapet = 3,
                Behind = z =>
                {
                    s.Mast(a.MidX, a.MidY, z, 260);
                    s.Dish(a.X1 - 3.2, a.Y0 + 3.6, z, 5);
                    s.AcUnit(a.X0 + 3.0, a.Y0 + 3.0, z);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(5.5);
        front.Rect(door - 13, 0, 26, 32, Pal.Metal[3]);
        front.Door(door, Pal.Slate[2], Pal.Metal[5], 18, 26, twin: true, glass: true);
        front.LitSign(door, 33, "RADIO", Pal.Slate[0], 1, Pal.Red);
        front.Neon(door, 58, "ON AIR", Pal.Red, 1);
        s.Blade(a.X0 + 10.4, a.Y1, 0.9, 44, 106, "WXYZ", Pal.Black, Pal.Red, 2);
        s.Awning(a.X0 + 0.4, a.X0 + 3.6, a.Y1, 0.4, 31, 3, Pal.Red, Pal.White);
        s.TrashCan(0.9, 11.2);
        s.Hydrant(9.8, 11.3);
        lot.Bush(1.3, 11.0, 0.7);
    }

    public static void Newspaper(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(18, 13);
        Material limestone = Mats.Ashlar(Pal.Cream, 221, 3.9, 18, 8);
        Bay deco = Bays.Both(Bays.Punched(Pal.Stone[5], 8, 15, 5, false), (f, u, v, w, h, floor, column) =>
        {
            f.Rect(u + 3, v, w - 6, 4, Pal.Black);
            f.Rect(u + 3, v + 1, w - 6, 1, Pal.Gold.Darker(0.2));
        });
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Ashlar(Pal.BlackStone, 222, 3.2, 16, 7), Bays.Shop(Pal.Gold.Darker(0.1), 20), 40, Pal.Gold) { FloorH = 46, Margin = 4, Pier = Pal.Gold.Darker(0.2) },
            new Tier(11, 0, limestone, deco, 16, Pal.Gold) { Margin = 4, Pier = Pal.Cream[5], Soot = 0.12 },
            new Tier(5, 1.2, limestone, deco, 16, Pal.Gold) { Margin = 2, Pier = Pal.Cream[5] },
            new Tier(3, 1.2, limestone, deco, 16, Pal.Gold) { Margin = 2, Pier = Pal.Cream[5] },
            new Tier(1, 1.2, Mats.Ashlar(Pal.Butter, 223, 3.9, 14, 6), Bays.Arched(Pal.Gold, 7, 14, 4), 16, Pal.Gold)
            {
                FloorH = 30,
                Margin = 2,
                Parapet = 3,
                Behind = z =>
                {
                    Area top = a.Inset(1.2 + 1.2 + 1.2 + 1.2 + 1.2);
                    s.Box(top.X0 + 0.5, top.Y0 + 0.5, z, top.X1 - 0.5, top.Y1 - 0.5, z + 6, Pal.Gold.Darker(0.1));
                    s.Post(top.MidX, top.MidY, z + 6, z + 18, Pal.Gold, 3);
                    Globe(s, top.MidX, top.MidY, z + 18, 14);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(8.5);
        front.Rect(door - 18, 0, 36, 44, Pal.Gold.Darker(0.2));
        front.Door(door, Pal.Brass, Pal.Gold, 26, 34, twin: true, glass: true);
        front.Round(door, 42, 6, d => d > 5 ? Pal.Gold : Pal.Window);
        front.LitSign(door, 58, "THE DAILY NEWS", Pal.Black, 1, Pal.Gold);
        s.Canopy(a.X0 + 6.3, a.X0 + 10.7, a.Y1, a.Y1 + 1.1, 46, Pal.Black, Pal.Gold);
        s.Blade(a.X0 + 14.6, a.Y1, 0.9, 52, 112, "NEWS", Pal.Black, Pal.Yellow, 2);
        s.Lantern(a.X0 + 4.6, a.Y1 + 0.5, 18, Pal.Gold);
        s.LampPost(0.9, 12.5, 40);
        s.TrashCan(16.5, 12.4);
        lot.Bush(2.0, 12.3, 0.7);
    }

    public static void Cafe(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(12, 11);
        Material wall = Mats.Stucco(Pal.Butter, 231, 3.8);
        Bay box = (f, u, v, w, h, floor, column) =>
        {
            Bays.Punched(Pal.Whitewash[5], 8, 12, 6, true, Pal.Sage[3])(f, u, v, w, h, floor, column);
            if (floor < 3 && (column + floor) % 2 == 0)
            {
                f.FlowerBox(u + 6, v + 2, 8);
            }
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.TanBrick, 232, 3.3), Bays.None, 44, Pal.Sage[3]) { FloorH = 36, Margin = 4 },
            new Tier(8, 0, wall, box, 22, Pal.Sage[3])
            {
                Margin = 6,
                Soot = 0.07,
                Behind = z =>
                {
                    s.AcUnit(7.5, 2.0, z);
                    s.WaterTank(3.0, 3.0, z);
                },
                Front = z =>
                {
                    double y = a.Y1 - 0.7;
                    s.Line(a.X0 + 0.6, y, z + 9, a.X1 - 0.6, y, z + 9, Pal.Whitewash[5]);
                    for (double x = a.X0 + 0.6; x <= a.X1 - 0.6; x += 0.5)
                    {
                        s.Post(x, y, z, z + 9, Pal.Whitewash[4]);
                    }

                    s.Line(a.X1 - 0.7, a.Y0 + 3.0, z + 9, a.X1 - 0.7, y, z + 9, Pal.Whitewash[5]);
                    foreach ((double x, double yy, Rgb c) in new[] { (3.0, 6.4, Pal.Green), (6.0, 7.0, Pal.Teal), (9.0, 6.3, Pal.Green) })
                    {
                        Table(s, x, yy, Pal.Whitewash[4]);
                        s.Post(x, yy, 10, 22, Pal.Metal[3]);
                        s.Cone(x, yy, 12, z + 22, 6, [c.Darker(0.4), c.Darker(0.2), c, c.Lighter(0.2), c.Lighter(0.4)], 3);
                    }

                    for (int n = 1; n < 12; n++)
                    {
                        s.Dot(a.X0 + 0.6 + (n * 0.85), y, z + 20, 0, 0, Pal.Glow);
                    }
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        front.Rect(0, 30, front.Length, 3, Pal.Sage[3]);
        front.Shopfront(8, 5, 52, 22, Pal.Whitewash[5], 26);
        front.Shopfront(112, 5, 50, 22, Pal.Whitewash[5], 25);
        int door = front.U(5.5);
        front.Door(door, Pal.Sage[2], Pal.Whitewash[5], 14, 24, glass: true);
        front.LitSign(door, 34, "CAFE", Pal.Cream[5], 1, Pal.Sage[2]);
        side.Shopfront(10, 5, 66, 22, Pal.Whitewash[5], 22);
        side.Rect(0, 30, side.Length, 3, Pal.Sage[3]);
        s.Awning(a.X0 + 0.3, a.X0 + 4.0, a.Y1, 0.5, 29, 4, Pal.Sage[3], Pal.White);
        s.Awning(a.X0 + 7.0, a.X0 + 10.7, a.Y1, 0.5, 29, 4, Pal.Sage[3], Pal.White);
        Table(s, 2.0, 10.3, Pal.Teal);
        Table(s, 9.0, 10.3, Pal.Teal);
        lot.Bush(5.2, 10.1, 0.6);
        lot.Bush(6.0, 10.1, 0.6);
        s.LampPost(0.8, 10.4, 36);
    }

    public static void BurgerBar(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(14, 11);
        Material yellow = Mats.Plain(Pal.Yellow);
        Bay striped = (f, u, v, w, h, floor, column) =>
        {
            if (floor % 2 == 0)
            {
                f.Rect(u, v, w, 5, Pal.Red);
                f.Rect(u, v + 5, w, 1, Pal.Red.Darker(0.3));
            }

            Bays.Punched(Pal.White, 9, 10, 7, false)(f, u, v, w, h, floor, column);
        };
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Plain(Pal.Red), Bays.Shop(Pal.White, 22), 44, Pal.White) { FloorH = 36, Margin = 4 },
            new Tier(7, 0, yellow, striped, 22, Pal.Red)
            {
                Margin = 6,
                Soot = 0.04,
                Behind = z =>
                {
                    double x = a.MidX;
                    double y = a.MidY - 0.3;
                    s.Drum(x, y, 25, z, z + 6, Pal.Butter[3], Pal.Butter[4]);
                    s.Drum(x, y, 26, z + 6, z + 13, Pal.Wood[1], Pal.Wood[2]);
                    s.Drum(x, y, 22, z + 13, z + 15, Pal.Yellow, Pal.Yellow.Lighter(0.2));
                    s.Drum(x, y, 28, z + 15, z + 18, Pal.Green, Pal.Green.Lighter(0.2));
                    s.Drum(x, y, 25, z + 18, z + 21, Pal.Red, Pal.Red.Lighter(0.2));
                    s.Dome(x, y, 26, z + 21, Pal.Butter);
                    Pt p = s.P(x, y, z + 21);
                    foreach ((int dx, int dy) in new[] { (-9, -22), (-2, -26), (6, -23), (11, -17), (-14, -15), (1, -19), (-6, -17), (9, -26) })
                    {
                        s.Canvas.Set((int)p.X + dx, (int)p.Y + dy, Pal.Cream[5]);
                        s.Canvas.Set((int)p.X + dx + 1, (int)p.Y + dy, Pal.Cream[3]);
                    }
                },
                Front = z =>
                {
                    s.AcUnit(a.X1 - 2.5, a.Y1 - 2.2, z);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        int door = front.U(6.5);
        front.Rect(door - 14, 0, 28, 33, Pal.White);
        front.Door(door, Pal.Yellow.Darker(0.1), Pal.White, 18, 26, glass: true, twin: true);
        front.LitSign(door, 34, "BURGER BAR", Pal.Cream[5], 1, Pal.Red);
        front.Rect(0, 33, front.Length, 3, Pal.White);
        side.Rect(0, 33, side.Length, 3, Pal.White);
        side.Shopfront(10, 5, 60, 22, Pal.White, 30);
        s.Awning(a.X0 + 0.3, a.X0 + 4.6, a.Y1, 0.5, 31, 4, Pal.Red, Pal.White);
        s.Awning(a.X0 + 8.4, a.X0 + 12.7, a.Y1, 0.5, 31, 4, Pal.Red, Pal.White);
        s.Blade(a.X0 + 13.0, a.Y1, 0.8, 44, 138, "BURGER", Pal.Red, Pal.Yellow, 2, false);
        s.TrashCan(1.0, 10.3);
        s.Bench(5.0, 10.4, 0.9);
    }

    public static void Cinema(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(22, 13);
        Material wall = Mats.Panels(Pal.Slate, 32, 22, 3.0);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Plain(Pal.BlackStone[3]), Bays.Shop(Pal.Gold.Darker(0.2), 24), 40, Pal.Gold) { FloorH = 44, Margin = 4 },
            new Tier(8, 0, wall, Bays.None, 24, Pal.Gold)
            {
                Margin = 0,
                Soot = 0.2,
                Behind = z =>
                {
                    s.AcUnit(3.0, 3.0, z);
                    s.AcUnit(5.0, 3.0, z);
                    s.AcUnit(15.0, 3.0, z);
                    s.VentPipe(10.0, 5.0, z, 12);
                    s.Skylight(17.0, 5.0, z, 2.0, 2.0);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(5.5, 16.5, a.Y1 - 1.0, z, 8, 22, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2, z + 26, "MULTIPLEX", Pal.Pink, 2);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        string[] titles = ["NIGHT", "COSMOS", "FOREST", "BLAST"];
        for (int k = 0; k < 4; k++)
        {
            Poster(front, 20 + (k * 80), 80, 56, 90, k, titles[k]);
        }

        Poster(side, 24, 80, 46, 76, 1, "SOON");
        Poster(side, 100, 80, 46, 76, 3, "SOON");
        side.Rect(0, 44, side.Length, 2, Pal.Gold);
        for (int u = 8; u < side.Length - 8; u += 14)
        {
            side.Rect(u, 190, 8, 2, Pal.Slate[0]);
        }

        int door = front.U(10.5);
        front.Rect(door - 30, 0, 60, 44, Pal.Gold.Darker(0.2));
        front.Door(door, Pal.Blood, Pal.Gold, 36, 30, twin: true, glass: true);
        s.Canopy(a.X0 + 6.0, a.X0 + 14.6, a.Y1, a.Y1 + 1.35, 46, Pal.Black, Pal.Gold);
        Face marquee = s.Front(a.Y1 + 1.35, a.X0 + 6.0, a.X0 + 14.6);
        marquee.Rect(1, 47, marquee.Length - 2, 12, Pal.Black);
        marquee.Rect(1, 59, marquee.Length - 2, 1, Pal.Gold);
        marquee.TextCentred(marquee.Length / 2, 57, "NOW SHOWING", Pal.Glow, 1);
        for (int u = 1; u < marquee.Length; u += 3)
        {
            marquee.Raw(u, 46, (u / 3) % 2 == 0 ? Pal.Glow : Pal.Yellow);
            marquee.Raw(u, 60, (u / 3) % 2 == 0 ? Pal.Yellow : Pal.Glow);
        }

        s.Blade(a.X0 + 19.4, a.Y1, 1.1, 54, 150, "CINEMA", Pal.Black, Pal.Yellow, 2);
        s.Post(2.0, 12.5, 0, 22, Pal.Gold, 1);
        s.Post(2.8, 12.5, 0, 22, Pal.Gold, 1);
        s.Lantern(a.X0 + 4.6, 12.7, 18, Pal.Gold);
        s.TrashCan(1.0, 12.4);
        lot.Bush(20.4, 12.4, 0.7);
    }

    public static void Gym(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Sidewalk);
        Area a = Towers.Frame(16, 12);
        Material slate = Mats.Plain(Pal.Slate[1]);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Plain(Pal.Slate[2]), Bays.Curtain(Pal.Metal[4], Pal.Slate[3], 5), 16, Pal.Orange) { FloorH = 40, Margin = 0, Parapet = 4 },
            new Tier(8, 0.8, slate, Bays.Curtain(Pal.Metal[4], Pal.Orange.Darker(0.25), 6), 12, Pal.Orange)
            {
                Margin = 0,
                Soot = 0.03,
                Parapet = 3,
                Behind = z =>
                {
                    s.AcUnit(3.5, 3.0, z);
                    s.AcUnit(5.0, 3.0, z);
                    s.VentPipe(11.0, 3.5, z);
                },
                Front = z =>
                {
                    Face sign = s.RoofSign(3.5, 11.5, a.Y1 - 1.4, z, 8, 30, Pal.Black, Pal.Iron[3]);
                    sign.Neon(sign.Length / 2 + 14, z + 34, "GYM", Pal.Orange, 4);
                    int v = z + 22;
                    sign.Rect(6, v, 4, 8, Pal.Metal[4]);
                    sign.Rect(10, v + 2, 2, 4, Pal.Metal[3]);
                    sign.Rect(12, v + 3, 12, 2, Pal.Metal[4]);
                    sign.Rect(24, v + 2, 2, 4, Pal.Metal[3]);
                    sign.Rect(26, v, 4, 8, Pal.Metal[4]);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        int door = front.U(7.5);
        front.Rect(door - 22, 0, 44, 36, Pal.Metal[4]);
        front.Door(door, Pal.Metal[3], Pal.Orange, 32, 28, glass: true, twin: true);
        front.LitSign(door, 38, "POWER GYM", Pal.Slate[0], 1, Pal.Orange);
        s.Canopy(a.X0 + 5.8, a.X0 + 9.2, a.Y1, a.Y1 + 0.9, 36, Pal.Orange.Darker(0.1), Pal.Orange);
        s.Blade(a.X0 + 14.4, a.Y1, 0.8, 44, 100, "FIT", Pal.Black, Pal.Orange, 2);
        s.LampPost(0.9, 11.6, 38);
        s.Bench(2.0, 11.4);
        s.TrashCan(13.0, 11.4);
        lot.Bush(1.8, 11.3, 0.6);
    }

    public static void Warehouse(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0, 12.0, 26, 13);
        Area a = Towers.Frame(26, 13);
        Material brick = Mats.Brick(Pal.Brick, 241, 3.0);
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.Brick, 242, 2.8), Bays.None, 32, Pal.Stone[2]) { FloorH = 44, Margin = 0 },
            new Tier(4, 0, brick, Bays.Loft(Pal.Iron[2], 18, 16, 3, 5), 32, Pal.Stone[2])
            {
                FloorH = 30,
                Margin = 8,
                Course = Pal.Brick[1],
                Soot = 0.18,
                Behind = z =>
                {
                    s.WaterTank(4.0, 3.5, z);
                    s.WaterTank(7.5, 3.0, z);
                    s.AcUnit(12.0, 3.0, z);
                    s.AcUnit(13.5, 3.0, z);
                    s.StairHut(21.0, 3.0, z, brick, Pal.Asphalt);
                    s.Chimney(17.0, 3.5, z, z + 40, Pal.Brick);
                },
                Front = z =>
                {
                    double y = a.Y1 - 1.2;
                    foreach (double x in new[] { 9.0, 17.5 })
                    {
                        s.Post(x, y, z, z + 40, Pal.Iron[2], 2);
                    }

                    s.Line(9.0, y, z + 40, 17.5, y, z + 40, Pal.Iron[3]);
                    s.Line(9.0, y, z + 38, 17.5, y, z + 38, Pal.Iron[2]);
                    s.Line(13.0, y, z + 38, 13.0, y, z + 14, Pal.Black);
                    s.Box(12.8, y - 0.2, z + 6, 13.4, y + 0.2, z + 14, Pal.Yellow.Darker(0.2));
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        s.Box(a.X0, a.Y1, 0, a.X1, a.Y1 + 0.6, 8, Pal.Concrete[3]);
        Face dock = s.Front(a.Y1 + 0.6, a.X0, a.X1);
        dock.Rect(0, 0, dock.Length, 1, Pal.Concrete[1]);
        foreach (int u in new[] { 18, 66, 114, 270, 318 })
        {
            front.RollDoor(u, 8, 34, 28, Pal.Metal[2]);
            dock.Rect(u + 4, 3, 6, 3, Pal.Black);
            dock.Rect(u + 24, 3, 6, 3, Pal.Black);
        }

        int door = front.U(12.5);
        front.Rect(door - 12, 8, 24, 30, Pal.Stone[2]);
        front.Door(door, Pal.Iron[2], Pal.Stone[4], 16, 24, sill: 8);
        front.Text(door - 24, 44, "OFFICE", Pal.Cream[4]);
        front.TextCentred(front.Length / 2, 132, "ACME STORAGE", Pal.Cream[3], 2);
        side.Rect(0, 8, side.Length, 1, Pal.Concrete[2]);
        s.Box(a.X1 - 0.2, a.Y0 + 1.5, 0, a.X1 + 0.3, a.Y0 + 4.0, 10, Pal.Concrete[3]);
        s.Crate(5.0, 12.4, 0, 0.6);
        s.Crate(5.7, 12.4, 0, 0.6, Pal.Wood[3]);
        s.Pallet(20.0, 12.3, 0);
        s.Pallet(21.2, 12.3, 0);
        s.Barrel(23.0, 12.4);
    }

    public static void Factory(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Concrete);
        lot.Patch(Paving.Asphalt, 0, 12.0, 26, 13);
        Area a = Towers.Frame(26, 13);
        Material brick = Mats.Brick(Pal.DimBrick, 251, 3.4);
        Rgb[] smoke = [Pal.Slate[1], Pal.Slate[2], Pal.Slate[3], Pal.Slate[4]];
        s.Stack(a, 0,
        [
            new Tier(1, 0, Mats.Brick(Pal.DimBrick, 252, 3.0), Bays.None, 32, Pal.Stone[1]) { FloorH = 50, Margin = 0 },
            new Tier(4, 0, brick, Bays.Loft(Pal.Iron[2], 20, 18, 4, 6), 36, Pal.Stone[1])
            {
                FloorH = 30,
                Margin = 8,
                Course = Pal.DimBrick[0],
                Soot = 0.3,
                Behind = z =>
                {
                    foreach (double x in new[] { 19.0, 21.4, 23.8 })
                    {
                        int top = z + 190 + (int)((x - 19.0) * 8);
                        s.Cylinder(x, 3.5, 9, z, top, h =>
                            h.Z % 24 < 2 ? Pal.Iron[1] : Dither.Pick(Pal.DimBrick, 3.6 - ((h.Sin + 0.4) * 1.9) - (((int)Math.Floor(h.Arc + 40) % 5) == 0 ? 0.6 : 0), h.X, h.Y),
                            _ => Pal.Black);
                        s.Cylinder(x, 3.5, 10.5, top - 8, top, h => h.Sin < -0.3 ? Pal.Iron[3] : Pal.Iron[1], _ => Pal.Black);
                        s.Puff(x, 3.5, top, (int)x, 1.7, smoke);
                    }
                },
                Front = z =>
                {
                    for (int n = 0; n < 4; n++)
                    {
                        double x0 = 2.0 + (n * 3.6);
                        s.GableY(x0, 4.0, x0 + 3.4, 9.0, z, 16, 0, Pal.Slate, Mats.Plain(Pal.DimBrick[3]));
                        s.Front(9.0, x0, x0 + 3.4).Rect(18, z + 3, 18, 7, Pal.Window);
                    }

                    s.VentPipe(17.5, 7.0, z, 12);
                },
            },
        ]);

        Face front = s.Front(a.Y1, a.X0, a.X1);
        Face side = s.SideFace(a.X1, a.Y0, a.Y1);
        foreach (int u in new[] { 22, 70, 270, 318 })
        {
            front.RollDoor(u, 0, 36, 32, Pal.Iron[3]);
            front.Rect(u + 6, 14, 24, 1, Pal.Iron[1]);
        }

        int door = front.U(12.5);
        front.Rect(door - 14, 0, 28, 36, Pal.Stone[1]);
        front.Door(door, Pal.Iron[3], Pal.Stone[3], 18, 28, twin: true);
        front.Sign(door, 40, "IRONWORKS", Pal.Black, Pal.Orange, 1);
        for (int u = 20; u < 380; u += 36)
        {
            front.Rect(u, 64, 1, 18, Pal.Metal[2]);
        }

        front.Rect(8, 82, front.Length - 16, 4, Pal.Metal[2]);
        front.Rect(8, 86, front.Length - 16, 1, Pal.Metal[4]);
        for (int u = 40; u < 380; u += 72)
        {
            front.Rect(u, 80, 4, 8, Pal.Metal[1]);
        }

        side.Rect(10, 10, 6, 150, Pal.Metal[2]);
        side.Rect(10, 10, 1, 150, Pal.Metal[4]);
        for (int v = 24; v < 160; v += 36)
        {
            side.Rect(8, v, 10, 3, Pal.Metal[1]);
        }

        s.Barrel(4.0, 12.4, 0, Pal.Rust[3]);
        s.Barrel(4.7, 12.5, 0, Pal.Rust[2]);
        s.Pallet(22.0, 12.3, 0);
        s.Tyres(24.5, 12.4, 3);
        lot.Weeds(0.6, 12.0);
    }
}

static partial class Plans
{
    public static IEnumerable<Plan> CityBuildings() =>
    [
        new("Apartments", 16, 12, CityHomes.ApartmentsSlab, 560),
        new("Apartments_1", 16, 12, CityHomes.ApartmentsBrick, 700),
        new("Apartments_2", 16, 12, CityHomes.ApartmentsGlass, 600),
        new("Apartments_3", 16, 12, CityHomes.ApartmentsTan, 700),
        new("Motel", 22, 13, CityHomes.Hotel, 760),
        new("Mansion", 16, 13, lot => CityShops.Penthouse(lot, 0), 760),
        new("Mansion_1", 16, 13, lot => CityShops.Penthouse(lot, 1), 700),
        new("Diner", 12, 11, CityShops.Diner, 400),
        new("Supermarket", 26, 13, CityShops.DepartmentStore, 480),
        new("GasStation", 16, 13, CityShops.GasStation, 400),
        new("Bar", 12, 11, CityShops.Bar, 460),
        new("Laundromat", 12, 11, CityShops.Laundromat, 400),
        new("PawnShop", 11, 11, CityShops.PawnShop, 400),
        new("Hardware", 18, 13, CityShops.Hardware, 400),
        new("Convenience", 12, 11, CityShops.Convenience, 500),
        new("Bank", 18, 13, CityCivic.Bank, 900),
        new("PrintShop", 12, 11, CityCivic.PrintShop, 400),
        new("AutoShop", 22, 13, CityCivic.ParkingGarage, 300),
        new("Nightclub", 16, 13, CityCivic.Nightclub, 400),
        new("TownHall", 26, 13, CityCivic.CityHall, 700),
        new("PoliceStation", 24, 13, CityCivic.PoliceHq, 500),
        new("FireStation", 20, 13, CityCivic.FireStation, 400),
        new("Church", 22, 26, CityInstitutions.Cathedral, 600),
        new("School", 26, 13, CityInstitutions.University, 400),
        new("Library", 20, 13, CityInstitutions.Library, 400),
        new("Clinic", 26, 13, CityInstitutions.Hospital, 520),
        new("PostOffice", 22, 13, CityInstitutions.PostOffice, 300),
        new("RadioStation", 12, 12, CityWorks.RadioStation, 900),
        new("Newspaper", 18, 13, CityWorks.Newspaper, 600),
        new("Cafe", 12, 11, CityWorks.Cafe, 400),
        new("BurgerBar", 14, 11, CityWorks.BurgerBar, 400),
        new("Cinema", 22, 13, CityWorks.Cinema, 400),
        new("Gym", 16, 12, CityWorks.Gym, 400),
        new("Warehouse", 26, 13, CityWorks.Warehouse, 400),
        new("Factory", 26, 13, CityWorks.Factory, 500),
    ];
}

/// <summary>City street clutter: rubbish, vents, a subway stair, a hotdog cart and the like.</summary>
static class StreetArt
{
    private static readonly Rgb[] Plastic = [Rgb.Of(20, 20, 28), Rgb.Of(34, 34, 46), Rgb.Of(56, 58, 76), Rgb.Of(92, 98, 120), Rgb.Of(146, 152, 172)];

    private static readonly Rgb[] Globe = [Rgb.Of(22, 76, 44), Rgb.Of(40, 128, 72), Rgb.Of(84, 198, 108), Rgb.Of(156, 244, 168), Rgb.Of(226, 255, 232)];

    private static readonly Dictionary<char, Rgb> Ink = new()
    {
        ['k'] = Rgb.Of(34, 28, 32),
        ['w'] = Rgb.Of(226, 222, 206),
        ['W'] = Rgb.Of(172, 168, 158),
        ['m'] = Rgb.Of(170, 178, 180),
        ['M'] = Rgb.Of(104, 112, 120),
        ['r'] = Rgb.Of(184, 64, 50),
        ['R'] = Rgb.Of(120, 40, 40),
        ['y'] = Rgb.Of(226, 192, 84),
        ['Y'] = Rgb.Of(176, 140, 56),
        ['c'] = Rgb.Of(180, 146, 100),
        ['C'] = Rgb.Of(132, 100, 64),
        ['n'] = Rgb.Of(84, 142, 96),
        ['N'] = Rgb.Of(44, 84, 58),
        ['b'] = Rgb.Of(98, 68, 48),
        ['o'] = Rgb.Of(206, 116, 50),
        ['p'] = Rgb.Of(206, 126, 136),
        ['B'] = Rgb.Of(76, 104, 154),
        ['l'] = Rgb.Of(138, 170, 78),
        ['g'] = Rgb.Of(122, 120, 124),
    };

    private static (int X, int Y) At(Scene s, double gx, double gy, double z = 0)
    {
        Pt p = s.P(gx, gy, z);
        return ((int)Math.Floor(p.X), (int)Math.Floor(p.Y));
    }

    private static void Stamp(Canvas c, int x, int y, params string[] rows)
    {
        for (int r = 0; r < rows.Length; r++)
        {
            for (int i = 0; i < rows[r].Length; i++)
            {
                if (rows[r][i] != '.')
                {
                    c.Set(x + i, y + r, Ink[rows[r][i]]);
                }
            }
        }
    }

    private static void Ball(Canvas c, double cx, double cy, double rx, double ry, Rgb[] ramp, double bias, int seed)
    {
        for (int y = (int)Math.Floor(cy - ry); y <= (int)Math.Ceiling(cy + ry); y++)
        {
            for (int x = (int)Math.Floor(cx - rx); x <= (int)Math.Ceiling(cx + rx); x++)
            {
                double dx = (x + 0.5 - cx) / rx;
                double dy = (y + 0.5 - cy) / ry;
                if ((dx * dx) + (dy * dy) > 1)
                {
                    continue;
                }

                double lit = (-dx * 0.55) - (dy * 0.7);
                double idx = 1.7 + (lit * 1.6) + bias + ((Dither.Hash01(x, y, seed) - 0.5) * 0.4);
                c.Set(x, y, Dither.Pick(ramp, idx, x, y));
            }
        }
    }

    private static void Bag(Canvas c, double cx, double cy, double rx, double ry, double bias, int seed)
    {
        Rgb[] ramp = seed % 3 == 0 ? [Rgb.Of(26, 30, 28), Rgb.Of(44, 52, 48), Rgb.Of(72, 84, 78), Rgb.Of(112, 128, 120), Rgb.Of(168, 184, 176)] : seed % 3 == 1 ? Plastic : [Rgb.Of(30, 28, 26), Rgb.Of(52, 48, 44), Rgb.Of(82, 76, 70), Rgb.Of(124, 116, 106), Rgb.Of(178, 170, 156)];
        Ball(c, cx, cy, rx, ry, ramp, bias - 0.55, seed);
        for (int i = 0; i < 2 * (int)rx; i++)
        {
            int ex = (int)Math.Floor(cx - rx) + i;
            double nx = (ex + 0.5 - cx) / rx;
            if (Math.Abs(nx) < 1)
            {
                int ey = (int)Math.Floor(cy + (ry * Math.Sqrt(1 - (nx * nx))));
                if (c.IsOpaque(ex, ey))
                {
                    c.Set(ex, ey, ramp[0]);
                }
            }
        }

        int x = (int)Math.Floor(cx);
        int top = (int)Math.Floor(cy - ry);
        c.Set(x, top - 1, ramp[2]);
        c.Set(x + 1, top - 1, ramp[1]);
        c.Set(x + 1, top - 2, ramp[2]);
        c.Set(x - 1, top, ramp[1]);
        c.Set(x, top, ramp[0]);
        int hx = (int)Math.Floor(cx - (rx * 0.4));
        int hy = (int)Math.Floor(cy - (ry * 0.45));
        c.Set(hx, hy, ramp[4]);
        c.Set(hx + 1, hy, ramp[3]);
        c.Set(hx, hy + 1, ramp[3]);
        c.Set((int)Math.Floor(cx + (rx * 0.25)), (int)Math.Floor(cy + (ry * 0.2)), ramp[0]);
        c.Set((int)Math.Floor(cx + (rx * 0.25)) + 1, (int)Math.Floor(cy + (ry * 0.2)) - 1, ramp[0]);
        c.Set((int)Math.Floor(cx - (rx * 0.1)), (int)Math.Floor(cy + (ry * 0.45)), ramp[2]);
    }

    private static void Plume(Canvas c, int cx, int baseY, int height, double spread, int seed)
    {
        for (int up = 0; up < height; up++)
        {
            double t = up / (double)height;
            int sway = (int)Math.Round(Math.Sin((up * 0.32) + seed) * 2.4 * t);
            double half = 2.0 + (t * spread);
            for (int dx = (int)-Math.Ceiling(half); dx <= (int)Math.Ceiling(half); dx++)
            {
                int x = cx + sway + dx;
                int y = baseY - up;
                double core = 1.0 - (Math.Abs(dx) / (half + 0.8));
                double p = (core * (1.5 - (t * 1.0))) + ((Dither.Hash01(x, y, seed) - 0.5) * 0.3);
                if (p > (Dither.Threshold(x, y) * 0.8) + 0.2)
                {
                    c.Set(x, y, t < 0.3 ? Rgb.Of(244, 246, 244) : t < 0.65 ? Rgb.Of(222, 228, 230) : Rgb.Of(196, 206, 214));
                }
            }
        }
    }

    public static void TrashBags(Lot lot)
    {
        Canvas c = lot.S.Canvas;
        (int x, int y) = At(lot.S, 0.5, 0.5);
        Bag(c, x + 3, y - 2, 5.5, 4.5, 0, 1);
        Bag(c, x - 6, y - 1, 5, 4, 0, 3);
        Bag(c, x + 9, y + 1, 4.5, 3.6, 0, 5);
        Bag(c, x - 2, y + 3, 6, 4.2, 0, 2);
        Stamp(c, x + 2, y + 3, "kkk", ".kk");
        Stamp(c, x + 4, y + 5, "mmM", ".ww");
        Stamp(c, x + 8, y + 5, "..o", ".oo");
        Stamp(c, x + 11, y + 4, "ww");
        Stamp(c, x + 1, y + 6, "cC");
    }

    public static void GarbagePile(Lot lot)
    {
        Scene s = lot.S;
        Canvas c = s.Canvas;
        (int x, int y) = At(s, 0.5, 0.5);
        Rgb[] junk = [Rgb.Of(52, 42, 36), Rgb.Of(86, 84, 86), Rgb.Of(88, 94, 54), Rgb.Of(142, 118, 82), Rgb.Of(110, 52, 46), Rgb.Of(64, 66, 82)];
        for (int py = y - 8; py <= y + 7; py++)
        {
            for (int px = x - 14; px <= x + 14; px++)
            {
                double d1 = Math.Pow((px + 0.5 - x) / 14.0, 2) + Math.Pow((py + 0.5 - (y + 3)) / 4.6, 2);
                double d2 = Math.Pow((px + 0.5 - (x - 1)) / 9.5, 2) + Math.Pow((py + 0.5 - (y - 1)) / 6.2, 2);
                double noise = (Dither.Hash01(px, py, 31) - 0.5) * 0.18;
                if (d1 + noise > 1 && d2 + noise > 1)
                {
                    continue;
                }

                int pick = (int)(Dither.Hash01(px / 2, py / 2, 32) * junk.Length);
                double lit = (-(px - x) * 0.02) - ((py - y) * 0.06);
                c.Set(px, py, junk[pick].Mix(Pal.Black, Math.Clamp(0.25 - lit + (Dither.Hash01(px, py, 33) * 0.2), 0, 0.6)));
            }
        }

        s.Box(0.1, 0.2, 2, 0.38, 0.46, 6, Rgb.Of(176, 142, 96));
        s.Box(0.6, 0.55, 0, 0.95, 0.8, 2, Rgb.Of(150, 118, 78));
        Stamp(c, x + 1, y - 6, "..mmM.", ".mmmMM", "mwMMMR", ".RRRR.");
        Stamp(c, x - 8, y + 2, "NNnnnnnn", ".nNNnnnk");
        Stamp(c, x + 6, y - 2, "..ppp", ".pppB", "pBBB.");
        Stamp(c, x - 3, y + 4, "yyy", ".yY");
        Stamp(c, x + 8, y + 3, "ll", "lw");
        Stamp(c, x - 1, y - 3, "ww", "wW");
        Stamp(c, x - 10, y - 1, "Nn", "nn", "kN");
        c.Set(x + 12, y + 2, Ink['w']);
        c.Set(x - 12, y + 4, Ink['r']);
    }

    public static void Litter(Lot lot)
    {
        lot.Outlined = false;
        Canvas c = lot.Floor.Canvas;
        (int x, int y) = At(lot.Floor, 0.5, 0.5);
        Stamp(c, x - 9, y - 1, "wwwwwwww", "wWwWwwww", ".wwwWwww", "..wwwWw.");
        Stamp(c, x - 10, y - 1, "k.k.k.k");
        Stamp(c, x + 3, y - 3, ".ww", "wWw", ".ww");
        Stamp(c, x - 3, y + 3, "mmMM", "rmMk");
        Stamp(c, x + 7, y + 1, "kkk", "www", "wrw");
        Stamp(c, x - 12, y + 1, "yry", ".yy");
        Stamp(c, x + 8, y - 2, ".w", "ww");
        Stamp(c, x - 1, y - 4, "bb");
        Stamp(c, x + 1, y + 4, "ww", "Ww");
        c.Set(x - 4, y - 2, Ink['y']);
        c.Set(x + 12, y + 2, Ink['p']);
    }

    public static void OverflowingBin(Lot lot)
    {
        Scene s = lot.S;
        Canvas c = s.Canvas;
        (int x, int y) = At(s, 0.35, 0.5);
        s.Cylinder(0.35, 0.5, 5.5, 0, 11, h => h.Z is >= 7 and < 8 ? Pal.Iron[1] : (int)Math.Floor(h.Arc + 20) % 3 == 0 ? Pal.Iron[1] : h.Sin < -0.3 ? Pal.Metal[2] : h.Sin > 0.4 ? Pal.Iron[1] : Pal.Metal[1], null);
        s.Drum(0.35, 0.5, 6.3, 11, 13, Pal.Metal[2], Pal.Black);
        int top = y - 13;
        Bag(c, x - 3, top - 1, 5, 3.8, 0, 11);
        Bag(c, x + 3, top - 2, 5, 3.8, 0.1, 13);
        Bag(c, x, top - 5, 3.8, 3.2, 0, 12);
        Stamp(c, x + 3, top - 5, "..cc", ".ccC", "cCC.");
        Stamp(c, x - 5, top - 4, "nn", "nN", "Nk");
        Stamp(c, x - 2, top + 1, "yy", ".y");
        Stamp(c, x + 5, top + 2, "ww", "wW", ".w");
        Stamp(c, x - 6, top + 1, "p", "p");
        c.Set(x + 1, top - 10, Pal.Black);
        c.Set(x + 4, top - 9, Pal.Black);
        c.Set(x - 4, top - 8, Pal.Black);
        (int bx, int by) = At(s, 0.85, 0.4);
        Bag(c, bx, by - 2, 4.5, 3.8, 0.1, 14);
        Stamp(c, bx - 2, by + 2, "mM", ".w");
        Stamp(c, bx + 3, by + 3, "yy");
    }

    public static void NewsBox(Lot lot, Rgb blue)
    {
        Scene s = lot.S;
        s.Box(0.3, 0.3, 0, 0.7, 0.7, 3, Pal.Iron[2]);
        (Face front, Face side) = s.Block(0.22, 0.25, 0.78, 0.7, 3, 19, Mats.Plain(blue));
        front.Rect(0, 11, front.Length, 7, Pal.Iron[1]);
        front.Rect(1, 12, front.Length - 2, 5, Rgb.Of(214, 210, 196));
        front.Rect(2, 15, front.Length - 4, 1, Pal.Black);
        front.Rect(2, 13, 3, 2, Pal.Black);
        front.Rect(6, 13, 2, 1, Pal.Reflect);
        front.Rect(1, 5, front.Length - 2, 5, Pal.Iron[1]);
        front.Rect(3, 7, 3, 1, Pal.Black);
        front.Rect(front.Length - 3, 6, 1, 2, Pal.Gold);
        front.Rect(1, 4, front.Length - 2, 1, blue.Lighter(0.3));
        side.Rect(2, 8, side.Length - 3, 6, Pal.Red);
        side.Rect(3, 10, 2, 2, Pal.White);
        s.Box(0.2, 0.23, 19, 0.8, 0.72, 21, blue.Darker(0.18));
        s.Front(0.72, 0.2, 0.8).Rect(4, 19, 4, 1, Pal.Metal[4]);
    }

    public static void SteamVent(Lot lot)
    {
        Scene s = lot.S;
        lot.Floor.Disc(0.5, 0.5, 0, 11, (x, y, r) =>
        {
            if (r > 0.88)
            {
                return Pal.Iron[3];
            }

            if (r > 0.8)
            {
                return Pal.Iron[0];
            }

            bool slot = r < 0.62 && (x + (y * 2)) % 4 == 0 && Dither.Hash01(x, y, 41) > 0.2;
            bool ring = Math.Abs(r - 0.7) < 0.05;
            return slot ? Pal.Black : ring ? Pal.Iron[3] : Dither.Pick(Pal.Iron, 1.3 + ((Dither.Hash01(x, y, 42) - 0.5) * 1.2) - (r * 0.4), x, y);
        });
        (int cx, int cy) = At(s, 0.5, 0.5);
        Plume(lot.Before.Canvas, cx - 1, cy - 1, 25, 5.2, 7);
    }

    public static void SubwayEntrance(Lot lot)
    {
        Scene s = lot.S;
        Canvas c = s.Canvas;
        Rgb concrete = Pal.Concrete[3];
        Rgb rail = Rgb.Of(46, 92, 72);
        double x0 = 0.35;
        double x1 = 1.75;
        double y0 = 0.55;
        double y1 = 1.45;

        Scene pit = new(2, 2, s.Canvas.Height);
        pit.LeftFace(y0, [(x0, 0), (x1, 0), (x1, -26), (x0, -26)], h => Dither.Pick(Pal.Concrete, 1.0 + (h.Z * 0.04) + ((Dither.Hash01(h.X, h.Y, 51) - 0.5) * 0.5), h.X, h.Y));
        pit.RightFace(x0, [(y0, 0), (y1, 0), (y1, -26), (y0, -26)], _ => Rgb.Of(24, 22, 26));
        int steps = 7;
        double depth = (x1 - x0) / steps;
        for (int k = steps - 1; k >= 0; k--)
        {
            double hi = x1 - (k * depth);
            double lo = hi - depth;
            double z = -(k * 3.2);
            Rgb tread = (k % 2 == 0 ? Pal.Concrete[4] : Pal.Concrete[1]).Darker(k * 0.05);
            pit.Quad(lo, y0, hi, y1, z, h => hi - h.Gx < 0.06 ? Pal.Concrete[5].Darker(k * 0.05) : k == 0 && hi - h.Gx < 0.14 ? Pal.Yellow : Dither.Pick([tread.Darker(0.15), tread], 0.5 + ((Dither.Hash01(h.X, h.Y, 52) - 0.5) * 1.2), h.X, h.Y));
        }

        Pt[] opening = [.. new[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) }.Select(p => s.P(p.Item1, p.Item2, 0))];
        lot.Floor.Canvas.FillPolygon(opening, (x, y) => pit.Canvas.IsOpaque(x, y) ? pit.Canvas.Get(x, y) : Rgb.Of(24, 22, 26));

        foreach (double lampY in new[] { 0.2 })
        {
            s.Post(0.24, 1.7, 0, 3, Pal.Iron[1], 3);
            s.Post(0.24, 1.7, 3, 34, Pal.Iron[2], 2);
            (int gx, int gy) = At(s, 0.24, 1.7, 40);
            Ball(c, gx, gy, 5, 5, Globe, 0.5, 61);
            c.Set(gx - 2, gy - 2, Globe[4]);
            c.Set(gx - 1, gy - 3, Globe[4]);
            s.Drum(0.24, 1.7, 2.5, 34, 36, Pal.Iron[3]);
            s.Drum(0.24, 1.7, 2.5, 44, 46, Pal.Iron[3]);
        }

        s.Post(0.3, 0.2, 0, 36, Pal.Iron[2], 2);
        s.Post(1.85, 0.2, 0, 36, Pal.Iron[2], 2);
        Face board = s.Board(0.15, 1.95, 0.2, 24, 37, Rgb.Of(32, 56, 48));
        board.Rect(0, 24, board.Length, 1, Pal.Iron[3]);
        board.Rect(0, 36, board.Length, 1, Pal.Iron[3]);
        board.TextCentred(board.Length / 2, 34, "SUBWAY", Pal.White);
        board.Rect(2, 26, 2, 2, Pal.Green);
        board.Rect(board.Length - 4, 26, 2, 2, Pal.Green);

        s.Box(x0 - 0.08, y0 - 0.08, 0, x1 + 0.0, y0, 2, concrete);
        s.Box(x0 - 0.08, y0 - 0.08, 0, x0, y1 + 0.08, 2, concrete);
        s.Box(x0 - 0.08, y1, 0, x1, y1 + 0.08, 2, concrete);
        foreach (double gy in new[] { y0 - 0.04, y1 + 0.04 })
        {
            for (int n = 0; n < 5; n++)
            {
                s.Post(x0 + 0.05 + (n * 0.33), gy, 0, 11, rail);
            }

            s.Line(x0 + 0.05, gy, 11, x1 - 0.03, gy, 11, rail.Lighter(0.2));
            s.Line(x0 + 0.05, gy, 6, x1 - 0.03, gy, 6, rail);
            s.Post(x1 - 0.03, gy, 0, 11, rail);
        }
    }

    public static void HotdogCart(Lot lot)
    {
        Scene s = lot.S;
        Canvas c = s.Canvas;
        Rgb red = Pal.Red;
        s.Line(0.4, 0.38, 11, 0.05, 0.38, 17, Pal.Iron[3]);
        s.Line(0.4, 0.62, 11, 0.05, 0.62, 17, Pal.Iron[3]);
        s.Line(0.05, 0.38, 17, 0.05, 0.62, 17, Pal.Iron[3]);
        s.Post(1.5, 0.5, 0, 8, Pal.Iron[3], 2);
        s.Post(0.45, 0.5, 0, 8, Pal.Iron[3], 2);
        (Face front, Face side) = s.Block(0.4, 0.25, 1.6, 0.75, 7, 17, Mats.Chrome());
        front.Rect(0, 10, front.Length, 2, red);
        front.Rect(3, 12, 17, 5, Rgb.Of(236, 230, 210));
        front.Rect(3, 12, 17, 1, Pal.Black.Lighter(0.1));
        front.TextCentred(11, 16, "DOGS", red.Darker(0.15));
        front.Rect(1, 8, 2, 1, Pal.Yellow);
        front.Rect(4, 8, 2, 1, red);
        side.Rect(1, 10, side.Length - 2, 2, red);
        side.Rect(2, 12, 4, 4, Pal.Iron[1]);
        s.Box(0.38, 0.23, 17, 1.62, 0.77, 18, Pal.Metal[3]);
        s.Quad(0.45, 0.3, 1.3, 0.7, 18, h => Dither.Hash01(h.X, h.Y, 71) > 0.88 ? Pal.Iron[3] : Pal.Iron[0]);
        foreach (double gx in new[] { 0.55, 0.75, 0.95, 1.15 })
        {
            s.Line(gx, 0.38, 18, gx, 0.62, 18, Rgb.Of(150, 70, 56));
            s.Dot(gx, 0.5, 18, 0, -1, Rgb.Of(214, 150, 96));
        }

        s.Drum(1.78, 0.5, 3, 4, 13, Pal.Whitewash[3]);
        s.Drum(1.78, 0.5, 2, 13, 14, Pal.Metal[3]);
        foreach (int wx in new[] { 0 })
        {
            (int gx, int gy) = At(s, 0.85, 0.75, 5);
            for (int dy = -5; dy <= 5; dy++)
            {
                for (int dx = -5; dx <= 5; dx++)
                {
                    int d = (dx * dx) + (dy * dy);
                    if (d <= 30)
                    {
                        c.Set(gx + dx, gy + dy, d <= 4 ? Pal.Metal[3] : d <= 16 ? Pal.Iron[2] : Pal.Black);
                    }
                }
            }
        }

        s.Post(1.0, 0.5, 18, 48, Pal.Metal[4]);
        (int ux, int uy) = At(s, 1.0, 0.5, 46);
        double rx = 19;
        double rise = rx * 0.4;
        for (int py = (int)(uy - rise); py <= uy + 8; py++)
        {
            for (int px = (int)(ux - rx); px <= (int)(ux + rx); px++)
            {
                double dx = (px + 0.5 - ux) / rx;
                double dy = py + 0.5 - uy;
                if (Math.Abs(dx) > 1 || dy < -rise * (1 - Math.Abs(dx)) || dy > rx / 2 * Math.Sqrt(1 - (dx * dx)) * 0.7)
                {
                    continue;
                }

                int stripe = (int)Math.Floor((px - ux + rx) / 4.0);
                Rgb color = stripe % 2 == 0 ? Rgb.Of(206, 60, 48) : Rgb.Of(236, 230, 208);
                c.Set(px, py, dx > 0.35 ? color.Darker(0.22) : color);
            }
        }

        for (int px = (int)(ux - rx); px <= (int)(ux + rx); px += 4)
        {
            c.Set(px, uy + 7 - (int)(Math.Abs(px - ux) / rx * 3), Rgb.Of(236, 230, 208));
        }

        c.Set(ux, (int)(uy - rise) - 1, Pal.Metal[4]);
        (int sx, int sy) = At(s, 1.0, 0.5, 18);
        Plume(lot.Before.Canvas, sx - 2, sy - 1, 11, 3, 9);
    }

    public static void StreetTree(Lot lot)
    {
        Scene s = lot.S;
        Rgb[] bark = [Rgb.Hex(0x3A2A20), Rgb.Hex(0x5C4330), Rgb.Hex(0x7C5C40)];
        lot.Floor.Quad(0.12, 0.12, 0.88, 0.88, 0, h =>
        {
            bool border = h.Gx < 0.17 || h.Gx > 0.83 || h.Gy < 0.17 || h.Gy > 0.83;
            bool hole = h.Gx is > 0.4 and < 0.6 && h.Gy is > 0.4 and < 0.6;
            bool bar = (int)Math.Floor(h.Gx * 16) % 3 == 0 || (int)Math.Floor(h.Gy * 16) % 3 == 0;
            return hole ? Pal.Soil[1] : border ? Pal.Iron[3] : bar ? Pal.Iron[1] : Pal.Black;
        });
        (int cx, int cy) = At(s, 0.5, 0.5);
        double[] corners = [0.2, 0.8];
        foreach (double gy in corners)
        {
            s.Line(0.2, gy, 9, 0.8, gy, 9, Pal.Iron[3]);
        }

        s.Line(0.2, 0.2, 9, 0.2, 0.8, 9, Pal.Iron[2]);
        s.Line(0.2, 0.2, 9, 0.8, 0.2, 9, Pal.Iron[3]);
        s.Post(0.2, 0.2, 0, 10, Pal.Iron[3]);
        s.Post(0.8, 0.2, 0, 10, Pal.Iron[3]);
        s.Post(0.2, 0.8, 0, 10, Pal.Iron[3]);
        for (int up = 0; up < 22; up++)
        {
            int w = up < 2 ? 3 : 2;
            for (int i = 0; i < w; i++)
            {
                s.Canvas.Set(cx - (w / 2) + i, cy - up, i == 0 ? bark[2] : bark[1]);
            }
        }

        s.Canvas.Set(cx + 1, cy - 12, bark[0]);
        s.Canvas.Set(cx + 1, cy - 17, bark[0]);
        s.Line(0.8, 0.8, 9, 0.2, 0.8, 9, Pal.Iron[2]);
        s.Line(0.8, 0.8, 9, 0.8, 0.2, 9, Pal.Iron[3]);
        s.Line(0.2, 0.8, 4, 0.8, 0.8, 4, Pal.Iron[2]);
        s.Line(0.8, 0.8, 4, 0.8, 0.2, 4, Pal.Iron[3]);
        s.Post(0.8, 0.8, 0, 11, Pal.Iron[3], 2);
        s.Dot(0.8, 0.8, 11, 0, 0, Pal.Iron[4]);
        s.Dot(0.2, 0.2, 10, 0, 0, Pal.Iron[4]);
        s.Dot(0.8, 0.2, 10, 0, 0, Pal.Iron[4]);
        s.Dot(0.2, 0.8, 10, 0, 0, Pal.Iron[4]);
        Nature.Blobs(lot.Before.Canvas, cx, cy + 1, [(0, 27, 7, 7), (-4, 22, 5, 5), (4, 23, 5, 5), (0, 32, 5, 5), (-2, 30, 5, 5)], Nature.Light, 207);
    }

    public static void JerseyBarrier(Lot lot)
    {
        Scene s = lot.S;
        Rgb concrete = Pal.Concrete[3];
        (double Y0, double Y1, int Z0, int Z1)[] layers = [(0.26, 0.74, 0, 2), (0.28, 0.72, 2, 4), (0.31, 0.69, 4, 6), (0.34, 0.66, 6, 9), (0.36, 0.64, 9, 11), (0.37, 0.63, 11, 14)];
        foreach ((double y0, double y1, int z0, int z1) in layers)
        {
            s.Box(0.04, y0, z0, 0.96, y1, z1, concrete);
        }

        foreach ((double y0, double y1, int z0, int z1) in layers)
        {
            Face f = s.Front(y1, 0.04, 0.96);
            f.Fill(0, z0, f.Length, z1 - z0, (u, v) =>
            {
                int vz = z0 + v;
                double grain = (Dither.Hash01(u / 3, vz / 2, 81) * 0.7) + (Dither.Hash01(u, vz, 86) * 0.3);
                double stain = Dither.Hash01(u / 3, 7, 82) > 0.55 ? Math.Max(0, vz / 14.0 - 0.2) * 1.6 : 0;
                double idx = 2.7 + ((grain - 0.5) * 0.7) - stain;
                if (vz is >= 10 and <= 12 && Dither.Hash01(u / 2, 5, 85) > 0.18)
                {
                    return Dither.Pick([Rgb.Of(122, 80, 66), Rgb.Of(150, 94, 70), Rgb.Of(172, 120, 92)], 1.0 + ((grain - 0.5) * 1.2), u, vz);
                }

                if (v == 0 && vz > 0)
                {
                    idx -= 0.5;
                }

                return Dither.Pick(Pal.Concrete, idx, u, vz);
            });
        }

        Face end = s.SideFace(0.96, 0.27, 0.73);
        end.Fill(0, 0, end.Length, 14, (u, v) => Dither.Pick(Pal.Concrete, 1.8 + ((Dither.Hash01(u, v, 83) - 0.5) * 1.2), u, v));
        Face top = s.Front(0.63, 0.04, 0.96);
        top.Rect(2, 13, 1, 1, Pal.Concrete[1]);
        top.Rect(3, 12, 2, 1, Pal.Concrete[0]);
        top.Rect(11, 6, 1, 1, Pal.Concrete[1]);
        top.Rect(12, 5, 2, 1, Pal.Concrete[5]);
        s.Quad(0.04, 0.37, 0.96, 0.63, 14, h => Dither.Pick(Pal.Concrete, 3.6 + ((Dither.Hash01(h.X, h.Y, 84) - 0.5) * 1.4), h.X, h.Y));
        s.Dot(0.04, 0.5, 14, 1, 1, Pal.Concrete[1]);
        s.Dot(0.04, 0.5, 14, 2, 2, Pal.Concrete[1]);
    }
}

/// <summary>One 32x16 decal being built: colours are blended over each other with an alpha, and fade out toward the diamond's rim.</summary>
sealed class GrimeTile(int seed)
{
    private readonly double[] red = new double[512];
    private readonly double[] green = new double[512];
    private readonly double[] blue = new double[512];
    private readonly double[] alpha = new double[512];

    public int Seed { get; } = seed;

    public Random Rng { get; } = new(seed);

    public static (double Gx, double Gy) Cell(int x, int y)
    {
        double a = (x + 0.5 - 16) / 16.0;
        double b = (y + 0.5) / 8.0;
        return ((a + b) / 2, (b - a) / 2);
    }

    public static (int X, int Y) Px(double gx, double gy) => ((int)Math.Floor(16 + (16 * (gx - gy))), (int)Math.Floor(8 * (gx + gy)));

    public double Noise(double gx, double gy, double scale, int salt)
    {
        double fx = gx * scale;
        double fy = gy * scale;
        int ix = (int)Math.Floor(fx);
        int iy = (int)Math.Floor(fy);
        double tx = fx - ix;
        double ty = fy - iy;
        tx = tx * tx * (3 - (2 * tx));
        ty = ty * ty * (3 - (2 * ty));
        double H(int i, int j) => Dither.Hash01(i, j, Seed + salt);
        return (((H(ix, iy) * (1 - tx)) + (H(ix + 1, iy) * tx)) * (1 - ty)) + (((H(ix, iy + 1) * (1 - tx)) + (H(ix + 1, iy + 1) * tx)) * ty);
    }

    public (double Gx, double Gy) Spot(double margin = 0.18) => (margin + (Rng.NextDouble() * (1 - (2 * margin))), margin + (Rng.NextDouble() * (1 - (2 * margin))));

    public void Dot(int x, int y, Rgb color, double opacity)
    {
        if (!GroundArt.Inside(x, y) || opacity <= 0)
        {
            return;
        }

        double m = (Math.Abs(x + 0.5 - 16) / 16.0) + (Math.Abs(y + 0.5 - 8) / 8.0);
        opacity *= Math.Clamp((0.98 - m) / 0.24, 0, 1);
        if (opacity <= 0)
        {
            return;
        }

        int i = (y * 32) + x;
        double keep = alpha[i] * (1 - opacity);
        double total = opacity + keep;
        red[i] = ((color.R * opacity) + (red[i] * keep)) / total;
        green[i] = ((color.G * opacity) + (green[i] * keep)) / total;
        blue[i] = ((color.B * opacity) + (blue[i] * keep)) / total;
        alpha[i] = total;
    }

    public void At(double gx, double gy, Rgb color, double opacity)
    {
        (int x, int y) = Px(gx, gy);
        Dot(x, y, color, opacity);
    }

    public void Blob(double gx, double gy, double rx, double ry, Rgb color, double opacity, double rough = 0.3, int salt = 0, double soft = 3.0)
    {
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                (double cx, double cy) = Cell(x, y);
                double dx = (cx - gx) / rx;
                double dy = (cy - gy) / ry;
                double d = Math.Sqrt((dx * dx) + (dy * dy)) + ((Noise(cx, cy, 9, salt) - 0.5) * rough) + ((Dither.Hash01(x, y, Seed + salt) - 0.5) * rough * 0.4);
                if (d >= 1 || (d > 0.7 && Dither.Threshold(x, y) > (1 - d) * 3.4))
                {
                    continue;
                }

                Dot(x, y, color, opacity * Math.Clamp((1 - d) * soft, 0, 1));
            }
        }
    }

    public void Flat(double gx, double gy, double w, double h, Rgb color, double opacity)
    {
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                (double cx, double cy) = Cell(x, y);
                if (cx >= gx && cx < gx + w && cy >= gy && cy < gy + h)
                {
                    Dot(x, y, color, opacity);
                }
            }
        }
    }

    public void Item(double gx, double gy, double w, double h, Rgb color, double opacity = 0.9)
    {
        w *= 1.5;
        h *= 1.5;
        Flat(gx + 0.02, gy + 0.04, w, h, Rgb.Of(20, 16, 18), opacity * 0.55);
        Flat(gx, gy, w, h, color, opacity);
        (int x, int y) = Px(gx + (w * 0.2), gy + (h * 0.2));
        Dot(x, y, color.Lighter(0.4), opacity);
    }

    public void Stroke(double gx0, double gy0, double gx1, double gy1, Rgb color, double opacity, double wobble = 0.0, bool thick = false)
    {
        int steps = (int)(Math.Max(Math.Abs(gx1 - gx0), Math.Abs(gy1 - gy0)) * 56) + 1;
        for (int n = 0; n <= steps; n++)
        {
            double t = n / (double)steps;
            double jitter = (Noise(t * 3, 0.5, 7, 55) - 0.5) * wobble;
            double gx = gx0 + ((gx1 - gx0) * t) + (jitter * (gy1 - gy0));
            double gy = gy0 + ((gy1 - gy0) * t) - (jitter * (gx1 - gx0));
            At(gx, gy, color, opacity);
            if (thick)
            {
                At(gx + 0.02, gy, color, opacity * 0.7);
            }
        }
    }

    public void Crack(double gx, double gy, double angle, double length, Rgb color, double opacity, int branches = 2)
    {
        double x = gx;
        double y = gy;
        double dir = angle;
        for (int n = 0; n < (int)(length * 48); n++)
        {
            At(x, y, color, opacity);
            At(x + 0.022, y, color, opacity * 0.6);
            if (n % 3 == 0)
            {
                At(x + 0.02, y + 0.03, color.Lighter(0.3), opacity * 0.3);
            }

            dir += (Rng.NextDouble() - 0.5) * 0.9;
            x += Math.Cos(dir) * 0.021;
            y += Math.Sin(dir) * 0.021;
            if (branches > 0 && n > 6 && Rng.NextDouble() < 0.07)
            {
                Crack(x, y, dir + (Rng.NextDouble() < 0.5 ? 0.9 : -0.9), length * 0.4, color, opacity * 0.9, branches - 1);
                branches--;
            }
        }
    }

    public void Specks(int count, Rgb color, double opacity, double margin = 0.12)
    {
        for (int n = 0; n < count; n++)
        {
            (double gx, double gy) = Spot(margin);
            At(gx, gy, color, opacity * (0.5 + (Rng.NextDouble() * 0.5)));
        }
    }

    public void Wash(Func<double, double, double> density, Rgb color, double opacity, int salt = 0)
    {
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                (double gx, double gy) = Cell(x, y);
                double d = density(gx, gy) + ((Dither.Hash01(x, y, Seed + salt) - 0.5) * 0.25);
                if (d > 0)
                {
                    Dot(x, y, color, Math.Min(opacity, opacity * d));
                }
            }
        }
    }

    public void Flush(Canvas sheet, int left, int top)
    {
        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                int i = (y * 32) + x;
                int a = (int)Math.Round(alpha[i] * 255);
                if (a >= 10)
                {
                    sheet.Set(left + x, top + y, Rgb.Of((int)Math.Round(red[i]), (int)Math.Round(green[i]), (int)Math.Round(blue[i])) with { Tag = (byte)(255 - Math.Min(a, 254)) });
                }
            }
        }
    }
}

/// <summary>The 32 looks of Tiles/Grime.png.</summary>
static class GrimeArt
{
    public static void Paint(GrimeTile t, int row, int col)
    {
        switch (row)
        {
            case 0:
                Rubbish(t, col);
                break;
            case 1:
                Stains(t, col);
                break;
            case 2:
                Cracks(t, col);
                break;
            default:
                Soot(t, col);
                break;
        }
    }

    private static void Rubbish(GrimeTile t, int col)
    {
        Rgb paper = Rgb.Of(224, 220, 204);
        switch (col)
        {
            case 0:
                for (int n = 0; n < 7; n++)
                {
                    (double gx, double gy) = t.Spot(0.2);
                    t.Item(gx, gy, 0.06 + (t.Rng.NextDouble() * 0.06), 0.05 + (t.Rng.NextDouble() * 0.05), n % 3 == 0 ? Rgb.Of(196, 190, 172) : paper);
                }

                break;
            case 1:
                t.Item(0.3, 0.5, 0.14, 0.07, Rgb.Of(176, 184, 186));
                t.Item(0.36, 0.52, 0.04, 0.07, Rgb.Of(176, 54, 44));
                t.Item(0.6, 0.3, 0.12, 0.07, Rgb.Of(168, 176, 178));
                t.Item(0.64, 0.32, 0.04, 0.06, Rgb.Of(58, 98, 156));
                t.Item(0.5, 0.7, 0.04, 0.04, Rgb.Of(150, 130, 70));
                break;
            case 2:
                t.Item(0.3, 0.3, 0.07, 0.1, Rgb.Of(232, 228, 214));
                t.Flat(0.3, 0.3, 0.07, 0.03, Rgb.Of(176, 54, 44), 0.9);
                t.Item(0.28, 0.27, 0.09, 0.03, Rgb.Of(70, 66, 70));
                t.Item(0.62, 0.55, 0.12, 0.07, Rgb.Of(226, 222, 208));
                t.Flat(0.62, 0.55, 0.03, 0.07, Rgb.Of(60, 56, 60), 0.9);
                t.Stroke(0.55, 0.62, 0.5, 0.78, Rgb.Of(206, 70, 60), 0.9);
                t.Blob(0.7, 0.7, 0.06, 0.04, Rgb.Of(64, 40, 28), 0.4);
                break;
            case 3:
                t.Item(0.25, 0.5, 0.1, 0.07, Rgb.Of(226, 184, 70));
                t.Item(0.5, 0.25, 0.1, 0.07, Rgb.Of(184, 58, 50));
                t.Item(0.62, 0.62, 0.09, 0.06, Rgb.Of(70, 110, 170));
                t.Item(0.4, 0.7, 0.07, 0.05, Rgb.Of(230, 226, 210));
                t.Item(0.72, 0.3, 0.05, 0.05, Rgb.Of(214, 120, 54));
                break;
            case 4:
                for (int n = 0; n < 9; n++)
                {
                    (double gx, double gy) = t.Spot(0.2);
                    t.Item(gx, gy, 0.05, 0.025, Rgb.Of(226, 220, 204), 0.9);
                    t.At(gx + 0.045, gy + 0.01, Rgb.Of(214, 120, 50), 0.9);
                }

                t.Blob(0.5, 0.5, 0.14, 0.1, Rgb.Of(80, 76, 72), 0.25);
                break;
            case 5:
                t.Item(0.28, 0.4, 0.3, 0.06, Rgb.Of(74, 134, 90));
                t.Flat(0.3, 0.41, 0.08, 0.02, Rgb.Of(166, 224, 176), 0.85);
                t.Item(0.58, 0.38, 0.04, 0.05, Rgb.Of(60, 110, 74));
                t.Item(0.7, 0.62, 0.04, 0.04, Rgb.Of(190, 190, 186));
                t.Blob(0.45, 0.46, 0.14, 0.06, Rgb.Of(60, 100, 70), 0.25);
                break;
            case 6:
                t.Item(0.25, 0.3, 0.38, 0.26, Rgb.Of(160, 124, 82), 0.85);
                t.Stroke(0.44, 0.3, 0.44, 0.56, Rgb.Of(206, 178, 124), 0.9);
                t.Stroke(0.25, 0.43, 0.63, 0.43, Rgb.Of(112, 82, 52), 0.8);
                t.Flat(0.55, 0.3, 0.08, 0.06, Rgb.Of(112, 82, 52), 0.8);
                t.Blob(0.32, 0.5, 0.05, 0.04, Rgb.Of(110, 80, 50), 0.5);
                t.Item(0.7, 0.62, 0.07, 0.05, Rgb.Of(146, 112, 74));
                break;
            default:
                t.Blob(0.5, 0.5, 0.3, 0.26, Rgb.Of(60, 62, 70), 0.28, 0.4);
                t.Item(0.28, 0.32, 0.26, 0.2, Rgb.Of(180, 178, 168), 0.62);
                t.Item(0.46, 0.5, 0.24, 0.18, Rgb.Of(196, 194, 184), 0.6);
                t.Stroke(0.3, 0.38, 0.5, 0.38, Rgb.Of(60, 58, 64), 0.7);
                t.Stroke(0.3, 0.44, 0.46, 0.44, Rgb.Of(60, 58, 64), 0.6);
                t.Stroke(0.5, 0.56, 0.68, 0.56, Rgb.Of(60, 58, 64), 0.7);
                t.Stroke(0.5, 0.62, 0.64, 0.62, Rgb.Of(60, 58, 64), 0.6);
                break;
        }
    }

    private static void Stains(GrimeTile t, int col)
    {
        switch (col)
        {
            case 0:
                t.Blob(0.5, 0.5, 0.3, 0.24, Rgb.Of(24, 20, 22), 0.62, 0.35, 1);
                t.Blob(0.46, 0.46, 0.14, 0.11, Rgb.Of(10, 8, 10), 0.5, 0.3, 2);
                for (int n = 0; n < 16; n++)
                {
                    double a = n * Math.Tau / 16;
                    Rgb sheen = n % 3 == 0 ? Rgb.Of(110, 80, 150) : n % 3 == 1 ? Rgb.Of(70, 130, 140) : Rgb.Of(150, 140, 80);
                    t.At(0.5 + (Math.Cos(a) * 0.27), 0.5 + (Math.Sin(a) * 0.21), sheen, 0.5);
                }

                t.Specks(5, Rgb.Of(30, 24, 26), 0.6);
                break;
            case 1:
                for (int n = 0; n < 3; n++)
                {
                    double gy = 0.3 + (n * 0.17);
                    t.Stroke(0.22 + (n * 0.05), gy, 0.78, gy + 0.05, Rgb.Of(150, 80, 40), 0.42, 0.5, true);
                    t.Stroke(0.3, gy + 0.02, 0.6, gy + 0.04, Rgb.Of(110, 54, 30), 0.35);
                }

                t.Blob(0.28, 0.42, 0.09, 0.07, Rgb.Of(130, 66, 34), 0.45);
                t.Specks(7, Rgb.Of(176, 100, 50), 0.6);
                break;
            case 2:
                for (int n = 0; n < 16; n++)
                {
                    (double gx, double gy) = t.Spot(0.15);
                    Rgb gum = n % 3 == 0 ? Rgb.Of(176, 120, 130) : n % 3 == 1 ? Rgb.Of(60, 56, 56) : Rgb.Of(120, 120, 116);
                    t.At(gx, gy, gum, 0.85);
                    t.At(gx + 0.035, gy + 0.01, gum.Darker(0.3), 0.6);
                }

                break;
            case 3:
                t.Blob(0.5, 0.5, 0.36, 0.3, Rgb.Of(34, 40, 52), 0.44, 0.45, 3, 2.2);
                t.Blob(0.4, 0.55, 0.14, 0.1, Rgb.Of(18, 22, 30), 0.3, 0.4, 4);
                t.Specks(6, Rgb.Of(150, 170, 190), 0.35, 0.25);
                break;
            case 4:
                t.Blob(0.48, 0.5, 0.2, 0.16, Rgb.Of(72, 44, 28), 0.5, 0.4, 5);
                t.Blob(0.48, 0.5, 0.13, 0.1, Rgb.Of(50, 28, 20), 0.35, 0.4, 6);
                for (int n = 0; n < 10; n++)
                {
                    double a = t.Rng.NextDouble() * Math.Tau;
                    double r = 0.2 + (t.Rng.NextDouble() * 0.12);
                    t.At(0.48 + (Math.Cos(a) * r), 0.5 + (Math.Sin(a) * r * 0.8), Rgb.Of(96, 62, 36), 0.55);
                }

                t.Specks(4, Rgb.Of(190, 150, 110), 0.4, 0.2);
                break;
            case 5:
                for (int n = 0; n < 4; n++)
                {
                    (double gx, double gy) = t.Spot(0.22);
                    t.Blob(gx, gy, 0.045, 0.04, Rgb.Of(226, 224, 214), 0.9, 0.4, 10 + n, 4);
                    t.At(gx + 0.01, gy + 0.01, Rgb.Of(60, 58, 52), 0.8);
                    t.At(gx - 0.05, gy + 0.04, Rgb.Of(220, 218, 206), 0.7);
                }

                break;
            case 6:
                t.Blob(0.5, 0.5, 0.36, 0.1, Rgb.Of(26, 26, 30), 0.5, 0.6, 7, 2.4);
                t.Blob(0.4, 0.58, 0.2, 0.06, Rgb.Of(20, 20, 24), 0.4, 0.5, 8, 2.4);
                t.Wash((gx, gy) => 0.4 - Math.Abs(gy - 0.5 - ((gx - 0.5) * 0.2)) * 2.5, Rgb.Of(40, 40, 44), 0.25, 3);
                break;
            default:
                t.Blob(0.5, 0.5, 0.3, 0.26, Rgb.Of(88, 66, 44), 0.55, 0.55, 9, 2.6);
                t.Blob(0.6, 0.4, 0.12, 0.1, Rgb.Of(104, 78, 50), 0.4, 0.4, 10);
                t.Blob(0.38, 0.6, 0.1, 0.07, Rgb.Of(60, 44, 30), 0.45, 0.4, 11);
                t.Flat(0.4, 0.5, 0.06, 0.03, Rgb.Of(50, 36, 26), 0.5);
                t.Flat(0.58, 0.6, 0.06, 0.03, Rgb.Of(50, 36, 26), 0.5);
                t.Specks(6, Rgb.Of(120, 92, 62), 0.6, 0.2);
                break;
        }
    }

    private static void Cracks(GrimeTile t, int col)
    {
        Rgb crack = Rgb.Of(24, 22, 24);
        switch (col)
        {
            case 0:
                t.Crack(0.2, 0.3, 0.5, 0.8, crack, 0.75);
                t.Crack(0.8, 0.7, 3.6, 0.5, crack, 0.7, 1);
                break;
            case 1:
                t.Blob(0.5, 0.5, 0.4, 0.3, Rgb.Of(112, 104, 96), 0.55, 0.4, 20, 2.0);
                t.Blob(0.5, 0.5, 0.35, 0.26, Rgb.Of(30, 28, 28), 0.8, 0.4, 24, 3);
                t.Blob(0.5, 0.5, 0.26, 0.18, Rgb.Of(8, 8, 10), 0.9, 0.35, 21, 3);
                t.Specks(10, Rgb.Of(140, 130, 120), 0.8, 0.2);
                t.At(0.38, 0.4, Rgb.Of(150, 140, 130), 0.6);
                t.At(0.64, 0.62, Rgb.Of(150, 140, 130), 0.6);
                t.Crack(0.28, 0.32, 3.9, 0.2, crack, 0.6, 0);
                break;
            case 2:
                t.Flat(0.25, 0.28, 0.5, 0.42, Rgb.Of(24, 24, 28), 0.38);
                t.Stroke(0.25, 0.28, 0.75, 0.28, Rgb.Of(16, 16, 18), 0.6, 0.1);
                t.Stroke(0.25, 0.7, 0.75, 0.7, Rgb.Of(16, 16, 18), 0.6, 0.1);
                t.Stroke(0.25, 0.28, 0.25, 0.7, Rgb.Of(16, 16, 18), 0.6, 0.1);
                t.Stroke(0.75, 0.28, 0.75, 0.7, Rgb.Of(16, 16, 18), 0.6, 0.1);
                t.Specks(10, Rgb.Of(90, 88, 90), 0.5, 0.28);
                break;
            case 3:
                t.Stroke(0.1, 0.52, 0.9, 0.48, Rgb.Of(12, 12, 14), 0.8, 0.5, true);
                t.Stroke(0.12, 0.5, 0.88, 0.46, Rgb.Of(60, 62, 72), 0.4, 0.5);
                t.Specks(5, Rgb.Of(16, 16, 18), 0.6, 0.3);
                break;
            case 4:
                t.Crack(0.2, 0.5, 0.2, 0.7, crack, 0.8, 1);
                for (int n = 0; n < 4; n++)
                {
                    (double gx, double gy) = (0.3 + (n * 0.14), 0.5 + (n * 0.04));
                    (int x, int y) = GrimeTile.Px(gx, gy);
                    Rgb green = n % 2 == 0 ? Rgb.Of(94, 130, 60) : Rgb.Of(120, 150, 72);
                    t.Dot(x, y, Rgb.Of(60, 90, 44), 0.9);
                    t.Dot(x - 1, y - 1, green, 0.9);
                    t.Dot(x + 1, y - 1, green, 0.9);
                    t.Dot(x, y - 2, green.Lighter(0.2), 0.85);
                    t.Dot(x + 2, y - 2, green, 0.8);
                }

                break;
            case 5:
                t.Crack(0.7, 0.7, 3.6, 0.45, crack, 0.75, 1);
                for (int n = 0; n < 12; n++)
                {
                    double a = t.Rng.NextDouble() * Math.Tau;
                    double r = 0.05 + (t.Rng.NextDouble() * 0.2);
                    Rgb chip = n % 2 == 0 ? Rgb.Of(150, 144, 134) : Rgb.Of(60, 58, 56);
                    t.At(0.72 + (Math.Cos(a) * r), 0.72 + (Math.Sin(a) * r), chip, 0.85);
                }

                t.Blob(0.76, 0.76, 0.08, 0.08, Rgb.Of(30, 28, 30), 0.55, 0.4, 22);
                break;
            case 6:
                for (int n = 0; n < 48; n++)
                {
                    double a = n * Math.Tau / 48;
                    t.At(0.5 + (Math.Cos(a) * 0.34), 0.5 + (Math.Sin(a) * 0.34), Rgb.Of(20, 18, 20), 0.75);
                    t.At(0.5 + (Math.Cos(a) * 0.3), 0.5 + (Math.Sin(a) * 0.3), Rgb.Of(150, 146, 140), 0.3);
                }

                t.Blob(0.5, 0.5, 0.24, 0.24, Rgb.Of(60, 58, 60), 0.12, 0.2, 23);
                t.Specks(5, Rgb.Of(90, 60, 40), 0.5, 0.28);
                break;
            default:
                for (int n = 0; n < 9; n++)
                {
                    (double gx, double gy) = t.Spot(0.18);
                    double len = 0.06 + (t.Rng.NextDouble() * 0.12);
                    t.Stroke(gx, gy, gx + len, gy + (len * 0.4), n % 2 == 0 ? Rgb.Of(220, 206, 150) : Rgb.Of(232, 230, 220), 0.5, 0.3);
                }

                t.Stroke(0.2, 0.7, 0.8, 0.35, Rgb.Of(16, 16, 18), 0.4, 0.4, true);
                t.Stroke(0.24, 0.76, 0.84, 0.42, Rgb.Of(16, 16, 18), 0.3, 0.4);
                break;
        }
    }

    private static void Soot(GrimeTile t, int col)
    {
        Rgb grime = Rgb.Of(34, 32, 36);
        switch (col)
        {
            case 0:
                t.Wash((gx, gy) => 0.5 + (t.Noise(gx, gy, 5, 1) * 0.7), grime, 0.34);
                break;
            case 1:
                t.Wash((gx, gy) => 0.3 + (t.Noise(gx, gy, 4, 2) * 0.5) + (Math.Max(0, 0.3 - Math.Abs(gy - 0.5)) * 3), grime, 0.34);
                t.Wash((gx, gy) => Math.Max(0, 0.18 - Math.Abs(gy - 0.5)) * 6, Rgb.Of(16, 16, 18), 0.22, 7);
                break;
            case 2:
                t.Wash((gx, gy) => 0.3 + (t.Noise(gx, gy, 4, 3) * 0.5) + (Math.Max(0, 0.3 - Math.Abs(gx - 0.5)) * 3), grime, 0.34);
                t.Wash((gx, gy) => Math.Max(0, 0.18 - Math.Abs(gx - 0.5)) * 6, Rgb.Of(16, 16, 18), 0.22, 8);
                break;
            case 3:
                t.Wash((gx, gy) => 0.25 + (t.Noise(gx, gy, 3, 4) * 0.4), Rgb.Of(60, 54, 48), 0.2);
                t.Wash((gx, gy) => (t.Noise(gx, gy, 7, 5) - 0.55) * 3.2, Rgb.Of(98, 76, 52), 0.4, 9);
                t.Specks(10, Rgb.Of(70, 52, 38), 0.6, 0.15);
                break;
            case 4:
                t.Wash((gx, gy) => 0.35 + (t.Noise(gx, gy, 4, 6) * 0.7), Rgb.Of(150, 140, 124), 0.2);
                t.Wash((gx, gy) => (t.Noise(gx, gy, 8, 7) - 0.6) * 3, Rgb.Of(176, 166, 146), 0.26, 10);
                t.Specks(14, Rgb.Of(200, 190, 168), 0.4, 0.12);
                break;
            case 5:
                t.Wash((gx, gy) => 0.8 + (t.Noise(gx, gy, 5, 8) * 0.9), Rgb.Of(24, 22, 26), 0.4);
                t.Specks(12, Rgb.Of(10, 10, 12), 0.5, 0.12);
                t.Wash((gx, gy) => (t.Noise(gx, gy, 8, 9) - 0.62) * 3, Rgb.Of(60, 56, 56), 0.2, 11);
                break;
            case 6:
                t.Wash((gx, gy) => 0.3 + (t.Noise(gx, gy, 4, 10) * 0.4), grime, 0.22);
                t.Wash((gx, gy) => Math.Max(0, 0.14 - Math.Abs(gy - gx)) * 7, Rgb.Of(16, 16, 20), 0.3, 12);
                t.Wash((gx, gy) => Math.Max(0, 0.12 - Math.Abs(gy - (1 - gx))) * 6, Rgb.Of(16, 16, 20), 0.22, 13);
                for (int n = 0; n < 6; n++)
                {
                    (int x, int y) = (6 + (n * 4) + t.Rng.Next(0, 3), t.Rng.Next(2, 6));
                    for (int j = 0; j < 7; j++)
                    {
                        t.Dot(x, y + j, Rgb.Of(20, 20, 24), 0.25 - (j * 0.02));
                    }
                }

                break;
            default:
                t.Wash((gx, gy) => 0.4 + (t.Noise(gx, gy, 6, 11) * 0.8), Rgb.Of(44, 36, 30), 0.3);
                t.Wash((gx, gy) => (t.Noise(gx, gy, 10, 12) - 0.5) * 2.4, Rgb.Of(20, 18, 20), 0.34, 14);
                t.Specks(8, Rgb.Of(120, 90, 50), 0.4, 0.15);
                break;
        }
    }
}


static partial class Plans
{
    public static IEnumerable<Plan> Annexes() =>
    [
        new("Annex_TrainingYard", 8, 6, AnnexArt.TrainingYard, 120),
        new("Annex_PrintingPress", 5, 6, AnnexArt.PrintingPress, 120),
        new("Annex_RitualChamber", 7, 7, AnnexArt.RitualChamber, 160),
        new("Annex_Armory", 6, 4, AnnexArt.Armory, 100),
        new("Annex_Safehouse", 6, 4, AnnexArt.Safehouse, 100),
        new("Annex_Infirmary", 6, 5, AnnexArt.Infirmary, 120),
        new("Annex_Dormitory", 8, 5, AnnexArt.Dormitory, 160),
        new("Annex_Pantry", 7, 5, AnnexArt.Pantry, 120),
        new("Annex_BroadcastBooth", 3, 3, AnnexArt.BroadcastBooth, 260),
        new("Annex_Watchtower", 3, 3, AnnexArt.Watchtower, 280),
    ];
}

/// <summary>The structures the cult builds on the land round its home, each filling a plot of the town's own size.</summary>
static class AnnexArt
{
    private static readonly Rgb Cloth = Pal.Crimson[2];

    /// <summary>A bare plot of the cult's land under whatever stands on it.</summary>
    private static void Ground(Lot lot) => lot.Base(Paving.Dirt, true);

    /// <summary>A fence along one edge with a gap left for a gate.</summary>
    private static void Rail(Scene s, double x0, double y0, double x1, double y1, Rgb color, int height, double gate0 = -1, double gate1 = -1)
    {
        bool alongX = Math.Abs(x1 - x0) > Math.Abs(y1 - y0);
        double from = alongX ? x0 : y0;
        double to = alongX ? x1 : y1;
        if (gate0 < 0)
        {
            s.Fence(x0, y0, x1, y1, color, height, 0.5, [height / 2, height - 2], false);
            return;
        }

        if (alongX)
        {
            s.Fence(from, y0, gate0, y1, color, height, 0.5, [height / 2, height - 2], false);
            s.Fence(gate1, y0, to, y1, color, height, 0.5, [height / 2, height - 2], false);
        }
        else
        {
            s.Fence(x0, from, x1, gate0, color, height, 0.5, [height / 2, height - 2], false);
            s.Fence(x0, gate1, x1, to, color, height, 0.5, [height / 2, height - 2], false);
        }
    }

    /// <summary>A standing training dummy: a post with a crossbar and a sack for a head.</summary>
    private static void Dummy(Scene s, double x, double y)
    {
        s.Post(x, y, 0, 15, Pal.Wood[2], 2);
        s.Line(x - 0.3, y, 11, x + 0.3, y, 11, Pal.Wood[3]);
        s.Line(x - 0.3, y, 10, x + 0.3, y, 10, Pal.Wood[1]);
        s.Drum(x, y, 3, 15, 19, Pal.Cream[2], Pal.Cream[3]);
        s.Box(x - 0.18, y - 0.08, 0, x + 0.18, y + 0.08, 3, Pal.Wood[0]);
    }

    public static void TrainingYard(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Gravel, 0.6, 0.6, 7.4, 5.4, true);
        lot.Patch(Paving.Soil, 2.6, 1.8, 5.4, 4.4, true);
        Rail(s, 0.2, 0.2, 7.8, 0.2, Pal.Wood[2], 10);
        Rail(s, 0.2, 0.2, 0.2, 5.8, Pal.Wood[2], 10);
        Rail(s, 7.8, 0.2, 7.8, 5.8, Pal.Wood[2], 10);
        Rail(s, 0.2, 5.8, 7.8, 5.8, Pal.Wood[2], 10, 3.2, 4.8);

        Material planks = Mats.Planks(Pal.Weathered, 211, 3.0);
        (Face wall, Face end) = s.Block(0.5, 0.35, 5.0, 0.95, 0, 30, planks);
        for (int hold = 0; hold < 26; hold++)
        {
            int u = 3 + (int)(Dither.Hash(hold, 1, 212) % 74);
            int v = 3 + (int)(Dither.Hash(hold, 2, 212) % 23);
            wall.Rect(u, v, 2, 2, hold % 3 == 0 ? Pal.Red : hold % 3 == 1 ? Pal.Yellow : Pal.Blue);
        }

        end.Part(2, 2, 8, 26, Mats.Plain(Pal.Wood[1]));
        s.Line(5.0, 0.65, 30, 5.0, 0.65, 36, Pal.Wood[2]);
        wall.Banner(wall.U(0.9), 50, 14, 20, Cloth);

        foreach ((double x, double y) in new[] { (1.0, 2.0), (1.0, 3.2), (1.0, 4.4) })
        {
            Dummy(s, x, y);
        }

        s.Tyres(6.2, 1.6, 3);
        s.Tyres(6.9, 2.4, 2);
        s.Tyres(6.2, 3.2, 3);
        s.Tyres(6.9, 4.0, 1);
        s.Post(2.4, 4.9, 0, 26, Pal.Iron[2], 2);
        s.Post(3.4, 4.9, 0, 26, Pal.Iron[2], 2);
        s.Line(2.4, 4.9, 25, 3.4, 4.9, 25, Pal.Iron[4]);
        s.Line(2.4, 4.9, 20, 3.4, 4.9, 20, Pal.Iron[3]);

        double ring = 0.0;
        foreach ((double x, double y) in new[] { (3.4, 2.2), (5.2, 2.2), (3.4, 3.9), (5.2, 3.9) })
        {
            s.Post(x, y, 0, 9, Pal.Wood[1], 2);
            ring += 1;
        }

        foreach (int z in new[] { 4, 7 })
        {
            s.Line(3.4, 2.2, z, 5.2, 2.2, z, Pal.Red);
            s.Line(5.2, 2.2, z, 5.2, 3.9, z, Pal.Red);
            s.Line(3.4, 3.9, z, 5.2, 3.9, z, Pal.Red);
            s.Line(3.4, 2.2, z, 3.4, 3.9, z, Pal.Red);
        }

        s.Box(6.9, 5.0, 0, 7.5, 5.5, 4, Pal.Cream[2]);
        s.Box(6.95, 4.55, 0, 7.4, 4.95, 3, Pal.Cream[1]);
        s.Box(0.55, 5.0, 0, 1.4, 5.5, 3, Pal.Wood[2]);
        s.Line(0.55, 5.1, 6, 1.4, 5.1, 6, Pal.Iron[3]);
        s.Line(0.6, 5.3, 8, 1.35, 5.3, 8, Pal.Iron[3]);
        s.Post(3.2, 5.8, 0, 38, Pal.Wood[2], 2);
        s.Post(4.8, 5.8, 0, 38, Pal.Wood[2], 2);
        Face gate = s.Front(5.8, 3.2, 4.8);
        gate.Banner(gate.U(4.0), 60, 14, 22, Cloth);
        lot.Weeds(0.4, 5.6);
        lot.Weeds(7.6, 5.7);
    }
    public static void PrintingPress(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Concrete, 0.4, 3.6, 4.6, 5.8, true);
        Material brick = Mats.Brick(Pal.DimBrick, 221, 3.0);
        (Face front, Face side) = s.Block(0.5, 0.4, 4.5, 3.5, 0, 34, brick);
        s.FlatRoof(0.5, 0.4, 4.5, 3.5, 34, 3, brick, Pal.Concrete[3], Pal.Asphalt);
        s.Chimney(1.3, 1.0, 34, 62, Pal.DimBrick);
        front.Rect(front.U(1.0), 0, 56, 24, Pal.Iron[1]);
        for (int v = 0; v < 24; v += 3)
        {
            front.Rect(front.U(1.0), v, 56, 1, Pal.Iron[3]);
        }

        front.Window(front.U(3.0), 10, 16, 12, Pal.Wood[1]);
        side.Window(side.U(1.2), 12, 14, 12, Pal.Wood[1]);
        side.Window(side.U(2.5), 12, 14, 12, Pal.Wood[1]);
        front.Sign(front.U(2.5), 26, "PRESS", Pal.Crimson[1], Pal.Cream[4], 1, Pal.CultGold);
        front.Banner(front.U(0.7), 44, 8, 14, Cloth, false);
        s.Box(0.7, 3.5, 0, 2.7, 4.2, 3, Pal.Concrete[2]);
        foreach ((double x, double y, int stacks) in new[] { (3.1, 4.0, 3), (3.9, 3.9, 2), (3.4, 5.0, 4), (1.0, 4.9, 2) })
        {
            s.Pallet(x, y, 0);
            for (int n = 0; n < stacks; n++)
            {
                s.Box(x + 0.05, y + 0.05, 3 + (n * 4), x + 0.65, y + 0.5, 6 + (n * 4), n % 2 == 0 ? Pal.White : Pal.Cream[3]);
                s.Line(x + 0.05, y + 0.5, 4 + (n * 4), x + 0.65, y + 0.5, 4 + (n * 4), Pal.Brass);
            }
        }

        s.Barrel(0.7, 5.3, 0, Pal.Iron[2]);
        s.Crate(1.7, 4.4, 0, 0.6, Pal.Wood[3]);
        Face loose = s.Front(5.0, 1.5, 2.3);
        loose.Rect(loose.U(1.5) + 3, 4, 8, 6, Pal.White);
        s.Mailbox(4.3, 5.7, Pal.Blue);
        lot.Weeds(4.5, 5.6);
    }

    public static void RitualChamber(Lot lot)
    {
        Scene s = lot.S;
        lot.Base(Paving.Dirt, true);
        double cx = 3.5;
        double cy = 3.5;
        lot.Floor.Quad(0.3, 0.3, 6.7, 6.7, 0, hit =>
        {
            double dx = hit.Gx - cx;
            double dy = hit.Gy - cy;
            double r = Math.Sqrt((dx * dx) + (dy * dy));
            double a = Math.Atan2(dy, dx);
            if (r > 3.15)
            {
                return null;
            }

            bool ringLine = Math.Abs(r - 2.6) < 0.09 || Math.Abs(r - 1.7) < 0.07;
            bool spoke = r < 2.6 && r > 0.7 && Math.Abs(Math.Sin(a * 4)) < 0.05;
            double edge = r > 2.95 ? -0.8 : 0;
            if (ringLine || spoke)
            {
                return Dither.Hash01(hit.X, hit.Y, 231) < 0.1 ? Pal.Glow : Pal.PaleViolet.Darker(0.25);
            }

            return Dither.Pick(Pal.BlackStone, 1.6 + edge + ((Dither.Hash01(hit.X / 2, hit.Y, 232) - 0.5) * 1.3), hit.X, hit.Y);
        });

        for (int stone = 0; stone < 8; stone++)
        {
            double a = stone * Math.PI / 4;
            double x = cx + (Math.Cos(a) * 2.9);
            double y = cy + (Math.Sin(a) * 2.9);
            int tall = 34 + (int)(Dither.Hash(stone, 1, 233) % 12);
            s.Box(x - 0.22, y - 0.22, 0, x + 0.22, y + 0.22, 6, Pal.BlackStone[2]);
            s.Box(x - 0.17, y - 0.17, 6, x + 0.17, y + 0.17, tall, Pal.BlackStone[1]);
            s.Box(x - 0.1, y - 0.1, tall, x + 0.1, y + 0.1, tall + 5, Pal.BlackStone[3]);
            s.Dot(x + 0.17, y, tall - 8, 0, 0, Pal.Glow);
            s.Dot(x + 0.17, y, tall - 14, 0, 0, Pal.Violet);
            s.Dot(x + 0.17, y, tall - 20, 0, 0, Pal.Glow);
            s.Dot(x, y + 0.17, tall - 12, 0, 0, Pal.Violet);
        }

        s.Box(cx - 0.9, cy - 0.5, 0, cx + 0.9, cy + 0.5, 9, Pal.BlackStone[2]);
        s.Quad(cx - 0.9, cy - 0.5, cx + 0.9, cy + 0.5, 9, hit => Dither.Pick(Pal.BlackStone, 3.2 + ((Dither.Hash01(hit.X, hit.Y, 234) - 0.5) * 0.8), hit.X, hit.Y));
        s.Quad(cx - 0.55, cy - 0.2, cx + 0.55, cy + 0.2, 9, Pal.Crimson[3]);
        s.Candle(cx - 0.6, cy - 0.3, 9, 5);
        s.Candle(cx + 0.6, cy + 0.3, 9, 5);
        s.Brazier(cx - 1.6, cy + 1.6, true);
        s.Brazier(cx + 1.6, cy - 1.6, true);
        s.Brazier(0.7, 6.3, true);
        s.Brazier(6.3, 6.3, true);
        Face front = s.Front(6.9, 2.6, 4.4);
        front.Banner(front.U(3.0), 46, 14, 24, Cloth);
        s.Post(2.6, 6.9, 0, 46, Pal.BlackStone[2], 2);
        s.Post(4.4, 6.9, 0, 46, Pal.BlackStone[2], 2);
        lot.Bush(0.5, 0.6, 0.7, false, Nature.Dry);
        lot.Bush(6.6, 0.7, 0.7, false, Nature.Dry);
    }

    public static void Armory(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Concrete, 0.3, 2.4, 5.7, 3.8, true);
        Material poured = Mats.Panels(Pal.Concrete, 24, 14, 3.0);
        (Face front, Face side) = s.Block(0.6, 0.3, 5.4, 2.4, 0, 26, poured);
        s.FlatRoof(0.6, 0.3, 5.4, 2.4, 26, 2, poured, Pal.Concrete[4], Pal.Asphalt);
        front.Rect(front.U(2.5) - 1, 0, 16, 16, Pal.Iron[1]);
        front.Rect(front.U(2.5) + 3, 2, 10, 12, Pal.Iron[3]);
        front.Rect(front.U(2.5) + 12, 7, 2, 2, Pal.Brass);
        front.Rect(front.U(1.2), 17, 14, 3, Pal.Black);
        front.Rect(front.U(4.2), 17, 14, 3, Pal.Black);
        side.Rect(side.U(1.0), 14, 12, 3, Pal.Black);
        front.Sign(front.U(3.5), 21, "ARMS", Pal.Iron[1], Pal.Yellow, 1, Pal.Yellow);
        front.Banner(front.U(0.5), 34, 8, 14, Cloth, false);
        for (int row = 0; row < 3; row++)
        {
            for (double x = 0.4; x < 2.0; x += 0.45)
            {
                s.Box(x, 3.0 + (row * 0.2), row * 3, x + 0.4, 3.35 + (row * 0.2), (row * 3) + 3, Pal.Cream[2].Darker(0.1 * row));
            }
        }

        for (int row = 0; row < 2; row++)
        {
            for (double x = 4.0; x < 5.6; x += 0.45)
            {
                s.Box(x, 3.0 + (row * 0.2), row * 3, x + 0.4, 3.35 + (row * 0.2), (row * 3) + 3, Pal.Cream[2].Darker(0.1 * row));
            }
        }

        s.Box(2.9, 3.3, 0, 3.9, 3.8, 4, Pal.Wood[1]);
        s.Box(2.95, 3.35, 4, 3.85, 3.75, 5, Pal.Wood[3]);
        s.Crate(0.7, 3.5, 0, 0.6, Pal.Wood[2]);
        s.Crate(4.9, 3.3, 0, 0.7, Pal.BarnRed[2]);
        s.Fence(0.2, 3.9, 5.8, 3.9, Pal.Iron[3], 6, 0.35, [2, 4], false);
        for (double x = 0.4; x < 5.8; x += 0.7)
        {
            s.Line(x, 3.9, 5, x + 0.35, 3.9, 8, Pal.Iron[3]);
            s.Line(x + 0.35, 3.9, 8, x + 0.7, 3.9, 5, Pal.Iron[3]);
        }

        s.Flag(5.2, 0.6, 22, Cloth, Pal.CultGold, Pal.Crimson[1], 26);
    }

    public static void Safehouse(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Gravel, 0.5, 2.0, 5.5, 3.7, true);
        Material wall = Mats.Ashlar(Pal.GreyStone, 241, 2.4, 12, 4);
        (Face back, Face left) = s.Block(0.3, 0.2, 5.7, 0.6, 0, 26, wall);
        (Face face, Face edge) = s.Block(5.3, 0.6, 5.7, 3.7, 0, 26, wall);
        s.Block(0.3, 0.6, 0.7, 3.7, 0, 26, wall);
        for (double x = 0.4; x < 5.6; x += 0.3)
        {
            s.Line(x, 0.3, 26, x + 0.15, 0.3, 30, Pal.Iron[3]);
            s.Line(x + 0.15, 0.3, 30, x + 0.3, 0.3, 26, Pal.Iron[3]);
        }

        Material planks = Mats.Planks(Pal.Weathered, 242, 2.6);
        (Face house, Face houseSide) = s.Block(1.2, 0.8, 4.4, 2.6, 0, 22, planks);
        s.GableX(1.2, 0.8, 4.4, 2.6, 22, 12, 0.3, Pal.Slate, planks);
        house.Rect(house.U(2.8), 0, 12, 16, Pal.Iron[1]);
        house.Rect(house.U(2.8) + 2, 2, 8, 12, Pal.Iron[2]);
        house.Window(house.U(1.6), 9, 12, 8, Pal.Iron[2], false);
        house.Rect(house.U(1.6), 9, 12, 8, Pal.Iron[0]);
        houseSide.Window(houseSide.U(1.7), 9, 10, 8, Pal.Iron[2], false);
        s.Box(3.4, 3.0, 0, 4.9, 3.7, 3, Pal.Concrete[2]);
        s.Slope([new V3(3.5, 3.0, 3), new V3(4.8, 3.0, 3), new V3(4.8, 3.5, 8), new V3(3.5, 3.5, 8)], 3 + (10 * 3.0), 0, 10, hit =>
            Dither.Pick(Pal.Iron, 1.6 + ((Dither.Hash01(hit.X, hit.Y, 243) - 0.5) * 0.9), hit.X, hit.Y));
        s.Dot(4.1, 3.3, 7, 0, 0, Pal.Brass);
        s.Post(0.9, 3.2, 0, 34, Pal.Iron[2], 2);
        s.Box(0.75, 3.05, 34, 1.1, 3.4, 38, Pal.Iron[1]);
        s.Dot(0.9, 3.4, 35, 0, 0, Pal.Red);
        s.Crate(2.0, 3.3, 0, 0.6, Pal.Weathered[3]);
        s.Lantern(5.0, 3.5, 16, Pal.Iron[3]);
        face.Banner(face.U(0.7), 8, 8, 14, Cloth, false);
    }

    public static void Infirmary(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Pavers, 0.4, 3.0, 5.6, 4.7, true);
        Material walls = Mats.Stucco(Pal.Whitewash, 251, 3.8);
        (Face front, Face side) = s.Block(0.6, 0.5, 5.2, 3.0, 0, 26, walls);
        s.Hip(0.6, 0.5, 5.2, 3.0, 26, 12, 0.4, Pal.Copper);
        front.Door(front.U(2.9), Pal.Cream[3], Pal.Whitewash[2], 12, 18, true, true);
        front.Window(front.U(1.0), 8, 14, 11, Pal.Whitewash[2]);
        front.Window(front.U(4.2), 8, 14, 11, Pal.Whitewash[2]);
        side.Window(side.U(0.7), 8, 12, 11, Pal.Whitewash[2]);
        side.Window(side.U(1.9), 8, 12, 11, Pal.Whitewash[2]);
        front.Rect(front.U(2.9) - 7, 22, 15, 5, Pal.Crimson[2]);
        front.Rect(front.U(2.9) - 1, 21, 3, 7, Pal.Cream[4]);
        front.Rect(front.U(2.9) - 5, 23, 11, 3, Pal.Cream[4]);
        front.Banner(front.U(0.5), 36, 8, 14, Cloth, false);
        s.Awning(2.2, 3.7, 3.0, 0.8, 18, 5, Pal.Crimson[2], Pal.Whitewash[4], 3);
        s.Bench(0.9, 3.4, 1.4);
        s.Bench(4.2, 3.4, 1.4);
        s.Box(1.6, 4.2, 5, 2.6, 4.7, 7, Pal.Whitewash[4]);
        s.Post(1.7, 4.3, 0, 5, Pal.Chrome[2]);
        s.Post(2.5, 4.3, 0, 5, Pal.Chrome[2]);
        s.Post(1.7, 4.6, 0, 5, Pal.Chrome[2]);
        s.Post(2.5, 4.6, 0, 5, Pal.Chrome[2]);
        s.Cart(4.8, 4.4);
        lot.Flowers(0.5, 4.8, 8);
        lot.Bush(5.5, 4.8, 0.7);
        lot.Bush(0.4, 0.5, 0.8, false);
    }

    public static void Dormitory(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Gravel, 0.5, 3.0, 7.5, 4.7, true);
        Material planks = Mats.Planks(Pal.Wood, 261, 3.0);
        (Face front, Face side) = s.Block(0.5, 0.4, 7.4, 3.0, 0, 28, planks);
        s.GableY(0.5, 0.4, 7.4, 3.0, 28, 14, 0.4, Pal.Shingle, planks);
        for (int bay = 0; bay < 6; bay++)
        {
            front.Window(front.U(0.9 + (bay * 1.1)), 10, 11, 11, Pal.Cream[3], true, Pal.Wood[0], Pal.BarnRed[2]);
        }

        front.Door(front.U(7.0), Pal.Wood[1], Pal.Cream[3], 12, 18);
        side.Window(side.U(1.0), 10, 12, 11, Pal.Cream[3]);
        side.Window(side.U(2.0), 10, 12, 11, Pal.Cream[3]);
        front.Sigil(front.U(3.5), 36, 6, 3, Pal.Crimson[1], Pal.Cream[4], Rgb.Of(196, 44, 40) with { Tag = 1 }, Pal.Black);
        s.Chimney(2.0, 1.2, 36, 58);
        s.Box(0.5, 3.0, 0, 6.4, 3.6, 2, Pal.Wood[3]);
        s.Bench(1.2, 3.9, 1.6);
        s.Bench(3.4, 3.9, 1.6);
        s.Post(0.8, 4.6, 0, 22, Pal.Wood[2], 2);
        s.Post(4.4, 4.6, 0, 22, Pal.Wood[2], 2);
        s.Line(0.8, 4.6, 21, 4.4, 4.6, 19, Pal.Cream[3]);
        for (int cloth = 0; cloth < 7; cloth++)
        {
            double x = 1.1 + (cloth * 0.45);
            double z = 21 - (cloth * 0.55);
            Rgb color = cloth % 3 == 0 ? Pal.Cream[4] : cloth % 3 == 1 ? Pal.Crimson[2] : Pal.BlueSiding[2];
            s.Box(x, 4.55, z - 9, x + 0.3, 4.65, z, color);
        }

        for (int log = 0; log < 3; log++)
        {
            s.Box(6.2, 3.6 + (log * 0.22), 0, 7.2, 3.8 + (log * 0.22), 3 + (log * 2), Pal.Wood[2 + (log % 2)]);
        }

        s.Barrel(7.2, 4.5, 0, Pal.Wood[2]);
        s.Crate(6.0, 4.5, 0, 0.6, Pal.Wood[3]);
        lot.Weeds(0.5, 4.8);
        lot.Weeds(7.4, 4.9);
    }

    public static void Pantry(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Soil, 0.4, 2.5, 4.0, 4.7, true);
        for (int row = 0; row < 4; row++)
        {
            double y = 2.7 + (row * 0.5);
            lot.Floor.Quad(0.6, y, 3.8, y + 0.28, 0, hit => Dither.Hash01(hit.X / 2, hit.Y, 271) < 0.5 ? Pal.Soil[1] : Pal.Soil[2]);
            for (double x = 0.8; x < 3.7; x += 0.38)
            {
                int tall = 3 + (int)(Dither.Hash(row, (int)(x * 10), 272) % 4);
                Rgb leaf = row % 2 == 0 ? Pal.Lawn[3] : Pal.Green;
                s.Post(x, y + 0.14, 0, tall, leaf, 2);
                if (row == 2 && x > 2.0)
                {
                    s.Dot(x, y + 0.14, tall, 0, 0, Pal.Red);
                }
            }
        }

        Rgb frame = Pal.Metal[4];
        Rgb glass = Pal.Sky.Mix(Pal.White, 0.4);
        double gx0 = 3.8;
        double gx1 = 6.8;
        double gy0 = 0.4;
        double gy1 = 2.8;
        s.Quad(gx0, gy0, gx1, gy1, 0, Pal.Concrete[2]);
        (Face front, Face side) = s.Block(gx0, gy0, gx1, gy1, 0, 22, (shade, u, v, x, y) => (u % 14 < 1 || v % 11 < 1 || v > 19) ? (shade < 0 ? frame.Darker(0.25) : frame) : (shade < 0 ? glass.Darker(0.25) : glass));
        s.GableX(gx0, gy0, gx1, gy1, 22, 10, 0.2, [glass.Darker(0.4), glass.Darker(0.2), glass, glass.Lighter(0.2)], (shade, u, v, x, y) => (u % 14 < 1) ? frame : glass);
        for (double x = 4.2; x < 6.7; x += 0.7)
        {
            for (double y = 0.7; y < 2.6; y += 0.7)
            {
                s.Post(x, y, 0, 4, Pal.Green, 2);
            }
        }

        front.Door(front.U(5.3), Pal.Metal[3], frame, 10, 16, true);
        Rgb mound = Pal.Dirt[2];
        s.Box(0.5, 0.6, 0, 3.0, 2.0, 5, Pal.Soil[3]);
        s.Quad(0.5, 0.6, 3.0, 2.0, 5, hit => Dither.Pick(Pal.Lawn, 2.0 + ((Dither.Hash01(hit.X, hit.Y, 273) - 0.5) * 1.2), hit.X, hit.Y));
        s.Box(1.4, 2.0, 0, 2.2, 2.2, 9, Pal.Wood[2]);
        s.Box(1.5, 2.0, 0, 2.1, 2.1, 8, Pal.Wood[1]);
        s.Barrel(0.7, 4.5, 0, Pal.Wood[2]);
        s.Barrel(1.1, 4.7, 0, Pal.Wood[3]);
        s.Post(5.5, 4.2, 0, 16, Pal.Wood[2], 2);
        s.Line(5.0, 4.2, 12, 6.0, 4.2, 12, Pal.Wood[3]);
        s.Drum(5.5, 4.2, 3, 16, 19, Pal.Cream[2], Pal.Cream[3]);
        s.Crate(6.0, 3.6, 0, 0.6, Pal.Wood[3]);
        front.Banner(front.U(0.5), 30, 8, 12, Cloth, false);
        lot.Flowers(4.8, 4.8, 7);
        lot.Bush(0.4, 4.9, 0.6);
    }

    public static void BroadcastBooth(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Concrete, 0.2, 0.2, 2.8, 2.8, true);
        s.Block(0.3, 1.6, 1.8, 2.7, 0, 20, Mats.Panels(Pal.Metal, 16, 10, 2.8));
        (Face front, Face side) = s.Block(0.3, 1.6, 1.8, 2.7, 0, 20, Mats.Panels(Pal.Metal, 16, 10, 2.8));
        s.FlatRoof(0.3, 1.6, 1.8, 2.7, 20, 2, Mats.Plain(Pal.Metal[2]), Pal.Metal[4], Pal.Asphalt);
        front.Door(front.U(1.0), Pal.Iron[1], Pal.Metal[4], 8, 14);
        front.Sign(front.U(1.0), 17, "AIR", Pal.Crimson[1], Pal.Yellow, 1, Pal.Red);
        side.Window(side.U(2.0), 8, 10, 7, Pal.Metal[4]);
        s.Mast(2.2, 0.9, 0, 110);
        s.Dish(1.0, 1.1, 20, 7);
        s.Line(2.2, 0.9, 40, 1.4, 1.6, 20, Pal.Iron[3]);
        s.Barrel(2.4, 2.4, 0, Pal.Iron[2]);
        s.Crate(2.4, 1.8, 0, 0.5, Pal.Weathered[3]);
        front.Banner(front.U(1.6), 34, 8, 14, Cloth, false);
    }

    public static void Watchtower(Lot lot)
    {
        Scene s = lot.S;
        Ground(lot);
        lot.Patch(Paving.Gravel, 0.3, 0.3, 2.7, 2.7, true);
        foreach ((double x, double y) in new[] { (0.7, 0.7), (2.3, 0.7), (0.7, 2.3), (2.3, 2.3) })
        {
            s.Post(x, y, 0, 70, Pal.Wood[2], 3);
        }

        for (int z = 14; z < 70; z += 20)
        {
            s.Line(0.7, 0.7, z, 2.3, 0.7, z + 20, Pal.Wood[1]);
            s.Line(2.3, 0.7, z, 0.7, 0.7, z + 20, Pal.Wood[1]);
            s.Line(0.7, 2.3, z, 2.3, 2.3, z + 20, Pal.Wood[3]);
            s.Line(2.3, 2.3, z, 0.7, 2.3, z + 20, Pal.Wood[3]);
            s.Line(2.3, 0.7, z, 2.3, 2.3, z + 20, Pal.Wood[2]);
            s.Line(2.3, 2.3, z, 2.3, 0.7, z + 20, Pal.Wood[2]);
        }

        s.Box(0.4, 0.4, 70, 2.6, 2.6, 74, Pal.Wood[3]);
        Material rail = Mats.Planks(Pal.Wood, 281, 3.0);
        (Face front, Face side) = s.Block(0.4, 0.4, 2.6, 2.6, 74, 90, rail);
        s.Hip(0.4, 0.4, 2.6, 2.6, 100, 14, 0.2, Pal.Shingle);
        for (double x = 0.4; x <= 2.6; x += 2.2)
        {
            s.Post(x, 0.4, 90, 100, Pal.Wood[2], 2);
            s.Post(x, 2.6, 90, 100, Pal.Wood[2], 2);
        }

        s.Lantern(1.5, 2.6, 96, Pal.Iron[3]);
        front.Banner(front.U(1.4), 28, 10, 18, Cloth);
        s.Box(1.0, 2.6, 0, 2.0, 3.0, 12, Pal.Wood[1]);
        s.Barrel(2.6, 2.7, 0, Pal.Wood[2]);
        s.Flag(1.5, 1.5, 24, Cloth, Pal.CultGold, Pal.Crimson[1], 114);
    }

}

static class WorksArt
{
    public static void SoupStall(Lot lot)
    {
        Scene s = lot.S;
        foreach ((double x, double y) in new[] { (0.12, 0.15), (1.88, 0.15), (0.12, 0.85), (1.88, 0.85) })
        {
            s.Post(x, y, 0, 38, Pal.Wood[2], 2);
        }

        s.Box(0.1, 0.45, 0, 1.9, 0.85, 10, Pal.Wood[3]);
        s.Box(0.08, 0.43, 10, 1.92, 0.87, 11, Pal.Cream[4]);
        s.Drum(0.6, 0.62, 6, 11, 19, Pal.Metal[2], Pal.Metal[4]);
        s.Drum(0.6, 0.62, 4.5, 19, 20, Rgb.Of(150, 84, 46));
        s.Drum(1.3, 0.62, 3, 11, 14, Pal.Cream[5], Pal.Cream[3]);
        s.Drum(1.6, 0.62, 3, 11, 14, Pal.Cream[5], Pal.Cream[3]);
        s.Drum(1.45, 0.62, 3, 14, 17, Pal.Cream[5], Pal.Cream[3]);
        s.Dot(0.6, 0.62, 23, -2, -1, Pal.White);
        s.Dot(0.6, 0.62, 27, 1, -1, Pal.White);
        s.Dot(0.6, 0.62, 31, -1, -2, Pal.White);
        s.Awning(0.05, 1.95, 0.1, 0.8, 38, 5, Pal.Yellow, Pal.Cream[5], 4);
        s.Box(0.2, 0.1, 0, 0.8, 0.35, 12, Pal.Wood[2]);
        s.Box(1.2, 0.1, 0, 1.8, 0.35, 12, Pal.Wood[2]);
    }

    public static void FieldClinic(Lot lot)
    {
        Scene s = lot.S;
        foreach ((double x, double y) in new[] { (0.1, 0.12), (1.9, 0.12), (0.1, 0.88), (1.9, 0.88) })
        {
            s.Post(x, y, 0, 28, Pal.Metal[3], 2);
        }

        s.Box(0.2, 0.25, 4, 1.1, 0.65, 8, Pal.Metal[3]);
        s.Box(0.2, 0.25, 8, 1.1, 0.65, 10, Pal.White);
        s.Box(0.2, 0.25, 10, 0.4, 0.65, 13, Pal.Whitewash[4]);
        s.Post(1.45, 0.5, 0, 26, Pal.Metal[4], 2);
        s.Line(1.3, 0.5, 26, 1.6, 0.5, 26, Pal.Metal[4]);
        s.Box(1.25, 0.42, 20, 1.35, 0.58, 25, Pal.Sky);
        s.Awning(0.05, 1.95, 0.1, 0.8, 28, 4, Pal.White, Pal.Whitewash[3], 4);
        s.Box(0.6, 0.88, 28, 1.4, 0.98, 38, Pal.White);
        Face plate = s.Front(0.98, 0.6, 1.4);
        plate.Rect(5, 30, 3, 7, Pal.Red);
        plate.Rect(3, 32, 7, 3, Pal.Red);
    }

    public static void PoliceMemorial(Lot lot)
    {
        Scene s = lot.S;
        s.Box(0.2, 0.2, 0, 0.8, 0.8, 5, Pal.GreyStone[2]);
        s.Box(0.3, 0.35, 5, 0.7, 0.65, 27, Pal.GreyStone[3]);
        Face plate = s.Front(0.65, 0.3, 0.7);
        plate.Rect(2, 18, 3, 3, Pal.Gold);
        plate.Rect(1, 13, 4, 1, Pal.Cream[4]);
        plate.Rect(1, 10, 4, 1, Pal.Cream[4]);
        s.Dot(0.3, 0.82, 4, 0, 0, Pal.Red);
        s.Dot(0.45, 0.85, 4, 0, 0, Pal.White);
        s.Dot(0.6, 0.82, 4, 0, 0, Pal.Red);
        s.Dot(0.72, 0.85, 4, 0, 0, Pal.Yellow);
        s.Post(0.88, 0.15, 0, 40, Pal.Metal[4]);
        s.Box(0.5, 0.14, 30, 0.88, 0.16, 38, Rgb.Of(36, 56, 120));
    }

    public static void Playground(Lot lot)
    {
        Scene s = lot.S;
        s.Quad(0.1, 0.15, 2.9, 1.85, 0, Pal.Cream[2]);
        foreach ((double x, double y) in new[] { (0.2, 0.3), (0.2, 0.7), (1.6, 0.3), (1.6, 0.7) })
        {
            s.Post(x, y, 0, 32, Pal.Red, 2);
        }

        s.Line(0.2, 0.5, 32, 1.6, 0.5, 32, Pal.Red.Darker(0.2));
        foreach (double x in new[] { 0.65, 1.15 })
        {
            s.Line(x - 0.1, 0.5, 32, x - 0.1, 0.5, 9, Pal.Metal[3]);
            s.Line(x + 0.1, 0.5, 32, x + 0.1, 0.5, 9, Pal.Metal[3]);
            s.Box(x - 0.14, 0.4, 7, x + 0.14, 0.6, 9, Pal.Yellow);
        }

        s.Box(2.0, 0.25, 0, 2.5, 0.75, 20, Pal.Wood[3]);
        s.Box(1.95, 0.2, 20, 2.55, 0.8, 22, Pal.Blue);
        s.Line(2.0, 0.75, 4, 2.0, 0.75, 20, Pal.Wood[1]);
        for (double x = 2.05; x <= 2.45; x += 0.1)
        {
            s.Line(x, 0.8, 19, x, 1.8, 2, Pal.Metal[4]);
        }

        s.Box(0.3, 1.2, 0, 1.5, 1.8, 4, Pal.Wood[3]);
        s.Quad(0.35, 1.25, 1.45, 1.75, 4, Pal.Cream[3]);
        s.Drum(1.1, 1.5, 3, 4, 7, Pal.Red, Pal.Red.Lighter(0.2));
    }

    public static void MarketStall(Lot lot, Rgb awning, int variety)
    {
        Scene s = lot.S;
        foreach (double x in new[] { 0.1, 1.9 })
        {
            s.Post(x, 0.15, 0, 32, Pal.Wood[3], 2);
            s.Post(x, 0.85, 0, 26, Pal.Wood[3], 2);
        }

        s.Box(0.1, 0.3, 0, 1.9, 0.8, 11, Pal.Wood[2]);
        s.Quad(0.14, 0.34, 1.86, 0.76, 11, Pal.Cream[3]);
        Rgb[] goods = [Pal.Red, Pal.Yellow, Pal.Green, Pal.Orange, Pal.Green.Lighter(0.25)];
        for (int crate = 0; crate < 4; crate++)
        {
            double x0 = 0.2 + (crate * 0.42);
            s.Box(x0, 0.38, 11, x0 + 0.34, 0.72, 14, Pal.Wood[3]);
            s.Quad(x0 + 0.03, 0.41, x0 + 0.31, 0.69, 14, goods[(crate + variety) % goods.Length]);
            s.Dot(x0 + 0.17, 0.55, 16, 0, 0, goods[(crate + 1 + variety) % goods.Length]);
        }

        s.Awning(0.0, 2.0, 0.1, 0.8, 34, 8, awning, Pal.Whitewash[4], 4);
        s.Box(0.2, 0.05, 0, 0.7, 0.3, 8, Pal.Wood[3]);
    }

    public static void CommunityGarden(Lot lot)
    {
        Scene s = lot.S;
        s.Quad(0.05, 0.1, 2.95, 1.9, 0, Pal.Dirt[2]);
        Rgb[] crops = [Pal.Green, Pal.Green.Lighter(0.2), Pal.Red, Pal.Yellow, Pal.Green.Darker(0.15)];
        for (int bed = 0; bed < 3; bed++)
        {
            double x0 = 0.2 + (bed * 0.9);
            s.Box(x0, 0.2, 0, x0 + 0.7, 1.0, 5, Pal.Wood[2]);
            s.Quad(x0 + 0.06, 0.26, x0 + 0.64, 0.94, 5, Pal.Dirt[0]);
            for (double x = x0 + 0.14; x < x0 + 0.62; x += 0.2)
            {
                for (double y = 0.36; y < 0.92; y += 0.22)
                {
                    s.Shrub(x, y, 5, 0.3);
                    s.Dot(x, y, 9, 0, 0, crops[(int)((x * 7) + (y * 5)) % crops.Length]);
                }
            }
        }

        s.Post(2.55, 1.5, 0, 26, Pal.Wood[3]);
        s.Line(2.3, 1.5, 20, 2.8, 1.5, 20, Pal.Wood[3]);
        s.Box(2.4, 1.44, 20, 2.7, 1.56, 25, Pal.Blue.Darker(0.1));
        s.Box(2.48, 1.46, 25, 2.62, 1.54, 29, Pal.Cream[2]);
        s.Box(2.4, 1.46, 29, 2.7, 1.54, 31, Pal.Wood[1]);
        s.Drum(0.5, 1.55, 2.5, 0, 4, Pal.Metal[3], Pal.Metal[5]);
        s.Box(0.9, 1.4, 0, 1.5, 1.7, 3, Pal.Wood[3]);
    }

    public static void ReadingKiosk(Lot lot)
    {
        Scene s = lot.S;
        Rgb wood = Pal.Wood[2];
        s.Box(0.1, 0.1, 0, 1.9, 0.4, 30, wood);
        Face shelves = s.Front(0.4, 0.1, 1.9);
        Rgb[] spines = [Pal.Red, Pal.Blue, Pal.Green, Pal.Yellow, Pal.Cream[4], Pal.Pink];
        for (int row = 0; row < 4; row++)
        {
            for (int book = 0; book < 13; book++)
            {
                shelves.Rect(1 + (book * 2), 4 + (row * 6), 2, 5, spines[((row * 3) + book) % spines.Length]);
            }

            shelves.Rect(0, 3 + (row * 6), 29, 1, Pal.Wood[0]);
        }

        foreach (double x in new[] { 0.12, 1.88 })
        {
            s.Post(x, 0.9, 0, 30, wood, 2);
        }

        s.Awning(0.0, 2.0, 0.4, 0.55, 32, 4, Pal.Blue, Pal.Whitewash[4], 4);
        s.Bench(0.4, 0.6, 1.2);
    }
}
