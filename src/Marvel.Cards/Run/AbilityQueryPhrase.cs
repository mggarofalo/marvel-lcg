using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>How an effect's phrase names the cards a named query selects.</summary>
/// <remarks>The wording is ours; each names the relation its query reads.</remarks>
internal static class AbilityQueryPhrase
{
    internal static string Of(AbilityCardQuery query) => query switch
    {
        AbilityCardQuery.InvocationTop => "the public top of your Invocation deck",
        AbilityCardQuery.StatusCards => "all status cards on characters",
        AbilityCardQuery.Villain => "the villain",
        AbilityCardQuery.VillainInThisGameArea => "the villain in this game area",
        AbilityCardQuery.ObligationsInThisGameArea => "all obligations in this game area",
        AbilityCardQuery.MinionsInThisGameArea => "all minions in this game area",
        AbilityCardQuery.UpgradesOnYourHero => "all upgrades you control attached to your hero",
        AbilityCardQuery.ActiveVillainSideScheme => "the active villain's side scheme",
        AbilityCardQuery.VillainOfAttachedScheme => "the villain corresponding to the attached scheme",
        AbilityCardQuery.VillainsWithLeastSchemeThreat => "each villain whose side scheme has the least threat",
        AbilityCardQuery.VillainsWithMostSchemeThreat => "each villain whose side scheme has the most threat",
        AbilityCardQuery.MainScheme => "the main scheme",
        AbilityCardQuery.YourAsideMinion => "your set-aside minion",
        AbilityCardQuery.YourAsideSideScheme => "your set-aside side scheme",
        AbilityCardQuery.MinionsEngagedWithYou => "all minions engaged with you",
        AbilityCardQuery.IdentitiesWithinPerPlayerLimit => "each identity within its per-player limit",
        AbilityCardQuery.AttachedToThis => "all cards attached to this card",
        AbilityCardQuery.AttachmentsOnThis => "all encounter attachments on this card",
        AbilityCardQuery.UpgradesOnThis => "all upgrades on this card",
        AbilityCardQuery.UncountedDiscarded => "all cards discarded this way, not yet resolved",
        AbilityCardQuery.AttachmentsOnVillain => "all attachments on the villain",
        AbilityCardQuery.BeneathThis => "all cards beneath this card",
        AbilityCardQuery.HeroesAndAllies => "all heroes and allies",
        AbilityCardQuery.HeroAndAllyTargets => "all heroes and allies",
        AbilityCardQuery.SideSchemes => "all side schemes",
        AbilityCardQuery.Enemies => "all enemies",
        AbilityCardQuery.AttackableEnemies => "all enemies that can be attacked",
        AbilityCardQuery.AttackableMinions => "all minions that can be attacked",
        AbilityCardQuery.Schemes => "all schemes",
        AbilityCardQuery.ThwartableSchemes => "all schemes that can be thwarted",
        AbilityCardQuery.PowerTargets => "all targets of this power",
        AbilityCardQuery.YourAsidePile => "all cards set aside for you",
        AbilityCardQuery.IdentitySpecificInYourHand => "all identity-specific cards in your hand",
        AbilityCardQuery.CharactersYouControl => "all characters you control",
        AbilityCardQuery.CharactersYouControlExceptCost =>
            "all characters you control other than the character exhausted for this cost",
        AbilityCardQuery.EnemiesEngagedWithChosenPlayer => "all enemies engaged with the chosen player",
        AbilityCardQuery.VillainAndMinionsEngagedWithYou => "the villain and each minion engaged with you",
        AbilityCardQuery.AlliesYouControl => "all allies you control",
        AbilityCardQuery.Heroes => "all heroes",
        AbilityCardQuery.Identities => "all identities",
        AbilityCardQuery.Characters => "all characters",
        AbilityCardQuery.OtherEnvironments => "all other environments",
        AbilityCardQuery.Villains => "all villains",
        AbilityCardQuery.OtherVillainSideSchemes => "each other villain's side scheme",
        AbilityCardQuery.CardsInPlay => "all cards in play",
        _ => throw new InvalidOperationException($"query '{query}' has no phrase"),
    };
}
