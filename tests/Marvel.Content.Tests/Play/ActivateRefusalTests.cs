using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Soundness;
using Xunit;

namespace Marvel.Content.Tests.Play;

/// <summary>What the loader refuses of <c>activate</c> and of <c>delayUntil</c> with <c>after</c>.</summary>
public sealed class ActivateRefusalTests
{
    [Theory]
    [InlineData("""{"activate":{"enemy":"theVillain"}}""", "kind")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"defense"}}""", "activate/kind")]
    [InlineData("""{"activate":{"kind":"attack"}}""", "enemy")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"scheme","dealBoostCards":"false"}}""", "dealBoostCards")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"attack","first":"true"}}""", "first")]
    [InlineData("""{"activate":{"enemies":"theVillain","kind":"attack"}}""", "enemies")]
    [InlineData("""{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"scheme","chooseEnemy":"firstPlayer"}}""", "chooseEnemy")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"attack","against":"you"}}""", "against")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"attack","modifier":1}}""", "modifier")]
    [InlineData("""{"enemyAttacks":{"enemies":"theVillain"}}""", "enemyAttacks")]
    [InlineData("""{"enemySchemes":{"enemies":"theVillain"}}""", "enemySchemes")]
    [InlineData("""{"afterActivation":{"effect":{"exhaust":"this"}}}""", "afterActivation")]
    [InlineData("""{"delayUntil":{"after":"attack","effect":{"exhaust":"this"}}}""", "delayUntil/after")]
    [InlineData("""{"delayUntil":{"after":"activation","condition":"WhenDamageDealt","effect":{"exhaust":"this"}}}""", "delayUntil/condition")]
    [InlineData("""{"delayUntil":{"after":"activation","during":"activation","effect":{"exhaust":"this"}}}""", "delayUntil/during")]
    [InlineData("""{"delayUntil":{"after":"activation"}}""", "effect")]
    public void AMisspeltActivationOrDelayIsRefusedAtLoad(string effect, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }
}
