using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-10 추가] 발소리 애니메이션 이벤트(anim notify) + 물 접촉. Animator와 같은 오브젝트(모델 루트)에 붙인다.
    /// 두 순간을 따로 다룬다 (수면이 바닥보다 높으면 발이 물에 닿는 순간이 뒤꿈치 착지보다 먼저 온다):
    ///  1) 수면 진입 — 매 프레임 발바닥이 위→아래로 수면을 지나면 첨벙(WaterSplash) + 강한 물결 (세기 ∝ 내려오는 속도). 점프 착지도 여기서 처리된다.
    ///  2) 발소리 — 클립 이벤트 Footstep(int 0=왼발, 1=오른발). 발이 잠겨 있으면 FootstepWater, 아니면 Footstep.
    ///     잠긴 채 이번 걸음에 진입이 없었으면(물속 보행) 작은 물보라(WaterWade) + 약한 물결.
    ///  3) [2026-11-10 추가] 몸 접촉 — 구르기처럼 애니메이션 이벤트가 없는 접촉은 본마다 둔 구(FBodyWaterProbe)와 수면을 매 프레임 비교한다.
    ///     구 아래쪽이 수면을 위→아래로 지나면 첨벙 + 물결, 잠긴 채 움직이면 이동 거리 간격으로 항적 물결.
    ///     PhysX 트리거 대신 직접 계산하는 이유: 수면이 평면이라 구-평면 판정이 정확하고, 접촉 지점·속도를 바로 얻으며(트리거는 들어감/나감만),
    ///     본마다 콜라이더·Rigidbody를 붙이지 않아도 된다.
    /// 표시 전용: 전파하지 않는다(PlayReplicated). 원격 플레이어도 각 피어의 애니메이터가 같은 클립을 재생하므로 각자 감지한다.
    /// 이벤트는 Tools/EXO/Bake Footstep Events 로 클립에 찍는다.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class FootWaterEmitter : MonoBehaviour
    {
        [SerializeField] private FootWaterData Data;
        [SerializeField] private PlayerFeedbackPlayer Feedback;

        private readonly Transform[] Feet = new Transform[2];
        private readonly float[] PrevSoleY = new float[2];
        private readonly float[] LastEntryTime = { float.NegativeInfinity, float.NegativeInfinity };
        private bool bHasPrev;
        // [2026-11-10 변경] 같은 발 간격 → 주도 클립 + 양발 공통 간격 (블렌드 트리 이웃 클립 위상이 반 주기 어긋나 한 걸음이 두 번 울림)
        private Animator Anim;
        private FootstepGate StepGate;
        private readonly List<AnimatorClipInfo> ClipInfos = new List<AnimatorClipInfo>(9);
        private readonly List<float> ClipWeights = new List<float>(9);
        // [2026-11-10 추가] 몸 접촉 탐침 상태 (Data.BodyProbes 순서)
        private Transform[] ProbeBones = System.Array.Empty<Transform>();
        private float[] ProbePrevBottom = System.Array.Empty<float>();
        private Vector3[] ProbePrevPos = System.Array.Empty<Vector3>();
        private float[] ProbeWakeAccum = System.Array.Empty<float>();

        private void Awake()
        {
            if (Feedback == null) Feedback = GetComponentInParent<PlayerFeedbackPlayer>();
            if (Data == null)
            {
                Debug.LogError("[FootWaterEmitter] FootWaterData(DA_FootWater)가 비어 있습니다. 발소리·물 접촉이 꺼집니다.", this);
                enabled = false;
                return;
            }

            StepGate = new FootstepGate(Data.Settings.MinStepInterval);
            CacheFeet();
        }

        private void OnEnable()
        {
            bHasPrev = false;
            StepGate?.Reset();
        }

        private void CacheFeet()
        {
            Anim = GetComponent<Animator>();
            if (Anim != null && Anim.isHuman)
            {
                Feet[0] = Anim.GetBoneTransform(HumanBodyBones.LeftFoot);
                Feet[1] = Anim.GetBoneTransform(HumanBodyBones.RightFoot);
            }

            if (Feet[0] == null || Feet[1] == null)
            {
                Debug.LogWarning("[FootWaterEmitter] 휴머노이드 발 본을 찾지 못했습니다. 수면 진입 감지가 꺼집니다.", this);
            }

            FBodyWaterProbe[] Probes = Data.Settings.BodyProbes ?? System.Array.Empty<FBodyWaterProbe>();
            ProbeBones = new Transform[Probes.Length];
            ProbePrevBottom = new float[Probes.Length];
            ProbePrevPos = new Vector3[Probes.Length];
            ProbeWakeAccum = new float[Probes.Length];
            for (int K = 0; K < Probes.Length; K++)
            {
                ProbeBones[K] = Anim != null && Anim.isHuman ? Anim.GetBoneTransform(Probes[K].Bone) : null;
            }
        }

        private void LateUpdate()
        {
            FFootWaterConfig Cfg = Data.Settings;
            float Dt = Time.deltaTime;
            UpdateBodyProbes(Cfg, Dt);
            if (Feet[0] == null || Feet[1] == null)
            {
                bHasPrev = true;
                return;
            }

            for (int I = 0; I < 2; I++)
            {
                Vector3 Foot = Feet[I].position;
                float SoleY = Foot.y - Cfg.SoleOffset;
                if (bHasPrev && WaterRippleSystem.TryGetSurfaceHeight(Foot, out float SurfaceY)
                    && FootContactMath.IsSurfaceEntry(PrevSoleY[I], SoleY, SurfaceY, Dt, Cfg.EntryMinDownSpeed, out float DownSpeed))
                {
                    Vector3 Point = new Vector3(Foot.x, SurfaceY, Foot.z);
                    // [2026-11-10 변경] 점프 착지처럼 빠른 진입은 무거운 착지 수치(더 큰 세기·반경)
                    Cfg.GetFootEntryImpulse(DownSpeed, out float Strength, out float Radius);
                    WaterRippleSystem.AddImpulse(Point, Strength, Radius);
                    if (Feedback != null) Feedback.PlayReplicated(EFeedbackCue.WaterSplash, Point);
                    LastEntryTime[I] = Time.time;
                }

                PrevSoleY[I] = SoleY;
            }

            bHasPrev = true;
        }

        /// <summary>
        /// [2026-11-10 추가] 몸 접촉: 본 구 아래쪽(본 높이 − 반경)과 수면 비교. 진입 = 첨벙 + 물결, 잠긴 채 이동 = 항적 물결.
        /// bHasPrev는 LateUpdate 끝에서 켠다 (첫 프레임은 이전 값이 없어 판정하지 않는다).
        /// </summary>
        private void UpdateBodyProbes(FFootWaterConfig Cfg, float Dt)
        {
            FBodyWaterProbe[] Probes = Cfg.BodyProbes;
            if (Probes == null || Probes.Length != ProbeBones.Length || Dt <= 0f)
            {
                return;
            }

            for (int K = 0; K < Probes.Length; K++)
            {
                Transform Bone = ProbeBones[K];
                if (Bone == null) continue;
                Vector3 Pos = Bone.position;
                float Bottom = Pos.y - Probes[K].Radius;
                if (bHasPrev && WaterRippleSystem.TryGetSurfaceHeight(Pos, out float SurfaceY))
                {
                    Vector3 Point = new Vector3(Pos.x, SurfaceY, Pos.z);
                    float Radius = Probes[K].Radius * Cfg.BodyRadiusScale;
                    if (Probes[K].bEntrySplash && FootContactMath.IsSurfaceEntry(ProbePrevBottom[K], Bottom, SurfaceY, Dt, Cfg.EntryMinDownSpeed, out float DownSpeed))
                    {
                        float Strength = Mathf.Min(DownSpeed * Cfg.EntryStrengthPerSpeed * Probes[K].StrengthScale, Cfg.EntryMaxStrength);
                        WaterRippleSystem.AddImpulse(Point, Strength, Radius);
                        if (Feedback != null) Feedback.PlayReplicated(EFeedbackCue.WaterSplash, Point);
                        ProbeWakeAccum[K] = 0f;
                    }
                    else if (Bottom < SurfaceY)
                    {
                        Vector3 Prev = ProbePrevPos[K];
                        float Moved = new Vector2(Pos.x - Prev.x, Pos.z - Prev.z).magnitude;
                        float Speed = Moved / Dt;
                        if (Speed >= Cfg.WakeMinSpeed && FootContactMath.AccumulateWake(ref ProbeWakeAccum[K], Moved, Cfg.WakeSpacing))
                        {
                            float Strength = Mathf.Min(Speed * Cfg.WakeStrengthPerSpeed * Probes[K].StrengthScale, Cfg.WakeMaxStrength);
                            WaterRippleSystem.AddImpulse(Point, Strength, Radius);
                        }
                    }
                }

                ProbePrevBottom[K] = Bottom;
                ProbePrevPos[K] = Pos;
            }
        }

        /// <summary>애니메이션 이벤트 (정수 파라미터: 0 = 왼발, 1 = 오른발).</summary>
        public void Footstep(AnimationEvent Event)
        {
            if (Event == null || Data == null)
            {
                return;
            }

            FFootWaterConfig Cfg = Data.Settings;
            StepGate.MinInterval = Cfg.MinStepInterval;
            float Now = Time.time;
            if (!StepGate.TryAccept(Now, IsFromDominantClip(Event)))
            {
                return;
            }

            int I = Event.intParameter == 1 ? 1 : 0;
            Vector3 Foot = Feet[I] != null ? Feet[I].position : transform.position;
            float SoleY = Foot.y - Cfg.SoleOffset;
            if (WaterRippleSystem.TryGetSurfaceHeight(Foot, out float SurfaceY) && SoleY < SurfaceY)
            {
                Vector3 Point = new Vector3(Foot.x, SurfaceY, Foot.z);
                if (Feedback != null) Feedback.PlayReplicated(EFeedbackCue.FootstepWater, Point);
                if (Now - LastEntryTime[I] > Cfg.EntryGraceSeconds)
                {
                    WaterRippleSystem.AddImpulse(Point, Cfg.WadeStrength, Cfg.WadeRadius);
                    if (Feedback != null) Feedback.PlayReplicated(EFeedbackCue.WaterWade, Point);
                }

                return;
            }

            if (Feedback != null) Feedback.PlayReplicated(EFeedbackCue.Footstep, new Vector3(Foot.x, SoleY, Foot.z));
        }

        /// <summary>
        /// [2026-11-10 추가] 이벤트를 보낸 클립이 기본 레이어 현재 상태에서 비중이 가장 큰 클립인가.
        /// 현재 상태 목록에 없는 클립(전이 중 다음 상태 등)이나 Animator 밖에서 온 이벤트는 주도로 본다 (간격 판정만 받는다).
        /// </summary>
        private bool IsFromDominantClip(AnimationEvent Event)
        {
            if (!Event.isFiredByAnimator || Anim == null)
            {
                return true;
            }

            AnimationClip EventClip = Event.animatorClipInfo.clip;
            Anim.GetCurrentAnimatorClipInfo(0, ClipInfos);
            ClipWeights.Clear();
            int EventIndex = -1;
            for (int K = 0; K < ClipInfos.Count; K++)
            {
                ClipWeights.Add(ClipInfos[K].weight);
                if (EventIndex < 0 && ClipInfos[K].clip == EventClip) EventIndex = K;
            }

            return EventIndex < 0 || FootstepGate.IndexOfDominant(ClipWeights) == EventIndex;
        }
    }
}
