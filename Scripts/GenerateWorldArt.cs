#:property TreatWarningsAsErrors=true

// Procedural pixel art for the world map of Cult Manager: the land the map is drawn on, and a large landmark for each
// place on it. Run from anywhere in the repo: dotnet run --file Scripts/GenerateWorldArt.cs
// The places stand where Source/World/Atlas.cs puts them (as fractions of the map), and the land is shaped round them.
// Everything is drawn from code (seeded hashes, no external images), output is deterministic.

using System.Buffers.Binary;
using System.IO.Compression;

string? entryPoint = AppContext.GetData("EntryPointFilePath") as string;
string repoRoot = entryPoint is null
    ? Directory.GetCurrentDirectory()
    : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(entryPoint)!, ".."));
string output = Path.Combine(repoRoot, "Assets", "World");
Directory.CreateDirectory(output);

(float X, float Y)[] spots =
[
    (0.22f, 0.62f), (0.62f, 0.34f), (0.10f, 0.40f), (0.50f, 0.82f), (0.34f, 0.18f),
    (0.86f, 0.14f), (0.90f, 0.62f), (0.64f, 0.90f), (0.08f, 0.80f), (0.56f, 0.60f),
];

Canvas land = Land.Draw(640, 360, spots);
File.WriteAllBytes(Path.Combine(output, "Terrain.png"), land.ToPng());
Console.WriteLine($"Assets/World/Terrain.png: {land.Width}x{land.Height}");

Action<Canvas>[] landmarks = [Landmarks.Valley, Landmarks.City, Landmarks.Farm, Landmarks.Lake, Landmarks.Quarry, Landmarks.Lookout, Landmarks.Market, Landmarks.Mill, Landmarks.Harbor, Landmarks.Manor];
Canvas sheet = new(64 * 5, 64 * 2);
for (int i = 0; i < landmarks.Length; i++)
{
    Canvas one = new(64, 64);
    landmarks[i](one);
    one.Outline(new Col(28, 18, 30));
    sheet.Blit(one, 64 * (i % 5), 64 * (i / 5));
}

File.WriteAllBytes(Path.Combine(output, "Landmarks.png"), sheet.ToPng());
Console.WriteLine($"Assets/World/Landmarks.png: {sheet.Width}x{sheet.Height}");

readonly record struct Col(byte R, byte G, byte B, byte A = 255)
{
    public static Col Mix(Col a, Col b, float t)
        => new((byte)(a.R + ((b.R - a.R) * t)), (byte)(a.G + ((b.G - a.G) * t)), (byte)(a.B + ((b.B - a.B) * t)), (byte)(a.A + ((b.A - a.A) * t)));

    public Col Shade(float amount)
        => amount < 0 ? Mix(this, new Col(0, 0, 0, A), -amount) : Mix(this, new Col(255, 255, 255, A), amount);
}

sealed class Canvas(int width, int height)
{
    private readonly Col[] pixels = new Col[width * height];

    public int Width { get; } = width;

    public int Height { get; } = height;

    public Col Get(int x, int y)
        => x < 0 || y < 0 || x >= Width || y >= Height ? new Col(0, 0, 0, 0) : pixels[(y * Width) + x];

    public void Set(int x, int y, Col color)
    {
        if (x >= 0 && y >= 0 && x < Width && y < Height && color.A > 0)
        {
            pixels[(y * Width) + x] = color;
        }
    }

    public void Rect(int x, int y, int w, int h, Col color)
    {
        for (int j = 0; j < h; j++)
        {
            for (int i = 0; i < w; i++)
            {
                Set(x + i, y + j, color);
            }
        }
    }

    public void Ellipse(float cx, float cy, float rx, float ry, Col color)
    {
        for (int y = (int)(cy - ry) - 1; y <= (int)(cy + ry) + 1; y++)
        {
            for (int x = (int)(cx - rx) - 1; x <= (int)(cx + rx) + 1; x++)
            {
                float dx = (x + 0.5f - cx) / rx;
                float dy = (y + 0.5f - cy) / ry;
                if ((dx * dx) + (dy * dy) <= 1f)
                {
                    Set(x, y, color);
                }
            }
        }
    }

    public void Disc(float cx, float cy, float r, Col color)
        => Ellipse(cx, cy, r, r, color);

    public void Triangle(float ax, float ay, float bx, float by, float cx, float cy, Col color)
    {
        int minX = (int)MathF.Floor(MathF.Min(ax, MathF.Min(bx, cx)));
        int maxX = (int)MathF.Ceiling(MathF.Max(ax, MathF.Max(bx, cx)));
        int minY = (int)MathF.Floor(MathF.Min(ay, MathF.Min(by, cy)));
        int maxY = (int)MathF.Ceiling(MathF.Max(ay, MathF.Max(by, cy)));
        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                float px = x + 0.5f;
                float py = y + 0.5f;
                float d1 = ((px - bx) * (ay - by)) - ((ax - bx) * (py - by));
                float d2 = ((px - cx) * (by - cy)) - ((bx - cx) * (py - cy));
                float d3 = ((px - ax) * (cy - ay)) - ((cx - ax) * (py - ay));
                bool negative = d1 < 0 || d2 < 0 || d3 < 0;
                bool positive = d1 > 0 || d2 > 0 || d3 > 0;
                if (!(negative && positive))
                {
                    Set(x, y, color);
                }
            }
        }
    }

    public void Line(int x0, int y0, int x1, int y1, Col color)
    {
        int steps = Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0));
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0 : i / (float)steps;
            Set((int)MathF.Round(x0 + ((x1 - x0) * t)), (int)MathF.Round(y0 + ((y1 - y0) * t)), color);
        }
    }

    // A dark edge round whatever is drawn, so that a landmark reads against any ground.
    public void Outline(Col color)
    {
        List<(int X, int Y)> edge = [];
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (Get(x, y).A == 0 && (Get(x - 1, y).A > 0 || Get(x + 1, y).A > 0 || Get(x, y - 1).A > 0 || Get(x, y + 1).A > 0))
                {
                    edge.Add((x, y));
                }
            }
        }

        foreach ((int x, int y) in edge)
        {
            Set(x, y, color);
        }
    }

    public void Blit(Canvas from, int left, int top)
    {
        for (int y = 0; y < from.Height; y++)
        {
            for (int x = 0; x < from.Width; x++)
            {
                Set(left + x, top + y, from.Get(x, y));
            }
        }
    }

    public byte[] ToPng()
    {
        byte[] raw = new byte[(Width * 4 + 1) * Height];
        for (int y = 0; y < Height; y++)
        {
            int row = y * ((Width * 4) + 1);
            for (int x = 0; x < Width; x++)
            {
                Col c = pixels[(y * Width) + x];
                raw[row + 1 + (x * 4)] = c.R;
                raw[row + 2 + (x * 4)] = c.G;
                raw[row + 3 + (x * 4)] = c.B;
                raw[row + 4 + (x * 4)] = c.A;
            }
        }

        using MemoryStream compressed = new();
        using (ZLibStream zip = new(compressed, CompressionLevel.SmallestSize, true))
        {
            zip.Write(raw);
        }

        using MemoryStream png = new();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(0), Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), Height);
        header[8] = 8;
        header[9] = 6;
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", compressed.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();
    }

    private static void Chunk(Stream stream, string type, byte[] data)
    {
        byte[] length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);
        byte[] body = new byte[4 + data.Length];
        System.Text.Encoding.ASCII.GetBytes(type).CopyTo(body, 0);
        data.CopyTo(body, 4);
        stream.Write(body);
        uint crc = 0xFFFFFFFF;
        foreach (byte b in body)
        {
            crc ^= b;
            for (int k = 0; k < 8; k++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
        }

        byte[] check = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(check, ~crc);
        stream.Write(check);
    }
}

static class Noise
{
    public static uint Hash(int x, int y, int seed)
    {
        uint h = (uint)((x * 374761393) + (y * 668265263) + (seed * 362437));
        h = (h ^ (h >> 13)) * 1274126177;
        return h ^ (h >> 16);
    }

    public static float Unit(int x, int y, int seed)
        => (Hash(x, y, seed) & 0xFFFF) / 65535f;

    public static float Value(float x, float y, float scale, int seed)
    {
        float fx = x / scale;
        float fy = y / scale;
        int ix = (int)MathF.Floor(fx);
        int iy = (int)MathF.Floor(fy);
        float tx = fx - ix;
        float ty = fy - iy;
        tx = tx * tx * (3 - (2 * tx));
        ty = ty * ty * (3 - (2 * ty));
        float a = Unit(ix, iy, seed);
        float b = Unit(ix + 1, iy, seed);
        float c = Unit(ix, iy + 1, seed);
        float d = Unit(ix + 1, iy + 1, seed);
        return float.Lerp(float.Lerp(a, b, tx), float.Lerp(c, d, tx), ty);
    }
}

static class Land
{
    public static Canvas Draw(int w, int h, (float X, float Y)[] spots)
    {
        Canvas map = new(w, h);
        Col[] greens = [new(78, 120, 62), new(90, 134, 68), new(104, 148, 76), new(118, 160, 84)];
        float Coast(float y)
            => 612 + (10 * MathF.Sin(y / 31f)) + (5 * MathF.Sin((y / 11f) + 1)) + (y > 150 && y < 260 ? 6 : 0);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                float n = (Noise.Value(x, y, 46, 1) * 0.6f) + (Noise.Value(x, y, 15, 2) * 0.3f) + (Noise.Unit(x, y, 3) * 0.1f);
                map.Set(x, y, greens[Math.Clamp((int)(n * 4.4f) - 0, 0, 3)]);
            }
        }

        for (int y = 0; y < h; y++)
        {
            float edge = Coast(y);
            for (int x = (int)edge - 3; x < w; x++)
            {
                float depth = x - edge;
                if (depth < -1)
                {
                    map.Set(x, y, new Col(226, 214, 160));
                }
                else if (depth < 2)
                {
                    map.Set(x, y, new Col(236, 240, 232));
                }
                else
                {
                    float wave = Noise.Value((x * 1.6f) + (y * 0.3f), y * 3f, 9, 4);
                    map.Set(x, y, Col.Mix(new Col(40, 82, 128), new Col(56, 108, 152), wave).Shade(-0.04f * MathF.Min(10, depth / 8f)));
                }
            }
        }

        Lake(map, 0.50f * w, 0.82f * h, 40, 17);
        Lake(map, 0.40f * w, 0.30f * h, 16, 8);
        Range(map, 0, 12, 500, 30);
        Range(map, 0.34f * w - 32, 0.18f * h - 24, 0.34f * w + 34, 0);
        Hills(map, spots, w, h);
        Fields(map, 0.10f * w, 0.40f * h);
        Fields(map, 0.22f * w + 8, 0.62f * h + 10);
        Woods(map, spots, w, h, Coast);
        return map;
    }

    private static void Lake(Canvas map, float cx, float cy, float rx, float ry)
    {
        for (int y = (int)(cy - ry) - 3; y <= (int)(cy + ry) + 3; y++)
        {
            for (int x = (int)(cx - rx) - 3; x <= (int)(cx + rx) + 3; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                float wobble = 1 + ((Noise.Value(x, y, 7, 11) - 0.5f) * 0.35f);
                float d = ((dx * dx) + (dy * dy)) * wobble;
                if (d < 1f)
                {
                    float ripple = Noise.Value((x * 1.3f) + y, y * 2.5f, 6, 12);
                    map.Set(x, y, Col.Mix(new Col(34, 70, 108), new Col(60, 112, 150), ripple));
                }
                else if (d < 1.22f)
                {
                    map.Set(x, y, new Col(214, 206, 160));
                }
            }
        }
    }

    // A ridge of peaks: grey rock lit from the left, snow on the high ones.
    private static void Range(Canvas map, float left, float top, float right, float bottom)
    {
        float width = right - left;
        int count = Math.Max(2, (int)(width / 22));
        for (int i = 0; i < count; i++)
        {
            float x = left + (width * (i + 0.5f) / count) + ((Noise.Unit(i, 1, 21) - 0.5f) * 10);
            float baseY = bottom > top ? top + ((bottom - top) * (0.5f + (Noise.Unit(i, 2, 21) * 0.5f))) : top + 12 + (Noise.Unit(i, 2, 21) * 14);
            float height = 22 + (Noise.Unit(i, 3, 21) * 16);
            float halfWidth = height * 0.85f;
            map.Triangle(x - halfWidth, baseY, x, baseY - height, x + halfWidth, baseY, new Col(120, 118, 128));
            map.Triangle(x, baseY - height, x + halfWidth, baseY, x + (halfWidth * 0.1f), baseY, new Col(84, 82, 96));
            map.Triangle(x - (halfWidth * 0.34f), baseY - (height * 0.66f), x, baseY - height, x + (halfWidth * 0.3f), baseY - (height * 0.68f), new Col(238, 240, 246));
            map.Line((int)(x - halfWidth), (int)baseY, (int)x, (int)(baseY - height), new Col(60, 58, 72));
            map.Line((int)x, (int)(baseY - height), (int)(x + halfWidth), (int)baseY, new Col(60, 58, 72));
        }
    }

    private static void Hills(Canvas map, (float X, float Y)[] spots, int w, int h)
    {
        for (int i = 0; i < 14; i++)
        {
            float x = 30 + (Noise.Unit(i, 5, 31) * (w - 150));
            float y = 60 + (Noise.Unit(i, 6, 31) * (h - 100));
            if (spots.Any(spot => Distance(spot.X * w, spot.Y * h, x, y) < 52))
            {
                continue;
            }

            float r = 14 + (Noise.Unit(i, 7, 31) * 10);
            map.Ellipse(x, y, r, r * 0.55f, new Col(86, 128, 64));
            map.Ellipse(x - (r * 0.15f), y - (r * 0.12f), r * 0.8f, r * 0.42f, new Col(112, 156, 78));
            map.Ellipse(x - (r * 0.3f), y - (r * 0.22f), r * 0.35f, r * 0.15f, new Col(134, 176, 92));
        }
    }

    private static void Fields(Canvas map, float cx, float cy)
    {
        Col[] crops = [new(196, 170, 84), new(150, 170, 72), new(176, 128, 74), new(120, 160, 70)];
        for (int i = 0; i < 6; i++)
        {
            int x = (int)cx - 36 + ((i % 3) * 22) + (int)(Noise.Unit(i, 8, 41) * 4);
            int y = (int)cy + 12 + ((i / 3) * 14);
            Col crop = crops[(int)(Noise.Unit(i, 9, 41) * 4) % 4];
            map.Rect(x, y, 20, 12, crop);
            for (int row = 0; row < 12; row += 3)
            {
                map.Rect(x, y + row, 20, 1, crop.Shade(-0.18f));
            }
        }
    }

    private static void Woods(Canvas map, (float X, float Y)[] spots, int w, int h, Func<float, float> coast)
    {
        for (int i = 0; i < 150; i++)
        {
            float x = 8 + (Noise.Unit(i, 10, 51) * (w - 16));
            float y = 8 + (Noise.Unit(i, 11, 51) * (h - 16));
            bool clump = Noise.Value(x, y, 60, 52) > 0.5f;
            if (!clump || x > coast(y) - 12 || spots.Any(spot => Distance(spot.X * w, spot.Y * h, x, y) < 40) || Water(map, x, y))
            {
                continue;
            }

            float size = 5 + (Noise.Unit(i, 12, 51) * 3);
            map.Ellipse(x + 1, y + 2, size, size * 0.5f, new Col(52, 84, 48));
            map.Triangle(x - size, y + 1, x, y - (size * 2), x + size, y + 1, new Col(40, 92, 56));
            map.Triangle(x, y - (size * 2), x + size, y + 1, x + 1, y + 1, new Col(30, 70, 46));
            map.Triangle(x - (size * 0.7f), y - (size * 0.6f), x, y - (size * 2), x + (size * 0.4f), y - (size * 0.8f), new Col(64, 124, 70));
        }
    }

    private static bool Water(Canvas map, float x, float y)
    {
        Col c = map.Get((int)x, (int)y);
        return c.B > c.G + 10;
    }

    private static float Distance(float ax, float ay, float bx, float by)
        => MathF.Sqrt(((ax - bx) * (ax - bx)) + ((ay - by) * (ay - by)));
}

static class Landmarks
{
    private static readonly Col Roof = new(168, 62, 56);
    private static readonly Col RoofDark = new(122, 42, 44);
    private static readonly Col Wall = new(228, 214, 186);
    private static readonly Col WallDark = new(184, 166, 140);
    private static readonly Col Timber = new(122, 84, 56);
    private static readonly Col Glass = new(250, 218, 120);
    private static readonly Col Leaf = new(50, 104, 60);
    private static readonly Col Gold = new(238, 190, 80);
    private static readonly Col Purple = new(132, 56, 150);

    public static void Valley(Canvas c)
    {
        Ground(c, new Col(92, 140, 72));
        House(c, 8, 38, 14, 10, Roof);
        House(c, 40, 40, 14, 10, new Col(88, 100, 160));
        House(c, 22, 46, 14, 9, Roof);
        House(c, 12, 28, 12, 9, new Col(88, 100, 160));
        c.Rect(28, 22, 9, 22, Wall);
        c.Rect(28 + 6, 22, 3, 22, WallDark);
        c.Triangle(26, 22, 32.5f, 8, 39, 22, RoofDark);
        c.Rect(31, 3, 1, 6, new Col(60, 44, 40));
        c.Rect(32, 3, 6, 4, Purple);
        c.Disc(35, 5, 1, Gold);
        c.Rect(30, 30, 5, 14, new Col(60, 44, 56));
        Pine(c, 52, 34, 7);
        Pine(c, 5, 50, 6);
        Pine(c, 55, 50, 6);
    }

    public static void City(Canvas c)
    {
        Ground(c, new Col(110, 112, 124));
        (int X, int W, int H, Col Tone)[] towers =
        [
            (4, 10, 22, new Col(104, 118, 150)), (14, 9, 34, new Col(84, 98, 134)), (24, 12, 44, new Col(124, 136, 168)),
            (37, 9, 30, new Col(96, 110, 144)), (46, 10, 24, new Col(112, 124, 158)), (53, 8, 16, new Col(92, 104, 136)),
        ];
        foreach ((int x, int w, int h, Col tone) in towers)
        {
            int top = 56 - h;
            c.Rect(x, top, w, h, tone);
            c.Rect(x + w - 2, top, 2, h, tone.Shade(-0.25f));
            for (int wy = top + 3; wy < 54; wy += 4)
            {
                for (int wx = x + 2; wx < x + w - 3; wx += 3)
                {
                    c.Set(wx, wy, Noise.Unit(wx, wy, 71) > 0.35f ? Glass : tone.Shade(-0.3f));
                }
            }
        }

        c.Rect(37, 6, 1, 8, new Col(70, 70, 82));
        c.Set(37, 5, new Col(230, 70, 60));
        c.Rect(24, 8, 12, 2, new Col(150, 160, 190));
    }

    public static void Farm(Canvas c)
    {
        Ground(c, new Col(176, 156, 84));
        c.Rect(10, 32, 26, 20, new Col(160, 58, 52));
        c.Triangle(7, 32, 23, 16, 39, 32, new Col(126, 46, 44));
        c.Rect(18, 38, 10, 14, new Col(236, 226, 206));
        c.Line(18, 38, 27, 51, new Col(160, 58, 52));
        c.Line(27, 38, 18, 51, new Col(160, 58, 52));
        c.Rect(42, 24, 10, 28, new Col(186, 190, 196));
        c.Rect(49, 24, 3, 28, new Col(144, 148, 158));
        c.Ellipse(47, 24, 5, 3, new Col(160, 70, 60));
        for (int x = 4; x < 60; x += 4)
        {
            c.Rect(x, 55, 1, 5, Timber);
        }

        c.Rect(4, 57, 56, 1, Timber);
        Pine(c, 56, 40, 5);
    }

    public static void Lake(Canvas c)
    {
        Ground(c, new Col(106, 142, 84));
        c.Ellipse(32, 38, 28, 15, new Col(34, 70, 108));
        c.Ellipse(30, 36, 22, 11, new Col(50, 96, 136));
        for (int i = 0; i < 3; i++)
        {
            c.Ellipse(34 + (i * 4), 38 + (i * 2), 10 - (i * 3), 4 - i, new Col(94, 150, 186));
            c.Ellipse(34 + (i * 4), 38 + (i * 2), 8 - (i * 3), 3 - i, new Col(46, 90, 130));
        }

        c.Rect(8, 24, 14, 2, Timber);
        c.Rect(8, 26, 2, 6, Timber.Shade(-0.2f));
        c.Rect(20, 26, 2, 6, Timber.Shade(-0.2f));
        c.Rect(46, 18, 2, 16, new Col(70, 58, 52));
        c.Line(47, 22, 52, 17, new Col(70, 58, 52));
        c.Line(47, 26, 42, 21, new Col(70, 58, 52));
        c.Triangle(40, 44, 50, 44, 45, 38, new Col(220, 214, 200));
        c.Rect(38, 44, 14, 2, Timber);
    }

    public static void Quarry(Canvas c)
    {
        Ground(c, new Col(130, 118, 96));
        Col[] tiers = [new(150, 148, 156), new(128, 126, 138), new(104, 102, 116)];
        for (int i = 0; i < 3; i++)
        {
            int inset = i * 7;
            c.Rect(6 + inset, 22 + (i * 9), 52 - (inset * 2), 12, tiers[i]);
            c.Rect(6 + inset, 22 + (i * 9), 52 - (inset * 2), 2, tiers[i].Shade(0.25f));
            c.Rect(6 + inset + (52 - (inset * 2)) - 5, 24 + (i * 9), 5, 10, tiers[i].Shade(-0.2f));
        }

        c.Rect(44, 6, 2, 18, Timber);
        c.Line(45, 7, 28, 16, Timber);
        c.Line(28, 16, 28, 24, new Col(60, 50, 44));
        c.Rect(26, 24, 5, 4, new Col(200, 170, 70));
        c.Rect(8, 48, 8, 6, Timber);
        c.Rect(18, 50, 7, 5, Timber.Shade(0.15f));
    }

    public static void Lookout(Canvas c)
    {
        Ground(c, new Col(104, 126, 88));
        c.Triangle(8, 56, 32, 38, 56, 56, new Col(132, 130, 140));
        c.Triangle(32, 38, 56, 56, 34, 56, new Col(98, 96, 110));
        c.Line(22, 38, 17, 54, Timber);
        c.Line(42, 38, 47, 54, Timber);
        c.Line(22, 38, 47, 54, Timber.Shade(-0.2f));
        c.Line(42, 38, 17, 54, Timber.Shade(-0.2f));
        c.Rect(20, 24, 24, 14, new Col(150, 104, 70));
        c.Rect(23, 28, 18, 5, Glass);
        c.Triangle(17, 24, 32, 10, 47, 24, RoofDark);
        c.Rect(32, 3, 1, 8, new Col(60, 44, 40));
        c.Rect(33, 3, 5, 3, new Col(220, 70, 60));
        Pine(c, 8, 50, 7);
        Pine(c, 56, 52, 6);
    }

    public static void Market(Canvas c)
    {
        Ground(c, new Col(190, 170, 118));
        c.Rect(0, 30, 64, 6, new Col(150, 128, 92));
        c.Rect(29, 0, 6, 64, new Col(150, 128, 92));
        Col[] awnings = [new(200, 64, 70), new(70, 120, 190), new(230, 190, 70), new(80, 160, 100)];
        (int X, int Y)[] stalls = [(6, 12), (40, 12), (6, 42), (40, 42)];
        for (int i = 0; i < 4; i++)
        {
            (int x, int y) = stalls[i];
            c.Rect(x, y + 8, 18, 8, Timber);
            for (int s = 0; s < 18; s += 3)
            {
                c.Rect(x + s, y, 3, 8, (s / 3) % 2 == 0 ? awnings[i] : Wall);
            }

            c.Rect(x + 2, y + 10, 5, 3, new Col(220, 90, 70));
            c.Rect(x + 9, y + 10, 5, 3, new Col(120, 180, 80));
        }

        c.Rect(31, 28, 2, 12, new Col(60, 44, 40));
        c.Triangle(33, 28, 33, 34, 42, 31, Purple);
    }

    public static void Mill(Canvas c)
    {
        Ground(c, new Col(104, 96, 90));
        c.Rect(6, 30, 30, 22, new Col(150, 82, 66));
        c.Rect(6, 30, 30, 3, new Col(110, 56, 50));
        c.Triangle(4, 30, 21, 20, 38, 30, new Col(80, 70, 76));
        c.Rect(38, 36, 20, 16, new Col(132, 72, 60));
        c.Rect(10, 6, 6, 26, new Col(126, 70, 60));
        c.Rect(40, 14, 5, 24, new Col(116, 64, 56));
        c.Rect(10, 6, 6, 2, new Col(70, 56, 56));
        c.Rect(40, 14, 5, 2, new Col(70, 56, 56));
        for (int i = 0; i < 4; i++)
        {
            c.Disc(13 + (i * 2), 4 - (i * 2) + 2, 3 + i, new Col(150, 146, 152, 220).Shade(i * 0.06f));
            c.Disc(43 + (i * 2), 12 - (i * 3) + 3, 2 + i, new Col(150, 146, 152, 220).Shade(i * 0.06f));
        }

        for (int x = 10; x < 32; x += 7)
        {
            c.Rect(x, 38, 4, 5, new Col(255, 130, 60));
        }

        c.Rect(42, 42, 4, 4, new Col(255, 130, 60));
    }

    public static void Harbor(Canvas c)
    {
        c.Rect(0, 30, 64, 34, new Col(52, 100, 142));
        for (int y = 32; y < 62; y += 5)
        {
            for (int x = (y / 5 % 2) * 4; x < 64; x += 8)
            {
                c.Rect(x, y, 4, 1, new Col(96, 148, 184));
            }
        }

        c.Rect(0, 26, 64, 8, new Col(172, 150, 112));
        c.Rect(0, 26, 64, 2, new Col(200, 178, 136));
        c.Rect(8, 12, 12, 14, new Col(188, 180, 168));
        c.Triangle(6, 12, 14, 5, 22, 12, new Col(80, 100, 150));
        c.Rect(48, 6, 8, 20, Wall);
        for (int i = 0; i < 3; i++)
        {
            c.Rect(48, 8 + (i * 6), 8, 3, new Col(190, 60, 60));
        }

        c.Triangle(46, 6, 52, 0, 58, 6, RoofDark);
        c.Disc(52, 4, 1.5f, Gold);
        c.Rect(22, 44, 14, 4, Timber);
        c.Triangle(24, 44, 24, 30, 34, 44, new Col(244, 238, 224));
        c.Rect(36, 36, 1, 10, Timber);
        c.Rect(40, 52, 12, 3, Timber.Shade(-0.1f));
        c.Triangle(42, 52, 42, 40, 50, 52, new Col(226, 220, 204));
        c.Rect(28, 14, 2, 12, new Col(90, 84, 90));
        c.Rect(28, 14, 12, 2, new Col(90, 84, 90));
    }

    public static void Manor(Canvas c)
    {
        Ground(c, new Col(86, 140, 90));
        c.Rect(6, 28, 52, 22, new Col(240, 232, 214));
        c.Rect(6, 28, 52, 3, new Col(206, 196, 176));
        c.Rect(24, 18, 16, 12, new Col(240, 232, 214));
        c.Triangle(22, 18, 32, 8, 42, 18, new Col(120, 120, 140));
        c.Ellipse(32, 8, 6, 5, Gold);
        c.Rect(32, 0, 1, 5, Gold);
        for (int i = 0; i < 6; i++)
        {
            c.Rect(10 + (i * 8), 32, 3, 18, Wall.Shade(0.15f));
            c.Rect(12 + (i * 8), 32, 1, 18, WallDark);
        }

        c.Rect(28, 38, 8, 12, new Col(80, 56, 60));
        for (int x = 10; x < 56; x += 10)
        {
            c.Rect(x, 34, 4, 4, Glass);
        }

        c.Ellipse(32, 56, 10, 3, new Col(120, 180, 210));
        c.Rect(31, 50, 2, 4, new Col(210, 206, 196));
        c.Rect(2, 52, 14, 5, Leaf);
        c.Rect(48, 52, 14, 5, Leaf);
    }

    private static void Ground(Canvas c, Col tone)
    {
        c.Ellipse(32, 54, 30, 9, tone.Shade(-0.28f));
        c.Ellipse(32, 52, 29, 8, tone);
        c.Ellipse(28, 50, 18, 4, tone.Shade(0.1f));
    }

    private static void House(Canvas c, int x, int y, int w, int h, Col roof)
    {
        c.Rect(x, y, w, h, Wall);
        c.Rect(x + w - 3, y, 3, h, WallDark);
        c.Triangle(x - 2, y, x + (w / 2f), y - 8, x + w + 2, y, roof);
        c.Rect(x + (w / 2) - 1, y + h - 5, 3, 5, new Col(80, 56, 56));
        c.Rect(x + 2, y + 2, 3, 3, Glass);
    }

    private static void Pine(Canvas c, int x, int y, int size)
    {
        c.Rect(x, y, 2, 4, Timber);
        c.Triangle(x - size, y + 1, x + 1, y - (size * 2), x + 2 + size, y + 1, Leaf);
        c.Triangle(x + 1, y - (size * 2), x + 2 + size, y + 1, x + 2, y + 1, Leaf.Shade(-0.25f));
    }
}
