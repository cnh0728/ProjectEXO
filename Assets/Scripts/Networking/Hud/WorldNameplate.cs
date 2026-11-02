using TMPro;
using UnityEngine;

namespace ProjectEXO.Networking.Hud
{
    /// <summary>
    /// [2026-11-02 추가] 동료 캐릭터 머리 위 닉네임 이름표 (DEC-022 ④). 적 HP 바와 같은 방식: 스크린 캔버스 위에서 월드→스크린 투영.
    /// 캐릭터 프리팹·이동·애니메이션을 건드리지 않고, 카메라 방향과 무관하게 항상 정면으로 읽힌다.
    /// 2인 협동이라 대상은 최대 1명이며, 자기 자신에게는 붙이지 않는다 (호출자가 동료만 넘긴다).
    /// 텍스트는 호출자가 닉네임 변경 시에만 <see cref="SetText"/>로 넣는다. TMP 리소스가 없으면 아무것도 만들지 않는다.
    /// </summary>
    internal sealed class WorldNameplate
    {
        private readonly RectTransform CanvasRect;
        private readonly RectTransform Root;
        private readonly TextMeshProUGUI Label;
        private bool bVisible = true;

        public bool bIsAvailable => Root != null;

        public WorldNameplate(RectTransform InCanvasRect, Vector2 Size, float FontSize, Color TextColor, Color BackgroundColor)
        {
            CanvasRect = InCanvasRect;
            if (!HudWidgets.bHasTmpResources)
            {
                return;
            }

            // 캔버스 중앙 앵커 + 아래 중앙 피벗: anchoredPosition이 곧 스크린 투영점이고, 이름표는 그 점 위에 놓인다
            Root = HudWidgets.CreateRect(InCanvasRect, "PartnerNameplate", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, Size);
            HudWidgets.AddImage(Root, BackgroundColor);
            Label = HudWidgets.CreateLabel(Root, "Name", FontSize, TextColor, TextAlignmentOptions.Center, 4f);
            SetVisible(false);
        }

        public void SetText(string Text)
        {
            if (Label != null)
            {
                Label.SetText(Text);
            }
        }

        /// <summary>대상이 없거나 카메라 뒤·거리 밖이면 숨기고, 아니면 머리 위 투영점으로 옮긴다.</summary>
        public void Tick(Camera ViewCamera, Transform Target, float HeadOffset, float MaxDistance)
        {
            if (Root == null)
            {
                return;
            }

            if (ViewCamera == null || Target == null)
            {
                SetVisible(false);
                return;
            }

            Vector3 World = Target.position + Vector3.up * HeadOffset;
            if ((World - ViewCamera.transform.position).sqrMagnitude > MaxDistance * MaxDistance)
            {
                SetVisible(false);
                return;
            }

            Vector3 ScreenPoint = ViewCamera.WorldToScreenPoint(World);
            if (ScreenPoint.z <= 0f)
            {
                SetVisible(false);
                return;
            }

            SetVisible(true);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(CanvasRect, ScreenPoint, null, out Vector2 LocalPoint))
            {
                Root.anchoredPosition = LocalPoint;
            }
        }

        public void SetVisible(bool bInVisible)
        {
            if (Root == null || bVisible == bInVisible)
            {
                return;
            }

            bVisible = bInVisible;
            Root.gameObject.SetActive(bInVisible);
        }
    }
}
