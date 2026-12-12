using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    // 엔딩 장면 A의 형제 대역·밝아지는 빛과 엔딩 전체의 소리 (DEC-205). 흐름 관리자가 만들고 레벨을 나갈 때 함께 사라진다
    public sealed class EndingStage : MonoBehaviour
    {
        private static readonly int PoseId = Animator.StringToHash("Pose");
        private static readonly int CycleId = Animator.StringToHash("Cycle");
        private static readonly int MirrorId = Animator.StringToHash("Mirror");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");

        [Header("형제 대역 (형 = 호스트, 아우 = 참가자)")]
        [SerializeField] private Animator Elder;
        [SerializeField] private Animator Younger;
        [SerializeField] private Renderer[] ElderClothes = System.Array.Empty<Renderer>();
        [SerializeField] private Renderer[] YoungerClothes = System.Array.Empty<Renderer>();

        [Header("빛")]
        [Tooltip("장면 A 동안 0에서 프리팹에 적힌 세기까지 밝아지는 조명.")]
        [SerializeField] private Light[] BrightenLights = System.Array.Empty<Light>();
        [Tooltip("붉은 전투 화면색을 걷어 내는 후처리. 조명과 같은 비율로 켜진다.")]
        [SerializeField] private Volume MoodVolume;
        [Tooltip("두 손이 닿는 곳의 흰빛. 마지막 컷에서 하얀 전환과 함께 커진다.")]
        [SerializeField] private Light TouchLight;

        [Header("소리")]
        [SerializeField] private AudioSource MusicSource;
        [SerializeField] private AudioSource AmbienceSource;
        [SerializeField] private AudioSource SfxSource;

        private float[] BaseIntensity;
        private float TouchIntensity;
        private float MusicTarget;
        private float AmbienceTarget;
        private float BlendSeconds;
        private AudioClip NextAmbience;
        private float ElderCycle;
        private float YoungerCycle;
        private int StepCount;

        public void Begin(Color ElderColor, Color YoungerColor)
        {
            Tint(ElderClothes, ElderColor);
            Tint(YoungerClothes, YoungerColor);
            // 손 뻗기는 오른손 동작 하나뿐이라 형은 좌우를 뒤집어 왼손을 쓴다
            Elder.SetBool(MirrorId, true);
            BaseIntensity = new float[BrightenLights.Length];
            for (int I = 0; I < BrightenLights.Length; I++) BaseIntensity[I] = BrightenLights[I].intensity;
            if (TouchLight != null) TouchIntensity = TouchLight.intensity;
            SetBrightness(0f);
            SetTouchLight(0f);
        }

        public void SetCut(in FEndingStageCut Cut, in FEndingWalk Walk, float Elapsed)
        {
            if (Cut.Pose == EEndingPose.Walk)
            {
                Step(Elder, Cut.ElderFrom, Cut.ElderTo, Cut.ElderYaw, Cut.Camera.Seconds, Walk, Walk.ElderSeed, Walk.ElderPhase, Elapsed, ref ElderCycle);
                Step(Younger, Cut.YoungerFrom, Cut.YoungerTo, Cut.YoungerYaw, Cut.Camera.Seconds, Walk, Walk.YoungerSeed, Walk.YoungerPhase, Elapsed, ref YoungerCycle);
                return;
            }

            float T = Cut.Camera.Seconds > 0f ? Mathf.Clamp01(Elapsed / Cut.Camera.Seconds) : 1f;
            Place(Elder, Cut.ElderFrom, Cut.ElderTo, Cut.ElderYaw, Cut.Pose, T);
            Place(Younger, Cut.YoungerFrom, Cut.YoungerTo, Cut.YoungerYaw, Cut.Pose, T);
        }

        public void SetBrightness(float Scale)
        {
            for (int I = 0; BaseIntensity != null && I < BrightenLights.Length; I++) BrightenLights[I].intensity = BaseIntensity[I] * Scale;
            if (MoodVolume != null) MoodVolume.weight = Scale;
        }

        public void SetTouchLight(float Scale)
        {
            if (TouchLight != null) TouchLight.intensity = TouchIntensity * Scale;
        }

        // 그림이 화면을 덮은 뒤에는 무대를 그릴 필요가 없다
        public void HideBodies()
        {
            Elder.gameObject.SetActive(false);
            Younger.gameObject.SetActive(false);
            SetBrightness(0f);
            SetTouchLight(0f);
        }

        public void PlayOneShot(AudioClip Clip, float Volume)
        {
            if (Clip != null) SfxSource.PlayOneShot(Clip, Volume);
        }

        public void StartMusic(AudioClip Clip)
        {
            if (Clip == null) return;
            MusicSource.clip = Clip;
            MusicSource.volume = 0f;
            MusicSource.loop = true;
            MusicSource.Play();
        }

        public void BlendAudio(float MusicVolume, AudioClip Ambience, float AmbienceVolume, float Seconds)
        {
            MusicTarget = MusicVolume;
            NextAmbience = Ambience;
            AmbienceTarget = AmbienceVolume;
            BlendSeconds = Seconds;
        }

        private void Update()
        {
            float Step = BlendSeconds > 0f ? Time.unscaledDeltaTime / BlendSeconds : 1f;
            MusicSource.volume = Mathf.MoveTowards(MusicSource.volume, MusicTarget, Step);
            if (AmbienceSource.clip == NextAmbience)
            {
                AmbienceSource.volume = Mathf.MoveTowards(AmbienceSource.volume, AmbienceTarget, Step);
                return;
            }

            AmbienceSource.volume = Mathf.MoveTowards(AmbienceSource.volume, 0f, Step * 2f);
            if (AmbienceSource.clip != null && AmbienceSource.volume > 0f) return;
            AmbienceSource.clip = NextAmbience;
            AmbienceSource.loop = true;
            if (NextAmbience != null) AmbienceSource.Play();
        }

        private void Step(Animator Body, Vector3 From, Vector3 To, float Yaw, float Seconds, in FEndingWalk Walk, float Seed, float Phase, float Elapsed, ref float LastCycle)
        {
            Vector3 Path = To - From;
            Vector3 Forward = Path.normalized;
            float Travel = Walk.GetTravel(Path.magnitude, Seconds, Elapsed, Seed);
            Body.transform.localPosition = From + Forward * Travel + Vector3.Cross(Vector3.up, Forward) * Walk.GetSway(Elapsed, Seed);
            Body.transform.localRotation = Quaternion.Euler(0f, Yaw + Walk.GetSwayYaw(Elapsed, Seed), 0f);
            float Cycle = Walk.GetCycle(Travel, Phase);
            Body.SetInteger(PoseId, (int)EEndingPose.Walk);
            Body.SetFloat(CycleId, Mathf.Repeat(Cycle, 1f));
            if (Elapsed > 0f && Walk.Footsteps != null && Walk.Footsteps.Length > 0)
            {
                for (int I = Walk.CountContacts(LastCycle, Cycle); I > 0; I--) PlayOneShot(Walk.Footsteps[StepCount++ % Walk.Footsteps.Length], Walk.FootstepVolume);
            }

            LastCycle = Cycle;
        }

        private static void Place(Animator Body, Vector3 From, Vector3 To, float Yaw, EEndingPose Pose, float T)
        {
            Body.transform.localPosition = Vector3.Lerp(From, To, T);
            Body.transform.localRotation = Quaternion.Euler(0f, Yaw, 0f);
            Body.SetInteger(PoseId, (int)Pose);
        }

        private static void Tint(Renderer[] Targets, Color Value)
        {
            MaterialPropertyBlock Block = new MaterialPropertyBlock();
            foreach (Renderer Each in Targets)
            {
                Each.GetPropertyBlock(Block);
                Block.SetColor(TintColorId, Value);
                Each.SetPropertyBlock(Block);
            }
        }
    }
}
