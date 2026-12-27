using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Soundness;

/// <summary>A choice's answer keeps the name <c>as</c> gives it, apart from every other choice.</summary>
/// <remarks>
/// rr:choose-game-element: "the player resolving the effect chooses" the game element, and the
/// rest of the ability acts on it. The name and its scope are ours
/// (<see cref="AbilityNameScopes"/>).
/// </remarks>
public sealed class NamedChoiceTests(ITestOutputHelper output)
{
    public static TheoryData<string> Programs => new(SoundnessNames.Programs().Select(program => program.Name));

    // The property is read from the answers and the board, never from the engine's bindings:
    // the n-th card answered carries the counter of the n-th name written, and no other card does.
    [Theory]
    [MemberData(nameof(Programs))]
    [Rule("rr:choose-game-element.1")]
    public void EachNameNamesTheCardItsOwnChoiceWasAnsweredWith(string name)
    {
        var program = SoundnessNames.Programs().Single(item => item.Name == name);
        foreach (string scene in SoundnessScenes.Names)
        {
            var runner = new AbilityRunner(SoundnessBook.Program(program.Effect));
            var dealt = SoundnessScenes.Deal(scene, runner);
            var (offer, _) = SoundnessProbe.Offer(dealt, runner, [], out bool raised);
            Assert.False(raised, $"{name} on {scene} raised before the offer");
            Assert.True(offer is not null, $"{name} on {scene} was not offered");

            var answers = Resolve(dealt.World, runner, offer!.Value);

            output.WriteLine($"{scene}: answered {string.Join(",", answers)}");
            foreach (var (counter, index) in new[] { ("first", 0), ("second", 1) })
            {
                var marked = dealt.World.Cards.Where(card => card.Tokens.GetValueOrDefault("c_" + counter) > 0)
                    .Select(card => card.ObjectId).ToList();
                var expected = Expected(program, counter, index, answers, dealt.World);
                Assert.Equal(expected, marked);
            }
        }
    }

    // What the board must show: the card answered at the name's own prompt, once per answer,
    // where the program marks that name and has not taken its card out of play first.
    private static List<int> Expected(SoundnessProgram program, string counter, int index, List<int> answers, World world)
    {
        if (!program.Effect.Contains("\"counter\":\"" + counter + "\"", StringComparison.Ordinal)) return [];
        if (program.Name == "names(forEach(first))") return [.. answers.Distinct().Order()];
        return [.. answers.Skip(index).Take(1).Where(id => DeckTypes.IsInPlay(world.Cards[id].Area.Type))];
    }

    [Fact]
    [Rule("rr:choose-game-element.1")]
    public void DamageOnAUnionOfTwoNamesLandsOnBothAnswers()
    {
        var program = SoundnessNames.Programs().Single(item => item.Name == "names(dealDamage(union(first,second)))");
        var runner = new AbilityRunner(SoundnessBook.Program(program.Effect));
        var dealt = SoundnessScenes.Deal("dealt", runner);
        var before = dealt.World.Cards.ToDictionary(card => card.ObjectId, card => card.Damage);
        var (offer, _) = SoundnessProbe.Offer(dealt, runner, [], out _);

        var answers = Resolve(dealt.World, runner, offer!.Value);

        Assert.Equal(2, answers.Distinct().Count());
        Assert.Equal(answers.Order(), dealt.World.Cards
            .Where(card => card.Damage != before[card.ObjectId] || !DeckTypes.IsInPlay(card.Area.Type) && answers.Contains(card.ObjectId))
            .Select(card => card.ObjectId).Order());
    }

    // rr:leaves-play.1: a card that leaves play is "a new copy of the card", so the name bound
    // to it in play names nothing afterwards, and the effect on it does nothing.
    [Fact]
    [Rule("rr:leaves-play.1")]
    public void ANameBoundInPlayNamesNothingOnceItsCardHasLeftPlay()
    {
        var program = SoundnessNames.Programs().Single(item => item.Name == "names(discard(first);second;first)");
        var runner = new AbilityRunner(SoundnessBook.Program(program.Effect));
        var dealt = SoundnessScenes.Deal("dealt", runner);
        var (offer, _) = SoundnessProbe.Offer(dealt, runner, [], out _);

        var answers = Resolve(dealt.World, runner, offer!.Value);

        Assert.False(DeckTypes.IsInPlay(dealt.World.Cards[answers[0]].Area.Type));
        Assert.DoesNotContain(dealt.World.Cards, card => card.Tokens.GetValueOrDefault("c_first") > 0);
        Assert.Equal(1, dealt.World.Cards[answers[1]].Tokens.GetValueOrDefault("c_second"));
    }

    [Theory]
    [InlineData("{\"exhaust\":{\"bound\":\"first\"}}", "names no choice")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"except\":{\"bound\":\"first\"}}},\"as\":\"first\",\"effect\":{\"exhaust\":\"chosen\"}}}", "names no choice")]
    [InlineData("{\"seq\":[{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"first\",\"effect\":{\"exhaust\":\"chosen\"}}},{\"exhaust\":{\"bound\":\"first\"}}]}", "names no choice")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"first\",\"effect\":{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"first\",\"effect\":{\"exhaust\":\"chosen\"}}}}}", "already names an outer choice")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"First\",\"effect\":{\"exhaust\":\"chosen\"}}}", "expected a name")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"trigger.actor\",\"effect\":{\"exhaust\":\"chosen\"}}}", "expected a name")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{}},\"as\":\"first\",\"effect\":{\"delayUntil\":{\"condition\":\"WhenAttackEnds\",\"effect\":{\"discard\":{\"bound\":\"first\"}}}}}}", "names no choice")]
    [InlineData("{\"chooseCard\":{\"from\":{\"select\":{\"in\":\"yourDiscardPile\"}},\"as\":\"first\",\"effect\":{\"moveCard\":{\"card\":\"chosen\",\"to\":\"yourHand\"}}}}", "only a choice from a select of cards in play")]
    [InlineData("{\"chooseCard\":{\"from\":{\"query\":\"uncountedDiscarded\"},\"as\":\"first\",\"effect\":{\"discard\":\"chosen\"}}}", "only a choice from a select of cards in play")]
    [InlineData("{\"chooseCard\":{\"from\":{\"union\":[\"this\",\"you\"]},\"as\":\"first\",\"effect\":{\"exhaust\":\"chosen\"}}}", "only a choice from a select of cards in play")]
    public void TheLoaderRefusesANameOutsideItsScopeOrOverCardsNotKnownToBeInPlay(string effect, string reason)
    {
        var refusal = Assert.Throws<AbilityException>(() => SoundnessBook.Program(effect));

        Assert.Contains(reason, refusal.Message, StringComparison.Ordinal);
    }

    // The wording is ours: the choice and each read carry the row's own word, so a player can
    // tell which of two chosen cards an instruction means.
    [Fact]
    public void TheOfferSaysWhichChosenCardEachInstructionMeans()
    {
        var program = SoundnessNames.Programs().Single(item => item.Name == "names(exhaust(first);second)");
        var runner = new AbilityRunner(SoundnessBook.Program(program.Effect));
        var dealt = SoundnessScenes.Deal("dealt", runner);
        var (offer, _) = SoundnessProbe.Offer(dealt, runner, [], out _);

        string description = runner.Describe(dealt.World, offer!.Value).Description!;

        Assert.Contains("as “first”", description, StringComparison.Ordinal);
        Assert.Contains("as “second”", description, StringComparison.Ordinal);
        Assert.Contains("exhaust the card chosen as “first”", description, StringComparison.OrdinalIgnoreCase);
    }

    // Answers every prompt with its first option and returns the cards answered, in order.
    private static List<int> Resolve(World world, AbilityRunner runner, PendingAbility offer)
    {
        var answers = new List<int>();
        runner.ExecuteAction(world, new PlayerAction(offer, [], []));
        for (int asked = 0; asked < 16; asked++)
        {
            if (Sequence.Work(world, world.Facts, runner, []) is not { } prompt) return answers;
            var answer = new ActingPolicy(7, declineOneIn: int.MaxValue).Answer(prompt);
            answers.Add(answer.Affordance);
            Sequence.Answer(world, world.Facts, runner, prompt, answer, []);
        }
        throw new InvalidOperationException("still asking after 16 answers");
    }
}
