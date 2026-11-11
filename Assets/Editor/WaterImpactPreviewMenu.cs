using ProjectEXO.Combat.Data;
using ProjectEXO.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectEXO.EditorTools
{
    /// <summary>
    /// [2026-11-11 추가] 무거운 충격(돌·잔해) 시험 버튼 (개발자 요청). Play 중 씬 뷰 중심(pivot) 아래 수면에 충격을 한 번 준다.
    /// WaterRippleSystem.AddDisplacement(눌러 내리기)를 쓴다. 수치는 DA_WaterRipple의 PreviewHeavyImpact*.
    /// 얕은 물이면 물이 눌려 바닥이 드러난다 (WaterRipple.hlsl WaterRippleDryAmount).
    /// </summary>
    public static class WaterImpactPreviewMenu
    {
        private const string MenuPath = "Tools/EXO/Water/Heavy Impact at Scene View";

        [MenuItem(MenuPath)]
        private static void HeavyImpactAtSceneView()
        {
            SceneView View = SceneView.lastActiveSceneView;
            WaterRippleSystem System = WaterRippleSystem.Active;
            FWaterRippleConfig Cfg = System != null ? System.Settings : null;
            if (View == null || Cfg == null)
            {
                Debug.LogWarning("[WaterImpactPreview] 씬 뷰 또는 활성 물 영역(WaterRippleSystem·DA_WaterRipple)이 없습니다.");
                return;
            }

            Vector3 Pivot = View.pivot;
            if (!WaterRippleSystem.TryGetSurfaceHeight(Pivot, out float SurfaceY))
            {
                Debug.LogWarning($"[WaterImpactPreview] 씬 뷰 중심 {Pivot}이 물 영역 밖입니다. 씬 뷰를 연못 위로 옮기세요.");
                return;
            }

            Vector3 Point = new Vector3(Pivot.x, SurfaceY, Pivot.z);
            bool bAdded = WaterRippleSystem.AddDisplacement(Point, Cfg.PreviewHeavyImpactDepth, Cfg.PreviewHeavyImpactRadius);
            Debug.Log($"[WaterImpactPreview] {Point} 깊이 {Cfg.PreviewHeavyImpactDepth} 반경 {Cfg.PreviewHeavyImpactRadius} → {(bAdded ? "적용" : "버려짐(이번 스텝 충격 16개 초과)")}");
        }

        [MenuItem(MenuPath, true)]
        private static bool CanImpact()
        {
            return EditorApplication.isPlaying && WaterRippleSystem.Active != null;
        }
    }
}
