using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 넋 소환체: 각 피어가 로컬로 띄운다. 나타남 → 공격 1회 → 흩어짐. 맞지 않고(Hurtbox 없음) 표식도 생기지 않는다.
    // 판정 결과 보고는 소환한 보스(ReportOwner)로 보낸다. 패링·넉백 방향은 넋 위치 기준.
    public sealed class BossSpirit : MonoBehaviour
    {
        [SerializeField] private EnemyAttackPlayback Playback;

        private FEnemyAttackDefinition Attack;
        private uint InstanceId;
        private float AttackStartTime;
        private bool bAttackStarted;
        private Transform Victim;
        private float FollowDistance;

        public Transform ReportOwner { get; private set; }

        public void Begin(FEnemyAttackDefinition InAttack, uint InInstanceId, float AppearSeconds, Transform InReportOwner, float Now, Transform InVictim = null, float InFollowDistance = 0f)
        {
            Victim = InVictim;
            FollowDistance = InFollowDistance;
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            Attack = InAttack;
            InstanceId = InInstanceId;
            ReportOwner = InReportOwner;
            AttackStartTime = Now + Mathf.Max(0f, AppearSeconds);
            bAttackStarted = false;
            if (Playback == null)
            {
                Debug.LogError($"[BossSpirit] {name}: EnemyAttackPlayback이 없어 공격하지 않고 흩어집니다.", this);
            }
        }

        public void Dismiss()
        {
            Playback?.Cancel();
            Destroy(gameObject);
        }

        private void Update()
        {
            if (Attack == null || Playback == null)
            {
                Dismiss();
                return;
            }

            float Now = Time.time;
            if (!bAttackStarted)
            {
                if (Now < AttackStartTime)
                {
                    FollowVictim();
                    return;
                }

                bAttackStarted = true;
                Playback.Play(Attack, InstanceId, Now);
            }

            Playback.Tick(Now);
            if (!Playback.bIsPlaying)
            {
                Dismiss();
            }
        }

        // 나타나는 동안만 따라간다 — 다 나타난 뒤 고정되어야 치기 전 시간에 회피로 피할 수 있다
        private void FollowVictim()
        {
            if (Victim == null || FollowDistance <= 0f)
            {
                return;
            }

            Vector3 Position = GetFollowPosition(Victim.position, transform.position, FollowDistance);
            Vector3 ToVictim = Victim.position - Position;
            ToVictim.y = 0f;
            transform.SetPositionAndRotation(Position, ToVictim.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(ToVictim, Vector3.up) : transform.rotation);
        }

        public static Vector3 GetFollowPosition(Vector3 VictimPosition, Vector3 SpiritPosition, float Distance)
        {
            Vector3 Away = SpiritPosition - VictimPosition;
            Away.y = 0f;
            Away = Away.sqrMagnitude > 0.0001f ? Away.normalized : Vector3.forward;
            return VictimPosition + Away * Distance;
        }
    }
}
