using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBrushBarStyle
    {
        [Tooltip("붓획 채움 (흰색 9분할, 색은 막대마다 틴트). 비우면 예전 단색 사각 막대.")]
        public Sprite FillSprite;
        [Tooltip("장비로 내려간 구간에 남는 마른 붓 자국.")]
        public Sprite DrySprite;
        [Tooltip("주스킬 막대를 두르는 붓선 테두리.")]
        public Sprite FrameSprite;
        [Tooltip("붓획이 값 끝(x)과 위아래(y)로 넘치는 픽셀. x는 갈라진 붓끝 길이의 절반이라야 붓끝 가운데가 실제 값에 온다.")]
        public Vector2 Overhang = new Vector2(8f, 1f);
        [Tooltip("테두리가 막대 밖으로 나가는 픽셀.")]
        public Vector2 FramePadding = new Vector2(8f, 8f);
        [Tooltip("마른 붓 자국 = 오행 색에 이 불투명도.")]
        [Range(0f, 1f)] public float LossAlpha = 0.43f;

        public bool bEnabled => FillSprite != null;
    }
}
