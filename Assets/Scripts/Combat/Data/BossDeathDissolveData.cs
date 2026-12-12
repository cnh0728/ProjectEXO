using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(fileName = "DA_BossDeathDissolve_", menuName = "ProjectEXO/Feedback/Boss Death Dissolve")]
    public sealed class BossDeathDissolveData : ScriptableObject
    {
        [Header("시점")]
        [Tooltip("사망 상태가 된 뒤 분해가 시작될 때까지(초). 막타 컷씬이 돌면 이 값 대신 컷씬 끝을 기다린다.")]
        [Min(0f)] public float StartDelaySeconds = 1.5f;
        [Tooltip("막타 컷씬(BossFinisherPlayer)이 있으면 끝날 때까지 기다린다.")]
        public bool bWaitForFinisher = true;
        [Tooltip("막타 컷씬이 끝난 뒤 분해 시작까지(초).")]
        [Min(0f)] public float AfterFinisherDelaySeconds;
        [Tooltip("몸이 아래에서 위로 다 사라지는 데 걸리는 시간(초).")]
        [Min(0.1f)] public float DurationSeconds = 3.5f;
        [Tooltip("분해가 시작될 때 낼 큐(소리 등). None이면 내지 않는다.")]
        public EEnemyCue StartCue = EEnemyCue.None;

        [Header("몸")]
        [Tooltip("분해 중 몸에 씌울 셰이더 (ProjectEXO/Character/Lit Dissolve).")]
        public Shader DissolveShader;
        [Tooltip("이 셰이더를 쓰는 머티리얼만 분해 셰이더로 바꾼다. 나머지 렌더러는 분해 시작 때 꺼진다.")]
        public Shader[] ReplaceShaders = Array.Empty<Shader>();
        [Tooltip("진행 순서에서 노이즈가 차지하는 비율. 0이면 수평선으로 올라간다.")]
        [Range(0f, 0.8f)] public float NoiseWeight = 0.3f;
        [Tooltip("노이즈 무늬 크기 (1m당 반복 정도).")]
        [Min(0.01f)] public float NoiseScale = 1.6f;
        [Tooltip("빛나는 경계 폭 (전체 진행을 1로 본 비율).")]
        [Range(0.01f, 0.3f)] public float EdgeWidth = 0.08f;
        [ColorUsage(false, true)] public Color EdgeColor = new Color(1.6f, 1.5f, 1.3f, 1f);
        [Tooltip("경계 띠가 알갱이로 부서져 보이는 정도.")]
        [Range(0f, 1f)] public float EdgeGrain = 0.85f;

        [Header("입자")]
        [Tooltip("입자 프리팹. 움직임(상승·흩어짐·크기·알파 변화)은 프리팹 모듈에서 정한다.")]
        public ParticleSystem ParticlePrefab;
        [Tooltip("몸 표면 1㎡당 입자 수. 상한을 넘으면 자동으로 줄인다.")]
        [Min(1f)] public float PointsPerSquareMeter = 900f;
        [Tooltip("한 번 분해에 나오는 입자 총수 상한.")]
        [Range(100, 20000)] public int MaxPoints = 6000;
        [Tooltip("동시에 살아 있는 입자 상한.")]
        [Range(100, 20000)] public int MaxAliveParticles = 4000;
        [Tooltip("입자 지름 범위 (m).")]
        public Vector2 SizeRange = new Vector2(0.012f, 0.035f);
        [Tooltip("입자 수명 범위 (초).")]
        public Vector2 LifetimeRange = new Vector2(1.4f, 2.6f);
        [Tooltip("처음 방향을 표면 법선(0)에서 몸 중심축 바깥 방향(1)으로 섞는 비율. 안쪽을 향하면 바깥으로 뒤집는다.")]
        [Range(0f, 1f)] public float OutwardBias = 0.6f;
        [Tooltip("바깥 방향 처음 속도 범위 (m/s).")]
        public Vector2 OutwardSpeedRange = new Vector2(0.15f, 0.45f);
        [Tooltip("위쪽 처음 속도 범위 (m/s). 이후 상승은 프리팹 모듈이 맡는다.")]
        public Vector2 RiseSpeedRange = new Vector2(0.02f, 0.12f);
        [ColorUsage(true, true)] public Color BaseColor = new Color(0.85f, 0.82f, 0.76f, 1f);
        [ColorUsage(true, true)] public Color AccentColor = new Color(0.85f, 0.82f, 0.76f, 1f);
        [Tooltip("강조색 입자 비율.")]
        [Range(0f, 1f)] public float AccentRatio = 0.3f;
    }
}
