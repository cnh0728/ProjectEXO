using NUnit.Framework;
using ProjectEXO.Session;
using UnityEditor;

namespace ProjectEXO.Tests.EditMode
{
    /// <summary>
    /// [2026-11-17 추가] 보이스챗 데이터 ↔ Vivox 규칙 검증 (DEC-027): 값이 어긋나면 Vivox가 채널 참가를 거부해 게임 중에야 알게 되므로 Play 없이 막는다.
    /// </summary>
    public sealed class VoiceChatDataTests
    {
        private const string DataPath = "Assets/Data/Audio/DA_VoiceChat.asset";

        [Test]
        public void VoiceChatData_AssetExists_AndSatisfiesVivoxRules()
        {
            VoiceChatData Data = AssetDatabase.LoadAssetAtPath<VoiceChatData>(DataPath);
            Assert.IsNotNull(Data, DataPath);
            Assert.IsTrue(Data.bIsValid, "AudibleDistance > ConversationalDistance > 0, FadeIntensity > 0");
            Assert.Greater(Data.PositionUpdateInterval, 0f);
        }
    }
}
