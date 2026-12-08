using System;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    public enum EBuildingSplitMode
    {
        Whole,
        Height,
        Side,
        SideBay,
        Cluster
    }

    // 합친 건물 메시 하나를 재질 묶음·위치별 조각 메시로 나누는 규칙. 결과는 원래 자리에 놓인 프리팹 하나.
    [CreateAssetMenu(menuName = "ProjectEXO/Editor/Building Split Data", fileName = "DA_BuildingSplit_")]
    public sealed class BuildingSplitData : ScriptableObject
    {
        [Serializable]
        public sealed class FPartGroup
        {
            [Tooltip("조각 이름 앞부분이자 프리팹 안 묶음 오브젝트 이름.")]
            public string Name;
            public EBuildingSplitMode Mode;
            [Tooltip("원본 렌더러의 재질. 이 재질을 쓰는 서브메시가 이 묶음으로 간다.")]
            public Material[] Materials = Array.Empty<Material>();
            [Tooltip("Height: 섬 중심 높이(월드 y)가 이보다 낮으면 _Lower, 높으면 _Upper.")]
            public float SplitHeight = 14f;
            [Tooltip("Cluster: 가로·세로 폭이 이보다 큰 섬은 개별 조각으로 묶지 않고 _Rest로 보낸다.")]
            public float MaxClusterWidth = 2f;
            [Tooltip("Cluster: 섬 범위 상자가 이 거리(m) 안으로 가까우면 한 조각으로 묶는다 (기둥과 살짝 떨어진 장식 띠 등).")]
            public float ClusterTouchDistance = 0.02f;
            [Tooltip("Cluster: 묶은 덩어리 높이가 이보다 낮으면 개별 조각 대신 _Rest로 보낸다 (기둥 재질을 같이 쓰는 보 장식 띠 등).")]
            public float MinClusterHeight;
        }

        [Tooltip("나눌 원본 메시. 열린 씬에서 이 메시를 쓰는 MeshFilter의 월드 위치를 기준으로 나눈다.")]
        public Mesh SourceMesh;
        public FPartGroup[] Groups = Array.Empty<FPartGroup>();

        [Header("Side · SideBay")]
        [Tooltip("묶음 범위 중심에서 바깥 끝까지를 1로 볼 때 이보다 안쪽 섬은 Interior.")]
        public float InteriorRatio = 0.6f;
        [Tooltip("-X, +X, -Z, +Z 쪽 이름.")]
        public string[] SideNames = { "Front", "Back", "South", "North" };
        [Tooltip("SideBay: 남·북 벽의 칸을 나누는 기둥 줄 (월드 x, 작은 값부터).")]
        public float[] BayLinesX = Array.Empty<float>();
        [Tooltip("SideBay: 앞·뒤 벽의 칸을 나누는 기둥 줄 (월드 z, 작은 값부터).")]
        public float[] BayLinesZ = Array.Empty<float>();

        [Header("Height")]
        [Tooltip("섬 높이 폭이 이보다 크면 섬 대신 삼각형 단위로 나눈다 (두 층이 이어진 지붕 같은 큰 섬).")]
        public float MaxIslandHeightForHeightSplit = 4f;

        [Header("조명")]
        [Tooltip("모든 조각이 원본 렌더러 중심 한 점의 라이트·반사 프로브를 쓰게 한다. 끄면 조각마다 제자리 프로브를 받아 원본과 밝기·색이 달라진다.")]
        public bool bKeepSourceProbeAnchor = true;

        [Header("출력")]
        public DefaultAsset MeshFolder;
        public string MeshPrefix = "SM_GJJ_";
        public DefaultAsset PrefabFolder;
        public string PrefabName = "PF_LV_Geunjeongjeon_Parts";
    }
}
