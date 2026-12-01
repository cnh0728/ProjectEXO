using System;
using ProjectEXO.Combat.Core;
using ProjectEXO.Gameplay;
using UnityEngine;

namespace ProjectEXO.Networking
{
    // 씬 소품(닫힌 문·조명·왕의 자세 등)을 보스 전투 단계에 맞춰 켜고 끈다. 상태 값은 동기화되므로 각 피어가 스스로 맞춘다.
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
            [Tooltip("진입 컷씬 중 이 단계(0부터)가 시작되면 '전투 중' 값으로 바꾼다. -1 = 컷씬 동안은 '전투 전' 값.")]
            public int IntroFightStep;
        }

        [Tooltip("이 보스의 상태를 따른다.")]
        [SerializeField] private NetworkEnemy Boss;
        [Tooltip("각 소품이 켜져 있을 단계. 체크하지 않은 단계에서는 꺼진다.")]
        [SerializeField] private FStageObject[] Objects = Array.Empty<FStageObject>();

        private BossIntroPlayer Intro;
        private bool bApplied;
        private EBossStage Applied;
        private int AppliedIntroSteps;

        private void Awake()
        {
            if (Boss != null) Boss.TryGetComponent(out Intro);
        }

        private void Update()
        {
            bool bSpawned = Boss != null && Boss.IsSpawned;
            EBossStage Stage = bSpawned ? BossStageRules.GetStage(Boss.State) : EBossStage.BeforeFight;
            int IntroSteps = bSpawned && Boss.State == EEnemyState.Intro && Intro != null ? Intro.StartedStepCount : 0;
            if (bApplied && Stage == Applied && IntroSteps == AppliedIntroSteps)
            {
                return;
            }

            bApplied = true;
            Applied = Stage;
            AppliedIntroSteps = IntroSteps;
            for (int I = 0; I < Objects.Length; I++)
            {
                FStageObject Each = Objects[I];
                if (Each.Target == null) continue;
                bool bIntroSwitched = Each.IntroFightStep >= 0 && IntroSteps > Each.IntroFightStep;
                bool bOn = Stage == EBossStage.BeforeFight ? (bIntroSwitched ? Each.bFighting : Each.bBeforeFight)
                    : Stage == EBossStage.Fighting ? Each.bFighting : Each.bDefeated;
                if (Each.Target.activeSelf != bOn) Each.Target.SetActive(bOn);
            }
        }
    }
}
