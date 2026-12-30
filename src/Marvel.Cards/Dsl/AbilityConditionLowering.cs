using static Marvel.Cards.Dsl.AbilityLowering;
using static Marvel.Cards.Dsl.AbilityBookLowering;
using static Marvel.Cards.Dsl.AbilityConditionLowering;
using static Marvel.Cards.Dsl.AbilityCostLowering;
using static Marvel.Cards.Dsl.AbilityEffectLowering;
using static Marvel.Cards.Dsl.AbilityModifierLowering;
using static Marvel.Cards.Dsl.AbilityProcedureLowering;
using static Marvel.Cards.Dsl.AbilitySelectorLowering;
using System.Collections.Immutable;
using Marvel.Rules.State;

namespace Marvel.Cards.Dsl;

internal static class AbilityConditionLowering
{
    /// <summary>Lowers every operand and field of a supported condition.</summary>
    internal static AbilityCondition LowerCondition(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        var node = Operation(value, location);
        var child = location.Child(node.Kind);
        var argument = node.Argument;
        return node.Kind switch
        {
            "and" => new AbilityCondition.All(Conditions(argument, child)),
            "or" => new AbilityCondition.Any(Conditions(argument, child)),
            "not" => new AbilityCondition.Negated(LowerCondition(argument, child)),
            "revealedFromEncounterDeck" => Flag(argument, child, "trigger", AbilityConditionFact.RevealedFromEncounterDeck),
            "damageFromAttack" => Flag(argument, child, "trigger", AbilityConditionFact.DamageFromAttack),
            "inAttackChain" => Flag(argument, child, "attack", AbilityConditionFact.InAttackChain),
            "finalStep" => Flag(argument, child, "true", AbilityConditionFact.FinalStep),
            "canMakeTheCall" => Flag(argument, child, "game", AbilityConditionFact.CanMakeTheCall),
            "attackDamagedYou" => Flag(argument, child, "you", AbilityConditionFact.AttackDamagedYou),
            "attackDamaged" => Flag(argument, child, "trigger.target", AbilityConditionFact.AttackDamaged),
            "inExpertMode" => Flag(argument, child, "expert", AbilityConditionFact.InExpertMode),
            // Engine choice: "First Player Action" is an action whose resolving player is the first player.
            "isFirstPlayer" => Flag(argument, child, "you", AbilityConditionFact.IsFirstPlayer),
            "defeatedByYou" => Flag(argument, child, "you", AbilityConditionFact.DefeatedByYou),
            "heroDefended" => Flag(argument, child, "you", AbilityConditionFact.HeroDefended),
            "heroBasicDefended" => Flag(argument, child, "you", AbilityConditionFact.HeroBasicDefended),
            "undefendedAttack" => Flag(argument, child, "you", AbilityConditionFact.UndefendedAttack),
            "defeatedBy" => Flag(argument, child, "consequentialDamage", AbilityConditionFact.DefeatedByConsequentialDamage),
            "threatCause" => new AbilityCondition.CausedThreat(Text(argument, child) switch
            {
                "villainPhase" => ThreatCause.VillainPhase,
                "enemyScheme" => ThreatCause.EnemyScheme,
                "incite" => ThreatCause.Incite,
                "cardAbility" => ThreatCause.CardAbility,
                var cause => throw child.Error($"'{cause}' is not a threat cause"),
            }),
            "exists" => new AbilityCondition.Exists(SelectCards(argument, child)),
            "canThwart" => new AbilityCondition.CanThwart(SelectCards(argument, child)),
            "canLegalPractice" => new AbilityCondition.LegalPractice(SelectCards(argument, child)),
            "canAutomaticThwart" => new AbilityCondition.AutomaticThwart(SelectCards(argument, child)),
            "markedThisRound" => new AbilityCondition.MarkedThisRound(Text(argument, child)),
            "namedInPlay" => new AbilityCondition.NamedInPlay(Text(argument, child)),
            "atLeast" => AtLeast(argument, child),
            "inForm" => InForm(argument, child),
            "activationIs" => new AbilityCondition.ActivationIs(Text(argument, child) switch
            {
                "attack" => true,
                "scheme" => false,
                var kind => throw child.Error($"'{kind}' is not an enemy activation kind"),
            }),
            "hasStatus" => CardText(argument, child, "status", AbilityCardTextProperty.Status),
            "hasTrait" => CardText(argument, child, "trait", AbilityCardTextProperty.Trait),
            "cardSet" => CardText(argument, child, "set", AbilityCardTextProperty.Set),
            "cardClass" => CardText(argument, child, "class", AbilityCardTextProperty.Class),
            "isTitle" => CardText(argument, child, "title", AbilityCardTextProperty.Title),
            "isKind" => IsKind(argument, child),
            "isInPlay" => new AbilityCondition.IsInPlay(SelectCards(argument, child)),
            "wasDefeatedByDamage" => new AbilityCondition.WasDefeatedByDamage(SelectCards(argument, child)),
            "wasDefeated" => new AbilityCondition.WasDefeated(SelectCards(argument, child)),
            "defendedBy" => new AbilityCondition.DefendedBy(SelectCards(argument, child)),
            "isYourIdentity" => new AbilityCondition.IsYourIdentity(SelectCards(argument, child)),
            "isEnemyAttacker" => new AbilityCondition.IsEnemyAttacker(SelectCards(argument, child)),
            _ => throw child.Error($"'{node.Kind}' is not a condition"),
        };
    }

    /// <summary>Lowers a player relation without consulting the board.</summary>
    internal static AbilityPlayer LowerPlayer(AbilityValue value, AbilityLocation location)
    {
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(location);
        return Text(value, location) switch
        {
            "trigger.player" => AbilityPlayer.TriggerPlayer,
            "you" => AbilityPlayer.You,
            "controller" => AbilityPlayer.Controller,
            "chosenPlayer" => AbilityPlayer.ChosenPlayer,
            "engagedPlayer" => AbilityPlayer.EngagedPlayer,
            "firstPlayer" => AbilityPlayer.FirstPlayer,
            "defeater" => AbilityPlayer.Defeater,
            "activatedOrEngagedPlayer" => AbilityPlayer.ActivatedOrEngagedPlayer,
            var name => throw location.Error($"'{name}' is not a player relation"),
        };
    }

    internal static ImmutableArray<AbilityCondition> Conditions(AbilityValue value, AbilityLocation location)
    {
        if (value is not AbilityValue.List list)
        {
            throw location.Error("expected a list of conditions");
        }
        var builder = ImmutableArray.CreateBuilder<AbilityCondition>(list.Values.Count);
        for (int index = 0; index < list.Values.Count; index++)
        {
            builder.Add(LowerCondition(list.Values[index], location.Item(index)));
        }
        return builder.MoveToImmutable();
    }

    internal static AbilityCondition.Flag Flag(
        AbilityValue value, AbilityLocation location, string expected, AbilityConditionFact kind)
    {
        FixedWord(value, location, expected);
        return new(kind);
    }

    internal static AbilityCondition.AtLeast AtLeast(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "value", "count");
        if (AbilityPaymentMeasureLowering.PaidType(Required(fields, "value", location), Required(fields, "count", location), location)
            is { } paid) return paid;
        return new(Number(Required(fields, "value", location), location.Child("value")),
            Number(Required(fields, "count", location), location.Child("count")));
    }

    internal static AbilityCondition.InForm InForm(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "form", "title");
        return new(LowerPlayer(Required(fields, "player", location), location.Child("player")), FormName(fields, location));
    }

    /// <summary>The form the <c>form</c> and optional <c>title</c> slots name.</summary>
    /// <remarks>
    /// A form's type is card data, as a trait is: hero and alter-ego are the two an identity face
    /// gives, and any other is the type a card's "[type] form" keyword prints, in lower case as
    /// the card facts hold it. A type no card prints names a form no player is ever in.
    /// </remarks>
    internal static AbilityFormName FormName(IReadOnlyDictionary<string, AbilityValue> fields, AbilityLocation location)
    {
        string form = FormType(Text(Required(fields, "form", location), location.Child("form")), location.Child("form"));
        string? title = OptionalText(fields, "title", location);
        if (title is not null && string.IsNullOrWhiteSpace(title)) throw location.Child("title").Error("expected a title");
        return new(form, title);
    }

    /// <summary>A form's type as a row writes it: card data in lower case, as the card facts hold a keyword's type.</summary>
    internal static string FormType(string form, AbilityLocation location) =>
        string.IsNullOrWhiteSpace(form) || form.Any(char.IsUpper)
            ? throw location.Error("expected a form's type in lower case") : form;

    /// <summary>The resolving player's identity while that player is in a form: <c>inForm</c> where a card is read.</summary>
    /// <remarks>
    /// rr:form-change-form.4 and .5 make "your hero" name no card while you are in alter-ego form,
    /// and the reverse. Only <c>you</c> is read: no printed card refers to another player's
    /// identity in one form by a reference of its own, so that limit is ours.
    /// </remarks>
    internal static AbilityCardSelection.Bound IdentityInForm(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "player", "form", "title");
        if (LowerPlayer(Required(fields, "player", location), location.Child("player")) != AbilityPlayer.You)
            throw location.Child("player").Error("an identity in a form is read only of 'you'");
        return AbilityCardSelection.Bound.IdentityIn(FormName(fields, location));
    }

    /// <summary>A printed classification, as the card dataset spells it.</summary>
    internal static string CardClassName(AbilityValue value, AbilityLocation location)
    {
        string text = Text(value, location);
        return text is "Aggression" or "Justice" or "Leadership" or "Protection" or "Basic" or "Hero" or "'Pool"
            ? text : throw location.Error($"'{text}' is not a card class");
    }

    internal static AbilityCondition.CardText CardText(
        AbilityValue value, AbilityLocation location, string name, AbilityCardTextProperty property)
    {
        var fields = Fields(value, location, "card", name);
        string text = property == AbilityCardTextProperty.Class
            ? CardClassName(Required(fields, name, location), location.Child(name))
            : Text(Required(fields, name, location), location.Child(name));
        if (property == AbilityCardTextProperty.Status
            && text is not (Statuses.Tough or Statuses.Stunned or Statuses.Confused))
        {
            throw location.Child(name).Error($"'{text}' is not a status");
        }
        return new(SelectCards(Required(fields, "card", location), location.Child("card")), property, text);
    }

    internal static AbilityCondition.IsKind IsKind(AbilityValue value, AbilityLocation location)
    {
        var fields = Fields(value, location, "card", "kind");
        var authored = Required(fields, "kind", location);
        // Engine spelling: only this condition tests for the villain kind; other
        // kind-filtered instructions keep their existing closed vocabulary.
        var kind = authored is AbilityValue.Word { Value: "villain" } ? CardKind.EncounterVillain
            : ConditionCardKind(authored, location.Child("kind"));
        return new(SelectCards(Required(fields, "card", location), location.Child("card")), kind);
    }

    internal static CardKind ConditionCardKind(AbilityValue value, AbilityLocation location)
    {
        string name = Text(value, location);
        return name switch
        {
            "sideScheme" => CardKind.EncounterSideScheme,
            "minion" => CardKind.Minion,
            "ally" => CardKind.Ally,
            "upgrade" => CardKind.Upgrade,
            "treachery" => CardKind.Treachery,
            "attachment" => CardKind.Attachment,
            "environment" => CardKind.Environment,
            _ => throw location.Error($"'{name}' is not a supported condition card kind"),
        };
    }
}
