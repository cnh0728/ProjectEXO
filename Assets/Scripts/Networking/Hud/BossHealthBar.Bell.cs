using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectEXO.Networking.Hud
{
    public sealed partial class BossHealthBar
    {
        private readonly BellSwing Swing = new BellSwing();
        private Image BellImage;
        private FBossHealthBarBell Bell;
        private float BellTickTime;

        public float BellAngle => Swing.Angle;
        public bool bHasBell => BellImage != null && BellImage.enabled;

        public void RingForAttack()
        {
            if (Bell != null) RingBell(Bell.Swing.AttackKickDegrees);
        }

        private void RingForHit()
        {
            if (Bell != null) RingBell(Bell.Swing.HitKickDegrees);
        }

        private void RingBell(float Degrees)
        {
            if (!bHasBell || Phase != EPhase.Visible)
            {
                return;
            }

            if (!Swing.bIsSwinging)
            {
                BellTickTime = Now;
            }

            Swing.Kick(Degrees);
            Wake();
        }

        private void ApplyBellStyle()
        {
            Bell = Data != null ? Data.Bell : null;
            bool bShow = Bell != null && Bell.Sprite != null;
            if (bShow && BellImage == null && FrameImage != null)
            {
                BellImage = CreateStretchImage((RectTransform)FrameImage.transform.parent, "Bell");
                BellImage.transform.SetSiblingIndex(FrameImage.transform.GetSiblingIndex() + 1);
            }

            if (BellImage == null)
            {
                return;
            }

            BellImage.enabled = bShow;
            if (!bShow)
            {
                return;
            }

            Swing.Configure(Bell.Swing);
            BellImage.sprite = Bell.Sprite;
            RectTransform Rect = BellImage.rectTransform;
            Rect.anchorMin = Bell.Anchor;
            Rect.anchorMax = Bell.Anchor;
            Rect.pivot = Bell.Pivot;
            Rect.anchoredPosition = Vector2.zero;
            Rect.sizeDelta = new Vector2(Bell.Height * Bell.Sprite.rect.width / Bell.Sprite.rect.height, Bell.Height);
            ApplyBellAngle();
        }

        private bool TickBell(float T)
        {
            if (!Swing.bIsSwinging)
            {
                return false;
            }

            bool bMoving = Swing.Tick(T - BellTickTime);
            BellTickTime = T;
            ApplyBellAngle();
            return bMoving;
        }

        private void ResetBell()
        {
            Swing.Reset();
            ApplyBellAngle();
        }

        private void ApplyBellAngle()
        {
            if (BellImage != null) BellImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Swing.Angle);
        }
    }
}
