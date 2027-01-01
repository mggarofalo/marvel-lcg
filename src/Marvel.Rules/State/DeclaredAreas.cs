namespace Marvel.Rules.State;

/// <summary>The places a game's setup data declares, found by id.</summary>
public static class DeclaredAreas
{
    /// <summary>Gives a world the declared areas its game brings, once, before any is reached.</summary>
    /// <param name="world">The world.</param>
    /// <param name="areas">The areas.</param>
    public static void BringAreas(this World world, AreaDeclarations areas)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(areas);
        if (world._places.Declarations.All.Length > 0)
        {
            throw new InvalidOperationException("the game already has its declared areas");
        }

        if (areas.All.FirstOrDefault(area => area.Seat >= world.Players) is { } unseated)
        {
            throw new ArgumentException(
                $"declared area '{unseated.Declaration.Id}' is brought by seat {unseated.Seat}, which is not in the game",
                nameof(areas));
        }

        world._places.Declarations = areas;
    }

    /// <summary>The declared areas this game brings; empty unless setup data declares one.</summary>
    /// <param name="world">The world.</param>
    public static AreaDeclarations AreaDeclarations(this World world)
    {
        ArgumentNullException.ThrowIfNull(world);
        return world._places.Declarations;
    }

    /// <summary>The one area a declared id names, made if a step of the game reaches it first.</summary>
    /// <remarks>
    /// <para>
    /// The declaration holds from the start of the game; the area object is
    /// made the first time a step of the game writes to it, as
    /// <see cref="WorldTopology.AreaOf"/> makes any other. A deck that has a
    /// discard pile is made with it, deck first, whichever id is asked for.
    /// When and in what order the objects are made is the engine's choice: no
    /// rule reads whether one exists.
    /// </para>
    /// <para>
    /// Inside a read, a place not yet made is answered empty and is not added.
    /// </para>
    /// </remarks>
    /// <param name="world">The world.</param>
    /// <param name="id">A declared deck's, pile's or discard pile's id.</param>
    public static Area DeclaredArea(this World world, string id)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(id);
        var brought = world._places.Declarations.Find(id)
            ?? throw new InvalidOperationException($"this game brings no declared area '{id}'");
        if (world._places.FindDeclared(id) is { } made)
        {
            return made;
        }

        if (world._places.Reading)
        {
            return world._places.UnmadeDeclared(brought, id);
        }

        var declaration = brought.Declaration;
        var first = world._places.MakeDeclared(brought, declaration.Id);
        if (declaration.DiscardPile is not { } pile)
        {
            return first;
        }

        var second = world._places.MakeDeclared(brought, pile.Id);
        return id == pile.Id ? second : first;
    }
}
