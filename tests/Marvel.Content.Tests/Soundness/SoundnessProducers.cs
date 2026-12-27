using Marvel.Content.Behavior;
using Marvel.Rules.Play;
using Marvel.Rules.Prompts;
using Marvel.Rules.State;

namespace Marvel.Content.Tests.Soundness;

/// <summary>The recipes that make an occurrence on a scene, each the same for every program.</summary>
/// <remarks>
/// <list type="bullet">
/// <item><c>allyAttack</c>: Black Cat uses her basic attack on the villain (rr:ally.2). The
/// occurrence's actor is Black Cat and its target the villain.</item>
/// <item><c>villainAttack</c>: the villain attacks the player, who declares no defender
/// (rr:enemy-attack). The actor is the villain and the target the identity; the boost card
/// is the subject of its own occurrence.</item>
/// <item><c>villainAttackDefended</c>: the same attack, which Black Cat defends, so she is the
/// target of the damage and may be defeated by it before the attack ends.</item>
/// </list>
/// Which recipes is our choice. None is written for a program: a recipe names only the scene's
/// own cards. No scene has the identity in hero form, a side scheme, or threat on the main
/// scheme, so no recipe makes a thwart or a hero's basic power.
/// </remarks>
internal static class SoundnessProducers
{
    internal const string AllyAttack = "allyAttack";
    internal const string VillainAttack = "villainAttack";
    internal const string VillainAttackDefended = "villainAttackDefended";

    /// <summary>Starts the producer's occurrence on a dealt scene.</summary>
    internal static void Begin(string producer, CanonicalCoreScene scene)
    {
        var world = scene.World;
        var villain = Villain(world);
        if (producer == AllyAttack)
        {
            AllyBasicPowers.AllyPower(world, world.Facts, scene.Find(new SceneCard(SoundnessBook.Mover)), villain,
                BasicPowers.AttackVerb, []);
        }
        else
        {
            world.Agenda.Add(new PhaseStep(new EnemyAttackOperation(), 1, 1, Subject: villain.ObjectId, Seat: 0));
        }
    }

    /// <summary>The producer's answer when the attacked player is asked for a defender.</summary>
    internal static Decision Defender(string producer, Prompt asked) =>
        producer == VillainAttackDefended && asked.Affordances.Count > 0
            ? Decision.Take(asked.Affordances[0].Id)
            : Decision.Decline;

    /// <summary>The scene's one villain.</summary>
    internal static Card Villain(World world) => world.AreaOf(DeckType.VillainArea).Cards[0];
}
