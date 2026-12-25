extern alias lowered;

using System.Collections.Immutable;
using Marvel.Cards.Dsl;
using Xunit;
using CanonicalTree = lowered::Marvel.Abilities.Lowered.CanonicalTree;

namespace Marvel.Content.Tests.Cards;

public sealed class CanonicalTreeTests
{
    private static string Sequence(params long[] amounts) =>
        CanonicalTree.Write(new AbilityNumber.Sum([.. amounts.Select(amount => (AbilityNumber)new AbilityNumber.Constant(amount))]));

    [Fact]
    public void AnEngineRecordIsWrittenAsItsTypeAndSortedFields()
    {
        Assert.Equal(
            "AbilityEffectAddress {\n  Ability: 2\n  Card: \"01001a\"\n  Path: \"effect\"\n}",
            CanonicalTree.Write(new AbilityEffectAddress("01001a", 2, "effect")));
    }

    [Fact]
    public void AnInitOnlyMemberIsWrittenBesideThePositionalOnes()
    {
        Assert.Equal(
            "AbilityEffect.ReleaseBeneath {\n  InvocationDeck: true\n  RemoveHost: false\n  Rescue: false\n}",
            CanonicalTree.Write(new AbilityEffect.ReleaseBeneath(RemoveHost: false) { InvocationDeck = true }));
    }

    [Fact]
    public void AValueThatContainsItselfIsRefused()
    {
        var items = new List<object>();
        items.Add(items);

        Assert.Throws<InvalidOperationException>(() => CanonicalTree.Write(items));
    }

    [Fact]
    public void ListOrderIsPartOfTheText()
    {
        Assert.NotEqual(Sequence(1, 2), Sequence(2, 1));
        Assert.Equal(Sequence(1, 2), Sequence(1, 2));
    }

    [Fact]
    public void SetAndDictionaryOrderIsNot()
    {
        Assert.Equal(
            CanonicalTree.Write(ImmutableHashSet.Create(StringComparer.Ordinal, "b", "a", "c")),
            CanonicalTree.Write(ImmutableHashSet.Create(StringComparer.OrdinalIgnoreCase, "c", "a", "b")));
        Assert.Equal(
            CanonicalTree.Write(new Dictionary<string, long> { ["b"] = 2, ["a"] = 1 }),
            CanonicalTree.Write(new SortedDictionary<string, long> { ["a"] = 1, ["b"] = 2 }));
        Assert.Equal("{\n  \"a\": 1\n  \"b\": 2\n}", CanonicalTree.Write(new Dictionary<string, long> { ["b"] = 2, ["a"] = 1 }));
    }

    [Fact]
    public void ADefaultArrayIsNotAnEmptyOne()
    {
        Assert.Equal("default", CanonicalTree.Write(default(ImmutableArray<long>)));
        Assert.Equal("[]", CanonicalTree.Write(ImmutableArray<long>.Empty));
    }

    [Fact]
    public void ScalarsHaveOneSpellingEach()
    {
        Assert.Equal("null", CanonicalTree.Write(null));
        Assert.Equal("\"a \\\"b\\\"\"", CanonicalTree.Write("a \"b\""));
        Assert.Equal("\"Y\"", CanonicalTree.Write('Y'));
        Assert.Equal("true", CanonicalTree.Write(true));
        Assert.Equal("false", CanonicalTree.Write(false));
        Assert.Equal("-12", CanonicalTree.Write(-12L));
        Assert.Equal("AbilityLimitPeriod.Round", CanonicalTree.Write(AbilityLimitPeriod.Round));
        Assert.Equal("\"k\": 3", CanonicalTree.Write(KeyValuePair.Create("k", 3)));
    }

    [Fact]
    public void AValueWithNoCanonicalFormIsRefused()
    {
        Assert.Throws<NotSupportedException>(() => CanonicalTree.Write(1.5));
        Assert.Throws<NotSupportedException>(() => CanonicalTree.Write(new Uri("https://example.invalid")));
        Assert.Throws<NotSupportedException>(() => CanonicalTree.Write(new Func<int>(() => 1)));
    }
}
