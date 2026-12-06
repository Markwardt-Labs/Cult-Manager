namespace Markwardt.CultManager;

internal sealed class PreferenceTests(Node testScene) : TestClass(testScene)
{
    private readonly PreferenceOptions options = new() { Path = Path.Combine(Path.GetTempPath(), $"cult-preferences-{Guid.NewGuid():N}.json") };

    [Cleanup]
    public void Remove()
        => File.Delete(options.Path);

    [Test]
    public async Task APlayerWithNoneKeptGetsEverythingAtFullVoiceInAWindow()
    {
        PreferenceStore store = new(options);

        await store.Load();

        store.Current.ShouldBe(new Preferences { Music = 1, Effects = 1, Fullscreen = false });
    }

    [Test]
    public async Task WhatIsChosenIsThereNextTime()
    {
        PreferenceStore store = new(options);
        store.Change(new Preferences { Music = 0.25, Effects = 0, Fullscreen = true, FullWalls = false, PlainWeather = true });

        (await store.Save()).ShouldBeTrue();
        PreferenceStore later = new(options);
        await later.Load();

        later.Current.ShouldBe(store.Current);
    }

    [Test]
    public void LoudnessStaysWithinBounds()
    {
        PreferenceStore store = new(options);

        store.Change(new Preferences { Music = 7, Effects = -1, UiScale = 9 });
        store.Current.UiScale.ShouldBe(1.5);

        store.Current.Music.ShouldBe(1);
        store.Current.Effects.ShouldBe(0);
    }

    [Test]
    public async Task ASpoiledFileIsSetAside()
    {
        await File.WriteAllTextAsync(options.Path, "not preferences");
        PreferenceStore store = new(options);

        await store.Load();

        store.Current.ShouldBe(new Preferences());
    }

    [Test]
    public async Task AFileThatCannotBeWrittenIsReportedRatherThanThrown()
    {
        PreferenceStore store = new(new PreferenceOptions { Path = Path.Combine(options.Path, "no", "such", "folder.json") });

        (await store.Save()).ShouldBeFalse();
    }
}
