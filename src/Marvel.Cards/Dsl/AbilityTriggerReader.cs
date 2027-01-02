using System.Text.Json;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using static Marvel.Cards.Dsl.AbilityJsonReader;

namespace Marvel.Cards.Dsl;

/// <summary>Parses triggering conditions, roles and supported timing qualifiers.</summary>
internal static class AbilityTriggerReader
{
    internal static AbilityTrigger Read(JsonElement element, string card)
    {
        if (!element.TryGetProperty("trigger", out var trigger))
        {
            throw new AbilityException($"an ability on '{card}' has no 'trigger'");
        }

        Refuse(trigger, AbilityCatalog.TriggerKeys, $"a trigger on '{card}'");

        var actor = Role(trigger, "actor", card);
        var target = Role(trigger, "target", card);
        var subject = Role(trigger, "subject", card);
        AbilityType type = TriggerType(trigger, card);

        bool would = Flag(trigger, "would", card);
        // rr:would gives "would" interrupts priority over interrupts to the same
        // condition without it; only interrupt timing can carry the word.
        if (would && type is not (AbilityType.ForcedInterrupt or AbilityType.Interrupt))
            throw new AbilityException(
                $"'{card}' uses would timing outside an interrupt window");
        string? condition = Event(trigger, card, type);
        if (condition == PreparationAbilityResolvedOperation.Condition
            && type is not (AbilityType.Response or AbilityType.ForcedResponse))
            throw new AbilityException($"'{card}' requires response timing after Preparation resolution");
        // rr:interrupt.3.1: the condition is a discard that is about to happen, and
        // nothing records one that did. Only an interrupt can answer it.
        if (condition == CardDiscarding.WouldDiscard && !AbilityTypes.IsInterrupt(type))
            throw new AbilityException($"'{card}' requires interrupt timing before a card is discarded from play");
        return new AbilityTrigger(
            condition, type, subject, actor, target,
            Form(trigger, card), Also(trigger, card), Whose(trigger, card))
        {
            Would = would,
            Source = Source(trigger, card, condition),
            Damage = Damage(trigger, card, condition, type),
        };
    }

    // What the occurrence's attack or thwart is made with. A trigger can ask only for the basic
    // power, and only of a condition whose occurrence can be one (ActivityInitiation).
    private static ActivitySource.BasicPower? Source(JsonElement trigger, string card, string? condition)
    {
        if (!trigger.TryGetProperty("source", out var value)) return null;
        var location = new AbilityLocation(card, 0, "trigger").Child("source");
        if (value.ValueKind != JsonValueKind.String)
            throw location.Error("a trigger asks only whether its attack or thwart is made with a basic power: the occurrence holds no card it was made with");
        var source = AbilityActivityClassLowering.BasicPowerSource(value.GetString()!, location);
        if (condition is null || !ActivityInitiation.MayBeBasicPower(condition))
            throw location.Error($"'{condition}' is never a character using a basic power");
        return source;
    }

    private static DamageTriggerCondition Damage(
        JsonElement trigger, string card, string? condition, AbilityType type)
    {
        if (!trigger.TryGetProperty("damage", out var value)) return DamageTriggerCondition.Dealt;
        if (condition is not (Steps.DamageWouldBeDealt or DamageConditions.ConsequentialDamageWouldBeDealt) || !AbilityTypes.IsInterrupt(type))
            throw new AbilityException($"'{card}' qualifies damage outside a damage interrupt");
        return value.ValueKind == JsonValueKind.String ? value.GetString() switch
        {
            "dealt" => DamageTriggerCondition.Dealt,
            "taken" => DamageTriggerCondition.Taken,
            _ => throw new AbilityException($"'{card}' damage qualifier must be 'dealt' or 'taken'"),
        } : throw new AbilityException($"'{card}' damage qualifier must be a string");
    }

    private static AbilityType TriggerType(JsonElement trigger, string card)
    {
        string timing = Text(trigger, "timing")
            ?? throw new AbilityException($"a trigger on '{card}' has no 'timing'");
        if (!Enum.TryParse(timing, ignoreCase: false, out AbilityType type))
        {
            throw new AbilityException(
                $"'{card}' has timing '{timing}', which is not an ability type");
        }
        return type;
    }

    /// <summary>The card one role of the occurrence must be or the criteria it must meet, or null for no constraint.</summary>
    /// <remarks>
    /// A word names one card and a map states the general card selector's criteria. Which
    /// words name a card before an ability resolves is ours: the card itself (rr:this), the
    /// card it is attached to (rr:attach-to), the offered player's identity (rr:you-your) and
    /// the villain (pack:mc03:new-rules).
    /// </remarks>
    internal static AbilityTriggerRole? Role(JsonElement trigger, string name, string card)
    {
        if (!trigger.TryGetProperty(name, out var value)) return null;
        var location = new AbilityLocation(card, 0, "trigger").Child(name);
        if (value.ValueKind == JsonValueKind.Object)
            return AbilityTriggerRole.Meeting(AbilityCardFilterLowering.Role(Value(value, card), location));
        return Text(trigger, name) switch
        {
            "this" => AbilityTriggerRole.Of(AbilityTriggerReference.This),
            "attachedTo" => AbilityTriggerRole.Of(AbilityTriggerReference.AttachedTo),
            "you" => AbilityTriggerRole.Of(AbilityTriggerReference.You),
            "theVillain" => AbilityTriggerRole.Of(AbilityTriggerReference.TheVillain),
            var word => throw location.Error(
                $"'{word}' does not name a card; expected 'this', 'attachedTo', 'you', 'theVillain' or the criteria the card must meet"),
        };
    }

    /// <summary>
    /// The triggering condition, which two ability types do not have.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>rr:ability.5</c>: "An ability prefaced by a bold timing trigger
    /// followed by a colon is referred to as a triggered ability. An ability
    /// without a bold timing trigger is referred to as a constant ability."
    /// A constant is the half that is not, so there is no occurrence to name.
    /// </para>
    /// <para>
    /// A "Setup" ability is the other, and for a different reason: it <i>is</i>
    /// a triggered ability, but <c>rr:setup-triggered-ability.2</c> times it to
    /// a step of setup rather than to something happening in the game. Setup is
    /// not on the agenda, so no condition in <c>StepConditions.EveryCondition</c> names
    /// it — and inventing one would put a triggering condition nothing produces
    /// into the data, which is the failure the whole dataset is held against
    /// the engine to avoid.
    /// </para>
    /// <para>
    /// <b>Refused rather than ignored</b>, for the reason the class remarks
    /// give. An <c>event</c> on one of these is not a harmless extra key — it
    /// is the author having believed the card triggers on something, and the
    /// whole point of reading it back is to say so.
    /// </para>
    /// <para>
    /// A condition nothing produces is refused for the same reason as an
    /// <c>alsoHappened</c> nothing produces: the vocabulary is the engine's
    /// spelling of a triggering condition, and a row that names one outside it
    /// is a card that loads and never fires. That the refusal is at load, and
    /// not left to a test over the shipped book, is the engine's choice.
    /// </para>
    /// </remarks>
    internal static string? Event(JsonElement trigger, string card, AbilityType type)
    {
        string? when = Text(trigger, "event");

        if (type is AbilityType.Constant or AbilityType.Setup)
        {
            return when is null
                ? null
                : throw new AbilityException(
                    $"'{card}' is '{type}' and triggers on '{when}'. That ability type is "
                    + "not timed to an occurrence and so names no triggering condition");
        }

        if (when is null) throw new AbilityException($"a trigger on '{card}' has no 'event'");

        // A resource ability and a Special are reached by the payment and
        // Special-resolution calls, and their event is the label of that call.
        if (type is AbilityType.Resource or AbilityType.Special || StepConditions.Produces(when))
        {
            return when;
        }

        throw new AbilityException(
            $"'{card}' triggers on '{when}', and no step in this engine produces that "
            + "triggering condition");
    }

    /// <summary>
    /// The form a triggered ability requires, or null —
    /// <c>rr:player-turn.5.1</c>.
    /// </summary>
    /// <remarks>
    /// "If the action ability is preceded by <b>Hero</b> or <b>Alter-Ego</b>,
    /// the player must be in the specified form in order to trigger the
    /// ability." A closed set, because it is a form and not a predicate: the
    /// only two the parenthesis ever names are the two an identity has.
    /// </remarks>
    internal static string? Form(JsonElement trigger, string card)
    {
        string? form = Text(trigger, "form");
        if (form is null || form == Forms.Hero || form == Forms.AlterEgo)
        {
            return form;
        }

        throw new AbilityException(
            $"'{card}' requires the form '{form}', and an ability may require "
            + $"'{Forms.Hero}' or '{Forms.AlterEgo}'");
    }

    /// <summary>
    /// A second triggering condition of the same occurrence, or null.
    /// </summary>
    /// <remarks>
    /// Held against <c>StepConditions.EveryCondition</c> exactly as
    /// a trigger's event is, and for the same reason: the vocabulary is the
    /// engine's spelling of a triggering condition rather than a DSL word, so a
    /// name nothing produces is a card that would never fire and this is where
    /// that is caught.
    /// </remarks>
    internal static string? Also(JsonElement trigger, string card)
    {
        string? also = Text(trigger, "alsoHappened");
        if (also is null || StepConditions.EveryCondition.Contains(also))
        {
            return also;
        }

        throw new AbilityException(
            $"'{card}' asks whether '{also}' also happened, and no step in this engine "
            + "produces that triggering condition");
    }

    /// <summary>
    /// Whose opportunity a triggered ability is, or null for its controller's.
    /// </summary>
    /// <remarks>
    /// A closed set: "the seat this happened to" and "you" are relations between
    /// a card and an occurrence's player, and naming them is what stops the
    /// field becoming a general predicate. The words are the ones the effect
    /// tree already binds a player with, so a card reads the same
    /// phrase the same way in both halves.
    /// </remarks>
    internal static string? Whose(JsonElement trigger, string card)
    {
        string? whose = Text(trigger, "player");
        if (whose is null
            || whose == AbilityPlayers.TriggerPlayer
            || whose == AbilityPlayers.You)
        {
            return whose;
        }

        throw new AbilityException(
            $"'{card}' offers its ability to '{whose}', and an ability may be offered to "
            + $"'{AbilityPlayers.TriggerPlayer}', '{AbilityPlayers.You}', "
            + "or to whoever controls its card");
    }

}
