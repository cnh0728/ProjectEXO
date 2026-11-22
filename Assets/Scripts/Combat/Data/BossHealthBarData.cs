using System;
using ProjectEXO.Combat.Core;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [Serializable]
    public sealed class FBossHealthBarStyle
    {
        [Tooltip("프레임 + 장식 한 장. 게이지 자리는 투명해야 한다.")]
        public Sprite Frame;
        public Sprite Back;
        [Tooltip("체력 채움. Filled(가로, 왼쪽 기준)로 그려져 오른쪽부터 줄어든다.")]
        public Sprite Fill;
        public Sprite Delay;
        [Tooltip("사망 때 번지는 먹물 모양(흰색 + 알파). 색은 InkColor로 입힌다.")]
        public Sprite Ink;
        [Tooltip("프레임 이미지 안에서 게이지가 들어갈 영역 (0~1, 왼쪽 아래 기준). 프레임 구멍보다 조금 크게 잡아 틈이 없게 한다.")]
        public Rect GaugeRect = new Rect(0.14213f, 0.32184f, 0.78016f, 0.24713f);
        public Color BackColor = new Color32(0x14, 0x12, 0x10, 0xFF);
        public Color FillColor = Color.white;
        public Color DelayColor = new Color32(0xD8, 0xC9, 0xA0, 0xFF);
        public Color NameColor = new Color32(0xE6, 0xDC, 0xC3, 0xFF);
        [Tooltip("평소 프레임 색. 피격 때 FrameFlashColor로 밝아졌다 돌아온다.")]
        public Color FrameColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        public Color FrameFlashColor = Color.white;
        public Color InkColor = new Color32(0x0A, 0x09, 0x08, 0xFF);

        [Header("그로기(태세) 게이지")]
        [Tooltip("태세 채움. Filled(가로, 왼쪽 기준). 배경은 Back 스프라이트를 PostureBackColor로 쓴다.")]
        public Sprite PostureFill;
        [Tooltip("태세가 0이 되어 그로기인 동안 채움 대신 보이는 깨진 모양(흰색 + 알파). 색은 PostureBrokenColor.")]
        public Sprite PostureBroken;
        [Tooltip("프레임 이미지 안에서 태세 게이지 영역 (0~1, 왼쪽 아래 기준). 프레임보다 먼저 그려져 장식이 위를 덮는다.")]
        public Rect PostureRect = new Rect(0.150f, 0.705f, 0.745f, 0.085f);
        public Color PostureBackColor = new Color32(0x14, 0x12, 0x10, 0xFF);
        public Color PostureFillColor = new Color32(0xE8, 0xB8, 0x3A, 0xFF);
        public Color PostureBrokenColor = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
    }

    [Serializable]
    public sealed class FBossHealthBarLayout
    {
        [Tooltip("1920×1080 기준 프레임 폭(px). 높이는 프레임 스프라이트 비율로 정해진다.")]
        [Min(1f)] public float Width = 1100f;
        [Tooltip("화면 아래에서 프레임 아래 끝까지(px). 연계 표식(CombatHud.MarkBottomOffset)과 겹치지 않게 둔다.")]
        public float BottomMargin = 18f;
        public float NameGap = -14f;
        [Tooltip("이름이 시작하는 가로 위치 (프레임 폭 기준 0~1). 정렬 방향은 뷰 프리팹의 글자 정렬을 따른다.")]
        [Range(0f, 1f)] public float NameLeftInset = 0.14724f;
        [Min(1f)] public float NameFontSize = 30f;
        [Min(1f)] public float NameHeight = 36f;
        [Min(0f)] public float SubtitleFontScale = 0.7f;
    }

    [CreateAssetMenu(fileName = "DA_BossHealthBar_", menuName = "ProjectEXO/UI/Boss Health Bar")]
    public sealed class BossHealthBarData : ScriptableObject
    {
        [Tooltip("화면에 보일 보스 이름.")]
        public string DisplayName = "";
        [Tooltip("이름 옆에 작게 붙일 한자 등 (비우면 생략).")]
        public string Subtitle = "";
        [Tooltip("BossHealthBar 컴포넌트가 루트에 있는 UI 프리팹. 이름 폰트는 이 프리팹에서 정한다.")]
        public GameObject ViewPrefab;
        public FBossHealthBarStyle Style = new FBossHealthBarStyle();
        public FBossHealthBarLayout Layout = new FBossHealthBarLayout();
        public FBossHealthBarTiming Timing = FBossHealthBarTiming.Default;
    }
}
