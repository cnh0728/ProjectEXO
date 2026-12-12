using UnityEngine;

namespace ProjectEXO.Gameplay
{
    // 화면 기준 캐릭터 왼쪽을 따라다니는 오행주머니. 몸 기준이면 카메라를 보고 설 때 기력 원과 반대쪽으로 간다. 끈은 늘 전체 길이로 흔들리고, 보이는 길이만 체력 비율로 자른다.
    [DefaultExecutionOrder(100)]
    public sealed class HealthPouch : MonoBehaviour
    {
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
        private static readonly int FillId = Shader.PropertyToID("_Fill");

        [SerializeField] private GameObject Visual;
        [SerializeField] private Renderer[] Renderers;
        [Tooltip("발밑에서 떨어진 위치(m). 카메라가 보는 방향 기준이라 x가 음수면 화면 왼쪽, z가 음수면 카메라 쪽.")]
        [SerializeField] private Vector3 FollowOffset = new Vector3(-0.5f, 1.42f, -0.12f);
        [Tooltip("뒤따라오는 데 걸리는 시간(초). 클수록 늦게 따라온다.")]
        [SerializeField, Min(0f)] private float FollowSeconds = 0.1f;
        [Tooltip("이보다 멀어지면(순간이동) 바로 붙는다(m).")]
        [SerializeField, Min(0.1f)] private float SnapDistance = 3f;
        [SerializeField, Min(0f)] private float BobHeight = 0.025f;
        [SerializeField, Min(0.1f)] private float BobSeconds = 2.4f;
        [Tooltip("끈 길이가 바뀌는 빠르기 (초당 비율).")]
        [SerializeField, Min(0.01f)] private float FillSpeed = 1.5f;

        private Transform Owner;
        private MaterialPropertyBlock Block;
        private Vector3 Velocity;
        private Vector3 Center;
        private float TargetFill = 1f;
        private float DemoFill;
        private float DemoUntil = float.NegativeInfinity;

        public float Fill { get; private set; } = 1f;

        public void Bind(Transform InOwner, float Ratio)
        {
            Owner = InOwner;
            TargetFill = Fill = Mathf.Clamp01(Ratio);
            Center = Owner.position;
            Place(0f);
            ApplyFill();
        }

        public void SetRatio(float Ratio)
        {
            TargetFill = Mathf.Clamp01(Ratio);
        }

        // 튜토리얼 시범. 실제 체력이 더 낮으면 그 길이를 그대로 둔다.
        public void PlayDemo(float Ratio, float Seconds)
        {
            DemoFill = Mathf.Clamp01(Ratio);
            DemoUntil = Time.time + Seconds;
        }

        public void SetColor(Color Body)
        {
            Block ??= new MaterialPropertyBlock();
            Block.SetColor(TintColorId, Body);
            ApplyFill();
        }

        private void LateUpdate()
        {
            if (Owner == null) return;

            bool bShow = !CinematicScreen.bActive;
            if (Visual.activeSelf != bShow) Visual.SetActive(bShow);

            Vector3 Goal = Owner.position;
            if ((Goal - Center).sqrMagnitude > SnapDistance * SnapDistance)
            {
                Center = Goal;
                Velocity = Vector3.zero;
            }
            else
            {
                Center = Vector3.SmoothDamp(Center, Goal, ref Velocity, FollowSeconds);
            }

            Place(Mathf.Sin(Time.time * (2f * Mathf.PI / BobSeconds)) * BobHeight);

            float Shown = Time.time < DemoUntil ? Mathf.Min(DemoFill, TargetFill) : TargetFill;
            if (Fill != Shown)
            {
                Fill = Mathf.MoveTowards(Fill, Shown, FillSpeed * Time.deltaTime);
                ApplyFill();
            }
        }

        private void Place(float Bob)
        {
            Camera View = Camera.main;
            Transform Facing = View != null ? View.transform : Owner;
            Quaternion Yaw = Quaternion.Euler(0f, Facing.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(Center + Yaw * FollowOffset + Vector3.up * Bob, Yaw);
        }

        private void ApplyFill()
        {
            Block ??= new MaterialPropertyBlock();
            Block.SetFloat(FillId, Fill);
            foreach (Renderer Each in Renderers) Each.SetPropertyBlock(Block);
        }
    }
}
