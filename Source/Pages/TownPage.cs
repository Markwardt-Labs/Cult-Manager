namespace Markwardt.CultManager;

/// <summary>
/// The page about the cult's hold on the town: law, businesses, officials and propaganda.
/// </summary>
internal interface ITownPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class TownPage(IGameSession session, IAttention attention) : ITownPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Town;

    /// <inheritdoc />
    public string Signature()
    {
        CultState cult = session.State.Cult;
        return $"{(int)cult.Heat}|{(int)session.State.Support}|{cult.Protected.Count}|{cult.Owned.Count}|{cult.Blackmailed.Count}|{cult.Campaign}|{cult.Voices}|{cult.ElectionWon}|{cult.Billboards.Count}|{Jailed().Count()}|{cult.Patron}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        VBoxContainer law = into.Card();
        law.Heading($"Police attention: {(int)cult.Heat}");
        law.AddChild(new ProgressBar { Value = cult.Heat, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        law.Text(cult.Heat >= 75 ? "A raid may come tonight." : cult.Heat >= 50 ? "Detectives are making arrests." : "They are not much interested in you yet.", "Faint");
        foreach (Person person in Jailed())
        {
            law.Text($"In jail: {person.Name}", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }

        VBoxContainer hearts = into.Card();
        hearts.Heading($"Town support: {(int)session.State.Support}%");
        hearts.AddChild(new ProgressBar { Value = session.State.Support, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        if (cult.Voices > 0 || cult.Billboards.Count > 0)
        {
            hearts.Text($"Voices owned: {cult.Voices} of 2. Billboards: {cult.Billboards.Count} of 4.", "Faint");
        }

        if (cult.ElectionWon)
        {
            hearts.Text("The mayor is one of yours.", "Faint");
        }

        if (cult.Voices > 0)
        {
            VBoxContainer air = into.Card();
            air.Heading("On the air");
            air.Text("A campaign costs $80 a day and works hour by hour.", "Faint");
            foreach ((Campaign campaign, string words) in new[]
            {
                (Campaign.Hope, "Hope: wins hearts fastest"),
                (Campaign.Fear, "Fear: slower, weakens police"),
                (Campaign.Order, "Order: slower, cools heat"),
                (Campaign.None, "Silence"),
            })
            {
                air.Action(cult.Campaign == campaign ? $"> {words}" : words, () => cult.Campaign = campaign);
            }
        }

        VBoxContainer money = into.Card();
        money.Heading("Businesses");
        foreach (int id in cult.Owned.Concat(cult.Protected))
        {
            Site site = session.Town.Sites[id];
            money.Action(cult.Owned.Contains(id) ? $"{site.Name}: owned, ${site.Type.Income}" : $"{site.Name}: pays ${site.Type.Protection}", () =>
            {
                attention.PickSite(id);
                attention.Watch(site.Entrance.Center);
            });
        }

        if (cult.Owned.Count + cult.Protected.Count == 0)
        {
            money.Text("None yet.", "Faint");
        }

        if (cult.Blackmailed.Count > 0)
        {
            VBoxContainer officials = into.Card();
            officials.Heading("In your pocket");
            foreach (int id in cult.Blackmailed)
            {
                officials.Text(session.State.People[id].Name, "Faint");
            }
        }

        if (cult.Patron != Patron.None)
        {
            into.Card().Text($"Sworn to the {(cult.Patron == Patron.DrownedMother ? "Drowned Mother" : cult.Patron == Patron.HollowKing ? "Hollow King" : "Many-Eyed")}.");
        }
    }

    private IEnumerable<Person> Jailed()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes);
}
