namespace Markwardt.CultManager;

/// <summary>
/// The page about the cult's hold on the town: law, businesses, officials and propaganda.
/// </summary>
internal interface ITownPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class TownPage(IGameSession session, IAttention attention, IHoldings holdings, IUnlocks unlocks, IHeadquarters headquarters, IPoliceWork police, IPublicWorks works) : ITownPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Town;

    /// <inheritdoc />
    public string Signature()
    {
        CultState cult = session.State.Cult;
        string favours = string.Join(',', holdings.Favours().Select(power => holdings.Refusal(power) ?? "ok"));
        string funding = string.Join(',', works.All.Select(work => works.Refusal(work.Kind) ?? "ok"));
        return $"{funding}|{cult.ReputationLevel}|{(int)cult.Heat}|{(int)session.State.Support}|{cult.Protected.Count}|{string.Join(',', session.State.Controlled)}|{cult.Blackmailed.Count}|{cult.Campaign}|{session.State.Voices}|{cult.ElectionWon}|{cult.Billboards.Count}|{Jailed().Count()}|{cult.Patron}|{favours}|{police.NextRaid}|{string.Join(',', Jailed().Select(person => person.Status(session.State.Minutes)))}|{string.Join(',', Unclaimed().Select(entry => $"{entry.Site.Id}{entry.Head.Known}"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        if (unlocks.Has(Feature.Heat))
        {
            Law(into);
        }

        if (unlocks.Has(Feature.Support))
        {
            Hearts(into);
        }

        Businesses(into);
        Favours(into);
        if (unlocks.Has(Feature.Support))
        {
            Works(into);
        }

        Unwon(into);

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

    private void Law(VBoxContainer into)
    {
        double heat = session.State.Cult.Heat;
        VBoxContainer law = into.Card();
        law.Heading($"Police attention: {(int)heat}");
        law.AddChild(new ProgressBar { Value = heat, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        law.Text(Danger(heat), "Faint");
        if (session.State.Wariness != Wariness.Ordinary)
        {
            law.Text($"This is a {session.State.Wariness.ToString().ToLowerInvariant()} town.", "Faint");
        }

        foreach (Person person in Jailed())
        {
            law.Text($"{person.Name}: {person.Status(session.State.Minutes).ToLowerInvariant()}", "Faint").AddThemeColorOverride("font_color", Palette.Bad);
        }
    }

    private string Danger(double heat)
        => heat < 50 ? "They are not much interested in you yet."
            : heat < 75 || police.NextRaid is not int day ? "Detectives are making arrests."
            : day == session.State.Day ? "A raid may come at 21:00 tonight."
            : day == session.State.Day + 1 ? "A raid may come at 21:00 tomorrow."
            : $"A raid may come at 21:00 on day {day}.";

    private void Hearts(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        int voices = session.State.Voices;
        VBoxContainer hearts = into.Card();
        hearts.Heading($"Town support: {(int)session.State.Support}%");
        hearts.AddChild(new ProgressBar { Value = session.State.Support, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8) });
        if (voices > 0 || cult.Billboards.Count > 0)
        {
            hearts.Text($"Voices owned: {voices} of 2. Billboards: {cult.Billboards.Count} of 4.", "Faint");
            if (voices < 2)
            {
                hearts.Text("With both the radio and the paper, campaigns work much harder.", "Faint");
            }
        }

        if (cult.ElectionWon)
        {
            hearts.Text("The mayor is one of yours: police attention fades faster.", "Faint");
        }

        if (voices > 0)
        {
            VBoxContainer air = into.Card();
            air.Heading("On the air");
            air.Text("A campaign works hour by hour and costs $80 for any day it airs.", "Faint");
            foreach ((Campaign campaign, string words) in new[]
            {
                (Campaign.Hope, "Hope: wins hearts fastest"),
                (Campaign.Fear, "Fear: slower, police hit softer in fights"),
                (Campaign.Order, "Order: slower, calms the police"),
                (Campaign.None, "Silence"),
            })
            {
                air.Action(cult.Campaign == campaign ? $"> {words}" : words, () => cult.Campaign = campaign);
            }
        }
    }

    private void Works(VBoxContainer into)
    {
        VBoxContainer card = into.Card();
        card.AddThemeConstantOverride("separation", 10);
        card.Heading("Good works");
        card.Text($"Paid for once. Everyone outside the cult thinks {works.Goodwill} better of you for each.", "Faint");
        foreach (PublicWorkDefinition work in works.All)
        {
            VBoxContainer entry = card.Column(0);
            if (session.State.Cult.Works.Contains(work.Kind))
            {
                Show(entry, session.Town.First(work.At), $"{work.Name}: done");
            }
            else
            {
                string cost = work.Supplies > 0 ? $"{work.Money.Dollars}, {work.Supplies} supplies" : work.Money.Dollars;
                entry.Action($"{work.Name} ({cost})", () => works.Fund(work.Kind), works.Refusal(work.Kind), work.Brings);
            }

            entry.Text(work.Brings, "Faint");
        }
    }

    private void Businesses(VBoxContainer into)
    {
        List<int> controlled = [.. session.State.Controlled];
        VBoxContainer money = into.Card();
        money.AddThemeConstantOverride("separation", 10);
        money.Heading($"Under your control: {controlled.Count}");
        if (controlled.Count == 0)
        {
            money.Text("Convert whoever runs a business or an office and it is yours. Click a building to see who that is.", "Faint");
        }

        foreach (int id in controlled)
        {
            Site site = session.Town.Sites[id];
            // What it gives sits close under its name, and apart from the next.
            VBoxContainer entry = money.Column(0);
            Show(entry, site, site.Type.Income > 0 ? $"{headquarters.NameOf(site)}: {site.Type.Income.Dollars} a day" : headquarters.NameOf(site));
            if (holdings.Gift(site.Kind) is string gift)
            {
                entry.Text(gift, "Faint");
            }
        }

        List<int> paying = [.. session.State.Cult.Protected.Except(controlled)];
        if (paying.Count > 0)
        {
            money.Heading("Paying for protection");
            foreach (int id in paying)
            {
                Site site = session.Town.Sites[id];
                Show(money, site, $"{site.Name}: {site.Type.Protection.Dollars} a day");
            }
        }
    }

    private void Unwon(VBoxContainer into)
    {
        List<(Site Site, Person Head)> open = [.. Unclaimed()];
        if (open.Count == 0)
        {
            return;
        }

        VBoxContainer card = into.Card();
        card.Heading($"Yet to be won: {open.Count}");
        foreach ((Site site, Person head) in open)
        {
            string earns = site.Type.Income > 0 ? $": {site.Type.Income.Dollars} a day" : string.Empty;
            string gift = holdings.Gift(site.Kind) is string given ? $" {given}" : string.Empty;
            string run = head.Known ? $"Run by {head.Name}." : "You have not met whoever runs it.";
            Show(card, site, $"{headquarters.NameOf(site)}{earns}", $"{run}{gift}");
        }
    }

    // The places somebody heads that are not yet the cult's, those that pay best first.
    private IEnumerable<(Site Site, Person Head)> Unclaimed()
        => session.State.People
            .Where(person => person.Owns >= 0 && !person.Gone && !session.State.Controlled.Contains(person.Owns))
            .Select(person => (Site: session.Town.Sites[person.Owns], Head: person))
            .OrderByDescending(entry => entry.Site.Type.Income)
            .ThenBy(entry => entry.Site.Id);

    private void Favours(VBoxContainer into)
    {
        List<PowerKind> powers = [.. holdings.Favours()];
        if (powers.Count == 0)
        {
            return;
        }

        VBoxContainer favours = into.Card();
        favours.Heading("Favors");
        foreach (PowerKind power in powers)
        {
            string words = power switch
            {
                PowerKind.ReleasePrisoners => holdings.Controls(SiteKind.PoliceStation) ? "Police: free the jailed" : "Police: free one prisoner",
                PowerKind.DropCharges => "Mayor: drop the charges",
                _ => "Clinic: heal the hurt",
            };
            favours.Action(words, () => holdings.Use(power), holdings.Refusal(power));
        }
    }

    private void Show(VBoxContainer into, Site site, string words, string tooltip = "")
        => into.Action(words, () =>
        {
            attention.PickSite(site.Id);
            attention.Watch(site.Entrance.Center);
        }, tooltip: tooltip).ClipText = true;

    private IEnumerable<Person> Jailed()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes);
}
