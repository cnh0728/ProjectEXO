using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-20 추가] 머리카락(땋은 머리·댕기) 흔들림 충돌 캡슐 하나. 두 Humanoid 부위의 "위치"만으로 정의한다
    /// (본 로컬 축을 쓰지 않으므로 FBX 축 변환·모델 교체에 영향받지 않는다). 반지름은 몸통 길이(Hips → Head) 대비 비율이다 —
    /// 모델 크기가 바뀌어도 값을 다시 맞출 필요가 없다.
    /// </summary>
    // [2026-11-20 변경] 이름 FHairCollisionCapsule → FSpringCollisionCapsule (머리·치마·한삼 공용, 개발자 결정). 직렬화 필드 이름은 그대로
    [Serializable]
    public sealed class FSpringCollisionCapsule
    {
        /// <summary>편집용 메모 (동작에 쓰지 않는다).</summary>
        public string Note;
        public HumanBodyBones StartBone = HumanBodyBones.Spine;
        /// <summary>끄면 StartBone 위치의 구가 된다 (EndBone·Extend는 쓰지 않는다).</summary>
        public bool bHasEnd = true;
        public HumanBodyBones EndBone = HumanBodyBones.Chest;
        /// <summary>끝점을 Start → End 방향으로 이만큼 더 늘린다 (0 = End 위치, 3 = 두 본 거리의 4배 지점).</summary>
        public float Extend;
        /// <summary>시작점 반지름 (몸통 길이 대비 비율).</summary>
        public float RadiusStartRatio = 0.2f;
        /// <summary>끝점 반지름 (몸통 길이 대비 비율).</summary>
        public float RadiusEndRatio = 0.2f;
    }

    /// <summary>[2026-11-20 추가] 본 체인 흔들림 계산 수치 (Verlet 질점 + 길이 제약 + 캡슐 충돌). 머리카락·치마·한삼 공용.</summary>
    // [2026-11-20 변경] 이름 FHairSpringConfig → FSpringChainConfig (머리·치마·한삼 공용, 개발자 결정)
    [Serializable]
    public sealed class FSpringChainConfig
    {
        /// <summary>질점이 "애니메이션 포즈 위치"로 끌려가는 세기 (0~1, 서브스텝마다).</summary>
        [Range(0f, 1f)] public float Stiffness = 0.05f;
        /// <summary>속도 감쇠 (0 = 감쇠 없음, 1 = 관성 없음).</summary>
        [Range(0f, 1f)] public float Damping = 0.12f;
        /// <summary>월드 중력 (m/s²).</summary>
        public Vector3 Gravity = new Vector3(0f, -9.8f, 0f);
        /// <summary>프레임당 나눠 계산하는 횟수.</summary>
        [Min(1)] public int Substeps = 4;
        /// <summary>길이 제약·충돌 반복 횟수 (서브스텝마다).</summary>
        [Min(1)] public int ConstraintIterations = 2;
        /// <summary>한 프레임에 계산하는 최대 시간(초). 프레임이 튀어도 머리가 폭주하지 않게 자른다.</summary>
        [Min(0.001f)] public float MaxFrameSeconds = 0.05f;
        /// <summary>
        /// [2026-11-20 추가] 치마처럼 체인이 둘레로 늘어선 경우, 이웃 체인의 같은 마디끼리 애니메이션 포즈 간격을 유지하는 세기
        /// (0 = 끔, 1 = 서브스텝마다 완전히 맞춤). 켜면 SpringChain의 Chains 배열 순서를 둘레 순서(마지막 ↔ 처음도 이웃)로 보고,
        /// 모든 체인의 본 수가 같아야 한다. 체인끼리 벌어지거나 겹치는 것을 막는다.
        /// </summary>
        [Range(0f, 1f)] public float RingLinkStiffness;
        /// <summary>
        /// [2026-11-20 추가] 켜면 이웃 간격 유지를 "열린 띠"로 한다 — Chains 배열의 마지막 ↔ 처음은 잇지 않는다(한삼 A–B–C 3줄).
        /// 끄면 기존처럼 둘레로 감싼다(치마). 좌우 한삼처럼 서로 떨어진 띠는 SpringChain 컴포넌트를 나눠 붙인다.
        /// 둘레·띠 모드에서 비틀림 이어 넘기기·면 수직 저항을 켜면 천 폭 방향을 이웃 줄의 같은 마디 위치 차이로 구한다(띠 끝 줄은 한쪽만).
        /// </summary>
        public bool bRingLinkOpen;
        /// <summary>[2026-11-20 추가] 켜면 질점이 바닥(캐릭터 루트 높이 + FloorHeight) 아래로 내려가지 않는다. 한삼처럼 바닥까지 늘어지는 천용.</summary>
        public bool bHasFloor;
        /// <summary>[2026-11-20 추가] 바닥 높이 (m, 캐릭터 루트 = Animator 오브젝트 위치 기준). 천 두께만큼 살짝 띄운다.</summary>
        public float FloorHeight = 0.02f;
        /// <summary>
        /// [2026-11-20 추가] 천의 반폭 (m, 본에서 천 가장자리까지). 0이면 본(관절)만 바닥 위로 막는다. 0보다 크면 천이 세로로 섰을수록
        /// 이만큼 더 띄워 가장자리가 바닥을 뚫지 않게 하고, 납작하게 누우면 띄우지 않는다 (천 폭 방향은 FloorWidthAxis).
        /// </summary>
        [Min(0f)] public float FloorClearance;
        /// <summary>[2026-11-20 추가] 기본 자세(바인드 포즈)에서 천의 폭 방향 (월드). 한삼은 팔을 벌린 자세에서 천이 아래로 늘어진 판이라 위(0,1,0).</summary>
        public Vector3 FloorWidthAxis = Vector3.up;
        /// <summary>
        /// [2026-11-20 추가] 켜면 질점뿐 아니라 질점 사이 선분도 캡슐 밖으로 민다. 마디 간격이 다리 굵기보다 긴 천(한삼)이
        /// 큰 동작에서 다리를 가로지르는 것을 줄인다. 비용이 늘어나므로(선분 × 캡슐) 짧은 마디의 머리·치마는 끈다.
        /// </summary>
        public bool bCollideSegments;
        /// <summary>
        /// [2026-11-20 추가] 질점 관성 속도 상한 (m/s, 0 = 끔). 감쇠가 작은 긴 천(한삼)은 손이 빠르게 움직이면 끝이 채찍처럼
        /// 수십 m/s까지 휘날린다. 서브스텝마다 관성 이동을 이 속도까지 자른다. 손이 끄는 이동(길이 제약)은 자르지 않는다.
        /// </summary>
        [Min(0f)] public float MaxParticleSpeed;
        /// <summary>
        /// [2026-11-20 추가] 펄럭임(물결) 힘의 세기 (m/s², 0 = 끔). 체인을 따라 뿌리 → 끝으로 흘러가는 물결 모양 옆 힘을 준다.
        /// 끝으로 갈수록 커진다. 한삼이 리본 체조 리본처럼 하늘하늘 움직이게 하는 연출용. 머리·치마는 끈다.
        /// </summary>
        [Min(0f)] public float FlutterAccel;
        /// <summary>[2026-11-20 추가] 펄럭임 물결이 한 번 지나가는 빠르기 (Hz).</summary>
        [Min(0f)] public float FlutterFrequency = 1.2f;
        /// <summary>[2026-11-20 추가] 체인 전체 길이에 들어가는 물결 수 (클수록 잘게 굽이친다).</summary>
        [Min(0f)] public float FlutterWaves = 1f;

        // [2026-11-20 추가] 한삼 "줄 → 천" (옷 세션 요청 B). 모두 기본값이면 기존 동작과 같다 — 머리·치마 데이터는 손대지 않는다.
        /// <summary>[2026-11-20 추가] 굽힘 제약 (0~1, 0 = 끔). 질점 I와 I+2 사이를 애니메이션 포즈 거리로 약하게 유지해 줄처럼 고리를 만드는 것을 막는다.</summary>
        [Range(0f, 1f)] public float BendStiffness;
        /// <summary>
        /// [2026-11-20 추가] 켜면 본 회전을 정할 때 천 폭 방향을 뿌리(손)부터 끝까지 이어서 넘긴다(parallel transport). 끄면 기존처럼
        /// 본마다 최소 회전(FromToRotation)만 써서, 본 방향이 기본 자세와 거의 반대가 되는 순간 천 면이 프레임마다 뒤집힐 수 있다.
        /// 폭 방향은 <see cref="FloorWidthAxis"/>(바닥 여유가 있으면 메시 바인드 포즈) 기준이다.
        /// </summary>
        public bool bTransportTwist;
        /// <summary>[2026-11-20 추가] 천 면에 수직인 속도에만 더하는 감쇠 (0~1, 0 = 끔). 면을 따라가는 움직임보다 면을 미는 움직임이 빨리 멎는다.</summary>
        [Range(0f, 1f)] public float NormalDamping;
        /// <summary>[2026-11-20 추가] 끝 질점 감쇠 배율 (1 = 끔). 질점 I의 감쇠 = Damping × Lerp(1, 이 값, I/끝) — 끝으로 갈수록 저항이 커진다.</summary>
        [Min(0f)] public float TipDampingScale = 1f;
        /// <summary>
        /// [2026-11-20 추가] 감쇠 기준 시간(초, 0 = 끔 → 기존처럼 서브스텝마다 Damping). 0보다 크면 Damping·NormalDamping을 "이 시간 동안 줄어드는 비율"로 보고
        /// exp(−k·dt)로 환산해 프레임 수(서브스텝 길이)와 무관하게 만든다. 기존 값과 같은 느낌 = 60fps × Substeps 기준 서브스텝 길이(예: 1/240 = 0.004167).
        /// </summary>
        [Min(0f)] public float DampingReferenceSeconds;
        public FSpringCollisionCapsule[] Capsules = Array.Empty<FSpringCollisionCapsule>();
    }

    /// <summary>
    /// [2026-11-20 추가] 본 체인 흔들림 데이터 (ScriptableObject). 에셋: Assets/Data/Feedback/DA_*Spring_*.asset
    /// (미니보스 1: DA_HairSpring_·DA_SkirtSpring_·DA_HansamSpring_MiniBoss01). 캐릭터 모델 아래의 SpringChain이 참조한다.
    /// 화면 연출 전용 — 네트워크 동기화하지 않는다.
    /// </summary>
    // [2026-11-20 변경] 이름 HairSpringData → SpringChainData, 메뉴 "Hair Spring" → "Spring Chain" (머리·치마·한삼 공용, 개발자 결정). 스크립트 GUID 유지
    [CreateAssetMenu(menuName = "ProjectEXO/Feedback/Spring Chain", fileName = "DA_Spring_")]
    public sealed class SpringChainData : ScriptableObject
    {
        public FSpringChainConfig Config = new FSpringChainConfig();
    }
}
