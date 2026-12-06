namespace Markwardt.CultManager;

/// <summary>
/// Composition root autoload. Extends <see cref="ServiceManager"/>, which builds the application's
/// service provider and fills in the <see cref="InjectAttribute"/> properties of every node that
/// enters the tree, and drives the simulation each frame while the game is showing. In Debug builds,
/// launching with <c>--run-tests</c> runs GoDotTest's tests instead.
/// </summary>
internal sealed partial class GameServices : ServiceManager
{
#if DEBUG
    private static bool testsStarted;
#endif

    private ISimulation? simulation;
    private readonly double unsaved = 60;
    private double sinceSave;
    private GameState? written;
    private readonly ulong patience = 30_000;
    private bool saving;
    private bool away;
    private ulong? failed;

    /// <summary>
    /// Registers the options and every scene and asset of the project.
    /// </summary>
    /// <param name="services">The service collection to register into.</param>
    protected override void Configure(IServiceCollection services)
    {
        string saves = Godot.ProjectSettings.GlobalizePath("user://saves");
        string? legacy = Godot.ProjectSettings.GlobalizePath("user://save.json");
#if DEBUG
        // The screenshot tour plays through days, and must not write over a real game.
        if (Tour.Folder() is string folder)
        {
            saves = Path.Combine(folder, "saves");
            legacy = null;
        }
#endif
        services.AddSingleton(new SaveOptions { Folder = saves, Legacy = legacy });
        string preferences = Godot.ProjectSettings.GlobalizePath("user://preferences.json");
#if DEBUG
        preferences = Tour.Folder() is string away ? Path.Combine(away, "preferences.json") : preferences;
#endif
        services.AddSingleton(new PreferenceOptions { Path = preferences });
        services.AddScene(SceneKeys.MainMenu, "res://Scenes/MainMenu.tscn");
        services.AddScene(SceneKeys.Game, "res://Scenes/Game.tscn");

        List<Func<IServiceProvider, Func<Task<(string Key, Resource Asset)>>>> shelved = [];
        Shelve<Texture2D>(TextureKeys.Ground, "res://Assets/Tiles/Ground.png");
        Shelve<Texture2D>(TextureKeys.Shore, "res://Assets/Tiles/Shore.png");
        Shelve<Texture2D>(TextureKeys.Terrain, "res://Assets/World/Terrain.png");
        Shelve<Texture2D>(TextureKeys.Landmarks, "res://Assets/World/Landmarks.png");
        Shelve<Texture2D>(TextureKeys.People, "res://Assets/Characters/People.png");
        Shelve<Texture2D>(TextureKeys.Cars, "res://Assets/Vehicles/Cars.png");
        Shelve<Texture2D>(TextureKeys.Lamps, "res://Assets/Props/TrafficLamps.png");
        Shelve<Texture2D>(TextureKeys.Effects, "res://Assets/Effects/Effects.png");
        Shelve<Texture2D>(TextureKeys.Bubbles, "res://Assets/Effects/Bubbles.png");
        Shelve<Texture2D>(TextureKeys.Marker, "res://Assets/Effects/Marker.png");
        Shelve<Texture2D>(TextureKeys.Icons, "res://Assets/Ui/Icons.png");
        Shelve<Texture2D>(TextureKeys.MenuBackdrop, "res://Assets/Ui/MenuBackdrop.png");
        foreach (SiteType site in new SiteCatalog().All.Where(type => !type.Outdoor && type.Kind != SiteKind.Headquarters))
        {
            for (int look = 0; look < site.Looks; look++)
            {
                Shelve<Texture2D>(TextureKeys.Site(site.Kind, look), $"res://Assets/Buildings/{site.Kind}{(look == 0 ? string.Empty : $"_{look}")}.png");
            }
        }

        foreach (SiteType site in new SiteCatalog().Metropolis.Where(type => !type.Outdoor))
        {
            for (int look = 0; look < site.Looks; look++)
            {
                Shelve<Texture2D>(TextureKeys.Site(site.Kind, look, true), $"res://Assets/Buildings/City/{site.Kind}{(look == 0 ? string.Empty : $"_{look}")}.png");
            }
        }

        // The empty lot stands until the shack, the third rung of the prophet's homes.
        Shelve<Texture2D>(TextureKeys.Lot, "res://Assets/Buildings/HqLot.png");
        Shelve<Texture2D>(TextureKeys.Banners, "res://Assets/Ui/Banners.png");
        Shelve<Texture2D>(TextureKeys.Symbols, "res://Assets/Ui/Symbols.png");
        Shelve<Texture2D>(TextureKeys.Frames, "res://Assets/Ui/Frames.png");
        Shelve<Texture2D>(TextureKeys.Floors, "res://Assets/Interior/Floors.png");
        Shelve<Texture2D>(TextureKeys.Walls, "res://Assets/Interior/Walls.png");
        Shelve<Texture2D>(TextureKeys.Furniture, "res://Assets/Interior/Furniture.png");
        Shelve<Texture2D>(TextureKeys.Animations, "res://Assets/Interior/Animations.png");
        Shelve<Texture2D>(TextureKeys.Decals, "res://Assets/Tiles/Decals.png");
        Shelve<Texture2D>(TextureKeys.Grime, "res://Assets/Tiles/Grime.png");
        // Whatever bears the cult's symbol is drawn once for each symbol.
        string[] marked = ["HqShack", "HqHouse", "HqCompound", "HqTemple", "BillboardCult", "RitualCircle", "Soapbox", .. Enum.GetValues<Upgrade>().Select(upgrade => $"Annex_{upgrade}")];
        foreach (CultSymbol symbol in Enum.GetValues<CultSymbol>())
        {
            foreach (string name in marked)
            {
                Shelve<Texture2D>(TextureKeys.Cult(symbol, name), $"res://Assets/Cult/{symbol}/{name}.png");
            }
        }

        foreach (PropKind prop in Enum.GetValues<PropKind>().Where(prop => !prop.Parked && prop is not (PropKind.BillboardCult or PropKind.RitualCircle or PropKind.Soapbox)))
        {
            for (int look = 0; look < prop.Looks; look++)
            {
                Shelve<Texture2D>(TextureKeys.Prop(prop, look), $"res://Assets/Props/{prop}{(look == 0 ? string.Empty : $"{look + 1}")}.png");
            }
        }

        Shelve<Shader>(OtherKeys.Windows, "res://Assets/Shaders/Windows.gdshader");
        Shelve<Font>(OtherKeys.HeadingFont, "res://Assets/Ui/Fonts/Cinzel.ttf");
        Shelve<Font>(OtherKeys.BodyFont, "res://Assets/Ui/Fonts/CrimsonPro.ttf");
        Shelve<Font>(OtherKeys.IconFont, "res://Assets/Ui/Fonts/Icons.ttf");
        Shelve<AudioStream>(OtherKeys.Music, "res://Assets/Audio/Music.wav");
        Shelve<AudioStream>(OtherKeys.Rain, "res://Assets/Audio/Rain.wav");
        Shelve<AudioStream>(OtherKeys.Crickets, "res://Assets/Audio/Crickets.wav");
        Shelve<AudioStream>(OtherKeys.Birdsong, "res://Assets/Audio/Birdsong.wav");
        Shelve<AudioStream>(OtherKeys.Battle, "res://Assets/Audio/Battle.wav");
        foreach (Cue cue in Enum.GetValues<Cue>())
        {
            Shelve<AudioStream>(OtherKeys.Sound(cue), $"res://Assets/Audio/{cue}.wav");
        }

        services.AddSingleton<IShelf>(provider => new Shelf([.. shelved.Select(entry => entry(provider))]));

        void Shelve<T>(string key, string path)
            where T : Resource
        {
            services.AddAsset<T>(key, path);
            shelved.Add(provider => async () => (key, await provider.GetRequiredKeyedService<IAsset<T>>(key).Load()));
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public override void _Ready()
    {
#if DEBUG
        if (IsTestLaunch())
        {
            return;
        }
#endif
        // Closing the window is held back long enough to save the game.
        GetTree().AutoAcceptQuit = false;
        AddChild(new SoundPlayer(Provider.GetRequiredService<ISignals>(), Provider.GetRequiredService<IShelf>(), Provider.GetRequiredService<IPreferenceStore>(), Provider.GetRequiredService<IGameSession>(), Provider.GetRequiredService<IWeather>(), Provider.GetRequiredService<IViewpoint>(), Provider.GetRequiredService<IBattlefield>()));
        ApplyPreferences(Provider.GetRequiredService<IPreferenceStore>());
        simulation = Provider.GetRequiredService<ISimulation>();
        _ = Provider.GetRequiredService<ISaveStore>().Prepare();
        // The game is saved every two game hours, and as each new day dawns.
        IGameClock clock = Provider.GetRequiredService<IGameClock>();
        clock.DayPassed += _ => Autosave();
        clock.HourPassed += hour =>
        {
            // Midnight is left to the new day, which saves once its accounts are settled.
            if (hour % 2 == 0 && hour != 0)
            {
                Autosave();
            }
        };
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public override void _Notification(int what)
    {
        base._Notification(what);
        if (simulation is null)
        {
            return;
        }

        if (what == NotificationWMCloseRequest)
        {
            Close();
        }
        else if (what == NotificationApplicationFocusOut)
        {
            if (GetTree().CurrentScene is GameView)
            {
                Autosave();
            }

            if (!away && Provider.GetRequiredService<IPreferenceStore>().Current.PauseAway)
            {
                away = true;
                simulation.Hold();
            }
        }
        else if (what == NotificationApplicationFocusIn && away)
        {
            away = false;
            simulation.Release();
        }
    }

    // If the game cannot be written the window stays, and asking again soon after closes it anyway.
    [ExcludeFromCodeCoverage]
    private async void Close()
    {
        // A write under way is let finish.
        if (saving)
        {
            return;
        }

        IGameSession session = Provider.GetRequiredService<IGameSession>();
        bool insisted = failed is ulong at && Time.GetTicksMsec() - at < patience;
        if (!insisted && GetTree().CurrentScene is GameView && session.Active)
        {
            saving = true;
            bool written = false;
            try
            {
                await Provider.GetRequiredService<ISaveStore>().Write(session.State);
                written = true;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                Provider.GetRequiredService<INewsFeed>().Post($"The game could not be saved: {exception.Message} Close again within half a minute to leave anyway.", Tone.Bad);
            }
            finally
            {
                // Cleared whatever went wrong, or the window could never be closed.
                saving = false;
                failed = written ? null : Time.GetTicksMsec();
            }

            if (!written)
            {
                return;
            }
        }

        // The settings screen writes as it closes, which closing the window passes by.
        await Provider.GetRequiredService<IPreferenceStore>().Save();
        GetTree().Quit();
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public override async void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event is InputEventKey { Pressed: true, Echo: false, PhysicalKeycode: Key.F11 } && simulation is not null)
        {
            IPreferenceStore preferences = Provider.GetRequiredService<IPreferenceStore>();
            preferences.Change(preferences.Current with { Fullscreen = !preferences.Current.Fullscreen });
            DisplayServer.WindowSetMode(preferences.Current.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
            await preferences.Save();
        }
    }

    [ExcludeFromCodeCoverage]
    private async void ApplyPreferences(IPreferenceStore preferences)
    {
        await preferences.Load();
        GetWindow().ContentScaleFactor = (float)preferences.Current.UiScale;
        // A window is left as it was asked for on the command line unless the player chose the full screen.
        if (preferences.Current.Fullscreen)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
    }

    /// <inheritdoc />
    [ExcludeFromCodeCoverage]
    public override void _Process(double delta)
    {
        if (simulation is not null && GetTree().CurrentScene is GameView)
        {
            simulation.Tick(delta);
            Keep(delta);
        }
    }

    // Written as soon as a game comes into view and every minute after, paused or not: game hours alone would leave a
    // new cult, and whatever is ordered with time stopped, unsaved.
    [ExcludeFromCodeCoverage]
    private void Keep(double delta)
    {
        sinceSave += delta;
        GameState state = Provider.GetRequiredService<IGameSession>().State;
        if (state != written || sinceSave >= unsaved)
        {
            written = state;
            Autosave();
        }
    }

    [ExcludeFromCodeCoverage]
    private async void Autosave()
    {
        IGameSession session = Provider.GetRequiredService<IGameSession>();
        if (!session.Active)
        {
            return;
        }

        sinceSave = 0;
        try
        {
            await Provider.GetRequiredService<ISaveStore>().Write(session.State);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Provider.GetRequiredService<INewsFeed>().Post($"The game could not be saved: {exception.Message}", Tone.Bad);
        }
    }

#if DEBUG
    /// <summary>
    /// Recognizes a GoDotTest launch by the <c>--run-tests</c> argument. Only declared in Debug
    /// builds, since GoDotTest is a Debug-only dependency.
    /// </summary>
    /// <returns>Whether the process was launched to run the tests.</returns>
    [ExcludeFromCodeCoverage]
    protected override bool IsTestLaunch()
        => TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests;

    /// <inheritdoc />
    /// <remarks>
    /// <see cref="testsStarted"/> guards against a test that constructs its own
    /// <see cref="GameServices"/> re-triggering this branch when that instance enters the tree.
    /// </remarks>
    protected override void OnTestLaunch()
    {
        if (!testsStarted)
        {
            testsStarted = true;
            _ = GoTest.RunTests(Assembly.GetExecutingAssembly(), this, TestEnvironment.From(OS.GetCmdlineArgs()));
        }
    }
#endif
}
