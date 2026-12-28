using System.Collections.Immutable;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// An immutable capture of which incarnation was selected, not just its object id.
internal sealed record AbilityCardReference(Card Card, int Area, int Incarnation)
{
    /// <summary>The physical card while it is the copy that was captured, wherever it lies; a villain's next stage for a villain.</summary>
    internal Card? Resolve(World world, Card source, string name)
    {
        if (Incarnation < 0 || Area < 0)
            throw new RulesNotImplementedException($"'{source.FaceId}' continuation has no {name} provenance");
        if (Card.Incarnation != Incarnation) return null;
        if (DeckTypes.IsInPlay(Card.Area.Type)
            || !CardKinds.IsVillain(EffectiveCards.Kind(Card, world.Facts))
            || !world.Areas.Any(area => area.Id == Area && area.Type == DeckType.VillainArea))
            return Card;

        // rr:villain-defeat.3.1: same-title stages are "the same character".
        // Incarnation provenance above still prevents following a reentered copy.
        var stages = Successors(world)
            .Where(candidate => CardKinds.IsVillain(EffectiveCards.Kind(candidate, world.Facts))
                && string.Equals(world.Facts.Title(Card.FaceId), world.Facts.Title(candidate.FaceId),
                    StringComparison.Ordinal)).ToArray();
        return stages.Length switch
        {
            0 => null,
            1 => stages[0],
            _ => throw new RulesNotImplementedException("a chosen villain has multiple same-title replacement stages"),
        };
    }

    /// <summary>The card this reference names now, or null when it names nothing.</summary>
    /// <remarks>
    /// rr:leaves-play.1: a card that leaves play and returns is "a new copy of the card". A
    /// reference captured in play names nothing once its card is out of play or is a later copy;
    /// a villain's next stage is still that character (rr:villain-defeat.3.1). A reference captured
    /// outside play follows the physical card until it enters play, which no rule makes a new
    /// copy before then. A name, a trigger role and a receipt card are read this way.
    /// <c>chosen</c> is read by <see cref="Resolve"/>, which follows the card out of play so a
    /// condition can read what it was; that difference is ours (docs/card-dsl.md, "Choice bindings").
    /// </remarks>
    internal Card? Current(World world, Card source, string name) =>
        Resolve(world, source, name) is { } card
        && (DeckTypes.IsInPlay(card.Area.Type) || !DeckTypes.IsInPlay(world.Areas[Area].Type))
            ? card : null;

    private Card[] Successors(World world)
    {
        if (world.EncounterTopology is { } topology)
        {
            var group = topology.Groups.SingleOrDefault(group => group.Stages.Contains(Card))
                ?? throw new RulesNotImplementedException("a chosen villain has no configured stage lineage");
            return group.CurrentVillain is { } current && current.Area.Id == Area ? [current] : [];
        }
        return world.Areas.Where(area => area.Id == Area && area.Type == DeckType.VillainArea)
            .SelectMany(area => area.Cards)
            .ToArray();
    }
}
