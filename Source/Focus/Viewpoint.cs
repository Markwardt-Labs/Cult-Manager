namespace Markwardt.CultManager;

/// <summary>
/// Where the player is looking from: the town or one floor inside a building, and whom they follow.
/// </summary>
internal interface IViewpoint
{
    /// <summary>
    /// Gets the building being looked into, or -1 for the town.
    /// </summary>
    int Inside { get; }

    /// <summary>
    /// Gets the floor looked at inside, from the ground up.
    /// </summary>
    int Floor { get; }

    /// <summary>
    /// Gets how many floors the building looked into has, or none out of doors.
    /// </summary>
    int Floors { get; }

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
    /// Looks into a building and stops following: at the cult's own floor where it is the cult's home, else at
    /// the ground floor.
    /// </summary>
    /// <param name="site">The building.</param>
    /// <returns>Whether it has an inside.</returns>
    bool Enter(int site);

    /// <summary>
    /// Looks into the cult's home, at the floor of the cult's own room, and stops following.
    /// </summary>
    /// <returns>Whether the home has an inside.</returns>
    bool Home();

    /// <summary>
    /// Looks some floors up or down and stops following.
    /// </summary>
    /// <param name="floors">How many up, or down when negative.</param>
    /// <returns>Whether another floor is now looked at.</returns>
    bool Climb(int floors);

    /// <summary>
    /// Keeps to the floor of whoever is followed.
    /// </summary>
    /// <param name="floor">The floor they are on.</param>
    void Keep(int floor);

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
    private (int Site, int Sanctum, int Floors) counted = (-1, 0, 0);

    /// <inheritdoc />
    public int Inside { get; private set; } = -1;

    /// <inheritdoc />
    public int Floor { get; private set; }

    /// <inheritdoc />
    public int Floors
    {
        get
        {
            // Laid out only when the building or the cult's homes change, since this is asked every frame.
            if (counted.Site != Inside || counted.Sanctum != session.State.Cult.SanctumLevel)
            {
                counted = (Inside, session.State.Cult.SanctumLevel, Inside < 0 ? 0 : interiors.Plan(Inside).Floors.Count);
            }

            return counted.Floors;
        }
    }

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

        BuildingPlan plan = interiors.Plan(site);
        (Inside, Floor, Following, Arriving) = (site, plan.Seat ? plan.Heart.Floor : 0, -1, -1);
        return true;
    }

    /// <inheritdoc />
    public bool Home()
        => Enter(session.Town.Base(session.State.Cult.SanctumLevel).Id);

    /// <inheritdoc />
    public bool Climb(int floors)
    {
        int floor = Math.Clamp(Floor + floors, 0, Math.Max(0, Floors - 1));
        if (Inside < 0 || floor == Floor)
        {
            return false;
        }

        (Floor, Following) = (floor, -1);
        return true;
    }

    /// <inheritdoc />
    public void Keep(int floor)
    {
        if (Following >= 0)
        {
            Floor = floor;
        }
    }

    /// <inheritdoc />
    public void Leave()
        => (Inside, Floor, Following, Arriving) = (-1, 0, -1, -1);

    /// <inheritdoc />
    public void Follow(int person)
    {
        int at = interiors.Containing(session.State.People[person]);
        Floor = at == Inside ? Floor : 0;
        (Inside, Following, Arriving) = (at, person, -1);
    }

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
            (Inside, Floor, Arriving) = (at, 0, at < 0 ? -1 : Following);
        }
    }
}
