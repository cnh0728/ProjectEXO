using System;

namespace ProjectEXO.Combat.Core
{
    // 사망·동료 부활·전멸·체크포인트 수치 (DEC-161·DEC-176).
    [Serializable]
    public sealed class FReviveRuleConfig
    {
        // 쓰러지는 동작 길이. 사망·전멸 화면은 이 뒤에 뜨고, 이 안에 둘째가 쓰러지면 거의 동시로 보고 사망 화면을 건너뛴다.
        public float FallSeconds = 2f;
        // 둘 다 부활하기를 누른 뒤 검은 화면이 다 덮일 때까지 기다렸다가 재시작한다.
        public float RestartFadeSeconds = 0.5f;
        public bool bRefillConsumablesOnRevive = true;
        public bool bResetEnemiesOnCheckpointRespawn = true;
        // 살아 있는 동료가 쓰러진 사람의 이 반경 안에 ReviveSeconds 동안 머물면 그 자리에서 일어난다. 반경을 벗어나면 게이지는 0.
        public float ReviveRadius = 3f;
        public float ReviveSeconds = 4f;
        public float ReviveHealthRatio = 0.5f;
    }
}
