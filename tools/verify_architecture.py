# verify_architecture.py — 通过静态文本规则快速检查层边界。
# 学习与使用：先读目录规则，再运行 Roslyn ArchitectureChecks；该脚本不能替代符号级检查。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Check structural boundaries that the compiler cannot enforce inside the Godot assembly."""
from pathlib import Path
import re
import sys

# Repository text is UTF-8 on every platform; never use the Windows locale codec.

root = Path(__file__).resolve().parents[1]
errors = []
for folder in ("Core", "Simulation", "AI", "Application", "Replay", "Infrastructure"):
    for path in (root / "Scripts" / folder).rglob("*.cs"):
        source = path.read_text(encoding="utf-8")
        if re.search(r"\bpartial\s+class\s+Main\b", source):
            errors.append(f"{path.relative_to(root)}: Godot Main implementation belongs to Presentation")
        if folder in ("Core", "Simulation", "AI", "Application", "Replay", "Infrastructure") and re.search(r"\bLoc\.", source):
            errors.append(f"{path.relative_to(root)}: use engine-independent GameText, not the UI localization adapter")

for file in ("UnitSnapshot.cs", "EconomySnapshot.cs"):
    path = root / "Scripts/Core/Snapshots" / file
    for line in path.read_text(encoding="utf-8").splitlines():
        # Factories may take runtime entities, but stored fields must not retain them.
        if re.search(r"public\s+(?:List<)?(?:Unit|Economy)(?:>)?\s+\w+\s*[;=]", line):
            errors.append(f"{path.relative_to(root)}: snapshot retains mutable runtime state")

for path in (root / "Scripts/Application").rglob("*.cs"):
    if re.search(r"(?:\bnew\s+|:\s*)(?:Label|Control|Button|CanvasItem|Node2D)\b|\b(?:Label|Control|Button|CanvasItem|Node2D)\??\s+[a-zA-Z_]\w*\s*[,;)=]", path.read_text(encoding="utf-8")):
        errors.append(f"{path.relative_to(root)}: application orchestration depends on a view type")

for path in (root / "Scripts/Presentation").rglob("*.cs"):
    source = path.read_text(encoding="utf-8")
    # These live controls have migrated to typed commands. Keep the rule narrow and explicit:
    # training setup and model request scheduling are separate boundaries still being refactored.
    if re.search(r"\bsim\.(?:Build|Enqueue|SetPlayer\w+|SellPlayerBuilding|CancelPlayer\w+|CastSupport|CastStorm|CastSignalStorm|CastWarhead|CastChrono|CastField|LoadPlayerTransport|UnloadPlayerTransport|Surrender|ExecuteSuperCommand)\s*\(", source):
        errors.append(f"{path.relative_to(root)}: player mutations must use IBattleCommands")
    if re.search(r"^\s*(?:private|public|internal) (?:async )?\S+ Audit\w+\([^;]*?\)\s*\{", path.read_text(encoding="utf-8"), re.M):
        errors.append(f"{path.relative_to(root)}: audit implementation belongs to Diagnostics")

for relative in ("Application/AI/AgentSession.cs", "Application/AI/ParticipantModelRuntime.cs", "Replay/ReplayRunner.cs", "Presentation/Runtime/ModelDecisionView.cs"):
    path = root / "Scripts" / relative
    if re.search(r"\b(?:sim|s|World)\.(?:Order|Apply|ApplyStrategy|Build|Enqueue|SetPlayer\w+|CancelPlayer\w+|SellPlayerBuilding|CastSupport|CastStorm|CastSignalStorm|CastWarhead|CastChrono|CastField|GuardPlayerUnit|ScatterOrder|LoadPlayerTransport|UnloadPlayerTransport|ReturnToAutonomy|Surrender|ExecuteSuperCommand)\s*\(", path.read_text(encoding="utf-8")):
        errors.append(f"{path.relative_to(root)}: external decisions must use IBattleCommands")

for relative in ("Training/Tutorial.cs", "Training/NavalTraining.cs", "Battle/World/SiegeView.cs"):
    path = root / "Scripts/Presentation" / relative
    if re.search(r"\bnew Simulation\s*\(|\bsim\.(?:Spawn|Order)\s*\(|\bsim\.(?:Finished|Winner|EndReason|ComputerEnabled)\s*=(?!=)", path.read_text(encoding="utf-8")):
        errors.append(f"{path.relative_to(root)}: training world construction and progression belong to Application/Training")

for folder in ("Core", "Simulation"):
    for path in (root / "Scripts" / folder).rglob("*.cs"):
        if re.search(r"\b(?:OllamaBrain|HttpClient|HttpListener|File|Directory)\s*[.(]", path.read_text(encoding="utf-8")):
            errors.append(f"{path.relative_to(root)}: domain rules must not depend on model transport or filesystem operations")

if errors:
    print("\n".join(errors), file=sys.stderr)
    raise SystemExit(1)
print("ARCHITECTURE_OK: Main placement, UI localization boundary, snapshot field types, application view independence, diagnostic placement and migrated player command entry points")
