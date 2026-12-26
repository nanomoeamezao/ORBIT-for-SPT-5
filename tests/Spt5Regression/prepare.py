import re
import sys
from pathlib import Path


root = Path(sys.argv[1])


def methods(file, names):
    source = (root / file).read_text(encoding="utf-8-sig")
    result = []
    for name in names:
        match = re.search(r"^    (?:private|internal|public) [^\n]*?\b" + name + r"\(", source, re.M)
        if match is None:
            continue
        signature = source[match.start():source.index("\n", match.end())]
        if "=>" in signature and signature.endswith(";"):
            result.append(signature)
            continue
        body = source[match.start():]
        first = re.search(r"^        =>.*?;|^    \}$", body, re.M | re.S)
        if first is None:
            raise ValueError(f"{name} has no method body: {signature}")
        result.append(body[:first.end()])
    return "\n\n".join(result)


brain = (root / "Brain/OrbitBrainLayer.cs").read_text(encoding="utf-8-sig")
fields = brain[brain.index('    private const string LayerName'):brain.index('    // Substrings')]
recovery = (root / "Systems/OrbitMovementRecovery.cs").read_text(encoding="utf-8-sig")
handoff_fields = recovery[recovery.index("    internal bool HandoffPending"):recovery.index("    // Support-loss tracking")]
awake = (root / "Systems/AwakeMotion.cs").read_text(encoding="utf-8-sig")
stall_start = awake.find("    private float _sainStillSince")
stall_observer = awake[stall_start:awake.index("    internal void TraceRecovery")] if stall_start >= 0 else ""
output = Path(sys.argv[2])
output.parent.mkdir(parents=True, exist_ok=True)
output.write_text(
    "using EFT;\nusing Orbit.Core;\nusing Orbit.Entities;\nusing Orbit.Helpers;\nusing Orbit.Navigation;\nusing Orbit.Brain;\nusing Orbit.Systems;\nusing UnityEngine;\n"
    "namespace Orbit.Brain { partial class OrbitBrainLayer {\n"
    + fields + methods("Brain/OrbitBrainLayer.cs", (
        "InCombatLayer", "IsCombatLayer", "SainOwnsLayer", "ObserveCombat", "OnLayerChanged", "IsActive"))
    + "\n}}\nnamespace Orbit.Systems {\npartial class WaypointSystem {\n"
    + methods("Systems/WaypointSystem.cs", ("IsSquadIslanded",))
    + "\n}\npartial class DormancySystem {\n"
    + methods("Systems/DormancySystem.cs", ("SleepSquad",))
    + "\n}\npartial class OrbitMovementRecovery {\n"
    + handoff_fields + methods("Systems/OrbitMovementRecovery.cs", (
        "CancelHandoff", "DeferHandoff", "BeginDeferredNativeLink", "InvalidateNativePosition",
        "ConfirmNativeLink", "HandoffFallback"))
    + "\n}\npartial class AwakeMotion {\n" + stall_observer
    + "\n}}\nnamespace Orbit.Entities { partial class Squad {\n"
    + methods("Entities/Squad.cs", ("ReleaseIslandPin",))
    + "\n}}\nnamespace Orbit.Tasks.Strategies { partial class GotoObjectiveStrategy {\n"
    + methods("Tasks/Strategies/GotoObjectiveStrategy.cs", ("AssignNewObjective", "IsLootPoi", "ResetDuration"))
    + "\n}}\n",
    encoding="utf-8",
)
