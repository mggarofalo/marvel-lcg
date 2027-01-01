using Marvel.Rules.Setup;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// "Attach to" — <c>rr:attach-to</c>, a rule about a phrase.
/// </summary>
/// <remarks>
/// <para>
/// "If a card uses the phrase 'attach to', it must be attached to <i>(placed
/// beneath and slightly overlapped by)</i> the specified game element <b>as it
/// enters play</b>." So it is not an ability, and the difference is not
/// cosmetic: the dataset modelled it as a "When Revealed", which reads
/// correctly for a card revealed off the encounter deck and is wrong everywhere
/// else. <c>rr:when-revealed-abilities.2</c> — "if an encounter card with a
/// 'When Revealed' ability is put into play <b>without being revealed</b>, the
/// 'When Revealed' ability does not trigger" — and a setup attachment is put
/// into play without being revealed, which is what blocked the original investigation.
/// </para>
/// <para>
/// An attachment therefore enters play like anything else, through
/// <c>Reveal.EnterPlay</c>. That matters beyond tidiness: eleven attachments in
/// the pool print <c>uses X</c>, a keyword that fires on entering play, and one
/// that arrived without it would have an empty counter pool and an ability that
/// spends from it.
/// </para>
/// </remarks>
public sealed class AttachToTests
{
    private const string Campaign = "rhino";
    private const uint Seed = 12345;

    /// <summary>"Size Increase", an attachment printing <c>uses 3 size</c>.</summary>
    private const string SizeIncrease = "12028";

    private static readonly SetupCatalog Setup =
        SetupCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));

    private static readonly CardCatalog Cards =
        CardCatalog.Parse(File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:attach-to")]
    [Rule("rr:player-s-play-area.2")]
    [Rule("rr:villain-s-play-area.2")]
    [Fact]
    public void AnAttachmentAttachesAsItEntersPlay()
    {
        // Charge's own printed line, "Attach to Rhino", resolved by the route
        // into play rather than by an ability. An attachment on a villain-area
        // card is itself in the villain's play area, not the player's.
        var world = Deal(AuthoredCards.Runner());
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var charge = world.Cards.First(card => card.FaceId == AuthoredCards.Charge);

        Reveal.Resolve(world, Cards, charge, 0, []);

        Assert.Equal(DeckType.UpgradesArea, charge.Area.Type);
        Assert.Equal(villain.ObjectId, charge.Area.Host);
        Assert.Equal(PlayArea.Villains, charge.Area.PlayArea);
    }

    [Rule("rr:attach-to")]
    [Rule("rr:when-revealed-abilities.2")]
    [Fact]
    public void ThePhraseIsNotAnAbilityAndDoesNotFireFromAWhenRevealedWindow()
    {
        // The distinction, made observable. Asking the interpreter to resolve
        // Charge's "When Revealed" attaches nothing, because Charge has no
        // "When Revealed" — the attach is a property of the card, which is
        // exactly what lets it work on a path that has no reveal in it.
        var world = Deal(AuthoredCards.Runner());
        var charge = world.Cards.First(card => card.FaceId == AuthoredCards.Charge);
        var before = charge.Area.Type;

        AuthoredCards.Runner().ExecuteReveal(world, charge, 0);

        Assert.Equal(before, charge.Area.Type);
    }

    [Rule("rr:uses-x-type")]
    [Rule("rr:enters-play")]
    [Fact]
    public void AnAttachmentEnteringPlayGetsTheKeywordsItPrints()
    {
        // "When a card with this keyword enters play, place X all-purpose
        // counters from the token pool on the card." Size Increase prints
        // `uses 3 size`, and an attachment that never entered play never got
        // them — the card arrived attached and empty, with an ability that
        // spends from an empty pool.
        var world = Deal(Attaching(SizeIncrease, "\"theVillain\""));
        var size = world.CreateCard(SizeIncrease, world.AreaOf(DeckType.RevealingArea));

        Reveal.Resolve(world, Cards, size, 0, []);

        Assert.Equal(DeckType.UpgradesArea, size.Area.Type);
        Assert.Equal(3, size.Tokens.GetValueOrDefault("c_size"));
    }

    [Rule("rr:attach-to.3")]
    [Fact]
    public void AnAttachmentWhoseElementIsNotThereStaysWhereItWas()
    {
        // "The 'attach to' phrase is checked for legality when the card would
        // be attached [...] if the initial check does not pass, the card is not
        // able to be attached, so it remains in its prior state or game area."
        //
        // Named by title, so this is a card that names something no board in
        // this scenario holds — and the rest of the clause, "if such a card
        // cannot remain in its prior state or game area, discard it", is the
        // reveal's own step 4 discarding it from the table.
        var world = Deal(Attaching(SizeIncrease, """{ "select": { "title": "Ultron" } }"""));
        var size = world.CreateCard(SizeIncrease, world.AreaOf(DeckType.RevealingArea));

        Reveal.Resolve(world, Cards, size, 0, []);

        Assert.Equal(DeckType.RevealingArea, size.Area.Type);
        Assert.Equal(0, size.Tokens.GetValueOrDefault("c_size"));
    }

    [Rule("rr:reveal.1")]
    [Fact]
    public void AnAttachmentPrintingNoSuchPhraseIsNotPutIntoPlayEither()
    {
        // The control, and the reason the answer is nullable rather than a
        // throw: an attachment that names nothing and one whose named element
        // is absent end in the same place, because `rr:attach-to.3` says so.
        var world = Deal(Book($$"""{ "card": "{{SizeIncrease}}", "abilities": [] },"""));
        var size = world.CreateCard(SizeIncrease, world.AreaOf(DeckType.RevealingArea));

        Reveal.Resolve(world, Cards, size, 0, []);

        Assert.Equal(DeckType.RevealingArea, size.Area.Type);
    }

    [Fact]
    public void AnAttachToNamingTwoThingsIsRefused()
    {
        // The same strictness the effect tree has. "Attach to" names one game
        // element — `rr:attach-to` is singular throughout — so a value carrying
        // two operations is a card that has not been read properly rather than
        // one the engine should pick from.
        var refused = Assert.Throws<AbilityException>(() => AbilityCatalog.Parse(
            $$"""
            { "cards": [ {
                "card": "{{SizeIncrease}}",
                "attachTo": { "query": "uncountedDiscarded", "titled": "Ultron" },
                "abilities": []
            } ] }
            """));

        Assert.Contains("is not a node", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AttachmentTargetsUseTheCompiledSelectorSnapshot()
    {
        var criteria = new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
        {
            ["kind"] = new AbilityValue.Word("villain"),
        };
        var fields = new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
        {
            ["select"] = new AbilityValue.Map(criteria),
        };
        var runner = new AbilityRunner(new AbilityBook([], new HashSet<string>(StringComparer.Ordinal)
            { AuthoredCards.Charge, "01097a", "01097b", "01094" },
            new Dictionary<string, AbilityValue>(StringComparer.Ordinal)
            {
                [AuthoredCards.Charge] = new AbilityValue.Map(fields),
            }));
        var world = Deal(runner);
        var charge = world.Cards.First(card => card.FaceId == AuthoredCards.Charge);
        int villain = world.TheCardIn(DeckType.VillainArea)!.ObjectId;

        // Engine choice: compilation snapshots caller-owned selector syntax.
        criteria["kind"] = new AbilityValue.Word("mainScheme");
        fields["select"] = new AbilityValue.Word("theMainScheme");

        Assert.Equal([villain], runner.AttachmentTargets(world, charge));
        Assert.Equal(villain, runner.AttachesTo(world, charge));
    }

    [Theory]
    [InlineData("""{"select":{"title":"Hawkeye"}}""", "hawkeye")]
    [InlineData("""{"select":{"kind":"ally","trait":"AVENGER"}}""", "hawkeye")]
    [InlineData("""{"select":{"kind":"ally"}}""", "both")]
    [InlineData("""[{"select":{"kind":"ally","trait":"AVENGER"}},{"select":{"kind":"ally"}}]""", "hawkeye")]
    [InlineData("""[{"select":{"kind":"minion"}},{"select":{"kind":"ally"}}]""", "both")]
    [InlineData("""{"select":{"kind":"ally","notHosts":{"select":{"same":{"copy":"this"},"except":"this"}}}}""", "blackcat")]
    [InlineData("""{"maxBy":{"of":{"select": {"kind": "ally"}},"by":"cost"}}""", "hawkeye")]
    [InlineData("""{"minBy":{"of":{"select": {"kind": "ally"}},"by":"cost"}}""", "blackcat")]
    [InlineData("""{"maxBy":{"of":{"select": {"kind": "ally"}},"by":"health", "printed":"true"}}""", "hawkeye")]
    [InlineData("""{"maxBy":{"of":{"select": {"kind": "ally"}},"by":"attack"}}""", "hawkeye")]
    [InlineData("""{"maxBy":{"of":{"select": {"kind": "ally"}},"by":"cost"}}""", "ties")]
    public void CompiledAttachmentSelectorsComposeAndPreserveTies(string selector, string expected)
    {
        var runner = Attaching(AuthoredCards.Charge, selector);
        var world = Deal(runner);
        var charge = world.Cards.First(card => card.FaceId == AuthoredCards.Charge);
        var allies = world.AreaOf(DeckType.AlliesArea, PlayArea.Of(0), cardOwner: 0);
        var hawkeye = world.CreateCard("01066", allies);
        var blackCat = world.CreateCard("01002", allies);
        var tied = expected == "ties" ? world.CreateCard("01083", allies) : null;
        world.CreateCard(AuthoredCards.Charge,
            world.AreaOf(DeckType.UpgradesArea, PlayArea.Of(0), host: hawkeye.ObjectId));
        // A card of the title outside play is never a host (rr:attach-to.1).
        world.CreateCard("01066", world.AreaOf(DeckType.EncounterDiscardPile));
        int[] ids = expected switch
        {
            "hawkeye" => [hawkeye.ObjectId],
            "blackcat" => [blackCat.ObjectId],
            "ties" => [hawkeye.ObjectId, tied!.ObjectId],
            _ => [hawkeye.ObjectId, blackCat.ObjectId],
        };

        Assert.Equal(ids, runner.AttachmentTargets(world, charge));
        if (ids.Length == 1) Assert.Equal(ids[0], runner.AttachesTo(world, charge));
        else Assert.Throws<RulesNotImplementedException>(() => runner.AttachesTo(world, charge));
    }

    [Theory]
    [Rule("rr:attach-to.1")]
    // "in play": a host is a card in play, so the phrase reads no area outside it.
    [InlineData("""{"select":{"in":"encounterDiscardPile","kind":"ally"}}""", "rr:attach-to.1")]
    [InlineData("""{"maxBy":{"of":{"select":{"in":"encounterDiscardPile","kind":"ally"}},"by":"cost"}}""", "rr:attach-to.1")]
    // The phrase is read with no ability resolving: nothing is chosen, discarded or triggering.
    [InlineData("\"chosen\"", "'attachTo' takes")]
    [InlineData("\"this\"", "'attachTo' takes")]
    [InlineData("\"trigger.actor\"", "'attachTo' takes")]
    [InlineData("\"discarded\"", "'attachTo' takes")]
    [InlineData("""{"select":{"kind":"ally","except":"chosen"}}""", "no ability resolving")]
    [InlineData("""{"select":{"kind":"upgrade","attachedTo":"trigger.target"}}""", "no ability resolving")]
    [InlineData("""{"select":{"kind":"minion","engagedWith":"chosenPlayer"}}""", "no chosen player")]
    // Wrappers and joins of the legacy selector do not stand in a placement.
    [InlineData("""{"withTrait":{"cards":{"select":{"kind":"ally"}},"trait":"AVENGER"}}""", "'attachTo' takes")]
    [InlineData("""{"discardable":{"select":{"kind":"ally"}}}""", "'attachTo' takes")]
    [InlineData("""{"union":[{"select":{"kind":"ally"}},"theVillain"]}""", "'attachTo' takes")]
    [InlineData("""{"last":{"select":{"kind":"ally"}}}""", "'attachTo' takes")]
    // The retired spellings name the one that replaces them.
    [InlineData("""{"titled":"Hawkeye"}""", "{\"select\": {\"title\"")]
    [InlineData("""{"firstAvailable":[{"titled":"Hawkeye"},"theVillain"]}""", "ordered list")]
    // An ordered list holds two to eight placements and no list.
    [InlineData("[]", "two to eight")]
    [InlineData("""["theVillain"]""", "two to eight")]
    [InlineData("""["you","you","you","you","you","you","you","you","theVillain"]""", "two to eight")]
    [InlineData("""[["theVillain","you"],"theVillain"]""", "not itself a list")]
    public void APlacementOutsideTheGrammarIsRefusedWhenTheBookLoads(string placement, string reason)
    {
        var refused = Assert.Throws<AbilityException>(() => Attaching(AuthoredCards.Charge, placement));
        Assert.Contains(reason, refused.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// A book in which one card attaches to something, and the scenario's own
    /// three cards are read and silent.
    /// </summary>
    /// <remarks>
    /// The deal asks the main scheme and the villain for their setup text
    /// (<c>rr:appendix-ii-setup.step.12</c>), and a card nobody has read stops
    /// it — so a stub book has to say it read them.
    /// </remarks>
    private static AbilityRunner Attaching(string card, string element) =>
        Book($$"""{ "card": "{{card}}", "attachTo": {{element}}, "abilities": [] },""");

    private static AbilityRunner Book(string cards) =>
        new(AbilityCatalog.Parse(
            $$"""
            { "cards": [
                {{cards}}
                { "card": "01097a", "abilities": [] },
                { "card": "01097b", "abilities": [] },
                { "card": "01094", "abilities": [] }
            ] }
            """));

    private static World Deal(ICardAbilities abilities) => WorldSetup.Deal(
        Cards,
        Blueprints.From(Dealer.DealOrder(Setup, Campaign, ["spider_man"]), Cards),
        ["Spider-Man"],
        Seed,
        abilities);
}
