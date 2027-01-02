using Marvel.Rules.Play;
using Marvel.Cards.Dsl;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// Engine choice: lasting numeric bindings are closed data, never interpreter closures.
internal static class AbilityLastingAmount
{
    internal static ContinuousAmount? Capture(
        AbilityNumber number, AbilityAdmissionContext context)
    {
        return number switch
        {
            AbilityNumber.Constant or AbilityNumber.PerPlayer or AbilityNumber.Result or AbilityNumber.Tallied
                or AbilityNumber.Activations or AbilityNumber.ResolutionValue or AbilityNumber.Measure { Recorded: not null } or AbilityNumber.Payment => null,
            // "add that character's matching power ... for this use": read once, when the grant is made. Ours.
            AbilityNumber.Measure { Field: AbilityStatistic.Characteristic { Field: BasicUse.InUse } } => null,
            // The engine's live relation is this filter exactly: every upgrade the player controls.
            AbilityNumber.Count { Cards: AbilityCardSelection.Filtered { Filter: { Kinds: [CardKind.Upgrade],
                ControlledByYou: true, OwnedByYou: false, Trait: null, NotTrait: null, Title: null, Except: null, Relations: [] } } } =>
                new ContinuousAmount.ControlledUpgrades(AbilityCardQueries.Resolver(context.Query)),
            AbilityNumber.Count { Cards: AbilityCardSelection.WithTrait
                { Cards: AbilityCardSelection.Filtered { Filter: { Kinds: [CardKind.Minion],
                    EngagedWith: AbilityPlayer.You, ControlledByYou: false, OwnedByYou: false, Trait: null, NotTrait: null,
                    Title: null, Except: null, Relations: [] } }, Exclude: false } trait } =>
                new ContinuousAmount.EngagedMinionsWithTrait(
                    AbilityCardQueries.Resolver(context.Query), trait.Trait),
            AbilityNumber.Count { Cards: AbilityCardSelection.InPlayerArea
                { Player: AbilityPlayer.You } area } =>
                new ContinuousAmount.PlayerAreaCards(AbilityCardQueries.Resolver(context.Query), area.Area),
            AbilityNumber.Counters { Card: AbilityCardSelection.Query
                { Kind: AbilityCardQuery.MainScheme } } count =>
                new ContinuousAmount.MainSchemeCounters(count.Counter),
            _ => throw new RulesNotImplementedException(
                $"'{context.Source.FaceId}' uses an unsupported live lasting amount"),
        };
    }

}
