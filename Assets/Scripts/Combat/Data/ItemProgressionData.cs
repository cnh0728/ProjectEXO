using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    public enum EZoneEnterCondition : byte
    {
        GameStart = 0,
        PreviousZoneGuaranteeDone = 1,
        BossKilled = 2
    }

    public enum EBossRewardColorRule : byte
    {
        DayStemElement = 0,
        RandomDistinct = 1
    }

    [Serializable]
    public sealed class FZoneItemRule
    {
        [Tooltip("레벨 디자인 구역 Id (Z01~Z06).")]
        public string ZoneId = "Z02";
        [Tooltip("이 구간에 들어가면 열리는 장착 칸 수. 줄어들지 않는다.")]
        public int EquipSlotCount = 1;
        [Tooltip("구간 트리거 대신 쓰는 진입 조건 (2026-11-27 개발자 결정: 체크포인트·보스 처치로 대체).")]
        public EZoneEnterCondition EnterWhen = EZoneEnterCondition.GameStart;
        [Tooltip("EnterWhen = BossKilled일 때 이 적이 죽으면 진입한다.")]
        public EnemyCombatData EnterBoss;
        [Tooltip("보장 드랍 처치 횟수 (두 사람 공유). 0이면 보장 없음.")]
        public int GuaranteedKillCount = 0;
        [Tooltip("보장 처치 1회당 드랍 수.")]
        public int ItemsPerGuaranteedKill = 2;
        [Range(0f, 1f)]
        [Tooltip("보장 이후 처치당 드랍 확률.")]
        public float PostGuaranteeChance = 0.15f;
        [Tooltip("보장 이후 드랍 시 개수.")]
        public int PostGuaranteeItems = 1;
        [Tooltip("이 구간 보스 보상 (FBossRewardRule.RewardId). 2차 구현.")]
        public string BossRewardId = string.Empty;
    }

    [Serializable]
    public sealed class FBossRewardRule
    {
        public string RewardId = "BR01";
        public EnemyCombatData BossEnemy;
        public int PerPlayerCount = 1;
        public EBossRewardColorRule ColorRule = EBossRewardColorRule.DayStemElement;
        public EItemType[] TypePool = { EItemType.Qi, EItemType.Judge, EItemType.Posture };
        public EItemTier Tier = EItemTier.Superior;
    }

    [CreateAssetMenu(fileName = "DA_ItemProgression", menuName = "ProjectEXO/Items/Item Progression")]
    public sealed class ItemProgressionData : ScriptableObject
    {
        [Tooltip("구간 행. 위에서부터 진행 순서다.")]
        [SerializeField] private FZoneItemRule[] Zones = Array.Empty<FZoneItemRule>();
        [Tooltip("체감 중첩 비율 (같은 필드 큰 값부터 1번째, 2번째, ...). 마지막 값이 그 뒤 모두에 쓰인다. 대가에도 적용.")]
        [SerializeField] private float[] StackRates = { 1f, 0.5f, 0.25f, 0f };
        [Tooltip("장착 칸 최대 수 (네트워크 배열 길이 상한).")]
        [SerializeField] private int MaxEquipSlots = 5;
        [Tooltip("아이템 적용 후 수치 경계 (기획안 8-6). 다른 값에 따라 달라지는 경계(약점 주기, 무적 끝, 1명 연계 태세 감소)는 코드가 원본 값으로 자른다.")]
        [SerializeField] private FItemStatBound[] Bounds = Array.Empty<FItemStatBound>();
        [Tooltip("미니보스 상급 보상 규칙 (2차 구현).")]
        [SerializeField] private FBossRewardRule[] BossRewards = Array.Empty<FBossRewardRule>();
        [Tooltip("장신구 상세의 '다음 단계까지 1개 더' 계산 기준 적 (최대 태세·0명 연계 태세 감소). 비우면 같은 묶음 2번째 장착 때 표시한다.")]
        [SerializeField] private EnemyCombatData StackHintEnemy;

        public int ZoneCount => Zones != null ? Zones.Length : 0;
        public FZoneItemRule GetZone(int Index) => Zones != null && Index >= 0 && Index < Zones.Length ? Zones[Index] : null;
        public float[] Rates => StackRates;
        public int EquipSlotCapacity => MaxEquipSlots;
        public FItemStatBound[] StatBounds => Bounds;
        public int BossRewardCount => BossRewards != null ? BossRewards.Length : 0;
        public FBossRewardRule GetBossReward(int Index) => BossRewards[Index];
        public EnemyCombatData StackHintReference => StackHintEnemy;

        public float Clamp(EItemStatField Field, float Value) => ItemStatRules.Clamp(Field, Value, Bounds);

        public int GetEquipSlotCount(int ZoneIndex)
        {
            FZoneItemRule Zone = GetZone(ZoneIndex);
            int Count = Zone != null ? Zone.EquipSlotCount : 0;
            return Mathf.Clamp(Count, 0, MaxEquipSlots);
        }
    }
}
