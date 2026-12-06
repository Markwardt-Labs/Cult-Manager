// Synthesizes every sound effect and the music loop into Assets/Audio.
// Run from the repository root: dotnet run --file Scripts/GenerateAudio.cs
using System.Runtime.CompilerServices;

const int Rate = 22050;
string output = Path.Combine(Path.GetDirectoryName(ScriptPath())!, "..", "Assets", "Audio");
Directory.CreateDirectory(output);
Random random = new(7);

Save("Click", Render(0.06, t => Square(900, t) * Decay(t, 60) * 0.25));
Save("Coin", Render(0.28, t => Sine(t < 0.07 ? 1318 : 1760, t) * Decay(t < 0.07 ? t : t - 0.07, 14) * 0.5));
Save("Join", Render(0.7, t => Notes(t, 0.14, 392, 494, 587, 784) * 0.45));
Save("Success", Render(0.6, t => Notes(t, 0.12, 523, 659, 784) * 0.45));
Save("Failure", Render(0.6, t => Notes(t, 0.18, 311, 262, 196) * 0.5));
Save("Siren", Render(1.4, t => Sine(700 + (200 * Math.Sin(t * Math.Tau * 1.6)), t) * Math.Min(1, (1.4 - t) * 4) * 0.25));
Save("Spell", Render(1.1, t => (Sine(110 + (330 * t), t) + (0.6 * Sine(113 + (495 * t), t)) + (0.15 * Noise())) * Math.Sin(Math.Min(1, t / 1.1) * Math.PI) * 0.3));
Save("Hit", Render(0.12, t => ((Noise() * 0.6) + Sine(90, t)) * Decay(t, 35) * 0.45));
Save("Knock", Render(0.45, t => ((Sine(120, t) * 0.55) + (Sine(250, t) * 0.3)) * Decay(t % 0.2, 28) * (t < 0.4 ? 0.6 : 0)));
Save("Bell", Render(3.2, t => { double since = t % 1.4; return t < 2.8 ? ((Sine(329.6, since) * 0.6) + (Sine(329.6 * 2.76, since) * 0.3) + (Sine(329.6 * 5.4, since) * 0.12)) * Decay(since, 2.2) * Math.Min(1, since * 400) * 0.35 : 0; }));
Save("Stage", Render(1.8, t => (Sine(196, t) + Sine(293.7, t) + Sine(392, t) + (0.5 * Sine(466, t))) * Math.Min(1, t * 8) * Decay(t, 1.8) * 0.22));

// A slow drone with a few distant bell notes, every part periodic over the loop so it repeats without a seam.
const double Length = 24;
double[] bells = [220, 261.6, 207.7, 329.6, 246.9, 174.6];
Save("Music", Render(Length, t =>
{
    double swell = 0.6 + (0.4 * Math.Sin(t / Length * Math.Tau * 3));
    double drone = (Sine(55, t) * 0.5) + (Sine(82.5, t) * 0.3 * swell) + (Sine(110.25, t) * 0.15);
    int index = (int)(t / 4);
    double since = t - (index * 4);
    double bell = (Sine(bells[index], since) + (0.4 * Sine(bells[index] * 2.76, since))) * Decay(since, 1.6) * Math.Min(1, since * 60) * 0.18;
    return (drone * 0.55) + bell;
}), loop: true);

// Rain: softened noise with the odd heavier drop, its end faded into its start so that it repeats without a click.
const double Shower = 6;
const double Overlap = 0.5;
double soft = 0;
double drop = 0;
double[] shower = Render(Shower + Overlap, _ =>
{
    soft += (Noise() - soft) * 0.35;
    drop = random.NextDouble() < 0.002 ? 1 : drop * 0.96;
    return (soft * 0.32) + (Noise() * drop * 0.12);
});
int overlap = (int)(Overlap * Rate);
int body = (int)(Shower * Rate);
Save("Rain", [.. Enumerable.Range(0, body).Select(i => i < overlap ? (shower[i] * ((double)i / overlap)) + (shower[body + i] * (1 - ((double)i / overlap))) : shower[i])], loop: true);

// Everything from here on draws on the same noise, so new sounds go at the end to leave the others as they are.

// Crickets: three of them, each chirping a whole number of times over the loop.
const double Night = 8;
(double Pitch, double Every, double From, double Loudness)[] crickets = [(4100, 0.8, 0.05, 0.16), (3700, 1.0, 0.45, 0.09), (4500, 1.6, 1.1, 0.06)];
Save("Crickets", Render(Night, t => crickets.Sum(cricket =>
{
    double since = (t - cricket.From + Night) % cricket.Every;
    double within = since % 0.045;
    return since < 0.135 && within < 0.025 ? Sine(cricket.Pitch, within) * Math.Sin(within / 0.025 * Math.PI) * cricket.Loudness : 0;
})), loop: true);

// A fight: drums on every beat, a rattle on every other one and a low figure that turns over each two bars.
const double Beat = 0.5;
const double Fray = 8;
double[] figure = [55, 55, 65.4, 49];
Save("Battle", Render(Fray, t =>
{
    double since = t % Beat;
    int beat = (int)(t / Beat);
    double kick = Sine(45 + (45 * Decay(since, 18)), since) * Decay(since, 11) * Math.Min(1, since * 400) * 0.55;
    double rattle = beat % 2 == 1 ? Noise() * Decay(since, 24) * 0.2 : 0;
    double half = t % (Beat / 2);
    double low = figure[(int)(t / 2)];
    double pulse = (Sine(low, half) + (0.4 * Sine(low * 2, half)) + (0.2 * Sine(low * 3, half))) * Math.Sin(half / (Beat / 2) * Math.PI) * 0.22;
    return kick + rattle + pulse;
}), loop: true);

// Birdsong for clear days: three birds, each calling three rising notes a whole number of times over the loop.
const double Morning = 10;
(double Pitch, double Every, double From, double Loudness)[] birds = [(3200, 2.5, 0.3, 0.10), (2600, 4.0, 1.2, 0.08), (3800, 5.0, 2.9, 0.06)];
Save("Birdsong", Render(Morning, t => birds.Sum(bird =>
{
    double since = (t - bird.From + Morning) % bird.Every;
    double within = since % 0.11;
    return since < 0.33 && within < 0.08 ? Sine(bird.Pitch * (1 + (3 * within)), within) * Math.Sin(within / 0.08 * Math.PI) * bird.Loudness : 0;
})), loop: true);

double[] Render(double seconds, Func<double, double> wave)
    => [.. Enumerable.Range(0, (int)(seconds * Rate)).Select(i => wave((double)i / Rate))];

double Sine(double frequency, double t)
    => Math.Sin(t * frequency * Math.Tau);

double Square(double frequency, double t)
    => Sine(frequency, t) >= 0 ? 1 : -1;

double Decay(double t, double speed)
    => Math.Exp(-t * speed);

double Noise()
    => (random.NextDouble() * 2) - 1;

double Notes(double t, double step, params double[] frequencies)
{
    int index = Math.Min(frequencies.Length - 1, (int)(t / step));
    double since = t - (index * step);
    return Sine(frequencies[index], since) * Decay(since, index == frequencies.Length - 1 ? 6 : 10) * Math.Min(1, since * 200);
}

void Save(string name, double[] samples, bool loop = false)
{
    using BinaryWriter writer = new(File.Create(Path.Combine(output, $"{name}.wav")));
    int data = samples.Length * 2;
    int sampler = loop ? 68 : 0;
    writer.Write("RIFF"u8);
    writer.Write(36 + data + sampler);
    writer.Write("WAVEfmt "u8);
    writer.Write(16);
    writer.Write((short)1);
    writer.Write((short)1);
    writer.Write(Rate);
    writer.Write(Rate * 2);
    writer.Write((short)2);
    writer.Write((short)16);
    writer.Write("data"u8);
    writer.Write(data);
    foreach (double sample in samples)
    {
        writer.Write((short)(Math.Clamp(sample, -1, 1) * short.MaxValue));
    }

    if (loop)
    {
        // A sampler chunk with one forward loop over everything, which the importer reads.
        writer.Write("smpl"u8);
        writer.Write(60);
        int[] header = [0, 0, 1_000_000_000 / Rate, 60, 0, 0, 0, 1, 0, 0, 0, 0, samples.Length - 1, 0, 0];
        foreach (int value in header)
        {
            writer.Write(value);
        }
    }

    Console.WriteLine($"{name}.wav");
}

static string ScriptPath([CallerFilePath] string path = "")
    => path;
