namespace Markwardt.CultManager;

/// <summary>
/// Where the player is looking from: the town or the inside of a building, and whom they follow.
/// </summary>
internal interface IViewpoint
{
    /// <summary>
    /// Gets the building being looked into, or -1 for the town.
    /// </summary>
    int Inside { get; }

    /// <summary>
    /// Gets who is followed, or -1.
    /// </summary>
    int Following { get; }

    /// <summary>
    /// Gets the followed person who has just come into the building looked into, or -1.
    /// </summary>
    int Arriving { get; }

    /// <summary>
    /// Looks at the town and follows nobody.
    /// </summary>
    void Reset();

    /// <summary>
    /// Looks into a building and stops following.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Whether it has an inside.</returns>
    bool Enter(int site);

    /// <summary>
    /// Goes back out to the town and stops following.
    /// </summary>
    void Leave();

    /// <summary>
    /// Follows somebody, going wherever they are.
    /// </summary>
    /// <param name="person">Who.</param>
    void Follow(int person);

    /// <summary>
    /// Stops following without moving.
    /// </summary>
    void Release();

    /// <summary>
    /// Goes in and out of buildings with whoever is followed.
    /// </summary>
    void Update();
}

/// <inheritdoc />
internal sealed class Viewpoint(IGameSession session, IInteriors interiors) : IViewpoint
{
    /// <inheritdoc />
    public int Inside { get; private set; } = -1;

    /// <inheritdoc />
    public int Following { get; private set; } = -1;

    /// <inheritdoc />
    public int Arriving { get; private set; } = -1;

    /// <inheritdoc />
    public void Reset()
        => Leave();

    /// <inheritdoc />
    public bool Enter(int site)
    {
        if (!interiors.Enterable(site))
        {
            return false;
        }

        (Inside, Following, Arriving) = (site, -1, -1);
        return true;
    }

    /// <inheritdoc />
    public void Leave()
        => (Inside, Following, Arriving) = (-1, -1, -1);

    /// <inheritdoc />
    public void Follow(int person)
        => (Inside, Following, Arriving) = (interiors.Containing(session.State.People[person]), person, -1);

    /// <inheritdoc />
    public void Release()
        => Following = -1;

    /// <inheritdoc />
    public void Update()
    {
        if (Following >= 0 && session.State.People[Following].Gone)
        {
            Following = -1;
        }

        if (Following < 0)
        {
            Inside = interiors.Enterable(Inside) ? Inside : -1;
            return;
        }

        int at = interiors.Containing(session.State.People[Following]);
        if (at != Inside)
        {
            (Inside, Arriving) = (at, at < 0 ? -1 : Following);
        }
    }
}
