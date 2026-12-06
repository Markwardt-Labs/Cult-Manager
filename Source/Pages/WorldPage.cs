namespace Markwardt.CultManager;

/// <summary>
/// The world map: where the cult can go, and what it has claimed or means to storm.
/// </summary>
internal interface IWorldPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class WorldPage(IGameSession session, IAtlas atlas, ITravel travel, IConquest conquest) : IWorldPage
{
    private readonly Vector2 chartSize = new(300, 230);
    private Destination? chosen;

    /// <inheritdoc />
    public PageKind Kind => PageKind.World;

    /// <inheritdoc />
    public string Title => "The World";

    /// <inheritdoc />
    public string About => "Pine Valley, the city and the places between. Point at a name to read about it, and click it to choose it. Looking at a place and going to it are separate: you can look at either whenever you like. Only you, and the Acolytes and High Priests at your side, can travel; the rest of the faithful stay in the place they are in.";

    /// <inheritdoc />
    public string Signature()
    {
        ConquestState war = session.State.Conquest;
        Destination selected = Selected;
        return $"{selected}|{session.State.Locale}|{travel.Present(selected)}|{travel.Party}|{travel.ViewRefusal(selected)}|{travel.Refusal(selected)}|{conquest.OutpostRefusal(selected)}|{AssaultReason(selected)}|{string.Join(',', war.Claimed)}|{string.Join(',', war.Rivals.Select(rival => $"{rival.HomeKnown}{rival.Destroyed}{rival.Strength}"))}|{war.Threat?.Day}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        Destination selected = Selected;
        into.AddChild(Chart(selected));
        Waypoint place = atlas.Get(selected);
        VBoxContainer card = into.Card();
        HBoxContainer top = card.Row();
        top.Line(place.Name, "Section");
        if (place.Kind is WaypointKind.Home or WaypointKind.City)
        {
            if (travel.Present(selected))
            {
                top.Tag("You are here", "Faint");
            }
            else if (Here(selected))
            {
                top.Tag("Looking at it", "Faint");
            }
        }

        card.Note(place.Blurb);
        ConquestState war = session.State.Conquest;
        switch (place.Kind)
        {
            case WaypointKind.Home or WaypointKind.City:
                if (!Here(selected))
                {
                    card.Action("Look at it", () => travel.View(selected), travel.ViewRefusal(selected), "Shows the place on screen as it stands, with nobody sent there. The place you leave stands still until you look at it again.").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                }

                if (!travel.Present(selected))
                {
                    Button go = card.Action($"Go there ({place.Hours} hours)", () => travel.Go(selected), travel.Refusal(selected), "You go yourself, and the Acolytes and High Priests you have called to your side with you. The rest of the faithful stay where they are until you are back.");
                    go.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    card.Note($"{travel.Party} of the faithful at your side go too").Explain("Only Acolytes and High Priests travel, and only as many as the other end has room for. Call followers from the action list first to bring them.");
                }

                break;
            case WaypointKind.Outpost:
                if (war.Claimed.Contains(selected))
                {
                    card.Note($"Yours. It sends in {place.Yield} each day.", Palette.Good);
                }
                else
                {
                    string price = $"{place.Funds.AsFunds} and {place.Supplies}{Icon.Supplies.Glyph}";
                    card.Action($"Claim it: {price} ({place.Hours * 2} hours there and back)", () => conquest.Outpost(selected), conquest.OutpostRefusal(selected), $"You go yourself, put the place in order and leave it in the hands of somebody trusted. It then sends in {place.Yield} each day for good.").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                }

                break;
            default:
                RivalTown(card, place);
                break;
        }

        if (war.Threat is Threat threat)
        {
            into.Note($"{atlas.Rivals[threat.Rival].Name} strike Pine Valley on day {threat.Day}", Palette.Bad).Explain("Go home and stand with those you left there: otherwise they hold it alone.");
        }
    }

    private Destination Selected
        => chosen is Destination picked && Visible(picked) ? picked : session.State.Locale == Locale.City ? Destination.PineValley : Destination.City;

    private bool Here(Destination destination)
        => destination switch
        {
            Destination.PineValley => session.State.Locale == Locale.Valley,
            Destination.City => session.State.Locale == Locale.City,
            _ => false,
        };

    // The home town of a rival shows on the map once the cult has found where it is.
    private bool Visible(Destination destination)
        => atlas.Get(destination) is { Kind: WaypointKind.RivalTown } town ? session.State.Conquest.Rivals[town.Rival].HomeKnown : true;

    private string? AssaultReason(Destination destination)
        => atlas.Get(destination) is { Kind: WaypointKind.RivalTown } town ? conquest.AssaultRefusal(town.Rival) : null;

    private void RivalTown(VBoxContainer card, Waypoint place)
    {
        RivalState rival = session.State.Conquest.Rivals[place.Rival];
        RivalCult cult = atlas.Rivals[place.Rival];
        if (rival.Destroyed)
        {
            card.Note($"{cult.Name} are finished.", Palette.Good);
            return;
        }

        card.Note($"{cult.Name}: strength {rival.Strength}").Explain(cult.Blurb);
        ConquestPrice price = conquest.Price(ConquestAct.Assault);
        card.Action($"Storm it: {price.Words()}", () => conquest.Assault(place.Rival), conquest.AssaultRefusal(place.Rival), $"Your strongest, up to {price.Max} with you at their head, march on {place.Name} and meet their host on the road. Win, and the cult is destroyed and the districts it held in the city fall open. Needs {price.Team} free people.").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
    }

    private Control Chart(Destination selected)
    {
        Control chart = new() { CustomMinimumSize = chartSize, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        List<Waypoint> shown = [.. atlas.All.Where(waypoint => Visible(waypoint.Destination))];
        Waypoint valley = atlas.Get(Destination.PineValley);
        Waypoint city = atlas.Get(Destination.City);
        chart.Draw += () =>
        {
            chart.DrawRect(new Rect2(Vector2.Zero, chartSize), new Color(0.13f, 0.1f, 0.09f));
            chart.DrawRect(new Rect2(Vector2.Zero, chartSize), Palette.Gold with { A = 0.5f }, false, 2);
            foreach (Waypoint waypoint in shown)
            {
                Waypoint from = waypoint.Kind == WaypointKind.RivalTown ? city : valley;
                if (waypoint.Destination != from.Destination)
                {
                    chart.DrawDashedLine(from.Spot * chartSize, waypoint.Spot * chartSize, Palette.Faint with { A = 0.6f }, 1.5f, 5);
                }
            }

            chart.DrawDashedLine(valley.Spot * chartSize, city.Spot * chartSize, Palette.Gold with { A = 0.8f }, 2, 6);
            foreach (Waypoint home in new[] { valley, city }.Where(home => travel.Present(home.Destination)))
            {
                chart.DrawCircle((home.Spot * chartSize) - new Vector2(0, 18), 3, Palette.Gold);
            }
        };

        foreach (Waypoint waypoint in shown)
        {
            Destination target = waypoint.Destination;
            Color color = waypoint.Kind switch
            {
                WaypointKind.Home or WaypointKind.City => Palette.Gold,
                WaypointKind.Outpost => session.State.Conquest.Claimed.Contains(target) ? Palette.Good : Palette.Faint,
                _ => session.State.Conquest.Rivals[waypoint.Rival].Destroyed ? Palette.Faint : Palette.Bad,
            };
            Button marker = new() { Text = target == selected ? "[" + Initial(waypoint) + "]" : Initial(waypoint), TooltipText = $"{waypoint.Name}: {waypoint.Blurb}".Wrapped, FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(34, 24), Position = (waypoint.Spot * chartSize) - new Vector2(17, 12) };
            marker.AddThemeColorOverride("font_color", color);
            marker.AddThemeColorOverride("font_hover_color", Colors.White);
            marker.Pressed += () => chosen = target;
            chart.AddChild(marker);
            float labelLeft = Math.Clamp((waypoint.Spot.X * chartSize.X) - 45, 0, chartSize.X - 90);
            Label name = new() { Text = waypoint.Name, MouseFilter = Control.MouseFilterEnum.Ignore, ThemeTypeVariation = "Faint", HorizontalAlignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(90, 0), Position = new Vector2(labelLeft, (waypoint.Spot.Y * chartSize.Y) + 12) };
            chart.AddChild(name);
        }

        return chart;
    }

    private string Initial(Waypoint waypoint)
        => waypoint.Kind switch
        {
            WaypointKind.Home => "V",
            WaypointKind.City => "C",
            WaypointKind.Outpost => "o",
            _ => "x",
        };
}
