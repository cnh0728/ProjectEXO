using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-14 추가] 개발자 지시 "잡기 예고 — 임시로 빌보드 이미지 띄우기": 패링·가드 불가 공격(<see cref="FEnemyAttackDefinition.bParryable"/> = false)의
    /// 준비 구간(Windup) 동안 적 머리 위에 카메라를 향하는 이미지를 띄운다. 공격 재생은 모든 피어가 하므로(<see cref="EnemyAttackPlayback"/>) 각 피어가 스스로 표시하고 동기화하지 않는다.
    /// 이미지·높이·크기는 <see cref="FEnemyCombatConfig"/>(DA_Enemy_*) 데이터. 이미지가 비어 있으면 아무것도 하지 않는다.
    /// </summary>
    public sealed class EnemyUnparryableWarning : MonoBehaviour
    {
        [SerializeField] private EnemyAttackPlayback Playback;
        [SerializeField] private EnemyBrain Brain;

        private SpriteRenderer Billboard;
        private Camera ViewCamera;

        private void Awake()
        {
            if (Playback == null) Playback = GetComponent<EnemyAttackPlayback>();
            if (Brain == null) Brain = GetComponent<EnemyBrain>();
        }

        private void OnEnable()
        {
            if (Playback != null) Playback.PhaseChanged += OnPhaseChanged;
        }

        private void OnDisable()
        {
            if (Playback != null) Playback.PhaseChanged -= OnPhaseChanged;
            SetVisible(false);
        }

        private void OnPhaseChanged(EEnemyAttackPhase Phase)
        {
            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            SetVisible(Phase == EEnemyAttackPhase.Windup && Attack != null && !Attack.bParryable);
        }

        private void SetVisible(bool bVisible)
        {
            FEnemyCombatConfig Config = Brain != null ? Brain.CombatConfig : null;
            if (bVisible && (Config == null || Config.UnparryableWarningSprite == null))
            {
                return;
            }

            if (bVisible && Billboard == null)
            {
                GameObject Child = new GameObject("UnparryableWarning");
                Child.transform.SetParent(transform, false);
                Billboard = Child.AddComponent<SpriteRenderer>();
            }

            if (Billboard == null)
            {
                return;
            }

            if (bVisible)
            {
                Sprite Image = Config.UnparryableWarningSprite;
                Billboard.sprite = Image;
                Billboard.transform.localPosition = Vector3.up * Config.UnparryableWarningHeight;
                float Longest = Mathf.Max(Image.bounds.size.x, Image.bounds.size.y);
                Billboard.transform.localScale = Vector3.one * (Longest > 0f ? Config.UnparryableWarningSize / Longest : 1f);
                FaceCamera();
            }

            Billboard.gameObject.SetActive(bVisible);
        }

        private void LateUpdate()
        {
            if (Billboard != null && Billboard.gameObject.activeSelf)
            {
                FaceCamera();
            }
        }

        private void FaceCamera()
        {
            if (ViewCamera == null || !ViewCamera.isActiveAndEnabled)
            {
                ViewCamera = Camera.main;
            }

            if (ViewCamera != null)
            {
                Billboard.transform.rotation = ViewCamera.transform.rotation;
            }
        }
    }
}
