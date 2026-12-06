namespace Markwardt.CultManager;

/// <summary>
/// Which buildings have their lights on. It is only what is seen of a building after dark: a place of business
/// has them on while its doors are open, and a home while somebody is in it who is not asleep.
/// </summary>
internal interface IBuildingLights
{
    /// <summary>
    /// Finds every building with its lights on just now.
    /// </summary>
    /// <returns>The ids of the buildings.</returns>
    IReadOnlySet<int> Lit();

    /// <summary>
    /// Tells whether the lights are on in a building.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Whether they are.</returns>
    bool IsLit(Site site);

    /// <summary>
    /// Tells whether a building is holding a party, which only a nightclub does, while it is open.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Whether it is.</returns>
    bool Partying(Site site);
}

/// <inheritdoc />
internal sealed class BuildingLights(IGameSession session) : IBuildingLights
{
    /// <inheritdoc />
    public IReadOnlySet<int> Lit()
    {
        HashSet<int> awake = Awake();
        HashSet<int> lit = [.. session.Town.Sites.Where(site => IsLit(site, awake)).Select(site => site.Id)];
        return lit;
    }

    /// <inheritdoc />
    public bool IsLit(Site site)
        => IsLit(site, Awake());

    /// <inheritdoc />
    public bool Partying(Site site)
        => site.Kind == SiteKind.Nightclub && site.Type.OpenAt(session.State.Clock / 60);

    private bool IsLit(Site site, HashSet<int> awake)
        => !site.Type.Outdoor && (Lived(site) ? awake.Contains(site.Id) : site.Type.OpenAt(session.State.Clock / 60));

    private bool Lived(Site site)
        => site.Type.Residents > 0 || site.Kind == SiteKind.Headquarters;

    private HashSet<int> Awake()
        => [.. session.State.People.Where(person => !person.Gone && person.At >= 0 && person.Activity is not (Activity.Sleeping or Activity.Recovering)).Select(person => person.At)];
}
