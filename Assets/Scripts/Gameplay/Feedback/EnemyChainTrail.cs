using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnemyChainTrail : MonoBehaviour
    {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        [Tooltip("트레일을 붙일 끈 끝 본. 보이는 끝(매직클로스 꼬리 끝)을 넣는다. 상모 끈 만들기 도구가 다시 채운다.")]
        [SerializeField] private Transform Tip;
        [Tooltip("빛 머티리얼을 겹쳐 그릴 끈 띠 렌더러. 상모 끈 만들기 도구가 다시 채운다.")]
        [SerializeField] private Renderer Ribbon;

        private EnemyAttackPlayback Playback;
        private FEnemyChainTrailCue Cue;
        private TrailRenderer[] Trails;
        private bool bEmitting;
        private float LingerUntil = -1f;

        private MaterialPropertyBlock GlowBlock;
        private int GlowIndex = -1;
        private float GlowLevel;

        public Transform TipBone => Tip;
        public Renderer RibbonRenderer => Ribbon;
        public bool bIsEmitting => bEmitting;
        public float GlowAmount => GlowLevel;

        private void Awake()
        {
            Playback = GetComponent<EnemyAttackPlayback>();
            EnemyFeedbackPlayer Feedback = GetComponent<EnemyFeedbackPlayer>();
            Cue = Feedback != null && Feedback.FeedbackData != null ? Feedback.FeedbackData.ChainTrail : null;
            if (Cue == null)
            {
                return;
            }

            SetUpTrail();
            SetUpGlow();
            if (Trails == null && GlowIndex < 0)
            {
                Cue = null;
            }
        }

        private void SetUpTrail()
        {
            if (Cue.Prefab == null)
            {
                return;
            }

            if (Tip == null)
            {
                Debug.LogError("[EnemyChainTrail] Tip(끈 끝 본)이 비어 있습니다. 궤적을 그리지 않습니다.", this);
                return;
            }

            GameObject Instance = Instantiate(Cue.Prefab, Tip, false);
            Trails = Instance.GetComponentsInChildren<TrailRenderer>(true);
            SetEmitting(false);
        }

        private void SetUpGlow()
        {
            if (Cue.GlowMaterial == null)
            {
                return;
            }

            if (Ribbon == null)
            {
                Debug.LogError("[EnemyChainTrail] Ribbon(끈 띠 렌더러)이 비어 있습니다. 끈 빛을 그리지 않습니다.", this);
                return;
            }

            // 끈 만들기 도구가 띠를 다시 만들면 프리팹의 추가 슬롯이 사라지므로 실행 중에 붙인다
            Material[] Current = Ribbon.sharedMaterials;
            Material[] Next = new Material[Current.Length + 1];
            Current.CopyTo(Next, 0);
            GlowIndex = Current.Length;
            Next[GlowIndex] = Cue.GlowMaterial;
            Ribbon.sharedMaterials = Next;

            GlowBlock = new MaterialPropertyBlock();
            ApplyGlow(0f);
        }

        private void OnDisable()
        {
            if (Cue == null)
            {
                return;
            }

            SetEmitting(false);
            LingerUntil = -1f;
            if (Trails != null)
            {
                for (int I = 0; I < Trails.Length; I++)
                {
                    Trails[I].Clear();
                }
            }

            if (GlowIndex >= 0)
            {
                ApplyGlow(0f);
            }
        }

        private void LateUpdate()
        {
            if (Cue == null)
            {
                return;
            }

            float Now = Time.time;
            bool bActive = IsWanted();
            if (bActive)
            {
                LingerUntil = Now + Cue.LingerSeconds;
            }

            bool bWant = bActive || Now < LingerUntil;
            if (bWant != bEmitting)
            {
                SetEmitting(bWant);
            }

            if (GlowIndex >= 0)
            {
                float Target = bWant ? 1f : 0f;
                if (GlowLevel != Target)
                {
                    float Step = Time.deltaTime / (bWant ? Cue.GlowFadeIn : Cue.GlowFadeOut);
                    ApplyGlow(Mathf.MoveTowards(GlowLevel, Target, Step));
                }
            }
        }

        private bool IsWanted()
        {
            if (Playback == null || !Playback.bIsPlaying)
            {
                return false;
            }

            FEnemyAttackDefinition Attack = Playback.CurrentAttack;
            if (Attack == null || Attack.ChainMotion == null)
            {
                return false;
            }

            switch (Playback.Phase)
            {
                case EEnemyAttackPhase.Windup: return Cue.bDuringWindup;
                case EEnemyAttackPhase.Active: return Cue.bDuringActive;
                case EEnemyAttackPhase.Recovery: return Cue.bDuringRecovery;
                default: return false;
            }
        }

        private void SetEmitting(bool bOn)
        {
            bEmitting = bOn;
            if (Trails == null)
            {
                return;
            }

            for (int I = 0; I < Trails.Length; I++)
            {
                // 꺼져 있던 동안의 끝 위치에서 새 위치로 줄이 그어지지 않게 켤 때 비운다
                if (bOn) Trails[I].Clear();
                Trails[I].emitting = bOn;
            }
        }

        private void ApplyGlow(float Level)
        {
            GlowLevel = Level;
            GlowBlock.SetFloat(IntensityId, Level);
            Ribbon.SetPropertyBlock(GlowBlock, GlowIndex);
        }
    }
}
