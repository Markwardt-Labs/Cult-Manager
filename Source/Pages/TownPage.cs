namespace Markwardt.CultManager;

/// <summary>
/// The page about the cult's hold on the town: law, businesses, officials and propaganda.
/// </summary>
internal interface ITownPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class TownPage(IGameSession session, IAttention attention, IHoldings holdings, IUnlocks unlocks, IHeadquarters headquarters, IPoliceWork police, IPublicWorks works, IDailyRound daily) : ITownPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Town;

    /// <inheritdoc />
    public string Title => "The Town";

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
            officials.Section("In your pocket").Explain("Each official you hold helps on Election Day.");
            foreach (int id in cult.Blackmailed)
            {
                Person official = session.State.People[id];
                officials.Link(official.Name, () =>
                {
                    attention.PickPerson(official.Id);
                    attention.Watch(official.Id);
                }, "Find them.");
            }
        }

        if (cult.Patron != Patron.None)
        {
            into.Card().Text($"Sworn to the {cult.Patron.Title}.").Explain(cult.Patron.Effect);
        }
    }

    private void Law(VBoxContainer into)
    {
        double heat = session.State.Cult.Heat;
        VBoxContainer law = into.Card();
        string wariness = session.State.Wariness == Wariness.Ordinary ? string.Empty : $" This is a {session.State.Wariness.ToString().ToLowerInvariant()} town.";
        Figured(law.Meter(heat, $"{(int)heat}{Icon.Heat.Glyph}")).Explain($"Police attention. {(heat < police.Watchful ? "They are not much interested in you yet." : "The higher it is, the harder they come at you.")}{wariness}");
        if (heat >= police.Watchful)
        {
            law.Note(Danger(), Palette.Gold);
        }

        foreach (Person person in Jailed())
        {
            law.Note($"{person.Name}: {person.Status(session.State.Minutes).ToLowerInvariant()}", Palette.Bad);
        }
    }

    // The outline that sets words off against a bar would be drawn heavily around an icon too.
    private ProgressBar Figured((ProgressBar Bar, Label Words) meter)
    {
        meter.Words.ThemeTypeVariation = "Value";
        return meter.Bar;
    }

    private string Danger()
        => session.State.Cult.Heat < police.Raiding || police.NextRaid is not int day ? "Detectives are making arrests"
            : day == session.State.Day ? $"Raid due {police.RaidHour}:00 tonight"
            : day == session.State.Day + 1 ? $"Raid due {police.RaidHour}:00 tomorrow"
            : $"Raid due {police.RaidHour}:00 on day {day}";

    private void Hearts(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        int voices = session.State.Voices;
        VBoxContainer hearts = into.Card();
        Figured(hearts.Meter(session.State.Support, $"{(int)session.State.Support}%{Icon.Support.Glyph}")).Explain($"Town support. It decides Election Day, where less than half counts against you. Billboards, good works, campaigns and rallies raise it.");
        if (voices > 0 || cult.Billboards.Count > 0)
        {
            Label owned = hearts.Note($"Voices {voices}/2, billboards {cult.Billboards.Count}/4");
            if (voices < 2)
            {
                owned.Explain("With both the radio and the paper, campaigns work much harder.");
            }
        }

        if (cult.ElectionWon)
        {
            hearts.Note("The mayor is yours").Explain($"{Icon.Heat.Glyph} fades faster.");
        }

        if (voices > 0)
        {
            VBoxContainer air = into.Card();
            air.Section("On the air").Explain($"A campaign works hour by hour and costs {daily.CampaignCost.AsFunds} for any day it airs.");
            GridContainer campaigns = air.Grid(4);
            foreach ((Campaign campaign, string name, string words) in new[]
            {
                (Campaign.Hope, "Hope", $"Hope: wins hearts fastest. {daily.CampaignCost.AsFunds} for any day it airs."),
                (Campaign.Fear, "Fear", $"Fear: slower, police hit softer in fights. {daily.CampaignCost.AsFunds} for any day it airs."),
                (Campaign.Order, "Order", $"Order: slower, calms the police. {daily.CampaignCost.AsFunds} for any day it airs."),
                (Campaign.None, "Silence", "Nothing on the air, and nothing paid."),
            })
            {
                Button button = campaigns.Small(name, () => cult.Campaign = campaign, tooltip: words);
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                button.ThemeTypeVariation = cult.Campaign == campaign ? "SmallChosen" : "Small";
            }
        }
    }

    private void Works(VBoxContainer into)
    {
        VBoxContainer card = into.Card();
        card.Section("Good works").Explain($"Paid for once. Everyone outside the cult thinks {works.Goodwill} better of you for each.");
        foreach (PublicWorkDefinition work in works.All)
        {
            HBoxContainer row = card.Row(6);
            if (session.State.Cult.Works.Contains(work.Kind))
            {
                Show(row, session.Town.First(work.At), $"{work.Name}: done", work.Brings);
            }
            else
            {
                row.Line(work.Name, "Value").Explain(work.Brings);
                string cost = work.Supplies > 0 ? $"{work.Funds.AsFunds}  {work.Supplies}{Icon.Supplies.Glyph}" : work.Funds.AsFunds;
                row.Small(cost, () => works.Fund(work.Kind), works.Refusal(work.Kind), work.Brings);
            }
        }
    }

    private void Businesses(VBoxContainer into)
    {
        List<int> controlled = [.. session.State.Controlled];
        VBoxContainer funds = into.Card();
        funds.Section($"Under your control: {controlled.Count}").Explain("Convert whoever runs a business or an office and it is yours. Click a building to see who that is.");

        foreach (int id in controlled)
        {
            Site site = session.Town.Sites[id];
            Listed(funds, site, headquarters.NameOf(site), site.Type.Income > 0 ? $"{site.Type.Income.AsFunds} a day" : string.Empty, holdings.Gift(site.Kind) ?? string.Empty);
        }

        List<int> paying = [.. session.State.Cult.Protected.Except(controlled)];
        if (paying.Count > 0)
        {
            funds.Section("Paying for protection");
            foreach (int id in paying)
            {
                Site site = session.Town.Sites[id];
                Listed(funds, site, site.Name, $"{site.Type.Protection.AsFunds} a day", string.Empty);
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
        card.Section($"Yet to be won: {open.Count}");
        foreach ((Site site, Person head) in open)
        {
            string earns = site.Type.Income > 0 ? $"{site.Type.Income.AsFunds} a day" : string.Empty;
            string gift = holdings.Gift(site.Kind) is string given ? $" {given}" : string.Empty;
            string run = head.Known ? $"Run by {head.Name}." : "You have not met whoever runs it.";
            Listed(card, site, headquarters.NameOf(site), earns, $"{run}{gift}");
        }
    }

    // A place on a line of its own with what it brings at the far end.
    private void Listed(VBoxContainer into, Site site, string name, string figure, string tooltip)
    {
        HBoxContainer row = into.Row(6);
        Show(row, site, name, tooltip);
        if (figure.Length > 0)
        {
            row.Tag(figure, "Faint");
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
        favours.Section("Favors");
        HFlowContainer offered = favours.Flow();
        foreach (PowerKind power in powers)
        {
            string words = power switch
            {
                PowerKind.ReleasePrisoners => holdings.Controls(SiteKind.PoliceStation) ? "Police: free the jailed" : "Police: free one prisoner",
                PowerKind.DropCharges => "Mayor: drop the charges",
                PowerKind.Retraction => "Paper: print a retraction",
                PowerKind.Broadcast => "Radio: air your word",
                PowerKind.FoodDrive => "Supermarket: hold a food drive",
                PowerKind.Records => "Library: pull the files",
                PowerKind.Blessing => "Church: bless the faithful",
                _ => "Clinic: heal the hurt",
            };
            string effect = power switch
            {
                PowerKind.ReleasePrisoners => holdings.Controls(SiteKind.PoliceStation) ? $"Sets every one of yours free. Not again for {Waits(power)}." : $"Sets one of yours free. Not again for {Waits(power)}.",
                PowerKind.DropCharges or PowerKind.Retraction => $"{Icon.Heat.Glyph} falls by {holdings.Relief}. Not again for {Waits(power)}.",
                PowerKind.Broadcast => $"The whole town thinks better of you. Not again for {Waits(power)}.",
                PowerKind.FoodDrive => $"{holdings.DriveSupplies}{Icon.Supplies.Glyph} at once. Not again for {Waits(power)}.",
                PowerKind.Records => $"Finds out about {holdings.RecordsFound} more strangers. Not again for {Waits(power)}.",
                PowerKind.Blessing => $"Every follower is {holdings.Blessed} more loyal. Not again for {Waits(power)}.",
                _ => $"Heals everybody laid up. Not again for {Waits(power)}.",
            };
            offered.Small(words, () => holdings.Use(power), holdings.Refusal(power), effect);
        }
    }

    private string Waits(PowerKind power)
        => holdings.Days(power) == 1 ? "a day" : $"{holdings.Days(power)} days";

    private void Show(HBoxContainer into, Site site, string words, string tooltip)
        => into.Link(words, () =>
            {
                attention.PickSite(site.Id);
                attention.Watch(site.Entrance.Center);
            }, tooltip);

    private IEnumerable<Person> Jailed()
        => session.State.People.Where(person => (person.IsFollower || person.IsProphet) && person.JailedUntil > session.State.Minutes);
}
