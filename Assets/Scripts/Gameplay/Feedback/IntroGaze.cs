using System;
using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    public enum EIntroGaze : byte
    {
        Front,
        Rest,
        Speaker,
    }

    public sealed class IntroGaze : MonoBehaviour
    {
        [Serializable]
        private struct FListener
        {
            public Transform Body;
            public Transform Neck;
            public Transform Head;
        }

        private struct FListenerState
        {
            public Vector3 FaceLocal;
            public Vector3 UpLocal;
            public Vector3 From;
            public Vector3 Current;
        }

        [Tooltip("듣는 인물 (형, 아우 순). 뒤쪽일수록 늦게 끄덕인다. 몸은 그대로 두고 목·머리만 돌린다.")]
        [SerializeField] private FListener[] Listeners = Array.Empty<FListener>();
        // shortcut: 말하는 사람이 상궁 하나뿐이라 머리 하나만 받는다, 다른 인물이 말하게 되면 대사별 화자 참조로 바꾼다
        [Tooltip("말하는 사람의 머리 (상궁).")]
        [SerializeField] private Transform SpeakerHead;
        [Tooltip("대사가 없을 때 바라보는 곳 (누운 왕의 얼굴).")]
        [SerializeField] private Transform RestTarget;

        private FIntroGazeConfig Config;
        private FListenerState[] States;
        private EIntroGaze Gaze;
        private float ChangedAt;
        private float NodAt = float.PositiveInfinity;

        public void Begin(FIntroGazeConfig InConfig)
        {
            Config = InConfig;
            States = new FListenerState[Listeners.Length];
            for (int I = 0; I < Listeners.Length; I++)
            {
                // 애니메이션이 돌기 전 기본 자세에서는 얼굴이 몸 정면을 본다
                Quaternion ToLocal = Quaternion.Inverse(Listeners[I].Head.rotation);
                States[I].FaceLocal = ToLocal * Listeners[I].Body.forward;
                States[I].UpLocal = ToLocal * Listeners[I].Body.up;
            }

            Gaze = EIntroGaze.Rest;
            ChangedAt = float.NegativeInfinity;
            NodAt = float.PositiveInfinity;
        }

        public void Look(EIntroGaze Next, float Now)
        {
            if (States == null || Gaze == Next) return;
            for (int I = 0; I < States.Length; I++) States[I].From = States[I].Current;
            Gaze = Next;
            ChangedAt = Now;
            if (Next == EIntroGaze.Front) NodAt = float.PositiveInfinity;
        }

        public void Nod(float Now)
        {
            if (States != null) NodAt = Now + Config.NodDelaySeconds;
        }

        // 애니메이터가 목·머리를 매 프레임 다시 쓰므로 그 뒤에 덮는다
        private void LateUpdate() => Apply(Time.unscaledTime);

        public void Apply(float Now)
        {
            if (States == null) return;
            float Ratio = Config.TurnSeconds > 0f ? Mathf.Clamp01((Now - ChangedAt) / Config.TurnSeconds) : 1f;
            for (int I = 0; I < Listeners.Length; I++)
            {
                FListener Listener = Listeners[I];
                ref FListenerState State = ref States[I];
                Vector3 Wanted = WantedDirection(Listener);
                State.Current = Ratio >= 1f ? Wanted : Vector3.Slerp(State.From, Wanted, Mathf.SmoothStep(0f, 1f, Ratio));

                float NodAngle = NodDegreesAt(Now - NodAt - I * Config.NodStaggerSeconds, Config);
                Vector3 Direction = Quaternion.AngleAxis(NodAngle, Vector3.Cross(Vector3.up, State.Current)) * State.Current;
                BossIntroBodyDirector.ApplyLookAt(Listener.Neck, Listener.Head, State.FaceLocal, State.UpLocal,
                    Listener.Head.position + Direction, 1f, Config.NeckShare);
            }
        }

        public static float NodDegreesAt(float Elapsed, FIntroGazeConfig Config)
        {
            if (Elapsed <= 0f || Elapsed >= Config.NodSeconds * Config.NodCount) return 0f;
            return Config.NodDegrees * 0.5f * (1f - Mathf.Cos(2f * Mathf.PI * Elapsed / Config.NodSeconds));
        }

        private Vector3 WantedDirection(in FListener Listener)
        {
            if (Gaze == EIntroGaze.Front) return Listener.Body.forward;
            Transform Target = Gaze == EIntroGaze.Speaker ? SpeakerHead : RestTarget;
            return (Target.position - Listener.Head.position).normalized;
        }
    }
}
