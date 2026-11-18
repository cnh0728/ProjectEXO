using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    /// <summary>
    /// [2026-11-18 추가] DEC-071: 보스전 진입 컷씬의 순서·시간 (ScriptableObject). 에셋: Assets/Data/Combat/DA_BossIntro_*.asset.
    /// 보스 프리팹의 BossIntroPlayer가 참조한다. 단계를 지우면(0개) 컷씬 없이 바로 전투가 시작된다.
    /// 값은 전부 [임시] — Enemy_MiniBoss01.md §6.9.
    /// </summary>
    [CreateAssetMenu(menuName = "ProjectEXO/Combat/Boss Intro", fileName = "DA_BossIntro_")]
    public sealed class BossIntroData : ScriptableObject
    {
        public FBossIntroConfig Config = new FBossIntroConfig();
    }
}
