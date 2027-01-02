using System.Net;
using System.Text.Json;
using Marvel.Protocol;
using Marvel.Rules.Play;
using Marvel.Transport;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;

/// <summary>The declared places a game brings cross the wire with their printed names, and are checked before publication.</summary>
/// <remarks>The descriptor shape and the kind spellings are the engine's choice.</remarks>
public sealed class DeclaredAreaTransportTests : TransportTestBase
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeclaredPlacesCrossBothTransportsWithTheirNames(bool socket)
    {
        var request = EngineRequest.SyncGame("declared", "table", "capability");
        var expected = Response(request.RequestId);
        var endpoint = new EchoEndpoint(request, expected);
        var received = socket
            ? await ExchangeOverSocket(new SocketEngineServer(endpoint, IPAddress.Loopback, 0), request)
            : await new InProcessTransport(endpoint).ExchangeAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(51, received.Version);
        Assert.Equal(EngineJson.Write(expected), EngineJson.Write(received));
        Assert.Equal(expected.World!.DeclaredAreas, received.World!.DeclaredAreas);
        Assert.Equal("stone_deck", received.World.Areas[0].DeclaredId);
        Assert.Null(received.World.Areas[2].DeclaredId);
        var board = BoardPresentation.From(received.World);
        Assert.Equal("STONE DECK", Assert.Single(board.Areas, area => area.Id == 4).Title);
        Assert.Equal("STONE DISCARD PILE", Assert.Single(board.Areas, area => area.Id == 5).Title);
    }

    [Theory]
    [InlineData("null-list")]
    [InlineData("duplicate-id")]
    [InlineData("unknown-kind")]
    [InlineData("no-name")]
    [InlineData("unpaired-discard")]
    [InlineData("one-way-pair")]
    [InlineData("pair-of-decks")]
    [InlineData("pair-across-owners")]
    [InlineData("missing-area")]
    [InlineData("wrong-zone")]
    [InlineData("wrong-owner")]
    [InlineData("hosted")]
    [InlineData("area-names-another")]
    [InlineData("undeclared-area")]
    [InlineData("declared-zone-without-id")]
    public void DeclarationsAndAreasThatDoNotNameEachOtherAreRejectedBeforePublication(string corruption)
    {
        var response = Response("invalid");
        var world = response.World!;
        var declared = world.DeclaredAreas.ToArray();
        var areas = world.Areas.ToArray();
        var broken = corruption switch
        {
            "null-list" => world with { DeclaredAreas = null! },
            "duplicate-id" => world with { DeclaredAreas = [.. declared, declared[2]] },
            "unknown-kind" => world with { DeclaredAreas = [declared[0], declared[1], declared[2] with { Kind = "hand" }] },
            "no-name" => world with { DeclaredAreas = [declared[0], declared[1], declared[2] with { Name = "" }] },
            "unpaired-discard" => world with { DeclaredAreas = [declared[0] with { PairedWith = null }, declared[1] with { PairedWith = null }, declared[2]] },
            "one-way-pair" => world with { DeclaredAreas = [declared[0], declared[1], declared[2] with { PairedWith = "stone_deck" }] },
            "pair-of-decks" => world with { DeclaredAreas = [declared[0], declared[1] with { Kind = DeclaredAreaDescriptor.Deck }, declared[2]] },
            "pair-across-owners" => world with { DeclaredAreas = [declared[0], declared[1] with { Owner = 1, Area = null }, declared[2]] },
            "missing-area" => world with { DeclaredAreas = [declared[0], declared[1], declared[2] with { Area = 99 }] },
            "wrong-zone" => world with { Areas = [areas[0] with { Zone = "DeclaredPile" }, areas[1], areas[2]] },
            "wrong-owner" => world with { Areas = [areas[0] with { Owner = 1 }, areas[1], areas[2]] },
            "hosted" => world with { Areas = [areas[0] with { Host = 12 }, areas[1], areas[2]] },
            "area-names-another" => world with { Areas = [areas[0] with { DeclaredId = "the_vault" }, areas[1], areas[2]] },
            "undeclared-area" => world with { Areas = [.. areas, new AreaDescriptor(9, "DeclaredPile", -1, -1, [], []) { DeclaredId = "the_cellar" }] },
            "declared-zone-without-id" => world with { Areas = [.. areas, new AreaDescriptor(9, "DeclaredPile", -1, -1, [], [])] },
            _ => throw new ArgumentException(corruption),
        };

        Assert.False(DeclaredAreaContract.IsValid(broken));
        Assert.Throws<JsonException>(() => EngineJson.ReadResponse(EngineJson.Write(response with { World = broken })));
        Assert.True(DeclaredAreaContract.IsValid(world));
    }

    [Fact]
    public void AWorldThatBringsNoDeclaredAreaIsValid()
    {
        var world = new WorldDescriptor([new PlayerDescriptor(0, "Owner", false)],
            [new AreaDescriptor(1, "HandsArea", 0, -1, [], [])], [], Outcome.Unfinished);

        Assert.True(DeclaredAreaContract.IsValid(world));
        Assert.Empty(EngineJson.Snapshot(new EngineResponse(EngineProtocol.Version, "r", "table", null, null, [], world))
            .World!.DeclaredAreas);
    }

    // A deck and its pile that the game has made, and a pile no card has reached yet.
    private static EngineResponse Response(string request) =>
        new(EngineProtocol.Version, request, "table", null, null, [],
            new WorldDescriptor([new PlayerDescriptor(0, "Owner", false)],
                [new AreaDescriptor(4, "DeclaredDeck", -1, -1, [], []) { DeclaredId = "stone_deck" },
                 new AreaDescriptor(5, "DeclaredDiscardPile", -1, -1, [], []) { DeclaredId = "stone_discard_pile" },
                 new AreaDescriptor(6, "HandsArea", 0, -1, [], [])], [], Outcome.Unfinished)
            {
                DeclaredAreas = new[]
                {
                    new DeclaredAreaDescriptor("stone_deck", "stone deck", "the", DeclaredAreaDescriptor.Deck, -1, 4, "stone_discard_pile"),
                    new DeclaredAreaDescriptor("stone_discard_pile", "stone discard pile", "the", DeclaredAreaDescriptor.DiscardPile, -1, 5, "stone_deck"),
                    new DeclaredAreaDescriptor("the_vault", "The Vault", null, DeclaredAreaDescriptor.Pile, -1, null, null),
                },
            });
}
