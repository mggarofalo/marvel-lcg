using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Content.Tests.Soundness;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>The <c>statusCards</c> area of <c>select</c>: the status cards on the characters in play.</summary>
public sealed class StatusCardsAreaSelectionTests
{
    private static readonly AbilityCardFilter StatusCards = new([]) { Areas = [AbilitySearchArea.StatusCards] };

    [Fact]
    [Rule("rr:status-cards")]
    public void TheAreaHoldsEveryStatusCardOnACharacterInPlayAndNoOtherCard()
    {
        // rr:status-cards: "take a status card of the specified type from the pool and place it on
        // that character." The order is ours: the order the cards were made.
        var (_, world) = Playing(_ => { }, heroes: ["spider_man", "captain_marvel"], abilities: AuthoredCards.Runner());
        var source = world.Seats[0].IdentityCard;
        var context = new AbilityQueryContext(world, source, new Occurrence(0, []), 0, source.Incarnation, null, null, null, []);
        Assert.Empty(AbilityCardFilters.Live(StatusCards, context));

        var stunned = Statuses.Give(world, world.Seats[1].IdentityCard, Statuses.Stunned);
        var tough = Statuses.Give(world, world.TheCardIn(DeckType.VillainArea)!, Statuses.Tough);

        var selected = AbilityCardFilters.Live(StatusCards, context);
        Assert.Equal([stunned, tough], selected);
        Assert.Equal(StatusReplacement.Candidates(world), selected);
        // No card in play is a status card, and no status card is among the cards in play.
        Assert.DoesNotContain(selected, card => DeckTypes.IsInPlay(card.Area.Type));
        Assert.Empty(AbilityCardFilters.Live(new AbilityCardFilter([]), context).Intersect(selected));
    }

    [Theory]
    [InlineData("""{"moveCard":{"cards":{"select":{"in":"statusCards"}},"to":"removedFromGame"}}""", "no action takes one")]
    [InlineData("""{"search":{"in":"statusCards","for":{"kind":"upgrade"},"then":{"moveCard":{"cards":"chosen","to":"yourHand"}}}}""", "is not a supported search area")]
    [InlineData("""{"chooseCard":{"from":{"select":{"in":["statusCards","yourHand"],"kind":"hero"}},"effect":{"discard":"chosen"}}}""", "are not selected outside play")]
    public void TheAreaIsReadOnlyByASelectionAndItsCardsAreNotTaken(string effect, string refusal)
    {
        var failure = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains(refusal, failure.Message, StringComparison.Ordinal);
    }
}
