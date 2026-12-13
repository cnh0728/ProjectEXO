# 미니보스 1 §5.46 전투곡·뼈 소리 (2026-12-13, DEC-213)
상위 색인: [미니보스 1 — 꽃자리 여령](../Enemy_MiniBoss01.md) · 구역 소리: [Zone_Audio.md](../Zone_Audio.md)

상태: implemented. EditMode PASS, Play 1인 PASS(2026-12-13: 컷씬→전투 전환에서 곡 이어짐, 컷씬 관절 꺾임 1.0 3회, 공격 준비 0.7, 처치 뒤 2.5초 페이드 아웃). M01·M02 소리 구분, 전멸, 2인, 청취 NOT RUN.

## 전투곡
`PF_FX_MB1_BattleMusic`(`BGM_MB1_Battle_01`, 반복, 볼륨 0.5, 페이드 인 1.5초·아웃 2.5초, 겹침 4초)을 `DA_EnemyFeedback_MiniBoss01` Sustains에 새 종류 `EEnemySustain.IntroAndEngaged`(= 9)로 연결했다. 등장 컷씬과 전투가 한 줄이라 넘어갈 때 끊기지 않고, 처치·전멸 때 꺼진다.

## 뼈 소리
`SFX_MB1_BoneCrack_1~3` 중 무작위, 음높이 0.95~1.05.

| 위치 | 볼륨 |
|---|---|
| 등장 컷씬 관절 꺾임(`IntroJointSnap`) | 1.0 |
| P01~P08 준비 | 0.7 |
| M01 물러나기 공격 칸 | 0.6 |
| M02 도약 준비 | 0.6 |

- 공격 소리의 최소 간격은 1초이고 큐 종류별로 잰다. 1초 안에 이어진 준비 동작은 소리가 한 번만 난다.
- `AudioVoices` 3 → 6.
- 준비 칸의 바닥 고리 연결은 비웠다(§5.38).
