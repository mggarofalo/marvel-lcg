using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>Holds the kernel words of replacement, cancellation and prevention to one reading each.</summary>
/// <remarks>
/// The rows are written for these tests on shipped card codes: 01006 and 01091 are supports the
/// player controls and 01099 is an attachment. What each row says is ours; what it must do is the
/// rule's.
/// </remarks>
public sealed class ReplacementWordTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:would")]
    [Rule("rr:would.1")]
    [Rule("rr:cancel.1")]
    [Rule("rr:cancel.5.1")]
    public void TheInterruptThatSaysWouldResolvesFirstAndACancelledAttackNeverHappens(bool cancelSaysWould)
    {
        // rr:would: the word "establishes a higher timing priority for those abilities than
        // interrupts to the same triggering condition without the word". rr:would.1: once the
        // first changes what is about to occur, "no further interrupts to the original trigger
        // may be used". rr:cancel.1: "Cancel abilities interrupt the initiation of effects and
        // prevent them from resolving"; rr:cancel.5.1: "the canceled effect is not considered
        // to have occurred". One support cancels the attack and the other marks the hero tough;
        // whichever says "would" goes first.
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[
              {"card":"01006","abilities":[{"trigger":{"event":"WhenAttackInitiated","timing":"ForcedInterrupt","would":CANCEL,"actor":"theVillain"},
                "effect":{"cancelOccurrence":"trigger"}}]},
              {"card":"01091","abilities":[{"trigger":{"event":"WhenAttackInitiated","timing":"ForcedInterrupt","would":MARK,"actor":"theVillain"},
                "effect":{"giveStatus":{"card":"you","status":"tough"}}}]}]}
            """.Replace("CANCEL", cancelSaysWould ? "true" : "false", StringComparison.Ordinal)
            .Replace("MARK", cancelSaysWould ? "false" : "true", StringComparison.Ordinal)));
        var (_, world) = Playing(board =>
        {
            InPlay(board, "01006");
            InPlay(board, "01091");
        }, hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var hero = world.Seats[0].IdentityCard;

        world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 2, Subject: villain.ObjectId, Seat: 0));
        var events = Agendas.Finish(world, world.Facts, runner);

        Assert.Equal(!cancelSaysWould, Statuses.Has(world, hero, Statuses.Tough));
        Assert.Equal(0, hero.Damage);
        Assert.DoesNotContain(events, change => change is AttackCompleted);
        Assert.Null(world.Attack);
        Assert.False(world.Agenda.IsBusy);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    [Rule("rr:ability.8")]
    [Rule("rr:ability.8.1")]
    public void AnyPlayerOpensAnAbilityToEveryPlayerAndTheOneWhoUsesItIsYou(bool anyPlayer, int user)
    {
        // rr:ability.8: "Any player can use such an ability on an encounter card", except
        // rr:ability.8.1: "Only the player who controls a player card with an attachment that
        // uses the word 'you' or 'your' can trigger abilities or pay costs on that attachment."
        // The field lifts the exception; the player who uses the ability is its "you".
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01099","abilities":[{"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
              "anyPlayer":ANY,"effect":{"draw":{"player":"you","count":1}}}]}]}
            """.Replace("ANY", anyPlayer ? "true" : "false", StringComparison.Ordinal)));
        Card? attachment = null;
        var (_, world) = Playing(board => attachment = board.CreateCard("01099", board.AreaOf(
                DeckType.UpgradesArea, PlayArea.Of(0), host: board.Seats[0].IdentityCard.ObjectId)),
            heroes: ["spider_man", "captain_marvel"], abilities: runner);
        var offered = runner.Actions(world, user).Where(action => action.Card == attachment!.ObjectId).ToList();

        Assert.Equal(anyPlayer || user == 0, offered.Count == 1);
        if (offered.Count == 0) return;
        int[] hands = [.. world.Seats.Select(seat => seat.Hand.Cards.Count)];
        runner.ExecuteAction(world, new PlayerAction(offered[0], [], []));
        Agendas.Finish(world, world.Facts, runner);

        Assert.Equal(hands[user] + 1, world.Seats[user].Hand.Cards.Count);
        Assert.Equal(hands[1 - user], world.Seats[1 - user].Hand.Cards.Count);
    }

    [Theory]
    [InlineData(true, """{"card":"trigger.target","amount":1}""", 1)]
    [InlineData(false, """{"card":"trigger.target","amount":1}""", 1)]
    [InlineData(true, "\"trigger.target\"", long.MaxValue)]
    [InlineData(false, "\"trigger.target\"", long.MaxValue)]
    [Rule("rr:prevent.1")]
    [Rule("rr:prevent.1.2")]
    public void PreventedDamageIsTakenOffWhatTheTargetTakesWhateverDealsIt(bool attack, string prevention, long amount)
    {
        // rr:prevent.1: "When damage is prevented, reduce the amount of damage the target takes
        // (i.e. the amount of damage that is placed on the target)." rr:prevent.1.2: "If an
        // effect prevents all damage dealt to a character, that character is not considered to
        // have taken damage." An enemy attack and a card effect are prevented alike.
        long unprevented = DamageTaken(attack, null);

        Assert.True(unprevented >= 2, $"the scene deals {unprevented} damage");
        Assert.Equal(Math.Max(0, unprevented - amount), DamageTaken(attack, prevention));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Rule("rr:prevent.2")]
    public void PreventedThreatIsTakenOffWhatIsPlacedWhateverPlacesIt(bool scheme)
    {
        // "When threat is prevented, reduce the amount of threat being assigned before it is
        // placed on the scheme." A villain's scheme and a card ability are prevented alike.
        long unprevented = ThreatPlaced(scheme, prevent: false);

        Assert.True(unprevented >= 1, $"the scene places {unprevented} threat");
        Assert.Equal(unprevented - 1, ThreatPlaced(scheme, prevent: true));
    }

    private static long DamageTaken(bool attack, string? prevention)
    {
        string interrupt = prevention is null ? "" : """
            {"trigger":{"event":"WhenDamageWouldBeDealt","damage":"taken","timing":"ForcedInterrupt","target":"you"},
              "effect":{"preventDamage":PREVENTION}},
            """.Replace("PREVENTION", prevention, StringComparison.Ordinal);
        var runner = new AbilityRunner(AbilityCatalog.Parse("""
            {"cards":[{"card":"01006","abilities":[INTERRUPT
              {"trigger":{"event":"WhenActionTriggered","timing":"Action","subject":"this"},
                "effect":{"dealDamage":{"cards":"you","amount":3}}}]}]}
            """.Replace("INTERRUPT", interrupt, StringComparison.Ordinal)));
        var (_, world) = Playing(board => InPlay(board, "01006"), hero: true, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var hero = world.Seats[0].IdentityCard;

        if (attack)
            world.Agenda.Add(new PhaseStep(new EnemyAttackOperation { DealBoostCards = false },
                1, 2, Subject: villain.ObjectId, Seat: 0));
        else
            runner.ExecuteAction(world, new PlayerAction(Assert.Single(runner.Actions(world, 0)), [], []));
        Agendas.Finish(world, world.Facts, runner);

        Assert.False(world.Agenda.IsBusy);
        return hero.Damage;
    }

    private static long ThreatPlaced(bool scheme, bool prevent)
    {
        var runner = new AbilityRunner(AbilityCatalog.Parse(prevent
            ? """
              {"cards":[{"card":"01006","abilities":[{"trigger":{"event":"WhenThreatWouldBePlaced","timing":"ForcedInterrupt"},
                "effect":{"preventThreat":1}}]}]}
              """
            : """{"cards":[]}"""));
        var (_, world) = Playing(board => InPlay(board, "01006"), hero: !scheme, abilities: runner);
        var villain = world.TheCardIn(DeckType.VillainArea)!;
        var main = world.TheCardIn(DeckType.MainSchemesArea)!;
        long before = main.Tokens.GetValueOrDefault("k_threat");

        if (scheme)
            world.Agenda.Add(new PhaseStep(new EnemySchemeOperation(), 1, 2, Subject: villain.ObjectId, Seat: 0));
        else
            Threat.Schedule(world, new([main], villain, 2, ThreatCause.CardAbility, "a card ability", 0));
        Agendas.Finish(world, world.Facts, runner);

        Assert.False(world.Agenda.IsBusy);
        return main.Tokens.GetValueOrDefault("k_threat") - before;
    }
}
