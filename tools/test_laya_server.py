#!/usr/bin/env python3
# test_laya_server.py — 验证 Laya 桥接的协议压缩与候选选择。
# 学习与使用：先读 LayaBridgeTests；不加载模型权重的契约测试。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""No-weight contract checks for the optional Laya MLX bridge."""
import sys
from pathlib import Path
import unittest

sys.path.insert(0, str(Path(__file__).parent))
from laya_server import compact_questions, compact_state


class LayaBridgeTests(unittest.TestCase):
    def test_rule_baseline_exposes_only_bounded_strategy(self):
        state = compact_state({"ruleBaseline": True, "own": [], "visible": [
            {"kind": "Tank", "hostile": True}], "economy": {}})
        questions = compact_questions({"strategy": {"type": "choice", "criteria": {
            "strategy_wait": "Keep rules",
            "strategy_armor": "Counter vehicles", "strategy_siege": "Attack buildings"}}}, state)
        self.assertTrue(state["ruleBaseline"])
        self.assertEqual(set(questions["strategy"]["criteria"]),
                         {"strategy_wait", "strategy_armor", "strategy_siege"})
        self.assertIn("45 game seconds", questions["strategy"]["instructions"])

    def test_required_factory_is_offered_without_wait(self):
        state = compact_state({"credits": 5000, "own": [], "visible": [],
                               "economy": {"nextOpeningStep": "Build a vehicle factory to field armor"}})
        question = compact_questions({"economy": {"type": "choice", "criteria": {
            "economy_wait": "Wait", "build_Factory": "Build factory",
            "build_Factory_1": "Alternate factory site", "build_Refinery": "Duplicate refinery"}}}, state)
        self.assertEqual(set(question["economy"]["criteria"]), {"build_Factory", "build_Factory_1"})

    def test_armored_production_and_no_routine_liquidation(self):
        state = compact_state({"credits": 2000, "visible": [], "economy": {
            "nextOpeningStep": "Produce a mixed army", "idleProducers": [{"kind": "Factory"}]},
            "own": [{"kind": "Factory", "queue": []}, {"kind": "Refinery", "queue": []},
                    {"kind": "Harvester"}, {"kind": "Harvester"}]})
        questions = compact_questions({
            "economy": {"type": "choice", "criteria": {
                "economy_wait": "Wait", "sell_12": "Sell factory", "build_Factory": "Duplicate factory"}},
            "production": {"type": "choice", "criteria": {
                "production_wait": "Wait", "train_Tank": "Train tank",
                "train_Harvester": "Train another miner", "cancel_queue_12": "Cancel unit"}}}, state)
        self.assertEqual(set(questions["economy"]["criteria"]), {"economy_wait"})
        self.assertEqual(set(questions["production"]["criteria"]), {"train_Tank"})

    def test_model_sees_only_visible_enemy_summary(self):
        state = compact_state({"own": [], "visible": [{"kind": "Tank"}],
                               "economy": {}, "map": {}})
        self.assertEqual(state["visibleEnemies"], {"Tank": 1})
        self.assertNotIn("hidden", state)

    def test_assault_starts_once_and_reinforcements_are_batched(self):
        options = {"tactics_wait": "Keep orders", "rally": "Regroup",
                   "advance": "Attack-move", "attack_42": "Attack target"}
        own = [{"kind": "Infantry", "hp": 100, "x": 7, "y": 5} for _ in range(11)]
        own += [{"kind": "Tank", "hp": 100, "x": 8, "y": 5} for _ in range(3)]
        raw = {"own": own, "visible": [], "economy": {}, "time": 120,
               "map": {"ownStart": {"x": 5, "y": 5}, "enemyStart": {"x": 45, "y": 5}}}
        state = compact_state(raw)
        self.assertEqual(state["combat"]["ground"], 14)
        self.assertEqual(state["combat"]["distanceToEnemyBase"], 37.8)
        for unit in own:
            unit["mission"] = "rally"
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"tactics_wait"})
        raw["time"] = 150
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"advance"})
        for unit in own:
            unit["mission"] = "advance"
        state = compact_state(raw)
        self.assertEqual(set(compact_questions(
            {"tactics": {"type": "choice", "criteria": options}}, state)["tactics"]["criteria"]),
                         {"tactics_wait"})
        own += [{"kind": "Infantry", "hp": 100, "x": 6, "y": 5} for _ in range(6)]
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"advance"})

    def test_visible_base_threat_takes_priority_without_redirecting_committed_army(self):
        own = [{"kind": "Infantry", "hp": 100, "x": 6, "y": 5} for _ in range(6)]
        raw = {"own": own, "visible": [{"id": 42, "kind": "Tank", "x": 8, "y": 5,
                                       "hostile": True}], "economy": {},
               "map": {"ownStart": {"x": 5, "y": 5}, "enemyStart": {"x": 45, "y": 5}}}
        options = {"tactics_wait": "Keep orders", "rally": "Regroup",
                   "advance": "Attack-move", "attack_42": "Attack invader"}
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"attack_42"})
        for unit in own:
            unit["mission"] = "attack_42"
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"tactics_wait"})
        for unit in own:
            unit["mission"] = "advance"
        state = compact_state(raw)
        self.assertEqual(set(compact_questions(
            {"tactics": {"type": "choice", "criteria": options}}, state)["tactics"]["criteria"]),
                         {"tactics_wait"})

    def test_assembly_order_is_not_reissued_while_force_grows(self):
        own = [{"kind": "Infantry", "hp": 100, "x": 6, "y": 5} for _ in range(6)]
        raw = {"own": own, "visible": [], "economy": {}, "map": {}}
        options = {"tactics_wait": "Keep orders", "rally": "Regroup",
                   "advance": "Attack-move", "guard": "Guard"}
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"rally"})
        for unit in own:
            unit["mission"] = "rally"
        state = compact_state(raw)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"tactics_wait"})

    def test_base_threat_survives_large_candidate_list(self):
        raw = {"own": [{"kind": "Infantry", "hp": 100} for _ in range(3)],
               "visible": [{"id": i, "kind": "Infantry", "x": 40, "y": 5,
                            "hostile": True} for i in range(10)] +
                          [{"id": 99, "kind": "Tank", "x": 6, "y": 5,
                            "hostile": True}],
               "economy": {}, "map": {"ownStart": {"x": 5, "y": 5}}}
        options = {"tactics_wait": "Keep orders", "advance": "Attack-move", "rally": "Regroup"}
        options.update({"attack_" + str(i): "Attack distant enemy" for i in range(10)})
        options["attack_99"] = "Attack base invader"
        state = compact_state(raw)
        self.assertEqual(state["combat"]["visibleEnemyPositions"][0]["id"], 99)
        self.assertEqual(set(compact_questions({"tactics": {"type": "choice", "criteria": options}}, state)
                             ["tactics"]["criteria"]), {"attack_99"})

    def test_economy_funds_expansion_power_and_home_defense(self):
        own = [{"kind": kind, "construction": 0} for kind in
               ("Base", "PowerPlant", "Refinery", "Barracks", "Factory")]
        own += [{"kind": "Harvester"} for _ in range(2)]
        raw = {"time": 95, "credits": 2200, "powerSupply": 100, "powerDemand": 80,
               "own": own, "visible": [], "economy": {"nextOpeningStep": "Produce a mixed army"},
               "map": {}}
        options = {"economy_wait": "Wait", "build_Refinery": "Build refinery",
                   "build_PowerPlant": "Build power", "build_Turret": "Build turret"}
        def chosen():
            return set(compact_questions({"economy": {"type": "choice", "criteria": options}},
                                         compact_state(raw))["economy"]["criteria"])
        self.assertEqual(chosen(), {"build_Refinery"})
        own.append({"kind": "Refinery", "construction": 0})
        raw["powerDemand"] = 105
        self.assertEqual(chosen(), {"build_PowerPlant"})
        own.append({"kind": "PowerPlant", "construction": 0})
        raw["powerSupply"] = 180
        self.assertEqual(chosen(), {"build_Turret"})

    def test_factory_adds_repair_and_siege_instead_of_only_tanks(self):
        own = [{"kind": "Factory", "queue": []}, {"kind": "Refinery", "queue": []},
               {"kind": "Harvester"}, {"kind": "Harvester"}]
        own += [{"kind": "Tank"} for _ in range(2)]
        raw = {"own": own, "visible": [], "economy": {}}
        options = {"production_wait": "Wait", "train_Tank": "Tank",
                   "train_Medic": "Medic", "train_Artillery": "Artillery"}
        def chosen():
            return set(compact_questions({"production": {"type": "choice", "criteria": options}},
                                         compact_state(raw))["production"]["criteria"])
        self.assertEqual(chosen(), {"train_Medic"})
        own.append({"kind": "Medic"})
        own += [{"kind": "Tank"} for _ in range(2)]
        self.assertEqual(chosen(), {"train_Artillery"})

    def test_producers_keep_safe_default_rally(self):
        state = compact_state({"own": [{"kind": "Factory", "construction": 0}],
                               "visible": [], "economy": {"nextOpeningStep": "Produce a mixed army"},
                               "time": 40, "credits": 500, "powerSupply": 100, "powerDemand": 40})
        options = {"economy_wait": "Wait", "rally_12": "Send all factory recruits to relay",
                   "rally_ore_9": "Choose mining field"}
        self.assertEqual(set(compact_questions({"economy": {"type": "choice", "criteria": options}},
                                               state)["economy"]["criteria"]),
                         {"economy_wait", "rally_ore_9"})


if __name__ == "__main__":
    unittest.main()
