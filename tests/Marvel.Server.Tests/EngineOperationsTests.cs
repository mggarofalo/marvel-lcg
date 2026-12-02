using System.Reflection;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

public sealed class EngineOperationsTests
{
    private static readonly GameSpecification Game = new("rhino", ["spider_man"], [], 91);

    [Fact]
    public void EveryProtocolOperationHasExactlyOneEntry()
    {
        string[] declared = [.. typeof(EngineProtocol).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .Select(field => (string)field.GetRawConstantValue()!).Order(StringComparer.Ordinal)];

        Assert.Equal(declared, EngineOperations.All.Select(operation => operation.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void EachBuilderProducesARequestItsOperationAdmits()
    {
        Assert.All(
            [
                EngineRequest.ReadSetup("r"),
                EngineRequest.ReadDecks("r"),
                EngineRequest.OpenGame("r", "g", Game),
                EngineRequest.AttachGame("r", "g", "invitation"),
                EngineRequest.SyncGame("r", "g", "capability"),
                EngineRequest.ResolveGame("r", "g", "capability", Decision.Decline, 0),
                EngineRequest.UndoGame("r", "g", "capability", 0, 0),
                EngineRequest.RedoGame("r", "g", "capability", 1, 0),
                EngineRequest.ReorderGame("r", "g", "capability", [1, 0], 0),
                EngineRequest.CloseGame("r", "g", "capability", 0),
            ],
            request => Assert.True(EngineOperations.Admits(request), request.Operation));
    }

    [Fact]
    public void AMissingRequiredFieldIsRefused()
    {
        Assert.False(EngineOperations.Admits(EngineRequest.OpenGame("r", "g", Game) with { Game = null }));
        Assert.False(EngineOperations.Admits(EngineRequest.OpenGame("r", "g", Game) with { Entry = null }));
        Assert.False(EngineOperations.Admits(EngineRequest.CloseGame("r", "g", "c", 0) with { ExpectedRevision = null }));
    }

    [Fact]
    public void AFieldTheOperationDoesNotDefineIsRefused()
    {
        Assert.False(EngineOperations.Admits(EngineRequest.OpenGame("r", "g", Game) with { Capability = "c" }));
        Assert.False(EngineOperations.Admits(EngineRequest.SyncGame("r", "g", "c") with { Viewer = new ViewerClaim(0) }));
        Assert.False(EngineOperations.Admits(EngineRequest.CloseGame("r", "g", "c", 0) with { Entry = EntryClaim.Create() }));
        Assert.False(EngineOperations.Admits(EngineRequest.ReadSetup("r") with { Deck = new DeckQuery("spider_man", []) }));
        Assert.True(EngineOperations.Admits(EngineRequest.ReadDecks("r", new DeckQuery("spider_man", []))));
        EngineRequest campaign = CampaignHostTests.Create();
        Assert.True(EngineOperations.Admits(campaign with { Viewer = new ViewerClaim(0), ExpectedRevision = 0 }));
        Assert.False(EngineOperations.Admits(campaign with { Game = Game }));
        Assert.False(EngineOperations.Admits(campaign with { Campaign = null }));
    }

    [Fact]
    public void ARequiredPositionMustBeWellFormed()
    {
        Assert.False(EngineOperations.Admits(EngineRequest.CloseGame("r", "g", "c", -1)));
        Assert.False(EngineOperations.Admits(EngineRequest.UndoGame("r", "g", "c", -1, 0)));
        Assert.False(EngineOperations.Admits(EngineRequest.ReorderGame("r", "g", "c", [0], 0)));
        Assert.False(EngineOperations.Admits(EngineRequest.WithdrawInvitation("r", "g", "c", -1)));
        Assert.True(EngineOperations.Admits(EngineRequest.WithdrawInvitation("r", "g", "c", 0)));
        Assert.False(EngineOperations.Admits(EngineRequest.SyncGame("r", "g", "c") with { Operation = "unknown" }));
    }

    [Fact]
    public void OnlyTableChangingOperationsReplayAndOnlyTableReadsReportARevision()
    {
        Assert.Equal(
            [EngineProtocol.Redo, EngineProtocol.Reorder, EngineProtocol.Resolve, EngineProtocol.Undo],
            EngineOperations.All.Where(operation => operation.Replays).Select(operation => operation.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            [EngineProtocol.Attach, EngineProtocol.Open, EngineProtocol.Redo, EngineProtocol.Reorder,
                EngineProtocol.Resolve, EngineProtocol.Sync, EngineProtocol.Undo],
            EngineOperations.All.Where(operation => operation.AnswersWithRevision).Select(operation => operation.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            [EngineProtocol.Attach, EngineProtocol.Open],
            EngineOperations.All.Where(operation => operation.ClaimsEntry).Select(operation => operation.Name).Order(StringComparer.Ordinal));
    }
}
