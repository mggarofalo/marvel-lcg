---------------------------- MODULE LedgerCommit ----------------------------
\* A bounded abstraction of one session's durable commit and its recovery:
\* SessionTransaction.CommitAndPublish (project, commit, publish) and
\* FileSessionStore.CommitGeneration (write and move the session file, write
\* and move the authority file, then move the manifest), with a crash allowed
\* at any step and a restart that loads what the manifest names
\* (FileSessionStore.Load). File:line refs as of c9603bd3; models/tla/README.md
\* maps each property to its guard. The rulebook is silent on storage: every
\* rule here is the server's own choice (docs/session-ledger.md,
\* "Transactional mutation" and "Load and recovery").
\*
\* A generation is named by a number, as the C# names one by a fresh random
\* id; its content is the save it carries, of which only "is it retired"
\* matters here. Every file move is MoveDurably, so a completed step survives
\* a crash and an interrupted step leaves its source in place.
EXTENDS Naturals

CONSTANTS MaxGenerations,  \* generations ever written, the opening one included
          MaxCrashes,      \* process crashes across the run
          FaultManifestBeforeAuthority  \* seeded fault (m): the manifest moves first

Gens == 1..MaxGenerations
Files == {"none", "tmp", "final"}

VARIABLES
  sess, auth,   \* per generation: the session file and the authority file
  retired,      \* per generation: whether its save is retired (an owner close)
  manifest,     \* the generation the durable manifest names
  gens,         \* generations allocated so far
  live,         \* "serving" | "frozen" | "removed" | "withheld" | "down"
  liveGen,      \* the generation the live session publishes
  pc,           \* where the request in flight is
  cand, stable, \* the generation being committed; the manifest when it began
  acked,        \* generations whose request was acknowledged
  crashes,
  outcome       \* the newest request's outcome

commitVars == <<sess, auth, retired, manifest, gens, live, liveGen, pc,
                cand, stable, acked, crashes, outcome>>
disk == <<sess, auth, retired, manifest>>

\* The order CommitGeneration takes its steps in (FileSessionStore.cs:198-212).
\* Fault (m) moves the manifest before the authority file.
Steps == IF FaultManifestBeforeAuthority
         THEN <<"save_tmp", "save_final", "man_tmp", "man_moved", "auth_tmp", "auth_final">>
         ELSE <<"save_tmp", "save_final", "auth_tmp", "auth_final", "man_tmp", "man_moved">>
StepIndex(p) == CHOOSE k \in 1..6 : Steps[k] = p
After(p) == IF p = "projected" THEN Steps[1]
            ELSE IF StepIndex(p) = 6 THEN "committed" ELSE Steps[StepIndex(p) + 1]
ManifestMoved == pc \in {"committed"} \/
                 (pc \in {"save_tmp", "save_final", "auth_tmp", "auth_final", "man_tmp", "man_moved"}
                  /\ StepIndex(pc) >= StepIndex("man_moved"))

Init ==
  \* `open` committed generation 1 and published it.
  /\ sess = [g \in Gens |-> IF g = 1 THEN "final" ELSE "none"]
  /\ auth = [g \in Gens |-> IF g = 1 THEN "final" ELSE "none"]
  /\ retired = [g \in Gens |-> FALSE]
  /\ manifest = 1 /\ gens = 1
  /\ live = "serving" /\ liveGen = 1
  /\ pc = "idle" /\ cand = 0 /\ stable = 1
  /\ acked = {1} /\ crashes = 0 /\ outcome = "none"

\* A gameplay, history or lifecycle mutation reaches SessionTransaction.
\* `close` by the owner writes a retired save.
Begin ==
  /\ live = "serving" /\ pc = "idle" /\ gens < MaxGenerations
  /\ \E close \in BOOLEAN :
       /\ gens' = gens + 1 /\ cand' = gens + 1 /\ stable' = manifest
       /\ retired' = [retired EXCEPT ![gens + 1] = close]
  /\ pc' = "begun" /\ outcome' = "none"
  /\ UNCHANGED <<sess, auth, manifest, live, liveGen, acked, crashes>>

\* SessionTransaction.CommitAndPublish (SessionTransaction.cs:31): the
\* response is projected before anything is written.
Project ==
  /\ pc = "begun" /\ pc' = "projected"
  /\ UNCHANGED <<disk, gens, live, liveGen, cand, stable, acked, crashes, outcome>>

\* One CommitGeneration step. Writing a temporary file and moving it into
\* place are separate steps; a move is durable once it returns.
Write(f, p) == [f EXCEPT ![cand] = IF p \in {"save_tmp", "auth_tmp"} THEN "tmp" ELSE "final"]
StoreStep ==
  /\ pc \in {"projected", "save_tmp", "save_final", "auth_tmp", "auth_final", "man_tmp"}
  /\ LET p == After(pc) IN
       /\ pc' = p
       /\ sess' = IF p \in {"save_tmp", "save_final"} THEN Write(sess, p) ELSE sess
       /\ auth' = IF p \in {"auth_tmp", "auth_final"} THEN Write(auth, p) ELSE auth
       /\ manifest' = IF p = "man_moved" THEN cand ELSE manifest
  /\ UNCHANGED <<retired, gens, live, liveGen, cand, stable, acked, crashes, outcome>>
\* The commit's last step returned: the manifest is the durable one.
Committed ==
  /\ pc = Steps[6] /\ pc' = "committed"
  /\ UNCHANGED <<disk, gens, live, liveGen, cand, stable, acked, crashes, outcome>>

\* HostedSession.Publish, then the acknowledgement. An owner close removes the
\* live session (EngineHostLifecycle.cs:43-53).
Publish ==
  /\ pc = "committed"
  /\ live' = IF retired[cand] THEN "removed" ELSE "serving"
  /\ liveGen' = cand
  /\ acked' = acked \cup {cand}
  /\ pc' = "idle" /\ outcome' = "ok"
  /\ UNCHANGED <<disk, gens, cand, stable, crashes>>

\* A failure before the manifest has moved, projection's included, is
\* save_failed: the candidate is discarded and the live session is unchanged.
\* Once the manifest has moved, a failure (the directory flush) is uncertain:
\* the session freezes until a restart (FileSessionStore.cs:224-239,
\* HostedSession.RequireRecovery).
Fail ==
  /\ pc \notin {"idle", "committed"}
  /\ IF ManifestMoved
     THEN live' = "frozen" /\ outcome' = "session_recovery_required"
     ELSE live' = live /\ outcome' = "save_failed"
  /\ pc' = "idle"
  /\ UNCHANGED <<disk, gens, liveGen, cand, stable, acked, crashes>>

\* The process stops at any point. Files stay as they are.
Crash ==
  /\ crashes < MaxCrashes /\ live # "down"
  /\ crashes' = crashes + 1 /\ live' = "down" /\ pc' = "idle"
  /\ UNCHANGED <<disk, gens, liveGen, cand, stable, acked, outcome>>

\* Startup (FileSessionStore.Load, "Load and recovery"): read what the
\* manifest names; a retired save is not published; a generation whose files
\* cannot be read is withheld.
Restart ==
  /\ live = "down"
  /\ live' = CASE sess[manifest] # "final" \/ auth[manifest] # "final" -> "withheld"
               [] retired[manifest] -> "removed"
               [] OTHER -> "serving"
  /\ liveGen' = manifest
  /\ UNCHANGED <<disk, gens, pc, cand, stable, acked, crashes, outcome>>

\* Nothing more is asked: the session is gone, withheld, frozen with no
\* crash left to restart it, or out of generations.
Done ==
  /\ pc = "idle" /\ live # "down"
  /\ live \in {"removed", "withheld", "frozen"} \/ gens = MaxGenerations
  /\ UNCHANGED commitVars

Next == Begin \/ Project \/ StoreStep \/ Committed \/ Publish \/ Fail \/ Crash \/ Restart \/ Done

Spec == Init /\ [][Next]_commitVars

-----------------------------------------------------------------------------

TypeOK ==
  /\ sess \in [Gens -> Files] /\ auth \in [Gens -> Files]
  /\ manifest \in Gens /\ liveGen \in Gens /\ acked \subseteq Gens

\* An acknowledged generation is durable: the manifest names it or a later one.
AckImpliesDurable == \A g \in acked : g <= manifest

\* Recovery would load the generation committed before the request in flight,
\* or that request's own, with its session and authority files both whole.
RecoveryIsOldOrNew ==
  /\ manifest \in {stable, cand}
  /\ sess[manifest] = "final" /\ auth[manifest] = "final"

\* A failed request leaves the live session as it was; an uncertain one only
\* freezes it.
FailureLeavesLiveUnchanged ==
  [][outcome' # outcome /\ outcome' = "save_failed" => UNCHANGED <<live, liveGen>>]_commitVars
UncertainOnlyFreezes ==
  [][outcome' # outcome /\ outcome' = "session_recovery_required" =>
       live' = "frozen" /\ UNCHANGED liveGen]_commitVars

\* Once the manifest names a retired save, the session is never served again
\* except by the close still in flight, which holds the old session until it
\* publishes the removal.
RetiredNeverRepublished == retired[manifest] /\ pc = "idle" => live # "serving"
=============================================================================
