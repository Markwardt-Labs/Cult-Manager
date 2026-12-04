namespace Markwardt.CultManager;

/// <summary>
/// The page of the dark arts.
/// </summary>
internal interface ISpellsPage : ISidePage;

/// <inheritdoc />
[ExcludeFromCodeCoverage]
internal sealed class SpellsPage(IGameSession session, ISorcery sorcery, IAttention attention, IShelf shelf, IBattlefield battlefield) : ISpellsPage
{
    /// <inheritdoc />
    public PageKind Kind => PageKind.Spells;

    /// <inheritdoc />
    public string Signature()
        => $"{session.State.Cult.Essence}|{attention.Aiming}|{string.Join(',', sorcery.All.Select(spell => sorcery.Refusal(spell.Kind) ?? "ok"))}";

    /// <inheritdoc />
    public void Build(VBoxContainer into)
    {
        into.Heading("The Dark Arts");
        if (!session.State.Cult.Relics.Contains(Relic.BlackCodex))
        {
            into.Text("You have only words and pamphlets. Something older is written down somewhere.", "Faint");
            return;
        }

        into.Text($"Essence: {session.State.Cult.Essence}", "Faint");
        foreach (SpellDefinition spell in sorcery.All.Where(spell => spell.Stage <= session.State.Cult.Stage))
        {
            VBoxContainer card = into.Card();
            HBoxContainer top = card.Row();
            top.AddChild(UiExtensions.Picture(shelf.Icon(spell.Kind), new Vector2(28, 28)));
            top.Text($"{spell.Name} ({spell.Cost})", "Heading");
            top.Action(attention.Aiming == spell.Kind ? "Aiming" : "Cast", () => Use(spell), sorcery.Refusal(spell.Kind));
            card.Text(spell.Effect, "Faint");
        }
    }

    private void Use(SpellDefinition spell)
    {
        // A hex in a fight finds its own mark; outside one it must be pointed at somebody.
        if (spell.Aimed && battlefield.Current is null)
        {
            attention.Aim(spell.Kind);
        }
        else
        {
            sorcery.Cast(spell.Kind);
        }
    }
}
