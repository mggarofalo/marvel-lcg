using Marvel.Content.Behavior;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Behavior;

public sealed class GameLifecycleTests
{
    private static readonly SetupCatalog Setup = SetupCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json")));

    private static readonly CardCatalog Cards = CardCatalog.Parse(
        File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json")));

    [Rule("rr:round-overview")]
    [Rule("rr:player-phase")]
    [Fact]
    public void ATurnIsOpenOnlyInsideThePlayerPhaseAcrossAWholeRound()
    {
        // rr:round-overview: "1. Player phase begins. 2. Each player takes a turn.
        // 3. Player phase ends. 4. Villain phase begins." A turn is open only
        // between its beginning and its end, and the next round begins with the
        // first player.
        var scene = Deal("behavior:rr:player-phase:published-result", "spider_man", "captain_marvel");
        var game = Begin(scene);
        var agenda = scene.World.Agenda;

        Assert.True(agenda.PlayerTurnOpen);
        Assert.False(game.IsForcedResolutionPrompt);
        game.Resolve(Decision.Decline);
        Assert.Equal(1, game.Active);
        Assert.True(agenda.PlayerTurnOpen);
        game.Resolve(Decision.Decline);
        Assert.Equal(GamePhase.EndPhase, game.Phase);
        Assert.False(agenda.PlayerTurnOpen);

        for (int step = 0; game.Round == 1 && game.Pending is { } asked && step < 50; step++)
        {
            if (game.Phase != GamePhase.PlayerTurn) Assert.False(agenda.PlayerTurnOpen);
            game.Resolve(asked.Cancellable || asked.Affordances.Count == 0
                ? Decision.Decline : Decision.Take(asked.Affordances[0].Id));
        }

        Assert.Equal(2, game.Round);
        Assert.Equal(GamePhase.PlayerTurn, game.Phase);
        Assert.Equal(scene.World.FirstPlayer, game.Active);
        Assert.True(agenda.PlayerTurnOpen);
        Assert.True(game.IsRootPrompt);
    }

    [Rule("rr:villain-defeat")]
    [Fact]
    public void WinningMidTurnClosesTheTurnAndReportsOverFromTheWorld()
    {
        // "If the final stage of the villain deck is defeated, the players win
        // the game." Rhino II has 15 HP per player; Spider-Man attacks for 2.
        var scene = Deal("behavior:rr:villain-defeat:published-result");
        scene.Apply(new SetSceneVillain(new("01095")));
        scene.Apply(new SetSceneForm(0, "01001a"));
        scene.Apply(new SetSceneDamage(new("01095"), 14));
        scene.Apply(new SetPlayerHand(0, []));
        var game = Begin(scene);
        var attack = Assert.Single(game.Pending!.Affordances, option =>
            option.Verb == BasicPowers.AttackVerb
            && option.AnchorId == scene.World.Seats[0].IdentityCard.ObjectId);

        game.Resolve(new Decision(attack.Id, [scene.Find(new("01095")).ObjectId]));

        Assert.True(scene.World.IsOver);
        Assert.Equal(GamePhase.Over, game.Phase);
        Assert.False(scene.World.Agenda.PlayerTurnOpen);
        Assert.False(game.IsForcedResolutionPrompt);
        Assert.Null(game.PromptFor(0));
    }

    private static CanonicalCoreScene Deal(string authority, params string[] heroes) =>
        CanonicalCoreScene.Deal(
            new CoreSceneRequest(authority, "rhino",
                heroes.Length == 0 ? ["spider_man"] : heroes, 855),
            Setup, Cards, AuthoredCards.Runner());

    private static Game Begin(CanonicalCoreScene scene)
    {
        var game = Game.Begin(scene.World, Cards, scene.World.Abilities);
        Assert.False(scene.World.Agenda.PlayerTurnOpen);
        while (game.Phase == GamePhase.Mulligan)
            game.Resolve(Decision.Take(game.Pending!.Affordances.Single(option => option.Verb == Game.ResolveMulligans).Id));
        Assert.Equal(GamePhase.PlayerTurn, game.Phase);
        Assert.Equal(1, game.Round);
        return game;
    }
}
