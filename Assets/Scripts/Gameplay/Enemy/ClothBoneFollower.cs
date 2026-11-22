using System;
using UnityEngine;

namespace ProjectEXO.Gameplay
{
    [DefaultExecutionOrder(1000)]
    public sealed class ClothBoneFollower : MonoBehaviour
    {
        [Tooltip("뼈 위치로 만든 계산용 천 (화면에 그리지 않는다).")]
        [SerializeField] private Cloth ProxyCloth;
        [Tooltip("천 점 순서와 같은 순서의 뼈 줄. 줄마다 점은 뼈 수 + 1개(끝 연장점). 같은 부모·같은 길이로 이어진 줄은 한 장의 천(띠)으로 본다.")]
        [SerializeField] private FSpringChainBones[] Chains = Array.Empty<FSpringChainBones>();
        [SerializeField, Range(0f, 1f)] private float Weight = 1f;
        [Tooltip("천 폭 방향(띠의 양 끝 줄 사이)에 맞춰 뼈의 비틀림을 바로잡는 정도. 0 = 끔(끈처럼 꼬일 수 있음).")]
        [SerializeField, Range(0f, 1f)] private float TwistWeight = 1f;

        private Transform[][] Bones;
        private Quaternion[][] RestLocal;
        private Vector3[][] TipLocal;
        private Vector3[][] WidthLocal;
        private int[] FirstPoint;
        private int[] EdgeA;
        private int[] EdgeC;
        private Vector3[] WorldPoints = Array.Empty<Vector3>();
        private bool bIsReady;

        public Cloth Cloth => ProxyCloth;
        public FSpringChainBones[] ChainBones => Chains;
        public bool bReady => bIsReady;

        public static int PointCount(FSpringChainBones[] InChains)
        {
            int Count = 0;
            foreach (FSpringChainBones Chain in InChains) Count += Chain.Bones.Length + 1;
            return Count;
        }

        public static Vector3 TipPointOf(Transform[] ChainBones, int Index)
        {
            if (Index < ChainBones.Length) return ChainBones[Index].position;
            Transform Last = ChainBones[ChainBones.Length - 1];
            Transform Before = ChainBones[Mathf.Max(0, ChainBones.Length - 2)];
            return Last.position + (Last.position - Before.position);
        }

        public static bool IsSameStrip(FSpringChainBones[] InChains, int A, int B)
        {
            Transform[] First = InChains[A].Bones;
            Transform[] Second = InChains[B].Bones;
            return First.Length > 0 && First.Length == Second.Length && First[0] != null && Second[0] != null && First[0].parent == Second[0].parent;
        }

        public static void StripEdges(FSpringChainBones[] InChains, int Chain, out int First, out int Last)
        {
            First = Chain;
            while (First > 0 && IsSameStrip(InChains, First - 1, Chain)) First--;
            Last = Chain;
            while (Last < InChains.Length - 1 && IsSameStrip(InChains, Last + 1, Chain)) Last++;
        }

        public static Vector3 StripWidthAt(Vector3[] Points, int EdgeAFirst, int EdgeCFirst, int Index)
        {
            return Points[EdgeCFirst + Index] + Points[EdgeCFirst + Index + 1] - Points[EdgeAFirst + Index] - Points[EdgeAFirst + Index + 1];
        }

        public static void Solve(Transform[] ChainBones, Quaternion[] Rest, Vector3[] Tip, Vector3[] Points, int First, float InWeight)
        {
            Solve(ChainBones, Rest, Tip, null, Points, First, -1, -1, InWeight, 0f);
        }

        public static void Solve(Transform[] ChainBones, Quaternion[] Rest, Vector3[] Tip, Vector3[] Width, Vector3[] Points, int First, int EdgeAFirst, int EdgeCFirst, float InWeight, float InTwistWeight)
        {
            bool bTwist = Width != null && InTwistWeight > 0f && EdgeAFirst >= 0 && EdgeCFirst >= 0 && EdgeAFirst != EdgeCFirst;
            for (int B = 0; B < ChainBones.Length; B++) ChainBones[B].localRotation = Rest[B];
            for (int B = 0; B < ChainBones.Length; B++)
            {
                Transform Bone = ChainBones[B];
                Vector3 Current = Bone.TransformPoint(Tip[B]) - Bone.position;
                Vector3 Wanted = Points[First + B + 1] - Bone.position;
                if (Current.sqrMagnitude < 1e-10f || Wanted.sqrMagnitude < 1e-10f) continue;
                Quaternion Solved = Quaternion.FromToRotation(Current, Wanted) * Bone.rotation;
                if (bTwist)
                {
                    Vector3 Axis = Wanted.normalized;
                    Vector3 Have = Vector3.ProjectOnPlane(Solved * Width[B], Axis);
                    Vector3 Want = Vector3.ProjectOnPlane(StripWidthAt(Points, EdgeAFirst, EdgeCFirst, B), Axis);
                    if (Have.sqrMagnitude > 1e-10f && Want.sqrMagnitude > 1e-10f)
                    {
                        Quaternion Roll = Quaternion.FromToRotation(Have, Want);
                        Solved = (InTwistWeight >= 1f ? Roll : Quaternion.Slerp(Quaternion.identity, Roll, InTwistWeight)) * Solved;
                    }
                }

                Bone.rotation = InWeight >= 1f ? Solved : Quaternion.Slerp(Bone.rotation, Solved, InWeight);
            }
        }

        public static Vector3[] RestWidthLocal(Transform[] ChainBones, Transform[] EdgeABones, Transform[] EdgeCBones)
        {
            var Width = new Vector3[ChainBones.Length];
            for (int B = 0; B < ChainBones.Length; B++)
            {
                Vector3 World = TipPointOf(EdgeCBones, B) + TipPointOf(EdgeCBones, B + 1) - TipPointOf(EdgeABones, B) - TipPointOf(EdgeABones, B + 1);
                Width[B] = ChainBones[B].InverseTransformDirection(World);
            }

            return Width;
        }

        private void Awake()
        {
            bIsReady = Build();
        }

        private bool Build()
        {
            if (ProxyCloth == null || Chains.Length == 0)
            {
                Debug.LogError($"[{nameof(ClothBoneFollower)}] {name}: 계산용 천 또는 뼈 줄이 비어 있어 따라가기를 끕니다.", this);
                return false;
            }

            int Total = PointCount(Chains);
            if (ProxyCloth.coefficients.Length != Total)
            {
                Debug.LogError($"[{nameof(ClothBoneFollower)}] {name}: 천 점 {ProxyCloth.coefficients.Length}개와 뼈 줄 점 {Total}개가 다릅니다. 계산용 천을 다시 만들어 주세요.", this);
                return false;
            }

            Bones = new Transform[Chains.Length][];
            RestLocal = new Quaternion[Chains.Length][];
            TipLocal = new Vector3[Chains.Length][];
            WidthLocal = new Vector3[Chains.Length][];
            FirstPoint = new int[Chains.Length];
            EdgeA = new int[Chains.Length];
            EdgeC = new int[Chains.Length];
            WorldPoints = new Vector3[Total];
            int Next = 0;
            for (int C = 0; C < Chains.Length; C++)
            {
                Transform[] ChainBones = Chains[C].Bones;
                for (int B = 0; B < ChainBones.Length; B++)
                {
                    if (ChainBones[B] == null)
                    {
                        Debug.LogError($"[{nameof(ClothBoneFollower)}] {name}: 줄 {C}의 뼈 {B}가 비어 있습니다.", this);
                        return false;
                    }
                }

                Bones[C] = ChainBones;
                RestLocal[C] = new Quaternion[ChainBones.Length];
                TipLocal[C] = new Vector3[ChainBones.Length];
                FirstPoint[C] = Next;
                for (int B = 0; B < ChainBones.Length; B++)
                {
                    RestLocal[C][B] = ChainBones[B].localRotation;
                    TipLocal[C][B] = ChainBones[B].InverseTransformPoint(TipPointOf(ChainBones, B + 1));
                }

                Next += ChainBones.Length + 1;
            }

            for (int C = 0; C < Chains.Length; C++)
            {
                StripEdges(Chains, C, out int First, out int Last);
                EdgeA[C] = FirstPoint[First];
                EdgeC[C] = FirstPoint[Last];
                WidthLocal[C] = First != Last ? RestWidthLocal(Chains[C].Bones, Chains[First].Bones, Chains[Last].Bones) : null;
            }

            return true;
        }

        private void LateUpdate()
        {
            if (!bIsReady) return;
            Vector3[] Local = ProxyCloth.vertices;
            if (Local.Length != WorldPoints.Length) return;
            Transform Space = ProxyCloth.transform;
            Vector3 Origin = Space.position;
            Quaternion Rotation = Space.rotation;
            for (int I = 0; I < Local.Length; I++) WorldPoints[I] = Origin + Rotation * Local[I];
            for (int C = 0; C < Bones.Length; C++) Solve(Bones[C], RestLocal[C], TipLocal[C], WidthLocal[C], WorldPoints, FirstPoint[C], EdgeA[C], EdgeC[C], Weight, TwistWeight);
        }
    }
}
