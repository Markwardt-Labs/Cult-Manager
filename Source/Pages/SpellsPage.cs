namespace Markwardt.CultManager;

/// <summary>
/// The page of the dark arts: how deep the prophet has gone, what the next depth demands, and their spells.
/// </summary>
internal interface ISpellsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SpellsPage(IGameSession session, ISorcery sorcery, IDarkArts arts, IMissionCatalog catalog, IMissionBoard board, IAttention attention, IShelf shelf, IBattlefield battlefield, IFlock flock, IGameClock clock) : ISpellsPage
{
    private readonly HashSet<int> chosen = [];
    private GameState? ticked;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Spells;

    /// <inheritdoc />
    public string Title => "Dark Arts";

    /// <inheritdoc />
    public string Aside => session.State.Cult.Relics.Contains(Relic.BlackCodex) ? $"Depth {session.State.Cult.DarkLevel}/{arts.Depths.Count}  {session.State.Cult.Essence}{Icon.Essence.Glyph}" : string.Empty;

    /// <inheritdoc />
    public string Signature()
    {
        Settle();
        CultState cult = session.State.Cult;
        return $"{cult.ReputationLevel}|{cult.Essence}|{cult.DarkLevel}|{cult.Relics.Count}|{attention.Aiming}|{string.Join(',', chosen.Order())}|{string.Join(',', Eligible().Select(person => $"{person.Id}{person.Rank}{person.Status(session.State.Minutes, person.Doing is null ? null : "At a duty")}"))}|{board.SacrificeRefusal([.. chosen])}|{board.Refusal(MissionKind.Offering)}|{board.Refusal(MissionKind.StealCodex)}|{string.Join(',', sorcery.All.Select(spell => sorcery.Refusal(spell.Kind) ?? "ok"))}";
    }

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        CultState cult = session.State.Cult;
        if (!cult.Relics.Contains(Relic.BlackCodex))
        {
            into.Note("No Black Codex yet.").Explain("You have only words and candles. The real thing is written in a book under Carnegie Library.");
            if (catalog.Get(MissionKind.StealCodex).ReputationLevel <= cult.ReputationLevel)
            {
                into.Small("Plan the theft", () => attention.Prepare(MissionKind.StealCodex, -1, board.Suggest(MissionKind.StealCodex)), board.Refusal(MissionKind.StealCodex));
            }

            return;
        }

        if (arts.Next is DarkDepth next)
        {
            if (catalog.Get(MissionKind.Offering).ReputationLevel <= cult.ReputationLevel)
            {
                Offering(into, next);
            }
            else
            {
                into.Note($"Next: {next.Name}, from level {catalog.Get(MissionKind.Offering).ReputationLevel}").Explain(next.Boon);
            }
        }

        List<SpellDefinition> spells = [.. sorcery.All.Where(spell => spell.Level <= cult.DarkLevel)];
        if (spells.Count > 0)
        {
            into.Section("Spells");
        }

        foreach (SpellDefinition spell in spells)
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row(6);
            top.AddChild(UiExtensions.Picture(shelf.Icon(spell.Kind), new Vector2(22, 22)));
            string effect = spell.Cooldown >= 60 ? $"{spell.Effect} Not again for {spell.Cooldown / 60:0.#} hours." : $"{spell.Effect} In a fight, not again for {Math.Ceiling(spell.Cooldown / clock.Rate)} seconds.";
            top.Line(spell.Name).Explain(effect);
            top.Tag($"{spell.Cost}{Icon.Essence.Glyph}", "Faint");
            top.Small(attention.Aiming == spell.Kind ? "Aiming" : "Cast", () => Use(spell), sorcery.Refusal(spell.Kind), effect);
        }
    }

    private void Offering(VBoxContainer into, DarkDepth next)
    {
        VBoxContainer card = into.Card();
        card.Section($"Next: {next.Name}").Explain(next.Boon);
        card.Note($"Demands {next.Price}", Palette.Gold).Explain("Those given are gone for good, the rest lose a little faith and the police take notice.");
        string? refusal = board.SacrificeRefusal([.. chosen]);
        HBoxContainer order = card.Row(6);
        int raised = chosen.Count(id => session.State.People[id].Rank >= Rank.Acolyte);
        order.Line($"Chosen {chosen.Count} of {next.Offerings}{(next.Acolytes > 0 ? $", {raised} raised" : string.Empty)}", "Value");
        order.Small("Make the offering", () =>
        {
            if (board.Sacrifice([.. chosen]) is null)
            {
                chosen.Clear();
            }
        }, refusal, "You lead them down yourself, after dark.");
        if (arts.Shortage is string shortage)
        {
            card.Note("Too few to give", Palette.Bad).Explain(shortage);
        }

        if (raised > 0)
        {
            card.Note("Those raised are gone for good with the rest.", Palette.Bad).Explain($"Raising cost {arts.Cost(Rank.Acolyte).Funds.AsFunds} {arts.Cost(Rank.Acolyte).Essence}{Icon.Essence.Glyph} for an Acolyte and {arts.Cost(Rank.HighPriest).Funds.AsFunds} {arts.Cost(Rank.HighPriest).Essence}{Icon.Essence.Glyph} for a High Priest.");
        }

        // Where a depth asks for the raised, they come first rather than at the foot of a long list.
        foreach (Person person in Eligible().OrderByDescending(person => next.Acolytes > 0 && person.Rank >= Rank.Acolyte))
        {
            string rank = person.Rank == Rank.Follower ? string.Empty : person.Rank == Rank.Acolyte ? ", Acolyte" : ", High Priest";
            string talents = string.Join("  ", Enum.GetValues<Skill>().Select(skill => $"{skill} {person.Level(skill)}"));
            CheckBox box = new() { Text = $"{person.Name} ({person.Title.ToLowerInvariant()}{rank}, {(int)person.Loyalty}%){(flock.Free(person) ? string.Empty : $": {person.Status(session.State.Minutes, person.Doing is null ? null : "At a duty").ToLowerInvariant()}")}", TooltipText = $"{person.Status(session.State.Minutes, person.Doing is null ? null : "At a duty")} Loyalty {(int)person.Loyalty}%. {talents}.", ButtonPressed = chosen.Contains(person.Id), FocusMode = Control.FocusModeEnum.None, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ThemeTypeVariation = "Tick" };
            int id = person.Id;
            if (chosen.Count >= next.Offerings && !chosen.Contains(id))
            {
                (box.Disabled, box.TooltipText) = (true, $"No more than {next.Offerings}.");
            }
            else if (!flock.Free(person) && !chosen.Contains(id))
            {
                box.Disabled = true;
            }

            box.Toggled += on =>
            {
                if (!on)
                {
                    chosen.Remove(id);
                }
                else if (chosen.Count < next.Offerings)
                {
                    chosen.Add(id);
                }
                else
                {
                    box.SetPressedNoSignal(false);
                }
            };
            card.AddChild(box);
        }
    }

    private void Use(SpellDefinition spell)
    {
        // A hex in a fight finds its own mark; outside one it must be pointed at somebody.
        if (spell.Aimed && (battlefield.Current is null || spell.Kind != SpellKind.Hex))
        {
            attention.Aim(spell.Kind);
        }
        else
        {
            sorcery.Cast(spell.Kind);
        }
    }

    private void Settle()
    {
        // Another game's choices must not be carried into this one.
        if (ticked != session.State)
        {
            chosen.Clear();
            ticked = session.State;
        }

        chosen.RemoveWhere(id => id >= session.State.People.Count || !arts.Eligible(session.State.People[id]));
    }

    // An officer is worth more to the cult alive than most, so is not first in line.
    private IEnumerable<Person> Eligible()
        => session.State.People.Where(arts.Eligible).OrderBy(person => person.Rank).ThenBy(person => person.Role == Role.Officer).ThenBy(person => person.Loyalty);
}
