using System.Text.Json.Nodes;
using Marvel.Content.Setup;
using Marvel.Content.Tests.Cards;
using Marvel.Tests;
using Xunit;

namespace Marvel.Content.Tests.Setup;

// Power Stone (16149) is a one-card modular set within The Galaxy's Most Wanted (ruling
// 408decdf6cd8c4b5). Ship Command (16142–16148), the other modular set of its packet, stays
// closed: the Milano's "resource for any player" lets one seat spend another seat's card.
public sealed class PowerStoneAdmissionTests
{
    private const string Face = "16149";
    private static readonly string[] ShipCommand = ["16142", "16143", "16144", "16145", "16146", "16147", "16148"];
    private static readonly string SetupJson = File.ReadAllText(RepositoryPaths.Dataset("setup", "setup.json"));
    private static readonly string CardJson = File.ReadAllText(RepositoryPaths.Dataset("cards", "cards.json"));
    private static readonly CardCatalog Cards = CardCatalog.Parse(CardJson);

    [Fact]
    public void ThePowerStoneSetOpensAsAModularAndShipCommandStaysClosed()
    {
        var setup = SetupCatalog.Parse(SetupJson);
        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole("power_stone"));
        Assert.Equal([Face], setup.EncounterSet("power_stone"));
        Assert.Equal(EncounterSetRole.Modular, setup.EncounterRole("ship_command"));
        var result = ProductAdmission.Admit(setup, Cards, AuthoredCards.Book.Authored);
        Assert.Contains(Face, result.Playable);
        Assert.Contains("power_stone", result.Setup.EncounterSetNames);
        Assert.All(ShipCommand, face => Assert.Contains(face, AuthoredCards.Book.Authored));
        Assert.All(ShipCommand, face => Assert.DoesNotContain(face, result.Playable));
        Assert.DoesNotContain("ship_command", result.Setup.EncounterSetNames);
    }
}
