using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossArenaRuinConfig
    {
        [Tooltip("이 전환 컷 단계에 들어가면 무너진 모습. 1 = 첫 페이즈 전환. 바꾸는 시각은 보스 데이터 해당 페이즈의 RelocateSeconds(화면이 덮인 전장 이동 순간).")]
        [Min(1)] public int RuinStage = 1;

        [Header("숨길 원래 모습 (아트 씬은 고치지 않고 실행 중에만 끈다)")]
        [Tooltip("이 메시를 쓰는 렌더러를 끈다 (건물 본체).")]
        public Mesh[] HideMeshes = Array.Empty<Mesh>();
        [Tooltip("이 재질을 쓰는 렌더러를 끈다 (초롱·전선·전구·담쟁이). 아래 범위 안에 있는 것만.")]
        public Material[] HideMaterials = Array.Empty<Material>();
        public Vector3 AreaCenter;
        public Vector3 AreaSize = new Vector3(40f, 30f, 40f);
        [Tooltip("범위 안에서 이 높이(월드 y) 이상인 점·스포트 조명을 끈다. 연못 위 초롱 조명은 남긴다.")]
        public float LightMinHeight = 3.5f;

        public Bounds Area => new Bounds(AreaCenter, AreaSize);
    }

    [CreateAssetMenu(fileName = "DA_BossArenaRuin", menuName = "ProjectEXO/Combat/Boss Arena Ruin")]
    public sealed class BossArenaRuinData : ScriptableObject
    {
        public FBossArenaRuinConfig Config = new FBossArenaRuinConfig();
    }
}
