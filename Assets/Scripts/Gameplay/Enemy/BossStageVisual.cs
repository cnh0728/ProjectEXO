using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-070 연출 2: 보스 우선 영역(미니보스 1: 꽃자리)을 화면에 보여 준다 — 돗자리 판 + 테두리.
    /// 크기·위치는 같은 오브젝트의 <see cref="BossArena"/> 판정 영역(StageCenter·StageSize)에서 가져와 만들므로, 판정을 바꾸면 표시가 따라온다
    /// (이전에는 손으로 크기를 맞춘 회색 판이 따로 있었다). 모양은 <see cref="BossStageVisualData"/>.
    /// 표시 전용이다: 충돌체가 없고 네트워크를 모른다. 각 피어가 씬 로드 때 스스로 만든다. 전투 구역 벽은 기획대로 보이지 않게 둔다.
    /// </summary>
    [RequireComponent(typeof(BossArena))]
    public sealed class BossStageVisual : MonoBehaviour
    {
        public const string RootName = "StageVisual";

        [SerializeField] private BossStageVisualData Data;
        [Tooltip("바닥 높이 (구역 중심 기준 로컬 y, m). 판의 밑면이 이 높이에 놓인다. 씬 배치 값이다.")]
        [SerializeField] private float FloorLocalY;

        private Transform Root;

        public BossStageVisualData VisualData => Data;
        public float FloorHeightLocal => FloorLocalY;

        private void Awake()
        {
            Rebuild();
        }

        /// <summary>판정 영역에 맞춰 표시를 다시 만든다. 만들어진 루트를 돌려준다 (우선 영역이나 데이터가 없으면 null).</summary>
        public Transform Rebuild()
        {
            if (Root != null)
            {
                DestroyObject(Root.gameObject);
                Root = null;
            }

            BossArena Arena = GetComponent<BossArena>();
            if (Data == null)
            {
                Debug.LogError("[BossStageVisual] BossStageVisualData(DA_StageVisual_*)가 비어 있습니다. 꽃자리가 표시되지 않습니다.", this);
                return null;
            }

            if (Arena == null || !Arena.bHasStage)
            {
                return null;
            }

            Vector2 Center = Arena.StageCenterLocal;
            Vector2 Size = Arena.StageArea;
            float Thickness = Mathf.Max(0.001f, Data.MatThickness);

            Root = new GameObject(RootName).transform;
            Root.gameObject.hideFlags = HideFlags.DontSave; // 씬 파일에 저장하지 않는다 (편집 모드 테스트에서 만들어도 씬이 바뀌지 않게)
            Root.SetParent(transform, false);
            Root.localPosition = new Vector3(Center.x, FloorLocalY, Center.y);

            Mesh Cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            CreatePart("Mat", Cube, Data.MatMaterial, new Vector3(0f, Thickness * 0.5f, 0f), new Vector3(Size.x, Thickness, Size.y));

            float Width = Mathf.Min(Data.BorderWidth, Mathf.Min(Size.x, Size.y) * 0.5f);
            if (Width > 0f && Data.BorderMaterial != null)
            {
                float Rise = Mathf.Max(0.001f, Data.BorderRise);
                float Y = Thickness + Rise * 0.5f;
                float EdgeX = (Size.x - Width) * 0.5f;
                float EdgeZ = (Size.y - Width) * 0.5f;
                // 판 가장자리 안쪽을 따라 네 변 (모서리는 x 방향 변이 덮는다)
                CreatePart("Border_N", Cube, Data.BorderMaterial, new Vector3(0f, Y, EdgeZ), new Vector3(Size.x, Rise, Width));
                CreatePart("Border_S", Cube, Data.BorderMaterial, new Vector3(0f, Y, -EdgeZ), new Vector3(Size.x, Rise, Width));
                CreatePart("Border_E", Cube, Data.BorderMaterial, new Vector3(EdgeX, Y, 0f), new Vector3(Width, Rise, Size.y - Width * 2f));
                CreatePart("Border_W", Cube, Data.BorderMaterial, new Vector3(-EdgeX, Y, 0f), new Vector3(Width, Rise, Size.y - Width * 2f));
            }

            return Root;
        }

        private void CreatePart(string PartName, Mesh PartMesh, Material PartMaterial, Vector3 LocalPosition, Vector3 LocalScale)
        {
            GameObject Part = new GameObject(PartName);
            Part.hideFlags = HideFlags.DontSave;
            Part.transform.SetParent(Root, false);
            Part.transform.localPosition = LocalPosition;
            Part.transform.localScale = LocalScale;
            Part.AddComponent<MeshFilter>().sharedMesh = PartMesh;
            MeshRenderer Renderer = Part.AddComponent<MeshRenderer>();
            Renderer.sharedMaterial = PartMaterial;
            Renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void DestroyObject(GameObject Target)
        {
            if (Application.isPlaying) Destroy(Target);
            else DestroyImmediate(Target);
        }
    }
}
