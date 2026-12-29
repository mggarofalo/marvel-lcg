extern alias lowered;

using Marvel.Cards.Dsl;
using Xunit;
using LoweredFaces = lowered::Marvel.Abilities.Lowered.LoweredFaces;

namespace Marvel.Content.Tests.Cards;

/// <summary>
/// Macros expand on parsed trees before lowering, record where they expanded
/// for captions only, and fail with the use site and the path inside the macro.
/// </summary>
public sealed class AbilityMacroTests
{
    private const string Pair = """
        "pair": {
          "params": { "player": "player", "count": "amount" },
          "caption": "Draw {count}, then mark it",
          "body": { "seq": [
            { "draw": { "player": { "$": "player" }, "count": { "$": "count" } } },
            { "placeCounters": { "card": "this", "counter": "mark", "count": { "$": "count" } } } ] }
        }
        """;

    [Fact]
    public void AUseLowersToExactlyWhatItsBodyWouldWithTheArgumentsInPlace()
    {
        var used = Lower(Pair, """{"use":{"pair":{"player":"you","count":2}}}""");
        var written = Lower(Pair,
            """{"seq":[{"draw":{"player":"you","count":2}},{"placeCounters":{"card":"this","counter":"mark","count":2}}]}""");

        Assert.Equal(LoweredFaces.Texts(written)["01005"], LoweredFaces.Texts(used)["01005"]);
    }

    [Fact]
    public void TheProgramRecordsWhichMacroWroteAPositionAndItsFilledCaption()
    {
        var program = Lower(Pair, """{"seq":[{"gainSurge":1},{"use":{"pair":{"player":"you","count":3}}}]}""");

        Assert.Equal(new AbilityExpansion("pair", "Draw 3, then mark it"), program.ExpansionAt("01005", 0, "effect/seq/1"));
        Assert.Null(program.ExpansionAt("01005", 0, "effect"));
        Assert.Null(program.ExpansionAt("01005", 0, "effect/seq/0"));
    }

    [Fact]
    public void AMacroMayUseAnotherAndEachPositionKeepsItsOwnMacro()
    {
        const string macros = Pair + """
            , "twice": { "params": { "count": "amount" },
              "body": { "seq": [ { "use": { "pair": { "player": "you", "count": { "$": "count" } } } }, { "gainSurge": 1 } ] } },
            "alias": { "body": { "use": { "twice": { "count": 1 } } } }
            """;
        var program = Lower(macros, """{"use":{"alias":{}}}""");

        Assert.Equal("alias", program.ExpansionAt("01005", 0, "effect")!.Macro);
        Assert.Equal("pair", program.ExpansionAt("01005", 0, "effect/seq/0")!.Macro);
        var sequence = Assert.IsType<AbilityEffect.Sequence>(program.On("01005")[0].Effect);
        Assert.IsType<AbilityEffect.Sequence>(sequence.Effects[0]);
        Assert.IsType<AbilityEffect.GainSurge>(sequence.Effects[1]);
    }

    [Fact]
    public void AnArgumentIsCheckedAtTheUseSiteByTheLoweringForItsSort()
    {
        const string macro = """
            "exhaustAll": { "params": { "cards": "selector" }, "body": { "exhaust": { "$": "cards" } } }
            """;

        Assert.Contains("at 'effect/use/exhaustAll/cards'", Failure(macro, """{"use":{"exhaustAll":{"cards":4}}}"""),
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"use":{"nope":{}}}""", "at 'effect/use/nope': no macro is named 'nope'")]
    [InlineData("""{"use":{"pair":{"player":"you"}}}""", "at 'effect/use/pair/count': missing argument 'count'")]
    [InlineData("""{"use":{"pair":{"player":"you","count":1,"extra":1}}}""",
        "at 'effect/use/pair/extra': 'pair' has no parameter 'extra'")]
    [InlineData("""{"use":{"pair":{"player":"you","count":-1}}}""",
        "at 'effect': in macro 'pair' at 'seq/0/draw/count': expected a nonnegative engine-sized count")]
    [InlineData("""{"use":{"pair":{"player":"you","count":{"$":"count"}}}}""",
        "refers to the macro parameter 'count' outside a macro body")]
    [InlineData("""{"use":"pair"}""", "a use names one macro and its arguments")]
    public void AFailureNamesTheUseSiteAndThePathInsideTheMacro(string effect, string message)
    {
        Assert.Contains(message, Failure(Pair, effect), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("""{"loop":{"body":{"use":{"loop":{}}}}}""", "macro 'loop' uses itself: loop -> loop")]
    [InlineData("""{"a":{"body":{"use":{"b":{}}}},"b":{"body":{"use":{"a":{}}}}}""", "macro 'a' uses itself: a -> b -> a")]
    [InlineData("""{"a":{"body":{"use":{"missing":{}}}}}""", "macro 'a' uses 'missing', which no fragment defines")]
    [InlineData("""{"a":{"params":{"x":"amount"},"body":{"gainSurge":1}}}""", "macro 'a' never uses its parameter 'x'")]
    [InlineData("""{"a":{"body":{"gainSurge":{"$":"x"}}}}""", "macro 'a' body refers to 'x', which is not a parameter")]
    [InlineData("""{"a":{"params":{"x":"number"},"body":{"gainSurge":{"$":"x"}}}}""", "parameter 'x' needs a sort")]
    [InlineData("""{"a":{"params":{"x":"amount"},"caption":"{y}","body":{"gainSurge":{"$":"x"}}}}""",
        "caption names '{y}', which is not a parameter")]
    [InlineData("""{"a":{"params":{"x":"effect"},"caption":"{x}","body":{"$":"x"}}}""",
        "caption names '{x}', whose sort Effect does not read as text")]
    [InlineData("""{"a":{"caption":"open {","body":{"gainSurge":1}}}""", "caption has an unmatched brace")]
    [InlineData("""{"a":{"body":{"gainSurge":1},"bodies":1}}""", "carries 'bodies', which nothing reads")]
    [InlineData("""{"a b":{"body":{"gainSurge":1}}}""", "macro name 'a b' is not a word")]
    public void ADefinitionIsCheckedWhenTheBookIsRead(string macros, string message)
    {
        string book = $$"""{"macros":{{macros}},"cards":[]}""";

        var failure = Assert.Throws<AbilityException>(() => AbilityCatalog.Parse(book));
        Assert.Contains(message, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AProfileReferenceInAMacroBodyIsCheckedAtItsUseSite()
    {
        const string macro = """
            "defeatedTypo": { "body": { "moveCard": {"cards": { "defeatedWithProfile": { "profile": "typo" } }, "to": "ownerDiscardPile"} } }
            """;

        Assert.Contains("at 'effect': in macro 'defeatedTypo' at 'moveCard/cards/defeatedWithProfile/profile': unknown profile 'typo'",
            Failure(macro, """{"use":{"defeatedTypo":{}}}"""), StringComparison.Ordinal);
    }

    [Fact]
    public void UsesNestAtMostTheBoundedDepth()
    {
        var chain = Enumerable.Range(0, AbilityMacroExpansion.MaxDepth + 1)
            .Select(level => $"\"m{level}\": {{\"body\": " + (level == AbilityMacroExpansion.MaxDepth
                ? """{"gainSurge":1}""" : $"{{\"use\":{{\"m{level + 1}\":{{}}}}}}") + "}");

        Assert.Contains("nest more than 8 deep", Failure(string.Join(",", chain), """{"use":{"m0":{}}}"""),
            StringComparison.Ordinal);
        Assert.IsType<AbilityEffect.GainSurge>(Lower(string.Join(",", chain), """{"use":{"m1":{}}}""").On("01005")[0].Effect);
    }

    [Fact]
    public void AnAbilityExpandsToAtMostTheBoundedSize()
    {
        // Each level doubles the one below it, so seven levels expand past the bound
        // while no single definition is large and no use nests too deep.
        var levels = Enumerable.Range(0, 7).Select(level =>
            $"\"d{level + 1}\": {{\"body\": {{\"seq\": [{{\"use\":{{\"d{level}\":{{}}}}}}, {{\"use\":{{\"d{level}\":{{}}}}}}]}}}}").Prepend("""
            "d0": {"body": {"seq": [{"gainSurge":1},{"gainSurge":1},{"gainSurge":1}]}}
            """);

        Assert.Contains($"past {AbilityMacroExpansion.MaxValues} values", Failure(string.Join(",", levels), """{"use":{"d7":{}}}"""),
            StringComparison.Ordinal);
    }

    [Fact]
    public void ACaptionReadsOnlyLiteralArguments()
    {
        Assert.Contains("at 'effect/use/pair/count': the caption reads this argument as text",
            Failure(Pair, """{"use":{"pair":{"player":"you","count":{"add":[1,1]}}}}"""), StringComparison.Ordinal);
    }

    [Fact]
    public void FragmentsShareOneNamespaceAndNeverOverride()
    {
        string first = $$"""{"macros":{{{Pair}}},"cards":[]}""";
        string second = $$"""{"macros":{{{Pair}}},"cards":[]}""";

        Assert.Contains("macro 'pair' is defined twice",
            Assert.Throws<AbilityException>(() => AbilityCatalog.Parse([first, second])).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACardInOneFragmentUsesAMacroAnotherDefines()
    {
        string library = $$"""{"macros":{{{Pair}}},"cards":[]}""";
        string cards = """
            {"cards":[{"card":"01005","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{"use":{"pair":{"player":"you","count":1}}}}]}]}
            """;

        var program = AbilityLowering.Book(AbilityCatalog.Parse([cards, library]));

        Assert.Equal("pair", program.ExpansionAt("01005", 0, "effect")!.Macro);
    }

    [Fact]
    public void TheShippedMacrosRecordTheirUseSites()
    {
        var program = AuthoredCards.Program;

        Assert.Equal(new AbilityExpansion("spendAny", "Spend 1 resource(s) of any type"),
            program.ExpansionAt("04001b", 0, "cost"));
        Assert.Equal(new AbilityExpansion("drawToPrintedHandSize", null), program.ExpansionAt("01025", 0, "effect/seq/1"));
        // A named pool that is a pure filter is a macro over select: Caught Off Guard reads it twice.
        Assert.Equal(new AbilityExpansion("upgradesAndSupportsYouControl", null),
            program.ExpansionAt("01188", 0, "effect/if/then/chooseCard/from/discardable"));
        // rr:enemy: "An enemy is a minion or villain." Enemies is a macro over select as well.
        Assert.Equal(new AbilityExpansion("enemies", null), program.ExpansionAt("01056", 0, "effect/chooseCard/from"));
        Assert.Equal(282, program.Expansions.Count);
        Assert.Equal(new AbilityEffect.DrawToHandSize(AbilityPlayer.You, Printed: true),
            Assert.IsType<AbilityEffect.Sequence>(program.On("01025")[0].Effect).Effects[1]);
    }

    private static AbilityProgram Lower(string macros, params string[] effects)
    {
        var cards = effects.Select((effect, index) => $$"""
            {"card":"0100{{5 + index}}","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "effect":{{effect}}}]}
            """);
        return AbilityLowering.Book(AbilityCatalog.Parse($$"""
            {"macros":{{{macros}}},"cards":[{{string.Join(",", cards)}}]}
            """));
    }

    private static string Failure(string macros, string effect) =>
        Assert.Throws<AbilityException>(() => Lower(macros, effect)).Message;
}
