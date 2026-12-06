namespace Markwardt.CultManager;

/// <summary>
/// Recolours generated art. A pixel the player may recolour carries which part it is in its alpha,
/// 255 less the part: 1 cloth, 2 trim, 3 robe, 4 the prophet's skin, 5 the prophet's hair, 6 cloth kept at
/// the depth it was drawn. The parts and the colours they are drawn in must match the art generators.
/// </summary>
internal interface IDye
{
    /// <summary>
    /// Recolours a picture in place and makes every marked pixel opaque. A part left at the colour it is
    /// drawn in keeps its pixels exactly.
    /// </summary>
    /// <param name="pixels">The picture, four bytes to a pixel: red, green, blue, alpha.</param>
    /// <param name="identity">The colours wanted.</param>
    void Apply(Span<byte> pixels, CultIdentity identity);
}

/// <inheritdoc />
internal sealed class Dye(IIdentityCatalog catalog) : IDye
{
    /// <inheritdoc />
    public void Apply(Span<byte> pixels, CultIdentity identity)
    {
        CultIdentity plain = new();
        (Color Drawn, Color Wanted)[] parts =
        [
            (catalog.Of(plain.Cloth), catalog.Of(identity.Cloth)),
            (catalog.Of(plain.Trim), catalog.Of(identity.Trim)),
            (catalog.Of(plain.Robe), catalog.Of(identity.Robe)),
            (catalog.Of(plain.Skin), catalog.Of(identity.Skin)),
            (catalog.Of(plain.Hair), catalog.Of(identity.Hair)),
        ];
        // The part after the last of these is the cloth again.
        int deep = parts.Length + 1;
        for (int i = 0; i + 3 < pixels.Length; i += 4)
        {
            int part = 255 - pixels[i + 3];
            if (part < 1 || part > deep)
            {
                continue;
            }

            pixels[i + 3] = 255;
            (Color drawn, Color wanted) = parts[part == deep ? 0 : part - 1];
            if (drawn == wanted)
            {
                continue;
            }

            // The shading is kept: as much darker than the drawn colour, or as far toward white, as before.
            float light = Light(new Color(pixels[i] / 255f, pixels[i + 1] / 255f, pixels[i + 2] / 255f));
            float middle = Light(drawn);
            // Words are written over the deep cloth, so it takes the hue only: a pale cloth would otherwise swallow them.
            Color shaded = part == deep ? wanted * (light / Light(wanted))
                : light <= middle
                ? new Color(wanted.R * light / middle, wanted.G * light / middle, wanted.B * light / middle)
                : wanted.Lerp(Colors.White, (light - middle) / (1f - middle));
            pixels[i] = (byte)Math.Clamp(shaded.R8, 0, 255);
            pixels[i + 1] = (byte)Math.Clamp(shaded.G8, 0, 255);
            pixels[i + 2] = (byte)Math.Clamp(shaded.B8, 0, 255);
        }
    }

    private float Light(Color color)
        => (0.299f * color.R) + (0.587f * color.G) + (0.114f * color.B);
}
