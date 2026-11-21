using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public sealed class WeaponTrailEmitter : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float LingerSeconds = 0.12f;

        private TrailRenderer[] Trails;
        private ParticleSystem[] Particles;
        private WeaponTrace Trace;
        private PlayerCombatController Combat;
        private PlayerAnimatorDriver AnimDriver;
        private bool bEmitting;
        private float LingerUntil = -1f;
        private bool bWasOpen;
        private bool bOrientationPending;
        private Vector3 LastPosition;

        public bool bIsEmitting => bEmitting;

        public float Linger
        {
            get => LingerSeconds;
            set => LingerSeconds = Mathf.Max(0f, value);
        }

        private void Awake()
        {
            Trails = GetComponentsInChildren<TrailRenderer>(true);
            Particles = GetComponentsInChildren<ParticleSystem>(true);
        }

        private void OnEnable()
        {
            FindOwners();
            SetEmitting(false);
        }

        private void OnTransformParentChanged()
        {
            FindOwners();
        }

        private void FindOwners()
        {
            Trace = GetComponentInParent<WeaponTrace>();
            Combat = GetComponentInParent<PlayerCombatController>();
            AnimDriver = GetComponentInParent<PlayerAnimatorDriver>();
        }

        private void LateUpdate()
        {
            bool bOpen = Trace != null && Trace.bIsWindowOpen;
            bool bActive = Combat != null ? Combat.bIsAttacking && IsInTrailRange() : bOpen;
            float Now = Time.time;

            if (bActive) LingerUntil = Now + LingerSeconds;
            bool bWant = bActive || (bEmitting && Now < LingerUntil);

            if (bWant != bEmitting)
            {
                SetEmitting(bWant);
            }
            else if (bOpen && !bWasOpen)
            {
                bOrientationPending = true;
            }

            bWasOpen = bOpen;

            if (bEmitting && bOrientationPending)
            {
                Vector3 Delta = transform.position - LastPosition;
                if (Delta.sqrMagnitude > 1e-8f)
                {
                    bOrientationPending = false;
                    if (Vector3.Dot(Vector3.Cross(Delta, transform.forward), transform.up) < 0f)
                    {
                        transform.Rotate(0f, 180f, 0f, Space.Self);
                    }
                }
            }

            LastPosition = transform.position;
        }

        private bool IsInTrailRange()
        {
            PlayerAnimationSetData Set = AnimDriver != null ? AnimDriver.ActiveSet : null;
            return Set == null || !Set.TryGet(Combat.CurrentActionAnim, out FActionAnimation Entry) || Entry.IsTrailActive(Combat.ActionProgress);
        }

        private void SetEmitting(bool bOn)
        {
            bEmitting = bOn;
            bOrientationPending = bOn;
            LastPosition = transform.position;
            for (int I = 0; I < Trails.Length; I++)
            {
                Trails[I].emitting = bOn;
            }

            for (int I = 0; I < Particles.Length; I++)
            {
                if (bOn) Particles[I].Play(false);
                else Particles[I].Stop(false, ParticleSystemStopBehavior.StopEmitting);
            }
        }
    }
}
