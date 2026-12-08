using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 개발 확인용(LV_DEV_*): 보스 데이터의 공격을 실제 재생 경로(EnemyAttackPlayback·ActionSpeed)로 반복해 배속·준비동작을 눈으로 본다. 맞을 대상이 없어 피해는 없다.
    public sealed class EnemyAttackPreviewLoop : MonoBehaviour
    {
        [SerializeField] private EnemyCombatData Data;
        [Tooltip("처음 재생할 공격 번호(Attacks 배열 순서). bChainsToNext가 켜진 공격은 다음 번호로 이어서 재생한다.")]
        [SerializeField] private int AttackIndex;
        [SerializeField] private EnemyAttackPlayback Playback;
        [Tooltip("연결 공격이 모두 끝난 뒤 다시 시작할 때까지(초).")]
        [SerializeField] private float RestSeconds = 1.5f;

        private int Playing = -1;
        private float NextStartTime;

        private void Update()
        {
            if (Data == null || Playback == null)
            {
                return;
            }

            // shortcut: 미리보기라 매개변수 시각 대신 Time.time을 쓴다, 게임 코드로 옮길 일이 생기면 시각을 받는다
            float Now = Time.time;
            Playback.Tick(Now);
            if (Playback.bIsPlaying)
            {
                return;
            }

            FEnemyAttackDefinition[] Attacks = Data.Config.Attacks;
            if (Playing >= 0 && Attacks[Playing].bChainsToNext && Playing + 1 < Attacks.Length)
            {
                Play(Playing + 1, Now);
                return;
            }

            if (Playing >= 0)
            {
                Playing = -1;
                NextStartTime = Now + RestSeconds;
            }

            if (Now >= NextStartTime && AttackIndex >= 0 && AttackIndex < Attacks.Length)
            {
                Play(AttackIndex, Now);
            }
        }

        private void Play(int Index, float Now)
        {
            Playing = Index;
            Playback.Play(Data.Config.Attacks[Index], (uint)Index * 16u, Now);
        }
    }
}
