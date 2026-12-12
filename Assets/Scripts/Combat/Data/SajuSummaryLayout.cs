using System;
using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    // Positions are top-left offsets (pixels, down is +) from the block's origin; the status screen mirrors glyphs and weapon for the partner panel.
    [Serializable]
    public sealed class FSajuSummaryLayout
    {
        [Header("명식 여덟 글자 (시·일·월·연, 위 천간 / 아래 지지)")]
        public Vector2 GlyphPosition = new Vector2(19f, 114f);
        [Min(1f)] public float GlyphCellSize = 67f;
        public Vector2 GlyphGap = new Vector2(10.67f, 12f);
        [Min(1f)] public float GlyphFontSize = 36f;
        [Min(1f)] public float GlyphReadingFontSize = 14f;

        [Header("무기 슬롯")]
        public Vector2 WeaponPosition = new Vector2(347f, 148f);
        [Min(1f)] public float WeaponSize = 82f;

        [Header("아이템 슬롯 (장신구)")]
        public Vector2 AccessoryPosition = new Vector2(0f, 295f);
        [Min(1f)] public float AccessoryCellSize = 80f;
        [Min(0f)] public float AccessoryGap = 12f;
        [Tooltip("항상 그리는 칸 수. 열린 칸 밖은 자물쇠 (UI 명세서 10-4 INV_E04).")]
        [Min(1)] public int AccessoryCount = 3;

        [Header("오행 배율 막대 (木 火 土 金 水)")]
        public Vector2 BarsPosition = new Vector2(8f, 558f);
        [Min(1f)] public float BarRowStep = 50f;
        [Min(1f)] public float HanjaWidth = 24f;
        [Min(1f)] public float HanjaFontSize = 24f;
        [Tooltip("한자 왼쪽에서 막대 왼쪽까지.")]
        [Min(0f)] public float BarOffsetX = 48f;
        public Vector2 BarSize = new Vector2(333f, 17f);
        [Tooltip("한자 왼쪽에서 수치 왼쪽까지.")]
        [Min(0f)] public float ValueOffsetX = 392f;
        [Min(1f)] public float ValueWidth = 56f;
        [Min(1f)] public float ValueFontSize = 22f;
    }

    [Serializable]
    public sealed class FSajuSummaryStyle
    {
        [Tooltip("칸 테두리 (흰색 9분할, 색은 아래 값으로 틴트).")]
        public Sprite CellSprite;
        public Color CellFrameColor = new Color32(0xE8, 0xDF, 0xCC, 0x8C);
        public Color CellBackColor = new Color32(0x14, 0x12, 0x11, 0x99);
        public Color GlyphReadingColor = new Color32(0x9C, 0x93, 0x85, 0xFF);
        public Sprite LockSprite;
        public Vector2 LockSize = new Vector2(24f, 24f);
        public Color LockColor = new Color32(0xE8, 0xDF, 0xCC, 0x8C);
        public Color EmptyTextColor = new Color32(0xB6, 0xA5, 0x8B, 0xFF);
        [Min(1f)] public float EmptyFontSize = 16f;

        [Header("오행 막대")]
        public FBrushBarStyle Brush = new FBrushBarStyle();
        public Color BarTrackColor = new Color32(0x8A, 0x84, 0x7B, 0x80);
        [Tooltip("장비로 오른 부분 = 오행 색에 이 불투명도 (진한 부분은 그대로 오행 색).")]
        [Range(0f, 1f)] public float BonusAlpha = 0.45f;
        [Tooltip("장비로 내려간 부분(상극 대가)에 까는 빗금. 붓획 그림이 있으면 대신 마른 붓 자국을 쓴다.")]
        public Sprite LossHatchSprite;
        public Color LossColor = new Color32(0x3A, 0x33, 0x2D, 0xFF);
        [Tooltip("주스킬 막대 테두리 색.")]
        public Color PrimaryOutlineColor = new Color32(0xF2, 0xC9, 0x4C, 0xFF);
        [Tooltip("붓선 테두리 그림이 없을 때의 직선 굵기.")]
        [Min(0f)] public float PrimaryOutlineWidth = 3f;
        [Tooltip("막대가 바뀔 때 새 길이까지 가는 시간 (명세: 막대 갱신 애니메이션).")]
        [Min(0f)] public float BarTweenSeconds = 0.25f;
    }
}
