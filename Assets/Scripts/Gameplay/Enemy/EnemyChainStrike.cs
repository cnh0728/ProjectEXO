using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 본 체인(상모 끈·발)에 닿으면 맞는 적 공격. 판정 구간 동안 같은 플레이어를 피해 쿨타임 간격으로 다시 맞힌다.
    // 접촉마다 다른 공격 번호를 붙여, 맞은 쪽 중복 차단과 호스트의 공격 데이터 찾기를 그대로 쓴다 (ChainContactRules).
    public sealed class EnemyChainStrike
    {
        private const int BufferSize = 16;
        private const int MaxCandidates = 8;

        private struct FCandidate
        {
            public Transform Key;
            public Hurtbox Target;
            public Collider Collider;
            public int Part;
            public float Damage;
        }

        private readonly Transform Owner;
        private readonly EnemyStrikeChain[] Chains;
        private readonly Collider[] Buffer = new Collider[BufferSize];
        private readonly FCandidate[] Candidates = new FCandidate[MaxCandidates];
        // 다른 행동으로도 쿨타임이 이어진다 (기획 6-6) — 공격이 바뀌어도 지우지 않는다
        private readonly Dictionary<Transform, float> LastContactTime = new Dictionary<Transform, float>(4);
        private readonly Dictionary<Transform, int> ContactsThisHit = new Dictionary<Transform, int>(4);

        private FEnemyAttackDefinition Attack;
        private uint FirstInstanceId;
        private int Hit;
        private bool bParryable;
        private float Knockback;
        private int CandidateCount;

        public bool bIsOpen { get; private set; }

        public EnemyChainStrike(Transform InOwner, EnemyStrikeChain[] InChains)
        {
            Owner = InOwner;
            Chains = InChains;
        }

        public void Begin(FEnemyAttackDefinition InAttack, uint InFirstInstanceId, int InHit, bool bInParryable, float InKnockback)
        {
            Attack = InAttack;
            FirstInstanceId = InFirstInstanceId;
            Hit = InHit;
            bParryable = bInParryable;
            Knockback = InKnockback;
            ContactsThisHit.Clear();
            bIsOpen = true;
            if (Attack != null && Attack.ChainParts != null)
            {
                for (int P = 0; P < Attack.ChainParts.Length; P++)
                {
                    int Index = Attack.ChainParts[P].Chain;
                    if (Chains != null && Index >= 0 && Index < Chains.Length && Chains[Index] != null)
                    {
                        Chains[Index].ResetSweep();
                    }
                }
            }
        }

        public void End()
        {
            bIsOpen = false;
            Attack = null;
            ContactsThisHit.Clear();
        }

        public void Tick(float Now)
        {
            if (!bIsOpen || Attack == null || Owner == null || !Attack.bUsesChain)
            {
                return;
            }

            CandidateCount = 0;
            FEnemyChainPart[] Parts = Attack.ChainParts;
            for (int P = 0; P < Parts.Length; P++)
            {
                EnemyStrikeChain Chain = GetChain(Parts[P].Chain);
                if (Chain != null)
                {
                    CollectChain(Chain, P, Parts[P].Damage);
                }
            }

            int Slots = Attack.ContactSlots;
            int PartCount = Attack.ChainPartCount;
            for (int I = 0; I < CandidateCount; I++)
            {
                FCandidate C = Candidates[I];
                float Last = LastContactTime.TryGetValue(C.Key, out float Stored) ? Stored : ChainContactRules.Never;
                if (!ChainContactRules.IsReady(Last, Now, Attack.ContactCooldown))
                {
                    continue;
                }

                int Contact = ContactsThisHit.TryGetValue(C.Key, out int Count) ? Count : 0;
                if (Contact >= Slots)
                {
                    continue;
                }

                LastContactTime[C.Key] = Now;
                ContactsThisHit[C.Key] = Contact + 1;
                uint InstanceId = FirstInstanceId + (uint)ChainContactRules.EncodeOffset(Hit, Contact, C.Part, Slots, PartCount);
                FTraceHit Result = new FTraceHit(InstanceId, ECombatTeam.Enemy, Owner, C.Target, C.Collider.ClosestPoint(Owner.position), bParryable, Knockback, C.Damage,
                    Attack.bGuardable, Attack.StaminaDamage, Attack.GuardBreakStun, Attack.HitStunOverride, Attack.bGuardBlocksFirstContact, FirstInstanceId);
                C.Target.NotifyStruck(Result);
            }
        }

        private EnemyStrikeChain GetChain(int Index)
        {
            if (Chains == null || Index < 0 || Index >= Chains.Length || Chains[Index] == null)
            {
                Debug.LogError($"[EnemyChainStrike] '{Attack.Name}' 판정 체인 {Index}번이 프리팹(EnemyAttackPlayback.StrikeChains)에 없습니다.", Owner);
                return null;
            }

            return Chains[Index];
        }

        private void CollectChain(EnemyStrikeChain Chain, int Part, float Damage)
        {
            int Bones = Chain.BoneCount;
            bool bSweep = Chain.bHasPreviousPositions;
            if (Bones == 1)
            {
                Transform Only = Chain.GetBone(0);
                if (Only != null)
                {
                    Vector3 Now = Only.position;
                    Vector3 From = bSweep ? Chain.GetPreviousPosition(0) : Now;
                    int Steps = WeaponTrace.GetSweepSteps(bSweep, Chain.SweepStep, From, From, Now, Now);
                    for (int I = 1; I <= Steps; I++)
                    {
                        AddOverlaps(Physics.OverlapSphereNonAlloc(Vector3.Lerp(From, Now, (float)I / Steps), Chain.GetSegmentRadius(0), Buffer, ~0, QueryTriggerInteraction.Collide), Part, Damage);
                    }
                }

                Chain.StorePositions();
                return;
            }

            for (int S = 0; S + 1 < Bones; S++)
            {
                Transform A = Chain.GetBone(S);
                Transform B = Chain.GetBone(S + 1);
                if (A == null || B == null)
                {
                    continue;
                }

                Vector3 NowA = A.position;
                Vector3 NowB = B.position;
                Vector3 FromA = bSweep ? Chain.GetPreviousPosition(S) : NowA;
                Vector3 FromB = bSweep ? Chain.GetPreviousPosition(S + 1) : NowB;
                int Steps = WeaponTrace.GetSweepSteps(bSweep && Chain.SweepsSegment(S), Chain.SweepStep, FromA, FromB, NowA, NowB);
                for (int I = 1; I <= Steps; I++)
                {
                    float Alpha = (float)I / Steps;
                    int Count = Physics.OverlapCapsuleNonAlloc(Vector3.Lerp(FromA, NowA, Alpha), Vector3.Lerp(FromB, NowB, Alpha), Chain.GetSegmentRadius(S), Buffer, ~0, QueryTriggerInteraction.Collide);
                    AddOverlaps(Count, Part, Damage);
                }
            }

            Chain.StorePositions();
        }

        private void AddOverlaps(int Count, int Part, float Damage)
        {
            for (int I = 0; I < Count; I++)
            {
                Collider Hit = Buffer[I];
                if (Hit == null || !Hit.TryGetComponent(out Hurtbox Target))
                {
                    continue;
                }

                if (Target.bIsProjectileOnly || Target.CombatTeam == ECombatTeam.Enemy || Target.Owner == Owner)
                {
                    continue;
                }

                AddCandidate(Target.Owner, Target, Hit, Part, Damage);
            }
        }

        private void AddCandidate(Transform Key, Hurtbox Target, Collider Hit, int Part, float Damage)
        {
            for (int I = 0; I < CandidateCount; I++)
            {
                if (Candidates[I].Key != Key)
                {
                    continue;
                }

                if (ChainContactRules.IsStronger(Damage, Candidates[I].Damage, true))
                {
                    Candidates[I] = new FCandidate { Key = Key, Target = Target, Collider = Hit, Part = Part, Damage = Damage };
                }

                return;
            }

            if (CandidateCount < MaxCandidates)
            {
                Candidates[CandidateCount++] = new FCandidate { Key = Key, Target = Target, Collider = Hit, Part = Part, Damage = Damage };
            }
        }
    }
}
