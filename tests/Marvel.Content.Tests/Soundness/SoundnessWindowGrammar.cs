using Marvel.Rules.Timing;

namespace Marvel.Content.Tests.Soundness;

/// <summary>Abilities that answer an occurrence: a role family, a changed-facts family and an effect family.</summary>
/// <remarks>
/// <para>
/// The role family writes each role of a trigger in each of its three forms: absent, a word
/// that names one card, and a map of criteria. Its effect can always resolve, so the roles
/// alone decide whether the ability is offered. It runs in every window of
/// <see cref="Windows"/>, optional and forced. Among those windows are ones whose target
/// has been defeated before they open, and ones whose subject is a boost card that was
/// never in play.
/// </para>
/// <para>
/// The changed-facts family has the bearer change the identity's form in the interrupt
/// window of the villain's attack, then asks about the response window of the same
/// occurrence, whose target is that identity.
/// </para>
/// <para>
/// The effect family runs the card-moving and token leaves of <see cref="SoundnessGrammar"/>,
/// and each in-play effect of <see cref="SoundnessSubjects"/> on the occurrence's actor and
/// target, as an Interrupt, a Response, a Forced Interrupt and a Forced Response.
/// </para>
/// Which windows, forms and effects are drawn is our choice.
/// </remarks>
internal static class SoundnessWindowGrammar
{
    /// <summary>The counter an always-admitted program places on the identity.</summary>
    internal const string Marker = "soundness";

    private const string Marked = "{\"placeCounters\":{\"card\":\"you\",\"counter\":\"" + Marker + "\",\"count\":1}}";

    /// <summary>The windows the role family runs in: the producer, the triggering condition, the optional timing and the bearer.</summary>
    /// <remarks>
    /// The mover bears the ability in every window. The identity bears it where it is the
    /// attack's target, and in the defended attack's windows, which open after the mover may
    /// have been defeated.
    /// </remarks>
    internal static readonly (string Producer, string Event, AbilityType Timing, string Bearer)[] Windows =
    [
        (SoundnessProducers.AllyAttack, "WhenAttackInitiated", AbilityType.Interrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.AllyAttack, "WhenAttackEnds", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttack, "WhenAttackInitiated", AbilityType.Interrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttack, "WhenAttackInitiated", AbilityType.Interrupt, SoundnessWindowBook.OnIdentity),
        (SoundnessProducers.VillainAttack, "WhenBoostCardTurnedFaceup", AbilityType.Interrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttack, "WhenBoostCardTurnedFaceup", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttack, "WhenAttackEnds", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttackDefended, "WhenDamageWouldBeDealt", AbilityType.Interrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttackDefended, "WhenDamageWouldBeDealt", AbilityType.Interrupt, SoundnessWindowBook.OnIdentity),
        (SoundnessProducers.VillainAttackDefended, "WhenDamageWouldBeDealt", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttackDefended, "WhenDamageWouldBeDealt", AbilityType.Response, SoundnessWindowBook.OnIdentity),
        (SoundnessProducers.VillainAttackDefended, "WhenAttackEnds", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttackDefended, "WhenAttackEnds", AbilityType.Response, SoundnessWindowBook.OnIdentity),
    ];

    // The four words that name one card, then criteria: each alone and two together.
    private static readonly (string Name, string Json)[] Forms =
    [
        ("this", "\"this\""),
        ("attachedTo", "\"attachedTo\""),
        ("you", "\"you\""),
        ("theVillain", "\"theVillain\""),
        ("[ally]", "{\"kind\":\"ally\"}"),
        ("[enemy]", "{\"kind\":[\"villain\",\"minion\"]}"),
        ("[identity]", "{\"kind\":[\"hero\",\"alterEgo\"]}"),
        ("[treachery]", "{\"kind\":\"treachery\"}"),
        ("[sideScheme]", "{\"kind\":\"sideScheme\"}"),
        ("[titled]", "{\"title\":\"Black Cat\"}"),
        ("[traited]", "{\"trait\":\"HERO_FOR_HIRE\"}"),
        ("[untraited]", "{\"notTrait\":\"HERO_FOR_HIRE\"}"),
        ("[yours]", "{\"controller\":\"you\"}"),
        ("[owned]", "{\"owner\":\"you\"}"),
        ("[yourAlly]", "{\"kind\":\"ally\",\"controller\":\"you\"}"),
    ];

    // What the identity is before and after it changes to hero form.
    private static readonly (string Name, string Json)[] ChangedForms =
    [
        ("you", "\"you\""),
        ("[alterEgo]", "{\"kind\":\"alterEgo\"}"),
        ("[hero]", "{\"kind\":\"hero\"}"),
        ("[PeterParker]", "{\"title\":\"Peter Parker\"}"),
        ("[SpiderMan]", "{\"title\":\"Spider-Man\"}"),
        ("[GENIUS]", "{\"trait\":\"GENIUS\"}"),
        ("[AVENGER]", "{\"trait\":\"AVENGER\"}"),
        ("[yours]", "{\"controller\":\"you\"}"),
    ];

    // The windows the effect family runs in, and the card that bears the ability.
    private static readonly (string Producer, string Event, AbilityType Timing, string Bearer)[] EffectWindows =
    [
        (SoundnessProducers.AllyAttack, "WhenAttackEnds", AbilityType.Response, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttack, "WhenAttackInitiated", AbilityType.Interrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.AllyAttack, "WhenAttackInitiated", AbilityType.ForcedInterrupt, SoundnessWindowBook.OnMover),
        (SoundnessProducers.VillainAttackDefended, "WhenAttackEnds", AbilityType.ForcedResponse, SoundnessWindowBook.OnIdentity),
    ];

    private static readonly string[] Roles = ["subject", "actor", "target"];

    /// <summary>The role family, the changed-facts family, then the effect family.</summary>
    internal static IReadOnlyList<SoundnessWindowProgram> Programs() => [.. RolePrograms(), .. Changed(), .. Effects()];

    /// <summary>Each window, optional and forced, with no role and with each role in each form.</summary>
    internal static IReadOnlyList<SoundnessWindowProgram> RolePrograms()
    {
        var programs = new List<SoundnessWindowProgram>();
        foreach (var (producer, condition, optional, bearer) in Windows)
        {
            foreach (var timing in new[] { optional, Forced(optional) })
            {
                programs.Add(Role(producer, bearer, condition, timing, []));
                foreach (string role in Roles)
                    foreach (var (form, json) in Forms)
                        programs.Add(Role(producer, bearer, condition, timing, [new(role, form, json)]));
            }
        }
        return programs;
    }

    /// <summary>The villain's attack on an identity that changes form before the response window of its initiation.</summary>
    internal static IReadOnlyList<SoundnessWindowProgram> Changed()
    {
        var programs = new List<SoundnessWindowProgram>();
        foreach (var timing in new[] { AbilityType.Response, AbilityType.ForcedResponse })
        {
            foreach (var (form, json) in ChangedForms)
            {
                programs.Add(Role(SoundnessProducers.VillainAttack, SoundnessWindowBook.OnMover, "WhenAttackInitiated", timing,
                    [new("target", form, json)]) with
                { Prelude = "{\"changeForm\":{\"player\":\"you\",\"to\":\"hero\"}}" });
            }
        }
        return [.. programs.Select(program => program with
        {
            Program = program.Program with { Name = program.Program.Name + "after(changeForm)" },
        })];
    }

    /// <summary>Each leaf, each in-play effect on the occurrence's actor and target, and a draw by its player, in each effect window.</summary>
    internal static IReadOnlyList<SoundnessWindowProgram> Effects()
    {
        var effects = SoundnessGrammar.Leaves().ToList();
        foreach (var (name, json) in SoundnessSubjects.Effects)
        {
            foreach (string card in new[] { "trigger.actor", "trigger.target" })
            {
                effects.Add(new($"{name}({card})",
                    string.Format(System.Globalization.CultureInfo.InvariantCulture, json, "\"" + card + "\""), Depth: 1));
            }
        }
        // The occurrence's player, in the one position a player reference alone decides.
        effects.Add(new("draw(trigger.player)", "{\"draw\":{\"player\":\"trigger.player\",\"count\":1}}", Depth: 1));
        var programs = new List<SoundnessWindowProgram>();
        foreach (var (producer, condition, timing, bearer) in EffectWindows)
        {
            foreach (var effect in effects)
            {
                programs.Add(new(effect with { Name = Name(producer, bearer, condition, timing) + effect.Name },
                    producer, bearer, condition, timing));
            }
        }
        return programs;
    }

    private static SoundnessWindowProgram Role(string producer, string bearer, string condition, AbilityType timing,
        IReadOnlyList<SoundnessRole> roles) =>
        new(new(Name(producer, bearer, condition, timing)
                + string.Join(",", roles.Select(role => role.Name + "=" + role.Form)), Marked, Depth: 1),
            producer, bearer, condition, timing)
        { Roles = roles, AlwaysAdmitted = true };

    private static string Name(string producer, string bearer, string condition, AbilityType timing) =>
        $"{timing}@{condition}/{producer}/{bearer}:";

    private static AbilityType Forced(AbilityType optional) =>
        optional == AbilityType.Interrupt ? AbilityType.ForcedInterrupt : AbilityType.ForcedResponse;
}
