using Marvel.Cards.Dsl;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;

namespace Marvel.Cards.Run;

// Stateless card and binding queries. Results never allocate board areas or
// record information exposure; execution owns those effects.
internal static class AbilityCardQueries
{
    internal static IReadOnlyList<Card> Cards(
        AbilityCardQuery query, AbilityQueryContext cast, AbilityProgram? program = null) =>
        new CardQueryEvaluator(cast, program).Evaluate(query);
    internal static Card? Named(AbilityCardBinding name, AbilityQueryContext cast) => name switch
    {
        AbilityCardBinding.This => cast.SourceReference,
        AbilityCardBinding.That => cast.Altered,

        // "Stun **the attacking character**." Not the attacking player:
        // `rr:ally.2` lets a player attack with an ally, and `rr:you-your.15`
        // is emphatic that an ally's attack is *not* performed by that player's
        // identity -- so Shocker stuns whichever character swung, and the
        // player standing behind it is untouched.
        AbilityCardBinding.TriggerActor => TriggerActor(cast),

        AbilityCardBinding.TriggerTarget => TriggerTarget(cast),

        // The card a `chooseCard` was answered with. Null while the ability is
        // still asking, which is why nothing before the answer can read it.
        AbilityCardBinding.Chosen => cast.Chosen,

        // "Your hero" and not "you". `rr:form-change-form.5`: "while a player
        // is in alter-ego form, card abilities that interact with their hero do
        // not interact with their identity" -- so this names nothing at all
        // when the player has flipped down, and a card that has something to
        // say about that says it with `exists`.
        AbilityCardBinding.YourHero => Forms.In(
            cast.World, cast.World.Seats[Resolver(cast)], cast.World.Facts, Forms.Hero)
            ? cast.World.Seats[Resolver(cast)].IdentityCard
            : null,

        // The other half of the form-specific reference. `rr:form-change-form.4`
        // says a hero-form identity is not its alter-ego for card abilities,
        // just as `.5` says an alter-ego-form identity is not its hero.
        AbilityCardBinding.YourAlterEgo => Forms.In(
            cast.World, cast.World.Seats[Resolver(cast)], cast.World.Facts, Forms.AlterEgo)
            ? cast.World.Seats[Resolver(cast)].IdentityCard
            : null,

        // `rr:you-your.5`: "if a card ability places a status card on 'you'
        // (such as 'you are stunned'), the player resolving that card ability
        // places that status card on their identity." `rr:you-your` opens with
        // the general form -- "if the word 'you' **can** be resolved as
        // referring to the player's identity, it **must** be resolved as such"
        // -- so "you" is a card here whenever a card is what is wanted.
        // "The player who defeated this scheme confuses their identity."
        // `rr:you-your.5` is why this answers an identity rather than a seat:
        // a status card placed on a player goes on their identity.
        AbilityCardBinding.Defeater => cast.Defeat is { ResponsiblePlayer: >= 0 } defeated
            ? cast.World.Seats[defeated.ResponsiblePlayer].IdentityCard
            : throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' names the player who defeated a card, and no player "
                + "did"),

        // "The **activating enemy** gets +2 SCH and +2 ATK for this
        // activation." A boost card is turned faceup in the middle of an
        // activation and its own occurrence is about the boost card, so the
        // enemy is read off the board rather than off the moment --
        // `rr:activation` is what makes one answer serve an attack and a scheme
        // alike.
        AbilityCardBinding.ActivatingEnemy => cast.World.Activation is { } activating
            ? cast.World.Cards[activating.Enemy]
            : BoostedEnemy(cast) ?? throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' names the activating enemy, and no enemy is "
                + "activating"),

        // "After **an ally** is defeated by anything other than consequential
        // damage." The card the occurrence defeated, which is not its subject:
        // an attack keeps its participants in actor and target roles, and the
        // ally that died is a second thing the same moment did.
        AbilityCardBinding.Defeated => cast.Defeat is { } killed
            ? cast.World.Cards[killed.Card]
            : throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' names the defeated card, and nothing was defeated"),

        AbilityCardBinding.You => cast.World.Seats[Resolver(cast)].IdentityCard,
        AbilityCardBinding.AttachedTo => cast.Source.Area.Host >= 0 ? cast.World.Cards[cast.Source.Area.Host] : null,
        AbilityCardBinding.TriggerSubject => cast.Occurrence.Subject >= 0
            ? cast.World.Cards[cast.Occurrence.Subject]
            : null,
        _ => Remembered(name, cast),
    };

    private static Card? Remembered(AbilityCardBinding name, AbilityQueryContext cast) => name switch
    {
        AbilityCardBinding.DiscardedEvent => DiscardedEvent(cast),
        // rr:defend-defense.6: without a defending character the attack is
        // undefended, including when a boost ability defeats its defending ally.
        AbilityCardBinding.DefendingCharacter => CurrentDefender(cast.World),
        _ => AbilityResolutionMemoryCards.Named(name, cast),
    };

    private static Card? TriggerActor(AbilityQueryContext cast)
    {
        if (cast.Occurrence.Actor < 0) return null;
        var actor = cast.World.Cards[cast.Occurrence.Actor];
        // rr:villain-defeat.3.1: a configured same-title successor is the same character.
        if (cast.Occurrence.ActorFacts is { IsVillain: true } villain && !DeckTypes.IsInPlay(actor.Area.Type))
            return VillainSuccessor(cast.World, cast.Occurrence, actor, villain);
        // rr:leaves-play.1: a departed card is "a new copy of the card".
        // Retained facts still identify what happened; effects cannot follow a new copy.
        return cast.Occurrence.ActorFacts?.Incarnation is { } incarnation
            && actor.Incarnation != incarnation || LeftPlay(cast.Occurrence.ActorFacts, actor) ? null : actor;
    }

    // A participant captured in play, or found gone when its attack's occurrence was made, that
    // now lies outside play. A card's incarnation rises only when it enters play, so the copy a
    // defeat leaves in a discard pile still carries the participant's.
    private static bool LeftPlay(OccurrenceCard? participant, Card card) =>
        participant is { InPlay: true } or { Departed: true } && !DeckTypes.IsInPlay(card.Area.Type);

    /// <summary>The in-play stage that succeeded a departed attacking villain, if any.</summary>
    internal static Card? VillainSuccessor(World world, Occurrence occurrence, Card actor, OccurrenceCard villain) =>
        occurrence.ReceivedAttackDamage
            .Where(damage => damage.Attacker.Card == actor.ObjectId && damage.Attacker.Incarnation == villain.Incarnation)
            .SelectMany(damage => damage.AttackerStages)
            .Select(stage => (Facts: stage, Card: world.Cards[stage.Card]))
            .Where(stage => stage.Card.Incarnation == stage.Facts.Incarnation && DeckTypes.IsInPlay(stage.Card.Area.Type))
            .Select(stage => stage.Card).FirstOrDefault();

    private static Card? DiscardedEvent(AbilityQueryContext cast)
    {
        // rr:event places the resolved event in its owner's discard pile.
        // Ruling 7f69f006cddce07e: recovery happens after full resolution;
        // an event removed from the game cannot be recovered this way.
        if (!cast.Occurrence.Is(Steps.CardPlayed) || cast.Occurrence.Subject < 0)
            return null;
        var card = cast.World.Cards[cast.Occurrence.Subject];
        return card.Owner == Resolver(cast) && card.Owner == cast.Occurrence.Player
            && EffectiveCards.Kind(card, cast.World.Facts) == CardKind.Event
            && card.Area.Type == DeckType.DiscardPile
            && card.Area.PlayArea == PlayArea.Of(card.Owner)
                ? card : null;
    }

    private static Card? CurrentDefender(World world)
    {
        if (world.Attack is not { Defender: >= 0 } attack) return null;
        var defender = world.Cards[attack.Defender];
        return DeckTypes.IsInPlay(defender.Area.Type) ? defender : null;
    }
    private static Card? TriggerTarget(AbilityQueryContext cast)
    {
        int id = cast.TriggeringAttack?.Card ?? cast.Occurrence.Target;
        if (id < 0) return null;
        var target = cast.World.Cards[id];
        // rr:leaves-play.1: the card a defeated target left in a discard pile is "a new copy".
        return cast.TriggeringAttack is { } attack && attack.Incarnation != target.Incarnation
            || LeftPlay(cast.TriggeringAttack is null ? cast.Occurrence.TargetFacts : null, target)
            ? null : target;
    }

    /// <summary>Cards a printed title reference denotes — <c>rr:referential-ability</c>.</summary>
    /// <remarks>
    /// The Rules Reference supplies the precedence; the set-name normalization
    /// is the engine's mapping from the vendored dataset to “associated with
    /// the same identity.” A unique title needs no tie-break. When the title is
    /// shared, self wins, then the identity family, then cards on the same side
    /// of the encounter/player boundary as the source.
    /// </remarks>
    internal static List<Card> ReferencedByTitle(string title, AbilityQueryContext cast)
    {
        bool HasPrintedTitle(Card card) => card.Faces.Any(face => string.Equals(
            cast.World.Facts.Title(face), title, StringComparison.Ordinal));

        bool ShowsTitle(Card card) => card.FaceUp
            && !EffectiveCards.HasProfile(card)
            && string.Equals(
                cast.World.Facts.Title(card.FaceId), title, StringComparison.Ordinal);

        if (HasPrintedTitle(cast.Source))
        {
            // A self-reference continues to name its source after a cost moves
            // that card out of play; rr:initiating-abilities.3 lets it finish.
            return [cast.Source];
        }

        var matches = cast.World.Areas
            .Where(area => DeckTypes.IsInPlay(area.Type))
            .SelectMany(area => area.Cards)
            .Where(card => !EffectiveCards.HasProfile(card) && HasPrintedTitle(card))
            .ToList();
        if (matches.Count <= 1)
        {
            return [.. matches.Where(ShowsTitle)];
        }

        string associated = IdentityAssociation(
            cast.World.Facts.EncounterSet(cast.Source.FaceId));
        if (associated.Length > 0)
        {
            var sameIdentity = matches.Where(card => string.Equals(
                    IdentityAssociation(cast.World.Facts.EncounterSet(card.FaceId)),
                    associated,
                    StringComparison.Ordinal))
                .ToList();
            if (sameIdentity.Count > 0)
            {
                // The higher tier remains the reference even when its title
                // is on an inactive identity face. Form legality can make the
                // result empty; it cannot fall through to an unrelated card.
                return [.. sameIdentity.Where(ShowsTitle)];
            }
        }

        bool playerCard = IsPlayerCard(cast.World.Facts, cast.Source);
        return [.. matches.Where(card =>
            IsPlayerCard(cast.World.Facts, card) == playerCard
            && ShowsTitle(card))];
    }

    private static string IdentityAssociation(string set)
    {
        string[] suffixes =
        [
            "_nemesis",
            "_sense_deck",
            "_invocation_deck",
            "_gift_deck",
            "_labor_deck",
            "_weather_deck",
        ];
        foreach (string suffix in suffixes)
        {
            if (set.EndsWith(suffix, StringComparison.Ordinal))
            {
                return set[..^suffix.Length];
            }
        }
        return set;
    }

    /// <summary>The requested nemesis role remaining in the player's set-aside pile.</summary>
    internal static Card? Aside(AbilityQueryContext cast, CardKind kind) =>
        cast.World.Seats[cast.Player].Nemesis.Cards
            .FirstOrDefault(card => EffectiveCards.Kind(card, cast.World.Facts) == kind
                && (kind != CardKind.Minion || cast.World.Facts.IsNemesisMinion(card.FaceId)));

    /// <summary>
    /// Which player is resolving this ability, or a refusal.
    /// </summary>
    /// <remarks>
    /// <b>An encounter card's ability does not always have one.</b> A "When
    /// Defeated" on a minion belongs to nobody until somebody defeats it, and
    /// the cards say whose it is themselves — "the player who defeated Fabian
    /// Cortez". Until <c>Defeat</c> carries that, a card that asks for a player
    /// it has not got is refused by name rather than reaching for the first
    /// one.
    /// </remarks>
    internal static int DefeatingPlayer(AbilityQueryContext cast) => cast.Defeat is { ResponsiblePlayer: >= 0 } defeat
        ? defeat.ResponsiblePlayer : throw new RulesNotImplementedException("the triggering defeat names no defeating player");

    /// <summary>The seat the source is activating against, while it is the activating enemy.</summary>
    /// <remarks>
    /// <c>rr:activation.2</c>: a minion "activates against" a player. Ruling
    /// 13454feafb65378b reads Kang (Master of Time)'s "your play area" from the
    /// player "he was activating against, not necessarily the player he was
    /// engaged with"; outside his activation no player is activated against.
    /// </remarks>
    internal static int? ActivatedAgainst(World world, Card source) =>
        world.Activation is { } activation && activation.Enemy == source.ObjectId ? activation.Player : null;

    internal static int Resolver(AbilityQueryContext cast) => cast.Player >= 0
        ? cast.Player
        : throw new RulesNotImplementedException(
            $"'{cast.Source.FaceId}' asks who is resolving it, and an encounter card's "
            + "ability has no player unless the card says which");

    internal static Card ChosenPlayer(AbilityQueryContext cast) =>
        (cast.PlayerSelection ?? cast.Chosen) is { Owner: >= 0 } chosen
            ? chosen
            : throw new RulesNotImplementedException(
                $"'{cast.Source.FaceId}' asks for the chosen player before one was chosen");


    internal static bool IsPlayerCard(ICardFacts facts, Card card) =>
        CardControl.IsPlayerCard(facts, card);

    internal static int ControllerOf(World world, Card card) =>
        CardControl.ControllerOf(world, card);


    internal static IReadOnlyList<Card> InArea(World world, DeckType type, PlayArea playArea) =>
        world.Areas.FirstOrDefault(area => area.Type == type && area.PlayArea == playArea && area.Host == -1)?.Cards ?? [];

    /// <summary>The enemy a resolving boost card was turned faceup for, after its activation ended.</summary>
    /// <remarks>
    /// rr:player-elimination.5: "If a player is eliminated partway through the resolution of
    /// an ability, resolve the entire ability", while .5.1 ends that player's attack. A boost
    /// ability's "this enemy" is still the enemy the card was dealt to; an additional boost card
    /// it gives then waits facedown for that enemy's next activation (rr:boost-boost-icon.6).
    /// </remarks>
    private static Card? BoostedEnemy(AbilityQueryContext cast) =>
        cast.World.Agenda.Current is { Operation: BoostAbilityOperation boost }
            ? cast.World.Cards[boost.Faceup.Enemy] : null;
}
