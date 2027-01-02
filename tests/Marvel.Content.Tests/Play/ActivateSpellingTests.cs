extern alias lowered;

using Marvel.Cards.Dsl;
using Marvel.Content.Tests.Soundness;
using Marvel.Tests;
using Xunit;
using LoweredFaces = lowered::Marvel.Abilities.Lowered.LoweredFaces;

namespace Marvel.Content.Tests.Play;

/// <summary>
/// <c>activate</c> and <c>delayUntil</c> with <c>after</c> are spellings of what
/// <c>enemyAttacks</c>, <c>enemySchemes</c> and <c>afterActivation</c> lower to.
/// </summary>
public sealed class ActivateSpellingTests
{
    // rr:activation: "There are two types of enemy activations: an attack activation and a scheme activation."
    [Rule("rr:activation")]
    [Theory]
    [InlineData("""{"enemyAttacks":{"enemies":"theVillain"}}""", """{"activate":{"enemy":"theVillain","kind":"attack"}}""")]
    [InlineData("""{"enemySchemes":{"enemies":"theVillain"}}""", """{"activate":{"enemy":"theVillain","kind":"scheme"}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":{"titled":"Ultron"},"against":"you"}}""", """{"activate":{"enemy":{"titled":"Ultron"},"kind":"attack","target":"you"}}""")]
    [InlineData("""{"enemySchemes":{"enemies":{"select":{"kind":"minion"}},"against":"you","modifier":1}}""", """{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"scheme","target":"you","amount":1}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":"theVillain","against":"you","modifier":{"if":{"test":{"hasTrait":{"card":"theVillain","trait":"STONE"}},"then":1,"else":0}}}}""", """{"activate":{"enemy":"theVillain","kind":"attack","target":"you","amount":{"if":{"test":{"hasTrait":{"card":"theVillain","trait":"STONE"}},"then":1,"else":0}}}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":"theVillain","against":"you","dealBoostCards":"false"}}""", """{"activate":{"enemy":"theVillain","kind":"attack","target":"you","dealBoostCards":"false"}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":{"select":{"kind":"minion"}},"against":"engagedHero"}}""", """{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"attack","target":"engagedHero"}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":{"select":{"kind":"minion"}},"dynamic":"true"}}""", """{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"attack","dynamic":"true"}}""")]
    [InlineData("""{"enemyAttacks":{"enemies":{"select":{"kind":"minion"}},"chooseEnemy":"firstPlayer"}}""", """{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"attack","chooseEnemy":"firstPlayer"}}""")]
    public void AnActivationLowersToTheProgramItsEarlierSpellingDid(string earlier, string activate) =>
        Assert.Equal(Lowered(earlier), Lowered(activate));

    // rr:delayed-effect: a delayed effect "specifies a future timing point"; here, the end of the activation in progress.
    [Rule("rr:delayed-effect")]
    [Theory]
    [InlineData("""{"afterActivation":{"effect":{"moveCard":{"cards":"this","to":"encounterDeck","position":"shuffled"}}}}""",
        """{"delayUntil":{"after":"activation","effect":{"moveCard":{"cards":"this","to":"encounterDeck","position":"shuffled"}}}}""")]
    [InlineData("""{"afterActivation":{"effect":{"enemyAttacks":{"enemies":"theVillain","against":"you","dealBoostCards":"false"}}}}""",
        """{"delayUntil":{"after":"activation","effect":{"activate":{"enemy":"theVillain","kind":"attack","target":"you","dealBoostCards":"false"}}}}""")]
    public void AnEffectDelayedUntilAfterAnActivationLowersToTheProgramItsEarlierSpellingDid(string earlier, string delayed) =>
        Assert.Equal(Lowered(earlier), Lowered(delayed));

    [Theory]
    [InlineData("""{"activate":{"enemy":"theVillain"}}""", "kind")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"defense"}}""", "activate/kind")]
    [InlineData("""{"activate":{"kind":"attack"}}""", "enemy")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"scheme","dealBoostCards":"false"}}""", "dealBoostCards")]
    [InlineData("""{"activate":{"enemy":"theVillain","kind":"attack","first":"true"}}""", "first")]
    [InlineData("""{"activate":{"enemies":"theVillain","kind":"attack"}}""", "enemies")]
    [InlineData("""{"activate":{"enemy":{"select":{"kind":"minion"}},"kind":"scheme","chooseEnemy":"firstPlayer"}}""", "chooseEnemy")]
    [InlineData("""{"delayUntil":{"after":"attack","effect":{"exhaust":"this"}}}""", "delayUntil/after")]
    [InlineData("""{"delayUntil":{"after":"activation","condition":"WhenDamageDealt","effect":{"exhaust":"this"}}}""", "delayUntil/condition")]
    [InlineData("""{"delayUntil":{"after":"activation","during":"activation","effect":{"exhaust":"this"}}}""", "delayUntil/during")]
    [InlineData("""{"delayUntil":{"after":"activation"}}""", "effect")]
    public void AMisspeltActivationOrDelayIsRefusedAtLoad(string effect, string path)
    {
        var failure = Assert.Throws<AbilityException>(() => { SoundnessBook.Program(effect); });

        Assert.Contains(path, failure.Message, StringComparison.Ordinal);
    }

    private static string Lowered(string effect) =>
        string.Join("\n", LoweredFaces.Texts(SoundnessBook.Program(effect)).Values);
}
