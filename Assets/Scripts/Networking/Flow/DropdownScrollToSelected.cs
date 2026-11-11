using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Flow
{
    /// <summary>
    /// [2026-11-11 추가] 드롭다운을 펼쳤을 때 지금 고른 항목이 보이도록 목록의 스크롤 위치를 맞춘다 (개발자 지시 — 연도 목록은 120개가 넘어 기본값 2000년이 첫 화면 밖에 있다).
    /// TMP_Dropdown의 Template에 붙여 둔다. 드롭다운은 펼칠 때마다 Template을 복제해 목록을 만들므로 이 컴포넌트도 함께 복제되고,
    /// 항목이 다 만들어진 뒤(Start) 한 번 위치를 잡는다. Template 자체는 꺼져 있어 실행되지 않는다.
    /// 위치 계산은 순수 함수 <see cref="ComputeNormalizedPosition"/>로 분리해 EditMode에서 검증한다.
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public sealed class DropdownScrollToSelected : MonoBehaviour
    {
        private void Start()
        {
            TMP_Dropdown Dropdown = GetComponentInParent<TMP_Dropdown>();
            ScrollRect Scroll = GetComponent<ScrollRect>();
            if (Dropdown == null || Scroll == null || Scroll.content == null || Scroll.viewport == null)
            {
                return;
            }

            // 항목 배치가 끝난 크기로 계산한다
            Canvas.ForceUpdateCanvases();
            Scroll.verticalNormalizedPosition = ComputeNormalizedPosition(
                Dropdown.value, Dropdown.options.Count, Scroll.content.rect.height, Scroll.viewport.rect.height);
        }

        /// <summary>
        /// 고른 항목이 보이는 영역의 가운데에 오도록 하는 세로 스크롤 위치 (1 = 맨 위, 0 = 맨 아래 — ScrollRect.verticalNormalizedPosition).
        /// 항목은 같은 높이로 위에서부터 쌓여 있다고 본다. 목록이 보이는 영역보다 짧으면 1.
        /// </summary>
        public static float ComputeNormalizedPosition(int SelectedIndex, int ItemCount, float ContentHeight, float ViewportHeight)
        {
            float Scrollable = ContentHeight - ViewportHeight;
            if (ItemCount <= 0 || Scrollable <= 0f)
            {
                return 1f;
            }

            float ItemHeight = ContentHeight / ItemCount;
            float SelectedCenter = (Mathf.Clamp(SelectedIndex, 0, ItemCount - 1) + 0.5f) * ItemHeight;
            float Offset = Mathf.Clamp(SelectedCenter - ViewportHeight * 0.5f, 0f, Scrollable);
            return 1f - Offset / Scrollable;
        }
    }
}
