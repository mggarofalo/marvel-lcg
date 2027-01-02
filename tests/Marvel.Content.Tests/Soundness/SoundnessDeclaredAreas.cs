using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Programs that name a declared area, on boards that bring a declared deck, its discard pile and a declared pile.</summary>
/// <remarks>
/// No shipped scenario declares an area, so the declarations are this family's own and belong to
/// no product: a shared deck with a discard pile, and a shared open pile. Every generated program
/// is lowered beside them (<see cref="SoundnessBook"/>), and only this family's scenes bring them
/// to a board. <c>stocked</c> holds three encounter cards in the deck, one in its discard pile
/// and a player card and an encounter card in the pile; <c>drained</c> empties the deck beside
/// a discard pile of two, so a take refills it; <c>bare</c> brings the areas with no card in any.
/// The cards are moved after the deal, so the boards are probes and not legal games.
/// <para>
/// Each slot the word stands in is here once alone and once where an earlier step changes what a
/// later one reads: a move into the pile before a count of it, a take of the deck's top before a
/// choice among the pile's cards. <see cref="DeclaredAreaFamilyTests"/> holds each program to
/// its answer on each scene. Which programs and scenes are here is our choice.
/// </para>
/// </remarks>
internal static class SoundnessDeclaredAreas
{
    internal static readonly string[] Scenes = ["stocked", "drained", "bare"];

    internal const string Deck = "vault_deck";
    internal const string DiscardPile = "vault_discard_pile";
    internal const string Pile = "the_vault";

    /// <summary>The declarations every generated program is lowered beside.</summary>
    internal static readonly AreaDeclaration[] Declarations =
    [
        new(Deck, "vault deck", AreaKind.Deck, AreaScope.Shared)
        {
            Article = "the",
            DiscardPile = new DeclaredDiscardPile(DiscardPile, "vault discard pile",
                new DiscardReceives([CardKind.EncounterSideScheme], ScenarioOwned: true), "the"),
        },
        new(Pile, "The Vault", AreaKind.Pile, AreaScope.Shared),
    ];

    private const string Damage = "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":1}}";
    private const string InPile = "{\"select\":{\"in\":{\"area\":\"the_vault\"}}}";
    private const string InDiscard = "{\"select\":{\"in\":{\"area\":\"vault_discard_pile\"}}}";
    private const string Top = "{\"topOf\":{\"area\":\"vault_deck\"}}";
    private const string ToPile = "\"to\":{\"area\":\"the_vault\"}";
    private const string ToDeck = "\"to\":{\"area\":\"vault_deck\"},\"position\":\"shuffled\"";

    private static readonly Lazy<IReadOnlyList<SoundnessCell>> Probed = new(() =>
        [.. Programs().SelectMany(program => SoundnessProbe.Run(program, Scenes))]);

    /// <summary>Every cell of the family: each program on each of the three scenes.</summary>
    internal static IReadOnlyList<SoundnessCell> Cells => Probed.Value;

    internal static IReadOnlyList<SoundnessProgram> Programs() =>
    [
        new("place(this)", Move("\"card\":\"this\"", ToPile), Depth: 1),
        new("place(topOf yours)", Move("\"card\":{\"topOf\":\"yourDeck\"}", ToPile), Depth: 1),
        new("place(topOf deck)", Move("\"card\":" + Top, ToPile), Depth: 1),
        new("place(random hand)", Move("\"cards\":{\"atRandom\":{\"player\":\"each\",\"count\":1}}", ToPile), Depth: 1),
        new("place([discard])", Move("\"cards\":" + InDiscard, ToPile), Depth: 1),
        new("shuffleIn(this)", Move("\"card\":\"this\"", ToDeck), Depth: 1),
        new("shuffleIn([pile])", Move("\"cards\":" + InPile, ToDeck), Depth: 1),
        new("shuffleIn([discard])", Move("\"cards\":" + InDiscard, ToDeck), Depth: 1),
        new("reveal(topOf deck)", "{\"reveal\":" + Top + "}", Depth: 1),
        new("beneath(topOf deck)", Move("\"card\":" + Top, "\"to\":{\"beneath\":\"this\"}"), Depth: 1),
        new("remove([pile])", Move("\"cards\":" + InPile, "\"to\":\"removedFromGame\""), Depth: 1),
        new("return([your pile])", Move("\"cards\":{\"select\":{\"in\":{\"area\":\"the_vault\"},\"owner\":\"you\"}}", "\"to\":\"ownerDiscardPile\""), Depth: 1),
        new("damage(count [pile])", Counted(), Depth: 1),
        new("if(exists([pile]),dealDamage)", "{\"if\":{\"test\":{\"exists\":" + InPile + "},\"then\":" + Damage + "}}", Depth: 2),
        new("chooseCard([pile],remove(chosen))", "{\"chooseCard\":{\"from\":" + InPile + ",\"effect\":"
            + Move("\"card\":\"chosen\"", "\"to\":\"removedFromGame\"") + "}}", Depth: 2),
        new("seq(place(this);damage(count [pile]))", "{\"seq\":[" + Move("\"card\":\"this\"", ToPile) + "," + Counted() + "]}", Depth: 2),
        new("seq(place(topOf deck);chooseCard([pile],remove(chosen)))", "{\"seq\":[" + Move("\"card\":" + Top, ToPile)
            + ",{\"chooseCard\":{\"from\":" + InPile + ",\"effect\":" + Move("\"card\":\"chosen\"", "\"to\":\"removedFromGame\"") + "}}]}", Depth: 2),
        new("seq(shuffleIn([pile]);reveal(topOf deck))", "{\"seq\":[" + Move("\"cards\":" + InPile, ToDeck) + ",{\"reveal\":" + Top + "}]}", Depth: 2),
    ];

    /// <summary>Brings the family's areas to a dealt board and stocks them as the scene names.</summary>
    internal static void Arrange(string name, CanonicalCoreScene scene)
    {
        var world = scene.World;
        world.BringAreas(new AreaDeclarations(Declarations.Select(declaration => new BroughtArea(declaration, World.Scenario))));
        if (name == "bare") return;
        var encounter = world.AreaOf(DeckType.EncounterDeck);
        Card Next() => encounter.Cards[^1];
        if (name == "stocked")
        {
            for (int card = 0; card < 3; card++) Enter(world, Next(), Deck);
            Enter(world, Next(), DiscardPile);
            Enter(world, world.Seats[0].Hand.Cards[^1], Pile);
            Enter(world, Next(), Pile);
        }
        else
        {
            Enter(world, Next(), DiscardPile);
            Enter(world, Next(), DiscardPile);
            // The refill that an empty deck beside a full pile calls for is the take's to make here.
            foreach (var card in world.DeclaredArea(Deck).Cards.ToList()) World.MoveToTop(card, world.DeclaredArea(DiscardPile));
        }
    }

    /// <summary>The declared decks of a board, which no player may look through.</summary>
    internal static Area[] HiddenDecks(World world) => [.. world.Areas.Where(area => area.Type == DeckType.DeclaredDeck)];

    private static void Enter(World world, Card card, string id) =>
        DeclaredAreaMoves.Enter(world, card, id, "behavior:soundness", "Setup", []);

    private static string Move(string cards, string to) => "{\"moveCard\":{" + cards + "," + to + "}}";

    private static string Counted() =>
        "{\"dealDamage\":{\"cards\":\"theVillain\",\"amount\":{\"count\":" + InPile + "}}}";
}
