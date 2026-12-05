using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 공격 판정이 붙는 본 체인 (상모 끈·발). 굵기는 모델 모양과 맞춰야 해서 피격 캡슐처럼 프리팹에 둔다.
    public sealed class EnemyStrikeChain : MonoBehaviour
    {
        [Tooltip("뿌리 → 끝 순서의 본. 이웃한 두 본 사이를 캡슐 하나로 판정한다. 본이 1개면 그 본 위치의 구.")]
        [SerializeField] private Transform[] Bones = new Transform[0];
        [Tooltip("뿌리 쪽 판정 반지름(m).")]
        [SerializeField] private float RootRadius = 0.05f;
        [Tooltip("끝 쪽 판정 반지름(m). 상모 끈은 끝으로 갈수록 두꺼운 칼날 모양이라 뿌리보다 크게.")]
        [SerializeField] private float TipRadius = 0.15f;
        [Tooltip("0보다 크면 판정 창 동안 직전 프레임 위치에서 지금 위치까지 이 간격(m)으로 나눠 검사한다. 발차기처럼 빠른 체인이 프레임 사이로 빠지지 않게. 0 = 지금 위치만.")]
        [SerializeField] private float MaxSweepStep = 0f;
        [Tooltip("쓸기 검사를 이 구간 번호(뿌리 = 0)부터만 한다. 끝 쪽만 빠르게 도는 상모 끈은 뿌리 쪽 쓸기가 검사 횟수만 늘린다. 0 = 모든 구간.")]
        [SerializeField, Min(0)] private int SweepFromSegment = 0;

        private Vector3[] PreviousPositions = new Vector3[0];
        private bool bHasPrevious;

        public int BoneCount => Bones != null ? Bones.Length : 0;
        public Transform GetBone(int Index) => Bones[Index];
        public float SweepStep => MaxSweepStep;
        public bool SweepsSegment(int Segment) => Segment >= SweepFromSegment;
        public bool bHasPreviousPositions => bHasPrevious;
        public Vector3 GetPreviousPosition(int Index) => PreviousPositions[Index];

        public void ResetSweep()
        {
            bHasPrevious = false;
        }

        public void StorePositions()
        {
            int Count = BoneCount;
            if (PreviousPositions.Length != Count)
            {
                PreviousPositions = new Vector3[Count];
            }

            for (int I = 0; I < Count; I++)
            {
                if (Bones[I] != null)
                {
                    PreviousPositions[I] = Bones[I].position;
                }
            }

            bHasPrevious = true;
        }

        // shortcut: 한 구간은 두 끝 중 큰 반지름의 캡슐로 본다(본 간격만큼 조금 넓다), 판정이 넓다는 피드백이 오면 구간을 잘게 나눈다.
        public float GetSegmentRadius(int Segment)
        {
            int Count = BoneCount;
            if (Count <= 1)
            {
                return Mathf.Max(RootRadius, TipRadius);
            }

            float T = (float)(Segment + 1) / (Count - 1);
            float Start = Mathf.Lerp(RootRadius, TipRadius, (float)Segment / (Count - 1));
            return Mathf.Max(Start, Mathf.Lerp(RootRadius, TipRadius, T));
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.8f);
            for (int I = 0; I < BoneCount; I++)
            {
                if (Bones[I] == null)
                {
                    continue;
                }

                Gizmos.DrawWireSphere(Bones[I].position, GetSegmentRadius(Mathf.Min(I, Mathf.Max(0, BoneCount - 2))));
                if (I + 1 < BoneCount && Bones[I + 1] != null)
                {
                    Gizmos.DrawLine(Bones[I].position, Bones[I + 1].position);
                }
            }
        }
    }
}
