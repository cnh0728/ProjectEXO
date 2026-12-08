using UnityEngine;

namespace ProjectEXO.Combat.Data
{
    [CreateAssetMenu(menuName = "ProjectEXO/Enemy/Beat Bounce", fileName = "DA_Beat_")]
    public sealed class EnemyBeatData : ScriptableObject
    {
        [Tooltip("들썩임 클립을 만들 때의 빠르기(분당 박). 클립 한 바퀴 = 2박.")]
        [Min(1f)] public float ClipBpm = 100f;
        [Tooltip("평소 장단 빠르기(분당 박).")]
        [Min(1f)] public float Bpm = 100f;
        [Tooltip("격앙(페이즈 2) 동안의 빠르기(분당 박).")]
        [Min(1f)] public float EnragedBpm = 130f;
        [Tooltip("들썩임 세기(0 = 없음, 1 = 클립 그대로).")]
        [Range(0f, 1f)] public float Weight = 1f;
        [Tooltip("박자마다 골반이 내려가는 깊이 (다리 길이 대비 비율). 발은 제자리에 두고 무릎이 따라 굽는다.")]
        [Range(0f, 0.3f)] public float Dip = 0.09f;
        [Tooltip("골반이 좌우로 실리는 폭 (다리 길이 대비 비율). 2박에 한 번 왕복.")]
        [Range(0f, 0.2f)] public float Sway = 0.03f;
        [Tooltip("그로기·사망으로 장단이 멈추거나 다시 살아날 때 걸리는 시간(초).")]
        [Min(0f)] public float FadeSeconds = 0.25f;
        [Tooltip("빠르기가 바뀔 때 따라가는 시간(초).")]
        [Min(0f)] public float TempoSeconds = 1f;
    }
}
