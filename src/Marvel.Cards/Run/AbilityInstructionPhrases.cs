using Marvel.Cards.Dsl;

namespace Marvel.Cards.Run;

/// <summary>Phrases of the instructions a card action or a fixed instruction names.</summary>
/// <remarks>The wording is ours; each states the instruction its marker names.</remarks>
internal static class AbilityInstructionPhrases
{
    /// <summary>The instruction applied to <paramref name="cards"/>: "exhaust all allies".</summary>
    internal static string Card(AbilityCardInstruction instruction, string cards) => instruction switch
    {
        AbilityCardInstruction.Exhaust => $"exhaust {cards}",
        AbilityCardInstruction.Ready => $"ready {cards}",
        AbilityCardInstruction.Discard => $"discard {cards}",
        AbilityCardInstruction.DiscardEach => $"discard each of {cards}",
        AbilityCardInstruction.Reveal => $"reveal {cards}",
        AbilityCardInstruction.AttachTo => $"attach this card to {cards}",
        AbilityCardInstruction.GiveAdditionalBoost => $"give {cards} an additional boost card",
        AbilityCardInstruction.SoakDamage => $"place the prevented damage on {cards}",
        AbilityCardInstruction.ReplaceThreatWithDamage => $"instead of placing that threat, deal that much damage to {cards}",
        AbilityCardInstruction.ResolveSpecials => $"resolve the Specials on {cards}",
        AbilityCardInstruction.PreventThreatRemoval => $"threat cannot be removed from {cards}",
        AbilityCardInstruction.PreventThwarting => $"{cards} cannot be thwarted",
        AbilityCardInstruction.PreventReady => $"{cards} cannot ready",
        AbilityCardInstruction.DeclareDefender => $"declare {cards} as the defender",
        AbilityCardInstruction.MoveActiveCounter => $"move the active villain counter to {cards}",
        _ => throw new InvalidOperationException($"card instruction '{instruction}' has no phrase"),
    };

    internal static string Fixed(AbilityEffect.Fixed instruction) => instruction.Instruction switch
    {
        AbilityFixedInstruction.PlayersWin => "the players win the game",
        AbilityFixedInstruction.CaptureKangStageOneDefeat => "record the defeat of this Kang stage",
        AbilityFixedInstruction.CaptureKangStageTwoDefeat => "record the defeat of this Kang stage",
        AbilityFixedInstruction.CaptureKangLocalCompletion => "store Dominion and keep this completed stage until the end of the phase",
        AbilityFixedInstruction.SplitKangStageTwo => "split the next Kang stage among the game areas",
        AbilityFixedInstruction.RevealKangStageThree => "reveal the final Kang stage",
        AbilityFixedInstruction.PutKangNemesesIntoPlay => "search for each Kang nemesis and put it into play",
        AbilityFixedInstruction.AdvanceMainScheme => "advance to the next main scheme",
        AbilityFixedInstruction.UseAttackForThwart => "use ATK instead of THW for this thwart, including ally consequential damage",
        AbilityFixedInstruction.ReadyUndamagedDefender => "ready your defending hero if that attack deals it no damage",
        AbilityFixedInstruction.CancelOccurrence => "cancel it",
        AbilityFixedInstruction.ReplaceReady => "instead of readying this card's host, leave it exhausted",
        AbilityFixedInstruction.CancelBoostIcons => "cancel the boost icons on that boost card",
        AbilityFixedInstruction.CancelBoostAbility => "cancel the ability on that boost card",
        AbilityFixedInstruction.IncreaseBoostCount => "count 1 more boost icon",
        AbilityFixedInstruction.DecreaseBoostCount => "count 1 fewer boost icon",
        AbilityFixedInstruction.CountDiscardedInstead => "count the icons on the card discarded this way instead",
        AbilityFixedInstruction.CancelWhenRevealed => "cancel the revealed card's When Revealed effects",
        AbilityFixedInstruction.AlsoAttackEachOtherHero => "the attack is also made against each other hero",
        AbilityFixedInstruction.MakeAttackIndirect => "the attack's damage is indirect",
        AbilityFixedInstruction.PreventAttackDamage => "prevent all damage from the attack",
        AbilityFixedInstruction.ReflectAttackDamage => "deal the attack's damage to this card's host instead",
        AbilityFixedInstruction.PreventPlayerAttackDamage => "prevent all damage the attack would deal to the enemy",
        AbilityFixedInstruction.PlaceAccelerationToken => "place 1 acceleration token",
        AbilityFixedInstruction.GenerateTopDiscard => "generate the resources printed on the top card of your discard pile",
        AbilityFixedInstruction.MakeTheCall => "play an ally from a player's discard pile",
        AbilityFixedInstruction.PlaySharedHeroTraitCard =>
            "play a card from your hand that shares a trait with your hero, reducing its cost by 1",
        AbilityFixedInstruction.PlayIgnoringResourceCost => "play a card from your hand, ignoring its resource cost",
        AbilityFixedInstruction.RequireAllyDefender => "an ally must defend for the engaged player",
        AbilityFixedInstruction.RequireAttackedPlayerAllyDefender => "an ally of the attacked player must defend",
        AbilityFixedInstruction.GainEnvironmentTraits => "this card has the traits of each environment in play",
        AbilityFixedInstruction.BlankTechPlayerCards => "blank each TECH player card in play",
        AbilityFixedInstruction.PreventSideSchemeDeparture => "this side scheme cannot leave play",
        AbilityFixedInstruction.DiscardOtherEnvironments => "discard each other environment",
        AbilityFixedInstruction.PeekAnyDeck => "look at the top card of a deck of your choice",
        AbilityFixedInstruction.StunUndamagedDefendersAttacker =>
            "stun the attacking enemy if your defending hero takes no damage from that attack",
        _ => throw new InvalidOperationException($"fixed instruction '{instruction.Instruction}' has no phrase"),
    };
}
