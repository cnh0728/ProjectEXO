using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 유지 연출로 적 몸의 머티리얼을 바꾸고, 켜진 순간부터 정한 시간 동안 셰이프키를 움직인다. 각 피어 화면에서만 돈다.
    // 연출 프리팹 루트에 붙이고, 피드백 데이터의 앵커는 뼈 없이 따라가기(bFollow)로 둬야 적 아래에 붙어 몸을 찾는다.
    public sealed class EnemyBodyLookSustain : MonoBehaviour, ISustainedCueVisual
    {
        [Serializable]
        public sealed class FMaterialSwap
        {
            public Material From;
            public Material To;
            [Tooltip("비우면 바로 To로 바꾼다. 섞기 셰이더(_PhaseBlend) 머티리얼을 넣으면 그 사본으로 번지듯 바꾼 뒤 To로 넘어간다.")]
            public Material Blend;
        }

        [Tooltip("몸 렌더러의 머티리얼 칸 중 From인 칸을 To로 바꾼다. 꺼지면 되돌린다.")]
        [SerializeField] private FMaterialSwap[] MaterialSwaps = Array.Empty<FMaterialSwap>();

        [Header("텍스처 번짐")]
        [Tooltip("켜진 뒤 번지기 시작할 때까지(초).")]
        [Min(0f)] [SerializeField] private float BlendDelay = 0.8f;
        [Tooltip("번지는 데 걸리는 시간(초). 끝나면 To 머티리얼로 넘어간다.")]
        [Min(0f)] [SerializeField] private float BlendSeconds = 2.2f;

        [Header("셰이프키 들썩임")]
        [Tooltip("이 메시를 쓰는 렌더러의 셰이프키를 모두 움직인다. 비우면 셰이프키는 건드리지 않는다.")]
        [SerializeField] private Mesh WritheMesh;
        [Tooltip("켜진 뒤 경과 비율(0~1)에 따른 세기(0~1).")]
        [SerializeField] private AnimationCurve WritheCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f));
        [Tooltip("들썩임 전체 길이(초). 보스 페이즈 전환 시간과 맞춘다.")]
        [SerializeField] private float WritheSeconds = 2f;
        [Tooltip("얼굴마다 엇갈려 들썩이는 빠르기(Hz).")]
        [SerializeField] private float WobbleHz = 3f;
        [Tooltip("엇갈림 깊이(0 = 모두 같이, 1 = 완전히 따로).")]
        [Range(0f, 1f)]
        [SerializeField] private float WobbleDepth = 0.4f;

        private readonly List<SkinnedMeshRenderer> Bodies = new List<SkinnedMeshRenderer>(8);
        private readonly List<SkinnedMeshRenderer> Writhers = new List<SkinnedMeshRenderer>(2);
        private readonly List<Material[]> Originals = new List<Material[]>(8);
        private readonly List<Material> BlendInstances = new List<Material>(2);
        private float BeganAt;
        private bool bWrithing;
        private bool bBlending;
        private static readonly int PhaseBlendId = Shader.PropertyToID("_PhaseBlend");

        public Mesh TargetWritheMesh => WritheMesh;
        public float WritheDuration => WritheSeconds;
        public IReadOnlyList<FMaterialSwap> Swaps => MaterialSwaps;
        public float BlendEndSeconds => BlendDelay + BlendSeconds;

        public void BeginSustain()
        {
            CollectBodies();
            Originals.Clear();
            bBlending = BlendSeconds > 0f && HasBlend();
            for (int I = 0; I < Bodies.Count; I++)
            {
                Material[] Before = Bodies[I].sharedMaterials;
                Originals.Add(Before);
                Material[] After = (Material[])Before.Clone();
                bool bChanged = false;
                for (int S = 0; S < After.Length; S++)
                {
                    Material To = bBlending ? BlendFor(After[S]) : SwapFor(After[S]);
                    if (To != null)
                    {
                        After[S] = To;
                        bChanged = true;
                    }
                }

                if (bChanged) Bodies[I].sharedMaterials = After;
            }

            BeganAt = Time.time;
            bWrithing = Writhers.Count > 0 && WritheSeconds > 0f;
            SetBlend(0f);
            enabled = bWrithing || bBlending;
        }

        public void EndSustain()
        {
            for (int I = 0; I < Bodies.Count && I < Originals.Count; I++)
            {
                if (Bodies[I] != null) Bodies[I].sharedMaterials = Originals[I];
            }

            Originals.Clear();
            SetWrithe(0f, 0f);
            bWrithing = false;
            bBlending = false;
            gameObject.SetActive(false);
        }

        private void Update()
        {
            float Since = Time.time - BeganAt;
            if (bWrithing)
            {
                if (Since >= WritheSeconds)
                {
                    SetWrithe(0f, 0f);
                    bWrithing = false;
                }
                else
                {
                    SetWrithe(WritheCurve.Evaluate(Since / WritheSeconds), Since);
                }
            }

            if (bBlending)
            {
                float Ratio = Mathf.Clamp01((Since - BlendDelay) / BlendSeconds);
                SetBlend(Ratio);
                if (Ratio >= 1f) FinishBlend();
            }

            if (!bWrithing && !bBlending) enabled = false;
        }

        private void OnDestroy()
        {
            for (int I = 0; I < BlendInstances.Count; I++)
            {
                if (BlendInstances[I] != null) Destroy(BlendInstances[I]);
            }

            BlendInstances.Clear();
        }

        private bool HasBlend()
        {
            for (int I = 0; I < MaterialSwaps.Length; I++)
            {
                if (MaterialSwaps[I] != null && MaterialSwaps[I].Blend != null) return true;
            }

            return false;
        }

        // 섞는 동안만 사본을 쓰고 끝나면 To로 돌려 평소와 같은 머티리얼로 그린다. 속성 블록 대신 사본이라 SRP Batcher가 유지된다.
        private Material BlendFor(Material Current)
        {
            for (int I = 0; I < MaterialSwaps.Length; I++)
            {
                FMaterialSwap Swap = MaterialSwaps[I];
                if (Swap == null || Swap.From != Current) continue;
                if (Swap.Blend == null) return Swap.To;
                while (BlendInstances.Count <= I) BlendInstances.Add(null);
                if (BlendInstances[I] == null) BlendInstances[I] = new Material(Swap.Blend) { name = Swap.Blend.name + " (Runtime)" };
                return BlendInstances[I];
            }

            return null;
        }

        private void SetBlend(float Ratio)
        {
            for (int I = 0; I < BlendInstances.Count; I++)
            {
                if (BlendInstances[I] != null) BlendInstances[I].SetFloat(PhaseBlendId, Ratio);
            }
        }

        private void FinishBlend()
        {
            bBlending = false;
            for (int R = 0; R < Bodies.Count; R++)
            {
                if (Bodies[R] == null) continue;
                Material[] Mats = Bodies[R].sharedMaterials;
                bool bChanged = false;
                for (int S = 0; S < Mats.Length; S++)
                {
                    int Index = Mats[S] != null ? BlendInstances.IndexOf(Mats[S]) : -1;
                    if (Index < 0 || Index >= MaterialSwaps.Length) continue;
                    Mats[S] = MaterialSwaps[Index].To;
                    bChanged = true;
                }

                if (bChanged) Bodies[R].sharedMaterials = Mats;
            }
        }

        private void SetWrithe(float Strength, float Since)
        {
            for (int R = 0; R < Writhers.Count; R++)
            {
                SkinnedMeshRenderer Target = Writhers[R];
                if (Target == null) continue;
                int Count = Target.sharedMesh.blendShapeCount;
                for (int K = 0; K < Count; K++)
                {
                    // 얼굴마다 위상을 어긋나게 해 한꺼번에 부풀지 않고 꿈틀대게 보인다
                    float Wobble = 1f - WobbleDepth * (0.5f + 0.5f * Mathf.Sin((Since * WobbleHz + K * 0.37f) * Mathf.PI * 2f));
                    Target.SetBlendShapeWeight(K, 100f * Strength * Wobble);
                }
            }
        }

        private Material SwapFor(Material Current)
        {
            for (int I = 0; I < MaterialSwaps.Length; I++)
            {
                if (MaterialSwaps[I] != null && MaterialSwaps[I].From == Current) return MaterialSwaps[I].To;
            }

            return null;
        }

        // 약점 발광 덧씌움도 같은 메시를 쓰므로 함께 들썩이도록 켜질 때마다 다시 모은다
        private void CollectBodies()
        {
            Bodies.Clear();
            Writhers.Clear();
            EnemyAnimatorDriver Driver = GetComponentInParent<EnemyAnimatorDriver>();
            Animator Model = Driver != null ? Driver.Animator : null;
            if (Model == null)
            {
                Debug.LogError($"[{nameof(EnemyBodyLookSustain)}] {name}: 적 아래에 붙지 않아 몸을 찾지 못했습니다. 피드백 데이터의 앵커를 뼈 없이 따라가기로 두세요.", this);
                return;
            }

            Transform Root = Driver.transform;
            foreach (SkinnedMeshRenderer Each in Root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Bodies.Add(Each);
                if (WritheMesh != null && Each.sharedMesh == WritheMesh) Writhers.Add(Each);
            }
        }
    }
}
