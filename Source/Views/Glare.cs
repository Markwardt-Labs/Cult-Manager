namespace Markwardt.CultManager;

/// <summary>
/// The soft round picture of light that lamps and party lights are made from, drawn to be added to what lies under it.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class Glare
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Glare"/> class.
    /// </summary>
    public Glare()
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

        Texture = ImageTexture.CreateFromImage(image);
    }

    /// <summary>Gets the picture.</summary>
    public Texture2D Texture { get; }
}
