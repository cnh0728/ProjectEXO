using System;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public enum EBuildingExpandMode
    {
        CopyPart,
        MovePart,
        IslandCopy
    }

    // 조각 프리팹(BuildingSplitData 결과)을 칸 반복으로 넓힌 새 프리팹을 만드는 규칙.
    [CreateAssetMenu(menuName = "ProjectEXO/Editor/Building Expand Data", fileName = "DA_BuildingExpand_")]
    public sealed class BuildingExpandData : ScriptableObject
    {
        [Serializable]
        public sealed class FBand
        {
            [Tooltip("반복할 칸 범위 시작 (월드 좌표, 기둥 줄).")]
            public float Start;
            [Tooltip("반복할 칸 범위 끝 (월드 좌표, 기둥 줄). 길이가 복사 간격이다.")]
            public float End;
            [Tooltip("늘어나는 길이(m). 복사하는 규칙에서는 (End-Start)의 정수배여야 한다.")]
            public float Extra;
            [Tooltip("켜면 -축 쪽으로 늘린다 (Start보다 작은 쪽이 밀려난다).")]
            public bool bNegative;
        }

        [Serializable]
        public sealed class FBandSet
        {
            public string Name;
            public FBand[] X = Array.Empty<FBand>();
            public FBand[] Z = Array.Empty<FBand>();
        }

        [Serializable]
        public sealed class FRule
        {
            [Tooltip("조각 이름 또는 묶음 이름. 조각 이름이 맞는 규칙이 묶음 규칙보다 먼저다.")]
            public string Target;
            [Tooltip("CopyPart: 반복 칸 안 조각을 통째로 복사. MovePart: 크기 그대로 새 위치로 옮김. IslandCopy: 메시 안 작은 섬은 복사하고 긴 섬은 늘린 새 메시를 만든다.")]
            public EBuildingExpandMode Mode;
            [Tooltip("BandSets 번호.")]
            public int BandSet;
            [Tooltip("IslandCopy: X축으로 섬을 복사한다. 끄면 X는 늘리기만 한다 (지붕 단면처럼 반복되지 않는 방향).")]
            public bool bCopyX = true;
            [Tooltip("IslandCopy: Z축으로 섬을 복사한다.")]
            public bool bCopyZ = true;
            [Tooltip("IslandCopy: 섬 길이가 복사 간격의 이 비율보다 길면 복사하지 않고 늘린다 (긴 보·판).")]
            public float LongIslandRatio = 0.9f;
            [Tooltip("이 높이(월드 y)보다 위 정점만 HeightScale배로 올린다 (지붕 경사 보정). HeightScale 1이면 안 쓴다.")]
            public float HeightBase;
            public float HeightScale = 1f;
        }

        public GameObject SourcePrefab;
        public FBandSet[] BandSets = Array.Empty<FBandSet>();
        public FRule[] Rules = Array.Empty<FRule>();
        [Tooltip("칸 경계에 걸친 기둥처럼 중심이 경계에서 이만큼(m) 안쪽이면 경계 앞 칸으로 본다.")]
        public float CopyTolerance = 0.3f;

        [Header("출력")]
        public DefaultAsset MeshFolder;
        public string MeshPrefix = "SM_GJJW_";
        public DefaultAsset PrefabFolder;
        public string PrefabName = "PF_LV_Geunjeongjeon_Wide";
    }
}
