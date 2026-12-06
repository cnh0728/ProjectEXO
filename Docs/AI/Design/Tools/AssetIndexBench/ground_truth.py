"""기준선 질문 Q1~Q7의 정답과 대상 파일 크기를 계산한다. 읽기 전용.
실행: python -I Docs/AI/Design/Tools/AssetIndexBench/ground_truth.py  (프로젝트 루트에서)
"""
import json, re, sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[5]
GUID = re.compile(r"guid: ([0-9a-f]{32})")
BUILTIN = {"0000000000000000e000000000000000", "0000000000000000f000000000000000"}

PREFAB_BOSS = "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab"
PREFAB_INV = "Assets/Prefabs/UI/PF_InventoryCanvas.prefab"
DA_BOSS = "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset"
DA_MOB = "Assets/Data/Combat/DA_Enemy_Mob01.asset"
SCENE_GAME = "Assets/Scenes/LV_Game_Gyeongbokgung.unity"
SCENE_ART = "Assets/Scenes/LV_ART_Gyeongbokgung.unity"
BOSS_ARENA = "Assets/Scripts/Gameplay/Enemy/BossArena.cs"
TEXT_EXT = {".prefab", ".unity", ".asset", ".mat", ".controller", ".anim", ".overrideController", ".playable"}


def text(rel):
    return (ROOT / rel).read_text(encoding="utf-8", errors="replace")


def meta_index():
    index = {}
    for base in ("Assets", "Packages", "Library/PackageCache"):
        for meta in (ROOT / base).rglob("*.meta"):
            try:
                m = GUID.search(meta.read_text(encoding="utf-8", errors="replace"))
            except OSError:
                continue
            if m:
                index[m.group(1)] = meta.relative_to(ROOT).as_posix()[:-5]
    return index


def external_guids(rel):
    return sorted(set(GUID.findall(text(rel))) - BUILTIN)


def top_fields(rel):
    fields, key, child = {}, None, None
    for line in text(rel).split("  Values:\n", 1)[1].splitlines():
        m = re.match(r"    (\w+):\s?(.*)$", line)
        if m:
            key, value, child = m.group(1), m.group(2), None
            fields[key] = value if value else 0
        elif key and isinstance(fields[key], int):
            if child is None:
                child = r"    - " if line.startswith("    - ") else r"      \w+:"
            if re.match(child, line):
                fields[key] += 1
    return fields


def main():
    index = meta_index()
    out = {"files": {}, "answers": {}}
    for rel in (PREFAB_BOSS, PREFAB_INV, DA_BOSS, DA_MOB, SCENE_GAME, SCENE_ART):
        t = text(rel)
        out["files"][rel] = {"chars": len(t), "lines": t.count("\n")}

    g = external_guids(PREFAB_BOSS)
    out["answers"]["Q1"] = {
        "unique_guids": len(g),
        "resolved": sorted(index[x] for x in g if x in index),
        "unresolved": [x for x in g if x not in index],
    }

    g = external_guids(PREFAB_INV)
    out["answers"]["Q2"] = {"unique_guids": len(g), "broken": [x for x in g if x not in index]}

    da_guid = GUID.search(text(DA_BOSS + ".meta")).group(1)
    refs = []
    for p in (ROOT / "Assets").rglob("*"):
        if p.suffix in TEXT_EXT and p.is_file() and da_guid in p.read_text(encoding="utf-8", errors="replace"):
            refs.append(p.relative_to(ROOT).as_posix())
    out["answers"]["Q3"] = sorted(refs)

    arena_guid = GUID.search(text(BOSS_ARENA + ".meta")).group(1)
    blocks = re.split(r"^--- !u!", text(SCENE_GAME), flags=re.M)
    names = {}
    for b in blocks:
        head = re.match(r"1 &(\d+)", b)
        name = re.search(r"^  m_Name: (.*)$", b, re.M)
        if head and name:
            names[head.group(1)] = name.group(1)
    for b in blocks:
        if arena_guid in b:
            go = re.search(r"m_GameObject: \{fileID: (\d+)\}", b).group(1)
            out["answers"]["Q4"] = {"gameobject": names.get(go), "block": b.splitlines()}

    mob, boss = top_fields(DA_MOB), top_fields(DA_BOSS)
    common = [k for k in mob if k in boss and not k.startswith("m_")]
    out["answers"]["Q5"] = {
        "common": len(common),
        "different": {k: [mob[k], boss[k]] for k in common if mob[k] != boss[k]},
    }

    roots = re.search(r"m_Roots:\n((?:  - .*\n)+)", text(SCENE_GAME))
    out["answers"]["Q6"] = {"root_count": roots.group(1).count("\n") if roots else None}

    mats = sorted({index[x] for x in external_guids(SCENE_ART) if index.get(x, "").endswith(".mat")})
    out["answers"]["Q7"] = {"count": len(mats), "materials": mats}

    json.dump(out, sys.stdout, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
