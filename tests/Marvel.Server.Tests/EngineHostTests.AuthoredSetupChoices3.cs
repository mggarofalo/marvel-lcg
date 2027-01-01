using Marvel.Protocol;
using Marvel.Decisions;
using Marvel.Cards.Dsl;
using Marvel.Cards.Run;
using Marvel.Tests;
using Marvel.Rules.Events;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Rules.Timing;
using Marvel.Session;
using Marvel.View;
using Xunit;

namespace Marvel.Server.Tests;
public sealed class EngineHostAuthoredSetupChoicesTests : EngineHostTestBase
{
    [Fact]
    public void AuthoredSetupChoicesAreAvailableBeforeAGameExists()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        EngineResponse response = host.Exchange(EngineRequest.ReadSetup("choices"));
        Assert.Null(response.Error);
        Assert.Equal(string.Empty, response.GameId);
        Assert.Null(response.World);
        Assert.Empty(response.Events);
        SetupChoices choices = Assert.IsType<SetupChoices>(response.Setup);
        Assert.Equal(["captain_america", "ms_marvel", "spider_man", "captain_marvel", "she_hulk", "iron_man", "black_panther", "hawkeye", "spider_woman", "black_widow", "thor", "doctor_strange", "hulk", "ant_man", "wasp", "quicksilver", "groot", "rocket_raccoon", "scarlet_witch"], choices.Heroes.Select(choice => choice.Key));
        Assert.Equal("Captain America", choices.Heroes[0].Name);
        Assert.Equal([
            "rhino", "rhino_expert", "klaw", "klaw_expert",
            "ultron", "ultron_expert", "crossbones", "crossbones_expert",
            "absorbing_man", "absorbing_man_expert", "taskmaster", "taskmaster_expert",
            "zola", "zola_expert", "red_skull", "red_skull_expert",
            "wrecking_crew_standard", "wrecking_crew_expert", "wrecking_crew_extreme", "wrecking_crew_custom_aaaa",
            "wrecking_crew_custom_aaab", "wrecking_crew_custom_aaba", "wrecking_crew_custom_aabb", "wrecking_crew_custom_abaa",
            "wrecking_crew_custom_abab", "wrecking_crew_custom_abba", "wrecking_crew_custom_abbb", "wrecking_crew_custom_baaa",
            "wrecking_crew_custom_baab", "wrecking_crew_custom_baba", "wrecking_crew_custom_babb", "wrecking_crew_custom_bbaa",
            "wrecking_crew_custom_bbab", "wrecking_crew_custom_bbba", "wrecking_crew_custom_bbbb", "risky_business",
            "risky_business_expert", "mutagen_formula", "mutagen_formula_expert"], choices.Scenarios.Select(choice => choice.Key));
        Assert.False(choices.Scenarios[0].Expert);
        Assert.True(choices.Scenarios[1].Expert);
        Assert.Equal([
            "running_interference", "power_drain", "a_mess_of_things", "bomb_scare",
            "masters_of_evil", "under_attack", "legions_of_hydra", "the_doomsday_chair",
            "hydra_assault", "weapon_master", "hydra_patrol", "goblin_gimmicks", "kree_fanatic", "power_stone", "band_of_badoon", "galactic_artifacts",
            "kree_militant", "menagerie_medley", "space_pirates"], choices.ModularSets.Select(choice => choice.Key));
        Assert.Equal("The Doomsday Chair", choices.ModularSets.Single(choice => choice.Key == "the_doomsday_chair").Name);
        Assert.Equal(EngineBuildIdentity.ProductVersion, choices.Runtime.ProductVersion);
        Assert.Equal(EngineBuildIdentity.Commit, choices.Runtime.Commit);
        Assert.Equal(EngineProtocol.Version, choices.Runtime.Protocol);
        Assert.Equal(SessionSave.CurrentSchema, choices.Runtime.SaveSchema);
        Assert.Equal(64, choices.Runtime.CardsSha256.Length);
        Assert.Equal(64, choices.Runtime.SetupSha256.Length);
        Assert.Equal(64, choices.Runtime.AbilitiesSha256.Length);
    }

    [Fact]
    public void InProcessSetupResponsesCannotMutateTheAuthoredCatalog()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        SetupChoices first = Assert.IsType<SetupChoices>(host.Exchange(EngineRequest.ReadSetup("first")).Setup);
        IList<string> exposed = Assert.IsAssignableFrom<IList<string>>(first.Scenarios.Single(choice => choice.Key == "rhino").RecommendedModularSets);
        Assert.Throws<NotSupportedException>(exposed.Clear);
        SetupChoices second = Assert.IsType<SetupChoices>(host.Exchange(EngineRequest.ReadSetup("second")).Setup);
        EngineResponse opened = host.Exchange(EngineRequest.OpenGame("open", "catalog-isolation", new GameSpecification("rhino", ["spider_man"], ModularSets: null, Seed: 7)));
        Assert.Equal(["bomb_scare"], second.Scenarios.Single(choice => choice.Key == "rhino").RecommendedModularSets);
        Assert.Null(opened.Error);
    }

    [Fact]
    public void SetupDiscoveryRejectsFieldsThatCouldNameOrMutateAGame()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        EngineRequest valid = EngineRequest.ReadSetup("bad");
        EngineRequest[] malformed =
        {
            valid with
            {
                GameId = "game"
            },
            valid with
            {
                Capability = "capability"
            },
            valid with
            {
                Game = new GameSpecification("rhino", ["spider_man"], [], 7),
            },
            valid with
            {
                Decision = Decision.Decline
            },
            valid with
            {
                Viewer = new ViewerClaim(Watch: true)
            },
            valid with
            {
                ExpectedRevision = 0
            },
        };
        foreach (EngineRequest request in malformed)
        {
            EngineResponse response = host.Exchange(request);
            Assert.Equal("invalid_request", response.Error?.Code);
            Assert.Null(response.Setup);
        }
    }

    [Fact]
    public void HostsWithoutSetupDiscoveryReportItAsUnavailable()
    {
        var factory = new UnusedFactory();
        var host = new EngineHost(factory);
        EngineResponse response = host.Exchange(EngineRequest.ReadSetup("choices"));
        Assert.Equal("setup_unavailable", response.Error?.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Theory]
    [InlineData("unus", "spider_man", null, "no campaign named 'unus'")]
    [InlineData("rhino", "sp_dr", null, "no hero named 'sp_dr'")]
    [InlineData("rhino", "spider_man", "sinister_syndicate", "no encounter set named 'sinister_syndicate'")]
    public void ExpansionProductsAreRejectedAtTheDatasetBoundary(string scenario, string hero, string? modular, string message)
    {
        // Product names resolve before WorldSetup creates a board or seeds its
        // RNG. Keeping the complete printed card catalog therefore cannot make
        // an unsupported expansion game partly start.
        var factory = DatasetGameFactory.Load(RepositoryPaths.Root);
        var specification = new GameSpecification(scenario, [hero], modular is null ? null : [modular], Seed: 7);
        var refused = Assert.Throws<KeyNotFoundException>(() => factory.Create(specification));
        Assert.Contains(message, refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void CanonicalContentOpensAndResolvesThroughTheHost()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        var opened = host.Exchange(EngineRequest.OpenGame("request-1", "game-1", new GameSpecification("rhino", ["spider_man"], ModularSets: null, Seed: 7)));
        Assert.Null(opened.Error);
        Assert.NotNull(opened.Prompt);
        Assert.Equal("request-1", opened.RequestId);
        Assert.Equal("game-1", opened.GameId);
        var resolved = host.Exchange(EngineRequest.ResolveGame("request-2", "game-1", RequiredCapability(opened), TakeOnly(opened)));
        Assert.Null(resolved.Error);
        Assert.NotNull(resolved.Prompt);
        Assert.Equal("request-2", resolved.RequestId);
    }

    [Fact]
    public void SeparateCapabilitiesMayUseTheSameClientChosenGameId()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), new SequenceCapabilities("first-capability", "second-capability"));
        var request = EngineRequest.OpenGame("first", "chosen-id", new GameSpecification("rhino", ["spider_man"], [], Seed: 7));
        var first = host.Exchange(request);
        var duplicate = host.Exchange(request with { RequestId = "again", Entry = EntryClaim.Create() });
        Assert.Null(first.Error);
        Assert.Null(duplicate.Error);
        Assert.NotEqual(first.Capability, duplicate.Capability);
    }

    [Fact]
    public void InvalidCommandsFailBeforeTheyReachAFactory()
    {
        var factory = new UnusedFactory();
        var host = new EngineHost(factory);
        var wrongVersion = host.Exchange(new EngineRequest(99, "version", EngineProtocol.Open, "game", Game: new GameSpecification("rhino", ["spider_man"], null, 1)));
        var unknownGame = host.Exchange(EngineRequest.ResolveGame("resolve", "missing", "missing-capability", Decision.Decline));
        Assert.Equal("unsupported_version", wrongVersion.Error?.Code);
        Assert.Equal("session_not_found", unknownGame.Error?.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public void InvalidAdditionalSeatGrantsFailBeforeTheyReachAFactory()
    {
        Func<int, ViewScope> seat = index => new RestrictedVisibilityPolicy(index).Authorize(null, players: 2);
        ViewScope everySeat = new PermissiveVisibilityPolicy().Authorize(new ViewerClaim(HotSeat: true), players: 2);
        (string Name, IReadOnlyList<SeatScope>? Grants)[] hostile =
        {
            ("missing collection", null),
            ("empty grant", new SeatScope[] { null! }),
            ("negative seat", [new SeatScope(-1, seat(0))]),
            ("seat past player count", [new SeatScope(2, seat(0))]),
            ("duplicate seat", [new SeatScope(1, seat(1)), new SeatScope(1, seat(1))]),
            ("primary seat repeated", [new SeatScope(0, seat(0))]),
            ("different seat in scope", [new SeatScope(1, seat(0))]),
            ("more than one seat in scope", [new SeatScope(1, everySeat)]),
            ("empty scope", [new SeatScope(1, ViewScope.None)]),
        };
        foreach ((string name, IReadOnlyList<SeatScope>? grants)in hostile)
        {
            var factory = new UnusedFactory();
            var host = new EngineHost(factory, visibility: new HostileVisibilityPolicy(grants));
            EngineResponse response = host.Exchange(EngineRequest.OpenGame(name, "game", new GameSpecification("rhino", ["spider_man", "captain_marvel"], [], Seed: 7)));
            Assert.Equal("invalid_request", response.Error?.Code);
            Assert.Equal(0, factory.Calls);
        }
    }

    [Fact]
    public void MissingPrimaryScopeFailsBeforeItReachesAFactory()
    {
        var factory = new UnusedFactory();
        var host = new EngineHost(factory, visibility: new NullPrimaryVisibilityPolicy());
        EngineResponse response = host.Exchange(EngineRequest.OpenGame("missing-primary", "game", new GameSpecification("rhino", ["spider_man", "captain_marvel"], [], Seed: 7)));
        Assert.Equal("invalid_request", response.Error?.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public void AdditionalSeatGrantsAreSnapshottedBeforeValidationAndIssuance()
    {
        ViewScope zero = new RestrictedVisibilityPolicy(0).Authorize(null, players: 2);
        ViewScope one = new RestrictedVisibilityPolicy(1).Authorize(null, players: 2);
        var grants = new ChangingSeatGrants([new SeatScope(1, one)], [new SeatScope(0, zero)]);
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), new SequenceCapabilities("owner", "invitation"), new HostileVisibilityPolicy(grants));
        EngineResponse response = host.Exchange(EngineRequest.OpenGame("snapshot", "game", new GameSpecification("rhino", ["spider_man", "captain_marvel"], [], Seed: 7)));
        Assert.Null(response.Error);
        Assert.Equal(1, Assert.Single(response.Invitations!).Seat);
        Assert.Equal(1, grants.Enumerations);
    }

    [Fact]
    public void AnUnimplementedRuleIsRefusedByItsOwnCodeWithoutNamingWhatWasReached()
    {
        // The code is this project's protocol choice; AGENTS.md rule 4 is why the engine raises.
        var host = new EngineHost(new UnimplementedRuleFactory("secret-card-identity"));
        EngineResponse refused = host.Exchange(EngineRequest.OpenGame("open", "game", new GameSpecification("rhino", ["spider_man"], [], Seed: 7)));
        Assert.Equal(EngineErrorCodes.RulesNotImplemented, refused.Error?.Code);
        Assert.Equal("rules_not_implemented", refused.Error?.Code);
        Assert.Equal(EngineFailureDisposition.Rejected, refused.Error?.Disposition);
        Assert.Equal("the request reached a rule this engine does not implement; the session is unchanged", refused.Error?.Message);
        Assert.Null(refused.Capability);
        EngineResponse other = host.Exchange(EngineRequest.OpenGame("again", "game", new GameSpecification("rhino", ["spider_man"], [], Seed: 7)));
        Assert.Equal(EngineErrorCodes.RulesNotImplemented, other.Error?.Code);
    }

    [Fact]
    public void EngineFailuresDoNotReturnInternalDiagnostics()
    {
        var host = new EngineHost(new FailingFactory("secret-card-identity"));
        EngineResponse failed = host.Exchange(EngineRequest.OpenGame("open", "game", new GameSpecification("rhino", ["spider_man"], [], Seed: 7)));
        Assert.Equal("engine_error", failed.Error?.Code);
        Assert.DoesNotContain("secret-card-identity", failed.Error?.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(29)]
    [InlineData(36)]
    [InlineData(37)]
    [InlineData(38)]
    [InlineData(39)]
    [InlineData(40)]
    [InlineData(41)]
    [InlineData(42)]
    [InlineData(43)]
    [InlineData(44)]
    public void UnsupportedVersionIsRejectedBeforeItCanOpenAGame(int version)
    {
        // The protocol includes active attack context. Older endpoints are
        // rejected before the factory can create mutable game state.
        var factory = new UnusedFactory();
        var host = new EngineHost(factory);
        var rejected = host.Exchange(new EngineRequest(version, "old-client", EngineProtocol.Open, "game", Game: new GameSpecification("rhino", ["spider_man"], null, 1)));
        Assert.Equal(50, EngineProtocol.Version);
        Assert.Equal(EngineProtocol.Version, rejected.Version);
        Assert.Equal("unsupported_version", rejected.Error?.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public void ClosingAGameReleasesItsClientChosenId()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        var specification = new GameSpecification("rhino", ["spider_man"], ModularSets: [], Seed: 7);
        var opened = host.Exchange(EngineRequest.OpenGame("open", "reusable", specification));
        Assert.Null(opened.Error);
        Assert.Null(host.Exchange(EngineRequest.CloseGame("close", "reusable", RequiredCapability(opened), opened.Revision)).Error);
        Assert.Null(host.Exchange(EngineRequest.OpenGame("reopen", "reusable", specification)).Error);
    }

    [Fact]
    public void AnInvalidDecisionIsRejectedBeforeMutationAndTheSessionRemainsAvailable()
    {
        var host = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root));
        var opened = host.Exchange(EngineRequest.OpenGame("open", "fail-closed", new GameSpecification("rhino", ["spider_man"], [], Seed: 7)));
        Assert.Null(opened.Error);
        string capability = RequiredCapability(opened);
        var rejected = host.Exchange(EngineRequest.ResolveGame("bad", "fail-closed", capability, new Decision(999, [])));
        var after = host.Exchange(EngineRequest.ResolveGame("after", "fail-closed", capability, TakeOnly(opened)));
        Assert.Equal("invalid_decision", rejected.Error?.Code);
        Assert.Null(after.Error);
    }

    [Fact]
    public void RestrictedHostsDoNotTrustWatchOrHotSeatClaims()
    {
        var specification = new GameSpecification("rhino", ["spider_man", "captain_marvel"], [], Seed: 7);
        var seatZeroHost = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), visibility: new RestrictedVisibilityPolicy(0));
        var seatOneHost = new EngineHost(DatasetGameFactory.Load(RepositoryPaths.Root), visibility: new RestrictedVisibilityPolicy(1));
        EngineResponse zero = seatZeroHost.Exchange(EngineRequest.OpenGame("zero", "game", specification, new ViewerClaim(Watch: true)));
        EngineResponse one = seatOneHost.Exchange(EngineRequest.OpenGame("one", "game", specification, new ViewerClaim(HotSeat: true)));
        Assert.Null(zero.Error);
        Assert.Null(one.Error);
        Assert.All(Hand(zero, 0), card => Assert.NotNull(card.Face));
        Assert.All(Hand(zero, 1), card =>
        {
            Assert.Null(card.Face);
            Assert.Null(card.Id);
        });
        Assert.All(Hand(one, 0), card =>
        {
            Assert.Null(card.Face);
            Assert.Null(card.Id);
        });
        Assert.All(Hand(one, 1), card => Assert.NotNull(card.Face));
    }
}
