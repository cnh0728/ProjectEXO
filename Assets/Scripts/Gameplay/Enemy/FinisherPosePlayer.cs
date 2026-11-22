using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ProjectEXO.Gameplay
{
    public sealed class FinisherPosePlayer
    {
        private PlayableGraph Graph;
        private AnimationPlayableOutput Output;
        private AnimationClipPlayable ClipPlayable;
        private float Length;
        private float Speed = 1f;
        private float BlendIn;
        private float BlendOut;
        private float Elapsed;
        private float StopAt = -1f;

        public bool bIsPlaying => Graph.IsValid();
        public float CurrentWeight { get; private set; }

        public void Play(Animator Target, AnimationClip Clip, float InSpeed, float InBlendIn, float InBlendOut)
        {
            Dispose();
            if (Target == null || Clip == null)
            {
                return;
            }

            Speed = Mathf.Max(0.05f, InSpeed);
            Length = Clip.length / Speed;
            BlendIn = Mathf.Max(0f, InBlendIn);
            BlendOut = Mathf.Max(0f, InBlendOut);
            Elapsed = 0f;
            StopAt = -1f;

            Graph = PlayableGraph.Create("FinisherPose");
            Graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            ClipPlayable = AnimationClipPlayable.Create(Graph, Clip);
            ClipPlayable.SetApplyFootIK(true);
            ClipPlayable.SetSpeed(Speed);
            Output = AnimationPlayableOutput.Create(Graph, "FinisherPose", Target);
            Output.SetSourcePlayable(ClipPlayable);
            CurrentWeight = Evaluate(0f, Length, BlendIn, BlendOut, -1f);
            Output.SetWeight(CurrentWeight);
            Graph.Play();
        }

        public void Tick(float DeltaTime)
        {
            if (!Graph.IsValid())
            {
                return;
            }

            Elapsed += DeltaTime;
            CurrentWeight = Evaluate(Elapsed, Length, BlendIn, BlendOut, StopAt);
            Output.SetWeight(CurrentWeight);
            bool bClipDone = Elapsed >= Length;
            bool bStopDone = StopAt >= 0f && Elapsed >= StopAt + BlendOut;
            if (bClipDone || bStopDone)
            {
                Dispose();
            }
        }

        public void Stop()
        {
            if (Graph.IsValid() && StopAt < 0f)
            {
                StopAt = Elapsed;
            }
        }

        public void Dispose()
        {
            if (Graph.IsValid())
            {
                Graph.Destroy();
            }

            CurrentWeight = 0f;
        }

        public static float Evaluate(float Elapsed, float Length, float BlendIn, float BlendOut, float StopAt)
        {
            float In = BlendIn > 0f ? Mathf.Clamp01(Elapsed / BlendIn) : 1f;
            float OutStart = Mathf.Max(0f, Length - BlendOut);
            if (StopAt >= 0f && StopAt < OutStart) OutStart = StopAt;
            float Out = BlendOut > 0f ? 1f - Mathf.Clamp01((Elapsed - OutStart) / BlendOut) : (Elapsed >= OutStart && StopAt >= 0f ? 0f : 1f);
            return Mathf.Min(In, Out);
        }
    }
}
