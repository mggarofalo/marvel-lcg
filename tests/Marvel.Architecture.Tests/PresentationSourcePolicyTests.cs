using System.Reflection;
using Marvel.Rules.State;
using Marvel.Testing;
using Marvel.Tests;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace Marvel.Architecture.Tests;

public sealed class PresentationSourcePolicyTests
{
    [Fact]
    public void ViewUsesOnlyReviewedEngineMembers()
    {
        CSharpCompilation compilation = PresentationSourceCompilation.Compile(Path.Combine(RepositoryPaths.Root, "src", "Marvel.View"));
        string[] actual = PresentationSourceCompilation.ExternalMarvelMembers(compilation);

        string[] reviewed = ViewReviewedEngineMembers.All;
        Assert.Equal(reviewed, actual);
    }

    [Fact]
    public void SourcePolicySeesConstantsAndMutators()
    {
        const string source = """
            using Marvel.Rules.Play;
            using Marvel.Rules.State;

            internal static class BoundaryViolation
            {
                public static void Mutate(Card card)
                {
                    _ = EncounterDeck.AccelerationToken;
                    card.Exhaust();
                }
            }
            """;
        CSharpCompilation compilation = CSharpCompilation.Create(
            "BoundaryViolation",
            [CSharpSyntaxTree.ParseText(
                source,
                cancellationToken: TestContext.Current.CancellationToken)],
            PresentationSourceCompilation.References(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Assert.Equal(
            [
                "Marvel.Rules.Play.EncounterDeck.AccelerationToken",
                "Marvel.Rules.State.Card.Exhaust()",
            ],
            PresentationSourceCompilation.ExternalMarvelMembers(compilation));
    }

}
