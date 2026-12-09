using Unity.Services.Vivox;
using UnityEngine;

namespace ProjectEXO.Session
{
    // Vivox 규칙: AudibleDistance > ConversationalDistance > 0 이 아니면 채널 참가가 거부된다.
    [CreateAssetMenu(menuName = "ProjectEXO/Voice Chat Data", fileName = "DA_VoiceChat")]
    public sealed class VoiceChatData : ScriptableObject
    {
        [Tooltip("이 거리(m)보다 멀면 아예 안 들린다.")]
        [Min(1)] public int AudibleDistance = 30;

        [Tooltip("이 거리(m) 안에서는 최대 볼륨. 이보다 멀어지면 줄어든다.")]
        [Min(1)] public int ConversationalDistance = 3;

        [Tooltip("거리에 따라 줄어드는 세기. 1 = 기본, 클수록 빨리 작아진다.")]
        [Min(0.1f)] public float FadeIntensity = 1f;

        [Tooltip("거리 감쇠 곡선.")]
        public AudioFadeModel FadeModel = AudioFadeModel.InverseByDistance;

        [Tooltip("받는 보이스 소리 크기. Vivox 출력 볼륨 값(-50~50, 0 = 기본).")]
        [Range(-50, 50)] public int OutputVolume = 20;

        [Tooltip("내 위치를 Vivox에 보내는 간격(초). 너무 짧으면 낭비, 길면 볼륨 변화가 늦다.")]
        [Min(0.02f)] public float PositionUpdateInterval = 0.1f;

        [Tooltip("말하는 위치 = 플레이어 발밑 + 이 높이(m).")]
        public float MouthHeight = 1.6f;

        public bool bIsValid => AudibleDistance > ConversationalDistance && ConversationalDistance > 0 && FadeIntensity > 0f;
    }
}
