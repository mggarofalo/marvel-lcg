using System.Text.Json;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

// Synthetic boards: each places cards that share a printed title and asks which of them the
// title criterion of select refers to. They admit no scenario to the runtime.
public sealed class TitleCriterionReferenceTests
{
    private static readonly CardCatalog Cards = CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:referential-ability.step.1")]
    [Fact]
    public void ASourceInPlayHoldingTheTitleIsTheOnlyCardItsTitleNames()
    {
        // "The card on which the referential ability is printed." The ally She-Hulk and the
        // identity share the title; the ally's own ability names the ally.
        var world = Board("01019a");
        var ally = Player(world, "10013", DeckType.AlliesArea);
        Assert.Equal([ally], Selected(world, ally, "She-Hulk"));
    }

    [Rule("rr:referential-ability.step.1")]
    [Rule("rr:in-play-and-out-of-play.4")]
    [Fact]
    public void ASourceOutOfPlayIsNoCandidateSoTheNextCriterionDecides()
    {
        // Only a card in play is a candidate of a selection over play. The event-like source in
        // hand holds the title and cannot be selected; its player cards in play are (step 3).
        var world = Board("01019a");
        var held = world.CreateCard("10013", world.AreaOf(DeckType.HandsArea, PlayArea.Of(0), cardOwner: 0));
        var inPlay = Player(world, "10013", DeckType.AlliesArea);
        Assert.Equal(Ids([world.Seats[0].IdentityCard, inPlay]), Ids(Selected(world, held, "She-Hulk")));
    }

    [Rule("rr:referential-ability.step.2")]
    [Fact]
    public void ACardOfTheSameIdentityOutranksAnotherPlayerCardOfThatTitle()
    {
        // "Cards associated with the same identity, including: The identity card". Superhuman
        // Strength is She-Hulk's; its "She-Hulk" is the identity, not the basic ally.
        var world = Board("01019a");
        var source = Player(world, "01028", DeckType.UpgradesArea);
        Player(world, "10013", DeckType.AlliesArea);
        Assert.Equal([world.Seats[0].IdentityCard], Selected(world, source, "She-Hulk"));
    }

    [Rule("rr:referential-ability.step.2")]
    [Rule("rr:identity.2")]
    [Fact]
    public void ATitleOnTheIdentitysOtherFaceNamesNoCardRatherThanALowerCriterion()
    {
        // The identity holds both faces' titles. With Jennifer Walters showing, the higher
        // criterion still decides, and the unrelated ally is not reached.
        var world = Board("01019b");
        var source = Player(world, "01028", DeckType.UpgradesArea);
        Player(world, "10013", DeckType.AlliesArea);
        Assert.Empty(Selected(world, source, "She-Hulk"));
    }

    [Rule("rr:referential-ability.step.3")]
    [Fact]
    public void ACardsTitleNamesOnlyCardsOfItsOwnSide()
    {
        // "Player cards (if the ability is on a player card) or encounter cards (if the ability
        // is on an encounter card)." Two allies and a minion are titled Spider-Man.
        var world = Board("01010a");
        var source = Player(world, "01006", DeckType.SupportsArea);
        var first = Player(world, "04045", DeckType.AlliesArea);
        var second = Player(world, "13019", DeckType.AlliesArea);
        var minion = world.CreateCard("56180", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));

        Assert.Equal(Ids([first, second]), Ids(Selected(world, source, "Spider-Man")));
        Assert.Equal([minion], Selected(world, villain, "Spider-Man"));
    }

    [Rule("rr:referential-ability")]
    [Fact]
    public void TheOtherCriteriaOfTheSelectionApplyToTheCardsTheTitleRefersTo()
    {
        // "that ability refers only to the card(s) that match the criteria highest in this
        // list": the list is applied to the title first. A player card asking for a minion of a
        // title its own side shares finds none. That order is ours; the rule speaks of the title.
        var world = Board("01010a");
        var source = Player(world, "01006", DeckType.SupportsArea);
        Player(world, "04045", DeckType.AlliesArea);
        world.CreateCard("56180", world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0)));
        var minions = new AbilityCardFilter([CardKind.Minion]) { Title = "Spider-Man" };
        Assert.Empty(AbilityCardFilters.Live(minions, Context(world, source)));
    }

    [Rule("rr:referential-ability")]
    [Fact]
    public void ASelectionOutsidePlayComparesTheTitleAlone()
    {
        // The list ranks cards "in the game" that an ability can refer to in play. A search of a
        // discard pile by title is ours to read, and reads the title: the identity in play does
        // not hide the ally of its title in the pile.
        var world = Board("01001a");
        var source = Player(world, "01006", DeckType.SupportsArea);
        var discarded = world.CreateCard("04045", world.AreaOf(DeckType.DiscardPile, PlayArea.Of(0), cardOwner: 0));
        var filter = new AbilityCardFilter([]) { Title = "Spider-Man", Areas = [AbilitySearchArea.YourDiscardPile] };
        Assert.True(filter.OutOfPlay);
        Assert.Equal([discarded], AbilityCardFilters.Live(filter, Context(world, source)));
    }

    [Fact]
    public void ACardWithAProfileIsNamedByItsProfilesTitleWhileNoOtherCardSharesIt()
    {
        // No rule ranks a card whose printed identity is hidden; the engine raises rather than
        // guess once two cards hold the title.
        var world = Board("01001a");
        var source = Player(world, "01006", DeckType.SupportsArea);
        world.CreateCard("01101", world.Seats[0].Deck);
        world.CreateCard("01103", world.Seats[0].Deck);
        var drone = FacedownMinions.EngageTop(world, 0, AuthoredCards.DroneProfile, "test", "Engage", [])!;
        string title = AuthoredCards.DroneProfile.Title;
        Assert.Equal([drone], Selected(world, source, title));

        FacedownMinions.EngageTop(world, 0, AuthoredCards.DroneProfile, "test", "Engage", []);
        Assert.Contains("profile", Assert.Throws<RulesNotImplementedException>(() => Selected(world, source, title)).Message);
    }

    [Rule("rr:referential-ability.step.1")]
    [Fact]
    public void AProjectedBoardRanksTheCardsItHoldsInPlay()
    {
        // Once a projected step takes the source out of play it is no candidate, and the title
        // refers to the cards the projection still holds.
        var world = Board("01019a");
        var ally = Player(world, "10013", DeckType.AlliesArea);
        var context = Admission(world, ally).Context;
        var filter = new AbilityCardFilter([]) { Title = "She-Hulk" };
        var state = new AreaProjectionState(context);
        Assert.Equal([ally], AbilityCardFilters.Projected(filter, state, context));

        state.Departed.Add(ally.ObjectId);
        Assert.Equal([world.Seats[0].IdentityCard], AbilityCardFilters.Projected(filter, state, context));
    }

    [Rule("rr:referential-ability.step.3")]
    [Fact]
    public void ATraceRanksTheCardsItHoldsInPlay()
    {
        // The minion the trace engages shares the villain-side title with no card in play, so
        // an encounter card's title names it; the ally of that title is on the other side.
        var world = Board("01010a");
        var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
        var ally = Player(world, "04045", DeckType.AlliesArea);
        var minion = world.CreateCard("56180", world.AreaOf(DeckType.EncounterDeck));
        var filter = new AbilityCardFilter([]) { Title = "Spider-Man" };
        var scope = Admission(world, villain);

        var before = new AbilitySelectorTraceContext(villain.ObjectId, scope, [], [], [], []);
        Assert.True(AbilityCardFilterTraces.TraceMatches(filter, ally, before));
        Assert.False(AbilityCardFilterTraces.TraceMatches(filter, minion, before));

        var engaged = new AbilitySelectorTraceContext(villain.ObjectId, scope, [], [], [], new() { [minion.ObjectId] = 0 });
        Assert.True(AbilityCardFilterTraces.TraceMatches(filter, minion, engaged));
        Assert.False(AbilityCardFilterTraces.TraceMatches(filter, ally, engaged));
    }

    [Rule("rr:referential-ability")]
    [Fact]
    public void EveryTitleTheBookNamesRefersToTheSameCardsAsACriterionAndAsTitled()
    {
        // The legacy `titled` reference and the `title` criterion apply one list. For each title
        // the shipped book writes as `titled`, every card of that title is put into play, and
        // each kind of source must be referred to the same cards either way.
        var titles = new SortedSet<string>(StringComparer.Ordinal);
        using var book = JsonDocument.Parse(File.ReadAllText(RepositoryPaths.Dataset("abilities", "abilities.json")));
        Collect(book.RootElement, titles);
        Assert.NotEmpty(titles);
        int shared = 0;
        foreach (string title in titles)
        {
            var world = Board("01010a");
            var support = Player(world, "01006", DeckType.SupportsArea);
            var villain = world.CreateCard("01094", world.AreaOf(DeckType.VillainArea));
            var holders = new List<Card>();
            foreach (string face in Cards.Faces.Where(face => string.Equals(Cards.Title(face), title, StringComparison.Ordinal)))
            {
                if (Cards.Kind(face) is CardKind.Ally or CardKind.Upgrade or CardKind.Support)
                    holders.Add(Player(world, face, DeckType.UpgradesArea));
                else if (Cards.Kind(face) is CardKind.Minion or CardKind.Attachment)
                    holders.Add(world.CreateCard(face, world.AreaOf(DeckType.EngagedEnemiesArea, PlayArea.Of(0))));
            }
            if (holders.Count > 1) shared++;
            foreach (var source in holders.Append(support).Append(villain))
            {
                var context = Context(world, source);
                var titled = new AbilitySelectorEvaluation(context).Every(new AbilityCardSelection.Titled(title));
                Assert.Equal(Ids(titled), Ids(Selected(world, source, title)));
            }
        }
        Assert.True(shared > 0, "no title the book names is shared, so the sweep compared nothing the list decides");
    }

    private static void Collect(JsonElement node, SortedSet<string> titles)
    {
        if (node.ValueKind == JsonValueKind.Array)
            foreach (var item in node.EnumerateArray()) Collect(item, titles);
        if (node.ValueKind != JsonValueKind.Object) return;
        foreach (var field in node.EnumerateObject())
        {
            if (field.NameEquals("titled") && field.Value.ValueKind == JsonValueKind.String) titles.Add(field.Value.GetString()!);
            Collect(field.Value, titles);
        }
    }

    private static IReadOnlyList<Card> Selected(World world, Card source, string title) =>
        AbilityCardFilters.Live(new AbilityCardFilter([]) { Title = title }, Context(world, source));

    private static int[] Ids(IEnumerable<Card> cards) => [.. cards.Select(card => card.ObjectId).Order()];

    private static AbilityQueryContext Context(World world, Card source) =>
        new(world, source, new Occurrence(1, []), 0, source.Incarnation, null, null, null, []);

    private static AbilityAdmission.AbilityAdmissionScope Admission(World world, Card source) =>
        new(new AbilityAdmissionContext(AuthoredCards.Program, world.ResourceAbilities,
            new AbilityExpressionContext(Context(world, source),
                System.Collections.Immutable.ImmutableDictionary<string, long>.Empty, [], "", 0, false, null), new(), null));

    private static Card Player(World world, string face, DeckType area) =>
        world.CreateCard(face, world.AreaOf(area, PlayArea.Of(0), cardOwner: 0));

    private static World Board(string identity)
    {
        var world = new World(Cards, 1);
        var seat = world.CreateSeat("p0");
        string code = identity.TrimEnd('a', 'b');
        seat.IdentityCard = world.CreateCard($"{code}a,{code}b", seat.Hero);
        if (identity.EndsWith('b')) seat.IdentityCard.TurnTo(identity);
        return world;
    }
}
