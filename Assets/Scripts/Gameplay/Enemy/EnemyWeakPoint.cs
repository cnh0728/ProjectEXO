using System.Collections.Generic;
using ProjectEXO.Combat.Core;
using ProjectEXO.Combat.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectEXO.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class EnemyWeakPoint : MonoBehaviour
    {
        [Tooltip("본을 찾을 휴머노이드 Animator.")]
        [SerializeField] private Animator BodyAnimator;
        [Tooltip("약점이 빛나는 몸 메시. 같은 뼈를 쓰는 덧씌움 렌더러를 하나씩 만든다. 천(Cloth) 메시는 넣지 않는다.")]
        [SerializeField] private SkinnedMeshRenderer[] GlowTargets = new SkinnedMeshRenderer[0];
        [Tooltip("약점 덧씌움 머티리얼 (ProjectEXO/FX/WeakPointGlow).")]
        [SerializeField] private Material GlowMaterial;

        private static readonly int SegmentStartId = Shader.PropertyToID("_WeakSegA");
        private static readonly int SegmentEndId = Shader.PropertyToID("_WeakSegB");
        private static readonly int RadiusId = Shader.PropertyToID("_WeakRadius");

        private static readonly HumanBodyBones[][] SegmentEnds =
        {
            new[] { HumanBodyBones.Spine },
            new[] { HumanBodyBones.LeftLowerLeg },
            new[] { HumanBodyBones.RightLowerLeg },
            new[] { HumanBodyBones.LeftFoot },
            new[] { HumanBodyBones.RightFoot },
            new[] { HumanBodyBones.LeftToes },
            new[] { HumanBodyBones.RightToes },
            new[] { HumanBodyBones.Chest, HumanBodyBones.Neck },
            new[] { HumanBodyBones.UpperChest, HumanBodyBones.Neck },
            new[] { HumanBodyBones.Head },
            new HumanBodyBones[0],
            new[] { HumanBodyBones.LeftUpperArm },
            new[] { HumanBodyBones.RightUpperArm },
            new[] { HumanBodyBones.LeftLowerArm },
            new[] { HumanBodyBones.RightLowerArm },
            new[] { HumanBodyBones.LeftHand },
            new[] { HumanBodyBones.RightHand },
        };

        private FWeakPointConfig Config;
        private Transform[] Starts = new Transform[0];
        private Transform[] Ends = new Transform[0];
        private readonly List<int> Available = new List<int>(24);
        private readonly List<SkinnedMeshRenderer> Overlays = new List<SkinnedMeshRenderer>(2);
        private MaterialPropertyBlock Block;
        private Transform HitboxTransform;
        private CapsuleCollider Hitbox;
        private int ActiveIndex = WeakPointRules.None;
        private bool bLocalVisible = true;

        public int AvailableCount => Available.Count;
        public int ActiveBoneIndex => ActiveIndex;

        public int GetAvailableBoneIndex(int AvailableSlot)
        {
            return AvailableSlot >= 0 && AvailableSlot < Available.Count ? Available[AvailableSlot] : WeakPointRules.None;
        }

        public int FindAvailableSlot(int BoneIndex)
        {
            return Available.IndexOf(BoneIndex);
        }

        public void Configure(FWeakPointConfig InConfig, Transform OwnerRoot)
        {
            Config = InConfig;
            Available.Clear();
            if (Config == null || !Config.bEnabled)
            {
                SetActive(WeakPointRules.None);
                return;
            }

            if (BodyAnimator == null || !BodyAnimator.isHuman)
            {
                Debug.LogError($"[{nameof(EnemyWeakPoint)}] {name}: 휴머노이드 Animator가 연결되지 않아 약점 부위를 쓸 수 없습니다.", this);
                return;
            }

            HumanBodyBones[] Bones = Config.Bones;
            Starts = new Transform[Bones.Length];
            Ends = new Transform[Bones.Length];
            for (int I = 0; I < Bones.Length; I++)
            {
                Starts[I] = BodyAnimator.GetBoneTransform(Bones[I]);
                Ends[I] = FindSegmentEnd(Bones[I]);
                if (Starts[I] != null)
                {
                    Available.Add(I);
                }
            }

            if (Available.Count == 0)
            {
                Debug.LogError($"[{nameof(EnemyWeakPoint)}] {name}: 약점 후보 본이 모델에 하나도 없습니다.", this);
            }

            BuildOverlays();
            BuildHitbox(OwnerRoot);
            SetActive(ActiveIndex);
        }

        public bool TryGetSegment(int BoneIndex, out Vector3 Start, out Vector3 End)
        {
            Start = End = Vector3.zero;
            if (BoneIndex < 0 || BoneIndex >= Starts.Length || Starts[BoneIndex] == null)
            {
                return false;
            }

            Start = Starts[BoneIndex].position;
            End = Ends[BoneIndex] != null ? Ends[BoneIndex].position : Start;
            return true;
        }

        public bool IsWithin(int BoneIndex, Vector3 Point, float Radius)
        {
            if (!TryGetSegment(BoneIndex, out Vector3 A, out Vector3 B))
            {
                return false;
            }

            return WeakPointRules.DistanceToSegment(Point.x, Point.y, Point.z, A.x, A.y, A.z, B.x, B.y, B.z) <= Radius;
        }

        // shortcut: 장신구의 약점 반지름·지속 시간 보너스는 반영하지 않는다, 표시와 피해가 어긋나 보이면 호스트 확정 메시지로 바꾼다
        public bool IsActivePointHit(Vector3 Point)
        {
            return Config != null && IsWithin(ActiveIndex, Point, Config.HitRadius + Config.HostTolerance);
        }

        public void SetActive(int BoneIndex)
        {
            bool bValid = Config != null && BoneIndex >= 0 && BoneIndex < Starts.Length && Starts[BoneIndex] != null;
            ActiveIndex = bValid ? BoneIndex : WeakPointRules.None;
            ApplyOverlayVisibility();

            if (HitboxTransform != null && HitboxTransform.gameObject.activeSelf != bValid)
            {
                HitboxTransform.gameObject.SetActive(bValid);
            }

            if (bValid)
            {
                UpdatePose();
            }
        }

        public void SetLocalVisible(bool bVisible)
        {
            if (bLocalVisible == bVisible)
            {
                return;
            }

            bLocalVisible = bVisible;
            ApplyOverlayVisibility();
        }

        private void ApplyOverlayVisibility()
        {
            bool bShow = bLocalVisible && ActiveIndex != WeakPointRules.None;
            for (int I = 0; I < Overlays.Count; I++)
            {
                if (Overlays[I] != null && Overlays[I].enabled != bShow)
                {
                    Overlays[I].enabled = bShow;
                }
            }
        }

        private void LateUpdate()
        {
            if (ActiveIndex != WeakPointRules.None)
            {
                UpdatePose();
            }
        }

        private void OnDestroy()
        {
            for (int I = 0; I < Overlays.Count; I++)
            {
                if (Overlays[I] != null)
                {
                    Destroy(Overlays[I].gameObject);
                }
            }

            Overlays.Clear();
        }

        private void UpdatePose()
        {
            if (!TryGetSegment(ActiveIndex, out Vector3 A, out Vector3 B))
            {
                return;
            }

            Block ??= new MaterialPropertyBlock();
            Block.SetVector(SegmentStartId, A);
            Block.SetVector(SegmentEndId, B);
            Block.SetFloat(RadiusId, Config.GlowRadius);
            for (int I = 0; I < Overlays.Count; I++)
            {
                if (Overlays[I] != null)
                {
                    Overlays[I].SetPropertyBlock(Block);
                }
            }

            if (Hitbox == null)
            {
                return;
            }

            Vector3 Axis = B - A;
            float Length = Axis.magnitude;
            HitboxTransform.SetPositionAndRotation((A + B) * 0.5f, Length > 1e-4f ? Quaternion.FromToRotation(Vector3.up, Axis / Length) : Quaternion.identity);
            Vector3 ParentScale = HitboxTransform.parent != null ? HitboxTransform.parent.lossyScale : Vector3.one;
            HitboxTransform.localScale = new Vector3(SafeInverse(ParentScale.x), SafeInverse(ParentScale.y), SafeInverse(ParentScale.z));
            Hitbox.radius = Config.HitRadius;
            Hitbox.height = Length + Config.HitRadius * 2f;
        }

        private Transform FindSegmentEnd(HumanBodyBones Bone)
        {
            int Index = (int)Bone;
            if (Index < 0 || Index >= SegmentEnds.Length)
            {
                return null;
            }

            HumanBodyBones[] Candidates = SegmentEnds[Index];
            for (int I = 0; I < Candidates.Length; I++)
            {
                Transform End = BodyAnimator.GetBoneTransform(Candidates[I]);
                if (End != null)
                {
                    return End;
                }
            }

            return null;
        }

        private void BuildOverlays()
        {
            if (Overlays.Count > 0)
            {
                return;
            }

            if (GlowMaterial == null || GlowTargets == null || GlowTargets.Length == 0)
            {
                Debug.LogError($"[{nameof(EnemyWeakPoint)}] {name}: 약점 머티리얼 또는 빛낼 몸 메시가 비어 있어 약점이 보이지 않습니다 (판정은 동작).", this);
                return;
            }

            for (int I = 0; I < GlowTargets.Length; I++)
            {
                SkinnedMeshRenderer Source = GlowTargets[I];
                if (Source == null || Source.sharedMesh == null)
                {
                    continue;
                }

                GameObject OverlayObject = new GameObject(Source.name + "_WeakPointGlow");
                OverlayObject.layer = Source.gameObject.layer;
                OverlayObject.transform.SetParent(Source.transform.parent, false);
                OverlayObject.transform.SetLocalPositionAndRotation(Source.transform.localPosition, Source.transform.localRotation);
                OverlayObject.transform.localScale = Source.transform.localScale;

                SkinnedMeshRenderer Overlay = OverlayObject.AddComponent<SkinnedMeshRenderer>();
                Overlay.sharedMesh = Source.sharedMesh;
                Overlay.rootBone = Source.rootBone;
                Overlay.bones = Source.bones;
                Overlay.localBounds = Source.localBounds;
                Overlay.updateWhenOffscreen = Source.updateWhenOffscreen;
                Overlay.quality = Source.quality;
                Overlay.shadowCastingMode = ShadowCastingMode.Off;
                Overlay.receiveShadows = false;
                Overlay.lightProbeUsage = LightProbeUsage.Off;
                Overlay.reflectionProbeUsage = ReflectionProbeUsage.Off;
                Overlay.skinnedMotionVectors = false;

                Material[] Materials = new Material[Mathf.Max(1, Source.sharedMesh.subMeshCount)];
                for (int M = 0; M < Materials.Length; M++)
                {
                    Materials[M] = GlowMaterial;
                }

                Overlay.sharedMaterials = Materials;
                Overlay.enabled = false;
                Overlays.Add(Overlay);
            }
        }

        private void BuildHitbox(Transform OwnerRoot)
        {
            if (HitboxTransform != null)
            {
                return;
            }

            GameObject HitboxObject = new GameObject("WeakPointHitbox");
            HitboxObject.layer = gameObject.layer;
            HitboxTransform = HitboxObject.transform;
            HitboxTransform.SetParent(transform, false);
            Hitbox = HitboxObject.AddComponent<CapsuleCollider>();
            Hitbox.isTrigger = true;
            Hitbox.direction = 1;
            Hitbox.radius = Config.HitRadius;
            HitboxObject.AddComponent<Hurtbox>().Configure(ECombatTeam.Enemy, OwnerRoot != null ? OwnerRoot : transform, true);
            HitboxObject.SetActive(false);
        }

        private static float SafeInverse(float Value)
        {
            return Mathf.Abs(Value) > 1e-5f ? 1f / Value : 1f;
        }
    }
}
