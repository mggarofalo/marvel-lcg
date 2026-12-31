namespace Marvel.Content.Tests.Soundness;

/// <summary>The measure cells of the amount family: one statistic over the cards a selection names.</summary>
/// <remarks>
/// A token, a value modifiers change, a printed characteristic and a printed cost are each read
/// of a bound card, of a general selector that selects several cards and none, and of selections
/// outside play. The loader must refuse a deck for every statistic (rr:search) and a discard pile
/// for the two that are read of the board, since a card outside play holds no token and takes no
/// modifier. The largest group of one card type is measured in play and in the hand, and the
/// filter's printed-value criterion narrows a selection in play and in the discard pile.
/// Which statistics and holders are here is our choice.
/// </remarks>
internal static class SoundnessMeasureGrammar
{
    private static readonly (string Name, string Json)[] Holders =
    [
        ("this", "\"this\""),
        ("[every]", "{\"select\":{}}"),
        ("[absent]", "{\"select\":{\"title\":\"Nobody\"}}"),
        ("{discardPile}", "{\"select\":{\"in\":\"yourDiscardPile\"}}"),
        ("{deckAlly}", "{\"select\":{\"in\":\"yourDeck\",\"kind\":\"ally\"}}"),
    ];

    // The cards in play that print three hit points or more: the filter's printed-value criterion.
    private static readonly (string Name, string Json) Printed =
        ("[printedHealth3]", "{\"select\":{\"value\":{\"by\":\"health\",\"printed\":\"true\",\"atLeast\":3}}}");

    private static readonly (string Name, string Json)[] Statistics =
    [
        ("damage", ",\"total\":\"damage\""),
        ("attack", ",\"total\":\"attack\""),
        ("printedHealth", ",\"total\":\"health\",\"printed\":\"true\""),
        ("cost", ",\"total\":\"cost\""),
    ];

    /// <summary>The names of the cells the loader must refuse beside every deck: a statistic of the board read outside play.</summary>
    internal static readonly string[] RefusedOutsidePlay = ["measure({discardPile},damage)", "measure({discardPile},attack)"];

    internal static IEnumerable<(string Name, string Json)> Amounts() =>
        Holders.SelectMany(holder => Statistics.Select(statistic => Measure(holder, statistic)))
            .Append(Measure(Holders[0], ("threat", ",\"total\":\"threat\"")))
            .Append(Measure(Holders[1], ("remainingHealth", ",\"total\":\"remainingHealth\"")))
            .Append(Measure(Holders[1], ("cards", "")))
            .Append(Measure(Holders[1], ("mostCommonType", ",\"mostCommon\":\"type\"")))
            .Append(Measure(("{hand}", "{\"select\":{\"in\":\"yourHand\"}}"), ("mostCommonType", ",\"mostCommon\":\"type\"")))
            .Append(Measure(Printed, ("cards", "")))
            .Append(Measure(Printed, ("damage", ",\"total\":\"damage\"")))
            .Append(Measure(("{discardCost1}", "{\"select\":{\"in\":\"yourDiscardPile\",\"value\":{\"by\":\"cost\",\"atLeast\":1}}}"), ("cards", "")));

    private static (string Name, string Json) Measure((string Name, string Json) holder, (string Name, string Json) statistic) =>
        ($"measure({holder.Name},{statistic.Name})", "{\"measure\":{\"of\":" + holder.Json + statistic.Json + "}}");
}
