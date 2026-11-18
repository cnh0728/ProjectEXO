using UnityEngine;

namespace ProjectEXO.Gameplay
{
    /// <summary>
    /// [2026-11-18 추가] DEC-072: 입자 유지 연출을 끌 때 한꺼번에 사라지지 않게 한다 (개발자 지시 "컷씬에서는 꽃잎이 안 날리는 게 낫다").
    /// 꺼지면 새 입자를 더 내지 않고, 떠 있던 입자가 수명대로 사라진 뒤 스스로 비활성화한다. <see cref="bClearImmediately"/>를 켜면 그 자리에서 바로 지운다.
    /// 다시 켜지면 방출을 재개한다. 유지 연출(<see cref="ISustainedCueVisual"/>)의 입자 프리팹 루트에 붙인다.
    /// </summary>
    public sealed class ParticleSustainStop : MonoBehaviour, ISustainedCueVisual
    {
        [Tooltip("켜면 꺼지는 순간 떠 있던 입자도 바로 지운다. 끄면 남은 입자가 수명대로 사라진다.")]
        [SerializeField] private bool bClearImmediately;

        private ParticleSystem[] Systems;
        private bool bEnding;
        private float DeactivateTime;

        public bool bClearsImmediately => bClearImmediately;

        private void Awake()
        {
            Systems = GetComponentsInChildren<ParticleSystem>(true);
        }

        public void BeginSustain()
        {
            bEnding = false;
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
            DeactivateTime = Time.time + Longest + 0.5f; // 화면 밖에서 계산이 멈춰 입자가 남아 있어도 이 시각에는 끈다
        }

        private void Update()
        {
            if (!bEnding)
            {
                return;
            }

            bool bAlive = Time.time < DeactivateTime;
            for (int I = 0; bAlive && I < Systems.Length; I++)
            {
                if (Systems[I].particleCount > 0)
                {
                    return; // 아직 떠 있는 입자가 있다
                }
            }

            bEnding = false;
            gameObject.SetActive(false);
        }
    }
}
