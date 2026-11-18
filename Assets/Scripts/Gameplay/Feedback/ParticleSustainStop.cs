using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-072: 입자 유지 연출을 끌 때 한꺼번에 사라지지 않게 한다 (개발자 지시 "컷씬에서는 꽃잎이 안 날리는 게 낫다").
    /// 꺼지면 새 입자를 더 내지 않고, 떠 있던 입자가 수명대로 사라진 뒤 스스로 비활성화한다. <see cref="bClearImmediately"/>를 켜면 그 자리에서 바로 지운다.
    /// 다시 켜지면 방출을 재개한다. 유지 연출(<see cref="ISustainedCueVisual"/>)의 입자 프리팹 루트에 붙인다.
    /// [2026-11-18 변경] <see cref="FadeOutSeconds"/>: 수명이 긴 입자(넓은 안개)를 꺼진 뒤 오래 그리지 않도록, 정한 시간에 걸쳐 투명하게 만든 뒤 지운다.
    /// </summary>
    public sealed class ParticleSustainStop : MonoBehaviour, ISustainedCueVisual
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [Tooltip("켜면 꺼지는 순간 떠 있던 입자도 바로 지운다. 끄면 남은 입자가 수명대로 사라진다.")]
        [SerializeField] private bool bClearImmediately;
        // [2026-11-18 추가] 개발자 지시 "실제로 플레이할 때는 안개를 치우는 게 최적화에 좋다"
        [Tooltip("0보다 크면 꺼질 때 떠 있던 입자를 수명과 관계없이 이 시간(초)에 걸쳐 투명하게 만든 뒤 지운다. 0 = 수명대로 사라질 때까지 둔다.")]
        [SerializeField] private float FadeOutSeconds;

        private ParticleSystem[] Systems;
        private ParticleSystemRenderer[] Renderers;
        private MaterialPropertyBlock Block;
        private bool bEnding;
        private bool bFaded;
        private float EndStartTime;
        private float DeactivateTime;

        public bool bClearsImmediately => bClearImmediately;
        public float FadeOutDuration => FadeOutSeconds;

        private void Awake()
        {
            Systems = GetComponentsInChildren<ParticleSystem>(true);
            Renderers = GetComponentsInChildren<ParticleSystemRenderer>(true);
        }

        public void BeginSustain()
        {
            bEnding = false;
            if (bFaded) SetFade(1f); // [2026-11-18 추가] 걷히던 도중에 다시 켜지면 원래 투명도로
            for (int I = 0; I < Systems.Length; I++)
            {
                Systems[I].Play(false);
            }
        }

        public void EndSustain()
        {
            if (bClearImmediately)
            {
                bEnding = false;
                gameObject.SetActive(false);
                return;
            }

            float Longest = 0f;
            for (int I = 0; I < Systems.Length; I++)
            {
                Systems[I].Stop(false, ParticleSystemStopBehavior.StopEmitting);
                Longest = Mathf.Max(Longest, Systems[I].main.startLifetime.constantMax);
            }

            bEnding = true;
            EndStartTime = Time.time;
            // [2026-11-18 변경] 걷히는 시간이 정해져 있으면 그 시각에 끈다 (수명이 길어도 기다리지 않는다)
            DeactivateTime = FadeOutSeconds > 0f
                ? Time.time + FadeOutSeconds
                : Time.time + Longest + 0.5f; // 화면 밖에서 계산이 멈춰 입자가 남아 있어도 이 시각에는 끈다
        }

        private void Update()
        {
            if (!bEnding)
            {
                return;
            }

            bool bAlive = Time.time < DeactivateTime;
            if (FadeOutSeconds > 0f && bAlive)
            {
                SetFade(1f - Mathf.Clamp01((Time.time - EndStartTime) / FadeOutSeconds));
            }

            for (int I = 0; bAlive && I < Systems.Length; I++)
            {
                if (Systems[I].particleCount > 0)
                {
                    return; // 아직 떠 있는 입자가 있다
                }
            }

            bEnding = false;
            if (bFaded)
            {
                // [2026-11-18 추가] 다 걷혔으면 남은 입자를 지우고 투명도를 되돌려 둔다 (다음에 켜질 때 처음부터)
                for (int I = 0; I < Systems.Length; I++)
                {
                    Systems[I].Clear(false);
                }

                SetFade(1f);
            }

            gameObject.SetActive(false);
        }

        /// <summary>[2026-11-18 추가] 입자 전체의 투명도 배율. 머티리얼 에셋은 건드리지 않는다 (렌더러별 속성 블록).</summary>
        private void SetFade(float Alpha)
        {
            for (int I = 0; I < Renderers.Length; I++)
            {
                ParticleSystemRenderer Target = Renderers[I];
                if (Alpha >= 1f)
                {
                    Target.SetPropertyBlock(null);
                    continue;
                }

                Material Shared = Target.sharedMaterial;
                if (Shared == null || !Shared.HasProperty(BaseColorId))
                {
                    continue;
                }

                if (Block == null) Block = new MaterialPropertyBlock();
                Color Tint = Shared.GetColor(BaseColorId);
                Tint.a *= Alpha;
                Block.SetColor(BaseColorId, Tint);
                Target.SetPropertyBlock(Block);
            }

            bFaded = Alpha < 1f;
        }
    }
}
