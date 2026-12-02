using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossHitReactionConfig
    {
        [Tooltip("켜면 플레이어 공격에 맞을 때 들썩임(R04)·강공격 경직(R05)을 쓴다. 그로기·페이즈 전환·전투 전에는 반응하지 않는다.")]
        public bool bEnabled = false;
        [Tooltip("경직(R05)을 일으키는 플레이어 공격 종류. 패링 뒤 강화된 공격은 원래 누른 공격 종류로 본다.")]
        public EPlayerSkill[] HeavySkills = { EPlayerSkill.HeavyAttack };
        [Tooltip("아무 반응도 없는 플레이어 공격 종류. 나머지 공격은 들썩임(R04).")]
        public EPlayerSkill[] NoReactionSkills = { EPlayerSkill.Ranged };

        [Header("강공격 경직 (R05)")]
        [Tooltip("경직 시간(초). 이 동안 하던 행동이 끊기고 새 행동을 하지 않는다. 애니메이터 Hit 상태 길이(클립 + 빠져나오는 블렌드)와 같아야 한다.")]
        public float HeavyStaggerSeconds = 0.6f;
        [Tooltip("경직이 끝난 뒤 경직 저항 시간(초). 저항 중 강공격은 들썩임만.")]
        public float StaggerResistSeconds = 5f;
        [Tooltip("애니메이터 Hit 상태에 넣은 클립. 데이터·애니메이터 어긋남 검사용.")]
        public AnimationClip HeavyClip;
        [Tooltip("경직 시작부터 경과 시간(초) → 뒤로 밀린 진행도(0~1). 클립 루트 이동과 같게 만들어 발이 미끄러지지 않게 한다.")]
        public AnimationCurve PushCurve = new AnimationCurve();
        [Tooltip("경직 동안 보스 뒤쪽으로 밀리는 거리(m). 벽·기둥·구역 경계에서 멈춘다.")]
        public float PushDistance = 0f;

        [Header("피격 들썩임 (R04)")]
        [Tooltip("애니메이터 상체 레이어 HitLight 상태에 넣은 클립. 데이터·애니메이터 어긋남 검사용.")]
        public AnimationClip LightClip;

        [Header("물러나기 반응 (R06)")]
        [Tooltip("한 플레이어가 RetreatSkills 공격을 연속 이만큼 맞히면 하던 행동을 마친 뒤 물러난다(행동 번호는 Boss.Combo.RetreatIndex). 0 = 끔.")]
        public int RetreatHitCount = 0;
        [Tooltip("이 시간(초) 동안 그 플레이어가 RetreatSkills로 맞히지 않으면 수를 0으로 되돌린다.")]
        public float RetreatHitResetSeconds = 2f;
        [Tooltip("물러나기 수를 세는 공격 종류. 다른 공격을 맞히면 그 플레이어의 수가 0이 된다.")]
        public EPlayerSkill[] RetreatSkills = { EPlayerSkill.LightAttack };

        public bool IsHeavy(EPlayerSkill Skill) => Contains(HeavySkills, Skill);
        public bool IsRetreatSkill(EPlayerSkill Skill) => Contains(RetreatSkills, Skill);
        public bool IsIgnored(EPlayerSkill Skill) => Contains(NoReactionSkills, Skill);

        public float GetPushProgress(float Elapsed)
        {
            return PushCurve != null && PushCurve.length > 0 ? Mathf.Clamp01(PushCurve.Evaluate(Elapsed)) : 1f;
        }

        private static bool Contains(EPlayerSkill[] Skills, EPlayerSkill Skill)
        {
            if (Skills == null)
            {
                return false;
            }

            for (int I = 0; I < Skills.Length; I++)
            {
                if (Skills[I] == Skill)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
