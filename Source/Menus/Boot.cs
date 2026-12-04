namespace Markwardt.CultManager;

/// <summary>
/// The first scene: loads every asset, then opens the main menu.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed partial class Boot : Node
{
    /// <summary>Gets the assets.</summary>
    [Inject]
    public required IShelf Shelf { get; init; }

    /// <summary>Gets the main menu.</summary>
    [Inject(SceneKeys.MainMenu)]
    public required ISceneAsset MenuScene { get; init; }

    /// <inheritdoc />
    public override async void _Ready()
    {
#if DEBUG
        if (TestEnvironment.From(OS.GetCmdlineArgs()).ShouldRunTests)
        {
            return;
        }
#endif
        // Opening the menu removes this node, so the tree is taken first.
        SceneTree tree = GetTree();
        await Shelf.Load();
        await MenuScene.Open();
#if DEBUG
        Tour.StartIfAsked(tree);
#endif
    }
}
