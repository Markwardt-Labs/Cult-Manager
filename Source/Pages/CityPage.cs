namespace Markwardt.CultManager;

/// <summary>
/// The war for the city: its districts, the rival cults, the secret order and the raids on the valley.
/// </summary>
internal interface ICityPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class CityPage(IGameSession session, IAtlas atlas, IConquest conquest, IAttention attention) : ICityPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.City;

    /// <inheritdoc />
    public string Title => "The City";

    /// <inheritdoc />
    public string Aside => $"{conquest.Held}/{session.State.Conquest.Districts.Count} held";

    /// <inheritdoc />
    public string About => "The city is nine districts. Claim those nobody holds, break the rival cults in theirs, and in time find out who holds the city's leaders. A district whose holders are broken or gone can be claimed; what you hold brings in funds each day.";

    /// <inheritdoc />
    public string Signature()
    {
        ConquestState war = session.State.Conquest;
        CultState cult = session.State.Cult;
        string districts = string.Join(',', war.Districts.Select((district, index) => $"{district.Owner}{district.Broken}{conquest.Known(index)}{conquest.ClaimRefusal(index)}{conquest.RaidRefusal(index)}"));
        return $"{districts}|{conquest.ScoutRefusal()}|{conquest.PurgeRefusal()}|{string.Join(',', war.Rivals.Select(rival => $"{rival.Known}{rival.HomeKnown}{rival.Destroyed}{rival.Strength}"))}|{war.OrderKnown}{war.OrderBroken}|{war.Threat?.Day}|{cult.ReputationLevel}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        ConquestState war = session.State.Conquest;
        TownMap city = session.Town;
        ConquestPrice scout = conquest.Price(ConquestAct.Scout);
        HBoxContainer top = into.Row();
        top.Line("Look into your enemies", "Section").Explain("Send somebody with a talent for stealth to find out who else is in the city, where they come from and who holds its leaders. Once a day.");
        top.Small($"Look ({scout.Words()})", conquest.Scout, conquest.ScoutRefusal(), "The next thing found out: a rival cult, then where each comes from, then who holds the city's leaders.");

        if (war.Threat is Threat threat)
        {
            into.Note($"{atlas.Rivals[threat.Rival].Name} strike Pine Valley on day {threat.Day}", Palette.Bad).Explain("Go home from the world map and stand with those you left there.");
        }

        into.Section("Districts");
        for (int index = 0; index < war.Districts.Count; index++)
        {
            District(into, index, war.Districts[index], city.Quarters[index]);
        }

        List<(RivalCult Cult, RivalState State, int Index)> known = [.. atlas.Rivals.Select((cult, index) => (cult, war.Rivals[index], index)).Where(rival => rival.Item2.Known)];
        if (known.Count > 0)
        {
            into.Section("Rival cults");
        }

        foreach ((RivalCult cult, RivalState rival, int index) in known)
        {
            VBoxContainer card = into.Card();
            HBoxContainer row = card.Row();
            row.Line(cult.Name).Explain(cult.Blurb);
            row.Tag(rival.Destroyed ? "Finished" : $"Strength {rival.Strength}", rival.Destroyed ? "Section" : "Faint");
            if (!rival.Destroyed)
            {
                card.Note(rival.HomeKnown ? $"From {atlas.HomeOf(index).Name}: storm it from the world map" : "Where they come from is not known yet").Explain(rival.HomeKnown ? "Beating their host in their home town destroys the cult." : "Look into your enemies again once you are known well enough.");
            }
        }

        if (war.OrderKnown)
        {
            into.Section("The secret order");
            VBoxContainer card = into.Card();
            HBoxContainer row = card.Row();
            row.Line("Knights of the cathedral").Explain("They hold the old cathedral and, through it, the city's leaders. Nothing in the city is safe from them until the cathedral falls.");
            row.Tag(war.OrderBroken ? "Broken" : "Holding", war.OrderBroken ? "Section" : "Faint");
            if (!war.OrderBroken)
            {
                ConquestPrice price = conquest.Price(ConquestAct.Purge);
                card.Action($"Storm the cathedral: {price.Words()}", conquest.Purge, conquest.PurgeRefusal(), $"Your strongest, up to {price.Max} with you at their head, against the order's knights in their own cathedral. Needs {price.Team} free people.").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            }
        }
    }

    private void District(VBoxContainer into, int index, DistrictState district, Quarter quarter)
    {
        VBoxContainer card = into.Card();
        HBoxContainer row = card.Row(6);
        Button name = row.Link(quarter.Name, () =>
        {
            if (quarter.Seat >= 0)
            {
                attention.PickSite(quarter.Seat);
            }
        }, "Look at the heart of the district.");
        name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        string holder = conquest.Holder(index);
        string tag = district.Owner == Hold.Cult ? "Yours" : district.Broken ? "Guard broken" : holder;
        row.Tag(tag, district.Owner == Hold.Cult ? "Section" : "Faint");
        if (district.Owner == Hold.Cult)
        {
            return;
        }

        string? claim = conquest.ClaimRefusal(index);
        string? raid = conquest.RaidRefusal(index);
        ConquestPrice claiming = conquest.Price(ConquestAct.Claim);
        ConquestPrice raiding = conquest.Price(ConquestAct.Raid);
        HBoxContainer actions = card.Row(6);
        actions.Small($"Claim ({claiming.Words()})", () => conquest.Claim(index), claim, $"Hold the streets with {claiming.Team} free people so that the district answers to you. Needs {claiming.Team} free people.");
        if (district.Owner is Hold.Ashen or Hold.Tide or Hold.Gilded && conquest.Known(index))
        {
            actions.Small($"Fight them ({raiding.Words()})", () => conquest.Raid(index), raid, $"Your strongest, up to {raiding.Max} with you at their head, against {holder} in their own district. Win, and their guard on it is broken. Needs {raiding.Team} free people.");
        }
    }
}
