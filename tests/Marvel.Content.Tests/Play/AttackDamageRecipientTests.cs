using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Play;

public sealed class AttackDamageRecipientTests
{
    [Fact]
    [Rule("rr:attack-player-ability-type.5")]
    public void AnAttacksDamageToACardThatIsNotAnEnemyRaises()
    {
        // "the attacking character is considered to have attacked each of those enemies". No
        // rule says what an attack's damage to an ally is, so the synthetic row raises by name
        // and neither card is damaged.
        var runner = Runner(AuthoredCards.AuntMay, "Action", """
            {"attack":{"target":"theVillain","effect":{"seq":[
              {"dealDamage":{"cards":{"select":{"kind":["ally","minion"]}},"amount":1}},
              {"dealDamage":{"cards":"theVillain","amount":1}}
            ]}}}
            """, cost: """{"exhaust":"this"}""", includeAuthored: true);
        Card? source = null;
        Card? ally = null;
        var (_, world) = Playing(board =>
        {
            source = InPlay(board, AuthoredCards.AuntMay);
            ally = InPlay(board, "04012");
        }, hero: true, abilities: AuthoredCards.Runner());

        var error = Assert.Throws<RulesNotImplementedException>(() =>
        {
            var action = Assert.Single(runner.Actions(world, 0), item => item.Card == source!.ObjectId);
            runner.ExecuteAction(world, new PlayerAction(action, [], []));
            Sequence.Finish(world, world.Facts, runner, []);
        });

        Assert.Contains("'04012', which is not an enemy", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, ally!.Damage);
        Assert.Equal(0, world.TheCardIn(DeckType.VillainArea)!.Damage);
    }
}
