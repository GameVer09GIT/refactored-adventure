# -*- coding: utf-8 -*-
"""Xuất nguồn dữ liệu kịch bản v11 ra JSON cho Unity, rồi đọc lại để chắc không mất gì."""
import json, sys
import kb11_data as D

FIELDS = ["SINH", "KHAC", "ZONES", "SAFE_ZONES", "DAY_REACHABLE", "CHILDREN", "ITEMS", "PLAN", "PLAN_DAY_ZONES", "DAYS", "RULES",
          "MODES", "COOP", "COOP_PHASE", "AI_FEATURES", "SHIP_API_KEYS", "PLATFORMS", "TIERS", "MIN_SPEC", "REC_SPEC", "PACKAGING",
          "SPARE_NIGHT", "DAY_TIMELINE", "DIFFICULTY", "INTRO", "PEAKE_DIARY", "KID_LINES", "KID_STAGE_NAMES", "DEMON_LINES", "CALENDAR", "SYSTEM_TEXTS", "ASSETS", "AUDIO", "UI_SCREENS", "SYSTEMS", "SAVE_FIELDS", "ACHIEVEMENTS", "ACCESSIBILITY", "CONTENT_POLICY", "MILESTONES", "PICKUP_LINES", "AI_IN_STORY", "TEST_MATRIX", "ROUNDS", "META", "NEVER_CARRIED", "ENDING_TOKEN", "JULIAN_TAPES", "JULIAN_FREED_WHEN", "MOTIF", "NEW_MASTER_NEXT", "VERTICAL_SLICE", "MONSTERS", "PEAKE_LINES", "PEAKE_FREED_WHEN"]
CLUE_KEYS = ["where", "zone", "star", "night_only", "reveals", "coop_reader"]


def norm(x):
    if isinstance(x, set):
        return sorted(norm(v) for v in x)
    if isinstance(x, tuple):
        return [norm(v) for v in x]
    if isinstance(x, list):
        return [norm(v) for v in x]
    if isinstance(x, dict):
        return {str(k): norm(v) for k, v in x.items()}
    return x


def build():
    out = {"schema": "blackwood-story/11", "source": "Tools/Story/kb11_data.py"}
    for f in FIELDS:
        out[f] = norm(getattr(D, f))
    # manh mối: đổi tuple thành object có tên trường cho dễ đọc trong Unity
    for c in out["CHILDREN"]:
        c["clues"] = [dict(zip(CLUE_KEYS, cl)) for cl in c["clues"]]
    return out


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    path = sys.argv[1]
    data = build()
    with open(path, "w", encoding="utf-8") as fh:
        json.dump(data, fh, ensure_ascii=False, indent=2)
    with open(path, encoding="utf-8") as fh:
        back = json.load(fh)
    ok = back == json.loads(json.dumps(data, ensure_ascii=False))
    print("đã ghi", path, "| đọc lại khớp:", ok, "| số em:", len(back["CHILDREN"]), "| số manh mối:", sum(len(c["clues"]) for c in back["CHILDREN"]))
    sys.exit(0 if ok else 1)
