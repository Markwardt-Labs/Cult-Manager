namespace Markwardt.CultManager;

/// <summary>
/// The page of the dark arts: how deep the prophet has gone, what the next depth demands, and their spells.
/// </summary>
internal interface ISpellsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SpellsPage(IGameSession session, ISorcery sorcery, IDarkArts arts, IMissionCatalog catalog, IMissionBoard board, IAttention attention, IShelf shelf, IBattlefield battlefield, IFlock flock) : ISpellsPage
{
    private readonly HashSet<int> chosen = [];
    private GameState? ticked;

    /// <inheritdoc />
    public PageKind Kind => PageKind.Spells;

    /// <inheritdoc />
    public string Title => "Dark Arts";

    /// <inheritdoc />
    public string Aside => session.State.Cult.Relics.Contains(Relic.BlackCodex) ? $"Depth {session.State.Cult.DarkLevel}/{arts.Depths.Count}, essence {session.State.Cult.Essence}" : string.Empty;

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
            into.Note("You have only words and candles. The real thing is written in a book under Carnegie Library.");
            if (catalog.Get(MissionKind.StealCodex).ReputationLevel <= cult.ReputationLevel)
            {
                into.Small("Plan the theft", () => attention.Prepare(MissionKind.StealCodex, -1, board.Suggest(MissionKind.StealCodex)), board.Refusal(MissionKind.StealCodex));
            }

            return;
        }

        if (arts.Next is DarkDepth next && catalog.Get(MissionKind.Offering).ReputationLevel <= cult.ReputationLevel)
        {
            Offering(into, next);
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
            top.Line(spell.Name);
            top.Tag($"{spell.Cost} essence", "Faint");
            top.Small(attention.Aiming == spell.Kind ? "Aiming" : "Cast", () => Use(spell), sorcery.Refusal(spell.Kind));
            card.Note(spell.Effect);
        }
    }

    private void Offering(VBoxContainer into, DarkDepth next)
    {
        VBoxContainer card = into.Card();
        card.Section($"Next: {next.Name}");
        card.Note(next.Boon);
        card.Note($"Demands {next.Price}. Those given are gone for good, the rest lose a little faith and the police take notice.", Palette.Gold);
        string? refusal = board.SacrificeRefusal([.. chosen]);
        HBoxContainer order = card.Row(6);
        order.Line($"Chosen {chosen.Count} of {next.Offerings}", "Value");
        order.Small("Make the offering", () =>
        {
            if (board.Sacrifice([.. chosen]) is null)
            {
                chosen.Clear();
            }
        }, refusal, "You lead them down yourself, after dark.");
        // What is demanded is already said above, so only other obstacles are worth a line. Whatever would stop it
        // whoever were chosen, such as the hour, is told before the choosing.
        if (refusal?.StartsWith("Choose ", StringComparison.Ordinal) == true)
        {
            refusal = board.Refusal(MissionKind.Offering);
        }

        if (refusal is not null)
        {
            card.Note(refusal);
        }

        if (arts.Shortage is string shortage)
        {
            card.Note(shortage, Palette.Bad);
        }

        // Where a depth asks for the raised, they come first rather than at the foot of a long list.
        foreach (Person person in Eligible().OrderByDescending(person => next.Acolytes > 0 && person.Rank >= Rank.Acolyte))
        {
            string rank = person.Rank == Rank.Follower ? string.Empty : person.Rank == Rank.Acolyte ? ", Acolyte" : ", High Priest";
            CheckBox box = new() { Text = $"{person.Name} ({person.Title.ToLowerInvariant()}{rank}){(flock.Free(person) ? string.Empty : $": {person.Status(session.State.Minutes, person.Doing is null ? null : "At a duty").ToLowerInvariant()}")}", TooltipText = person.Status(session.State.Minutes, person.Doing is null ? null : "At a duty"), ButtonPressed = chosen.Contains(person.Id), FocusMode = Control.FocusModeEnum.None, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ThemeTypeVariation = "Tick" };
            int id = person.Id;
            if (chosen.Count >= next.Offerings && !chosen.Contains(id))
            {
                (box.Disabled, box.TooltipText) = (true, $"No more than {next.Offerings}.");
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
