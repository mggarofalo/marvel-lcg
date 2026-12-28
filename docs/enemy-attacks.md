# Enemy attacks

`src/Marvel.Rules/Play/Attack.cs`, `src/Marvel.Rules/Play/Damage.cs`, and the
Core ability rows in `datasets/abilities/abilities.json` implement enemy
attacks. The attack is an agenda sequence because defense and ability windows
can require player decisions.

## Initiation window

`rr:attack-enemy-activation.5` gives interrupts triggered when an enemy attacks
the same timing as interrupts triggered when it initiates an attack. The engine
therefore opens one initiation occurrence before boost cards are dealt.

Forced interrupts resolve before optional interrupts. On the Core Rhino board,
Charge can grant overkill and schedule its own discard before Spider-Man's
Spider-Sense is offered. Both are data-driven abilities interpreted through the
card DSL rather than card-specific C#.

The occurrence records the enemy actor, attacked player, and target character.
Those roles are distinct: an ally may become the target while its controller
remains the attacked player. Actor and target facts are captured when the
window opens so control changes inside the window do not redefine the attack.

A forced interrupt phrased "would attack" precedes ordinary attack interrupts
within the forced tier (`rr:would`). Webbed Up therefore replaces the attack
before Charge or Ultron II can trigger. Status-card replacement remains first.

## Six attack steps

`rr:attack-enemy-activation` defines this order:

1. give the attacking enemy its facedown boost cards;
2. declare a defender, if any;
3. reveal boost cards, resolve Boost abilities, and count icons;
4. calculate and store the attack damage;
5. deal that stored amount to the target character; and
6. resolve the end of the attack.

The boost card remains facedown while the player chooses a defender. Steps 4
and 5 are separate occurrences: effects between them do not recalculate the
amount that step 4 fixed.

`World.Attack` persists the active enemy, attacked player, target, defender,
and calculated damage across prompts. Only one attack is active because an
activation initiated during another activation is queued to run afterwards
(`rr:activation.8`).

`World.Activity` (`EnemyActivationLifecycle`) is the one owner of the live and
finished activation and attack. Its transitions are named for the step that
makes them: an attack is prepared for its initiation window, revised while its
steps resolve, and finished at step 6; a scheme begins and finishes; an
activation completes. Every resulting state is validated: an attack always
belongs to an attack activation of the same enemy, and a basic defense always
has a defender. A changed defender that moves the target player
(`rr:defend-defense.3.1`, `.5`) moves the activation's player with it. A
multi-hero attack moving to its next hero does not: the activation staying
against the player it was initiated against is our choice. Extra targets added during the initiation
window (Whirlwind) are part of the prepared attack and end with it. Preparing an
attack or beginning a scheme while a different activation is live raises
`RulesNotImplementedException`, since `rr:activation.8` makes it wait.
`EnemyActivationLifecycle.Restore` writes a whole validated state, for boards
built directly as fixtures.

## Defense

A ready hero or ally may make the normal step-2 defense. A hero making a basic
defense exhausts and applies DEF; an ally becomes the damage target without
applying a DEF value. Card text may declare a defender earlier, including an
already exhausted character where the text permits it.

Step 2 offers basic defense to one controller at a time. Eligible helpers act
in player order, followed by the attacked player. This deterministic ordering
is our product choice: the rulebook requires the defending player to exhaust a
character they control, but does not prescribe a network scheduling protocol.
A helper's pass preserves the remaining players' choices; accepting any defense
ends this selection. Required defense becomes non-cancellable at the last
eligible controller. Seats without a legal candidate are skipped. These prompts
share one declaration occurrence, so passes do not open extra timing windows.
The answering seat is distinct from the attacked player until defense commits.
A pass names its known consequence: offer the next eligible player a choice,
leave the attack undefended when nobody else can use basic defense, or keep an
already established ability defense. Skipped empty seats do not receive a
confirmation prompt.

While players are in separate game areas, only characters the attacking enemy
can reach are defender candidates, and only performers it can reach may use a
defense-labeled ability (`pack:mc11:game-areas`: players "cannot attack or
defend enemies in other game areas"). See [places.md](places.md).

Engine replay v4 versions this changed decision sequence. Protocol 19 and save
schema 4 already represent prompt ownership and accepted declines; their shapes
are unchanged. The state digest serializes cards, not attack continuation state.
Passed opportunities are reconstructed from the accepted decision trace. Earlier
replay contracts are rejected; they are not silently migrated.

Status replacement has the highest interrupt priority. If stunned replaces
the attack, the prepared attack and activation are cleared before ordinary card
interrupts observe them.

## Boosts and scoped effects

Each boost icon adds one to the attacking enemy's ATK for that attack. The
modifier is a lasting effect bound to that activation (`Duration.During`), so it
survives any prompt between reveal and damage and ends in step 6.

A star in an attachment's modified stat field tells the engine to inspect that
attachment when the enemy uses the stat. A star in a boost field instead marks
a Boost ability. The printed field and card location decide which rule applies.

Charge demonstrates both non-immediate effect shapes supported by the Core
ability data:

- the attack itself gains overkill (`rr:overkill.1` defines the keyword on
  "this attack"), so Rhino never reads as having it; and
- a delayed effect discards Charge when the attack ends.

Activation-bound effects retain the agenda's exact activation ID as their
`Activity`; an attack a player makes inside the activation has its own. A delayed
instruction authored before its attack is scheduled binds through the source
ability occurrence to that scheduled activation. Damage notifications carry the
originating activation ID through direct, indirect and overkill placement;
unrelated damage from the same character cannot borrow the effect. Each damaged
recipient receives the instruction before defeat cleanup, while prevention can
leave a recipient unaffected.

Normal ending expires effects before ending responses. The completion sentinel
also retires that activation's registrations when replacement skips the final
attack or scheme occurrence. It does not expire another activation's effects.

## Damage and defeat

`Damage.Attack` applies defense, prevention, tough, piercing, and overkill in
rule order. `Card.Damage` stores sustained damage; remaining hit points are
derived from printed hit points minus that value.

When damage defeats a character, the same occurrence gains the defeat
condition and opens the corresponding windows before the card leaves play.
Overkill snapshots the defeated ally's controller or the attacked minion's
villain target before moving the defeated card.

Retaliate happens only after the attack resolves and only if the retaliating
character remains eligible. Ranged suppresses retaliate for that attack.

## Enemy schemes

Scheming uses the same activation framework. Boost cards and abilities resolve
before a separate step places the enemy's modified SCH threat. The scheme has
distinct initiation and ending conditions, so responses that refer to the
completed scheme resolve after the threat placement.

## Supported boundary

The Core villains, minions, attachments, statuses, and player responses are
executable. Later attack patterns helped validate the general timing and DSL
shapes, but they are not runtime content. See [scope.md](scope.md).

A card-created attacked-player ally defense requirement belongs to the exact
activation, enemy and attacked identity. The ordinary defender offer and execution
both enforce it. An exhausted ally does not make the player able to defend, and
another player's ally cannot satisfy it. While a ready controlled ally is required,
a defense-labeled ability cannot establish the identity as the first defender.
The activation completion sentinel expires the registration even after cancellation.

Enemy attack damage-taking responses use RR 1.8 step six: the attack finishes,
forced abilities (including retaliate) resolve, then non-forced abilities. Positive
actual placement receipts, with original attacker and recipient facts, survive
into that shared attack-end occurrence; child damage execution does not open a
separate earlier damage-response window. Same-title villain succession preserves
the character, while a reentered minion is a new copy.

Damage-owned defeat receipts also survive into that shared window. Each actual
damage recipient registers its exact occurrence and incarnation before defeat
settlement. The authoritative defeat record captures the original controller
before departure or identity elimination can finish the attack. Overkill and
indirect recipients retain separate defeat instances; nested nonattack damage,
boost abilities, retaliation and prevented or replaced defeats cannot supply one.
Early activation completion preserves all frames of its current occurrence so
an elimination inside a continuation cannot erase the shared response window.
