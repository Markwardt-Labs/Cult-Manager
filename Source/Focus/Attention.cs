namespace Markwardt.CultManager;

/// <summary>
/// What the player is looking at and about to do. Views change it and follow it.
/// </summary>
internal interface IAttention
{
    /// <summary>
    /// Raised when the camera should move to a person (or, when the identifier is -1, to a grid position).
    /// </summary>
    event Action<int, Vector2>? Looked;

    /// <summary>
    /// Raised when the view should go to the cult's home.
    /// </summary>
    event Action? Homed;

    /// <summary>
    /// Gets the page open.
    /// </summary>
    PageKind Page { get; }

    /// <summary>
    /// Gets the page the person or place open was come to from, or none.
    /// </summary>
    PageKind Origin { get; }

    /// <summary>
    /// Gets the person picked, or -1.
    /// </summary>
    int Person { get; }

    /// <summary>
    /// Gets the place picked, or -1.
    /// </summary>
    int Site { get; }

    /// <summary>
    /// Gets the mission being planned.
    /// </summary>
    MissionKind Plan { get; }

    /// <summary>
    /// Gets the team chosen for the plan.
    /// </summary>
    HashSet<int> Team { get; }

    /// <summary>
    /// Gets the spell waiting to be aimed, or null.
    /// </summary>
    SpellKind? Aiming { get; }

    /// <summary>
    /// Opens a page, or closes it if it is already open.
    /// </summary>
    /// <param name="page">The page.</param>
    void Toggle(PageKind page);

    /// <summary>
    /// Closes the page and drops any aim.
    /// </summary>
    void Close();

    /// <summary>
    /// Goes back from a person or place to the page it was come to from.
    /// </summary>
    void Return();

    /// <summary>
    /// Picks a person: shows them, unless a mission is being planned.
    /// </summary>
    /// <param name="person">Who.</param>
    void PickPerson(int person);

    /// <summary>
    /// Picks a place: shows it, or makes it the target of the plan.
    /// </summary>
    /// <param name="site">Where.</param>
    void PickSite(int site);

    /// <summary>
    /// Begins planning a mission.
    /// </summary>
    /// <param name="mission">The mission.</param>
    /// <param name="site">A target already chosen, or -1.</param>
    /// <param name="team">The team to start with.</param>
    void Prepare(MissionKind mission, int site, IEnumerable<int> team);

    /// <summary>
    /// Sets or clears the spell being aimed.
    /// </summary>
    /// <param name="spell">The spell, or null.</param>
    void Aim(SpellKind? spell);

    /// <summary>
    /// Asks the camera to look at a person.
    /// </summary>
    /// <param name="person">Who.</param>
    void Watch(int person);

    /// <summary>
    /// Asks the camera to look at a grid position.
    /// </summary>
    /// <param name="position">Where.</param>
    void Watch(Vector2 position);

    /// <summary>
    /// Asks to be taken to the cult's home, inside to the cult's own room where it has one.
    /// </summary>
    void WatchHome();
}

/// <inheritdoc />
internal sealed class Attention : IAttention
{
    /// <inheritdoc />
    public event Action<int, Vector2>? Looked;

    /// <inheritdoc />
    public event Action? Homed;

    /// <inheritdoc />
    public PageKind Page { get; private set; }

    /// <inheritdoc />
    public PageKind Origin { get; private set; }

    /// <inheritdoc />
    public int Person { get; private set; } = -1;

    /// <inheritdoc />
    public int Site { get; private set; } = -1;

    /// <inheritdoc />
    public MissionKind Plan { get; private set; }

    /// <inheritdoc />
    public HashSet<int> Team { get; } = [];

    /// <inheritdoc />
    public SpellKind? Aiming { get; private set; }

    /// <inheritdoc />
    public void Toggle(PageKind page)
    {
        Page = Page == page ? PageKind.None : page;
        Origin = PageKind.None;
        Person = -1;
        Site = -1;
        Aiming = null;
    }

    /// <inheritdoc />
    public void Close()
    {
        Page = PageKind.None;
        Origin = PageKind.None;
        Person = -1;
        Site = -1;
        Aiming = null;
    }

    /// <inheritdoc />
    public void Return()
    {
        Page = Origin;
        Origin = PageKind.None;
        Person = -1;
        Site = -1;
    }

    /// <inheritdoc />
    public void PickPerson(int person)
    {
        Person = person;
        if (Page != PageKind.Plan)
        {
            Site = -1;
            Show(PageKind.Person);
        }
    }

    /// <inheritdoc />
    public void PickSite(int site)
    {
        Site = site;
        if (Page != PageKind.Plan)
        {
            Person = -1;
            Show(PageKind.Site);
        }
    }

    /// <inheritdoc />
    public void Prepare(MissionKind mission, int site, IEnumerable<int> team)
    {
        Page = PageKind.Plan;
        Origin = PageKind.None;
        Plan = mission;
        Site = site;
        Person = -1;
        Team.Clear();
        Team.UnionWith(team);
    }

    /// <inheritdoc />
    public void Aim(SpellKind? spell)
        => Aiming = spell;

    /// <inheritdoc />
    public void Watch(int person)
        => Looked?.Invoke(person, default);

    /// <inheritdoc />
    public void Watch(Vector2 position)
        => Looked?.Invoke(-1, position);

    /// <inheritdoc />
    public void WatchHome()
        => Homed?.Invoke();

    // Going from one person or place to another keeps the way back to where the first was come to from.
    private void Show(PageKind page)
    {
        Origin = Page is PageKind.Person or PageKind.Site ? Origin : Page;
        Page = page;
    }
}
