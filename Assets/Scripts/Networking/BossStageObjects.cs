using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 씬 소품(닫힌 문·왕의 자세 등)을 보스 전투 단계에 맞춰 켜고 끈다. 상태 값은 동기화되므로 각 피어가 스스로 맞춘다.
    // 재도전(전투 전 대기로 복귀)도 상태만 따라가면 되돌아간다.
    public sealed class BossStageObjects : MonoBehaviour
    {
        [Serializable]
        private struct FStageObject
        {
            public GameObject Target;
            public bool bBeforeFight;
            public bool bFighting;
            public bool bDefeated;
        }

        [Tooltip("이 보스의 상태를 따른다.")]
        [SerializeField] private NetworkEnemy Boss;
        [Tooltip("각 소품이 켜져 있을 단계. 체크하지 않은 단계에서는 꺼진다.")]
        [SerializeField] private FStageObject[] Objects = Array.Empty<FStageObject>();

        private bool bApplied;
        private EBossStage Applied;

        private void Update()
        {
            EBossStage Stage = Boss != null && Boss.IsSpawned ? BossStageRules.GetStage(Boss.State) : EBossStage.BeforeFight;
            if (bApplied && Stage == Applied)
            {
                return;
            }

            bApplied = true;
            Applied = Stage;
            for (int I = 0; I < Objects.Length; I++)
            {
                GameObject Target = Objects[I].Target;
                if (Target == null) continue;
                bool bOn = Stage == EBossStage.BeforeFight ? Objects[I].bBeforeFight : Stage == EBossStage.Fighting ? Objects[I].bFighting : Objects[I].bDefeated;
                if (Target.activeSelf != bOn) Target.SetActive(bOn);
            }
        }
    }
}
