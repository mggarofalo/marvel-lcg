using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;

namespace Marvel.Cards.Run;

// The read-only input to admission. It deliberately omits events, runner
// callbacks, continuation frames, and every mutable collection on AbilityResolutionState.
internal sealed record AbilityAdmissionContext(
    AbilityProgram Program,
    IResourceCardAbilities ResourceAbilities,
    AbilityExpressionContext Expressions,
    AbilityReachabilityContext Reachability,
    string? Power,
    bool HasContinuation = false)
{
    internal AbilityQueryContext Query => Expressions.Bindings;

    /// <summary>The occurrence of the labelled attack or thwart whose effect is resolving, or null outside one.</summary>
    internal Marvel.Rules.Timing.Occurrence? PowerOccurrence { get; init; }
    internal World World => Query.World;
    internal Card Source => Query.Source;

    internal AbilityAdmissionContext WithQuery(AbilityQueryContext query) =>
        this with { Expressions = Expressions with { Bindings = query } };

    internal AbilityAdmissionContext WithPlayer(int player) =>
        WithQuery(Query with { Player = player });

    internal AbilityAdmissionContext WithSelection(Card? card)
    {
        AbilityCardReference? binding = card is null
            ? null
            : new AbilityCardReference(card, card.Area.Id, card.Incarnation);
        return WithQuery(Query with
        {
            ChosenBinding = binding,
            PlayerSelectionBinding = binding,
        });
    }

    internal AbilityAdmissionContext WithName(string name, Card? card) =>
        WithQuery(Query with { Names = Query.Names.With(name, card) });

    /// <summary>This context with a candidate answer of <paramref name="choice"/> bound, under its name too when it has one.</summary>
    internal AbilityAdmissionContext WithAnswer(AbilityEffect.ChooseCard choice, Card? card) =>
        choice.Name is { } name ? WithSelection(card).WithName(name, card) : WithSelection(card);

    internal AbilityAdmissionContext WithChosen(Card? card)
    {
        AbilityCardReference? binding = card is null
            ? null
            : new AbilityCardReference(card, card.Area.Id, card.Incarnation);
        return WithQuery(Query with { ChosenBinding = binding });
    }

    internal AbilityAdmissionContext WithAltered(Card? card) =>
        WithQuery(Query with { Altered = card });

    /// <summary>This context with <paramref name="power"/> aimed at <paramref name="targets"/>, under its name too when it has one.</summary>
    internal AbilityAdmissionContext WithPowerTargets(AbilityEffect.Power power, IEnumerable<Card> targets)
    {
        Card[] aimed = [.. targets];
        return WithQuery(Query with
        {
            PowerTargets = [.. aimed],
            Names = power.Name is { } name ? Query.Names.With(name, aimed) : Query.Names,
        });
    }

    /// <summary>This context with a projected discard receipt of <paramref name="cards"/>, for measures and card positions alike.</summary>
    internal AbilityAdmissionContext WithDiscarded(IEnumerable<Card> cards)
    {
        ImmutableArray<Card> receipt = [.. cards];
        return this with
        {
            Expressions = Expressions with
            {
                Discarded = receipt,
                Bindings = Query with { Receipts = Query.Receipts.WithDiscarded(receipt) },
            },
        };
    }

    internal AbilityAdmissionContext WithPower(string? power) => this with { Power = power };

    internal AbilityAdmissionContext WithContinuation(bool hasContinuation) =>
        this with { HasContinuation = hasContinuation };

    internal AbilityAdmissionContext WithReachability(AbilityReachabilityContext reachability) =>
        this with { Reachability = reachability };

    internal AbilitySelectorEvaluation Selectors(
        AbilitySingularAreaAdmission? singularAreaAdmission = null) =>
        new(Query, singularAreaAdmission);

    internal AbilityExpressionEvaluation Evaluator(
        AbilitySingularAreaAdmission? singularAreaAdmission = null)
    {
        var selectors = Selectors(singularAreaAdmission);
        return new AbilityExpressionEvaluation(Expressions, selectors, ResourceAbilities);
    }
}
