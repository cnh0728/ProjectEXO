using ProjectEXO.Combat.Data;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 페이즈 전환 유지 연출(EEnemySustain.PhaseChange)로 켜지는 무대 연출. 동기화되는 상태 값으로만 켜지므로 네트워크 메시지가 없다.
    // 연출 프리팹 루트에 붙이고, 피드백 데이터의 앵커는 뼈 없이 따라가기(bFollow)로 둬야 적 아래에 붙어 보스를 찾는다.
    [DefaultExecutionOrder(100)] // 카메라가 이번 프레임 자세를 정한 뒤에 화면 판을 붙인다
    public sealed class BossPhaseSetPieceSustain : MonoBehaviour, ISustainedCueVisual
    {
        [SerializeField] private BossPhaseSetPieceData Data;
        [Tooltip("화면 덮기(화이트아웃)용 판. 이 프리팹 안에 두고 그림자·빛 받기 없는 투명 Unlit 재질을 쓴다. 매 프레임 카메라 바로 앞으로 옮긴다.")]
        [SerializeField] private MeshRenderer WashQuad;

        private EnemyBrain Brain;
        private Transform BossRoot;
        private Transform FxRoot;
        private GameObject[] Instances = System.Array.Empty<GameObject>();
        private AudioSource[] Voices = System.Array.Empty<AudioSource>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private MaterialPropertyBlock WashBlock;
        private Camera ViewCamera;
        private Vector3 BeganPosition;
        private Quaternion BeganRotation = Quaternion.identity;
        private float BeganAt;
        private int NextEvent;
        private int NextVoice;
        private bool bRunning;

        public BossPhaseSetPieceData SetPieceData => Data;
        public bool bIsRunning => bRunning;
        public int FiredCount => NextEvent;

        public void BeginSustain()
        {
            FBossSetPieceConfig Cfg = Data != null ? Data.Config : null;
            EnemyAnimatorDriver Driver = GetComponentInParent<EnemyAnimatorDriver>();
            if (Cfg == null || Driver == null)
            {
                Debug.LogError($"[{nameof(BossPhaseSetPieceSustain)}] {name}: 무대 연출 데이터가 비었거나 적 아래에 붙지 않았습니다.", this);
                return;
            }

            if (bRunning) return;
            BossRoot = Driver.transform;
            Brain = Driver.GetComponentInParent<EnemyBrain>();
            BeganPosition = BossRoot.position;
            BeganRotation = Quaternion.Euler(0f, BossRoot.eulerAngles.y, 0f);
            EnsurePool(Cfg);
            BeganAt = Time.time;
            NextEvent = 0;
            bRunning = true;
            SetWash(0f, Cfg.Wash.Color);
        }

        public void EndSustain()
        {
            Stop();
            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            Stop();
        }

        private void OnDestroy()
        {
            // 보스가 순간이동해도 연출이 제자리에 남도록 보스 밖에 둔 묶음이라 함께 지운다
            if (FxRoot != null) Destroy(FxRoot.gameObject);
        }

        private void Stop()
        {
            if (!bRunning) return;
            bRunning = false;
            for (int I = 0; I < Instances.Length; I++)
            {
                if (Instances[I] != null) Instances[I].SetActive(false);
            }

            for (int I = 0; I < Voices.Length; I++)
            {
                if (Voices[I] != null) Voices[I].Stop();
            }

            SetWash(0f, Color.clear);
        }

        private void EnsurePool(FBossSetPieceConfig Cfg)
        {
            if (FxRoot == null)
            {
                FxRoot = new GameObject($"{name}_Fx").transform;
            }

            if (Instances.Length != Cfg.Events.Length)
            {
                Instances = new GameObject[Cfg.Events.Length];
                for (int I = 0; I < Cfg.Events.Length; I++)
                {
                    GameObject Prefab = Cfg.Events[I] != null ? Cfg.Events[I].Prefab : null;
                    if (Prefab == null) continue;
                    Instances[I] = Instantiate(Prefab, FxRoot);
                    Instances[I].name = Prefab.name;
                    Instances[I].SetActive(false);
                }
            }

            int VoiceCount = Mathf.Max(1, Cfg.MaxVoices);
            if (Voices.Length != VoiceCount)
            {
                Voices = new AudioSource[VoiceCount];
                for (int I = 0; I < VoiceCount; I++)
                {
                    GameObject Go = new GameObject($"Voice{I}");
                    Go.transform.SetParent(FxRoot, false);
                    Voices[I] = Go.AddComponent<AudioSource>();
                    Voices[I].playOnAwake = false;
                    Voices[I].rolloffMode = AudioRolloffMode.Linear;
                }
            }

            if (WashQuad != null)
            {
                WashBlock ??= new MaterialPropertyBlock();
                WashQuad.transform.SetParent(FxRoot, false);
            }
        }

        private void Update()
        {
            if (!bRunning)
            {
                return;
            }

            FBossSetPieceConfig Cfg = Data.Config;
            float Elapsed = Time.time - BeganAt;
            // 구역은 쏠 때 찾는다 — 호스트가 같은 프레임 늦게 전환 단계를 넣어도 어긋나지 않게
            while (NextEvent < Cfg.Events.Length && Cfg.Events[NextEvent] != null && Cfg.Events[NextEvent].StartSeconds <= Elapsed)
            {
                Fire(NextEvent, Cfg.Events[NextEvent]);
                NextEvent++;
            }

            SetWash(Cfg.Wash.GetAlpha(Elapsed), Cfg.Wash.Color);
        }

        private void LateUpdate()
        {
            if (!bRunning || WashQuad == null || !WashQuad.enabled)
            {
                return;
            }

            if (ViewCamera == null) ViewCamera = Camera.main;
            if (ViewCamera == null) return;
            // 컷 카메라 자세는 각 LateUpdate에서 정해지므로 Camera.onPreCull 대신 근접면 바로 뒤에 화면보다 크게 깐다
            Transform View = ViewCamera.transform;
            float Distance = ViewCamera.nearClipPlane * 1.5f;
            float Height = 2f * Distance * Mathf.Tan(ViewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.2f;
            WashQuad.transform.SetPositionAndRotation(View.position + View.forward * Distance, View.rotation);
            WashQuad.transform.localScale = new Vector3(Height * ViewCamera.aspect, Height, 1f);
        }

        private void Fire(int Index, FBossSetPieceEvent Event)
        {
            if (!TryResolveFrame(Event.Anchor, out Vector3 Origin, out Quaternion Basis))
            {
                Debug.LogError($"[{nameof(BossPhaseSetPieceSustain)}] {name}: '{Event.Note}'의 기준 구역을 찾지 못해 건너뜁니다.", this);
                return;
            }

            Vector3 Position = Origin + Basis * Event.Offset;
            Quaternion Rotation = Basis * Quaternion.Euler(0f, Event.YawDegrees, 0f);
            GameObject Instance = Instances[Index];
            if (Instance != null)
            {
                Instance.SetActive(false); // 다시 켜야 파티클이 처음부터 재생된다
                Instance.transform.SetPositionAndRotation(Position, Rotation);
                Instance.SetActive(true);
            }

            if (Event.Clip != null)
            {
                AudioSource Voice = Voices[NextVoice];
                NextVoice = (NextVoice + 1) % Voices.Length;
                Voice.transform.position = Position;
                Voice.clip = Event.Clip;
                Voice.volume = Event.Volume;
                Voice.spatialBlend = Event.SpatialBlend;
                Voice.maxDistance = Event.MaxDistance;
                Voice.Play();
            }
        }

        private bool TryResolveFrame(EBossSetPieceAnchor Anchor, out Vector3 Origin, out Quaternion Basis)
        {
            Origin = BeganPosition;
            Basis = BeganRotation;
            if (Anchor == EBossSetPieceAnchor.Boss)
            {
                return true;
            }

            BossArena Arena = Brain == null ? null
                : Anchor == EBossSetPieceAnchor.LeavingArena ? Brain.PhaseCutLeavingArena : Brain.PhaseCutEnteringArena;
            if (Arena == null)
            {
                return false;
            }

            Origin = Arena.transform.position;
            Basis = Arena.transform.rotation;
            return true;
        }

        private void SetWash(float Alpha, Color Tint)
        {
            if (WashQuad == null)
            {
                return;
            }

            bool bVisible = Alpha > 0.001f;
            if (WashQuad.enabled != bVisible) WashQuad.enabled = bVisible; // 안 보일 때는 그리기 0
            if (!bVisible || WashBlock == null) return;
            Tint.a = Alpha;
            WashBlock.SetColor(BaseColorId, Tint);
            WashQuad.SetPropertyBlock(WashBlock);
        }
    }
}
