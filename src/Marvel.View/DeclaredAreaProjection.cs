using Marvel.Rules.State;

namespace Marvel.View;

/// <summary>Describes the declared places a game brings.</summary>
internal static class DeclaredAreaProjection
{
    /// <summary>One descriptor per declared id, decks before their discard piles, in the order the game brings them.</summary>
    public static IReadOnlyList<DeclaredAreaDescriptor> From(World world)
    {
        var described = new List<DeclaredAreaDescriptor>();
        foreach (var brought in world.AreaDeclarations().All)
        {
            var declaration = brought.Declaration;
            var pile = declaration.DiscardPile;
            described.Add(new(
                declaration.Id, declaration.Name, declaration.Article,
                declaration.Kind == AreaKind.Deck ? DeclaredAreaDescriptor.Deck : DeclaredAreaDescriptor.Pile,
                brought.Seat, Made(world, declaration.Id), pile?.Id));
            if (pile is not null)
            {
                described.Add(new(
                    pile.Id, pile.Name, pile.Article, DeclaredAreaDescriptor.DiscardPile,
                    brought.Seat, Made(world, pile.Id), declaration.Id));
            }
        }

        return described;
    }

    private static int? Made(World world, string id) =>
        world.Areas.FirstOrDefault(area => area.DeclaredId == id)?.Id;
}
