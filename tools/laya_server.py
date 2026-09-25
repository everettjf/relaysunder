#!/usr/bin/env python3
# laya_server.py — 提供本地 Laya MLX 到 Jev 协议的桥接。
# 学习与使用：先读 compact_state、select_options 和 make_handler；依赖及启动步骤见 docs/LAYA_LOCAL.md。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Local, loopback-only Jev-compatible bridge for the Laya MLX decision model.

Install laya-mlx in a Python 3.11+ virtual environment, cache a checkpoint once,
then run this process before selecting Laya in the game's AI opponent dialog.
"""
import argparse
from collections import Counter
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import math
import time


DEFAULT_MODEL = "aac6fef/laya-typed-decisions-mlx"
DEFAULT_REVISION = "f9e501c2080cc57c13d6887820329758f5351125"
MODEL = DEFAULT_MODEL
MAX_BODY = 256 * 1024
BUILDINGS = {"Base", "PowerPlant", "Refinery", "Barracks", "Factory", "DroneBay",
             "Shipyard", "Turret", "Aegis", "Sentinel", "PhotonArray", "StormConduit",
             "FieldEmitter", "SignalSpire"}
GROUND_COMBAT = {"Infantry", "Rocket", "Tank", "Artillery", "Atlas", "Marauder", "PrismTank"}
ARMOR = {"Tank", "Artillery", "Atlas", "Marauder", "PrismTank"}


def distance(a, b):
    return round(math.hypot(a.get("x", 0) - b.get("x", 0),
                            a.get("y", 0) - b.get("y", 0)), 1)


def combat_state(raw):
    """Small spatial and mission summary; only hostile, currently visible enemies count."""
    own = raw.get("own", [])
    battle = raw.get("map", {})
    home, enemy_home = battle.get("ownStart", {}), battle.get("enemyStart", {})
    ground = [u for u in own if u.get("kind") in GROUND_COMBAT
              and u.get("construction", 0) <= 0 and u.get("hp", 1) > 0]
    armor = [u for u in ground if u.get("kind") in ARMOR]
    committed = [u for u in ground if str(u.get("mission") or "").startswith("advance")]
    rallied = [u for u in ground if u.get("mission") == "rally"]
    reserves = [u for u in ground if not str(u.get("mission") or "").startswith("advance")]
    hostile = [u for u in raw.get("visible", []) if u.get("hostile", True)]
    near_home = [u for u in hostile if home and distance(u, home) <= 8]
    threatened_ids = {str(u.get("id")) for u in near_home}
    defending = [u for u in ground if str(u.get("mission") or "").startswith("attack_")
                 and str(u["mission"])[7:] in threatened_ids]
    center = {"x": round(sum(u.get("x", 0) for u in ground) / len(ground), 1),
              "y": round(sum(u.get("y", 0) for u in ground) / len(ground), 1)} if ground else None
    return {"ground": len(ground), "armor": len(armor),
            "reserveArmor": sum(u.get("kind") in ARMOR for u in reserves), "committed": len(committed),
            "defending": len(defending),
            "rallied": len(rallied), "reserves": len(reserves),
            "center": center,
            "distanceToEnemyBase": distance(center, enemy_home) if center and enemy_home else None,
            "enemiesNearBase": len(near_home),
            "closestVisibleEnemy": min(({"kind": u.get("kind"), "distance": distance(u, center)}
                                        for u in hostile), key=lambda e: e["distance"], default=None)
                                   if center else None,
            "visibleEnemyPositions": [{"id": u.get("id"), "kind": u.get("kind"),
                                       "nearBase": u in near_home,
                                       "x": round(u.get("x", 0)), "y": round(u.get("y", 0))}
                                      for u in sorted(hostile, key=lambda u: (
                                          u not in near_home, distance(u, center or home)))[:6]]}


def tactical_phase(combat, game_time=0):
    """Commit a real army once, then let the existing order run and batch reinforcements."""
    ground, armor = combat["ground"], combat["armor"]
    if combat["committed"]:
        return "reinforce" if combat["reserves"] >= 6 or (
            combat["reserves"] >= 4 and combat["reserveArmor"] >= 2) else "committed"
    if game_time >= 150 and ground >= 14 and (armor >= 3 or ground >= 18):
        return "assault"
    if ground >= 6 and combat["rallied"] < 4:
        return "assemble"
    return "build_force"


def compact_state(raw):
    """Keep the strategic facts while staying within Laya's short context window."""
    if not isinstance(raw, dict):
        return raw
    own = raw.get("own", [])
    visible = raw.get("visible", [])
    buildings = [u for u in own if u.get("kind") in BUILDINGS]
    building_counts = Counter(u.get("kind") for u in buildings)
    queued = Counter(kind for u in buildings for kind in u.get("queue", []))
    army_counts = Counter(u.get("kind") for u in own if u not in buildings)
    return {
        "time": round(raw.get("time", 0)), "faction": raw.get("faction"),
        "opponentFaction": raw.get("opponentFaction"),
        "ruleBaseline": raw.get("ruleBaseline", False),
        "battlefield": raw.get("map", {}).get("name"),
        "adviceStatus": raw.get("adviceStatus"),
        "credits": raw.get("credits"), "powerSupply": raw.get("powerSupply"),
        "powerDemand": raw.get("powerDemand"), "population": raw.get("population"),
        "populationCap": raw.get("populationCap"),
        "nextOpeningStep": raw.get("economy", {}).get("nextOpeningStep"),
        "idleProducers": raw.get("economy", {}).get("idleProducers", []),
        "buildingCounts": dict(building_counts), "queuedUnits": dict(queued),
        "ownBuildings": [{"kind": u.get("kind"), "ready": u.get("construction", 0) <= 0,
                          "queue": u.get("queue", [])[:2]}
                         for u in buildings[:12]],
        "ownArmy": dict(army_counts),
        "visibleEnemies": dict(Counter(u.get("kind") for u in visible)),
        "visibleEnemyBuildings": [u.get("kind") for u in visible if u.get("kind") in
                                  {"Base", "Refinery", "Factory", "Barracks", "Turret"}][:8],
        "combat": combat_state(raw),
        "recentActions": [{"action": a.get("Action"), "applied": a.get("Applied")}
                          for a in raw.get("recentActions", [])[-2:]],
        "relayOwner": raw.get("map", {}).get("relay", {}).get("owner"),
    }


def select_options(options, channel, state, limit=12):
    """Keep legal choices from the game; reduce duplicate sites and option overflow."""
    if len(options) <= limit:
        return options
    chosen = {}
    for key, label in options.items():
        if key.endswith("_wait"):
            chosen[key] = label
    if channel == "economy":
        step = str(state.get("nextOpeningStep", "")).lower()
        priority = ["Refinery", "PowerPlant", "Barracks", "Factory", "Turret"]
        priority = sorted(priority, key=lambda kind: (kind.lower() not in step, priority.index(kind)))
        for kind in priority:
            key = "build_" + kind
            if key in options:
                chosen[key] = options[key]
        for key, label in options.items():
            if key.startswith("cancel_build_"):
                chosen[key] = label
    if channel == "production":
        for kind in ("Harvester", "Tank", "Infantry", "Rocket", "Artillery"):
            key = "train_" + kind
            if key in options:
                chosen[key] = options[key]
    if channel == "tactics":
        # Preserve the strategic movement choices and a few real targets even
        # when many support powers and unit-specific choices overflow the cap.
        for enemy in state.get("combat", {}).get("visibleEnemyPositions", []):
            key = "attack_" + str(enemy["id"])
            if enemy["nearBase"] and key in options and len(chosen) < limit:
                chosen[key] = options[key]
        for key in ("advance", "advance_air", "advance_sea", "rally", "capture"):
            if key in options and len(chosen) < limit:
                chosen[key] = options[key]
        for key in options:
            if key.startswith("attack_") and len(chosen) < limit:
                chosen[key] = options[key]
    for key, label in options.items():
        if len(chosen) >= limit:
            break
        if key.startswith("build_") and key.rsplit("_", 1)[-1].isdigit():
            continue
        chosen.setdefault(key, label)
    return chosen


def compact_questions(raw, state):
    questions = {}
    for channel, question in raw.items():
        if question.get("type") != "choice":
            continue
        options = question.get("criteria", {})
        if not isinstance(options, dict) or len(options) < 2:
            continue
        selected = select_options(options, channel, state)
        step = str(state.get("nextOpeningStep") or "")
        buildings = state.get("buildingCounts", {})
        army = state.get("ownArmy", {})
        queued = state.get("queuedUnits", {})
        if channel == "economy":
            # Prevent the zero-shot model from selling and rebuilding its core
            # or spending an early army budget on unlimited duplicate buildings.
            selected = {key: label for key, label in selected.items()
                        if not key.startswith("sell_")
                        and (not key.startswith("rally_") or key.startswith("rally_ore_"))
                        and (not key.startswith("build_Refinery") or buildings.get("Refinery", 0) < 2)
                        and (not key.startswith("build_Factory") or buildings.get("Factory", 0) < 1)
                        and (not key.startswith("build_Barracks") or buildings.get("Barracks", 0) < 1)
                        and (not key.startswith("build_PowerPlant") or buildings.get("PowerPlant", 0) < 2
                             or state.get("powerSupply", 0) < state.get("powerDemand", 0))
                        and (not key.startswith(("build_DroneBay", "build_Shipyard"))
                             or (sum(army.values()) - army.get("Harvester", 0) >= 15
                                 and state.get("credits", 0) >= 1500))
                        and (not key.startswith(("build_Turret", "build_Aegis", "build_Sentinel"))
                             or (state.get("time", 0) >= 90
                                 and state.get("credits", 0) >= 650
                                 and sum(buildings.get(kind, 0) for kind in
                                         ("Turret", "Aegis", "Sentinel")) < 2))}
        if channel == "production":
            max_miners = min(4, max(2, buildings.get("Refinery", 0) * 2))
            selected = {key: label for key, label in selected.items()
                        if not key.startswith("cancel_queue_")
                        and (key != "train_Harvester" or
                             army.get("Harvester", 0) + queued.get("Harvester", 0) < max_miners)}
            total = lambda kind: army.get(kind, 0) + queued.get(kind, 0)
            if "train_Harvester" in selected and total("Harvester") < 2:
                selected = {"train_Harvester": selected["train_Harvester"]}
            elif "train_Tank" in selected and total("Tank") < 2:
                selected = {"train_Tank": selected["train_Tank"]}
            elif "train_Medic" in selected and total("Tank") >= 2 and total("Medic") < 1:
                selected = {"train_Medic": selected["train_Medic"]}
            elif "train_Artillery" in selected and total("Tank") >= 4 and total("Artillery") < 1:
                selected = {"train_Artillery": selected["train_Artillery"]}
        if channel == "tactics":
            # Repeated scatter/retreat orders caused extensive movement churn.
            selected = {key: label for key, label in selected.items()
                        if not key.startswith(("scatter", "withdraw", "stop"))}
            combat = state.get("combat", {})
            phase = tactical_phase(combat, state.get("time", 0))
            threats = ["attack_" + str(enemy["id"]) for enemy in combat.get("visibleEnemyPositions", [])
                       if enemy["nearBase"] and "attack_" + str(enemy["id"]) in selected]
            if combat["defending"]:
                selected = {key: label for key, label in selected.items()
                            if key == "tactics_wait" or key.startswith((
                                "service_", "heal_", "support_", "storm_", "warhead_",
                                "signal-storm_", "field_", "chrono_"))}
            elif threats and combat["committed"] == 0 and combat["ground"] >= 3:
                selected = {threats[0]: selected[threats[0]]}
            elif phase in ("assault", "reinforce") and "advance" in selected:
                selected = {"advance": selected["advance"]}
            elif phase == "assemble" and "rally" in selected:
                selected = {"rally": selected["rally"]}
            else:
                # Once a formation has a mission, the zero-shot model tends to
                # alternate rally/advance/guard/target each call. Preserve the
                # order until a new force threshold or a real local threat.
                selected = {key: label for key, label in selected.items()
                            if key == "tactics_wait" or key.startswith((
                                "service_", "heal_", "support_", "storm_", "warhead_",
                                "signal-storm_", "field_", "chrono_"))}
        # The base checkpoint repeatedly chose to wait with thousands of credits
        # while barracks was missing. Keep the game's legal sites, but require
        # the next foundation when there is no unfinished copy to wait for.
        if channel == "economy" and step.startswith("Build "):
            for kind in ("Refinery", "PowerPlant", "Barracks", "Factory"):
                if kind.lower().replace("powerplant", "power plant") not in step.lower():
                    continue
                sites = {key: label for key, label in selected.items()
                         if key == "build_" + kind or key.startswith("build_" + kind + "_")}
                if sites:
                    selected = dict(list(sites.items())[:3])
                break
        elif channel == "economy" and buildings.get("Factory", 0):
            credits = state.get("credits", 0)
            time_now = state.get("time", 0)
            miners = army.get("Harvester", 0) + queued.get("Harvester", 0)
            priority = None
            if ("build_PowerPlant" in selected and credits >= 400 and
                    state.get("powerSupply", 0) < state.get("powerDemand", 0) + 20):
                priority = "build_PowerPlant"
            elif ("build_Refinery" in selected and buildings.get("Refinery", 0) < 2 and
                  miners >= 2 and time_now >= 60 and credits >= 1000):
                priority = "build_Refinery"
            elif ("build_Turret" in selected and time_now >= 90 and miners >= 2 and
                  buildings.get("Turret", 0) < 2 and credits >= 650):
                priority = "build_Turret"
            if priority:
                selected = {priority: selected[priority]}
        if channel == "production" and state.get("idleProducers"):
            trains = {key: label for key, label in selected.items() if key.startswith("train_")}
            if trains:
                selected = trains
        instructions = ("Choose the best legal RTS action. Finish the current core building before "
                        "starting another. Restore mining, power, barracks, factory, then "
                        "produce units continuously. Wait only when current orders are useful "
                        "or no better affordable action exists. Never cancel construction "
                        "except to recover mining income. Immediate priority: " + step[:100])
        if channel == "tactics":
            instructions = ("Choose one legal combat order. Combat phase: " + tactical_phase(state.get("combat", {}), state.get("time", 0)) +
                            ". Preserve an ongoing attack-move; do not repeatedly rally, stop or redirect units. "
                            "Attack visible enemies threatening the base; otherwise build a mixed force, "
                            "assemble once, and advance toward the enemy base with sufficient troops.")
        if channel == "strategy":
            instructions = ("Choose a production plan for the next 45 game seconds. The game rules already manage "
                            "construction, mining, defense, recruitment and attacks. Wait keeps ordinary balanced "
                            "rules. The candidate label includes same-map, same-faction rules-control results; "
                            "prefer a plan that won when balanced lost. Do not invent hidden enemy units. "
                            "Choose only a listed legal plan.")
        questions[channel] = {
            "type": "choice",
            "instructions": instructions,
            "criteria": {key: str(value)[:105] for key, value in selected.items()},
        }
    return questions


# 把模型与配置绑定到 HTTP 处理器；候选压缩只能筛选游戏提供的合法选项。
def make_handler(agent):
    class Handler(BaseHTTPRequestHandler):
        def do_GET(self):
            if self.path != "/health":
                self.send_error(404)
                return
            self.send_json({"ready": True, "model": MODEL})

        def do_POST(self):
            if self.path != "/v1/systemone":
                self.send_error(404)
                return
            try:
                length = int(self.headers.get("Content-Length", "0"))
                if not 0 < length <= MAX_BODY:
                    self.send_error(413)
                    return
                request = json.loads(self.rfile.read(length))
                state = compact_state(request["state"])
                questions = compact_questions(request["questions"], state)
                started = time.monotonic()
                result = agent.predict(state, questions)
                result["model"] = MODEL
                print(json.dumps({"latencyMs": round((time.monotonic() - started) * 1000),
                                  "tokens": result.get("usage", {}).get("input_tokens"),
                                  "choices": {k: v.get("choice") for k, v in
                                              result.get("answers", {}).items()}}), flush=True)
                self.send_json(result)
            except (KeyError, TypeError, ValueError, json.JSONDecodeError) as error:
                self.send_json({"error": str(error)}, 400)
            except Exception as error:
                print(f"Laya inference error: {type(error).__name__}: {error}", flush=True)
                self.send_json({"error": "Inference failed"}, 500)

        def send_json(self, data, code=200):
            body = json.dumps(data).encode()
            self.send_response(code)
            self.send_header("Content-Type", "application/json")
            self.send_header("Content-Length", str(len(body)))
            self.end_headers()
            self.wfile.write(body)

        def log_message(self, format, *args):
            pass

    return Handler


# 检查启动参数后加载模型并运行本地服务；权重和依赖准备见模块说明。
def main():
    global MODEL
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=18772)
    parser.add_argument("--model", default=DEFAULT_MODEL)
    parser.add_argument("--revision", default=None)
    args = parser.parse_args()
    if not 1024 <= args.port <= 65535:
        parser.error("Port must be 1024-65535")
    MODEL = args.model
    import laya_mlx
    revision = args.revision or (DEFAULT_REVISION if MODEL == DEFAULT_MODEL else None)
    agent = laya_mlx.load(MODEL, revision=revision)
    with ThreadingHTTPServer(("127.0.0.1", args.port), make_handler(agent)) as server:
        print(f"LAYA_READY http://127.0.0.1:{args.port} {MODEL}", flush=True)
        try:
            server.serve_forever()
        except KeyboardInterrupt:
            print("Laya local service stopped.", flush=True)


if __name__ == "__main__":
    main()
