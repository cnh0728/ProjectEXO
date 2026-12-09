using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // 시각 = 단계 시작 + 지연이라 단계 시각을 바꾸면 따라간다. 각 피어가 자기 컷씬 경과 시간으로 재생한다
    [Serializable]
    public sealed class FBossIntroBeat
    {
        [Tooltip("편집용 메모 (동작에 쓰지 않는다).")]
        public string Note;
        [Tooltip("이 박자가 속한 단계 번호 (Steps 순서, 0부터).")]
        public int StepIndex;
        [Tooltip("단계가 시작되고 이 시간(초) 뒤.")]
        public float Delay;

        [Header("연출 큐 (적 연출 데이터의 줄)")]
        public EEnemyCue Cue = EEnemyCue.None;

        [Header("애니메이터 자세")]
        [Tooltip("보스 애니메이터의 IntroPose 값으로 바꾼다 (0 = 대기 자세). -1 = 바꾸지 않음.")]
        public int AnimatorPose = -1;
        [Tooltip("이 박자에서 애니메이션을 그 자리에 멈춘다 (덧씌운 꺾임은 유지). 다음 자세 박자(AnimatorPose) 또는 컷씬 끝에 다시 재생.")]
        public bool bFreezePose;
        [Tooltip("이 박자부터 고개를 들어 이 피어의 카메라를 본다 (시간·목 몫은 Presentation). 꺾임이 풀릴 때 함께 풀린다.")]
        public bool bLookAtCamera;

        [Header("본 체인 (상모 끈)")]
        [Tooltip("이 박자부터 본 체인이 이 움직임을 박자 시각 기준으로 재생한다 (다음 체인 박자나 컷씬 끝까지). 비우면 바꾸지 않는다.")]
        public BoneChainMotionData ChainMotion;

        [Header("관절 꺾임 (애니메이션 위에 덧씌움)")]
        public bool bSnap;
        [Tooltip("꺾을 Humanoid 부위.")]
        public HumanBodyBones SnapBone = HumanBodyBones.Neck;
        [Tooltip("꺾는 각도(도). 축은 뼈가 아니라 보스 루트 기준이다 (x = 오른쪽, y = 위, z = 정면) — 모델을 바꿔도 방향이 같다.")]
        public Vector3 SnapEuler;

        [Header("키라이트 깜빡임")]
        public bool bFlicker;

        [Header("달빛 조명 키")]
        public bool bLightKey;
        [Tooltip("달빛 밝기 배율 목표 (1 = 원래 밝기).")]
        [Min(0f)] public float MoonScale = 1f;
        [Tooltip("달빛 색이 식은 색(MoonCoolColor)으로 간 정도 0~1.")]
        [Range(0f, 1f)] public float CoolBlend;
        [Tooltip("달빛 색이 붉은 색(MoonRevealColor)으로 간 정도 0~1. 식힘 위에 덮인다.")]
        [Range(0f, 1f)] public float RevealBlend;
        [Tooltip("목표 값까지 가는 시간(초). 0 = 즉시.")]
        [Min(0f)] public float LightBlendSeconds;
    }

    [Serializable]
    public sealed class FBossIntroPresentation
    {
        [Header("관절 꺾임")]
        [Tooltip("확 꺾이는 데 걸리는 시간(초). 같은 시간 동안 넘친 만큼 되돌아와 자리 잡는다.")]
        [Min(0f)] public float SnapSeconds = 0.12f;
        [Tooltip("꺾일 때 목표 각도를 넘는 비율 (0.15 = 15% 더 꺾였다가 돌아옴).")]
        [Min(0f)] public float SnapOvershoot = 0.15f;
        [Tooltip("꺾임이 풀리기 시작하는 단계 번호. -1 = 컷씬 끝까지 유지.")]
        public int SnapReleaseStep = 4;
        [Min(0f)] public float SnapReleaseDelay;
        [Min(0f)] public float SnapReleaseSeconds = 0.5f;

        [Header("플레이어 멈춤·보스 돌아보기")]
        [Tooltip("컷씬이 시작된 뒤 플레이어의 걷던 입력을 서서히 줄이는 시간(초). 0 = 그 자리에서 멈춤.")]
        [Min(0f)] public float PlayerStopSeconds = 0.8f;
        [Tooltip("컷씬이 시작될 때 보스가 발동시킨 플레이어 쪽으로 몸을 돌리는 시간(초, 호스트가 돌리고 동기화). 0 = 돌지 않음.")]
        [Min(0f)] public float BossTurnSeconds = 0.6f;

        [Header("오프닝 — 뒷모습에서 돌아섬 (처음 볼 때만, 재도전은 위 돌아보기)")]
        [Tooltip("켜면 컷씬이 시작될 때 보스가 발동시킨 플레이어에게 등을 보이고 서 있다가, 아래 시각에 플레이어 쪽으로 돌아선다.")]
        public bool bOpeningFaceAway;
        [Tooltip("컷씬 시작 뒤 숨은 보스를 순간적으로 등 돌려 두는 시각(초). 보스 방향 기준 컷(문·넓은 컷)이 끝난 뒤, 등장 전으로 둔다. 0 = 시작하자마자.")]
        [Min(0f)] public float OpeningFaceAwayDelay;
        [Tooltip("켜면 오른쪽(위에서 볼 때 시계 방향)으로 돈다 — 춤이 몸을 트는 쪽에 맞춘다.")]
        public bool bOpeningTurnRight = true;
        [Tooltip("컷씬 시작 뒤 돌기 시작하는 시각(초).")]
        [Min(0f)] public float OpeningTurnDelay = 5f;
        [Tooltip("180° 도는 시간(초). 느리게 출발해 멈춘다.")]
        [Min(0f)] public float OpeningTurnSeconds = 4f;

        [Header("보스 등장 (전투 전에 숨는 보스)")]
        [Tooltip("숨어 있던 보스가 컷씬 중 나타나는 단계 번호. -1 = 컷씬 처음부터 보임.")]
        public int RevealStep = -1;
        [Min(0f)] public float RevealDelay;

        [Header("카메라 응시")]
        [Tooltip("고개를 들어 카메라를 보게 되기까지 걸리는 시간(초). 느리게 출발해 멈춘다.")]
        [Min(0.1f)] public float LookAtCameraSeconds = 2f;
        [Tooltip("돌리는 양 중 목이 맡는 몫 (나머지는 머리).")]
        [Range(0f, 1f)] public float LookAtNeckShare = 0.4f;
        // 꺾임은 고개를 들 때 풀고(몸이 대기 자세로 섬), 응시는 포효 때 푼다
        [Tooltip("응시가 풀리기 시작하는 단계 번호. -1 = 컷씬 끝까지 유지.")]
        public int LookReleaseStep = 3;
        [Min(0f)] public float LookReleaseDelay;
        [Min(0f)] public float LookReleaseSeconds = 0.5f;

        [Header("달빛")]
        [Tooltip("식힘 정도 1일 때의 달빛 색.")]
        public Color MoonCoolColor = new Color(0.72f, 0.80f, 0.95f, 1f);
        [Tooltip("붉은 정도 1일 때의 달빛 색 (얼굴 공개 순간의 기괴한 붉은 조명).")]
        public Color MoonRevealColor = new Color(0.85f, 0.10f, 0.08f, 1f);
        [Tooltip("붉은 달빛이 걸린 채 컷씬이 끝나면 이 시간(초) 동안 그대로 둔다 — 전투 시작 때 달빛이 꺼지기 전 원래 색이 번쩍이지 않게.")]
        [Min(0f)] public float RevealHoldSeconds = 1.5f;

        [Header("키라이트 깜빡임")]
        [Min(0f)] public float FlickerSeconds = 0.25f;
        [Range(0f, 1f)] public float FlickerDepth = 0.85f;
        [Min(1)] public int FlickerPulses = 2;
    }

    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Intro", fileName = "DA_BossIntro_")]
    public sealed class BossIntroData : ScriptableObject
    {
        public FBossIntroConfig Config = new FBossIntroConfig();

        [Header("박자 — 시각 오름차순")]
        public FBossIntroBeat[] Beats = Array.Empty<FBossIntroBeat>();
        public FBossIntroPresentation Presentation = new FBossIntroPresentation();

        public float GetBeatTime(int Index)
        {
            if (Beats == null || Index < 0 || Index >= Beats.Length || Beats[Index] == null)
            {
                return -1f;
            }

            return BossIntroBeatRules.ResolveTime(Config, Beats[Index].StepIndex, Beats[Index].Delay);
        }

        public float GetSnapReleaseTime()
        {
            return Presentation == null || Presentation.SnapReleaseStep < 0
                ? -1f
                : BossIntroBeatRules.ResolveTime(Config, Presentation.SnapReleaseStep, Presentation.SnapReleaseDelay);
        }

        public float GetLookReleaseTime()
        {
            return Presentation == null || Presentation.LookReleaseStep < 0
                ? -1f
                : BossIntroBeatRules.ResolveTime(Config, Presentation.LookReleaseStep, Presentation.LookReleaseDelay);
        }

        // 지난 박자 중 마지막 것을 쓰므로 피어가 늦게 시작해도 같은 시각에 같은 자세가 된다
        public BoneChainMotionData GetChainMotion(float Elapsed, out float BeatTime)
        {
            BoneChainMotionData Motion = null;
            BeatTime = 0f;
            for (int I = 0; Beats != null && I < Beats.Length; I++)
            {
                if (Beats[I] == null || Beats[I].ChainMotion == null)
                {
                    continue;
                }

                float Time = GetBeatTime(I);
                if (Time >= 0f && Time <= Elapsed)
                {
                    Motion = Beats[I].ChainMotion;
                    BeatTime = Time;
                }
            }

            return Motion;
        }

        // -1 = 처음부터 보임
        public float GetRevealTime()
        {
            return Presentation == null || Presentation.RevealStep < 0
                ? -1f
                : BossIntroBeatRules.ResolveTime(Config, Presentation.RevealStep, Presentation.RevealDelay);
        }

        public bool ValidateBeats(out string Error)
        {
            Error = null;
            float Previous = 0f;
            for (int I = 0; Beats != null && I < Beats.Length; I++)
            {
                float Time = GetBeatTime(I);
                if (Time < 0f) { Error = $"박자 {I}: 단계 번호가 잘못됐다"; return false; }
                if (Time < Previous) { Error = $"박자 {I}: 앞 박자보다 이르다 (시각 오름차순으로 적는다)"; return false; }
                Previous = Time;
            }

            if (Presentation != null && Presentation.RevealStep >= 0 && GetRevealTime() < 0f) { Error = "등장 단계 번호가 잘못됐다"; return false; }
            return true;
        }
    }
}
