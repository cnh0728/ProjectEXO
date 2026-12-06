"""에셋 인덱스 MCP 서버를 stdio로 직접 호출해 Q1~Q7의 응답 크기와 시간을 잰다. 읽기 전용.
실행: python -I Docs/AI/Design/Tools/AssetIndexBench/call_tools.py <서버 exe> [--print]  (프로젝트 루트에서)
"""
import json, subprocess, sys, time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[5]
CALLS = [
    ("Q1", "asset_refs", {"path": "Assets/Prefabs/PF_Enemy_MiniBoss01.prefab"}),
    ("Q2", "asset_refs", {"path": "Assets/Prefabs/UI/PF_InventoryCanvas.prefab"}),
    ("Q3", "asset_users", {"target": "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset"}),
    ("Q4", "find_component", {"path": "Assets/Scenes/LV_Game_Gyeongbokgung.unity", "type": "BossArena"}),
    ("Q5", "data_diff", {"a": "Assets/Data/Combat/DA_Enemy_Mob01.asset", "b": "Assets/Data/Combat/DA_Enemy_MiniBoss01.asset"}),
    ("Q6", "hierarchy", {"path": "Assets/Scenes/LV_Game_Gyeongbokgung.unity"}),
    ("Q7", "asset_refs", {"path": "Assets/Scenes/LV_ART_Gyeongbokgung.unity", "extension": ".mat"}),
]


class Server:
    def __init__(self, exe):
        self.process = subprocess.Popen(
            [exe, "--project", str(ROOT)],
            stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, encoding="utf-8")
        self.next_id = 0

    def send(self, message):
        self.process.stdin.write(json.dumps(message) + "\n")
        self.process.stdin.flush()

    def request(self, method, params):
        self.next_id += 1
        started = time.perf_counter()
        self.send({"jsonrpc": "2.0", "id": self.next_id, "method": method, "params": params})
        while True:
            line = self.process.stdout.readline()
            if not line:
                raise RuntimeError("서버가 응답 없이 종료됨")
            reply = json.loads(line)
            if reply.get("id") == self.next_id:
                return reply, line, (time.perf_counter() - started) * 1000


def main():
    started = time.perf_counter()
    server = Server(sys.argv[1])
    hello, _, _ = server.request("initialize", {"protocolVersion": "2025-06-18", "capabilities": {}, "clientInfo": {"name": "bench", "version": "1"}})
    server.send({"jsonrpc": "2.0", "method": "notifications/initialized"})
    startup = (time.perf_counter() - started) * 1000
    _, tools_line, _ = server.request("tools/list", {})
    rows, texts = [], {}
    for run in ("cold", "warm"):
        for question, tool, arguments in CALLS:
            reply, _, elapsed = server.request("tools/call", {"name": tool, "arguments": arguments})
            text = reply["result"]["content"][0]["text"]
            texts[question] = text
            if run == "cold":
                rows.append({"id": question, "tool": tool, "chars": len(text), "lines": text.count("\n") + 1, "cold_ms": round(elapsed)})
            else:
                next(r for r in rows if r["id"] == question)["warm_ms"] = round(elapsed, 1)
    server.process.stdin.close()
    server.process.wait(timeout=10)
    summary = {
        "startup_ms": round(startup),
        "instructions_chars": len(hello["result"].get("instructions") or ""),
        "tools_list_chars": len(tools_line),
        "calls": rows,
    }
    print(json.dumps(summary, ensure_ascii=False, indent=1))
    if "--print" in sys.argv:
        for question, text in texts.items():
            print(f"--- {question}\n{text}")


if __name__ == "__main__":
    main()
